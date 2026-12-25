//! Reglas de las salas, sin red ni Python: entra un mensaje y salen los envíos.
use std::collections::HashMap;

use serde::Deserialize;
use serde_json::{json, Value};

/// Sin 0 O 1 I L, que se confunden al dictarlos. Son 31 signos.
const SIGNOS: &[u8] = b"23456789ABCDEFGHJKMNPQRSTUVWXYZ";
const LARGO_CODIGO: usize = 6;
const MODOS: [&str; 3] = ["Coop", "ChefVsChef", "RecipeTrading"];
const VERSION: i64 = 1;
const MAX_BYTES: usize = 70_000;
const MAX_POR_SEGUNDO: u32 = 60;
const MAX_NOMBRE: usize = 24;
const MAX_SALAS: usize = 5_000;
const TTL_ESPERA: f64 = 600.0;
const TTL_INACTIVA: f64 = 1_800.0;
const INTERVALO_LIMPIEZA: f64 = 30.0;

/// (jugador que lo recibe, mensaje JSON)
pub type Envios = Vec<(String, String)>;

#[derive(Deserialize)]
struct Mensaje {
    t: String,
    #[serde(default)]
    mode: String,
    #[serde(default)]
    code: String,
    #[serde(default)]
    name: String,
    #[serde(default)]
    d: String,
    #[serde(default = "version_actual")]
    v: i64,
}

fn version_actual() -> i64 {
    VERSION
}

struct Sala {
    modo: String,
    anfitrion: String,
    nombre_anfitrion: String,
    invitado: Option<String>,
    ultima_actividad: f64,
}

struct Jugador {
    sala: Option<String>,
    segundo: f64,
    enviados: u32,
}

pub struct Salas {
    salas: HashMap<String, Sala>,
    jugadores: HashMap<String, Jugador>,
    ultima_limpieza: Option<f64>,
    max_salas: usize,
}

impl Default for Salas {
    fn default() -> Self {
        Self {
            salas: HashMap::new(),
            jugadores: HashMap::new(),
            ultima_limpieza: None,
            max_salas: MAX_SALAS,
        }
    }
}

impl Salas {
    #[cfg(test)]
    fn con_max_salas(max_salas: usize) -> Self {
        Self {
            max_salas,
            ..Self::default()
        }
    }

    pub fn total(&self) -> usize {
        self.salas.len()
    }

    /// Cierra salas vencidas y borra contadores huérfanos de jugadores sin sala.
    pub fn limpiar(&mut self, ahora: f64) -> Envios {
        self.ultima_limpieza = Some(ahora);
        let vencidas: Vec<String> = self
            .salas
            .iter()
            .filter(|(_, sala)| match sala.invitado {
                None => ahora - sala.ultima_actividad >= TTL_ESPERA,
                Some(_) => ahora - sala.ultima_actividad >= TTL_INACTIVA,
            })
            .map(|(codigo, _)| codigo.clone())
            .collect();

        let mut envios = Vec::new();
        for codigo in vencidas {
            let Some(sala) = self.salas.remove(&codigo) else {
                continue;
            };
            self.asignar(&sala.anfitrion, None);
            if let Some(invitado) = sala.invitado {
                self.asignar(&invitado, None);
                envios.extend(a(&sala.anfitrion, json!({"t": "peer_left"})));
                envios.extend(a(&invitado, json!({"t": "peer_left"})));
            } else {
                envios.extend(error(
                    &sala.anfitrion,
                    "sin_sala",
                    "La sala se cerró por inactividad.",
                ));
            }
        }
        self.jugadores
            .retain(|_, j| j.sala.is_some() || ahora - j.segundo < TTL_INACTIVA);
        envios
    }

