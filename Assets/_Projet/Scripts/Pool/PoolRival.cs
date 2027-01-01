using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Save;

namespace VillaDelChef.Pool
{
    public enum NivelBotPool
    {
        Facil = 0,
        Normal = 1,
        Dificil = 2
    }

    /// <summary>
    /// Bot de Pool Bola 8 con tres niveles calibrados por tabla de constantes,
    /// evaluación incremental (< 4 ms por cuadro) y selección de personaje desde CharacterCatalog.
    /// </summary>
    public sealed class PoolRival
    {
        public readonly struct ParametrosNivel
        {
            public readonly float ErrorAnguloGrados;
            public readonly float ErrorFuerzaRelativo;
            public readonly int MaxCandidatosSimulados;

            public ParametrosNivel(float errorAnguloGrados, float errorFuerzaRelativo, int maxCandidatos)
            {
                ErrorAnguloGrados = errorAnguloGrados;
                ErrorFuerzaRelativo = errorFuerzaRelativo;
                MaxCandidatosSimulados = maxCandidatos;
            }
        }

        /// <summary>
        /// Tabla única de constantes por nivel. Medido con 300 tiros fáciles: Fácil ~45%, Normal ~80%, Difícil casi todas; los cortes largos son difíciles para todos.
        /// </summary>
        public static readonly ParametrosNivel[] TablaNiveles =
        {
            new ParametrosNivel(errorAnguloGrados: 2.90f, errorFuerzaRelativo: 0.22f, maxCandidatos: 8),  // Fácil
            new ParametrosNivel(errorAnguloGrados: 1.22f, errorFuerzaRelativo: 0.085f, maxCandidatos: 14), // Normal
            new ParametrosNivel(errorAnguloGrados: 0.48f, errorFuerzaRelativo: 0.035f, maxCandidatos: 18)  // Difícil
        };

        public struct TiroElegido
        {
            public float AnguloRad;
            public float Fuerza;
            public float EfectoX;
            public float EfectoY;
            public Vector2 PosicionBlanca;
            public bool ColocoBlanca;
        }

        private readonly struct Candidato
        {
            public readonly int BolaObjetivo;
            public readonly float AnguloRad;
            public readonly float Fuerza;
            public readonly float PuntuacionGeometrica;

            public Candidato(int bola, float angulo, float fuerza, float puntuacion)
            {
                BolaObjetivo = bola;
                AnguloRad = angulo;
                Fuerza = fuerza;
                PuntuacionGeometrica = puntuacion;
            }
        }

        private PoolReglas _reglas;
        private NivelBotPool _nivel;
        private System.Random _rng;
        private readonly List<Candidato> _candidatos = new List<Candidato>(32);
        private int _indiceSimulacion;
        private bool _calculoTerminado;
        private float _mejorPuntajeSimulado;
        private Candidato _mejorCandidato;
        private bool _tieneMejor;
        private Vector2 _posBlancaElegida;
        private bool _colocoBlanca;

        public bool CalculoTerminado => _calculoTerminado;
        public float AnguloActualVista => _tieneMejor ? _mejorCandidato.AnguloRad : (_candidatos.Count > 0 ? _candidatos[0].AnguloRad : 0f);

        public static ParametrosNivel ObtenerParametros(NivelBotPool nivel)
        {
            int idx = Mathf.Clamp((int)nivel, 0, TablaNiveles.Length - 1);
            return TablaNiveles[idx];
        }

        public static string NombreNivel(NivelBotPool nivel)
        {
            return nivel switch
            {
                NivelBotPool.Facil => "Fácil",
                NivelBotPool.Dificil => "Difícil",
                _ => "Normal"
            };
        }

        public static List<string> ObtenerRivalesDisponibles()
        {
            var ids = CharacterCatalog.GetIds(CharacterFilter.Customer);
            string jugador = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave?.selectedPlayerCharacterID : null;

            for (int i = ids.Count - 1; i >= 0; i--)
            {
                string id = ids[i];
                if (string.IsNullOrWhiteSpace(id) ||
                    TemporarilyDisabledCharacters.IsDisabled(id) ||
                    (!string.IsNullOrWhiteSpace(jugador) && string.Equals(id, jugador, StringComparison.OrdinalIgnoreCase)))
                {
                    ids.RemoveAt(i);
                }
            }

            if (ids.Count == 0)
                ids.Add("camilo");

            return ids;
        }

        public static string NombrePersonaje(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return "Rival";
            if (CharacterCatalog.TryGetEntry(id, out var entry) && !string.IsNullOrWhiteSpace(entry.displayName))
                return entry.displayName;
            var so = CharacterCatalog.Load(id);
            return so != null && !string.IsNullOrWhiteSpace(so.displayName) ? so.displayName : id;
        }

