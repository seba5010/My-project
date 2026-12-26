using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Tercera ronda: pelea en tiempo real. Cada equipo mueve a su chef y manda su estado; el que pega avisa el golpe,
    /// el que lo recibe descuenta su vida, y el anfitrión decide el final para que los dos vean al mismo ganador.
    /// </summary>
    public sealed partial class Junta3UI
    {
        private const float Px = 118f;          // píxeles de interfaz por paso de la arena
        private const float AltoChef = 470f;
        private const float CentroEnPiso = -95f; // altura del centro del dibujo cuando pisa el suelo
        private const float Zancada = 2.1f;     // lo que avanza un chef en un paso completo
        private const float PasoFijo = 1f / 60f;
        private const float CadaEnvio = 0.05f, EnvioMinimo = 0.025f;

        /// <summary>La revisión automática lo activa para que el chef propio pelee solo.</summary>
        internal static bool PeleaAutomatica;

        private bool _peleando;
        private float _tiempoPelea;
        private readonly Queue<ChefVsChefPunchPayload> _mensajesPelea = new Queue<ChefVsChefPunchPayload>();
        private static readonly Dictionary<string, AudioClip> Golpes = new Dictionary<string, AudioClip>();

        /// <summary>Un chef en pantalla con sus reglas, su sombra y su barra.</summary>
        private sealed class Luchador
        {
            public Peleador Reglas;
            public Junta3Chef Dibujo;
            public RectTransform Sombra;
            public Image Escudo;
            public Barra Vida;
            public EstadoPelea EstadoAntes;
            public int CadenaAntes;
            public float Rojo;       // segundos de destello rojo que quedan
            public float Giro;
            public float UltimoGolpe = -9f;
            public CartelCombo Combo;
            public Image Fuego;
            public bool EnAireAntes;
            public float ProximoFantasma;
        }

        internal static void Efecto(string nombre, float volumen = 1f)
        {
            if (!Golpes.TryGetValue(nombre, out var clip)) Golpes[nombre] = clip = Resources.Load<AudioClip>("SFX/VS/vs_" + nombre);
            if (clip != null && AudioManager.Instance != null) AudioManager.Instance.PlaySFX(clip, volumen);
        }

        private IEnumerator Pelear()
        {
            _peleando = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            yield return RomperTableros();
            yield return VsPresentacion.Mostrar(_raiz, LadoYo, LadoRival, "RONDA 3 · ¡PELEA!", $"Van {_vs.RondasLocal} a {_vs.RondasRival}. Esto se arregla a golpes");

            var escena = Imagen("Pelea", _raiz, null, new Color(0.10f, 0.05f, 0.03f), Vector2.zero, Vector2.zero);
            escena.raycastTarget = true;
            Estirar(escena.rectTransform);
            var mundo = Vacio("Mundo", escena.rectTransform);
            Escenario(mundo);

            // El anfitrión siempre parte a la izquierda, para que los dos equipos vean la misma arena.
            int lado = _conRival && !_soyAnfitrion ? 1 : -1;
            var sombraYo = Sombra(mundo);
            var sombraOtro = Sombra(mundo);
            var otro = CrearLuchador(mundo, _rival.Personaje, TrajeDeChef(_rival.Traje), -lado, sombraOtro);
            var yo = CrearLuchador(mundo, _miPersonaje, _miTraje, lado, sombraYo);

            CrearPantalla(escena.rectTransform);
            var hud = Vacio("Marcadores", escena.rectTransform);
            yo.Vida = CrearBarra(hud, lado, _miNombre, _miPersonaje, _miTraje);
            otro.Vida = CrearBarra(hud, -lado, _rival.Nombre, _rival.Personaje, TrajeDeChef(_rival.Traje));
            yo.Combo = CrearCombo(hud, lado);
            otro.Combo = CrearCombo(hud, -lado);
            var reloj = CrearReloj(hud, _bolsa.Monto > 0 ? TextoPozo : "RONDA FINAL");
            var anuncio = CrearAnuncio(hud);
            var controles = new ControlesPelea(hud);
            var iaRival = new RivalPelea(_semilla ^ 0x51ED270B);
            var iaPropia = new RivalPelea(_semilla ^ 0x2F6E2B1);

            // Entran corriendo y se miden.
            StartCoroutine(Anunciar(anuncio, "¡LISTOS!", 1f));
            yo.Dibujo.Actuar(-lado, true, false);
            otro.Dibujo.Actuar(lado, true, false);
            yield return Animar(1f, t =>
            {
                float s = 1f - (1f - t) * (1f - t);
                yo.Dibujo.Rect.anchoredPosition = new Vector2(Mathf.Lerp(lado * 1150f, yo.Reglas.X * Px, s), CentroEnPiso);
                otro.Dibujo.Rect.anchoredPosition = new Vector2(Mathf.Lerp(-lado * 1150f, otro.Reglas.X * Px, s), CentroEnPiso);
                Pisar(yo);
                Pisar(otro);
            });
            StartCoroutine(Anunciar(anuncio, "¡A PELEAR!", 0.7f));
            Efecto("choque", 0.7f);

            _tiempoPelea = PeleaLogica.Segundos;
            float sobra = 0f, congelado = 0f, sacudida = 0f, desdeEnvio = 1f, espera = 0f;
            float objetivoX = otro.Reglas.X, objetivoY = 0f, objetivoVx = 0f;
            int misGolpes = 0, golpesVistos = 0;
            bool? gane = null;

            while (!gane.HasValue && !_rivalSeFue)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (PauseMenuUI.IsPaused && !_conRival) { yield return null; continue; }
                _tiempoPelea = Mathf.Max(0f, _tiempoPelea - dt);
                PintarReloj(reloj, _tiempoPelea);

                var control = PauseMenuUI.IsPaused ? default : controles.Leer();
                if (PeleaAutomatica) control = iaPropia.Decidir(dt, yo.Reglas, otro.Reglas);

                // Mensajes del otro equipo.
                while (_mensajesPelea.Count > 0)
                {
                    var m = _mensajesPelea.Dequeue();
                    if (m.over) { if (!_soyAnfitrion) gane = !m.hostWins; continue; }
                    objetivoX = Mathf.Clamp(m.x, -Peleador.Borde, Peleador.Borde);
                    objetivoY = Mathf.Clamp(m.y, 0f, 6f);
                    objetivoVx = Mathf.Clamp(m.vx, -12f, 12f);
                    otro.Reglas.VelY = m.vy;
                    otro.Reglas.Reflejar((EstadoPelea)Mathf.Clamp(m.state, 0, (int)EstadoPelea.Victoria), m.t, m.chain, m.face, m.hp, m.guard, m.safe);
                    if (m.hit <= golpesVistos) continue;
                    golpesVistos = m.hit;
                    var golpe = new GolpePelea { Dano = Mathf.Clamp(m.damage, 0, 15), Empuje = Mathf.Clamp(m.push, 0f, 9f), Aturde = Mathf.Clamp(m.stun, 0f, 1f), Derriba = m.knock, Sube = Mathf.Clamp(m.lift, 0f, 12f) };
                    otro.Reglas.Combo = Mathf.Clamp(m.combo, 0, 30);
                    Impacto(mundo, otro, yo, golpe, yo.Reglas.Recibir(golpe, yo.Reglas.X >= objetivoX ? 1 : -1), ref congelado, ref sacudida);
                    desdeEnvio = 1f;
                }

                GolpePelea? pegue = null;
                if (congelado > 0f) congelado -= dt;
                else
                {
                    sobra += dt;
                    while (sobra >= PasoFijo)
                    {
                        sobra -= PasoFijo;
                        yo.Reglas.Avanzar(PasoFijo, control, otro.Reglas.X);
                        controles.Tomar();
                        control.Saltar = control.Puno = control.Patada = control.Carrera = false;
                        if (_conRival)
                        {
                            // El otro chef llega a saltos por la red: se lo lleva suave hacia donde va.
                            objetivoX = Mathf.Clamp(objetivoX + objetivoVx * PasoFijo, -Peleador.Borde, Peleador.Borde);
                            otro.Reglas.X = Mathf.Lerp(otro.Reglas.X, objetivoX, 0.30f);
                            otro.Reglas.Y = Mathf.Lerp(otro.Reglas.Y, objetivoY, 0.40f);
                            otro.Reglas.Tiempo += PasoFijo;
                        }
                        else
                        {
                            otro.Reglas.Avanzar(PasoFijo, iaRival.Decidir(PasoFijo, otro.Reglas, yo.Reglas), yo.Reglas.X);
                            if (otro.Reglas.Conecta(yo.Reglas, out var suyo))
                                Impacto(mundo, otro, yo, suyo, yo.Reglas.Recibir(suyo, otro.Reglas.Mira), ref congelado, ref sacudida);
                        }
                        if (yo.Reglas.Conecta(otro.Reglas, out var mio))
                        {
                            if (_conRival) pegue = mio;
                            var r = _conRival ? Prever(otro.Reglas, mio, yo.Reglas.Mira) : otro.Reglas.Recibir(mio, yo.Reglas.Mira);
                            Impacto(mundo, yo, otro, mio, r, ref congelado, ref sacudida);
                        }
                    }
                }

                if (_conRival)
                {
                    desdeEnvio += dt;
                    bool cambio = yo.Reglas.Estado != yo.EstadoAntes || yo.Reglas.Cadena != yo.CadenaAntes;
                    if (pegue.HasValue || desdeEnvio >= CadaEnvio || (cambio && desdeEnvio >= EnvioMinimo))
                    {
                        if (pegue.HasValue) misGolpes++;
                        MandarEstado(yo.Reglas, misGolpes, pegue);
                        desdeEnvio = 0f;
                    }
                }

                bool termino = _tiempoPelea <= 0f || yo.Reglas.Vida <= 0 || otro.Reglas.Vida <= 0;
                if (termino && !gane.HasValue)
                {
                    espera += dt;
                    // Quien no es anfitrión espera la decisión; si no llega en 20 s usa la misma cuenta.
                    if (!_conRival || _soyAnfitrion || espera > 20f)
                    {
                        gane = PeleaLogica.GanaLocal(yo.Reglas.Vida, otro.Reglas.Vida, Sumar(_vs.VentasPorRondaLocal), Sumar(_vs.VentasPorRondaRival), _semilla, _soyAnfitrion);
                        if (_conRival && _soyAnfitrion)
                            Enviar(NetworkPacketType.ChefVsChefPunch, new ChefVsChefPunchPayload { over = true, hostWins = gane.Value });
                    }
                }

                Pintar(mundo, yo, dt);
                Pintar(mundo, otro, dt);
                PintarAmbiente(yo, dt);
                sacudida = Mathf.Max(0f, sacudida - dt * 2.6f);
                Encuadrar(mundo, yo, otro, sacudida);
                yield return null;
            }

            _abandono = !gane.HasValue;
            bool victoria = gane ?? true;
            bool nocaut = !_abandono && _tiempoPelea > 0f;
            _tiempoPelea = 0f;
            if (_suspenso != null && nocaut) _suspenso.Stop();
            _vs.ResolverDesempate(victoria);
            Reportar();
            controles.Mostrar(false);

            // Final en cámara lenta.
            var ganador = victoria ? yo : otro;
            var perdedor = victoria ? otro : yo;
            StartCoroutine(Anunciar(anuncio, _abandono ? "EL OTRO CHEF SE FUE" : nocaut ? (ganador.Reglas.Vida >= Peleador.VidaMaxima ? "¡NOCAUT PERFECTO!" : "¡NOCAUT!") : "¡SE ACABÓ EL TIEMPO!", 2.2f));
            if (nocaut)
            {
                Efecto("nocaut");
                if ((_conRival && perdedor == otro) || perdedor.Reglas.Estado != EstadoPelea.Golpeado || !perdedor.Reglas.EnElAire)
                {
                    // El estado final del otro pudo no haber llegado: igual sale volando.
                    perdedor.Reglas.Reflejar(EstadoPelea.Guardia, 0f, 0, perdedor.Reglas.Mira, 1, 100f, false);
                    perdedor.Reglas.Recibir(new GolpePelea { Dano = 5, Empuje = 6f, Aturde = 1f, Derriba = true }, ganador.Reglas.X <= perdedor.Reglas.X ? 1 : -1);
                }
                StartCoroutine(Destellar(escena.rectTransform));
                _sombra = 1.6f;
                _rayas = 1.4f;
            }
            for (float t = 0f; t < 2.8f; t += Time.unscaledDeltaTime)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * (nocaut && t < 1.1f ? 0.35f : 1f);
                _euforia = 1f;
                if (t > 1.2f && ganador.Reglas.Estado != EstadoPelea.Victoria)
                {
                    ganador.Reglas.Celebrar();
                    ganador.Dibujo.Celebrar();
                }
                ganador.Reglas.Avanzar(dt, default, perdedor.Reglas.X);
                if (nocaut) perdedor.Reglas.Avanzar(dt, default, ganador.Reglas.X);
                Pintar(mundo, yo, dt);
                Pintar(mundo, otro, dt);
                PintarAmbiente(yo, dt);
                Encuadrar(mundo, yo, otro, nocaut ? Mathf.Clamp01(0.8f - t) : 0f);
                yield return null;
            }
            Destroy(escena.gameObject);
            _peleando = false;
        }

        /// <summary>Lo que se muestra al pegarle al otro equipo mientras llega su respuesta.</summary>
        private static ResultadoGolpe Prever(Peleador rival, GolpePelea g, int direccion)
        {
            if (rival.Estado == EstadoPelea.Defensa && rival.Mira == -direccion) return ResultadoGolpe.Bloqueado;
            return rival.Vida <= g.Dano ? ResultadoGolpe.Nocaut : g.Derriba ? ResultadoGolpe.Derribo : ResultadoGolpe.Golpe;
        }

        private static void MandarEstado(Peleador p, int golpes, GolpePelea? g)
        {
            var m = new ChefVsChefPunchPayload
            {
                x = p.X, y = p.Y, vx = p.VelX, vy = p.VelY, t = p.Tiempo, face = p.Mira, state = (int)p.Estado, chain = p.Cadena,
                hp = p.Vida, guard = p.Guardia, safe = p.Protegido
            };
            if (g.HasValue)
            {
                m.hit = golpes;
                m.damage = g.Value.Dano;
                m.push = g.Value.Empuje;
                m.stun = g.Value.Aturde;
                m.knock = g.Value.Derriba;
                m.lift = g.Value.Sube;
                m.combo = p.Combo;
            }
            Enviar(NetworkPacketType.ChefVsChefPunch, m);
        }

        public void GolpeRival(ChefVsChefPunchPayload p)
        {
            if (p == null || float.IsNaN(p.x) || float.IsNaN(p.y) || _mensajesPelea.Count > 400) return;
            _mensajesPelea.Enqueue(p);
        }

        // ---------- Golpes en pantalla ----------

        internal static IEnumerator Onda(RectTransform padre, Vector2 lugar, float medida)
        {
            var onda = Imagen("Onda", padre, VsEfectos.Anillo, Color.white, lugar, Vector2.one * medida);
            yield return Animar(0.3f, t =>
            {
                if (onda == null) return;
                onda.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, Mathf.Sqrt(t));
                onda.color = new Color(1f, 0.95f, 0.8f, 0.8f * (1f - t));
            });
            if (onda != null) Destroy(onda.gameObject);
        }

        private static IEnumerator Estela(RectTransform mundo, Luchador l, float medida, Vector2 desde, Vector2 hasta, float giro)
        {
            float mira = l.Reglas.Mira;
            var estela = Imagen("Estela", mundo, VsEfectos.Estela, Color.white, Vector2.zero, Vector2.one * medida);
            estela.rectTransform.localScale = new Vector3(mira, 1f, 1f);
            yield return Animar(0.17f, t =>
            {
                if (estela == null || l.Dibujo == null) return;
                Vector2 lugar = Vector2.Lerp(desde, hasta, t);
                estela.rectTransform.anchoredPosition = l.Dibujo.Rect.anchoredPosition + new Vector2(lugar.x * mira, lugar.y);
                estela.rectTransform.localRotation = Quaternion.Euler(0f, 0f, mira * Mathf.Lerp(giro, -giro * 0.4f, t));
                estela.color = new Color(1f, 1f, 1f, t < 0.25f ? t * 4f : (1f - t) / 0.75f);
            });
            if (estela != null) Destroy(estela.gameObject);
        }

        private static IEnumerator Destellar(RectTransform escena)
        {
            var luz = Imagen("Destello", escena, null, Color.white, Vector2.zero, Vector2.zero);
            Estirar(luz.rectTransform);
            yield return Animar(0.5f, t => { if (luz != null) luz.color = new Color(1f, 1f, 1f, 0.9f * (1f - t) * (1f - t)); });
            if (luz != null) Destroy(luz.gameObject);
        }

        // ---------- Dibujo de los chefs ----------

        private static RectTransform Vacio(string nombre, Transform padre)
        {
            var rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(padre, false);
            Estirar(rt);
            return rt;
        }

        private static RectTransform Sombra(RectTransform mundo) =>
            Imagen("Sombra", mundo, VsEfectos.Brillo, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, new Vector2(330f, 80f)).rectTransform;

        private static Luchador CrearLuchador(RectTransform mundo, string id, ScriptableObjects.CharacterOutfit traje, int lado, RectTransform sombra)
        {
            var l = new Luchador
            {
                Reglas = new Peleador { X = lado * 3f, Mira = -lado },
                Dibujo = Junta3Chef.Crear(mundo, id, traje, new Vector2(-lado, 0f), AltoChef),
                Sombra = sombra
            };
            l.Fuego = Imagen("Fuego", mundo, null, new Color(1f, 1f, 1f, 0f), Vector2.zero, new Vector2(400f, 533f));
            l.Fuego.transform.SetSiblingIndex(l.Dibujo.transform.GetSiblingIndex()); // detrás del chef
            l.Escudo = Imagen("Escudo", l.Dibujo.Rect.parent, VsEfectos.Brillo, Color.clear, Vector2.zero, new Vector2(250f, 520f));
            return l;
        }

        private static void Pisar(Luchador l)
        {
            Vector2 p = l.Dibujo.Rect.anchoredPosition;
            l.Sombra.anchoredPosition = new Vector2(p.x, Suelo);
        }

        private void Pintar(RectTransform mundo, Luchador l, float dt)
        {
            var p = l.Reglas;
            float duracion = Peleador.Duracion(p.Estado, p.Cadena), avance = Mathf.Clamp01(p.Tiempo / duracion);
            bool cambio = p.Estado != l.EstadoAntes || p.Cadena != l.CadenaAntes;
            if (cambio)
            {
                if (p.Atacando)
                {
                    Efecto("aire", 0.7f);
                    if (p.Estado == EstadoPelea.Puno) StartCoroutine(Estela(mundo, l, p.Cadena >= 3 ? 300f : 200f, new Vector2(40f, 20f), new Vector2(190f, 40f), p.Cadena == 2 ? -50f : 50f));
                    else if (p.Estado == EstadoPelea.Barrida) StartCoroutine(Estela(mundo, l, 340f, new Vector2(20f, -165f), new Vector2(230f, -165f), 12f));
                    else if (p.Estado == EstadoPelea.Gancho) StartCoroutine(Estela(mundo, l, 340f, new Vector2(90f, -90f), new Vector2(120f, 190f), 95f));
                    else if (p.Estado == EstadoPelea.Remate) StartCoroutine(Estela(mundo, l, 430f, new Vector2(-60f, 40f), new Vector2(240f, 70f), 60f));
                    else if (p.Estado == EstadoPelea.Patada) StartCoroutine(Estela(mundo, l, 320f, new Vector2(20f, -120f), new Vector2(210f, 0f), -70f));
                    else StartCoroutine(Estela(mundo, l, 320f, new Vector2(30f, 40f), new Vector2(180f, -90f), 60f));
                }
                l.EstadoAntes = p.Estado;
                l.CadenaAntes = p.Cadena;
            }

            // Sin hoja de pelea, el cuerpo entero hace el gesto: se inclina, se estira y avanza.
            float mira = p.Mira, giro = 0f, ancho = 1f, alto = 1f;
            Vector2 corre = Vector2.zero;
            bool camina = false;
            PosePelea pose = PosePelea.Guardia;
            float cuadro = avance;
            float golpe = Mathf.Sin(Mathf.Clamp01(p.Tiempo / Mathf.Min(duracion, 0.28f)) * Mathf.PI);
            switch (p.Estado)
            {
                case EstadoPelea.Guardia:
                    cuadro = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f);
                    float respira = Mathf.Sin(Time.unscaledTime * 8f + mira);
                    alto = 1f + 0.018f * respira;
                    ancho = 1f - 0.012f * respira;
                    break;
                case EstadoPelea.Caminar:
                    camina = true;
                    cuadro = Mathf.Repeat(p.X * mira / Zancada, 1f); // va con lo que avanza: no resbala, y retrocede al revés
                    giro = p.VelX * mira > 0f ? -5f : 5f;
                    break;
                case EstadoPelea.Carrera:
                    camina = true;
                    cuadro = Mathf.Repeat(p.X * mira / (Zancada * 1.6f), 1f);
                    giro = p.VelX * mira > 0f ? -16f : 12f;
                    break;
                case EstadoPelea.Agachado:
                    pose = PosePelea.Agachado;
                    cuadro = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f);
                    alto = 0.74f;
                    ancho = 1.08f;
                    corre.y = -54f;
                    break;
                case EstadoPelea.Barrida:
                    pose = PosePelea.Barrida;
                    alto = 0.72f;
                    giro = 34f * golpe;
                    corre = new Vector2(70f * golpe, -58f);
                    break;
                case EstadoPelea.Gancho:
                    pose = PosePelea.Gancho;
                    giro = 14f * golpe;
                    alto = 1f + 0.16f * golpe;
                    corre = new Vector2(40f, 60f) * golpe;
                    break;
                case EstadoPelea.Remate:
                    pose = PosePelea.Remate;
                    giro = 26f * golpe;
                    ancho = Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(avance * Mathf.PI * 2f)));
                    corre = new Vector2(80f, 40f) * golpe;
                    break;
                case EstadoPelea.Salto:
                    pose = PosePelea.Salto;
                    cuadro = p.VelY > 4f ? 0.3f : p.VelY > -4f ? 0.6f : 0.9f;
                    alto = 1f + 0.10f * Mathf.Clamp01(Mathf.Abs(p.VelY) / 10f);
                    ancho = 2f - alto;
                    giro = -6f;
                    break;
                case EstadoPelea.Puno:
                    pose = PosePelea.Puno;
                    giro = -(p.Cadena >= 3 ? 26f : 15f) * golpe;
                    corre.x = (p.Cadena >= 3 ? 75f : 48f) * golpe;
                    ancho = 1f + 0.08f * golpe;
                    break;
                case EstadoPelea.Patada:
                    pose = PosePelea.Patada;
                    giro = 30f * Mathf.Sin(avance * Mathf.PI);
                    corre = new Vector2(65f, 22f) * Mathf.Sin(avance * Mathf.PI);
                    break;
                case EstadoPelea.PatadaAerea:
                    pose = PosePelea.PatadaAerea;
                    giro = Mathf.Lerp(0f, 52f, Mathf.Clamp01(p.Tiempo * 9f));
                    break;
                case EstadoPelea.Defensa:
                    pose = PosePelea.Defensa;
                    cuadro = Mathf.Clamp01(p.Tiempo * 5f) * 0.7f;
                    alto = 0.93f;
                    ancho = 1.03f;
                    corre = new Vector2(-14f, -14f);
                    giro = 5f;
                    break;
                case EstadoPelea.Golpeado:
                    pose = p.EnElAire && p.Tiempo > 0.06f ? PosePelea.Volando : PosePelea.Golpeado;
                    giro = p.EnElAire ? Mathf.Lerp(20f, 88f, Mathf.Clamp01(p.Tiempo * 2.4f)) : 20f * (1f - Mathf.Clamp01(p.Tiempo / 0.5f));
                    corre.x = -20f;
                    break;
                case EstadoPelea.Caido:
                    pose = PosePelea.Caido;
                    cuadro = Mathf.Clamp(p.Tiempo * 2f, 0.5f, 0.99f);
                    giro = 88f;
                    corre.y = -120f;
                    break;
                case EstadoPelea.Victoria:
                    pose = PosePelea.Victoria;
                    corre.y = 26f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
                    break;
            }
            if (l.Dibujo.TieneHojaPelea)
            {
                // El dibujo ya trae el gesto: solo quedan la respiración, el rebote al andar y el festejo.
                if (camina) pose = PosePelea.Caminar;
                giro = p.Estado == EstadoPelea.Carrera ? giro * 0.6f : 0f;
                if (p.Estado != EstadoPelea.Guardia && p.Estado != EstadoPelea.Agachado) ancho = alto = 1f;
                else if (p.Estado == EstadoPelea.Agachado) { ancho = 1f; alto = 1f + 0.012f * Mathf.Sin(Time.unscaledTime * 8f); }
                corre = p.Estado == EstadoPelea.Victoria ? corre : camina ? new Vector2(0f, 9f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 15f))) : Vector2.zero;
                camina = false;
            }
            if (p.Estado != EstadoPelea.Victoria) l.Dibujo.Actuar(p.Mira, camina, false);
            if (!camina) l.Dibujo.Pose(pose, cuadro);
            l.Giro = Mathf.Lerp(l.Giro, giro, 1f - Mathf.Exp(-34f * dt));
            var rt = l.Dibujo.Rect;
            rt.anchoredPosition = new Vector2(p.X * Px + corre.x * mira, CentroEnPiso + p.Y * Px + corre.y);
            rt.localRotation = Quaternion.Euler(0f, 0f, l.Giro * mira);
            rt.localScale = new Vector3(ancho, alto, 1f);

            l.Rojo = Mathf.Max(0f, l.Rojo - dt);
            var tinte = Color.Lerp(Color.white, new Color(1f, 0.42f, 0.36f), l.Rojo / 0.22f);
            // Recién levantado parpadea: todavía no se le puede pegar.
            tinte.a = p.Protegido && p.Estado != EstadoPelea.Caido && p.Estado != EstadoPelea.Victoria && Mathf.Repeat(Time.unscaledTime, 0.16f) < 0.07f ? 0.25f : 1f;
            l.Dibujo.Imagen.color = tinte;

            l.Sombra.anchoredPosition = new Vector2(p.X * Px, Suelo);
            l.Sombra.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, p.Y / 2.5f);
            float escudo = p.Estado == EstadoPelea.Defensa ? 0.20f + 0.28f * p.Guardia / Peleador.GuardiaMaxima : 0f;
            l.Escudo.color = new Color(0.45f, 0.80f, 1f, Mathf.MoveTowards(l.Escudo.color.a, escudo, dt * 6f));
            l.Escudo.rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(105f * mira, -10f);

            PintarRastro(mundo, l, cambio, dt);
            PintarBarra(l, dt);
            PintarCombo(l.Combo, l);
        }

        /// <summary>La cámara sigue a los dos chefs, se acerca cuando están juntos y tiembla con los golpes.</summary>
        private static void Encuadrar(RectTransform mundo, Luchador a, Luchador b, float sacudida)
        {
            float medio = (a.Reglas.X + b.Reglas.X) * 0.5f, lejos = Mathf.Abs(a.Reglas.X - b.Reglas.X);
            bool tactil = ControlesPelea.EsTactil;
            float zoom = Mathf.Lerp(1.10f, 1f, Mathf.InverseLerp(2f, 8f, lejos)) * (tactil ? 0.86f : 1f);
            zoom += 0.07f * sacudida; // los golpes fuertes acercan la cámara
            float actual = Mathf.Lerp(mundo.localScale.x, zoom, sacudida > 0.3f ? 0.25f : 0.07f);
            mundo.localScale = Vector3.one * actual;
            float x = Mathf.Lerp(mundo.anchoredPosition.x, Mathf.Clamp(-medio * Px * 0.75f, -400f, 400f), 0.10f);
            // Con pad, la arena sube para que los botones no tapen a los chefs.
            mundo.anchoredPosition = new Vector2(x, tactil ? 120f : (actual - 1f) * 230f) + Random.insideUnitCircle * (sacudida * sacudida * 42f);
        }
    }
}
