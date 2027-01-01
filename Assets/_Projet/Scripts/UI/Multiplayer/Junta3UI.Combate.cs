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
        internal const float Px = 118f;          // píxeles de interfaz por paso de la arena
        internal const float AltoChef = 470f;
        internal const float CentroEnPiso = -95f; // altura del centro del dibujo cuando pisa el suelo
        private const float Zancada = 2.1f;     // lo que avanza un chef en un paso completo
        internal const float PasoFijo = 1f / 60f;
        private const float CadaEnvio = 0.05f, EnvioMinimo = 0.025f;

        /// <summary>La revisión automática lo activa para que el chef propio pelee solo.</summary>
        internal static bool PeleaAutomatica;

        private bool _peleando;
        private float _tiempoPelea;
        private int _asaltoActual = 1;
        private int _asaltosLocal;
        private int _asaltosRival;
        private int _asaltosAntesRonda4Local;
        private int _asaltosAntesRonda4Rival;
        internal int AsaltosLocal => _asaltosLocal;
        internal int AsaltosRival => _asaltosRival;
        private ResultadoAsalto? _resultadoAsalto;
        private readonly Queue<ChefVsChefPunchPayload> _mensajesPelea = new Queue<ChefVsChefPunchPayload>();
        private static readonly Dictionary<string, AudioClip> Golpes = new Dictionary<string, AudioClip>();
        private ArenaPelea _arena;

        /// <summary>Un chef en pantalla con sus reglas, su sombra y su barra.</summary>
        internal sealed class Luchador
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

        private sealed class EscenaPelea
        {
            public bool SoloPelea;
            public int Lado;
            public Image Escena;
            public RectTransform Mundo;
            public Luchador Yo;
            public Luchador Otro;
            public Image[] MarcasYo;
            public Image[] MarcasOtro;
            public RelojPelea Reloj;
            public Text RotuloReloj;
            public Anuncio Anuncio;
            public ControlesPelea Controles;
        }

        private EscenaPelea ArmarEscenaPelea(bool soloPelea, string rotuloPersonalizado = null, int rondaInicial = 1)
        {
            _peleando = true;
            _asaltosLocal = 0;
            _asaltosRival = 0;
            _asaltoActual = 1;
            _tiempoPelea = PeleaLogica.Segundos;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);

            _arena = new ArenaPelea(this, _semilla, _miPersonaje, _rival.Personaje, _escenario, _esDeDia, _fondoExtra, _extra == null || _extra.Publico);
            var escena = Imagen("Pelea", _raiz, null, new Color(0.10f, 0.05f, 0.03f), Vector2.zero, Vector2.zero);
            escena.raycastTarget = true;
            Estirar(escena.rectTransform);
            var mundo = Vacio("Mundo", escena.rectTransform);
            _arena.Escenario(mundo, rondaInicial);

            // El anfitrión siempre parte a la izquierda, para que los dos equipos vean la misma arena.
            int lado = _conRival && !_soyAnfitrion ? 1 : -1;
            var sombraYo = Sombra(mundo);
            var sombraOtro = Sombra(mundo);
            var otro = CrearLuchador(mundo, _rival.Personaje, TrajeDeChef(_rival.Traje), -lado, sombraOtro);
            var yo = CrearLuchador(mundo, _miPersonaje, _miTraje, lado, sombraYo);

            // Si vienen de romper los tableros, ya les cayó el rayo.
            yo.Dibujo.Transformado = otro.Dibujo.Transformado = !soloPelea;
            yo.Dibujo.Rect.anchoredPosition = new Vector2(lado * 1150f, CentroEnPiso);
            otro.Dibujo.Rect.anchoredPosition = new Vector2(-lado * 1150f, CentroEnPiso);
            Pisar(yo);
            Pisar(otro);

            _arena.CrearPantalla(escena.rectTransform);
            var hud = Vacio("Marcadores", escena.rectTransform);
            yo.Vida = CrearBarra(hud, lado, _miNombre, _miPersonaje, _miTraje);
            otro.Vida = CrearBarra(hud, -lado, _rival.Nombre, _rival.Personaje, TrajeDeChef(_rival.Traje));
            Image[] marcasYo = soloPelea ? CrearMarcasAsalto(yo.Vida, lado) : null;
            Image[] marcasOtro = soloPelea ? CrearMarcasAsalto(otro.Vida, -lado) : null;
            yo.Combo = CrearCombo(hud, lado);
            otro.Combo = CrearCombo(hud, -lado);
            string rotuloInicial = _bolsa.Monto > 0 ? TextoPozo : (!string.IsNullOrEmpty(rotuloPersonalizado) ? rotuloPersonalizado : (soloPelea ? "ASALTO 1" : "RONDA FINAL"));
            var reloj = CrearReloj(hud, rotuloInicial);
            PintarReloj(reloj, _tiempoPelea);
            var rotuloReloj = hud.Find("Ronda")?.GetComponent<Text>();
            var anuncio = CrearAnuncio(hud);
            var controles = new ControlesPelea(hud);
            controles.Mostrar(false);

            // El vidrio roto sigue cayendo por delante de la escena de pelea.
            var rota = _raiz.Find("PantallaRota");
            if (rota != null) rota.SetAsLastSibling();

            return new EscenaPelea
            {
                SoloPelea = soloPelea,
                Lado = lado,
                Escena = escena,
                Mundo = mundo,
                Yo = yo,
                Otro = otro,
                MarcasYo = marcasYo,
                MarcasOtro = marcasOtro,
                Reloj = reloj,
                RotuloReloj = rotuloReloj,
                Anuncio = anuncio,
                Controles = controles
            };
        }

        private IEnumerator Pelear(EscenaPelea armada = null)
        {
            if (armada == null)
            {
                bool esSoloPelea = _vs.Modo == ModoVs.SoloPelea;
                _musica?.PrepararPelea();
                if (!esSoloPelea)
                {
                    _cancionDuelo = Random.Range(1, 4);
                    if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
                    yield return RomperTableros();
                    armada = ArmarEscenaPelea(false, null, _vs.Ronda);
                    _musica?.Entrada(_cancionDuelo, MusicaVs.SegundosEntradaDuelo);
                    yield return VsPresentacion.Mostrar(_raiz, LadoYo, LadoRival, "RONDA 3 · ¡PELEA!", $"Van {_vs.RondasLocal} a {_vs.RondasRival}. Esto se arregla a golpes");
                }
                else
                {
                    armada = ArmarEscenaPelea(true);
                }
            }

            bool soloPelea = armada.SoloPelea;
            int lado = armada.Lado;
            var escena = armada.Escena;
            var mundo = armada.Mundo;
            var yo = armada.Yo;
            var otro = armada.Otro;
            var marcasYo = armada.MarcasYo;
            var marcasOtro = armada.MarcasOtro;
            var reloj = armada.Reloj;
            var rotuloReloj = armada.RotuloReloj;
            var anuncio = armada.Anuncio;
            var controles = armada.Controles;
            controles.Mostrar(true);
            var iaRival = new RivalPelea(_semilla ^ 0x51ED270B, nivelRing ?? 1);
            var iaPropia = new RivalPelea(_semilla ^ 0x2F6E2B1);

            bool yaDecidio = false;
            bool finPartida = false;
            while (!_rivalSeFue && !finPartida)
            {
                yield return JugarAsalto(_asaltoActual, soloPelea, lado, escena, mundo, yo, otro, reloj, rotuloReloj, anuncio, controles, iaRival, iaPropia);
                var res = _rivalSeFue ? ResultadoAsalto.GanaLocal : (_resultadoAsalto ?? ResultadoAsalto.Empate);

                if (soloPelea)
                {
                    DesempateVs.SiguienteAsaltoPuraPelea(ref _asaltosLocal, ref _asaltosRival, res, _asaltoActual, out bool finPeleaNormal, out bool hayEmpatePartida);
                    PintarMarcasAsalto(marcasYo, _asaltosLocal);
                    PintarMarcasAsalto(marcasOtro, _asaltosRival);
                    PintarMarcador();
                    finPartida = _rivalSeFue || finPeleaNormal;
                    if (finPartida)
                    {
                        _abandono = _rivalSeFue;
                        _asaltosAntesRonda4Local = _asaltosLocal;
                        _asaltosAntesRonda4Rival = _asaltosRival;
                        if (_rivalSeFue)
                        {
                            _vs.ResolverResultadoFinal(ResultadoAsalto.GanaLocal);
                            Reportar();
                        }
                        else if (hayEmpatePartida)
                        {
                            _vs.ResolverResultadoFinal(ResultadoAsalto.Empate);
                        }
                        else
                        {
                            _vs.ResolverResultadoFinal(_asaltosLocal > _asaltosRival ? ResultadoAsalto.GanaLocal : ResultadoAsalto.GanaRival);
                            Reportar();
                        }
                        yaDecidio = true;
                        controles.Mostrar(false);
                    }
                }
                else
                {
                    finPartida = true;
                    _abandono = _rivalSeFue;
                    _resultadoRonda3 = res;
                    _vs.ResolverResultadoFinal(res);
                    if (_rivalSeFue || res != ResultadoAsalto.Empate) Reportar();
                    yaDecidio = true;
                    controles.Mostrar(false);
                }

                bool nocaut = !_abandono && res != ResultadoAsalto.Empate && _tiempoPelea > 0f;
                yield return FinalAsalto(escena, mundo, yo, otro, anuncio, res, nocaut, finPartida);
                if (!finPartida) _asaltoActual++;
            }

            if (!yaDecidio)
            {
                _abandono = true;
                _vs.ResolverResultadoFinal(ResultadoAsalto.GanaLocal);
                Reportar();
            }
            Destroy(escena.gameObject);
            _peleando = false;
        }

        private IEnumerator PelearRonda4()
        {
            _musica?.PrecargarDesempate();
            var armada = ArmarEscenaPelea(false, "DESEMPATE FINAL", 4);
            _asaltosLocal = _asaltosAntesRonda4Local;
            _asaltosRival = _asaltosAntesRonda4Rival;
            armada.Yo.Dibujo.Transformado = armada.Otro.Dibujo.Transformado = true;
            _musica?.EntradaDesempate(MusicaVs.SegundosEntradaDuelo);
            yield return VsPresentacion.Mostrar(_raiz, LadoYo, LadoRival, "RONDA 4 · DESEMPATE FINAL", "Aquí se define todo");
            if (_rivalSeFue)
            {
                _musica?.Apagar(MusicaVs.CorteNocaut);
                Destroy(armada.Escena.gameObject);
                _peleando = false;
                _abandono = true;
                _vs.ResolverResultadoFinal(ResultadoAsalto.GanaLocal);
                CerrarApuestaSegunResultado();
                yield break;
            }
            if (_empatePorAcuerdo)
            {
                _musica?.Apagar(MusicaVs.CorteNocaut);
                Destroy(armada.Escena.gameObject);
                _peleando = false;
                _vs.ResolverResultadoFinal(ResultadoAsalto.Empate);
                Reportar();
                yield break;
            }

            armada.Controles.Mostrar(true);
            var iaRival = new RivalPelea(_semilla ^ 0x51ED270B ^ 0x4F1BBCDC, nivelRing ?? 1);
            var iaPropia = new RivalPelea(_semilla ^ 0x2F6E2B1 ^ 0x4F1BBCDC);
            yield return JugarAsalto(4, false, armada.Lado, armada.Escena, armada.Mundo, armada.Yo, armada.Otro, armada.Reloj, armada.RotuloReloj, armada.Anuncio, armada.Controles, iaRival, iaPropia, esRonda4: true);

            var res = _rivalSeFue ? ResultadoAsalto.GanaLocal : (_resultadoAsalto ?? ResultadoAsalto.Empate);
            _abandono = _rivalSeFue;
            _vs.ResolverResultadoFinal(res);
            armada.Controles.Mostrar(false);
            Reportar();

            bool nocaut = !_abandono && res != ResultadoAsalto.Empate && _tiempoPelea > 0f;
            yield return FinalAsalto(armada.Escena, armada.Mundo, armada.Yo, armada.Otro, armada.Anuncio, res, nocaut, true);
            Destroy(armada.Escena.gameObject);
            _peleando = false;
        }

        private IEnumerator JugarAsalto(int asalto, bool soloPelea, int lado, Image escena, RectTransform mundo, Luchador yo, Luchador otro,
            RelojPelea reloj, Text rotuloReloj, Anuncio anuncio, ControlesPelea controles, RivalPelea iaRival, RivalPelea iaPropia, bool esRonda4 = false)
        {
            _resultadoAsalto = null;
            _suspensoIniciado = false;
            _tiempoPelea = PeleaLogica.Segundos;
            _arena?.CambiarRonda(esRonda4 ? 4 : asalto);
            PintarReloj(reloj, _tiempoPelea);
            if (rotuloReloj != null && _bolsa.Monto <= 0)
            {
                if (esRonda4) rotuloReloj.text = "DESEMPATE FINAL";
                else if (soloPelea) rotuloReloj.text = asalto >= 3 ? "ASALTO FINAL" : $"ASALTO {asalto}";
            }

            if (asalto == 1 || esRonda4)
            {
                // Entran corriendo y se miden.
                StartCoroutine(Anunciar(anuncio, "¡LISTOS!", 1f));
                if (asalto == 1 && !esRonda4 && anuncio?.Texto != null)
                    StartCoroutine(MostrarSubtituloEscenario((RectTransform)anuncio.Texto.transform.parent, NombreEscenario()));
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
                yo.Dibujo.Actuar(-lado, false, false);
                otro.Dibujo.Actuar(lado, false, false);
                if (soloPelea && !esRonda4) yield return Transformar(mundo, yo.Sombra, lado < 0 ? yo.Dibujo : otro.Dibujo, lado < 0 ? otro.Dibujo : yo.Dibujo, 2f * (CentroEnPiso - Suelo));
            }
            else
            {
                ReiniciarLuchador(yo, lado);
                ReiniciarLuchador(otro, -lado);
                yo.Dibujo.Actuar(-lado, false, false);
                otro.Dibujo.Actuar(lado, false, false);
                yo.Dibujo.Pose(PosePelea.Guardia, 0f);
                otro.Dibujo.Pose(PosePelea.Guardia, 0f);
                yo.Dibujo.Rect.anchoredPosition = new Vector2(yo.Reglas.X * Px, CentroEnPiso);
                otro.Dibujo.Rect.anchoredPosition = new Vector2(otro.Reglas.X * Px, CentroEnPiso);
                yo.Dibujo.Rect.localRotation = Quaternion.identity;
                otro.Dibujo.Rect.localRotation = Quaternion.identity;
                Pisar(yo);
                Pisar(otro);
                PintarBarra(yo, 0f);
                PintarBarra(otro, 0f);
                StartCoroutine(Anunciar(anuncio, asalto >= 3 ? "ASALTO FINAL" : $"ASALTO {asalto}", 1f));
                _musica?.Redoble(asalto, MusicaVs.SegundosCartelAsalto);
                yield return new WaitForSecondsRealtime(MusicaVs.SegundosCartelAsalto);
            }

            StartCoroutine(Anunciar(anuncio, "¡A PELEAR!", 0.7f));
            if (esRonda4) _musica?.Desempate();
            else _musica?.Pelea(soloPelea ? asalto : _cancionDuelo);
            Efecto("choque", 0.7f);

            float sobra = 0f, congelado = 0f, sacudida = 0f, desdeEnvio = 1f, espera = 0f;
            float objetivoX = otro.Reglas.X, objetivoY = 0f, objetivoVx = 0f;
            int misGolpes = 0, golpesVistos = 0;
            bool golpeDeOro = false;

            while (!_resultadoAsalto.HasValue && !_rivalSeFue)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                if (PauseMenuUI.IsPaused && !_conRival) { BilletePapel.Ritmo = 0f; yield return null; continue; }
                _tiempoPelea = Mathf.Max(0f, _tiempoPelea - dt);
                PintarReloj(reloj, _tiempoPelea);

                var control = PauseMenuUI.IsPaused ? default : controles.Leer();
                if (PeleaAutomatica) control = iaPropia.Decidir(dt, yo.Reglas, otro.Reglas);

                // Mensajes del otro equipo: descarta asaltos viejos y conserva en cola los futuros.
                int pendientes = _mensajesPelea.Count;
                while (pendientes-- > 0)
                {
                    var m = _mensajesPelea.Dequeue();
                    int f = m.fight <= 0 ? 1 : m.fight;
                    if (f < asalto) continue;
                    if (f > asalto) { _mensajesPelea.Enqueue(m); continue; }
                    if (m.over)
                    {
                        if (!_soyAnfitrion)
                            _resultadoAsalto = m.tie ? ResultadoAsalto.Empate : (m.hostWins ? ResultadoAsalto.GanaRival : ResultadoAsalto.GanaLocal);
                        break;
                    }
                    objetivoX = Mathf.Clamp(m.x, -Peleador.Borde, Peleador.Borde);
                    objetivoY = Mathf.Clamp(m.y, 0f, 6f);
                    objetivoVx = Mathf.Clamp(m.vx, -12f, 12f);
                    otro.Reglas.VelY = m.vy;
                    otro.Reglas.Reflejar((EstadoPelea)Mathf.Clamp(m.state, 0, (int)EstadoPelea.Victoria), m.t, m.chain, m.face, m.hp, m.guard, m.safe);
                    AplicarPisoVidaQa(yo, otro, asalto, esRonda4);
                    if (m.hit <= golpesVistos) continue;
                    golpesVistos = m.hit;
                    var golpe = new GolpePelea { Dano = Mathf.Clamp(m.damage, 0, 15), Empuje = Mathf.Clamp(m.push, 0f, 9f), Aturde = Mathf.Clamp(m.stun, 0f, 1f), Derriba = m.knock, Sube = Mathf.Clamp(m.lift, 0f, 12f) };
                    otro.Reglas.Combo = Mathf.Clamp(m.combo, 0, 30);
                    var rRecibido = yo.Reglas.Recibir(golpe, yo.Reglas.X >= objetivoX ? 1 : -1);
                    AplicarPisoVidaQa(yo, otro, asalto, esRonda4);
                    if (rRecibido == ResultadoGolpe.Nocaut && GanadorForzadoAsalto(asalto, esRonda4) == 1)
                        rRecibido = golpe.Derriba ? ResultadoGolpe.Derribo : ResultadoGolpe.Golpe;
                    Impacto(mundo, otro, yo, golpe, rRecibido, ref congelado, ref sacudida);
                    if (golpeDeOro && rRecibido != ResultadoGolpe.Nada && rRecibido != ResultadoGolpe.Bloqueado && (!_conRival || _soyAnfitrion) && !_resultadoAsalto.HasValue)
                    {
                        _resultadoAsalto = ResultadoAsalto.GanaRival;
                        if (_conRival && _soyAnfitrion)
                            Enviar(NetworkPacketType.ChefVsChefPunch, new ChefVsChefPunchPayload { fight = asalto, over = true, hostWins = false, tie = false });
                    }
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
                            {
                                var rSuyo = yo.Reglas.Recibir(suyo, otro.Reglas.Mira);
                                AplicarPisoVidaQa(yo, otro, asalto, esRonda4);
                                if (rSuyo == ResultadoGolpe.Nocaut && GanadorForzadoAsalto(asalto, esRonda4) == 1)
                                    rSuyo = suyo.Derriba ? ResultadoGolpe.Derribo : ResultadoGolpe.Golpe;
                                Impacto(mundo, otro, yo, suyo, rSuyo, ref congelado, ref sacudida);
                                if (golpeDeOro && rSuyo != ResultadoGolpe.Nada && rSuyo != ResultadoGolpe.Bloqueado && !_resultadoAsalto.HasValue)
                                    _resultadoAsalto = ResultadoAsalto.GanaRival;
                            }
                        }
                        if (yo.Reglas.Conecta(otro.Reglas, out var mio))
                        {
                            if (_conRival) pegue = mio;
                            var r = _conRival ? Prever(otro.Reglas, mio, yo.Reglas.Mira) : otro.Reglas.Recibir(mio, yo.Reglas.Mira);
                            AplicarPisoVidaQa(yo, otro, asalto, esRonda4);
                            if (r == ResultadoGolpe.Nocaut && GanadorForzadoAsalto(asalto, esRonda4) == -1)
                                r = mio.Derriba ? ResultadoGolpe.Derribo : ResultadoGolpe.Golpe;
                            Impacto(mundo, yo, otro, mio, r, ref congelado, ref sacudida);
                            if (golpeDeOro && r != ResultadoGolpe.Nada && r != ResultadoGolpe.Bloqueado && (!_conRival || _soyAnfitrion) && !_resultadoAsalto.HasValue)
                            {
                                _resultadoAsalto = ResultadoAsalto.GanaLocal;
                                if (_conRival && _soyAnfitrion)
                                    Enviar(NetworkPacketType.ChefVsChefPunch, new ChefVsChefPunchPayload { fight = asalto, over = true, hostWins = true, tie = false });
                            }
                        }
                        if (EmpatePeleaForzado && !esRonda4 && PeleaAutomatica)
                        {
                            yo.Reglas.Vida = Mathf.Max(20, yo.Reglas.Vida);
                            otro.Reglas.Vida = Mathf.Max(20, otro.Reglas.Vida);
                        }
                        AplicarPisoVidaQa(yo, otro, asalto, esRonda4);
                    }
                }

                if (_conRival)
                {
                    desdeEnvio += dt;
                    bool cambio = yo.Reglas.Estado != yo.EstadoAntes || yo.Reglas.Cadena != yo.CadenaAntes;
                    if (pegue.HasValue || desdeEnvio >= CadaEnvio || (cambio && desdeEnvio >= EnvioMinimo))
                    {
                        if (pegue.HasValue) misGolpes++;
                        MandarEstado(yo.Reglas, asalto, misGolpes, pegue);
                        desdeEnvio = 0f;
                    }
                }

                bool termino = _tiempoPelea <= 0f || yo.Reglas.Vida <= 0 || otro.Reglas.Vida <= 0;
                if (termino && !_resultadoAsalto.HasValue)
                {
                    if (esRonda4 && !golpeDeOro && _tiempoPelea <= 0f && yo.Reglas.Vida > 0 && yo.Reglas.Vida == otro.Reglas.Vida)
                    {
                        golpeDeOro = true;
                        _tiempoPelea = DesempateVs.DuracionGolpeDeOro;
                        if (_suspenso != null) _suspenso.Stop();
                        _suspensoIniciado = true;
                        _musica?.Desempate();
                        if (rotuloReloj != null) rotuloReloj.text = "GOLPE DE ORO";
                        StartCoroutine(Anunciar(anuncio, "¡GOLPE DE ORO!", 1.2f));
                    }
                    else
                    {
                        espera += dt;
                        // Quien no es anfitrión espera la decisión; si no llega en 20 s usa la misma cuenta.
                        if (!_conRival || _soyAnfitrion || espera > 20f)
                        {
                            if (EmpatePeleaForzado && !esRonda4 && PeleaAutomatica)
                                yo.Reglas.Vida = otro.Reglas.Vida = 75;
                            else if (_tiempoPelea <= 0f)
                                AjustarVidaPorTiempoQa(yo, otro, asalto, esRonda4);
                            ResultadoAsalto res = golpeDeOro
                                ? ResultadoAsalto.Empate
                                : esRonda4
                                    ? PeleaLogica.ResultadoRonda4(yo.Reglas.Vida, otro.Reglas.Vida)
                                    : PeleaLogica.Resultado(yo.Reglas.Vida, otro.Reglas.Vida);
                            _resultadoAsalto = res;
                            if (_conRival && _soyAnfitrion)
                                Enviar(NetworkPacketType.ChefVsChefPunch, new ChefVsChefPunchPayload
                                {
                                    fight = asalto,
                                    over = true,
                                    hostWins = res == ResultadoAsalto.GanaLocal,
                                    tie = res == ResultadoAsalto.Empate
                                });
                        }
                    }
                }

                Pintar(mundo, yo, dt);
                Pintar(mundo, otro, dt);
                PintarAmbiente(yo, dt);
                sacudida = Mathf.Max(0f, sacudida - dt * 2.6f);
                Encuadrar(mundo, yo, otro, sacudida);
                yield return null;
            }
        }

        private static int GanadorForzadoAsalto(int asalto, bool esRonda4)
        {
            if (!PeleaAutomatica || esRonda4 || GanaAsaltosQa == null) return 0;
            int idx = asalto - 1;
            if (idx < 0 || idx >= GanaAsaltosQa.Length) return 0;
            string v = GanaAsaltosQa[idx]?.Trim();
            if (string.Equals(v, "local", System.StringComparison.OrdinalIgnoreCase)) return 1;
            if (string.Equals(v, "rival", System.StringComparison.OrdinalIgnoreCase)) return -1;
            return 0;
        }

        private static void AplicarPisoVidaQa(Luchador yo, Luchador otro, int asalto, bool esRonda4)
        {
            int ganador = GanadorForzadoAsalto(asalto, esRonda4);
            if (ganador == 1) yo.Reglas.Vida = Mathf.Max(12, yo.Reglas.Vida);
            else if (ganador == -1) otro.Reglas.Vida = Mathf.Max(12, otro.Reglas.Vida);
        }

        private static void AjustarVidaPorTiempoQa(Luchador yo, Luchador otro, int asalto, bool esRonda4)
        {
            int ganador = GanadorForzadoAsalto(asalto, esRonda4);
            if (ganador == 1)
            {
                if (yo.Reglas.Vida <= otro.Reglas.Vida || ChefVsChefController.EsEmpate(yo.Reglas.Vida, otro.Reglas.Vida))
                    otro.Reglas.Vida = Mathf.Max(1, yo.Reglas.Vida - 10);
            }
            else if (ganador == -1)
            {
                if (otro.Reglas.Vida <= yo.Reglas.Vida || ChefVsChefController.EsEmpate(yo.Reglas.Vida, otro.Reglas.Vida))
                    yo.Reglas.Vida = Mathf.Max(1, otro.Reglas.Vida - 10);
            }
        }

        private static IEnumerator MostrarSubtituloEscenario(RectTransform hud, string nombre)
        {
            if (hud == null) yield break;
            var txt = Texto("NombreEscenario", hud, nombre, 28, Crema, new Vector2(0f, 92f), new Vector2(600f, 44f));
            Contorno(txt, 3f);
            yield return new WaitForSecondsRealtime(1.25f);
            yield return Animar(0.25f, t =>
            {
                if (txt != null) txt.color = new Color(Crema.r, Crema.g, Crema.b, 1f - t);
            });
            if (txt != null) Destroy(txt.gameObject);
        }

        private IEnumerator FinalAsalto(Image escena, RectTransform mundo, Luchador yo, Luchador otro, Anuncio anuncio, ResultadoAsalto resultado, bool nocaut, bool finPartida)
        {
            _tiempoPelea = 0f;
            if (_suspenso != null && (nocaut || _abandono)) _suspenso.Stop();
            if (nocaut || _abandono) _musica?.Apagar(MusicaVs.CorteNocaut);

            bool esEmpate = resultado == ResultadoAsalto.Empate;
            bool victoria = resultado == ResultadoAsalto.GanaLocal;
            var ganador = victoria ? yo : otro;
            var perdedor = victoria ? otro : yo;

            string mensaje = _abandono
                ? "EL OTRO CHEF SE FUE"
                : esEmpate
                    ? (yo.Reglas.Vida <= 0 && otro.Reglas.Vida <= 0 ? "¡DOBLE NOCAUT!" : "¡EMPATE!")
                    : nocaut
                        ? (ganador.Reglas.Vida >= Peleador.VidaMaxima ? "¡NOCAUT PERFECTO!" : "¡NOCAUT!")
                        : "¡SE ACABÓ EL TIEMPO!";
            StartCoroutine(Anunciar(anuncio, mensaje, finPartida ? 2.2f : 1.4f));

            if (nocaut && !esEmpate)
            {
                Efecto("nocaut");
                if ((_conRival && perdedor == otro) || perdedor.Reglas.Estado != EstadoPelea.Golpeado || !perdedor.Reglas.EnElAire)
                {
                    // El estado final del otro pudo no haber llegado: igual sale volando.
                    perdedor.Reglas.Reflejar(EstadoPelea.Guardia, 0f, 0, perdedor.Reglas.Mira, 1, 100f, false);
                    perdedor.Reglas.Recibir(new GolpePelea { Dano = 5, Empuje = 6f, Aturde = 1f, Derriba = true }, ganador.Reglas.X <= perdedor.Reglas.X ? 1 : -1);
                }
                StartCoroutine(Destellar(escena.rectTransform));
                _arena.SubirEuforia(1f, true, true);
            }
            float duracion = finPartida ? 2.8f : 1.8f;
            for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * (nocaut && !esEmpate && t < 1.1f ? 0.35f : 1f);
                _arena.SubirEuforia(1f);
                if (!esEmpate && finPartida && t > 1.2f && ganador.Reglas.Estado != EstadoPelea.Victoria)
                {
                    ganador.Reglas.Celebrar();
                    ganador.Dibujo.Celebrar();
                }
                ganador.Reglas.Avanzar(dt, default, perdedor.Reglas.X);
                if (nocaut && !esEmpate) perdedor.Reglas.Avanzar(dt, default, ganador.Reglas.X);
                Pintar(mundo, yo, dt);
                Pintar(mundo, otro, dt);
                PintarAmbiente(yo, dt);
                Encuadrar(mundo, yo, otro, nocaut && !esEmpate ? Mathf.Clamp01(0.8f - t) : 0f);
                yield return null;
            }
        }

        private static void ReiniciarLuchador(Luchador l, int lado)
        {
            l.Reglas = new Peleador { X = lado * 3f, Mira = -lado };
            l.EstadoAntes = EstadoPelea.Guardia;
            l.CadenaAntes = 0;
            l.Rojo = 0f;
            l.Giro = 0f;
            l.UltimoGolpe = -9f;
            l.EnAireAntes = false;
            l.Vida.Mostrada = 1f;
            l.Vida.Temblor = 0f;
            l.Combo.Raiz.SetActive(false);
        }

        private static Image[] CrearMarcasAsalto(Barra b, int lado)
        {
            var marcas = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                var marca = Placa("Asalto_" + i, b.Raiz, new Color(0.18f, 0.12f, 0.08f, 0.85f), new Vector2(lado * (150f - i * 44f), -76f), new Vector2(32f, 32f));
                marcas[i] = marca;
            }
            return marcas;
        }

        private static void PintarMarcasAsalto(Image[] marcas, int ganados)
        {
            if (marcas == null) return;
            for (int i = 0; i < marcas.Length; i++)
                if (marcas[i] != null) marcas[i].color = i < ganados ? Dorado : new Color(0.18f, 0.12f, 0.08f, 0.85f);
        }

        /// <summary>Lo que se muestra al pegarle al otro equipo mientras llega su respuesta.</summary>
        private static ResultadoGolpe Prever(Peleador rival, GolpePelea g, int direccion)
        {
            if (rival.Estado == EstadoPelea.Defensa && rival.Mira == -direccion) return ResultadoGolpe.Bloqueado;
            return rival.Vida <= g.Dano ? ResultadoGolpe.Nocaut : g.Derriba ? ResultadoGolpe.Derribo : ResultadoGolpe.Golpe;
        }

        private static void MandarEstado(Peleador p, int asalto, int golpes, GolpePelea? g)
        {
            var m = new ChefVsChefPunchPayload
            {
                fight = asalto,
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

        internal static IEnumerator Destellar(RectTransform escena)
        {
            var luz = Imagen("Destello", escena, null, Color.white, Vector2.zero, Vector2.zero);
            Estirar(luz.rectTransform);
            yield return Animar(0.5f, t => { if (luz != null) luz.color = new Color(1f, 1f, 1f, 0.9f * (1f - t) * (1f - t)); });
            if (luz != null) Destroy(luz.gameObject);
        }

        // ---------- Dibujo de los chefs ----------

        internal static RectTransform Vacio(string nombre, Transform padre)
        {
            var rt = new GameObject(nombre, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(padre, false);
            Estirar(rt);
            return rt;
        }

        internal static RectTransform Sombra(RectTransform mundo) =>
            Imagen("Sombra", mundo, VsEfectos.Brillo, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, new Vector2(330f, 80f)).rectTransform;

        internal static Luchador CrearLuchador(RectTransform mundo, string id, ScriptableObjects.CharacterOutfit traje, int lado, RectTransform sombra)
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

        internal static void Pisar(Luchador l)
        {
            Vector2 p = l.Dibujo.Rect.anchoredPosition;
            l.Sombra.anchoredPosition = new Vector2(p.x, Suelo);
        }

        private void Pintar(RectTransform mundo, Luchador l, float dt) => _arena.Pintar(mundo, l, dt);

        /// <summary>La cámara sigue a los dos chefs, se acerca cuando están juntos y tiembla con los golpes.</summary>
        internal static void Encuadrar(RectTransform mundo, Luchador a, Luchador b, float sacudida)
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