    pub fn recibir(&mut self, yo: &str, texto: &str, ahora: f64) -> Envios {
        let avisos = match self.ultima_limpieza {
            Some(u) if ahora - u >= INTERVALO_LIMPIEZA || self.salas.len() >= self.max_salas => {
                self.limpiar(ahora)
            }
            Some(_) => Vec::new(),
            None => {
                self.ultima_limpieza = Some(ahora);
                Vec::new()
            }
        };

        // Se inicializa con `ahora` para que la primera ventana dure 1 s incluso si `ahora < 1.0`.
        let jugador = self.jugadores.entry(yo.to_owned()).or_insert(Jugador {
            sala: None,
            segundo: ahora,
            enviados: 0,
        });
        if ahora - jugador.segundo >= 1.0 {
            jugador.segundo = ahora;
            jugador.enviados = 0;
        }
        jugador.enviados += 1;
        if jugador.enviados > MAX_POR_SEGUNDO {
            let mut envios = error(yo, "muy_rapido", "Vas demasiado rápido.");
            envios.extend(avisos);
            return envios;
        }

        if texto.len() > MAX_BYTES {
            let mut envios = error(yo, "mensaje_grande", "El mensaje es demasiado grande.");
            envios.extend(avisos);
            return envios;
        }

        let Ok(m) = serde_json::from_str::<Mensaje>(texto) else {
            let mut envios = error(yo, "dato_invalido", "No se entendió el mensaje.");
            envios.extend(avisos);
            return envios;
        };
        let tipo = m.t.clone();
        let mut envios = match tipo.as_str() {
            "create" => self.crear(yo, m, ahora),
            "join" => self.unirse(yo, m, ahora),
            "pkt" => match self.rival_y_tocar(yo, ahora) {
                Some(rival) => vec![(rival, json!({"t": "pkt", "d": m.d}).to_string())],
                None => error(yo, "sin_sala", "Todavía no hay otro chef en la sala."),
            },
            "ping" => {
                self.tocar_sala(yo, ahora);
                a(yo, json!({"t": "pong"}))
            }
            "leave" => self.dejar_sala(yo),
            _ => error(yo, "dato_invalido", "No se entendió el mensaje."),
        };
        // Si la propia acción ya reemplazó o cerró la sala vencida de `yo`, no duplicar el aviso.
        let omitir_yo = matches!(tipo.as_str(), "create" | "leave" | "pkt");
        envios.extend(avisos.into_iter().filter(|(quien, _)| !omitir_yo || quien != yo));
        envios
    }

    pub fn salir(&mut self, yo: &str) -> Envios {
        let envios = self.dejar_sala(yo);
        self.jugadores.remove(yo);
        envios
    }

    fn crear(&mut self, yo: &str, m: Mensaje, ahora: f64) -> Envios {
        if let Some(problema) = self.no_puede_entrar(yo, m.v) {
            return problema;
        }
        if !MODOS.contains(&m.mode.as_str()) {
            return error(yo, "dato_invalido", "Ese modo de juego no existe.");
        }
        if self.salas.len() >= self.max_salas {
            return error(yo, "sala_llena", "Hay demasiadas salas abiertas. Intenta más tarde.");
        }
        let codigo = loop {
            let codigo = codigo_nuevo();
            if !self.salas.contains_key(&codigo) {
                break codigo;
            }
        };
        let aviso = a(yo, json!({"t": "created", "code": codigo, "mode": m.mode}));
        self.salas.insert(
            codigo.clone(),
            Sala {
                modo: m.mode,
                anfitrion: yo.to_owned(),
                nombre_anfitrion: limpiar_nombre(&m.name),
                invitado: None,
                ultima_actividad: ahora,
            },
        );
        self.asignar(yo, Some(codigo));
        aviso
    }

    fn unirse(&mut self, yo: &str, m: Mensaje, ahora: f64) -> Envios {
        if let Some(problema) = self.no_puede_entrar(yo, m.v) {
            return problema;
        }
        let codigo: String = m
            .code
            .chars()
            .filter(|c| !c.is_whitespace() && *c != '-')
            .map(|c| c.to_ascii_uppercase())
            .collect();
        let expirada = self
            .salas
            .get(&codigo)
            .is_some_and(|s| s.invitado.is_none() && ahora - s.ultima_actividad >= TTL_ESPERA);
        if expirada {
            if let Some(sala) = self.salas.remove(&codigo) {
                self.asignar(&sala.anfitrion, None);
                let mut envios = error(yo, "sala_no_existe", "No hay ninguna sala con ese código.");
                envios.extend(error(
                    &sala.anfitrion,
                    "sin_sala",
                    "La sala se cerró por inactividad.",
                ));
                return envios;
            }
        }
        let Some(sala) = self.salas.get_mut(&codigo) else {
            return error(yo, "sala_no_existe", "No hay ninguna sala con ese código.");
        };
        if sala.invitado.is_some() {
            return error(yo, "sala_llena", "Esa sala ya tiene dos chefs.");
        }
        sala.invitado = Some(yo.to_owned());
        sala.ultima_actividad = ahora;
        let envios = vec![
            (
                yo.to_owned(),
                json!({"t": "joined", "code": codigo, "mode": sala.modo, "peer": sala.nombre_anfitrion}).to_string(),
            ),
            (
                sala.anfitrion.clone(),
                json!({"t": "peer_joined", "peer": limpiar_nombre(&m.name)}).to_string(),
            ),
        ];
        self.asignar(yo, Some(codigo));
        envios
    }

