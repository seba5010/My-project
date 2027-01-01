using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace VillaDelChef.Pool
{
    /// <summary>
    /// Física 2D pura y determinista para pool bola 8 en píxeles (Y hacia abajo).
    /// Paso fijo de 1/240 s con subpasos continuos, sin Rigidbody ni azar interno.
    /// </summary>
    public sealed class PoolFisica
    {
        public const int CantidadBolas = 16;
        public const float PasoFijo = 1f / 240f;
        public const float RestitucionBolas = 0.95f;
        public const float RestitucionBandas = 0.75f;
        public const float RoceLineal = 140f;
        public const float RoceProporcional = 0.55f;
        public const float VelocidadMinima = 4.5f;
        public const float VelocidadMaxima = 1400f;
        public const float FuerzaMaxima = 950f;
        public const int MaxPasosSimulacion = 240 * 18; // 18 segundos máx. por tiro

        public sealed class Mesa
        {
            public float Ancho = 640f;
            public float Alto = 320f;
            public float X0 = 56f;
            public float Y0 = 52f;
            public float X1 = 584f;
            public float Y1 = 268f;
            public float RadioBola = 8f;
            public float RadioTronera = 15f;
            public Vector2[] Troneras = new Vector2[6];
            public float CabeceraX = 188f;
            public float PieX = 452f;
            public float CentroY = 160f;
        }

        [Serializable]
        private sealed class MesaJsonRaw
        {
            public float ancho = 640f;
            public float alto = 320f;
            public float x0 = 56f;
            public float y0 = 52f;
            public float x1 = 584f;
            public float y1 = 268f;
            public float radioBola = 8f;
            public float radioTronera = 15f;
            public float cabeceraX = 188f;
            public float pieX = 452f;
            public float centroY = 160f;
        }

        public readonly struct GolpeAudio
        {
            public readonly Vector2 Pos;
            public readonly float Intensidad; // 0..1
            public readonly bool EsBanda;

            public GolpeAudio(Vector2 pos, float intensidad, bool esBanda)
            {
                Pos = pos;
                Intensidad = intensidad;
                EsBanda = esBanda;
            }
        }

        public struct ResultadoTiro
        {
            public int PrimeraBolaTocada;
            public int[] BolasCaidas;
            public int CantidadCaidas;
            public int Pasos;
            public bool DetenidoCompleto;
        }

        public readonly Mesa DatosMesa;
        public readonly Vector2[] Posiciones = new Vector2[CantidadBolas];
        public readonly Vector2[] Velocidades = new Vector2[CantidadBolas];
        public readonly bool[] EnMesa = new bool[CantidadBolas];
        public readonly float[] DistanciaRecorrida = new float[CantidadBolas];
        public readonly Vector2[] UltimoAvance = new Vector2[CantidadBolas];

        public int PrimeraBolaTocada { get; private set; } = -1;
        public readonly List<int> BolasCaidasEnTiro = new List<int>(16);
        public readonly List<GolpeAudio> GolpesPendientes = new List<GolpeAudio>(16);

        private float _efectoX;
        private float _efectoY;
        private bool _efectoYAplicado;
        private Vector2 _dirTiroInicial;
        private float _acumulador;

        public PoolFisica(Mesa mesa = null)
        {
            DatosMesa = mesa ?? CargarMesaDesdeResources() ?? CrearMesaPorDefecto();
            _gomas = ArmarGomas(DatosMesa);
            ResetearBolas(true);
        }

        public static Mesa CrearMesaPorDefecto()
        {
            return new Mesa
            {
                Ancho = 640f,
                Alto = 320f,
                X0 = 56f,
                Y0 = 52f,
                X1 = 584f,
                Y1 = 268f,
                RadioBola = 8f,
                RadioTronera = 15f,
                Troneras = new[]
                {
                    new Vector2(51f, 47f),
                    new Vector2(320f, 42f),
                    new Vector2(589f, 47f),
                    new Vector2(51f, 273f),
                    new Vector2(320f, 278f),
                    new Vector2(589f, 273f)
                },
                CabeceraX = 188f,
                PieX = 452f,
                CentroY = 160f
            };
        }

        public static Mesa CargarMesaDesdeResources()
        {
            var ta = Resources.Load<TextAsset>("UI/Pool/pool_mesa");
            return ta != null ? CargarMesa(ta.text) : null;
        }

        public static Mesa CargarMesa(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                throw new ArgumentException("El JSON de pool_mesa está vacío.", nameof(json));

            var raw = JsonUtility.FromJson<MesaJsonRaw>(json);
            var mesa = new Mesa
            {
                Ancho = raw.ancho > 0f ? raw.ancho : 640f,
                Alto = raw.alto > 0f ? raw.alto : 320f,
                X0 = raw.x0,
                Y0 = raw.y0,
                X1 = raw.x1 > raw.x0 ? raw.x1 : 584f,
                Y1 = raw.y1 > raw.y0 ? raw.y1 : 268f,
                RadioBola = raw.radioBola > 0f ? raw.radioBola : 8f,
                RadioTronera = raw.radioTronera > 0f ? raw.radioTronera : 15f,
                CabeceraX = raw.cabeceraX > 0f ? raw.cabeceraX : 188f,
                PieX = raw.pieX > 0f ? raw.pieX : 452f,
                CentroY = raw.centroY > 0f ? raw.centroY : 160f
            };

            var troneras = ParsearTroneras(json);
            if (troneras.Length == 6)
            {
                mesa.Troneras = troneras;
            }
            else
            {
                var def = CrearMesaPorDefecto();
                mesa.Troneras = def.Troneras;
            }

            return mesa;
        }

        /// <summary>
        /// Lector compacto para el arreglo de listas "troneras": [[x,y], ...] que JsonUtility no soporta.
        /// </summary>
        private static Vector2[] ParsearTroneras(string json)
        {
            int idx = json.IndexOf("\"troneras\"", StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return Array.Empty<Vector2>();

            int inicio = json.IndexOf('[', idx);
            if (inicio < 0) return Array.Empty<Vector2>();

            var lista = new List<Vector2>(6);
            int profundidad = 0;
            int numStart = -1;
            float? primerNumero = null;

            for (int i = inicio; i < json.Length; i++)
            {
                char c = json[i];
                if (c == '[')
                {
                    profundidad++;
                }
                else if (c == ']')
                {
                    if (numStart >= 0)
                    {
                        if (TryParseFloat(json, numStart, i, out float val))
                        {
                            if (primerNumero.HasValue)
                            {
                                lista.Add(new Vector2(primerNumero.Value, val));
                                primerNumero = null;
                            }
                        }
                        numStart = -1;
                    }
                    profundidad--;
                    if (profundidad <= 0) break;
                }
                else if (profundidad >= 2 && (char.IsDigit(c) || c == '-' || c == '+' || c == '.'))
                {
                    if (numStart < 0) numStart = i;
                }
                else
                {
                    if (numStart >= 0)
                    {
                        if (TryParseFloat(json, numStart, i, out float val))
                        {
                            if (!primerNumero.HasValue) primerNumero = val;
                            else
                            {
                                lista.Add(new Vector2(primerNumero.Value, val));
                                primerNumero = null;
                            }
                        }
                        numStart = -1;
                    }
                }
            }

            return lista.ToArray();
        }

        private static bool TryParseFloat(string s, int start, int end, out float value)
        {
            return float.TryParse(s.Substring(start, end - start), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }

        public void ResetearBolas(bool incluirBlanca)
        {
            for (int i = 0; i < CantidadBolas; i++)
            {
                if (i == 0 && !incluirBlanca) continue;
                Posiciones[i] = Vector2.zero;
                Velocidades[i] = Vector2.zero;
                EnMesa[i] = false;
                DistanciaRecorrida[i] = 0f;
                UltimoAvance[i] = Vector2.zero;
            }
            LimpiarRegistroTiro();
        }

        public void LimpiarRegistroTiro()
        {
            PrimeraBolaTocada = -1;
            BolasCaidasEnTiro.Clear();
            GolpesPendientes.Clear();
            _efectoX = 0f;
            _efectoY = 0f;
            _efectoYAplicado = false;
            _dirTiroInicial = Vector2.right;
            _acumulador = 0f;
        }

        public PoolFisica Clonar()
        {
            var copia = new PoolFisica(DatosMesa);
            Array.Copy(Posiciones, copia.Posiciones, CantidadBolas);
            Array.Copy(Velocidades, copia.Velocidades, CantidadBolas);
            Array.Copy(EnMesa, copia.EnMesa, CantidadBolas);
            Array.Copy(DistanciaRecorrida, copia.DistanciaRecorrida, CantidadBolas);
            Array.Copy(UltimoAvance, copia.UltimoAvance, CantidadBolas);
            copia.PrimeraBolaTocada = PrimeraBolaTocada;
            copia.BolasCaidasEnTiro.AddRange(BolasCaidasEnTiro);
            copia._efectoX = _efectoX;
            copia._efectoY = _efectoY;
            copia._efectoYAplicado = _efectoYAplicado;
            copia._dirTiroInicial = _dirTiroInicial;
            copia._acumulador = _acumulador;
            return copia;
        }

        public void CopiarEstadoDesde(PoolFisica origen)
        {
            if (origen == null) return;
            Array.Copy(origen.Posiciones, Posiciones, CantidadBolas);
            Array.Copy(origen.Velocidades, Velocidades, CantidadBolas);
            Array.Copy(origen.EnMesa, EnMesa, CantidadBolas);
            Array.Copy(origen.DistanciaRecorrida, DistanciaRecorrida, CantidadBolas);
            Array.Copy(origen.UltimoAvance, UltimoAvance, CantidadBolas);
            PrimeraBolaTocada = origen.PrimeraBolaTocada;
            BolasCaidasEnTiro.Clear();
            BolasCaidasEnTiro.AddRange(origen.BolasCaidasEnTiro);
        }

        public bool HayBolasEnMovimiento()
        {
            for (int i = 0; i < CantidadBolas; i++)
            {
                if (EnMesa[i] && Velocidades[i].sqrMagnitude > 0f)
                    return true;
            }
            return false;
        }

        public void AplicarTiro(float anguloRad, float fuerza, float efectoX = 0f, float efectoY = 0f)
        {
            if (!EnMesa[0]) return;
            if (float.IsNaN(anguloRad) || float.IsInfinity(anguloRad)) anguloRad = 0f;
            if (float.IsNaN(fuerza) || float.IsInfinity(fuerza)) fuerza = 0f;

            fuerza = Mathf.Clamp(fuerza, 0f, FuerzaMaxima);
            _efectoX = float.IsNaN(efectoX) || float.IsInfinity(efectoX) ? 0f : Mathf.Clamp(efectoX, -1f, 1f);
            _efectoY = float.IsNaN(efectoY) || float.IsInfinity(efectoY) ? 0f : Mathf.Clamp(efectoY, -1f, 1f);
            _efectoYAplicado = false;

            LimpiarRegistroTiro();
            // Restauramos efectos después de limpiar registro
            _efectoX = float.IsNaN(efectoX) || float.IsInfinity(efectoX) ? 0f : Mathf.Clamp(efectoX, -1f, 1f);
            _efectoY = float.IsNaN(efectoY) || float.IsInfinity(efectoY) ? 0f : Mathf.Clamp(efectoY, -1f, 1f);

            var dir = new Vector2(Mathf.Cos(anguloRad), Mathf.Sin(anguloRad));
            _dirTiroInicial = dir;
            Velocidades[0] = dir * fuerza;
        }

        public void AvanzarTiempo(float dt, bool registrarAudio = true)
        {
            if (dt <= 0f || float.IsNaN(dt) || float.IsInfinity(dt)) return;
            _acumulador += Mathf.Min(dt, 0.1f);
            while (_acumulador >= PasoFijo)
            {
                Paso(registrarAudio);
                _acumulador -= PasoFijo;
            }
        }

        public ResultadoTiro SimularTiro(float anguloRad, float fuerza, float efectoX = 0f, float efectoY = 0f)
        {
            AplicarTiro(anguloRad, fuerza, efectoX, efectoY);
            int pasos = 0;
            while (pasos < MaxPasosSimulacion && HayBolasEnMovimiento())
            {
                Paso(registrarAudio: false);
                pasos++;
            }

            if (pasos >= MaxPasosSimulacion)
            {
                for (int i = 0; i < CantidadBolas; i++)
                    Velocidades[i] = Vector2.zero;
            }

            return new ResultadoTiro
            {
                PrimeraBolaTocada = PrimeraBolaTocada,
                BolasCaidas = BolasCaidasEnTiro.ToArray(),
                CantidadCaidas = BolasCaidasEnTiro.Count,
                Pasos = pasos,
                DetenidoCompleto = !HayBolasEnMovimiento()
            };
        }

        public void Paso(bool registrarAudio = true)
        {
            float maxVel = 0f;
            for (int i = 0; i < CantidadBolas; i++)
            {
                if (!EnMesa[i]) continue;
                float m = Velocidades[i].magnitude;
                if (m > VelocidadMaxima)
                {
                    Velocidades[i] = Velocidades[i] * (VelocidadMaxima / m);
                    m = VelocidadMaxima;
                }
                if (m > maxVel) maxVel = m;
            }

            float pasoMax = DatosMesa.RadioBola * 0.4f;
            int subpasos = Mathf.Max(1, Mathf.CeilToInt((maxVel * PasoFijo) / Mathf.Max(0.5f, pasoMax)));
            if (subpasos > 16) subpasos = 16;
            float subDt = PasoFijo / subpasos;

            for (int s = 0; s < subpasos; s++)
            {
                IntegrarSubpaso(subDt, registrarAudio);
            }

            AplicarRoce(PasoFijo);
        }

        private void IntegrarSubpaso(float dt, bool registrarAudio)
        {
            float r = DatosMesa.RadioBola;
            float r2 = (2f * r) * (2f * r);
            float rCaida = DatosMesa.RadioTronera * 1.06f; // cae cuando el centro pasa el borde dibujado del hoyo
            float rTronera2 = rCaida * rCaida;

            for (int i = 0; i < CantidadBolas; i++)
            {
                if (!EnMesa[i]) continue;
                Vector2 v = Velocidades[i];
                if (v.sqrMagnitude <= 0f) continue;

                Vector2 delta = v * dt;
                Posiciones[i] += delta;
                DistanciaRecorrida[i] += delta.magnitude;
                UltimoAvance[i] = delta;

                if (VerificarTronera(i, rTronera2))
                    continue;

                ResolverBandas(i, registrarAudio);
            }

            for (int i = 0; i < CantidadBolas; i++)
            {
                if (!EnMesa[i]) continue;
                for (int j = i + 1; j < CantidadBolas; j++)
                {
                    if (!EnMesa[j]) continue;

                    Vector2 diff = Posiciones[j] - Posiciones[i];
                    float distSq = diff.sqrMagnitude;
                    if (distSq >= r2) continue;

                    // Volver al instante exacto del contacto: sin esto el choque sale torcido y los cortes no van donde se apunta.
                    Vector2 rv = Velocidades[j] - Velocidades[i];
                    float atras = 0f;
                    float a2 = rv.sqrMagnitude;
                    float acerca = Vector2.Dot(diff, rv);
                    if (a2 > 1e-6f && acerca < 0f)
                    {
                        float disc = acerca * acerca - a2 * (distSq - r2);
                        atras = Mathf.Clamp((acerca + Mathf.Sqrt(Mathf.Max(0f, disc))) / a2, 0f, dt);
                        Posiciones[i] -= Velocidades[i] * atras;
                        Posiciones[j] -= Velocidades[j] * atras;
                        diff = Posiciones[j] - Posiciones[i];
                    }

                    float dist = diff.magnitude;
                    Vector2 n = dist > 1e-5f ? diff / dist : Vector2.right;
                    float solape = 2f * r - dist;
                    if (solape > 0f)
                    {
                        Vector2 corr = n * (solape * 0.5f + 0.001f);
                        Posiciones[i] -= corr;
                        Posiciones[j] += corr;
                    }

                    float velRelNormal = Vector2.Dot(rv, n);
                    if (velRelNormal < 0f)
                    {
                        float jImp = -(1f + RestitucionBolas) * velRelNormal * 0.5f;
                        Vector2 impulso = n * jImp;
                        Velocidades[i] -= impulso;
                        Velocidades[j] += impulso;

                        if (i == 0 && PrimeraBolaTocada < 0)
                        {
                            PrimeraBolaTocada = j;
                            AplicarEfectoVertical(jImp);
                        }
                        else if (j == 0 && PrimeraBolaTocada < 0)
                        {
                            PrimeraBolaTocada = i;
                            AplicarEfectoVertical(jImp);
                        }

                        if (registrarAudio && jImp > 12f)
                        {
                            Vector2 punto = (Posiciones[i] + Posiciones[j]) * 0.5f;
                            float intensidad = Mathf.Clamp01(jImp / 450f);
                            GolpesPendientes.Add(new GolpeAudio(punto, intensidad, false));
                        }
                    }

                    if (atras > 0f)
                    {
                        Posiciones[i] += Velocidades[i] * atras;
                        Posiciones[j] += Velocidades[j] * atras;
                    }
                }
            }
        }

        private void AplicarEfectoVertical(float intensidadChoque)
        {
            if (_efectoYAplicado || Mathf.Abs(_efectoY) < 0.01f) return;
            _efectoYAplicado = true;
            // Topspin (+Y) sigue adelante; backspin (-Y) retrocede tras el impacto.
            float extra = _efectoY * intensidadChoque * 0.56f;
            Velocidades[0] += _dirTiroInicial * extra;
        }

        private bool VerificarTronera(int idx, float rTronera2)
        {
            Vector2 p = Posiciones[idx];
            var troneras = DatosMesa.Troneras;
            for (int t = 0; t < troneras.Length; t++)
            {
                if ((p - troneras[t]).sqrMagnitude <= rTronera2)
                {
                    EnMesa[idx] = false;
                    Velocidades[idx] = Vector2.zero;
                    BolasCaidasEnTiro.Add(idx);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Un tramo de goma: las bandas entre troneras y las esquinas inclinadas que llevan a cada boca.</summary>
        private readonly struct Goma
        {
            public readonly Vector2 A;
            public readonly Vector2 B;
            public readonly Vector2 Tangente; // hacia donde empuja el efecto lateral; cero en las esquinas de las bocas
            public Goma(Vector2 a, Vector2 b, Vector2 tangente) { A = a; B = b; Tangente = tangente; }
        }

        private const float BocaEsquina = 21f; // desde el rincón hasta donde empieza la goma
        private const float BocaMedio = 17f;   // media boca de las troneras del medio
        private const float RestitucionBoca = 0.45f;
        private readonly Goma[] _gomas;

        private static Goma[] ArmarGomas(Mesa m)
        {
            var g = new List<Goma>(18);
            float medio = (m.X0 + m.X1) * 0.5f;
            float c = BocaEsquina, h = BocaMedio;
            var nada = Vector2.zero;

            // Bandas largas (partidas por la tronera del medio) y cortas
            for (int lado = 0; lado < 2; lado++)
            {
                float y = lado == 0 ? m.Y0 : m.Y1;
                float fuera = lado == 0 ? -1f : 1f;
                var tan = new Vector2(lado == 0 ? -1f : 1f, 0f);
                g.Add(new Goma(new Vector2(m.X0 + c, y), new Vector2(medio - h, y), tan));
                g.Add(new Goma(new Vector2(medio + h, y), new Vector2(m.X1 - c, y), tan));
                g.Add(new Goma(new Vector2(medio - h, y), new Vector2(medio - h + 4f, y + fuera * 12f), nada));
                g.Add(new Goma(new Vector2(medio + h, y), new Vector2(medio + h - 4f, y + fuera * 12f), nada));
                g.Add(new Goma(new Vector2(m.X0 + c, y), new Vector2(m.X0 + c - 14f, y + fuera * 14f), nada));
                g.Add(new Goma(new Vector2(m.X1 - c, y), new Vector2(m.X1 - c + 14f, y + fuera * 14f), nada));
            }
            for (int lado = 0; lado < 2; lado++)
            {
                float x = lado == 0 ? m.X0 : m.X1;
                float fuera = lado == 0 ? -1f : 1f;
                g.Add(new Goma(new Vector2(x, m.Y0 + c), new Vector2(x, m.Y1 - c), new Vector2(0f, lado == 0 ? 1f : -1f)));
                g.Add(new Goma(new Vector2(x, m.Y0 + c), new Vector2(x + fuera * 14f, m.Y0 + c - 14f), nada));
                g.Add(new Goma(new Vector2(x, m.Y1 - c), new Vector2(x + fuera * 14f, m.Y1 - c + 14f), nada));
            }
            return g.ToArray();
        }

        private void ResolverBandas(int i, bool registrarAudio)
        {
            float r = DatosMesa.RadioBola;
            Vector2 p = Posiciones[i];
            if (p.x >= DatosMesa.X0 + r && p.x <= DatosMesa.X1 - r && p.y >= DatosMesa.Y0 + r && p.y <= DatosMesa.Y1 - r)
                return; // lejos de toda goma

            Vector2 v = Velocidades[i];
            float velImpacto = 0f;

            for (int k = 0; k < _gomas.Length; k++)
            {
                Vector2 ab = _gomas[k].B - _gomas[k].A;
                float t = Mathf.Clamp01(Vector2.Dot(p - _gomas[k].A, ab) / ab.sqrMagnitude);
                Vector2 diff = p - (_gomas[k].A + ab * t);
                float distSq = diff.sqrMagnitude;
                if (distSq >= r * r || distSq < 1e-8f) continue;

                float dist = Mathf.Sqrt(distSq);
                Vector2 n = diff / dist;
                p += n * (r - dist);

                float vn = Vector2.Dot(v, n);
                if (vn >= 0f) continue;

                bool bandaLimpia = _gomas[k].Tangente.sqrMagnitude > 0f && t > 0f && t < 1f;
                v -= n * ((1f + (bandaLimpia ? RestitucionBandas : RestitucionBoca)) * vn);
                if (i == 0 && bandaLimpia) AplicarEfectoLateral(ref v, _gomas[k].Tangente, -vn);
                velImpacto = Mathf.Max(velImpacto, -vn);
            }

            // Tope de seguridad: ninguna bola sale del marco.
            float margen = DatosMesa.RadioTronera;
            p.x = Mathf.Clamp(p.x, DatosMesa.X0 - margen, DatosMesa.X1 + margen);
            p.y = Mathf.Clamp(p.y, DatosMesa.Y0 - margen, DatosMesa.Y1 + margen);

            Posiciones[i] = p;
            Velocidades[i] = v;

            if (registrarAudio && velImpacto > 18f)
                GolpesPendientes.Add(new GolpeAudio(p, Mathf.Clamp01(velImpacto / 400f), true));
        }

        private void AplicarEfectoLateral(ref Vector2 v, Vector2 tangenteBanda, float velImpacto)
        {
            if (Mathf.Abs(_efectoX) < 0.01f) return;
            v += tangenteBanda * (_efectoX * velImpacto * 0.42f);
            _efectoX *= 0.5f;
        }

        private void AplicarRoce(float dt)
        {
            float factor = Mathf.Exp(-RoceProporcional * dt);
            for (int i = 0; i < CantidadBolas; i++)
            {
                if (!EnMesa[i]) continue;
                Vector2 v = Velocidades[i];
                float mag = v.magnitude;
                if (mag <= 0f) continue;

                float nuevoMag = mag * factor - RoceLineal * dt;
                if (nuevoMag <= VelocidadMinima)
                {
                    Velocidades[i] = Vector2.zero;
                }
                else
                {
                    Velocidades[i] = v * (nuevoMag / mag);
                }
            }
        }

        public bool EsPosicionBlancaValida(Vector2 pos)
        {
            float r = DatosMesa.RadioBola;
            if (pos.x < DatosMesa.X0 + r || pos.x > DatosMesa.X1 - r ||
                pos.y < DatosMesa.Y0 + r || pos.y > DatosMesa.Y1 - r)
                return false;

            float minDist2 = (2f * r + 0.5f) * (2f * r + 0.5f);
            for (int i = 1; i < CantidadBolas; i++)
            {
                if (!EnMesa[i]) continue;
                if ((Posiciones[i] - pos).sqrMagnitude < minDist2)
                    return false;
            }
            return true;
        }

        public Vector2 BuscarPosicionBlancaLibre(Vector2 preferida)
        {
            float r = DatosMesa.RadioBola;
            float cx = Mathf.Clamp(preferida.x, DatosMesa.X0 + r, DatosMesa.X1 - r);
            float cy = Mathf.Clamp(preferida.y, DatosMesa.Y0 + r, DatosMesa.Y1 - r);
            var candidata = new Vector2(cx, cy);
            if (EsPosicionBlancaValida(candidata)) return candidata;

            for (float rad = 4f; rad <= 120f; rad += 4f)
            {
                for (int a = 0; a < 16; a++)
                {
                    float ang = a * (Mathf.PI * 2f / 16f);
                    var p = new Vector2(
                        Mathf.Clamp(cx + Mathf.Cos(ang) * rad, DatosMesa.X0 + r, DatosMesa.X1 - r),
                        Mathf.Clamp(cy + Mathf.Sin(ang) * rad, DatosMesa.Y0 + r, DatosMesa.Y1 - r));
                    if (EsPosicionBlancaValida(p)) return p;
                }
            }
            return new Vector2(DatosMesa.CabeceraX, DatosMesa.CentroY);
        }
    }
}
