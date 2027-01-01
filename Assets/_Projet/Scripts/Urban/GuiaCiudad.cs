using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Sistema de navegacion y guia urbana de Vicuna Centro.
    /// Opera 100% con datos (city_map.json y CiudadSecciones) sin depender de escenas cargadas.
    /// Construye un grafo de calles por cruces, calcula rutas A* por veredas/esquinas sin cruzar
    /// manzanas, recalcula ante desvios > 8 casillas y recuerda el destino en memoria entre escenas.
    /// </summary>
    public static class GuiaCiudad
    {
        public const float UmbralDesvioRecalculo = 8f;
        public const float DistanciaLlegada = 3f;
        public const float CasillasPorCuadra = 38f;
        public const float VelocidadCaminata = 7f;
        public const string IdRestaurante = "restaurante";

        public sealed class DestinoCiudad
        {
            public string Id;
            public string Nombre;
            public string Categoria;
            public string TipoLegible;
            public Vector2 PosicionMapaDoc;
            public Vector2 PosicionMundo;
            public Vector2 PuertaMundo;
            public string SeccionId;
            public bool TieneHorario;
            public int HoraAperturaMin;
            public int HoraCierreMin;
            public string HorarioTexto;
            public bool EsLocalInterior;
            /// <summary>Interior que abre su puerta; vacío si el lugar no se puede visitar por dentro.</summary>
            public string InteriorId = string.Empty;

            public bool? EstaAbiertoAhora(int minutosDelDia)
            {
                if (!TieneHorario) return null;
                if (HoraAperturaMin < HoraCierreMin)
                    return minutosDelDia >= HoraAperturaMin && minutosDelDia < HoraCierreMin;
                return minutosDelDia >= HoraAperturaMin || minutosDelDia < HoraCierreMin;
            }
        }

        [Serializable]
        private class CityMapDto
        {
            public List<PoiDto> pois = new List<PoiDto>();
            public List<RoadDto> roads = new List<RoadDto>();
        }

        [Serializable]
        private class PoiDto
        {
            public string id;
            public string name;
            public string category;
            public string status;
            public float x;
            public float y;
        }

        [Serializable]
        private class RoadDto
        {
            public string id;
            public string name;
            public string kind;
            public List<RoadSegDto> segments = new List<RoadSegDto>();
        }

        [Serializable]
        private class RoadSegDto
        {
            public VecDto a;
            public VecDto b;
        }

        [Serializable]
        private class VecDto
        {
            public float x;
            public float y;
        }

        [Serializable]
        private class PuertasDto
        {
            public List<PuertaDto> puertas = new List<PuertaDto>();
        }

        [Serializable]
        private class PuertaDto
        {
            public string id;
            public string interior;
            public float puertaX;
            public float puertaY;
            public float frenteX;
            public float frenteY;
        }

        /// <summary>
        /// Puertas reales de la ciudad ya armada (la escribe Reports/Dispatch/puertas_ciudad.py después de hornear).
        /// Sin este archivo la guía usa la dirección aproximada de city_map.json.
        /// </summary>
        private static Dictionary<string, PuertaDto> CargarPuertasReales()
        {
            var porId = new Dictionary<string, PuertaDto>(StringComparer.OrdinalIgnoreCase);
            TextAsset json = Resources.Load<TextAsset>("Urban/Vicuna2026/puertas_ciudad");
            PuertasDto dto = json != null ? JsonUtility.FromJson<PuertasDto>(json.text) : null;
            if (dto == null || dto.puertas == null) return porId;
            foreach (PuertaDto p in dto.puertas)
                if (p != null && !string.IsNullOrEmpty(p.id)) porId[p.id] = p;
            return porId;
        }

        public struct AristaGrafo
        {
            public int Destino;
            public float Costo;
        }

        private readonly struct TiendaCanon
        {
            public readonly string ShopId;
            public readonly string Nombre;
            public readonly string Comerciante;
            public readonly Vector2 PosMundo;
            public readonly Vector2 PuertaMundo;

            public TiendaCanon(string shopId, string nombre, string comerciante, Vector2 posMundo, Vector2 puertaMundo)
            {
                ShopId = shopId;
                Nombre = nombre;
                Comerciante = comerciante;
                PosMundo = posMundo;
                PuertaMundo = puertaMundo;
            }
        }

        private static readonly TiendaCanon[] TiendasCanonicas =
        {
            new TiendaCanon("shop_elena",       "Verdulería de Elena",   "Elena",      new Vector2(68.5f, -12f), new Vector2(68.5f, -13f)),
            new TiendaCanon("shop_marina",      "Pescadería de Marina",  "Marina",     new Vector2(81.5f, -12f), new Vector2(81.5f, -13f)),
            new TiendaCanon("shop_tomas",       "Panadería de Tomás",    "Tomás",      new Vector2(97f,   -12f), new Vector2(97f,   -13f)),
            new TiendaCanon("shop_bruno",       "Carnicería de Bruno",   "Bruno",      new Vector2(102f,  -12f), new Vector2(102f,  -13f)),
            new TiendaCanon("shop_condimentos", "Especias del Valle",    "Don Eliseo", new Vector2(107f,  -12f), new Vector2(107f,  -13f)),
            new TiendaCanon("shop_sofia",       "Quesería de Sofía",     "Sofía",      new Vector2(16f,   11f),  new Vector2(18.5f, 11f)),
            new TiendaCanon("shop_amelia",      "Bazar de Amelia",       "Amelia",     new Vector2(16f,   19f),  new Vector2(18.5f, 19f)),
        };

        // Manzanas y plaza cuyo interior no puede ser atravesado por la ruta.
        private static readonly Rect[] ManzanasBloqueadas =
        {
            // Plaza Gabriela Mistral (interior peatonal/jardines; se rodea por sus 4 veredas)
            new Rect(27.5f, 3.5f, 57f, 47f),
            // Cuadra comercial Chacabuco oeste (de Supermercado a Casa de la Cultura)
            new Rect(26f, -11.5f, 26f, 4.5f),
            // Cuadra comercial Chacabuco centro (de Restaurante a Banco Patito y Marina; pasajes libres en 52..53,4 y 84..86)
            new Rect(53.4f, -11.5f, 30.1f, 4.5f),
            // Cuadra comercial Chacabuco oriente (Tomas, Bruno, Eliseo)
            new Rect(95f, -11.5f, 15f, 4.5f),
            // Locales costado oeste de San Martin (Sofia, Amelia)
            new Rect(13.5f, 9f, 4.5f, 13f),
            // Hospital y patios privados. Dejar libres el corredor del paradero y la explanada.
            new Rect(27f, 180f, 41f, 6.5f),
            new Rect(72f, 180.5f, 14f, 6.5f),
            new Rect(27f, 173.5f, 59f, 4.5f)
        };

        private static bool _inicializado;
        private static readonly List<DestinoCiudad> _destinos = new List<DestinoCiudad>();
        private static readonly Dictionary<string, DestinoCiudad> _destinosPorId =
            new Dictionary<string, DestinoCiudad>(StringComparer.OrdinalIgnoreCase);

        private static readonly List<Vector2> _nodos = new List<Vector2>();
        private static readonly List<List<AristaGrafo>> _adyacencia = new List<List<AristaGrafo>>();
        private static readonly List<(int a, int b)> _aristasUnicas = new List<(int a, int b)>();

        // Estado activo de la guia (estatico en memoria para sobrevivir cambios de escena sin tocar SaveData.cs)
        private static DestinoCiudad _destinoActivo;
        private static readonly List<Vector2> _rutaActual = new List<Vector2>();
        private static int _indiceWaypointActual;
        private static Vector2 _ultimaPosicionConocida = new Vector2(56f, -5.6f);

        public static bool GuiaActiva => _destinoActivo != null;
        public static DestinoCiudad DestinoActual => _destinoActivo;
        public static IReadOnlyList<Vector2> RutaActual => _rutaActual;
        public static int IndiceWaypointActual => _indiceWaypointActual;
        public static IReadOnlyList<DestinoCiudad> Destinos { get { AsegurarInicializado(); return _destinos; } }
        public static IReadOnlyList<Vector2> NodosGrafo { get { AsegurarInicializado(); return _nodos; } }
        public static IReadOnlyList<(int a, int b)> AristasGrafo { get { AsegurarInicializado(); return _aristasUnicas; } }

        public static event Action OnGuiaActualizada;
        public static event Action<DestinoCiudad> OnDestinoAlcanzado;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _inicializado = false;
            _destinos.Clear();
            _destinosPorId.Clear();
            _nodos.Clear();
            _adyacencia.Clear();
            _aristasUnicas.Clear();
            _destinoActivo = null;
            _rutaActual.Clear();
            _indiceWaypointActual = 0;
            _ultimaPosicionConocida = new Vector2(56f, -5.6f);
            OnGuiaActualizada = null;
            OnDestinoAlcanzado = null;
        }

        public static void AsegurarInicializado()
        {
            if (_inicializado) return;
            TextAsset jsonAsset = Resources.Load<TextAsset>("Urban/Vicuna2026/city_map");
            InicializarDesdeJson(jsonAsset != null ? jsonAsset.text : string.Empty);
        }

        public static void ReiniciarParaPruebas()
        {
            _inicializado = false;
            _destinos.Clear();
            _destinosPorId.Clear();
            _nodos.Clear();
            _adyacencia.Clear();
            _aristasUnicas.Clear();
            _destinoActivo = null;
            _rutaActual.Clear();
            _indiceWaypointActual = 0;
        }

        public static void InicializarDesdeJson(string jsonText)
        {
            _destinos.Clear();
            _destinosPorId.Clear();
            _nodos.Clear();
            _adyacencia.Clear();
            _aristasUnicas.Clear();

            CityMapDto dto = !string.IsNullOrEmpty(jsonText)
                ? JsonUtility.FromJson<CityMapDto>(jsonText)
                : new CityMapDto();
            if (dto == null) dto = new CityMapDto();

            ConstruirCatalogoDestinos(dto);
            ConstruirGrafoCalles(dto);
            _inicializado = true;
        }

        /// <summary>
        /// Convierte coordenadas documentales de city_map.json a coordenadas de mundo en 05_Vicuna / CiudadSecciones.
        /// </summary>
        public static Vector2 DocToWorld(Vector2 doc)
        {
            // Ejes de la plaza: San Martin (-45 -> 22.5), Arturo Prat (55 -> 89.5),
            // Chacabuco (-42 -> -1.5), Gabriela Mistral (42 -> 55.5).
            float wx;
            if (doc.x <= -45f)
                wx = 22.5f + (doc.x + 45f) * 0.50f;
            else if (doc.x <= 55f)
                wx = 22.5f + (doc.x + 45f) * 0.67f;
            else
                wx = 89.5f + (doc.x - 55f) * 0.44f;

            float wy;
            if (doc.y <= -42f)
                wy = -1.5f + (doc.y + 42f) * 0.55f;
            else if (doc.y <= 42f)
                wy = -1.5f + (doc.y + 42f) * 0.6786f;
            else
                wy = 55.5f + (doc.y - 42f) * 0.55f;

            RectInt lim = CiudadSecciones.LimitesCentro;
            wx = Mathf.Clamp(wx, lim.xMin + 2f, lim.xMax - 2f);
            wy = Mathf.Clamp(wy, lim.yMin + 2f, lim.yMax - 2f);
            return new Vector2(wx, wy);
        }

        /// <summary>
        /// Convierte coordenadas de mundo en 05_Vicuna / CiudadSecciones al espacio documental de city_map.json.
        /// </summary>
        public static Vector2 WorldToDoc(Vector2 world)
        {
            float dx;
            if (world.x <= 22.5f)
                dx = -45f + (world.x - 22.5f) / 0.50f;
            else if (world.x <= 89.5f)
                dx = -45f + (world.x - 22.5f) / 0.67f;
            else
                dx = 55f + (world.x - 89.5f) / 0.44f;

            float dy;
            if (world.y <= -1.5f)
                dy = -42f + (world.y + 1.5f) / 0.55f;
            else if (world.y <= 55.5f)
                dy = -42f + (world.y + 1.5f) / 0.6786f;
            else
                dy = 42f + (world.y - 55.5f) / 0.55f;

            return new Vector2(dx, dy);
        }

        private static void ConstruirCatalogoDestinos(CityMapDto dto)
        {
            // 1. Restaurante del jugador
            AgregarDestino(new DestinoCiudad
            {
                Id = IdRestaurante,
                Nombre = "Restaurante Villa del Chef",
                Categoria = "gastronomia",
                TipoLegible = "Tu Restaurante",
                PosicionMapaDoc = WorldToDoc(new Vector2(56f, -11f)),
                PosicionMundo = new Vector2(56f, -11f),
                PuertaMundo = new Vector2(56f, -13.4f),
                SeccionId = CiudadSecciones.SeccionEn(new Vector2(56f, -11f))?.Id ?? "S14",
                TieneHorario = false,
                HorarioTexto = "Tu local",
                EsLocalInterior = true
            });

            // 2. Las 7 tiendas de proveedores
            for (int i = 0; i < TiendasCanonicas.Length; i++)
            {
                TiendaCanon t = TiendasCanonicas[i];
                AgregarDestino(new DestinoCiudad
                {
                    Id = t.ShopId,
                    Nombre = t.Nombre,
                    Categoria = "comercio_servicios",
                    TipoLegible = $"Tienda · {t.Comerciante}",
                    PosicionMapaDoc = WorldToDoc(t.PosMundo),
                    PosicionMundo = t.PosMundo,
                    PuertaMundo = t.PuertaMundo,
                    SeccionId = CiudadSecciones.SeccionEn(t.PosMundo)?.Id ?? "S14",
                    TieneHorario = true,
                    HoraAperturaMin = 360,
                    HoraCierreMin = 1230,
                    HorarioTexto = "06:00 - 20:30",
                    EsLocalInterior = true
                });
            }

            // Entradas peatonales de la manzana del hospital, dentro de S02.
            void AccesoHospital(string id, string nombre, string calle, float x)
            {
                var frente = new Vector2(x, 179.5f);
                AgregarDestino(new DestinoCiudad
                {
                    Id = id, Nombre = nombre, Categoria = "salud", TipoLegible = calle,
                    PosicionMapaDoc = WorldToDoc(frente), PosicionMundo = frente, PuertaMundo = frente,
                    SeccionId = CiudadSecciones.SeccionEn(frente)?.Id ?? "S02",
                    TieneHorario = false, HorarioTexto = string.Empty, EsLocalInterior = false
                });
            }
            AccesoHospital("EXT-01", "Hospital San Juan de Dios de Vicuña", "Arturo Prat 591", 77.5f);
            AccesoHospital("hospital_urgencia", "Urgencias · Hospital San Juan de Dios de Vicuña", "San Martín con Independencia", 44f);

            // 3. POIs de city_map.json
            Dictionary<string, PuertaDto> puertas = CargarPuertasReales();
            if (dto.pois != null)
            {
                for (int i = 0; i < dto.pois.Count; i++)
                {
                    PoiDto p = dto.pois[i];
                    if (p == null || string.IsNullOrEmpty(p.id)) continue;

                    Vector2 docPos = new Vector2(p.x, p.y);
                    Vector2 worldPos = ResolverPosicionMundoPoi(p.id, docPos);
                    Vector2 puertaPos = ResolverPuertaMundoPoi(p.id, worldPos);
                    if (puertas.TryGetValue(p.id, out PuertaDto real))
                    {
                        worldPos = new Vector2(real.puertaX, real.puertaY);
                        puertaPos = new Vector2(real.frenteX, real.frenteY);
                        docPos = WorldToDoc(worldPos);
                    }

                    AgregarDestino(new DestinoCiudad
                    {
                        Id = p.id,
                        Nombre = string.IsNullOrEmpty(p.name) ? p.id : p.name,
                        Categoria = string.IsNullOrEmpty(p.category) ? "otros" : p.category,
                        TipoLegible = TraducirCategoria(p.category),
                        PosicionMapaDoc = docPos,
                        PosicionMundo = worldPos,
                        PuertaMundo = puertaPos,
                        SeccionId = CiudadSecciones.SeccionEn(worldPos)?.Id ?? string.Empty,
                        TieneHorario = false,
                        HorarioTexto = string.Empty,
                        EsLocalInterior = false,
                        InteriorId = real != null ? real.interior : string.Empty
                    });
                }
            }
        }

        private static Vector2 ResolverPosicionMundoPoi(string id, Vector2 docPos)
        {
            if (string.Equals(id, "VIC-001", StringComparison.OrdinalIgnoreCase)) return new Vector2(15.5f, 48.5f);
            if (string.Equals(id, "VIC-020", StringComparison.OrdinalIgnoreCase)) return new Vector2(31.5f, -9f);
            if (string.Equals(id, "VIC-019", StringComparison.OrdinalIgnoreCase)) return new Vector2(41f, -9.5f);
            if (string.Equals(id, "VIC-006", StringComparison.OrdinalIgnoreCase)) return new Vector2(48.5f, -9.5f);
            if (string.Equals(id, "VIC-009", StringComparison.OrdinalIgnoreCase)) return new Vector2(63f, -9.5f);
            if (string.Equals(id, "VIC-021", StringComparison.OrdinalIgnoreCase)) return new Vector2(75f, -9f);
            if (string.Equals(id, "EXT-CAFE", StringComparison.OrdinalIgnoreCase)) return new Vector2(59f, 174f);
            if (string.Equals(id, "EXT-ASPAHAY", StringComparison.OrdinalIgnoreCase)) return new Vector2(-32f, 59f);
            return DocToWorld(docPos);
        }

        private static Vector2 ResolverPuertaMundoPoi(string id, Vector2 worldPos)
        {
            if (string.Equals(id, "VIC-020", StringComparison.OrdinalIgnoreCase)) return new Vector2(31.5f, -13f);
            if (string.Equals(id, "VIC-019", StringComparison.OrdinalIgnoreCase)) return new Vector2(41f, -13f);
            if (string.Equals(id, "VIC-006", StringComparison.OrdinalIgnoreCase)) return new Vector2(48.5f, -13f);
            if (string.Equals(id, "VIC-009", StringComparison.OrdinalIgnoreCase)) return new Vector2(63f, -13f);
            if (string.Equals(id, "VIC-021", StringComparison.OrdinalIgnoreCase)) return new Vector2(75f, -5.5f);
            if (string.Equals(id, "VIC-001", StringComparison.OrdinalIgnoreCase)) return new Vector2(18.5f, 48.5f);

            // Si cae dentro de alguna manzana bloqueada, proyectar a su borde exterior mas cercano
            for (int i = 0; i < ManzanasBloqueadas.Length; i++)
            {
                Rect m = ManzanasBloqueadas[i];
                if (m.Contains(worldPos))
                {
                    float dLeft = Mathf.Abs(worldPos.x - m.xMin);
                    float dRight = Mathf.Abs(m.xMax - worldPos.x);
                    float dBottom = Mathf.Abs(worldPos.y - m.yMin);
                    float dTop = Mathf.Abs(m.yMax - worldPos.y);
                    float min = Mathf.Min(Mathf.Min(dLeft, dRight), Mathf.Min(dBottom, dTop));
                    if (Mathf.Approximately(min, dBottom)) return new Vector2(worldPos.x, m.yMin - 1.5f);
                    if (Mathf.Approximately(min, dTop)) return new Vector2(worldPos.x, m.yMax + 1.5f);
                    if (Mathf.Approximately(min, dLeft)) return new Vector2(m.xMin - 1.5f, worldPos.y);
                    return new Vector2(m.xMax + 1.5f, worldPos.y);
                }
            }
            return worldPos;
        }

        private static void AgregarDestino(DestinoCiudad d)
        {
            if (d == null || string.IsNullOrEmpty(d.Id)) return;
            _destinos.Add(d);
            _destinosPorId[d.Id] = d;
        }

        public static string TraducirCategoria(string cat)
        {
            if (string.IsNullOrEmpty(cat)) return "Lugar";
            switch (cat.ToLowerInvariant())
            {
                case "patrimonio": return "Patrimonio";
                case "gastronomia": return "Gastronomía";
                case "comercio_servicios": return "Comercio";
                case "alojamiento": return "Alojamiento";
                case "educacion": return "Educación";
                case "equipamiento": return "Equipamiento";
                case "espacio_publico": return "Plaza";
                default: return "Punto de interés";
            }
        }

        /// <summary>Para buscar sin importar tildes ni mayúsculas: "panaderia" encuentra "Panadería".</summary>
        public static string SinTildes(string texto)
        {
            if (string.IsNullOrEmpty(texto)) return string.Empty;
            string partes = texto.Normalize(System.Text.NormalizationForm.FormD);
            var limpio = new System.Text.StringBuilder(partes.Length);
            foreach (char letra in partes)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(letra) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    limpio.Append(char.ToLowerInvariant(letra));
            return limpio.ToString();
        }

        public static DestinoCiudad BuscarDestino(string idONombre)
        {
            AsegurarInicializado();
            if (string.IsNullOrWhiteSpace(idONombre)) return null;
            if (_destinosPorId.TryGetValue(idONombre.Trim(), out DestinoCiudad exacto))
                return exacto;

            string q = SinTildes(idONombre.Trim());
            for (int i = 0; i < _destinos.Count; i++)
            {
                if (SinTildes(_destinos[i].Nombre).Contains(q))
                    return _destinos[i];
            }
            return null;
        }

        /// <summary>
        /// Resuelve el destino urbano asociado a una mision sin modificar QuestSO.cs.
        /// </summary>
        public static DestinoCiudad ResolverDestinoPorMision(QuestSO quest)
        {
            AsegurarInicializado();
            if (quest == null) return null;

            if (!string.IsNullOrEmpty(quest.merchantID))
            {
                string m = SinTildes(quest.merchantID.Trim());
                if (m.Contains("elena")) return BuscarDestino("shop_elena");
                if (m.Contains("marina")) return BuscarDestino("shop_marina");
                if (m.Contains("tomas")) return BuscarDestino("shop_tomas");
                if (m.Contains("bruno")) return BuscarDestino("shop_bruno");
                if (m.Contains("condimentos") || m.Contains("eliseo") || m.Contains("amaro")) return BuscarDestino("shop_condimentos");
                if (m.Contains("sofia")) return BuscarDestino("shop_sofia");
                if (m.Contains("amelia")) return BuscarDestino("shop_amelia");
            }

            if (!string.IsNullOrEmpty(quest.targetID))
            {
                DestinoCiudad porTarget = BuscarDestino(quest.targetID);
                if (porTarget != null) return porTarget;
            }

            string texto = SinTildes($"{quest.questID} {quest.title} {quest.hintText}");
            if (texto.Contains("banco")) return BuscarDestino("VIC-021");
            if (texto.Contains("plaza")) return BuscarDestino("VIC-001");
            if (texto.Contains("elena") || texto.Contains("verduleria")) return BuscarDestino("shop_elena");
            if (texto.Contains("marina") || texto.Contains("pescaderia")) return BuscarDestino("shop_marina");
            if (texto.Contains("tomas") || texto.Contains("panaderia")) return BuscarDestino("shop_tomas");
            if (texto.Contains("bruno") || texto.Contains("carniceria")) return BuscarDestino("shop_bruno");
            if (texto.Contains("eliseo") || texto.Contains("especias") || texto.Contains("condimentos")) return BuscarDestino("shop_condimentos");
            if (texto.Contains("sofia") || texto.Contains("queseria")) return BuscarDestino("shop_sofia");
            if (texto.Contains("amelia") || texto.Contains("bazar")) return BuscarDestino("shop_amelia");

            return null;
        }

        // =========================================================================
        // GRAFO DE CALLES POR CRUCES Y VEREDAS
        // =========================================================================

        private static void ConstruirGrafoCalles(CityMapDto dto)
        {
            var rawSegments = new List<(Vector2 a, Vector2 b)>(1024);

            // 1. Segmentos de city_map.json transformados a mundo
            if (dto.roads != null)
            {
                for (int r = 0; r < dto.roads.Count; r++)
                {
                    RoadDto road = dto.roads[r];
                    if (road == null || road.segments == null) continue;
                    for (int s = 0; s < road.segments.Count; s++)
                    {
                        RoadSegDto seg = road.segments[s];
                        if (seg == null || seg.a == null || seg.b == null) continue;
                        Vector2 wa = DocToWorld(new Vector2(seg.a.x, seg.a.y));
                        Vector2 wb = DocToWorld(new Vector2(seg.b.x, seg.b.y));
                        if (Vector2.Distance(wa, wb) > 0.25f)
                            rawSegments.Add((wa, wb));
                    }
                }
            }

            // 2. Red canonica de veredas y ejes viales de Vicuna Centro (esquinas y pasos de cebra)
            float[] xs = { -92f, -20f, 19f, 25.5f, 52.7f, 56f, 85f, 92.5f, 129f, 169f, 198f, 245f };
            float[] ys = { -88f, -43f, -13.5f, -4.5f, 1.5f, 52.5f, 58.5f, 97f, 163f, 192f };

            // Ejes horizontales completos (evitando cruzar manzanas luego en filtro)
            for (int iy = 0; iy < ys.Length; iy++)
            {
                float y = ys[iy];
                for (int ix = 0; ix < xs.Length - 1; ix++)
                    rawSegments.Add((new Vector2(xs[ix], y), new Vector2(xs[ix + 1], y)));
            }
            // Ejes verticales completos
            for (int ix = 0; ix < xs.Length; ix++)
            {
                float x = xs[ix];
                for (int iy = 0; iy < ys.Length - 1; iy++)
                    rawSegments.Add((new Vector2(x, ys[iy]), new Vector2(x, ys[iy + 1])));
            }

            // La explanada conecta Prat y San Martín con el paradero de Independencia.
            rawSegments.Add((new Vector2(25.5f,179.5f), new Vector2(86.5f,179.5f)));
            rawSegments.Add((new Vector2(70.5f,179.5f), new Vector2(70.5f,192f)));
            rawSegments.Add((new Vector2(86.5f,163f), new Vector2(86.5f,192f)));

            // 3. Partir CADA tramo en TODAS sus intersecciones reales con los demas tramos antes de crear nodos
            int rawCount = rawSegments.Count;
            var tsPerSeg = new List<float>[rawCount];
            for (int i = 0; i < rawCount; i++)
                tsPerSeg[i] = new List<float> { 0f, 1f };

            const float touchSnapSq = 1.25f * 1.25f;
            for (int i = 0; i < rawCount; i++)
            {
                Vector2 a = rawSegments[i].a;
                Vector2 b = rawSegments[i].b;
                float minAx = Mathf.Min(a.x, b.x) - 1.3f;
                float maxAx = Mathf.Max(a.x, b.x) + 1.3f;
                float minAy = Mathf.Min(a.y, b.y) - 1.3f;
                float maxAy = Mathf.Max(a.y, b.y) + 1.3f;

                for (int j = i + 1; j < rawCount; j++)
                {
                    Vector2 c = rawSegments[j].a;
                    Vector2 d = rawSegments[j].b;
                    if (Mathf.Max(c.x, d.x) < minAx || Mathf.Min(c.x, d.x) > maxAx ||
                        Mathf.Max(c.y, d.y) < minAy || Mathf.Min(c.y, d.y) > maxAy)
                        continue;

                    if (TrySegmentIntersection(a, b, c, d, out float ta, out float tb))
                    {
                        if (ta > 0.01f && ta < 0.99f) tsPerSeg[i].Add(ta);
                        if (tb > 0.01f && tb < 0.99f) tsPerSeg[j].Add(tb);
                    }
                    else
                    {
                        // Uniones en T donde el extremo de un tramo toca el interior de otro
                        AddEndpointSplitIfNear(c, a, b, touchSnapSq, tsPerSeg[i]);
                        AddEndpointSplitIfNear(d, a, b, touchSnapSq, tsPerSeg[i]);
                        AddEndpointSplitIfNear(a, c, d, touchSnapSq, tsPerSeg[j]);
                        AddEndpointSplitIfNear(b, c, d, touchSnapSq, tsPerSeg[j]);
                    }
                }
            }

            var splitSegments = new List<(Vector2 a, Vector2 b)>(rawCount * 2);
            for (int i = 0; i < rawCount; i++)
            {
                Vector2 a = rawSegments[i].a;
                Vector2 b = rawSegments[i].b;
                List<float> ts = tsPerSeg[i];
                ts.Sort();
                Vector2 prev = a;
                for (int k = 1; k < ts.Count; k++)
                {
                    if (ts[k] - ts[k - 1] < 0.005f) continue;
                    Vector2 next = Vector2.Lerp(a, b, ts[k]);
                    if (Vector2.Distance(prev, next) >= 0.4f)
                    {
                        splitSegments.Add((prev, next));
                        prev = next;
                    }
                }
            }

            // 4. Crear nodos fusionando vertices cercanos (<= 1.25 casillas) y agregar aristas sin cruzar manzanas
            for (int i = 0; i < splitSegments.Count; i++)
            {
                Vector2 a = splitSegments[i].a;
                Vector2 b = splitSegments[i].b;
                if (SegmentoCruzaManzana(a, b)) continue;

                int na = ObtenerOCrearNodo(a, 1.25f);
                int nb = ObtenerOCrearNodo(b, 1.25f);
                if (na == nb) continue;
                AgregarAristaBidireccional(na, nb);
            }

            // 5. Asegurar conectividad entre componentes (por ejemplo tramos OSM perifericos)
            ConectarComponentesAislados();
        }

        private static bool TrySegmentIntersection(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out float ta, out float tb)
        {
            ta = 0f;
            tb = 0f;
            Vector2 r = b - a;
            Vector2 s = d - c;
            float denom = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(denom) < 1e-5f) return false;

            Vector2 qmp = c - a;
            ta = (qmp.x * s.y - qmp.y * s.x) / denom;
            tb = (qmp.x * r.y - qmp.y * r.x) / denom;
            if (ta < -0.005f || ta > 1.005f || tb < -0.005f || tb > 1.005f) return false;

            ta = Mathf.Clamp01(ta);
            tb = Mathf.Clamp01(tb);
            return true;
        }

        private static void AddEndpointSplitIfNear(Vector2 pt, Vector2 a, Vector2 b, float maxDistSq, List<float> ts)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.25f) return;
            float t = Vector2.Dot(pt - a, ab) / lenSq;
            if (t <= 0.02f || t >= 0.98f) return;
            Vector2 proj = a + ab * t;
            if ((pt - proj).sqrMagnitude <= maxDistSq)
                ts.Add(t);
        }

        private static int ObtenerOCrearNodo(Vector2 pos, float radioSnap)
        {
            float r2 = radioSnap * radioSnap;
            for (int i = 0; i < _nodos.Count; i++)
            {
                if ((_nodos[i] - pos).sqrMagnitude <= r2)
                    return i;
            }
            int idx = _nodos.Count;
            _nodos.Add(pos);
            _adyacencia.Add(new List<AristaGrafo>(4));
            return idx;
        }

        private static void AgregarAristaBidireccional(int a, int b)
        {
            if (a == b || a < 0 || b < 0) return;
            for (int i = 0; i < _adyacencia[a].Count; i++)
            {
                if (_adyacencia[a][i].Destino == b) return;
            }
            float cost = Vector2.Distance(_nodos[a], _nodos[b]);
            _adyacencia[a].Add(new AristaGrafo { Destino = b, Costo = cost });
            _adyacencia[b].Add(new AristaGrafo { Destino = a, Costo = cost });
            _aristasUnicas.Add(a < b ? (a, b) : (b, a));
        }

        private static void ConectarComponentesAislados()
        {
            int n = _nodos.Count;
            if (n <= 1) return;

            int[] comp = new int[n];
            for (int i = 0; i < n; i++) comp[i] = -1;

            var compNodes = new List<List<int>>();
            var queue = new Queue<int>();
            int mainComp = 0;
            int mainCount = 0;

            for (int i = 0; i < n; i++)
            {
                if (comp[i] != -1) continue;
                int id = compNodes.Count;
                var list = new List<int>();
                comp[i] = id;
                queue.Enqueue(i);
                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    list.Add(cur);
                    var edges = _adyacencia[cur];
                    for (int e = 0; e < edges.Count; e++)
                    {
                        int nxt = edges[e].Destino;
                        if (comp[nxt] == -1)
                        {
                            comp[nxt] = id;
                            queue.Enqueue(nxt);
                        }
                    }
                }
                if (list.Count > mainCount)
                {
                    mainCount = list.Count;
                    mainComp = id;
                }
                compNodes.Add(list);
            }

            if (compNodes.Count <= 1) return;

            List<int> principal = compNodes[mainComp];
            for (int c = 0; c < compNodes.Count; c++)
            {
                if (c == mainComp) continue;
                List<int> sub = compNodes[c];
                int bestA = -1, bestB = -1;
                float bestDist = float.MaxValue;
                for (int i = 0; i < sub.Count; i++)
                {
                    int na = sub[i];
                    for (int j = 0; j < principal.Count; j++)
                    {
                        int nb = principal[j];
                        float d = (_nodos[na] - _nodos[nb]).sqrMagnitude;
                        if (d < bestDist && !SegmentoCruzaManzana(_nodos[na], _nodos[nb]))
                        {
                            bestDist = d;
                            bestA = na;
                            bestB = nb;
                        }
                    }
                }
                if (bestA >= 0 && bestB >= 0)
                {
                    AgregarAristaBidireccional(bestA, bestB);
                }
            }
        }

        /// <summary>
        /// Verifica si un segmento atraviesa el interior de alguna manzana o de la plaza.
        /// </summary>
        public static bool SegmentoCruzaManzana(Vector2 a, Vector2 b)
        {
            for (int i = 0; i < ManzanasBloqueadas.Length; i++)
            {
                if (SegmentoIntersectaRect(a, b, ManzanasBloqueadas[i]))
                    return true;
            }
            return false;
        }

        private static bool SegmentoIntersectaRect(Vector2 p0, Vector2 p1, Rect r)
        {
            if (r.Contains(p0) || r.Contains(p1)) return true;

            float t0 = 0f;
            float t1 = 1f;
            float dx = p1.x - p0.x;
            float dy = p1.y - p0.y;

            if (!ClipTest(-dx, p0.x - r.xMin, ref t0, ref t1)) return false;
            if (!ClipTest(dx, r.xMax - p0.x, ref t0, ref t1)) return false;
            if (!ClipTest(-dy, p0.y - r.yMin, ref t0, ref t1)) return false;
            if (!ClipTest(dy, r.yMax - p0.y, ref t0, ref t1)) return false;

            return t0 <= t1;
        }

        private static bool ClipTest(float p, float q, ref float t0, ref float t1)
        {
            if (Mathf.Abs(p) < 1e-6f) return q >= 0f;
            float r = q / p;
            if (p < 0f)
            {
                if (r > t1) return false;
                if (r > t0) t0 = r;
            }
            else
            {
                if (r < t0) return false;
                if (r < t1) t1 = r;
            }
            return true;
        }

        // =========================================================================
        // BUSQUEDA A* ENTRE DOS PUNTOS DE MUNDO
        // =========================================================================

        public static List<Vector2> CalcularRuta(Vector2 origenMundo, Vector2 destinoPuertaMundo)
        {
            AsegurarInicializado();
            var ruta = new List<Vector2>();
            if (_nodos.Count == 0)
            {
                ruta.Add(origenMundo);
                ruta.Add(destinoPuertaMundo);
                return ruta;
            }

            // Conectar origen y destino al nodo/arista mas cercano sin cruzar manzanas
            int startEdgeA = -1, startEdgeB = -1;
            Vector2 startSnap = ProyectarAAristaMasCercana(origenMundo, out startEdgeA, out startEdgeB);

            int endEdgeA = -1, endEdgeB = -1;
            Vector2 endSnap = ProyectarAAristaMasCercana(destinoPuertaMundo, out endEdgeA, out endEdgeB);

            if (startEdgeA < 0 || endEdgeA < 0)
            {
                ruta.Add(origenMundo);
                ruta.Add(destinoPuertaMundo);
                return ruta;
            }

            // Si estan en la misma arista o en la misma vereda sin cruzar manzana, ir directo por la vereda
            bool sameEdge = (startEdgeA == endEdgeA && startEdgeB == endEdgeB) ||
                            (startEdgeA == endEdgeB && startEdgeB == endEdgeA);
            bool sameSidewalk = (Mathf.Abs(startSnap.y - endSnap.y) < 0.75f || Mathf.Abs(startSnap.x - endSnap.x) < 0.75f) &&
                                !SegmentoCruzaManzana(origenMundo, destinoPuertaMundo);
            if ((sameEdge && !SegmentoCruzaManzana(startSnap, endSnap)) || sameSidewalk)
            {
                ruta.Add(origenMundo);
                if (!sameSidewalk && Vector2.Distance(origenMundo, startSnap) > 0.5f && !SegmentoCruzaManzana(origenMundo, startSnap))
                    ruta.Add(startSnap);
                if (!sameSidewalk && Vector2.Distance(startSnap, endSnap) > 0.5f && !SegmentoCruzaManzana(startSnap, endSnap))
                    ruta.Add(endSnap);
                if (Vector2.Distance(ruta[ruta.Count - 1], destinoPuertaMundo) > 0.5f)
                    ruta.Add(destinoPuertaMundo);
                return ruta;
            }

            int baseCount = _nodos.Count;
            int startVirtual = baseCount;
            int endVirtual = baseCount + 1;

            // A* sobre _nodos + 2 nodos virtuales (startVirtual, endVirtual)
            int total = baseCount + 2;
            float[] gScore = new float[total];
            float[] fScore = new float[total];
            int[] cameFrom = new int[total];
            bool[] closed = new bool[total];
            for (int i = 0; i < total; i++)
            {
                gScore[i] = float.MaxValue;
                fScore[i] = float.MaxValue;
                cameFrom[i] = -1;
            }

            gScore[startVirtual] = 0f;
            fScore[startVirtual] = Vector2.Distance(startSnap, endSnap);

            var open = new List<int>(64) { startVirtual };

            while (open.Count > 0)
            {
                int bestIdx = 0;
                int current = open[0];
                float bestF = fScore[current];
                for (int i = 1; i < open.Count; i++)
                {
                    int cand = open[i];
                    if (fScore[cand] < bestF)
                    {
                        bestF = fScore[cand];
                        current = cand;
                        bestIdx = i;
                    }
                }

                if (current == endVirtual)
                {
                    ReconstruirCamino(cameFrom, current, startVirtual, endVirtual, origenMundo, startSnap, endSnap, destinoPuertaMundo, ruta);
                    return ruta;
                }

                open.RemoveAt(bestIdx);
                closed[current] = true;

                if (current == startVirtual)
                {
                    EvaluarVecino(startVirtual, startEdgeA, Vector2.Distance(startSnap, _nodos[startEdgeA]), endSnap, endVirtual, gScore, fScore, cameFrom, closed, open);
                    if (startEdgeB >= 0 && startEdgeB != startEdgeA)
                        EvaluarVecino(startVirtual, startEdgeB, Vector2.Distance(startSnap, _nodos[startEdgeB]), endSnap, endVirtual, gScore, fScore, cameFrom, closed, open);
                }
                else if (current < baseCount)
                {
                    var edges = _adyacencia[current];
                    for (int i = 0; i < edges.Count; i++)
                    {
                        EvaluarVecino(current, edges[i].Destino, edges[i].Costo, endSnap, endVirtual, gScore, fScore, cameFrom, closed, open);
                    }
                    if (current == endEdgeA || current == endEdgeB)
                    {
                        EvaluarVecino(current, endVirtual, Vector2.Distance(_nodos[current], endSnap), endSnap, endVirtual, gScore, fScore, cameFrom, closed, open);
                    }
                }
            }

            // Respaldo si no hubiera camino (no deberia ocurrir con grafo conectado)
            ruta.Add(origenMundo);
            ruta.Add(destinoPuertaMundo);
            return ruta;
        }

        private static void EvaluarVecino(
            int current,
            int neighbor,
            float edgeCost,
            Vector2 endSnap,
            int endVirtual,
            float[] gScore,
            float[] fScore,
            int[] cameFrom,
            bool[] closed,
            List<int> open)
        {
            if (neighbor < 0 || closed[neighbor]) return;
            float tentativeG = gScore[current] + edgeCost;
            if (tentativeG >= gScore[neighbor]) return;

            cameFrom[neighbor] = current;
            gScore[neighbor] = tentativeG;
            Vector2 nPos = neighbor == endVirtual ? endSnap : _nodos[neighbor];
            fScore[neighbor] = tentativeG + Vector2.Distance(nPos, endSnap);
            if (!open.Contains(neighbor)) open.Add(neighbor);
        }

        private static void ReconstruirCamino(
            int[] cameFrom,
            int current,
            int startVirtual,
            int endVirtual,
            Vector2 origenMundo,
            Vector2 startSnap,
            Vector2 endSnap,
            Vector2 destinoPuertaMundo,
            List<Vector2> outRuta)
        {
            var reversed = new List<Vector2>(32);
            int node = current;
            while (node != -1)
            {
                if (node == endVirtual) reversed.Add(endSnap);
                else if (node == startVirtual) reversed.Add(startSnap);
                else reversed.Add(_nodos[node]);
                node = cameFrom[node];
            }
            reversed.Reverse();

            outRuta.Add(origenMundo);
            for (int i = 0; i < reversed.Count; i++)
            {
                if (Vector2.Distance(outRuta[outRuta.Count - 1], reversed[i]) > 0.4f)
                    outRuta.Add(reversed[i]);
            }
            if (Vector2.Distance(outRuta[outRuta.Count - 1], destinoPuertaMundo) > 0.4f)
                outRuta.Add(destinoPuertaMundo);
        }

        private static Vector2 ProyectarAAristaMasCercana(Vector2 punto, out int bestA, out int bestB)
        {
            bestA = -1;
            bestB = -1;
            float bestDistSq = float.MaxValue;
            Vector2 bestProj = punto;

            for (int i = 0; i < _aristasUnicas.Count; i++)
            {
                int a = _aristasUnicas[i].a;
                int b = _aristasUnicas[i].b;
                Vector2 pa = _nodos[a];
                Vector2 pb = _nodos[b];
                Vector2 proj = ProyectarPuntoEnSegmento(punto, pa, pb);
                float d2 = (punto - proj).sqrMagnitude;
                if (d2 < bestDistSq && !SegmentoCruzaManzana(punto, proj))
                {
                    bestDistSq = d2;
                    bestA = a;
                    bestB = b;
                    bestProj = proj;
                }
            }

            if (bestA < 0)
            {
                // Fallback al nodo mas cercano si el punto estuviera pegado a una manzana
                for (int i = 0; i < _nodos.Count; i++)
                {
                    float d2 = (punto - _nodos[i]).sqrMagnitude;
                    if (d2 < bestDistSq)
                    {
                        bestDistSq = d2;
                        bestA = i;
                        bestB = _adyacencia[i].Count > 0 ? _adyacencia[i][0].Destino : i;
                        bestProj = _nodos[i];
                    }
                }
            }

            return bestProj;
        }

        private static Vector2 ProyectarPuntoEnSegmento(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 1e-6f) return a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return a + ab * t;
        }

        // =========================================================================
        // CONTROL DE GUIA ACTIVA
        // =========================================================================

        public static bool ActivarGuia(string idONombre, Vector2? origenMundo = null)
        {
            DestinoCiudad d = BuscarDestino(idONombre);
            if (d == null) return false;
            return ActivarGuia(d, origenMundo);
        }

        public static bool ActivarGuia(DestinoCiudad destino, Vector2? origenMundo = null)
        {
            if (destino == null) return false;
            AsegurarInicializado();

            Vector2 origen = origenMundo ?? _ultimaPosicionConocida;
            _destinoActivo = destino;
            _rutaActual.Clear();
            _rutaActual.AddRange(CalcularRuta(origen, destino.PuertaMundo));
            _indiceWaypointActual = _rutaActual.Count > 1 ? 1 : 0;

            OnGuiaActualizada?.Invoke();
            return true;
        }

        public static void CancelarGuia()
        {
            if (_destinoActivo == null && _rutaActual.Count == 0) return;
            _destinoActivo = null;
            _rutaActual.Clear();
            _indiceWaypointActual = 0;
            OnGuiaActualizada?.Invoke();
        }

        public static void RegistrarPosicionExterior(Vector2 posMundo)
        {
            _ultimaPosicionConocida = posMundo;
        }

        /// <summary>
        /// Actualiza el progreso de la guia. Devuelve true si el jugador acaba de llegar al destino.
        /// </summary>
        public static bool ActualizarProgreso(Vector2 posJugadorMundo, string escenaActual)
        {
            if (_destinoActivo == null) return false;

            // Si esta dentro de un local (restaurante o tienda), primero guiar hacia la salida sin apagar ni recalcular en ciudad.
            if (EsEscenaInterior(escenaActual))
            {
                return false;
            }

            _ultimaPosicionConocida = posJugadorMundo;

            // Llegada a menos de 3 casillas de la puerta del destino
            if (Vector2.Distance(posJugadorMundo, _destinoActivo.PuertaMundo) < DistanciaLlegada)
            {
                DestinoCiudad alcanzado = _destinoActivo;
                _destinoActivo = null;
                _rutaActual.Clear();
                _indiceWaypointActual = 0;
                OnDestinoAlcanzado?.Invoke(alcanzado);
                OnGuiaActualizada?.Invoke();
                return true;
            }

            // Avanzar waypoint si ya paso cerca
            while (_indiceWaypointActual < _rutaActual.Count - 1 &&
                   Vector2.Distance(posJugadorMundo, _rutaActual[_indiceWaypointActual]) < 2.5f)
            {
                _indiceWaypointActual++;
            }

            // Recalcular si se alejo mas de 8 casillas de la ruta
            if (_rutaActual.Count < 2 || DistanciaARuta(posJugadorMundo, _rutaActual) > UmbralDesvioRecalculo)
            {
                _rutaActual.Clear();
                _rutaActual.AddRange(CalcularRuta(posJugadorMundo, _destinoActivo.PuertaMundo));
                _indiceWaypointActual = _rutaActual.Count > 1 ? 1 : 0;
                OnGuiaActualizada?.Invoke();
            }

            return false;
        }

        public static bool EsEscenaInterior(string nombreEscena)
        {
            return string.Equals(nombreEscena, "02_Restaurant", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(nombreEscena, "04_ShopInterior", StringComparison.OrdinalIgnoreCase);
        }

        public static Vector2 ObtenerPuertaSalidaInterior(string nombreEscena)
        {
            if (string.Equals(nombreEscena, "02_Restaurant", StringComparison.OrdinalIgnoreCase))
                return new Vector2(0f, 1.5f);
            if (string.Equals(nombreEscena, "04_ShopInterior", StringComparison.OrdinalIgnoreCase))
                return new Vector2(0f, -4.5f);
            return Vector2.zero;
        }

        public static Vector2 ObtenerProximoCruce(Vector2 posJugadorMundo, string escenaActual)
        {
            if (_destinoActivo == null) return posJugadorMundo;
            if (EsEscenaInterior(escenaActual))
                return ObtenerPuertaSalidaInterior(escenaActual);
            if (_rutaActual.Count == 0) return _destinoActivo.PuertaMundo;
            int idx = Mathf.Clamp(_indiceWaypointActual, 0, _rutaActual.Count - 1);
            return _rutaActual[idx];
        }

        /// <summary>
        /// Genera hasta 15 puntos suaves por la vereda hacia el destino para dibujar huellas/puntos en el mundo.
        /// </summary>
        public static List<Vector2> ObtenerPuntosPasos(Vector2 posJugadorMundo, string escenaActual, int maxPasos = 15, float separacion = 1.6f)
        {
            var puntos = new List<Vector2>(maxPasos);
            if (_destinoActivo == null || maxPasos <= 0) return puntos;

            if (EsEscenaInterior(escenaActual))
            {
                Vector2 salida = ObtenerPuertaSalidaInterior(escenaActual);
                Vector2 dir = salida - posJugadorMundo;
                float dist = dir.magnitude;
                if (dist < 0.5f) return puntos;
                dir /= dist;
                for (float d = separacion; d < dist && puntos.Count < maxPasos; d += separacion)
                    puntos.Add(posJugadorMundo + dir * d);
                return puntos;
            }

            if (_rutaActual.Count == 0) return puntos;

            Vector2 cursor = posJugadorMundo;
            int idx = Mathf.Clamp(_indiceWaypointActual, 0, _rutaActual.Count - 1);
            float acumulado = separacion;

            for (int i = idx; i < _rutaActual.Count && puntos.Count < maxPasos; i++)
            {
                Vector2 target = _rutaActual[i];
                Vector2 seg = target - cursor;
                float len = seg.magnitude;
                if (len < 0.05f)
                {
                    cursor = target;
                    continue;
                }
                Vector2 dir = seg / len;
                float posEnSeg = acumulado;
                while (posEnSeg <= len && puntos.Count < maxPasos)
                {
                    puntos.Add(cursor + dir * posEnSeg);
                    posEnSeg += separacion;
                }
                acumulado = posEnSeg - len;
                cursor = target;
            }

            return puntos;
        }

        public static float DistanciaARuta(Vector2 punto, IReadOnlyList<Vector2> ruta)
        {
            if (ruta == null || ruta.Count == 0) return float.MaxValue;
            if (ruta.Count == 1) return Vector2.Distance(punto, ruta[0]);

            float minDist = float.MaxValue;
            for (int i = 0; i < ruta.Count - 1; i++)
            {
                Vector2 proj = ProyectarPuntoEnSegmento(punto, ruta[i], ruta[i + 1]);
                float d = Vector2.Distance(punto, proj);
                if (d < minDist) minDist = d;
            }
            return minDist;
        }

        public static float CalcularDistanciaRestante(Vector2 posJugadorMundo)
        {
            if (_destinoActivo == null) return 0f;
            if (_rutaActual.Count == 0) return Vector2.Distance(posJugadorMundo, _destinoActivo.PuertaMundo);

            int idx = Mathf.Clamp(_indiceWaypointActual, 0, _rutaActual.Count - 1);
            float total = Vector2.Distance(posJugadorMundo, _rutaActual[idx]);
            for (int i = idx; i < _rutaActual.Count - 1; i++)
            {
                total += Vector2.Distance(_rutaActual[i], _rutaActual[i + 1]);
            }
            return total;
        }

        /// <summary>Largo total de una ruta, en casillas.</summary>
        public static float CalcularDistanciaRuta(IReadOnlyList<Vector2> ruta)
        {
            float total = 0f;
            for (int i = 1; ruta != null && i < ruta.Count; i++) total += Vector2.Distance(ruta[i - 1], ruta[i]);
            return total;
        }

        public static int CalcularCuadras(float distanciaCasillas)
        {
            if (distanciaCasillas < DistanciaLlegada) return 0;
            return Mathf.Max(1, Mathf.RoundToInt(distanciaCasillas / CasillasPorCuadra));
        }

        private static readonly string[] CallesDireccion =
        {
            " Gabriela Mistral", " Chacabuco", " Arturo Prat", " San Martín", " San Martin",
            " O'Higgins", " Yungay", " Infante", " Condell", " Baquedano", " Freire",
            " Sargento Aldea", " Independencia", " Maipú", " Maipu", " Alameda Las Delicias",
            " José Miguel Carrera", " Jose Miguel Carrera", " Riquelme", " Los Guindos"
        };

        /// <summary>Devuelve el nombre corto del destino sin la dirección de calle.</summary>
        public static string NombreCorto(string nombre)
        {
            if (string.IsNullOrWhiteSpace(nombre)) return string.Empty;
            string result = nombre.Trim();
            int cut = -1;
            for (int i = 0; i < CallesDireccion.Length; i++)
            {
                int idx = result.IndexOf(CallesDireccion[i], StringComparison.OrdinalIgnoreCase);
                if (idx > 0 && (cut < 0 || idx < cut))
                    cut = idx;
            }
            if (cut > 0)
                result = result.Substring(0, cut).TrimEnd(' ', ',', '-', '·');
            return result;
        }

        public static string FormatearCuadras(int cuadras)
        {
            if (cuadras <= 0) return "Cerca";
            return cuadras == 1 ? "1 cuadra" : $"{cuadras} cuadras";
        }

        public static string FormatearTiempoCaminando(float distanciaCasillas)
        {
            float segs = distanciaCasillas / VelocidadCaminata;
            if (segs < 45f) return "< 1 min a pie";
            int mins = Mathf.Max(1, Mathf.RoundToInt(segs / 60f));
            return $"~{mins} min a pie";
        }
    }
}