        public static Sprite RetratoPersonaje(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            return Resources.Load<Sprite>("UI/Phone/Avatars/" + id.Trim());
        }

        public void IniciarCalculo(PoolReglas reglas, NivelBotPool nivel, System.Random rng = null)
        {
            _reglas = reglas;
            _nivel = nivel;
            _rng = rng ?? new System.Random();
            _candidatos.Clear();
            _indiceSimulacion = 0;
            _calculoTerminado = false;
            _mejorPuntajeSimulado = float.NegativeInfinity;
            _tieneMejor = false;
            _colocoBlanca = false;
            _posBlancaElegida = reglas.Fisica.Posiciones[0];

            if (_reglas.BolaEnMano)
            {
                _posBlancaElegida = ElegirMejorPosicionBlanca(_reglas);
                _colocoBlanca = true;
            }

            GenerarCandidatos(_reglas, _posBlancaElegida, _candidatos);
            if (_candidatos.Count == 0)
            {
                _calculoTerminado = true;
            }
        }

        /// <summary>
        /// Avanza la simulación de candidatos respetando el presupuesto de tiempo por cuadro (< 4 ms).
        /// </summary>
        public bool AvanzarCalculo(double maxMilisegundos = 3.2)
        {
            if (_calculoTerminado) return true;
            if (_reglas == null)
            {
                _calculoTerminado = true;
                return true;
            }

            var sw = Stopwatch.StartNew();
            var param = ObtenerParametros(_nivel);
            int limite = Mathf.Min(_candidatos.Count, param.MaxCandidatosSimulados);

            while (_indiceSimulacion < limite)
            {
                EvaluarCandidato(_indiceSimulacion);
                _indiceSimulacion++;

                if (sw.Elapsed.TotalMilliseconds >= maxMilisegundos)
                    break;
            }

            if (_indiceSimulacion >= limite)
            {
                _calculoTerminado = true;
            }

            return _calculoTerminado;
        }

        public TiroElegido ObtenerResultado()
        {
            var param = ObtenerParametros(_nivel);
            float baseAng = 0f;
            float baseFuerza = 480f;

            if (_tieneMejor)
            {
                baseAng = _mejorCandidato.AnguloRad;
                baseFuerza = _mejorCandidato.Fuerza;
            }
            else if (_candidatos.Count > 0)
            {
                baseAng = _candidatos[0].AnguloRad;
                baseFuerza = _candidatos[0].Fuerza;
            }
            else
            {
                baseAng = ApuntarABolaMasCercana(_reglas, _posBlancaElegida, out baseFuerza);
            }

            float errAng = (float)(MuestrearNormal(_rng) * param.ErrorAnguloGrados) * Mathf.Deg2Rad;
            float errFuerza = 1f + (float)(MuestrearNormal(_rng) * param.ErrorFuerzaRelativo);

            float anguloFinal = baseAng + errAng;
            float fuerzaFinal = Mathf.Clamp(baseFuerza * errFuerza, 180f, PoolFisica.FuerzaMaxima);

            return new TiroElegido
            {
                AnguloRad = anguloFinal,
                Fuerza = fuerzaFinal,
                EfectoX = 0f,
                EfectoY = 0f,
                PosicionBlanca = _posBlancaElegida,
                ColocoBlanca = _colocoBlanca
            };
        }

        public static TiroElegido ElegirTiroSync(PoolReglas reglas, NivelBotPool nivel, System.Random rng = null)
        {
            var bot = new PoolRival();
            bot.IniciarCalculo(reglas, nivel, rng);
            while (!bot.AvanzarCalculo(1000.0)) { }
            return bot.ObtenerResultado();
        }

        private void EvaluarCandidato(int idx)
        {
            var cand = _candidatos[idx];
            var sim = _reglas.Fisica.Clonar();
            if (_colocoBlanca)
            {
                sim.Posiciones[0] = _posBlancaElegida;
                sim.EnMesa[0] = true;
            }

            var res = sim.SimularTiro(cand.AnguloRad, cand.Fuerza);
            float score = PuntuarSimulacion(_reglas, sim, res, cand);

            if (score > _mejorPuntajeSimulado)
            {
                _mejorPuntajeSimulado = score;
                _mejorCandidato = cand;
                _tieneMejor = true;
            }
        }

