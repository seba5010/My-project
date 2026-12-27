using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Definicion canonica de las 16 secciones de Vicuna Centro (PARTE A).
    /// Cada seccion conserva las mismas coordenadas de mundo que <c>05_Vicuna.unity</c>
    /// y comparte limites exactos por el eje de las calzadas (minimo incluido, maximo excluido).
    /// </summary>
    public static class CiudadSecciones
    {
        public const float MargenCarga = 22f;
        public const float MargenDescarga = 34f;
        public const string EscenaBase = "Ciudad_Base";
        public const string CarpetaEscenas = "Assets/_Projet/Scenes/Ciudad";

        public static bool EsEscenaCiudad(string nombreEscena)
        {
            return string.Equals(nombreEscena, "05_Vicuna", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(nombreEscena, EscenaBase, StringComparison.OrdinalIgnoreCase);
        }

        // Limites de columnas (eje real de calzadas en PlazaCompositionBuilder.VicunaCity2026):
        // Sargento Aldea (-92, borde oeste -96), Infante (-20), Arturo Prat (88.5 -> 89), Condell (169), limite oriente (247).
        public static readonly int[] LimitesColumnas = { -96, -20, 89, 169, 247 };

        // Limites de filas (eje real de calzadas, de norte a sur):
        // Independencia (192, borde norte 193), Yungay (97), Gabriela Mistral (55.5 -> 55), Chacabuco (-1.5 -> -2), Las Delicias (-88).
        public static readonly int[] LimitesFilasNorteASur = { 193, 97, 55, -2, -88 };

        public static readonly RectInt LimitesCentro = new RectInt(
            LimitesColumnas[0],
            LimitesFilasNorteASur[4],
            LimitesColumnas[4] - LimitesColumnas[0],
            LimitesFilasNorteASur[0] - LimitesFilasNorteASur[4]);

        public sealed class SeccionInfo
        {
            public readonly string Id;
            public readonly int Numero;
            public readonly string NombreVisible;
            public readonly string NombreEscena;
            public readonly char Columna;
            public readonly int Fila;
            public readonly RectInt Rect;
            public string[] Vecinas { get; internal set; }

            public string SceneAssetPath => $"{CarpetaEscenas}/{NombreEscena}.unity";
            public string RootObjectName => $"Seccion_{Id}";

            public SeccionInfo(string id, int numero, string nombreVisible, string nombreEscena, char columna, int fila, RectInt rect)
            {
                Id = id;
                Numero = numero;
                NombreVisible = nombreVisible;
                NombreEscena = nombreEscena;
                Columna = columna;
                Fila = fila;
                Rect = rect;
                Vecinas = Array.Empty<string>();
            }
        }

        private static readonly SeccionInfo[] _todas;
        private static readonly Dictionary<string, SeccionInfo> _porId;
        private static readonly Dictionary<string, SeccionInfo> _porEscena;

        public static IReadOnlyList<SeccionInfo> Todas => _todas;

        static CiudadSecciones()
        {
            _todas = new[]
            {
                Crear("S01",  1, "Freire Norte",               "Ciudad_S01_FreireNorte",             'A', 1, 0, 0),
                Crear("S02",  2, "San Martín Norte",           "Ciudad_S02_SanMartinNorte",          'B', 1, 1, 0),
                Crear("S03",  3, "Población Gabriela Mistral", "Ciudad_S03_PoblacionGabrielaMistral",'C', 1, 2, 0),
                Crear("S04",  4, "Baquedano Norte",            "Ciudad_S04_BaquedanoNorte",          'D', 1, 3, 0),

                Crear("S05",  5, "Barrio Freire",              "Ciudad_S05_BarrioFreire",            'A', 2, 0, 1),
                Crear("S06",  6, "Iglesia y Artesanos",        "Ciudad_S06_IglesiaYArtesanos",       'B', 2, 1, 1),
                Crear("S07",  7, "Calle Gabriela Mistral",     "Ciudad_S07_CalleGabrielaMistral",    'C', 2, 2, 1),
                Crear("S08",  8, "Museo Gabriela Mistral",     "Ciudad_S08_MuseoGabrielaMistral",    'D', 2, 3, 1),

                Crear("S09",  9, "Infante",                    "Ciudad_S09_Infante",                 'A', 3, 0, 2),
                Crear("S10", 10, "Plaza Gabriela Mistral",     "Ciudad_S10_PlazaGabrielaMistral",    'B', 3, 1, 2),
                Crear("S11", 11, "Carrera",                    "Ciudad_S11_Carrera",                 'C', 3, 2, 2),
                Crear("S12", 12, "Oriente",                    "Ciudad_S12_Oriente",                 'D', 3, 3, 2),

                Crear("S13", 13, "Chacabuco Poniente",         "Ciudad_S13_ChacabucoPoniente",       'A', 4, 0, 3),
                Crear("S14", 14, "Chacabuco",                  "Ciudad_S14_Chacabuco",               'B', 4, 1, 3),
                Crear("S15", 15, "Chacabuco Oriente",          "Ciudad_S15_ChacabucoOriente",        'C', 4, 2, 3),
                Crear("S16", 16, "O'Higgins Oriente",          "Ciudad_S16_OHigginsOriente",         'D', 4, 3, 3),
            };

            _porId = new Dictionary<string, SeccionInfo>(_todas.Length, StringComparer.OrdinalIgnoreCase);
            _porEscena = new Dictionary<string, SeccionInfo>(_todas.Length, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < _todas.Length; i++)
            {
                _porId[_todas[i].Id] = _todas[i];
                _porEscena[_todas[i].NombreEscena] = _todas[i];
            }

            // Calcular vecinas por contacto exacto de borde (arista compartida de longitud > 0)
            for (int i = 0; i < _todas.Length; i++)
            {
                var vecinas = new List<string>(4);
                RectInt a = _todas[i].Rect;
                for (int j = 0; j < _todas.Length; j++)
                {
                    if (i == j) continue;
                    RectInt b = _todas[j].Rect;
                    if (CompartenBorde(a, b))
                        vecinas.Add(_todas[j].Id);
                }
                _todas[i].Vecinas = vecinas.ToArray();
            }
        }

        private static SeccionInfo Crear(string id, int numero, string nombreVisible, string nombreEscena, char col, int fila, int colIdx, int rowIdx)
        {
            int xMin = LimitesColumnas[colIdx];
            int xMax = LimitesColumnas[colIdx + 1];
            int yMax = LimitesFilasNorteASur[rowIdx];
            int yMin = LimitesFilasNorteASur[rowIdx + 1];
            return new SeccionInfo(id, numero, nombreVisible, nombreEscena, col, fila, new RectInt(xMin, yMin, xMax - xMin, yMax - yMin));
        }

        private static bool CompartenBorde(RectInt a, RectInt b)
        {
            bool contactoVertical = (a.xMax == b.xMin || b.xMax == a.xMin) &&
                                    Mathf.Min(a.yMax, b.yMax) > Mathf.Max(a.yMin, b.yMin);
            bool contactoHorizontal = (a.yMax == b.yMin || b.yMax == a.yMin) &&
                                      Mathf.Min(a.xMax, b.xMax) > Mathf.Max(a.xMin, b.xMin);
            return contactoVertical || contactoHorizontal;
        }

        public static SeccionInfo ObtenerPorId(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            return _porId.TryGetValue(id, out var info) ? info : null;
        }

        public static SeccionInfo ObtenerPorEscena(string nombreEscena)
        {
            if (string.IsNullOrEmpty(nombreEscena)) return null;
            return _porEscena.TryGetValue(nombreEscena, out var info) ? info : null;
        }

        /// <summary>
        /// Devuelve la seccion que contiene la posicion dada (minimo incluido, maximo excluido),
        /// o null si esta fuera de Vicuna Centro.
        /// </summary>
        public static SeccionInfo SeccionEn(Vector2 posicion)
        {
            for (int i = 0; i < _todas.Length; i++)
            {
                RectInt r = _todas[i].Rect;
                if (posicion.x >= r.xMin && posicion.x < r.xMax &&
                    posicion.y >= r.yMin && posicion.y < r.yMax)
                {
                    return _todas[i];
                }
            }
            return null;
        }

        /// <summary>
        /// Distancia maxima por eje desde un punto hasta el rectangulo de la seccion (0 si esta dentro).
        /// </summary>
        public static float DistanciaARect(Vector2 posicion, RectInt r)
        {
            float dx = 0f;
            if (posicion.x < r.xMin) dx = r.xMin - posicion.x;
            else if (posicion.x >= r.xMax) dx = posicion.x - r.xMax;

            float dy = 0f;
            if (posicion.y < r.yMin) dy = r.yMin - posicion.y;
            else if (posicion.y >= r.yMax) dy = posicion.y - r.yMax;

            return Mathf.Max(dx, dy);
        }

        /// <summary>
        /// Devuelve las secciones cuyo rectangulo esta a distancia menor o igual a <paramref name="margen"/>.
        /// </summary>
        public static List<SeccionInfo> VecinasCerca(Vector2 posicion, float margen)
        {
            var resultado = new List<SeccionInfo>(6);
            float m = Mathf.Max(0f, margen);
            for (int i = 0; i < _todas.Length; i++)
            {
                if (DistanciaARect(posicion, _todas[i].Rect) <= m)
                    resultado.Add(_todas[i]);
            }
            return resultado;
        }

        /// <summary>
        /// Calcula el conjunto de IDs de secciones que deben estar cargadas con histeresis:
        /// - Se carga toda seccion a <= 22 casillas del jugador.
        /// - Una seccion ya cargada permanece cargada hasta superar 34 casillas de distancia.
        /// - La seccion actual del jugador nunca se descarga.
        /// </summary>
        public static HashSet<string> DebenEstarCargadas(Vector2 jugador, IReadOnlyCollection<string> actuales)
        {
            var resultado = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            SeccionInfo actual = SeccionEn(jugador);
            if (actual != null)
                resultado.Add(actual.Id);

            for (int i = 0; i < _todas.Length; i++)
            {
                SeccionInfo s = _todas[i];
                float dist = DistanciaARect(jugador, s.Rect);
                if (dist <= MargenCarga)
                {
                    resultado.Add(s.Id);
                }
                else if (actuales != null && dist <= MargenDescarga && ContieneId(actuales, s.Id))
                {
                    resultado.Add(s.Id);
                }
            }

            return resultado;
        }

        private static bool ContieneId(IReadOnlyCollection<string> conjunto, string id)
        {
            if (conjunto is HashSet<string> hs)
                return hs.Contains(id);
            foreach (string item in conjunto)
            {
                if (string.Equals(item, id, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
