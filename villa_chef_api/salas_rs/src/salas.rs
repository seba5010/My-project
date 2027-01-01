//! Reglas de las salas, sin red ni Python: entra un mensaje y salen los envíos.
use std::collections::HashMap;

use serde::Deserialize;
use serde_json::{json, Value};

/// Sin 0 O 1 I L, que se confunden al dictarlos. Son 31 signos.
const SIGNOS: &[u8] = b"23456789ABCDEFGHJKMNPQRSTUVWXYZ";
const LARGO_CODIGO: usize = 6;
const MODOS: [&str; 4] = ["Coop", "ChefVsChef", "RecipeTrading", "Pool"];
const VERSION: i64 = 1;
const MAX_BYTES: usize = 70_000;
const MAX_POR_SEGUNDO: u32 = 60;
const MAX_NOMBRE: usize = 24;
const MAX_SALAS: usize = 5_000;
const TTL_ESPERA: f64 = 600.0;
const TTL_INACTIVA: f64 = 1_800.0;
const INTERVALO_LIMPIEZA: f64 = 30.0;
const INTERVALO_LLENO: f64 = 1.0;
const MAX_VENTAS: i64 = 100_000_000;
/// Dos rondas de tablero de 90 s; un resultado mucho antes no salió de jugarlas.
const MIN_PARTIDA: f64 = 150.0;
const MIN_CONECTA3: f64 = 150.0;
const MIN_PELEA: f64 = 20.0;
/// Igual que `ChefVsChefController.RondasDeTablero`; la tercera ronda es la pelea.
const RONDAS: usize = 2;
const MAX_ASALTOS_PELEA: i64 = 2;
const MODOS_RESULTADO: [&str; 3] = ["completo", "conecta3", "pelea"];

/// (jugador que lo recibe, mensaje JSON)
pub type Envios = Vec<(String, String)>;

/// Chef VS Chef terminado, con el mismo resultado según los dos equipos.
#[derive(Debug, Clone, PartialEq)]
pub struct Resultado {
    pub ganador: String,
    pub perdedor: String,
    pub ventas_ganador: i64,
    pub ventas_perdedor: i64,
    pub pelea: bool,
    pub modo: String,
    pub empate: bool,
}

/// Lo que cada equipo dice que pasó.
struct Reporte {
    mias: Vec<i64>,
    suyas: Vec<i64>,
    gane: bool,
    empate: bool,
    modo: String,
}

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
    #[serde(default)]
    mine: Vec<i64>,
    #[serde(default)]
    theirs: Vec<i64>,
    #[serde(default)]
    won: bool,
    #[serde(default)]
    draw: bool,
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
    /// Cuándo entró el segundo chef.
    inicio: f64,
    reporte_anfitrion: Option<Reporte>,
    reporte_invitado: Option<Reporte>,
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
    resultados: Vec<Resultado>,
}