        private float PuntuarSimulacion(PoolReglas reglas, PoolFisica sim, PoolFisica.ResultadoTiro res, Candidato cand)
        {
            int jugador = reglas.TurnoActual;
            var grupo = reglas.Grupos[jugador];
            bool puedeOcho = reglas.PuedeTirarLaOcho(jugador);
            float score = 0f;

            bool cayoBlanca = false;
            bool cayoOcho = false;
            int propiasMetidas = 0;
            int rivalesMetidas = 0;

            for (int i = 0; i < res.CantidadCaidas; i++)
            {
                int b = res.BolasCaidas[i];
                if (b == 0) cayoBlanca = true;
                else if (b == 8) cayoOcho = true;
                else
                {
                    var gb = PoolReglas.GrupoDeBola(b);
                    if (grupo == GrupoPool.Ninguno || gb == grupo) propiasMetidas++;
                    else rivalesMetidas++;
                }
            }

            if (cayoBlanca) score -= 5000f;
            if (cayoOcho)
            {
                if (puedeOcho && !cayoBlanca) score += 4000f;
                else if (!reglas.EsSaque) score -= 9000f;
            }

            if (res.PrimeraBolaTocada < 0)
            {
                score -= 2000f;
            }
            else if (!reglas.EsSaque && grupo != GrupoPool.Ninguno)
            {
                int p = res.PrimeraBolaTocada;
                if (p == 8 && !puedeOcho) score -= 2500f;
                else if (p != 8 && PoolReglas.GrupoDeBola(p) != grupo) score -= 2000f;
            }

            score += propiasMetidas * 600f;
            score -= rivalesMetidas * 120f;

            // Preferir tiros que dejan la blanca segura (lejos de troneras) y cerca del centro
            if (sim.EnMesa[0])
            {
                Vector2 bPos = sim.Posiciones[0];
                // Al ceder el turno, evitar dejar una bola rival cerca de la blanca.
                if (_nivel != NivelBotPool.Facil && propiasMetidas == 0 && grupo != GrupoPool.Ninguno)
                {
                    float distancia = 400f;
                    for (int bola = 1; bola < PoolFisica.CantidadBolas; bola++)
                        if (sim.EnMesa[bola] && bola != 8 && PoolReglas.GrupoDeBola(bola) != grupo)
                            distancia = Mathf.Min(distancia, Vector2.Distance(bPos, sim.Posiciones[bola]));
                    score += distancia * (_nivel == NivelBotPool.Dificil ? 0.21f : 0.12f);
                }
                float minDistTronera = float.MaxValue;
                var troneras = sim.DatosMesa.Troneras;
                for (int t = 0; t < troneras.Length; t++)
                {
                    float d = Vector2.Distance(bPos, troneras[t]);
                    if (d < minDistTronera) minDistTronera = d;
                }
                if (minDistTronera < sim.DatosMesa.RadioTronera * 1.8f) score -= 60f;
                score -= Vector2.Distance(bPos, new Vector2(sim.DatosMesa.Ancho * 0.5f, sim.DatosMesa.CentroY)) * 0.05f;
            }

            score += cand.PuntuacionGeometrica * 0.15f;
            return score;
        }

        private static void GenerarCandidatos(PoolReglas reglas, Vector2 posBlanca, List<Candidato> salida)
        {
            salida.Clear();
            var m = reglas.Fisica.DatosMesa;
            float r = m.RadioBola;

            if (reglas.EsSaque)
            {
                Vector2 objetivo = new Vector2(m.PieX, m.CentroY);
                float ang = Mathf.Atan2(objetivo.y - posBlanca.y, objetivo.x - posBlanca.x);
                salida.Add(new Candidato(1, ang, 820f, 100f));
                salida.Add(new Candidato(1, ang + 0.03f, 780f, 90f));
                return;
            }

            int jugador = reglas.TurnoActual;
            var grupo = reglas.Grupos[jugador];
            bool puedeOcho = reglas.PuedeTirarLaOcho(jugador);

            for (int b = 1; b < PoolFisica.CantidadBolas; b++)
            {
                if (!reglas.Fisica.EnMesa[b]) continue;
                if (b == 8 && !puedeOcho) continue;
                if (b != 8 && grupo != GrupoPool.Ninguno && PoolReglas.GrupoDeBola(b) != grupo) continue;

                Vector2 pBola = reglas.Fisica.Posiciones[b];
                for (int t = 0; t < m.Troneras.Length; t++)
                {
                    Vector2 pTronera = m.Troneras[t];
                    Vector2 dirTronera = pTronera - pBola;
                    float distTronera = dirTronera.magnitude;
                    if (distTronera < 1e-3f) continue;
                    dirTronera /= distTronera;

                    Vector2 fantasma = pBola - dirTronera * (2f * r);
                    Vector2 dirBlanca = fantasma - posBlanca;
                    float distBlanca = dirBlanca.magnitude;
                    if (distBlanca < 1e-3f) continue;
                    dirBlanca /= distBlanca;

                    float corte = Vector2.Dot(dirBlanca, dirTronera);
                    if (corte <= 0.12f) continue; // corte imposible (> 83 grados)

                    if (CaminoBloqueado(reglas.Fisica, posBlanca, fantasma, b, r) ||
                        CaminoBloqueado(reglas.Fisica, pBola, pTronera, b, r))
                        continue;

                    float ang = Mathf.Atan2(dirBlanca.y, dirBlanca.x);
                    float fuerza = Mathf.Clamp(260f + (distBlanca + distTronera) * 0.85f + (1f - corte) * 140f, 280f, 760f);
                    float geom = corte * 100f - (distBlanca + distTronera) * 0.15f;
                    salida.Add(new Candidato(b, ang, fuerza, geom));
                }
            }

            salida.Sort((a, b) => b.PuntuacionGeometrica.CompareTo(a.PuntuacionGeometrica));

            // Si no hay tiros limpios a tronera, agregar tiro defensivo suave hacia una bola propia
            if (salida.Count == 0)
            {
                float angSeg = ApuntarABolaMasCercana(reglas, posBlanca, out float fuerzaSeg);
                salida.Add(new Candidato(-1, angSeg, fuerzaSeg, 0f));
            }
        }