    /// Si se va cualquiera de los dos, la sala se cierra: el código no se reutiliza.
    fn dejar_sala(&mut self, yo: &str) -> Envios {
        let Some(codigo) = self.jugadores.get_mut(yo).and_then(|j| j.sala.take()) else {
            return Vec::new();
        };
        let Some(sala) = self.salas.remove(&codigo) else {
            return Vec::new();
        };
        let otro = if sala.anfitrion == yo { sala.invitado } else { Some(sala.anfitrion) };
        let Some(otro) = otro else {
            return Vec::new();
        };
        self.asignar(&otro, None);
        a(&otro, json!({"t": "peer_left"}))
    }

    fn no_puede_entrar(&self, yo: &str, version: i64) -> Option<Envios> {
        if version != VERSION {
            return Some(error(yo, "version", "Actualiza el juego para jugar por internet."));
        }
        if self.jugadores.get(yo).is_some_and(|j| j.sala.is_some()) {
            return Some(error(yo, "ya_en_sala", "Ya estás en una sala."));
        }
        None
    }

    fn rival_y_tocar(&mut self, yo: &str, ahora: f64) -> Option<String> {
        let codigo = self.jugadores.get(yo)?.sala.clone()?;
        let sala = self.salas.get_mut(&codigo)?;
        sala.ultima_actividad = ahora;
        if sala.anfitrion == yo {
            sala.invitado.clone()
        } else {
            Some(sala.anfitrion.clone())
        }
    }

    fn tocar_sala(&mut self, yo: &str, ahora: f64) {
        if let Some(codigo) = self.jugadores.get(yo).and_then(|j| j.sala.as_deref()) {
            if let Some(sala) = self.salas.get_mut(codigo) {
                sala.ultima_actividad = ahora;
            }
        }
    }

    fn asignar(&mut self, quien: &str, sala: Option<String>) {
        if let Some(jugador) = self.jugadores.get_mut(quien) {
            jugador.sala = sala;
        }
    }
}

fn a(quien: &str, mensaje: Value) -> Envios {
    vec![(quien.to_owned(), mensaje.to_string())]
}

fn error(quien: &str, tipo: &str, detalle: &str) -> Envios {
    a(quien, json!({"t": "error", "err": tipo, "detail": detalle}))
}

fn limpiar_nombre(nombre: &str) -> String {
    let limpio: String = nombre
        .trim()
        .chars()
        .filter(|c| !c.is_control() && !matches!(c, '<' | '>'))
        .take(MAX_NOMBRE)
        .collect();
    if limpio.is_empty() { "Chef".to_owned() } else { limpio }
}

fn codigo_nuevo() -> String {
    // 248 es el mayor múltiplo de 31 que cabe en un byte; lo que sobra se descarta para no sesgar el sorteo.
    let tope = 256 - 256 % SIGNOS.len();
    let mut codigo = String::with_capacity(LARGO_CODIGO);
    let mut dado = [0u8; 16];
    while codigo.len() < LARGO_CODIGO {
        getrandom::fill(&mut dado).expect("el sistema no entregó números al azar");
        for byte in dado {
            if (byte as usize) < tope && codigo.len() < LARGO_CODIGO {
                codigo.push(SIGNOS[byte as usize % SIGNOS.len()] as char);
            }
        }
    }
    codigo
}

#[cfg(test)]
mod pruebas {
    use super::*;

    fn leer(envios: &Envios, i: usize) -> (&str, Value) {
        (envios[i].0.as_str(), serde_json::from_str(&envios[i].1).unwrap())
    }