impl Default for Salas {
    fn default() -> Self {
        Self {
            salas: HashMap::new(),
            jugadores: HashMap::new(),
            ultima_limpieza: None,
            max_salas: MAX_SALAS,
            resultados: Vec::new(),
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

    /// Entrega las partidas terminadas desde la última vez, para guardarlas.
    pub fn sacar_resultados(&mut self) -> Vec<Resultado> {
        std::mem::take(&mut self.resultados)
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
            // Con el servidor lleno se limpia más seguido, pero nunca en cada mensaje.
            Some(u) if ahora - u >= INTERVALO_LIMPIEZA
                || (self.salas.len() >= self.max_salas && ahora - u >= INTERVALO_LLENO) =>
            {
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
            "result" => self.reportar(yo, &m, ahora),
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
                inicio: ahora,
                reporte_anfitrion: None,
                reporte_invitado: None,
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
        sala.inicio = ahora;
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

    /// Cada equipo cuenta el final una sola vez. Solo vale si los dos dicen lo mismo y se cumplen las reglas.
    fn reportar(&mut self, yo: &str, m: &Mensaje, ahora: f64) -> Envios {
        self.tocar_sala(yo, ahora);
        let codigo = self.jugadores.get(yo).and_then(|j| j.sala.as_deref());
        let Some(sala) = codigo.and_then(|c| self.salas.get_mut(c)) else {
            return error(yo, "sin_sala", "No estás en ninguna sala.");
        };
        let Some(invitado) = sala.invitado.clone() else {
            return error(yo, "sin_sala", "Todavía no hay otro chef en la sala.");
        };
        let modo_res = if m.mode.is_empty() { "completo" } else { m.mode.as_str() };
        if !MODOS_RESULTADO.contains(&modo_res) {
            return error(yo, "resultado_invalido", "Ese resultado no se puede guardar.");
        }
        let min_tiempo = match modo_res {
            "pelea" => MIN_PELEA,
            "conecta3" => MIN_CONECTA3,
            _ => MIN_PARTIDA,
        };
        let valida = |v: &[i64]| -> bool {
            match modo_res {
                "completo" => v.len() == RONDAS && v.iter().all(|x| (0..=MAX_VENTAS).contains(x)),
                "conecta3" => (2..=3).contains(&v.len()) && v.iter().all(|x| (0..=MAX_VENTAS).contains(x)),
                "pelea" => v.len() == 1 && (0..=MAX_ASALTOS_PELEA).contains(&v[0]),
                _ => false,
            }
        };
        if sala.modo != "ChefVsChef"
            || ahora - sala.inicio < min_tiempo
            || m.mine.len() != m.theirs.len()
            || !valida(&m.mine)
            || !valida(&m.theirs)
        {
            return error(yo, "resultado_invalido", "Ese resultado no se puede guardar.");
        }
        let mio = if sala.anfitrion == yo { &mut sala.reporte_anfitrion } else { &mut sala.reporte_invitado };
        if mio.is_some() {
            return Vec::new();
        }
        *mio = Some(Reporte {
            mias: m.mine.clone(),
            suyas: m.theirs.clone(),
            gane: m.won,
            empate: m.draw,
            modo: modo_res.to_owned(),
        });

        let (Some(a), Some(b)) = (&sala.reporte_anfitrion, &sala.reporte_invitado) else {
            return Vec::new();
        };
        let mismo_cruce = a.mias == b.suyas
            && a.suyas == b.mias
            && a.modo == b.modo
            && a.empate == b.empate;
        let ganadores_validos = if a.empate {
            !a.gane && !b.gane
        } else {
            a.gane != b.gane
        };
        let (valido_reglas, pelea) = match a.modo.as_str() {
            "completo" => {
                let ventaja = ventaja_en_rondas(&a.mias, &b.mias);
                if a.empate {
                    (ventaja == 0, false)
                } else if ventaja == 0 {
                    (true, true)
                } else {
                    (a.gane == (ventaja > 0), false)
                }
            }
            "conecta3" => {
                let ventaja = ventaja_en_rondas(&a.mias, &b.mias);
                let (suma_a, suma_b): (i64, i64) = (a.mias.iter().sum(), b.mias.iter().sum());
                if ventaja != 0 {
                    (!a.empate && a.gane == (ventaja > 0), false)
                } else if !es_empate(suma_a, suma_b) {
                    (!a.empate && a.gane == (suma_a > suma_b), false)
                } else if a.empate {
                    (true, false)
                } else {
                    (true, true)
                }
            }
            "pelea" => {
                let (asalto_a, asalto_b) = (a.mias[0], b.mias[0]);
                if asalto_a != asalto_b {
                    (!a.empate && a.gane == (asalto_a > asalto_b), false)
                } else if a.empate {
                    (true, false)
                } else {
                    (true, true)
                }
            }
            _ => (false, false),
        };
        if mismo_cruce && ganadores_validos && valido_reglas {
            let (suma_a, suma_b): (i64, i64) = (a.mias.iter().sum(), b.mias.iter().sum());
            let anfitrion = (sala.anfitrion.clone(), suma_a);
            let inv = (invitado, suma_b);
            let (gana, pierde) = if a.empate || a.gane { (anfitrion, inv) } else { (inv, anfitrion) };
            self.resultados.push(Resultado {
                ganador: gana.0,
                perdedor: pierde.0,
                ventas_ganador: gana.1,
                ventas_perdedor: pierde.1,
                pelea,
                modo: a.modo.clone(),
                empate: a.empate,
            });
            return Vec::new();
        }
        let anfitrion = sala.anfitrion.clone();
        let mut envios = error(&anfitrion, "resultado_distinto", "Los dos equipos no coinciden en el resultado.");
        envios.extend(error(&invitado, "resultado_distinto", "Los dos equipos no coinciden en el resultado."));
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

/// Rondas de tablero que ganó `a` menos las que ganó `b`.
fn ventaja_en_rondas(a: &[i64], b: &[i64]) -> i64 {
    a.iter().zip(b).filter(|(x, y)| !es_empate(**x, **y)).map(|(x, y)| (x - y).signum()).sum()
}

/// Misma regla que `ChefVsChefController.EsEmpate`: 5 % o menos de diferencia.
fn es_empate(a: i64, b: i64) -> bool {
    (a - b).abs() * 20 <= a.max(b)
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

    fn reportar(s: &mut Salas, quien: &str, mias: [i64; 2], suyas: [i64; 2], gane: bool, ahora: f64) -> Envios {
        s.recibir(quien, &json!({"t": "result", "mine": mias, "theirs": suyas, "won": gane}).to_string(), ahora)
    }

    fn sala_con_dos() -> Salas {
        let mut s = Salas::default();
        let codigo = crear(&mut s);
        entrar(&mut s, "beto", &codigo);
        s
    }

    #[test]
    fn resultado_igual_en_los_dos_equipos_se_guarda_una_vez() {
        let mut s = sala_con_dos();
        assert!(reportar(&mut s, "ana", [9000, 4000], [5000, 1000], true, 190.0).is_empty());
        assert!(s.sacar_resultados().is_empty(), "falta la palabra de Beto");
        assert!(reportar(&mut s, "beto", [5000, 1000], [9000, 4000], false, 191.0).is_empty());
        reportar(&mut s, "beto", [5000, 1000], [9000, 4000], false, 192.0);
        assert_eq!(
            s.sacar_resultados(),
            [Resultado {
                ganador: "ana".into(),
                perdedor: "beto".into(),
                ventas_ganador: 13000,
                ventas_perdedor: 6000,
                pelea: false,
                modo: "completo".into(),
                empate: false,
            }]
        );
        assert!(s.sacar_resultados().is_empty());
    }

    #[test]
    fn uno_a_uno_lo_decide_la_pelea() {
        // Ana vendió mucho más en total, pero ganaron una ronda cada uno.
        let mut s = sala_con_dos();
        reportar(&mut s, "ana", [9000, 1000], [1000, 2000], false, 220.0);
        reportar(&mut s, "beto", [1000, 2000], [9000, 1000], true, 220.0);
        let r = s.sacar_resultados();
        assert_eq!((r[0].ganador.as_str(), r[0].ventas_ganador, r[0].pelea, r[0].empate), ("beto", 3000, true, false));
    }

    fn reportar_ext(
        s: &mut Salas,
        quien: &str,
        mias: &[i64],
        suyas: &[i64],
        gane: bool,
        empate: bool,
        modo: &str,
        ahora: f64,
    ) -> Envios {
        s.recibir(
            quien,
            &json!({
                "t": "result",
                "mine": mias,
                "theirs": suyas,
                "won": gane,
                "draw": empate,
                "mode": modo
            })
            .to_string(),
            ahora,
        )
    }

    #[test]
    fn completo_empate_vale_si_rondas_iguales_y_won_falso() {
        let mut s = sala_con_dos();
        reportar_ext(&mut s, "ana", &[9000, 1000], &[1000, 9000], false, true, "completo", 200.0);
        assert!(reportar_ext(&mut s, "beto", &[1000, 9000], &[9000, 1000], false, true, "completo", 200.0).is_empty());
        let r = s.sacar_resultados();
        assert_eq!(r.len(), 1);
        assert_eq!((r[0].modo.as_str(), r[0].empate, r[0].pelea), ("completo", true, false));

        // Si las rondas no quedaron iguales, no puede ser empate.
        let mut s2 = sala_con_dos();
        reportar_ext(&mut s2, "ana", &[9000, 9000], &[1000, 1000], false, true, "completo", 200.0);
        let err = reportar_ext(&mut s2, "beto", &[1000, 1000], &[9000, 9000], false, true, "completo", 200.0);
        assert_eq!(leer(&err, 0).1["err"], "resultado_distinto");
        assert!(s2.sacar_resultados().is_empty());
    }

    #[test]
    fn conecta3_reglas_de_rondas_totales_y_empate() {
        // 3 rondas: empate en rondas (1-1 y una pareja), pero totales difieren > 5%: gana quien vendió más.
        let mut s = sala_con_dos();
        reportar_ext(&mut s, "ana", &[5000, 1000, 1000], &[1000, 2000, 1000], true, false, "conecta3", 160.0);
        reportar_ext(&mut s, "beto", &[1000, 2000, 1000], &[5000, 1000, 1000], false, false, "conecta3", 160.0);
        let r = s.sacar_resultados();
        assert_eq!((r[0].ganador.as_str(), r[0].modo.as_str(), r[0].pelea, r[0].empate), ("ana", "conecta3", false, false));

        // 2 rondas: empate en rondas y totales dentro del 5%: puede ser empate.
        let mut s2 = sala_con_dos();
        reportar_ext(&mut s2, "ana", &[5000, 1000], &[1000, 5000], false, true, "conecta3", 160.0);
        reportar_ext(&mut s2, "beto", &[1000, 5000], &[5000, 1000], false, true, "conecta3", 160.0);
        let r2 = s2.sacar_resultados();
        assert_eq!((r2[0].modo.as_str(), r2[0].empate, r2[0].pelea), ("conecta3", true, false));

        // Mismo caso de empate en rondas y totales <= 5%, pero con ronda 4 de desempate (gana Beto).
        let mut s3 = sala_con_dos();
        reportar_ext(&mut s3, "ana", &[5000, 1000], &[1000, 5000], false, false, "conecta3", 160.0);
        reportar_ext(&mut s3, "beto", &[1000, 5000], &[5000, 1000], true, false, "conecta3", 160.0);
        let r3 = s3.sacar_resultados();
        assert_eq!((r3[0].ganador.as_str(), r3[0].pelea, r3[0].empate), ("beto", true, false));

        // Muy pronto (< 150s) se rechaza.
        let mut s4 = sala_con_dos();
        let err = reportar_ext(&mut s4, "ana", &[5000, 1000], &[1000, 2000], true, false, "conecta3", 100.0);
        assert_eq!(leer(&err, 0).1["err"], "resultado_invalido");
    }

    #[test]
    fn pelea_tiempo_corto_asaltos_y_empate() {
        // Mínimo 20s: a los 15s falla, a los 25s pasa.
        let mut s = sala_con_dos();
        let err = reportar_ext(&mut s, "ana", &[2], &[1], true, false, "pelea", 15.0);
        assert_eq!(leer(&err, 0).1["err"], "resultado_invalido");

        reportar_ext(&mut s, "ana", &[2], &[1], true, false, "pelea", 25.0);
        reportar_ext(&mut s, "beto", &[1], &[2], false, false, "pelea", 25.0);
        let r = s.sacar_resultados();
        assert_eq!((r[0].ganador.as_str(), r[0].modo.as_str(), r[0].pelea, r[0].empate), ("ana", "pelea", false, false));

        // Asaltos iguales -> puede ser empate o desempate.
        let mut s2 = sala_con_dos();
        reportar_ext(&mut s2, "ana", &[1], &[1], false, true, "pelea", 25.0);
        reportar_ext(&mut s2, "beto", &[1], &[1], false, true, "pelea", 25.0);
        let r2 = s2.sacar_resultados();
        assert_eq!((r2[0].modo.as_str(), r2[0].empate, r2[0].pelea), ("pelea", true, false));

        let mut s3 = sala_con_dos();
        reportar_ext(&mut s3, "ana", &[1], &[1], false, false, "pelea", 25.0);
        reportar_ext(&mut s3, "beto", &[1], &[1], true, false, "pelea", 25.0);
        let r3 = s3.sacar_resultados();
        assert_eq!((r3[0].ganador.as_str(), r3[0].pelea, r3[0].empate), ("beto", true, false));

        // Asalto fuera de rango (>2) o modo distinto entre equipos.
        let mut s4 = sala_con_dos();
        let err2 = reportar_ext(&mut s4, "ana", &[3], &[1], true, false, "pelea", 25.0);
        assert_eq!(leer(&err2, 0).1["err"], "resultado_invalido");
    }

    #[test]
    fn modos_o_empates_distintos_entre_equipos_se_rechazan() {
        let mut s = sala_con_dos();
        reportar_ext(&mut s, "ana", &[5000, 1000], &[1000, 5000], false, true, "completo", 200.0);
        let err = reportar_ext(&mut s, "beto", &[1000, 5000], &[5000, 1000], false, true, "conecta3", 200.0);
        assert_eq!(leer(&err, 0).1["err"], "resultado_distinto");
        assert!(s.sacar_resultados().is_empty());
    }

    #[test]
    fn ventaja_se_cuenta_por_rondas_y_la_pareja_no_suma() {
        assert_eq!(ventaja_en_rondas(&[9000, 4000], &[5000, 1000]), 2);
        assert_eq!(ventaja_en_rondas(&[9000, 1000], &[1000, 4000]), 0);
        assert_eq!(ventaja_en_rondas(&[1000, 100_000], &[500, 104_000]), 1, "la segunda fue pareja");
        assert_eq!(ventaja_en_rondas(&[0, 0], &[0, 0]), 0);
        assert!(!es_empate(1000, 949) && es_empate(1000, 950));
    }

    #[test]
    fn resultados_tramposos_no_se_guardan() {
        // Cada uno dice que ganó.
        let mut s = sala_con_dos();
        reportar(&mut s, "ana", [9000, 9000], [5000, 5000], true, 190.0);
        let r = reportar(&mut s, "beto", [5000, 5000], [9000, 9000], true, 190.0);
        assert_eq!(leer(&r, 0).1["err"], "resultado_distinto");
        assert_eq!(leer(&r, 1).0, "beto");
        // Las ventas no calzan.
        let mut s2 = sala_con_dos();
        reportar(&mut s2, "ana", [9000, 9000], [5000, 5000], true, 190.0);
        reportar(&mut s2, "beto", [8000, 5000], [9000, 9000], false, 190.0);
        // Gana quien perdió las dos rondas.
        let mut s3 = sala_con_dos();
        reportar(&mut s3, "ana", [1000, 1000], [9000, 9000], true, 190.0);
        reportar(&mut s3, "beto", [9000, 9000], [1000, 1000], false, 190.0);
        assert!(s.sacar_resultados().is_empty() && s2.sacar_resultados().is_empty() && s3.sacar_resultados().is_empty());
        // Demasiado pronto, ventas imposibles, rondas de menos y sin sala.
        let mut s4 = sala_con_dos();
        for (ventas, ahora) in [(9000, 92.0), (-1, 190.0), (MAX_VENTAS + 1, 190.0)] {
            assert_eq!(leer(&reportar(&mut s4, "ana", [ventas, 0], [0, 0], true, ahora), 0).1["err"], "resultado_invalido");
        }
        let corto = s4.recibir("ana", r#"{"t":"result","mine":[5],"theirs":[1],"won":true}"#, 190.0);
        assert_eq!(leer(&corto, 0).1["err"], "resultado_invalido");
        assert_eq!(leer(&reportar(&mut s4, "caro", [1, 1], [0, 0], true, 190.0), 0).1["err"], "sin_sala");
    }
}
