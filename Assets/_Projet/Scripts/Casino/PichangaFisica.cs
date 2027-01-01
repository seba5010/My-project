using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VillaDelChef.Casino
{
    /// <summary>
    /// Física 2D pura de Súper Pichanga en píxeles (Y hacia abajo), paso fijo de 1/240 s,
    /// sin Rigidbody ni colisionadores de Unity.
    /// </summary>
    public sealed class PichangaFisica
    {
        public const float PasoFijo = 1f / 240f;
        public const float Gravedad = 260f;
        public const float ReboteMuro = 0.45f;
        public const float ReboteClavo = 0.62f;
        public const float DesvioClavoGrados = 16f; // los clavos nunca están perfectos: desvían un poco la bola
        public const float RoceMuro = 0.30f;        // la bola pierde fuerza al rodar pegada al arco: así la carga decide dónde cae
        public const float RuidoTirador = 0.03f;    // el resorte no empuja siempre igual
        public const float VelocidadMaxima = 900f;
        public const float VelocidadReboteExtra = 210f;
        public const float RadioCapturaHoyo = 6.0f;
        public const float VelocidadMaximaCaptura = 450f;
        public const float TiempoMaximoMesa = 25f;
        public const float TiempoQuietaSeguro = 1.5f;
        public const float CargaMaximaSegundos = 1.2f;
        public const int MaxEmpujonesPorBola = 3;

        [Serializable]
        private sealed class MesaJson
        {
            public float ancho = 270f;
            public float alto = 300f;
            public float radioBola = 5f;
            public CompuertaJson compuerta;
            public HoyoJson[] hoyos;
            public ClavoJson[] clavos;
            public ReboteJson[] rebotes;
            public PaletaJson[] paletas;
            public PuntoJson salida;
            public float desagueY = 291f;
        }

        [Serializable]
        private sealed class CompuertaJson { public float x1, y1, x2, y2; }

        [Serializable]
        private sealed class HoyoJson { public int n; public float x, y, r; }

        [Serializable]
        private sealed class ClavoJson { public float x, y, r; }

        [Serializable]
        private sealed class ReboteJson { public float x, y, r; }

        [Serializable]
        private sealed class PaletaJson { public float x, y, largo; public int lado; }

        [Serializable]
        private sealed class PuntoJson { public float x, y; }

        public readonly struct Segmento
        {
            public readonly Vector2 A;
            public readonly Vector2 B;
            public Segmento(Vector2 a, Vector2 b) { A = a; B = b; }
        }

        public readonly struct Hoyo
        {
            public readonly int N;
            public readonly Vector2 Pos;
            public readonly float Radio;
            public Hoyo(int n, Vector2 pos, float radio) { N = n; Pos = pos; Radio = radio; }
        }

        public readonly struct Circulo
        {
            public readonly Vector2 Pos;
            public readonly float Radio;
            public Circulo(Vector2 pos, float radio) { Pos = pos; Radio = radio; }
        }

        public sealed class PaletaEstado
        {
            public Vector2 Pivote;
            public float Largo;
            public int Lado; // 1 = izquierda (apunta a +X), -1 = derecha (apunta a -X)
            public float AnguloActual;
            public float AnguloAnterior;
            public bool Activa;

            public float AnguloReposo => Lado > 0 ? 28f * Mathf.Deg2Rad : (180f - 28f) * Mathf.Deg2Rad;
            public float AnguloArriba => Lado > 0 ? -32f * Mathf.Deg2Rad : (180f + 32f) * Mathf.Deg2Rad;

            public Vector2 Punta => Pivote + new Vector2(Mathf.Cos(AnguloActual), Mathf.Sin(AnguloActual)) * Largo;
        }

        public sealed class Mesa
        {
            public float Ancho;
            public float Alto;
            public float RadioBola;
            public readonly List<Segmento> Muros = new List<Segmento>();
            public Segmento Compuerta;
            public bool TieneCompuerta;
            public readonly List<Hoyo> Hoyos = new List<Hoyo>();
            public readonly List<Circulo> Clavos = new List<Circulo>();
            public readonly List<Circulo> Rebotes = new List<Circulo>();
            public readonly List<PaletaEstado> Paletas = new List<PaletaEstado>();
            public Vector2 Salida;
            public float DesagueY;
        }

        public readonly struct GolpeVisual
        {
            public readonly Vector2 Pos;
            public readonly bool EsRebote;
            public GolpeVisual(Vector2 pos, bool esRebote) { Pos = pos; EsRebote = esRebote; }
        }

        private readonly Mesa _mesa;
        private readonly System.Random _rng;
        private float _acumulador;

        public Mesa DatosMesa => _mesa;
        public Vector2 PosBola { get; private set; }
        public Vector2 VelBola { get; private set; }
        public bool EnSalida { get; private set; } = true;
        public bool EnJuego { get; private set; }
        public bool Terminada => HoyoCapturado > 0;
        public int HoyoCapturado { get; private set; }
        public int Puntaje { get; private set; }
        public int Empujones { get; private set; }
        public bool Falta { get; private set; }
        public float TiempoEnMesa { get; private set; }
        public float TiempoQuieta { get; private set; }
        public float AnguloGiroBola { get; private set; }

        public bool PaletaIzquierdaPresionada { get; set; }
        public bool PaletaDerechaPresionada { get; set; }

        public readonly List<GolpeVisual> GolpesPendientes = new List<GolpeVisual>();

        public PichangaFisica(Mesa mesa, System.Random rng = null)
        {
            _mesa = mesa ?? throw new ArgumentNullException(nameof(mesa));
            _rng = rng ?? new System.Random(PichangaLogica.SemillaCriptografica());
            ReiniciarASalida(reiniciarPuntaje: true);
        }

        public static Mesa CargarMesaDesdeResources()
        {
            var ta = Resources.Load<TextAsset>("UI/Casino/pinball_mesa");
            return ta != null ? CargarMesa(ta.text) : null;
        }

        public static Mesa CargarMesa(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("El JSON de pinball_mesa está vacío.", nameof(json));

            var raw = JsonUtility.FromJson<MesaJson>(json);
            var mesa = new Mesa
            {
                Ancho = raw.ancho > 0f ? raw.ancho : 270f,
                Alto = raw.alto > 0f ? raw.alto : 300f,
                RadioBola = raw.radioBola > 0f ? raw.radioBola : 5f,
                Salida = raw.salida != null ? new Vector2(raw.salida.x, raw.salida.y) : new Vector2(245f, 272f),
                DesagueY = raw.desagueY > 0f ? raw.desagueY : 291f
            };

            if (raw.compuerta != null)
            {
                mesa.TieneCompuerta = true;
                mesa.Compuerta = new Segmento(
                    new Vector2(raw.compuerta.x1, raw.compuerta.y1),
                    new Vector2(raw.compuerta.x2, raw.compuerta.y2));
            }

            if (raw.hoyos != null)
            {
                for (int i = 0; i < raw.hoyos.Length; i++)
                    mesa.Hoyos.Add(new Hoyo(raw.hoyos[i].n, new Vector2(raw.hoyos[i].x, raw.hoyos[i].y), raw.hoyos[i].r));
            }

            if (raw.clavos != null)
            {
                for (int i = 0; i < raw.clavos.Length; i++)
                    mesa.Clavos.Add(new Circulo(new Vector2(raw.clavos[i].x, raw.clavos[i].y), raw.clavos[i].r));
            }

            if (raw.rebotes != null)
            {
                for (int i = 0; i < raw.rebotes.Length; i++)
                    mesa.Rebotes.Add(new Circulo(new Vector2(raw.rebotes[i].x, raw.rebotes[i].y), raw.rebotes[i].r));
            }

            if (raw.paletas != null)
            {
                for (int i = 0; i < raw.paletas.Length; i++)
                {
                    var p = new PaletaEstado
                    {
                        Pivote = new Vector2(raw.paletas[i].x, raw.paletas[i].y),
                        Largo = raw.paletas[i].largo > 0f ? raw.paletas[i].largo : 25f,
                        Lado = raw.paletas[i].lado >= 0 ? 1 : -1
                    };
                    p.AnguloActual = p.AnguloReposo;
                    p.AnguloAnterior = p.AnguloReposo;
                    mesa.Paletas.Add(p);
                }
            }

            ParsearMuros(json, mesa.Muros);
            return mesa;
        }

        private static void ParsearMuros(string json, List<Segmento> destino)
        {
            int idxMuros = json.IndexOf("\"muros\"", StringComparison.Ordinal);
            if (idxMuros < 0) return;

            int idxArr = json.IndexOf('[', idxMuros);
            if (idxArr < 0) return;

            int profundidad = 0;
            int i = idxArr;
            bool enPuntos = false;
            int puntosProf = 0;
            var puntosActuales = new List<Vector2>();
            var nums = new List<float>(2);

            while (i < json.Length)
            {
                char c = json[i];
                if (c == '[')
                {
                    profundidad++;
                    if (enPuntos && profundidad == puntosProf + 1)
                        nums.Clear();
                }
                else if (c == ']')
                {
                    if (enPuntos && profundidad == puntosProf + 1 && nums.Count >= 2)
                    {
                        puntosActuales.Add(new Vector2(nums[0], nums[1]));
                        nums.Clear();
                    }
                    else if (enPuntos && profundidad == puntosProf)
                    {
                        for (int k = 0; k + 1 < puntosActuales.Count; k++)
                            destino.Add(new Segmento(puntosActuales[k], puntosActuales[k + 1]));
                        puntosActuales.Clear();
                        enPuntos = false;
                    }
                    profundidad--;
                    if (profundidad <= 0) break;
                }
                else if (!enPuntos && c == '"' && i + 8 < json.Length && json.Substring(i, 8) == "\"puntos\"")
                {
                    int arrPuntos = json.IndexOf('[', i + 8);
                    if (arrPuntos > i)
                    {
                        i = arrPuntos;
                        profundidad++;
                        enPuntos = true;
                        puntosProf = profundidad;
                        puntosActuales.Clear();
                    }
                }
                else if (enPuntos && (char.IsDigit(c) || c == '-' || c == '.'))
                {
                    int start = i;
                    while (i + 1 < json.Length && (char.IsDigit(json[i + 1]) || json[i + 1] == '.' || json[i + 1] == '-' || json[i + 1] == 'e' || json[i + 1] == 'E' || json[i + 1] == '+'))
                        i++;
                    string token = json.Substring(start, i - start + 1);
                    if (float.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out float val))
                        nums.Add(val);
                }
                i++;
            }
        }

        public void ReiniciarASalida(bool reiniciarPuntaje = false)
        {
            PosBola = _mesa.Salida;
            VelBola = Vector2.zero;
            EnSalida = true;
            EnJuego = false;
            HoyoCapturado = 0;
            Empujones = 0;
            Falta = false;
            TiempoEnMesa = 0f;
            TiempoQuieta = 0f;
            _acumulador = 0f;
            PaletaIzquierdaPresionada = false;
            PaletaDerechaPresionada = false;
            if (reiniciarPuntaje) Puntaje = 0;

            for (int i = 0; i < _mesa.Paletas.Count; i++)
            {
                _mesa.Paletas[i].AnguloActual = _mesa.Paletas[i].AnguloReposo;
                _mesa.Paletas[i].AnguloAnterior = _mesa.Paletas[i].AnguloReposo;
            }
        }

        public void Lanzar(float segundosCarga)
        {
            if (!EnSalida || Terminada) return;

            float u = Mathf.Clamp01(segundosCarga / CargaMaximaSegundos);
            float vBase = u < 0.06f ? 180f : 345f + u * 130f; // un toque no alcanza a subir; tirón corto cae a la derecha y tirón largo da la vuelta
            float ruidoV = 1f + ((float)_rng.NextDouble() * 2f - 1f) * RuidoTirador;
            float ruidoX = ((float)_rng.NextDouble() * 2f - 1f) * (vBase * RuidoTirador);

            PosBola = _mesa.Salida;
            VelBola = new Vector2(ruidoX, -vBase * ruidoV);
            EnSalida = false;
            EnJuego = true;
            TiempoEnMesa = 0f;
            TiempoQuieta = 0f;
            Empujones = 0;
            Falta = false;
        }

        /// <summary>Empuja la mesa lateralmente. Hasta 3 veces; a la 4ta apaga las paletas (FALTA).</summary>
        public bool Empujar(float direccionX = 0f)
        {
            if (!EnJuego || EnSalida || Terminada) return false;
            Empujones++;
            if (Empujones > MaxEmpujonesPorBola)
            {
                Falta = true;
                PaletaIzquierdaPresionada = false;
                PaletaDerechaPresionada = false;
                return false;
            }

            float dir = Mathf.Abs(direccionX) > 0.01f ? Mathf.Sign(direccionX) : ((float)_rng.NextDouble() < 0.5f ? -1f : 1f);
            VelBola = LimitarVelocidad(VelBola + new Vector2(dir * 95f, -45f));
            return true;
        }

        public void Avanzar(float deltaSegundos)
        {
            if (!EnJuego || EnSalida || Terminada) return;
            _acumulador += Mathf.Min(deltaSegundos, 0.1f);
            while (_acumulador >= PasoFijo && EnJuego && !EnSalida && !Terminada)
            {
                _acumulador -= PasoFijo;
                PasoSimulacion(PasoFijo);
            }
        }

        private void PasoSimulacion(float dt)
        {
            TiempoEnMesa += dt;

            // Actualizar paletas
            for (int i = 0; i < _mesa.Paletas.Count; i++)
            {
                var p = _mesa.Paletas[i];
                p.AnguloAnterior = p.AnguloActual;
                bool quiereSubir = !Falta && (p.Lado > 0 ? PaletaIzquierdaPresionada : PaletaDerechaPresionada);
                float objetivo = quiereSubir ? p.AnguloArriba : p.AnguloReposo;
                float velAngular = quiereSubir ? 24f : 14f;
                p.AnguloActual = Mathf.MoveTowards(p.AnguloActual, objetivo, velAngular * dt);
                p.Activa = quiereSubir;
            }

            // Gravedad y avance
            VelBola += new Vector2(0f, Gravedad * dt);
            VelBola = LimitarVelocidad(VelBola);
            PosBola += VelBola * dt;
            AnguloGiroBola += (VelBola.x - VelBola.y * 0.4f) * dt * 2.2f;

            // Colisión con muros
            for (int i = 0; i < _mesa.Muros.Count; i++)
                ResolverSegmento(_mesa.Muros[i].A, _mesa.Muros[i].B, ReboteMuro, 0f);

            // Compuerta unidireccional: solo bloquea cuando intenta volver hacia el carril
            if (_mesa.TieneCompuerta)
            {
                Vector2 a = _mesa.Compuerta.A;
                Vector2 b = _mesa.Compuerta.B;
                Vector2 t = (b - a).normalized;
                // En Y hacia abajo, (t.y, -t.x) apunta hacia arriba-izquierda (lado de la mesa)
                Vector2 normalHaciaMesa = new Vector2(t.y, -t.x);
                if (normalHaciaMesa.y > 0f) normalHaciaMesa = -normalHaciaMesa;

                Vector2 masCercano = PuntoMasCercanoSegmento(a, b, PosBola);
                Vector2 diff = PosBola - masCercano;
                float dist = diff.magnitude;
                if (dist < _mesa.RadioBola && Vector2.Dot(diff, normalHaciaMesa) > 0f && Vector2.Dot(VelBola, normalHaciaMesa) < 0f)
                {
                    ResolverSegmento(a, b, ReboteMuro, 0f);
                }
            }

            // Colisión con clavos
            for (int i = 0; i < _mesa.Clavos.Count; i++)
            {
                if (ResolverCirculo(_mesa.Clavos[i].Pos, _mesa.Clavos[i].Radio, ReboteClavo, 0f))
                {
                    VelBola = Girar(VelBola, ((float)_rng.NextDouble() * 2f - 1f) * DesvioClavoGrados * Mathf.Deg2Rad);
                    Puntaje += 10;
                    GolpesPendientes.Add(new GolpeVisual(_mesa.Clavos[i].Pos, esRebote: false));
                }
            }

            // Colisión con rebotes redondos (empujan con tope)
            for (int i = 0; i < _mesa.Rebotes.Count; i++)
            {
                if (ResolverCirculo(_mesa.Rebotes[i].Pos, _mesa.Rebotes[i].Radio, 0.7f, VelocidadReboteExtra))
                {
                    Puntaje += 50;
                    GolpesPendientes.Add(new GolpeVisual(_mesa.Rebotes[i].Pos, esRebote: true));
                }
            }

            // Colisión con paletas
            for (int i = 0; i < _mesa.Paletas.Count; i++)
            {
                var pal = _mesa.Paletas[i];
                float omega = (pal.AnguloActual - pal.AnguloAnterior) / dt;
                Vector2 punta = pal.Punta;
                Vector2 cercano = PuntoMasCercanoSegmento(pal.Pivote, punta, PosBola);
                Vector2 diff = PosBola - cercano;
                float radioPaleta = 3.5f;
                float sumaR = _mesa.RadioBola + radioPaleta;
                float dist = diff.magnitude;
                if (dist < sumaR && dist > 0.0001f)
                {
                    Vector2 n = diff / dist;
                    PosBola = cercano + n * sumaR;
                    float distPivote = Vector2.Distance(cercano, pal.Pivote);
                    Vector2 tangente = new Vector2(-n.y, n.x);
                    // Impulso real del golpe de paleta según velocidad angular
                    Vector2 velPaleta = new Vector2(-Mathf.Sin(pal.AnguloActual), Mathf.Cos(pal.AnguloActual)) * (omega * distPivote);
                    Vector2 velRel = VelBola - velPaleta;
                    float vn = Vector2.Dot(velRel, n);
                    if (vn < 0f)
                    {
                        velRel -= (1f + 0.55f) * vn * n;
                        VelBola = LimitarVelocidad(velRel + velPaleta);
                    }
                    else if (Mathf.Abs(omega) > 1f)
                    {
                        VelBola = LimitarVelocidad(VelBola + velPaleta * 0.9f);
                    }
                    if (Mathf.Abs(tangente.x) < -999f) { } // evita warning si no se usa
                }
            }

            // Mantener dentro del marco por seguridad numérica
            float r = _mesa.RadioBola;
            if (PosBola.x < r) { PosBola = new Vector2(r, PosBola.y); VelBola = new Vector2(Mathf.Abs(VelBola.x) * ReboteMuro, VelBola.y); }
            if (PosBola.x > _mesa.Ancho - r) { PosBola = new Vector2(_mesa.Ancho - r, PosBola.y); VelBola = new Vector2(-Mathf.Abs(VelBola.x) * ReboteMuro, VelBola.y); }
            if (PosBola.y < r) { PosBola = new Vector2(PosBola.x, r); VelBola = new Vector2(VelBola.x, Mathf.Abs(VelBola.y) * ReboteMuro); }

            // Hoyos: atrapa si el centro pasa a menos de 4.5 px y velocidad moderada
            float rapidez = VelBola.magnitude;
            for (int i = 0; i < _mesa.Hoyos.Count; i++)
            {
                var h = _mesa.Hoyos[i];
                Vector2 diff = h.Pos - PosBola;
                float dist = diff.magnitude;
                if (dist < RadioCapturaHoyo)
                {
                    if (rapidez <= VelocidadMaximaCaptura)
                    {
                        HoyoCapturado = h.N;
                        PosBola = h.Pos;
                        VelBola = Vector2.zero;
                        EnJuego = false;
                        Puntaje += 100;
                        return;
                    }
                    else if (dist > 0.001f)
                    {
                        // Si va demasiado rápido, rebota en el borde del hoyo y sigue
                        Vector2 n = (-diff).normalized;
                        VelBola = LimitarVelocidad(Vector2.Reflect(VelBola, n) * 0.72f);
                    }
                }
            }

            // Desagüe o caída en carril de salida -> vuelve gratis a la salida
            bool cayoEnCarril = PosBola.x > 234f && PosBola.y >= _mesa.Salida.y && VelBola.y > 0f && TiempoEnMesa > 0.25f;
            if (PosBola.y >= _mesa.DesagueY || cayoEnCarril)
            {
                ReiniciarASalida(reiniciarPuntaje: false);
                return;
            }

            // Seguro anti-traba: 25 s en mesa o 1.5 s quieta -> empuja hacia el hoyo más cercano
            if (rapidez < 20f) TiempoQuieta += dt;
            else TiempoQuieta = 0f;

            if (TiempoEnMesa >= TiempoMaximoMesa || TiempoQuieta >= TiempoQuietaSeguro)
            {
                Vector2 dir = DireccionHoyoMasCercano();
                VelBola = dir * 240f;
                TiempoQuieta = 0f;
                if (TiempoEnMesa >= TiempoMaximoMesa)
                    TiempoEnMesa = TiempoMaximoMesa - 0.6f; // sigue guiando hasta que entre
            }
        }

        private Vector2 DireccionHoyoMasCercano()
        {
            if (_mesa.Hoyos.Count == 0) return Vector2.down;
            Vector2 mejor = _mesa.Hoyos[0].Pos;
            float mejorDist = float.MaxValue;
            for (int i = 0; i < _mesa.Hoyos.Count; i++)
            {
                float d = (_mesa.Hoyos[i].Pos - PosBola).sqrMagnitude;
                if (d < mejorDist)
                {
                    mejorDist = d;
                    mejor = _mesa.Hoyos[i].Pos;
                }
            }
            Vector2 delta = mejor - PosBola;
            return delta.sqrMagnitude > 0.0001f ? delta.normalized : Vector2.down;
        }

        private bool ResolverSegmento(Vector2 a, Vector2 b, float rebote, float empujeExtra)
        {
            Vector2 cercano = PuntoMasCercanoSegmento(a, b, PosBola);
            Vector2 diff = PosBola - cercano;
            float dist = diff.magnitude;
            if (dist >= _mesa.RadioBola || dist < 0.00001f) return false;

            Vector2 n = diff / dist;
            PosBola = cercano + n * _mesa.RadioBola;

            float vn = Vector2.Dot(VelBola, n);
            if (vn < 0f)
            {
                VelBola -= (1f + rebote) * vn * n;
                var tan = new Vector2(-n.y, n.x);
                float vt = Vector2.Dot(VelBola, tan);
                VelBola -= tan * (Mathf.Sign(vt) * Mathf.Min(Mathf.Abs(vt), RoceMuro * (1f + rebote) * -vn));
                if (empujeExtra > 0f) VelBola += n * empujeExtra;
                VelBola = LimitarVelocidad(VelBola);
            }
            return true;
        }

        private bool ResolverCirculo(Vector2 centro, float radio, float rebote, float empujeExtra)
        {
            Vector2 diff = PosBola - centro;
            float sumaR = _mesa.RadioBola + radio;
            float distSq = diff.sqrMagnitude;
            if (distSq >= sumaR * sumaR || distSq < 0.00001f) return false;

            float dist = Mathf.Sqrt(distSq);
            Vector2 n = diff / dist;
            PosBola = centro + n * sumaR;

            float vn = Vector2.Dot(VelBola, n);
            if (vn < 0f)
            {
                VelBola -= (1f + rebote) * vn * n;
                if (empujeExtra > 0f) VelBola += n * empujeExtra;
                VelBola = LimitarVelocidad(VelBola);
            }
            else if (empujeExtra > 0f)
            {
                VelBola = LimitarVelocidad(VelBola + n * empujeExtra);
            }
            return true;
        }

        private static Vector2 PuntoMasCercanoSegmento(Vector2 a, Vector2 b, Vector2 p)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.000001f) return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return a + ab * t;
        }

        private static Vector2 Girar(Vector2 v, float radianes)
        {
            float c = Mathf.Cos(radianes), s = Mathf.Sin(radianes);
            return new Vector2(v.x * c - v.y * s, v.x * s + v.y * c);
        }

        private static Vector2 LimitarVelocidad(Vector2 v)
        {
            float mSq = v.sqrMagnitude;
            if (mSq > VelocidadMaxima * VelocidadMaxima)
                return v.normalized * VelocidadMaxima;
            return v;
        }
    }
}