    fn crear(s: &mut Salas) -> String {
        let r = s.recibir("ana", r#"{"t":"create","mode":"ChefVsChef","name":" Ana "}"#, 1.0);
        let (quien, m) = leer(&r, 0);
        assert_eq!((quien, &m["t"], &m["mode"]), ("ana", &json!("created"), &json!("ChefVsChef")));
        m["code"].as_str().unwrap().to_owned()
    }

    fn entrar(s: &mut Salas, quien: &str, codigo: &str) -> Envios {
        s.recibir(quien, &json!({"t": "join", "code": codigo, "name": "Beto"}).to_string(), 1.0)
    }

    #[test]
    fn dos_chefs_se_encuentran_y_hablan() {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        assert!(codigo.len() == 6 && codigo.bytes().all(|b| SIGNOS.contains(&b)));

        let r = entrar(&mut s, "beto", &codigo.to_lowercase());
        assert_eq!(leer(&r, 0), ("beto", json!({"t":"joined","code":codigo,"mode":"ChefVsChef","peer":"Ana"})));
        assert_eq!(leer(&r, 1), ("ana", json!({"t":"peer_joined","peer":"Beto"})));

        let r = s.recibir("beto", r#"{"t":"pkt","d":"{\"x\":1}"}"#, 1.0);
        assert_eq!(leer(&r, 0), ("ana", json!({"t":"pkt","d":"{\"x\":1}"})));
        let r = s.recibir("ana", r#"{"t":"pkt","d":"hola"}"#, 1.0);
        assert_eq!(leer(&r, 0).0, "beto");
    }

    #[test]
    fn la_tercera_persona_no_entra() {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        entrar(&mut s, "beto", &codigo);
        assert_eq!(leer(&entrar(&mut s, "caro", &codigo), 0).1["err"], "sala_llena");
        assert_eq!(leer(&entrar(&mut s, "caro", "ZZZZZZ"), 0).1["err"], "sala_no_existe");
        assert_eq!(leer(&entrar(&mut s, "ana", &codigo), 0).1["err"], "ya_en_sala");
    }

    #[test]
    fn al_salir_se_avisa_y_se_cierra_la_sala() {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        entrar(&mut s, "beto", &codigo);
        assert_eq!(leer(&s.salir("ana"), 0), ("beto", json!({"t":"peer_left"})));
        assert_eq!(s.total(), 0);
        assert!(s.salir("beto").is_empty());
        assert!(s.jugadores.is_empty());

        crear(&mut s);
        assert!(s.recibir("ana", r#"{"t":"leave"}"#, 1.0).is_empty());
        crear(&mut s);
    }

    #[test]
    fn se_rechazan_mensajes_malos() {
        let mut s = Salas::default();
        let mut err = |texto: &str| leer(&s.recibir("x", texto, 1.0), 0).1["err"].as_str().unwrap().to_owned();
        assert_eq!(err("no es json"), "dato_invalido");
        assert_eq!(err(r#"{"t":"otra"}"#), "dato_invalido");
        assert_eq!(err(r#"{"t":"create","mode":"Trampa"}"#), "dato_invalido");
        assert_eq!(err(r#"{"t":"create","mode":"Coop","v":9}"#), "version");
        assert_eq!(err(r#"{"t":"pkt","d":"a"}"#), "sin_sala");
        assert_eq!(err(&"a".repeat(MAX_BYTES + 1)), "mensaje_grande");
    }

    #[test]
    fn se_frena_a_quien_manda_demasiado() {
        let mut s = Salas::default();
        for _ in 0..MAX_POR_SEGUNDO {
            assert_eq!(leer(&s.recibir("x", r#"{"t":"ping"}"#, 5.0), 0).1["t"], "pong");
        }
        assert_eq!(leer(&s.recibir("x", r#"{"t":"ping"}"#, 5.5), 0).1["err"], "muy_rapido");
        assert_eq!(leer(&s.recibir("x", r#"{"t":"ping"}"#, 6.1), 0).1["t"], "pong");
    }

    #[test]
    fn el_nombre_se_limpia() {
        assert_eq!(limpiar_nombre("  "), "Chef");
        assert_eq!(limpiar_nombre("<b>Ñandú</b>\n"), "bÑandú/b");
        assert_eq!(limpiar_nombre(&"é".repeat(40)).chars().count(), MAX_NOMBRE);
    }

    #[test]
    fn sala_colgada_sin_rival_expira() {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        let r = s.recibir(
            "beto",
            &json!({"t": "join", "code": codigo, "name": "Beto"}).to_string(),
            1.0 + TTL_ESPERA,
        );
        assert_eq!(leer(&r, 0), ("beto", json!({"t": "error", "err": "sala_no_existe", "detail": "No hay ninguna sala con ese código."})));
        assert_eq!(leer(&r, 1).0, "ana");
        assert_eq!(leer(&r, 1).1["err"], "sin_sala");
        assert_eq!(s.total(), 0);
        // Tras expirar, Ana puede volver a crear otra sala sin error `ya_en_sala`.
        let r = s.recibir("ana", r#"{"t":"create","mode":"Coop","name":"Ana"}"#, 2.0 + TTL_ESPERA);
        assert_eq!(leer(&r, 0).1["t"], "created");
        assert_eq!(r.len(), 1);
    }

    #[test]
    fn sala_activa_sin_actividad_expira_y_avisa_a_ambos() {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        entrar(&mut s, "beto", &codigo);
        let r = s.limpiar(1.0 + TTL_INACTIVA);
        assert_eq!(r.len(), 2);
        let mut destinos: Vec<(&str, Value)> = (0..2).map(|i| leer(&r, i)).collect();
        destinos.sort_by_key(|(quien, _)| *quien);
        assert_eq!(destinos[0], ("ana", json!({"t": "peer_left"})));
        assert_eq!(destinos[1], ("beto", json!({"t": "peer_left"})));
        assert_eq!(s.total(), 0);
        assert!(s.jugadores.is_empty());
    }

    #[test]
    fn actividad_mantiene_la_sala_viva() {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        entrar(&mut s, "beto", &codigo);
        assert_eq!(
            leer(&s.recibir("ana", r#"{"t":"pkt","d":"hola"}"#, 1_000.0), 0).0,
            "beto"
        );
        assert!(s.limpiar(1.0 + TTL_INACTIVA).is_empty());
        assert_eq!(s.total(), 1);
        assert_eq!(leer(&s.recibir("beto", r#"{"t":"ping"}"#, 2_700.0), 0).1["t"], "pong");
        assert!(s.limpiar(2_700.0 + TTL_INACTIVA - 1.0).is_empty());
        assert_eq!(s.limpiar(2_700.0 + TTL_INACTIVA).len(), 2);
    }

    #[test]
    fn limite_de_salas_y_recuperacion() {
        let mut s = Salas::con_max_salas(2);
        assert_eq!(leer(&s.recibir("a", r#"{"t":"create","mode":"Coop"}"#, 1.0), 0).1["t"], "created");
        assert_eq!(leer(&s.recibir("b", r#"{"t":"create","mode":"Coop"}"#, 1.0), 0).1["t"], "created");
        assert_eq!(leer(&s.recibir("c", r#"{"t":"create","mode":"Coop"}"#, 1.0), 0).1["err"], "sala_llena");
        let r = s.recibir("c", r#"{"t":"create","mode":"Coop"}"#, 1.0 + TTL_ESPERA);
        assert_eq!(leer(&r, 0).0, "c");
        assert_eq!(leer(&r, 0).1["t"], "created");
        assert_eq!(s.total(), 1);
    }

    #[test]
    fn mensajes_gigantes_cuentan_para_el_limite_de_tasa() {
        let mut s = Salas::default();
        let gigante = "a".repeat(MAX_BYTES + 1);
        for _ in 0..MAX_POR_SEGUNDO {
            assert_eq!(leer(&s.recibir("x", &gigante, 0.2), 0).1["err"], "mensaje_grande");
        }
        assert_eq!(leer(&s.recibir("x", &gigante, 1.0), 0).1["err"], "muy_rapido");
        assert_eq!(leer(&s.recibir("x", r#"{"t":"ping"}"#, 1.25), 0).1["t"], "pong");
    }

    #[test]
    fn codigo_con_guion_y_espacios_funciona() {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        let formateado = format!(" {}-{} ", &codigo[..3].to_lowercase(), &codigo[3..]);
        let r = entrar(&mut s, "beto", &formateado);
        assert_eq!(leer(&r, 0).1["t"], "joined");
        assert_eq!(leer(&r, 0).1["code"], codigo);
    }
}