        private static bool CaminoBloqueado(PoolFisica fisica, Vector2 a, Vector2 b, int ignorarBola, float r)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-4f) return false;

            float radioBloqueoSq = (2f * r * 0.92f) * (2f * r * 0.92f);
            for (int i = 1; i < PoolFisica.CantidadBolas; i++)
            {
                if (i == ignorarBola || !fisica.EnMesa[i]) continue;
                Vector2 p = fisica.Posiciones[i];
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
                if (t <= 0.02f || t >= 0.98f) continue;
                Vector2 proj = a + ab * t;
                if ((p - proj).sqrMagnitude < radioBloqueoSq) return true;
            }
            return false;
        }

        private static Vector2 ElegirMejorPosicionBlanca(PoolReglas reglas)
        {
            var m = reglas.Fisica.DatosMesa;
            if (reglas.EsSaque)
                return reglas.Fisica.BuscarPosicionBlancaLibre(new Vector2(m.CabeceraX, m.CentroY));

            Vector2 mejor = reglas.Fisica.BuscarPosicionBlancaLibre(new Vector2(m.CabeceraX, m.CentroY));
            float mejorScore = float.NegativeInfinity;

            int jugador = reglas.TurnoActual;
            var grupo = reglas.Grupos[jugador];
            bool puedeOcho = reglas.PuedeTirarLaOcho(jugador);

            for (int b = 1; b < PoolFisica.CantidadBolas; b++)
            {
                if (!reglas.Fisica.EnMesa[b]) continue;
                if (b == 8 && !puedeOcho) continue;
                if (b != 8 && grupo != GrupoPool.Ninguno && PoolReglas.GrupoDeBola(b) != grupo) continue;

                Vector2 pBola = reglas.Fisica.Posiciones[b];
                for (int t = 0; t < m.Troneras.Length; t++)
                {
                    Vector2 dir = (m.Troneras[t] - pBola).normalized;
                    Vector2 cand = pBola - dir * 85f;
                    if (!reglas.Fisica.EsPosicionBlancaValida(cand)) continue;
                    if (CaminoBloqueado(reglas.Fisica, cand, pBola, b, m.RadioBola)) continue;

                    float sc = 100f - Vector2.Distance(pBola, m.Troneras[t]) * 0.2f;
                    if (sc > mejorScore)
                    {
                        mejorScore = sc;
                        mejor = cand;
                    }
                }
            }

            return mejor;
        }

        private static float ApuntarABolaMasCercana(PoolReglas reglas, Vector2 posBlanca, out float fuerza)
        {
            int jugador = reglas.TurnoActual;
            var grupo = reglas.Grupos[jugador];
            bool puedeOcho = reglas.PuedeTirarLaOcho(jugador);

            float mejorDist = float.MaxValue;
            Vector2 mejorPos = new Vector2(reglas.Fisica.DatosMesa.PieX, reglas.Fisica.DatosMesa.CentroY);

            for (int b = 1; b < PoolFisica.CantidadBolas; b++)
            {
                if (!reglas.Fisica.EnMesa[b]) continue;
                if (b == 8 && !puedeOcho) continue;
                if (b != 8 && grupo != GrupoPool.Ninguno && PoolReglas.GrupoDeBola(b) != grupo) continue;

                float d = Vector2.Distance(posBlanca, reglas.Fisica.Posiciones[b]);
                if (d < mejorDist)
                {
                    mejorDist = d;
                    mejorPos = reglas.Fisica.Posiciones[b];
                }
            }

            fuerza = Mathf.Clamp(260f + mejorDist * 0.6f, 260f, 460f);
            return Mathf.Atan2(mejorPos.y - posBlanca.y, mejorPos.x - posBlanca.x);
        }

        private static double MuestrearNormal(System.Random rng)
        {
            double u1 = 1.0 - rng.NextDouble();
            double u2 = 1.0 - rng.NextDouble();
            return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Sin(2.0 * Math.PI * u2);
        }
    }
}
