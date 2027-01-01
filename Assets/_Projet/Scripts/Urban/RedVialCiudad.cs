using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Red vial pura de Vicuña Centro (sin MonoBehaviour).
    /// Modela las calles del centro como tramos de doble pista (5 casillas de ancho,
    /// circulación estricta por la derecha) con esquinas ortogonales, cálculo de rutas
    /// y resolución de puntos de vereda caminables libres de colisionadores.
    /// </summary>
    public static class RedVialCiudad
    {
        public const float AnchoCalleCentro = 5f;
        public const float RadioCalzadaCentro = AnchoCalleCentro * 0.5f; // 2.5 casillas desde el eje
        public const float DesplazamientoPistaDerecha = 1.25f;          // Centro de la pista derecha
        public const float DesplazamientoVereda = 3.25f;                // Centro de la vereda junto a la solera

        /// <summary>
        /// Ejes verticales canónicos del damero de Vicuña (fuente única compartida con el builder).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, float> CityVerticalAxes =
            new Dictionary<string, float>(StringComparer.Ordinal)
            {
                ["San Martín"] = 22.5f,
                ["Arturo Prat"] = 89.5f,
                ["Infante"] = -20f,
                ["Freire"] = -63f,
                ["Sargento Aldea"] = -92f,
                ["José Miguel Carrera"] = 129f,
                ["Condell"] = 169f,
                ["Baquedano"] = 198f
            };

        /// <summary>
        /// Ejes horizontales canónicos del damero de Vicuña (fuente única compartida con el builder).
        /// </summary>
        public static readonly IReadOnlyDictionary<string, float> CityHorizontalAxes =
            new Dictionary<string, float>(StringComparer.Ordinal)
            {
                ["Gabriela Mistral"] = 55.5f,
                ["Chacabuco"] = -1.5f,
                ["O'Higgins"] = -43f,
                ["Yungay"] = 97f,
                ["Independencia"] = 192f,
                ["Capitán Ignacio Carrera Pinto"] = 163f,
                ["Alameda Las Delicias"] = -88f
            };

        // Arreglos ordenados para búsqueda rápida sin asignaciones por cuadro.
        private static readonly float[] VerticalCoordsOrdenadas = { -92f, -63f, -20f, 22.5f, 89.5f, 129f, 169f, 198f };
        private static readonly float[] HorizontalCoordsOrdenadas = { -88f, -43f, -1.5f, 55.5f, 97f, 163f, 192f };

        private readonly struct ReglaSentido
        {
            public readonly int SentidoPrincipal; // +1 (Norte/Oriente), -1 (Sur/Poniente), 0 (doble vía)
            public readonly string CorteMinNombre;
            public readonly string CorteMaxNombre;
            public readonly int SentidoSobreCorteMax;

            public ReglaSentido(int sentidoPrincipal, string corteMinNombre = null, string corteMaxNombre = null, int sentidoSobreCorteMax = 0)
            {
                SentidoPrincipal = sentidoPrincipal;
                CorteMinNombre = corteMinNombre;
                CorteMaxNombre = corteMaxNombre;
                SentidoSobreCorteMax = sentidoSobreCorteMax;
            }
        }

        // Tabla única de sentidos reales (mismo orden que VerticalCoordsOrdenadas y HorizontalCoordsOrdenadas).
        private static readonly ReglaSentido[] SentidosVerticales =
        {
            new ReglaSentido(0),                                                              // -92: Sargento Aldea
            new ReglaSentido(+1, "Alameda Las Delicias", "Yungay", 0),                        // -63: Freire
            new ReglaSentido(-1, "Alameda Las Delicias", "Yungay", 0),                        // -20: Infante
            new ReglaSentido(+1, "Alameda Las Delicias", "Independencia", 0),                 // 22.5: San Martín
            new ReglaSentido(-1, "Alameda Las Delicias", "Independencia", 0),                 // 89.5: Arturo Prat
            new ReglaSentido(+1, "Alameda Las Delicias", "Yungay", 0),                        // 129: José Miguel Carrera
            new ReglaSentido(-1, "Alameda Las Delicias", "Yungay", 0),                        // 169: Condell
            new ReglaSentido(+1, "Alameda Las Delicias", "Independencia", 0)                  // 198: Baquedano
        };

        private static readonly ReglaSentido[] SentidosHorizontales =
        {
            new ReglaSentido(0),   // -88: Alameda Las Delicias
            new ReglaSentido(+1),  // -43: O'Higgins
            new ReglaSentido(-1),  // -1.5: Chacabuco
            new ReglaSentido(+1),  // 55.5: Gabriela Mistral
            new ReglaSentido(-1),  // 97: Yungay
            new ReglaSentido(0),   // 163: Capitán Ignacio Carrera Pinto
            new ReglaSentido(0)    // 192: Independencia
        };

        /// <summary>Trozo de una calle que en la ciudad dibujada no tiene asfalto (hay sitios o casas).</summary>
        private readonly struct TramoSinCalzada
        {
            public readonly bool EsVertical;
            public readonly int EjeIdx;
            public readonly float Desde;
            public readonly float Hasta;

            public TramoSinCalzada(bool esVertical, int ejeIdx, float desde, float hasta)
            {
                EsVertical = esVertical;
                EjeIdx = ejeIdx;
                Desde = desde;
                Hasta = hasta;
            }
        }

        // Medido sobre las fotos de las 16 secciones: estas calles terminan antes de cruzar todo el centro.
        private static readonly TramoSinCalzada[] TramosSinCalzada =
        {
            new TramoSinCalzada(true, 2, 117f, float.PositiveInfinity),  // Infante, al norte de Yungay
            new TramoSinCalzada(false, 5, -23f, 15f),                    // Carrera Pinto, entre Infante y San Martín
            new TramoSinCalzada(false, 5, 101f, float.PositiveInfinity)  // Carrera Pinto, al oriente de Prat
        };

        private static readonly Collider2D[] _overlapBuffer = new Collider2D[16];

        public static IReadOnlyList<float> EjesVerticalesOrdenados => VerticalCoordsOrdenadas;
        public static IReadOnlyList<float> EjesHorizontalesOrdenados => HorizontalCoordsOrdenadas;

        /// <summary>Indica si la calle tiene asfalto a la altura de <paramref name="coordenada"/>.</summary>
        public static bool HayCalzada(bool esVertical, int ejeIdx, float coordenada)
        {
            for (int i = 0; i < TramosSinCalzada.Length; i++)
            {
                TramoSinCalzada t = TramosSinCalzada[i];
                if (t.EsVertical == esVertical && t.EjeIdx == ejeIdx && coordenada > t.Desde && coordenada < t.Hasta)
                    return false;
            }
            return true;
        }

        private static bool TramoConCalzada(bool esVertical, int ejeIdx, float minC, float maxC)
        {
            for (int i = 0; i < TramosSinCalzada.Length; i++)
            {
                TramoSinCalzada t = TramosSinCalzada[i];
                if (t.EsVertical == esVertical && t.EjeIdx == ejeIdx && maxC > t.Desde + 0.01f && minC < t.Hasta - 0.01f)
                    return false;
            }
            return true;
        }

        /// <summary>Lleva la coordenada al trozo con asfalto más cercano de esa calle.</summary>
        private static float AjustarACalzada(bool esVertical, int ejeIdx, float coordenada)
        {
            for (int i = 0; i < TramosSinCalzada.Length; i++)
            {
                TramoSinCalzada t = TramosSinCalzada[i];
                if (t.EsVertical != esVertical || t.EjeIdx != ejeIdx || coordenada <= t.Desde || coordenada >= t.Hasta)
                    continue;
                return coordenada - t.Desde <= t.Hasta - coordenada ? t.Desde : t.Hasta;
            }
            return coordenada;
        }

        /// <summary>
        /// Devuelve el sentido real de circulación en el eje indicado a la altura de <paramref name="coordenada"/>:
        /// +1 (Norte +Y u Oriente +X), -1 (Sur -Y o Poniente -X) o 0 (doble vía).
        /// </summary>
        public static int SentidoEn(bool esVertical, int ejeIdx, float coordenada)
        {
            if (esVertical)
            {
                if (ejeIdx < 0 || ejeIdx >= SentidosVerticales.Length) return 0;
                ReglaSentido r = SentidosVerticales[ejeIdx];
                if (r.SentidoPrincipal == 0) return 0;
                float cMin = !string.IsNullOrEmpty(r.CorteMinNombre) && CityHorizontalAxes.TryGetValue(r.CorteMinNombre, out float vMin)
                    ? vMin : float.NegativeInfinity;
                float cMax = !string.IsNullOrEmpty(r.CorteMaxNombre) && CityHorizontalAxes.TryGetValue(r.CorteMaxNombre, out float vMax)
                    ? vMax : float.PositiveInfinity;
                if (coordenada > cMax) return r.SentidoSobreCorteMax;
                if (coordenada < cMin) return 0;
                return r.SentidoPrincipal;
            }
            else
            {
                if (ejeIdx < 0 || ejeIdx >= SentidosHorizontales.Length) return 0;
                return SentidosHorizontales[ejeIdx].SentidoPrincipal;
            }
        }

        /// <summary>
        /// Devuelve true si la dirección dada va a contramano en la calle de <paramref name="posicion"/>.
        /// Siempre devuelve false dentro de los cruces o fuera de la calzada.
        /// </summary>
        public static bool EsContramano(Vector2 posicion, Vector2 direccion)
        {
            if (direccion.sqrMagnitude < 1e-6f) return false;

            float minX = VerticalCoordsOrdenadas[0] - RadioCalzadaCentro;
            float maxX = VerticalCoordsOrdenadas[VerticalCoordsOrdenadas.Length - 1] + RadioCalzadaCentro;
            float minY = HorizontalCoordsOrdenadas[0] - RadioCalzadaCentro;
            float maxY = HorizontalCoordsOrdenadas[HorizontalCoordsOrdenadas.Length - 1] + RadioCalzadaCentro;

            int vIdx = -1;
            if (posicion.y >= minY && posicion.y <= maxY)
            {
                for (int i = 0; i < VerticalCoordsOrdenadas.Length; i++)
                {
                    if (Mathf.Abs(posicion.x - VerticalCoordsOrdenadas[i]) <= RadioCalzadaCentro)
                    {
                        vIdx = i;
                        break;
                    }
                }
            }

            int hIdx = -1;
            if (posicion.x >= minX && posicion.x <= maxX)
            {
                for (int i = 0; i < HorizontalCoordsOrdenadas.Length; i++)
                {
                    if (Mathf.Abs(posicion.y - HorizontalCoordsOrdenadas[i]) <= RadioCalzadaCentro)
                    {
                        hIdx = i;
                        break;
                    }
                }
            }

            // En cruces (intersección de eje vertical y horizontal) nunca es contramano.
            if (vIdx >= 0 && hIdx >= 0) return false;

            if (vIdx >= 0)
            {
                int sentido = SentidoEn(true, vIdx, posicion.y);
                return sentido != 0 && direccion.y * sentido < -0.1f;
            }

            if (hIdx >= 0)
            {
                int sentido = SentidoEn(false, hIdx, posicion.x);
                return sentido != 0 && direccion.x * sentido < -0.1f;
            }

            return false;
        }

        /// <summary>
        /// Vector normal hacia la derecha respecto de una dirección de avance en 2D.
        /// Este (+X) -> Sur (-Y); Oeste (-X) -> Norte (+Y); Norte (+Y) -> Este (+X); Sur (-Y) -> Oeste (-X).
        /// </summary>
        public static Vector2 NormalDerecha(Vector2 direccion)
        {
            if (direccion.sqrMagnitude < 1e-6f)
                return Vector2.down;
            Vector2 n = direccion.normalized;
            return new Vector2(n.y, -n.x);
        }

        /// <summary>
        /// Devuelve true si la posición cae sobre la calzada (asfalto) de alguna calle del centro.
        /// </summary>
        public static bool EstaEnCalzada(Vector2 posicion)
        {
            float minX = VerticalCoordsOrdenadas[0] - RadioCalzadaCentro;
            float maxX = VerticalCoordsOrdenadas[VerticalCoordsOrdenadas.Length - 1] + RadioCalzadaCentro;
            float minY = HorizontalCoordsOrdenadas[0] - RadioCalzadaCentro;
            float maxY = HorizontalCoordsOrdenadas[HorizontalCoordsOrdenadas.Length - 1] + RadioCalzadaCentro;

            if (posicion.y >= minY && posicion.y <= maxY)
            {
                for (int i = 0; i < VerticalCoordsOrdenadas.Length; i++)
                {
                    if (Mathf.Abs(posicion.x - VerticalCoordsOrdenadas[i]) <= RadioCalzadaCentro &&
                        HayCalzada(true, i, posicion.y))
                        return true;
                }
            }

            if (posicion.x >= minX && posicion.x <= maxX)
            {
                for (int i = 0; i < HorizontalCoordsOrdenadas.Length; i++)
                {
                    if (Mathf.Abs(posicion.y - HorizontalCoordsOrdenadas[i]) <= RadioCalzadaCentro &&
                        HayCalzada(false, i, posicion.x))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Devuelve el punto de pista más cercano a <paramref name="posicion"/> respetando la pista derecha.
        /// </summary>
        public static Vector2 PuntoDePistaMasCercano(Vector2 posicion)
        {
            return PuntoDePistaMasCercano(posicion, Vector2.zero, out _);
        }

        /// <summary>
        /// Devuelve el punto de pista más cercano a <paramref name="posicion"/> y la dirección de avance de esa pista.
        /// </summary>
        public static Vector2 PuntoDePistaMasCercano(Vector2 posicion, Vector2 direccionPreferida, out Vector2 direccionPista)
        {
            float minX = VerticalCoordsOrdenadas[0];
            float maxX = VerticalCoordsOrdenadas[VerticalCoordsOrdenadas.Length - 1];
            float minY = HorizontalCoordsOrdenadas[0];
            float maxY = HorizontalCoordsOrdenadas[HorizontalCoordsOrdenadas.Length - 1];

            float limitadaX = Mathf.Clamp(posicion.x, minX, maxX);
            float limitadaY = Mathf.Clamp(posicion.y, minY, maxY);
            float clampedX = limitadaX;
            float clampedY = limitadaY;

            float bestDistSq = float.MaxValue;
            bool bestEsVertical = false;
            int bestIdx = 2;
            float bestCoord = HorizontalCoordsOrdenadas[2]; // Chacabuco por defecto

            for (int i = 0; i < VerticalCoordsOrdenadas.Length; i++)
            {
                float vx = VerticalCoordsOrdenadas[i];
                float dx = posicion.x - vx;
                float enCalle = AjustarACalzada(true, i, limitadaY);
                float dy = posicion.y - enCalle;
                float d2 = dx * dx + dy * dy;
                if (d2 < bestDistSq)
                {
                    clampedY = enCalle;
                    bestDistSq = d2;
                    bestEsVertical = true;
                    bestIdx = i;
                    bestCoord = vx;
                }
            }

            for (int i = 0; i < HorizontalCoordsOrdenadas.Length; i++)
            {
                float hy = HorizontalCoordsOrdenadas[i];
                float enCalle = AjustarACalzada(false, i, limitadaX);
                float dx = posicion.x - enCalle;
                float dy = posicion.y - hy;
                float d2 = dx * dx + dy * dy;
                if (d2 < bestDistSq)
                {
                    clampedX = enCalle;
                    bestDistSq = d2;
                    bestEsVertical = false;
                    bestIdx = i;
                    bestCoord = hy;
                }
            }

            if (bestEsVertical)
            {
                int sentido = SentidoEn(true, bestIdx, clampedY);
                float dirY;
                if (sentido != 0)
                    dirY = sentido; // En calle de un sentido se ignora dirección preferida y lado
                else if (Mathf.Abs(direccionPreferida.y) > 0.1f)
                    dirY = direccionPreferida.y >= 0f ? 1f : -1f;
                else
                    dirY = posicion.x >= bestCoord ? 1f : -1f; // Este = Norte (+Y), Oeste = Sur (-Y)

                direccionPista = new Vector2(0f, dirY);
                float laneX = bestCoord + (dirY > 0f ? DesplazamientoPistaDerecha : -DesplazamientoPistaDerecha);
                return new Vector2(laneX, clampedY);
            }
            else
            {
                int sentido = SentidoEn(false, bestIdx, clampedX);
                float dirX;
                if (sentido != 0)
                    dirX = sentido; // En calle de un sentido se ignora dirección preferida y lado
                else if (Mathf.Abs(direccionPreferida.x) > 0.1f)
                    dirX = direccionPreferida.x >= 0f ? 1f : -1f;
                else
                    dirX = posicion.y <= bestCoord ? 1f : -1f; // Sur = Este (+X), Norte = Oeste (-X)

                direccionPista = new Vector2(dirX, 0f);
                float laneY = bestCoord + (dirX > 0f ? -DesplazamientoPistaDerecha : DesplazamientoPistaDerecha);
                return new Vector2(clampedX, laneY);
            }
        }

        private readonly struct EjeSnap
        {
            public readonly bool EsVertical;
            public readonly int EjeIdx;
            public readonly Vector2 PuntoEje;

            public EjeSnap(bool esVertical, int ejeIdx, Vector2 puntoEje)
            {
                EsVertical = esVertical;
                EjeIdx = ejeIdx;
                PuntoEje = puntoEje;
            }
        }

        private static EjeSnap SnapAEje(Vector2 pos)
        {
            float minX = VerticalCoordsOrdenadas[0];
            float maxX = VerticalCoordsOrdenadas[VerticalCoordsOrdenadas.Length - 1];
            float minY = HorizontalCoordsOrdenadas[0];
            float maxY = HorizontalCoordsOrdenadas[HorizontalCoordsOrdenadas.Length - 1];
            float cx = Mathf.Clamp(pos.x, minX, maxX);
            float cy = Mathf.Clamp(pos.y, minY, maxY);

            float bestD2 = float.MaxValue;
            bool bestV = false;
            int bestIdx = 0;
            float bestEnCalle = cx;

            for (int i = 0; i < VerticalCoordsOrdenadas.Length; i++)
            {
                float enCalle = AjustarACalzada(true, i, cy);
                float dx = pos.x - VerticalCoordsOrdenadas[i];
                float dy = pos.y - enCalle;
                float d2 = dx * dx + dy * dy;
                if (d2 < bestD2)
                {
                    bestEnCalle = enCalle;
                    bestD2 = d2;
                    bestV = true;
                    bestIdx = i;
                }
            }

            for (int i = 0; i < HorizontalCoordsOrdenadas.Length; i++)
            {
                float enCalle = AjustarACalzada(false, i, cx);
                float dx = pos.x - enCalle;
                float dy = pos.y - HorizontalCoordsOrdenadas[i];
                float d2 = dx * dx + dy * dy;
                if (d2 < bestD2)
                {
                    bestEnCalle = enCalle;
                    bestD2 = d2;
                    bestV = false;
                    bestIdx = i;
                }
            }

            Vector2 pt = bestV
                ? new Vector2(VerticalCoordsOrdenadas[bestIdx], bestEnCalle)
                : new Vector2(bestEnCalle, HorizontalCoordsOrdenadas[bestIdx]);
            return new EjeSnap(bestV, bestIdx, pt);
        }

        /// <summary>
        /// Calcula una ruta vehicular entre <paramref name="origen"/> y <paramref name="destino"/>
        /// circulando por la derecha y doblando limpiamente en las esquinas de la red vial.
        /// </summary>
        public static List<Vector2> CalcularRuta(Vector2 origen, Vector2 destino)
        {
            var ruta = new List<Vector2>(16);
            CalcularRuta(origen, destino, ruta);
            return ruta;
        }

        /// <summary>
        /// Versión sin asignaciones de lista externa para uso en tiempo real por vehículos.
        /// </summary>
        public static void CalcularRuta(Vector2 origen, Vector2 destino, List<Vector2> salida)
        {
            if (salida == null) return;
            salida.Clear();

            EjeSnap sIni = SnapAEje(origen);
            EjeSnap sFin = SnapAEje(destino);

            // Caso trivial: mismo eje y sentido permitido (si queda a contramano, sigue al grafo dirigido)
            if (sIni.EsVertical == sFin.EsVertical && sIni.EjeIdx == sFin.EjeIdx)
            {
                Vector2 diff = sFin.PuntoEje - sIni.PuntoEje;
                if (diff.sqrMagnitude < 0.04f)
                {
                    salida.Add(PuntoDePistaMasCercano(origen));
                    return;
                }
                float cIni = sIni.EsVertical ? sIni.PuntoEje.y : sIni.PuntoEje.x;
                float cFin = sFin.EsVertical ? sFin.PuntoEje.y : sFin.PuntoEje.x;
                if (TramoPermiteSentido(sIni.EsVertical, sIni.EjeIdx, cIni, cFin))
                {
                    Vector2 dir = Cardinalizar(diff);
                    Vector2 offset = NormalDerecha(dir) * DesplazamientoPistaDerecha;
                    salida.Add(sIni.PuntoEje + offset);
                    salida.Add(sFin.PuntoEje + offset);
                    return;
                }
            }

            int vCount = VerticalCoordsOrdenadas.Length;
            int hCount = HorizontalCoordsOrdenadas.Length;
            int gridCount = vCount * hCount;
            int startNode = gridCount;
            int endNode = gridCount + 1;
            int total = gridCount + 2;

            float[] dist = new float[total];
            int[] prev = new int[total];
            bool[] visited = new bool[total];
            for (int i = 0; i < total; i++)
            {
                dist[i] = float.MaxValue;
                prev[i] = -1;
            }

            // Construir lista de adyacencia implícita dirigida para Dijkstra sobre las 56 intersecciones + 2 virtuales.
            dist[startNode] = 0f;

            Vector2 PosDeNodo(int n)
            {
                if (n == startNode) return sIni.PuntoEje;
                if (n == endNode) return sFin.PuntoEje;
                int ix = n % vCount;
                int iy = n / vCount;
                return new Vector2(VerticalCoordsOrdenadas[ix], HorizontalCoordsOrdenadas[iy]);
            }

            void Relajar(int u, int v)
            {
                if (visited[v]) return;
                float d = dist[u] + Vector2.Distance(PosDeNodo(u), PosDeNodo(v));
                if (d < dist[v])
                {
                    dist[v] = d;
                    prev[v] = u;
                }
            }

            // Precalcular los nodos de grilla que conectan directo hacia endNode respetando el sentido.
            int endAdjA = -1, endAdjB = -1;
            ObtenerNodosAdyacentesASnap(sFin, vCount, hCount, out endAdjA, out endAdjB);
            bool endFromA = endAdjA >= 0 && TramoPermiteEntreNodos(sFin.EsVertical, sFin.EjeIdx, PosDeNodo(endAdjA), sFin.PuntoEje);
            bool endFromB = endAdjB >= 0 && TramoPermiteEntreNodos(sFin.EsVertical, sFin.EjeIdx, PosDeNodo(endAdjB), sFin.PuntoEje);

            for (int iter = 0; iter < total; iter++)
            {
                int u = -1;
                float best = float.MaxValue;
                for (int i = 0; i < total; i++)
                {
                    if (!visited[i] && dist[i] < best)
                    {
                        best = dist[i];
                        u = i;
                    }
                }
                if (u < 0 || u == endNode) break;
                visited[u] = true;

                if (u == startNode)
                {
                    ObtenerNodosAdyacentesASnap(sIni, vCount, hCount, out int adjA, out int adjB);
                    if (adjA >= 0 && TramoPermiteEntreNodos(sIni.EsVertical, sIni.EjeIdx, sIni.PuntoEje, PosDeNodo(adjA)))
                        Relajar(startNode, adjA);
                    if (adjB >= 0 && TramoPermiteEntreNodos(sIni.EsVertical, sIni.EjeIdx, sIni.PuntoEje, PosDeNodo(adjB)))
                        Relajar(startNode, adjB);

                    // Arista directa entre los dos nodos virtuales si comparten eje y el sentido lo permite
                    if (sIni.EsVertical == sFin.EsVertical && sIni.EjeIdx == sFin.EjeIdx &&
                        TramoPermiteEntreNodos(sIni.EsVertical, sIni.EjeIdx, sIni.PuntoEje, sFin.PuntoEje))
                    {
                        Relajar(startNode, endNode);
                    }
                }
                else if (u < gridCount)
                {
                    int ix = u % vCount;
                    int iy = u / vCount;
                    if (ix > 0 && TramoPermiteSentido(false, iy, VerticalCoordsOrdenadas[ix], VerticalCoordsOrdenadas[ix - 1]))
                        Relajar(u, iy * vCount + (ix - 1));
                    if (ix < vCount - 1 && TramoPermiteSentido(false, iy, VerticalCoordsOrdenadas[ix], VerticalCoordsOrdenadas[ix + 1]))
                        Relajar(u, iy * vCount + (ix + 1));
                    if (iy > 0 && TramoPermiteSentido(true, ix, HorizontalCoordsOrdenadas[iy], HorizontalCoordsOrdenadas[iy - 1]))
                        Relajar(u, (iy - 1) * vCount + ix);
                    if (iy < hCount - 1 && TramoPermiteSentido(true, ix, HorizontalCoordsOrdenadas[iy], HorizontalCoordsOrdenadas[iy + 1]))
                        Relajar(u, (iy + 1) * vCount + ix);

                    if (endFromA && u == endAdjA) Relajar(u, endNode);
                    if (endFromB && u == endAdjB) Relajar(u, endNode);
                }
            }

            if (prev[endNode] < 0)
                return;

            // Reconstruir puntos de eje eliminando colineales redundantes
            var ejePuntos = new List<Vector2>(16);
            int cur = endNode;
            while (cur != -1)
            {
                ejePuntos.Add(PosDeNodo(cur));
                cur = prev[cur];
            }
            ejePuntos.Reverse();

            // Limpiar puntos duplicados o muy cercanos
            for (int i = ejePuntos.Count - 1; i > 0; i--)
            {
                if ((ejePuntos[i] - ejePuntos[i - 1]).sqrMagnitude < 0.01f)
                    ejePuntos.RemoveAt(i);
            }

            // Eliminar nodos intermedios colineales para detectar solo esquinas reales
            for (int i = ejePuntos.Count - 2; i >= 1; i--)
            {
                Vector2 d1 = Cardinalizar(ejePuntos[i] - ejePuntos[i - 1]);
                Vector2 d2 = Cardinalizar(ejePuntos[i + 1] - ejePuntos[i]);
                if (Vector2.Dot(d1, d2) > 0.99f)
                    ejePuntos.RemoveAt(i);
            }

            if (ejePuntos.Count < 2)
            {
                salida.Add(PuntoDePistaMasCercano(origen));
                return;
            }

            // Convertir a pista derecha con esquinas limpias
            Vector2 dFirst = Cardinalizar(ejePuntos[1] - ejePuntos[0]);
            salida.Add(ejePuntos[0] + NormalDerecha(dFirst) * DesplazamientoPistaDerecha);

            for (int i = 1; i < ejePuntos.Count - 1; i++)
            {
                Vector2 dIn = Cardinalizar(ejePuntos[i] - ejePuntos[i - 1]);
                Vector2 dOut = Cardinalizar(ejePuntos[i + 1] - ejePuntos[i]);
                Vector2 offIn = NormalDerecha(dIn) * DesplazamientoPistaDerecha;
                Vector2 offOut = NormalDerecha(dOut) * DesplazamientoPistaDerecha;

                if (Vector2.Dot(dIn, dOut) < -0.9f)
                {
                    // Giro en U excepcional
                    salida.Add(ejePuntos[i] + offIn);
                    salida.Add(ejePuntos[i] + offOut);
                }
                else
                {
                    salida.Add(ejePuntos[i] + offIn + offOut);
                }
            }

            Vector2 dLast = Cardinalizar(ejePuntos[ejePuntos.Count - 1] - ejePuntos[ejePuntos.Count - 2]);
            salida.Add(ejePuntos[ejePuntos.Count - 1] + NormalDerecha(dLast) * DesplazamientoPistaDerecha);
        }

        private static bool TramoPermiteEntreNodos(bool esVertical, int ejeIdx, Vector2 desde, Vector2 hasta)
        {
            float c1 = esVertical ? desde.y : desde.x;
            float c2 = esVertical ? hasta.y : hasta.x;
            return TramoPermiteSentido(esVertical, ejeIdx, c1, c2);
        }

        private static bool TramoPermiteSentido(bool esVertical, int ejeIdx, float c1, float c2)
        {
            float diff = c2 - c1;
            if (Mathf.Abs(diff) < 0.05f) return true;
            int dirSign = diff > 0f ? 1 : -1;
            float minC = Mathf.Min(c1, c2);
            float maxC = Mathf.Max(c1, c2);
            if (!TramoConCalzada(esVertical, ejeIdx, minC, maxC)) return false;

            float[] cruces = esVertical ? HorizontalCoordsOrdenadas : VerticalCoordsOrdenadas;
            float prev = minC;
            for (int i = 0; i < cruces.Length; i++)
            {
                float c = cruces[i];
                if (c > minC + 0.05f && c < maxC - 0.05f)
                {
                    int s = SentidoEn(esVertical, ejeIdx, 0.5f * (prev + c));
                    if (s != 0 && s != dirSign) return false;
                    prev = c;
                }
            }
            int sFinal = SentidoEn(esVertical, ejeIdx, 0.5f * (prev + maxC));
            return sFinal == 0 || sFinal == dirSign;
        }

        private static void ObtenerNodosAdyacentesASnap(EjeSnap snap, int vCount, int hCount, out int nodoA, out int nodoB)
        {
            nodoA = -1;
            nodoB = -1;
            if (snap.EsVertical)
            {
                int ix = snap.EjeIdx;
                for (int iy = 0; iy < hCount; iy++)
                {
                    if (Mathf.Abs(HorizontalCoordsOrdenadas[iy] - snap.PuntoEje.y) < 0.05f)
                    {
                        nodoA = iy * vCount + ix;
                        return;
                    }
                    if (HorizontalCoordsOrdenadas[iy] > snap.PuntoEje.y)
                    {
                        if (iy > 0) nodoA = (iy - 1) * vCount + ix;
                        nodoB = iy * vCount + ix;
                        return;
                    }
                }
                nodoA = (hCount - 1) * vCount + ix;
            }
            else
            {
                int iy = snap.EjeIdx;
                for (int ix = 0; ix < vCount; ix++)
                {
                    if (Mathf.Abs(VerticalCoordsOrdenadas[ix] - snap.PuntoEje.x) < 0.05f)
                    {
                        nodoA = iy * vCount + ix;
                        return;
                    }
                    if (VerticalCoordsOrdenadas[ix] > snap.PuntoEje.x)
                    {
                        if (ix > 0) nodoA = iy * vCount + (ix - 1);
                        nodoB = iy * vCount + ix;
                        return;
                    }
                }
                nodoA = iy * vCount + (vCount - 1);
            }
        }

        private static Vector2 Cardinalizar(Vector2 v)
        {
            if (Mathf.Abs(v.x) >= Mathf.Abs(v.y))
                return new Vector2(v.x >= 0f ? 1f : -1f, 0f);
            return new Vector2(0f, v.y >= 0f ? 1f : -1f);
        }

        /// <summary>
        /// Devuelve el punto de vereda caminable más cercano a <paramref name="posicion"/>,
        /// fuera de la calzada y libre de colisionadores sólidos.
        /// </summary>
        public static Vector2 PuntoDeVeredaCaminableMasCercano(Vector2 posicion, Func<Vector2, bool> estaBloqueadoOverride = null)
        {
            bool EsValido(Vector2 cand)
            {
                if (EstaEnCalzada(cand)) return false;
                if (estaBloqueadoOverride != null)
                    return !estaBloqueadoOverride(cand);
                return !EstaBloqueadoPorColisionador(cand);
            }

            if (EsValido(posicion))
                return posicion;

            // 1. Probar las veredas a ambos lados de la calle más cercana
            EjeSnap snap = SnapAEje(posicion);
            Vector2 candA, candB;
            if (snap.EsVertical)
            {
                float dir = posicion.x >= snap.PuntoEje.x ? 1f : -1f;
                candA = new Vector2(snap.PuntoEje.x + dir * DesplazamientoVereda, snap.PuntoEje.y);
                candB = new Vector2(snap.PuntoEje.x - dir * DesplazamientoVereda, snap.PuntoEje.y);
            }
            else
            {
                float dir = posicion.y >= snap.PuntoEje.y ? 1f : -1f;
                candA = new Vector2(snap.PuntoEje.x, snap.PuntoEje.y + dir * DesplazamientoVereda);
                candB = new Vector2(snap.PuntoEje.x, snap.PuntoEje.y - dir * DesplazamientoVereda);
            }

            if (EsValido(candA)) return candA;
            if (EsValido(candB)) return candB;

            // 2. Búsqueda radial alrededor de la posición y de la vereda proyectada
            Vector2[] centros = { candA, posicion };
            for (int c = 0; c < centros.Length; c++)
            {
                Vector2 basePt = centros[c];
                for (float radio = 1f; radio <= 10f; radio += 1f)
                {
                    for (int a = 0; a < 8; a++)
                    {
                        float ang = a * (Mathf.PI * 0.25f);
                        Vector2 cand = basePt + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * radio;
                        if (EsValido(cand))
                            return cand;
                    }
                }
            }

            return candA;
        }

        public static bool EstaBloqueadoPorColisionador(Vector2 punto, float radio = 0.35f)
        {
            ContactFilter2D filter = ContactFilter2D.noFilter;
            filter.useTriggers = false;
            int hits = Physics2D.OverlapCircle(punto, radio, filter, _overlapBuffer);
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = _overlapBuffer[i];
                if (col == null || col.isTrigger) continue;
                if (col.GetComponentInParent<Characters.PlayerController>() != null) continue;
                return true;
            }
            return false;
        }
    }
}
