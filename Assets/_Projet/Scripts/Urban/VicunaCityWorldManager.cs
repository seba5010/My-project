using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.Environment;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Maintains the legacy restaurant's illustrative urban surroundings.
    /// This authored layout is not a surveyed reconstruction of Vicu?a 2026.
    /// Geographic reference data and its evidence belong in the separate documentary scene.
    /// </summary>
    [ExecuteInEditMode]
    public class VicunaCityWorldManager : MonoBehaviour
    {
        public static VicunaCityWorldManager Instance { get; private set; }

        [Header("City Configuration")]
        [Tooltip("Fallback legacy. En produccion la ciudad debe quedar horneada y visible en Edit Mode.")]
        public bool buildOnStart = false;
        public Vector2Int plazaCenterGrid = new Vector2Int(42, 14);
        public Vector2Int plazaSize = new Vector2Int(28, 28);
        [Min(0.01f)] public float gridUnit = 1f;

        [Header("Scope Control")]
        [Tooltip("Solo construye la Plaza Gabriela Mistral y preserva la entrada del restaurante. Desactiva calles, hitos, vegetación perimetral y mobiliario urbano fuera de la plaza.")]
        public bool plazaOnly = true;

        [Header("Reviewed plaza memorial")]
        [Tooltip("Assign only reviewed art of the actual reclining stone memorial. No fountain or bust fallback is used.")]
        public Sprite memorialPlazaOverride;

        [Header("Authentic Landmark Overrides (Vicuna 2026)")]
        [Tooltip("Authentic Bavarian crenellated balcony tower")]
        public Sprite torreBauerOverride;
        [Tooltip("Authentic Teatro Municipal on Calle San Martín")]
        public Sprite teatroMunicipalOverride;
        [Tooltip("Authentic Museo de Arte Sacro on Calle Gabriela Mistral")]
        public Sprite museoArteSacroOverride;
        [Tooltip("Authentic cultural stage in Plaza Gabriela Mistral")]
        public Sprite escenarioPlazaOverride;

        private readonly HashSet<string> missingSprites = new HashSet<string>();

        [Header("Hierarchy Roots")]
        public Transform worldBoundsRoot;
        public Transform streetsRoot;
        public Transform plazaRoot;
        public Transform buildingsRoot;
        public Transform vegetationRoot;
        public Transform streetFurnitureRoot;
        public Transform pedestriansRoot;
        public Transform widerCityMapRoot;

        [Header("Wider City 45 POI Complement")]
        public bool build45POIMap = false;
        public VicunaGeoCityMapManager cityMapManager;

        [Header("Lighting & Atmosphere")]
        public Color warmNightColonialColor = new Color(1f, 0.95f, 0.78f, 1f);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this && Application.isPlaying)
            {
                Destroy(gameObject);
                return;
            }

            if (Application.isPlaying && buildOnStart)
            {
                if (HasBakedWorldContent())
                {
                    Debug.LogWarning(
                        "[VicunaCityWorldManager] Se omitio la reconstruccion runtime porque la escena ya contiene " +
                        "urbanismo horneado. Las posiciones visibles en el Editor se conservaran.", this);
                }
                else
                {
                    BuildOrRebuildCity(false);
                }
            }
        }

        /// <summary>
        /// Indica si la escena ya contiene una representacion urbana editable. Impide que
        /// Play Mode reemplace edificios acomodados manualmente en el Editor.
        /// </summary>
        public bool HasBakedWorldContent()
        {
            Transform[] authoredRoots =
            {
                streetsRoot,
                plazaRoot,
                buildingsRoot,
                vegetationRoot,
                streetFurnitureRoot
            };

            foreach (Transform root in authoredRoots)
            {
                if (root != null && root.childCount > 0)
                    return true;
            }

            return false;
        }

        /// <summary>
        /// Fully reconstructs the entire city of Vicuña according to the 2026 unified documentation
        /// </summary>
        [ContextMenu("Reconstruir Ciudad y Pavimentos (Completo)")]
        public void BuildOrRebuildCity(bool clearPrevious = true)
        {
            // Keep the legacy parameter for callers, but never append generated content.
            // In particular Awake(false) must replace the city baked into the scene.
            EnsureRoots();
            ClearCity();
            missingSprites.Clear();

            if (plazaOnly)
            {
                // Modo Plaza Only: solo construye la plaza central y preserva el restaurante
                BuildWorldBoundaries();
                BuildBasePavement();
                BuildCentralPlaza();
                BuildPlazaSoleras();
                PreserveRestaurantEntrance();
                SetupPedestrianLife(); // Solo peatones en la plaza
            }
            else
            {
                // Construcción completa de la ciudad
                // 0. Blindaje perimetral contra la zona negra
                BuildWorldBoundaries();

                // 0. Base universal de pavimento urbano continuo (sortingOrder = -8, blindaje contra vacío azul)
                BuildBasePavement();

                // 1. Reconstrucción de Calles y Veredas (San Martín, Arturo Prat, Gabriela Mistral, Chacabuco y Calle Infante)
                BuildPerimeterStreets();

                // 2. Reconstrucción de Manzanas Adyacentes (Manzana Sur con casonas y Casa de la Cultura, Manzanas Oeste, Norte y Este)
                BuildUrbanGroundAndAdjacentBlocks();

                // 3. Reconstruct Plaza Gabriela Mistral (Heart of the city)
                BuildCentralPlaza();
                BuildPlazaSoleras();

                // 4. Reconstruct Landmarks, Churches, Municipalidad, and Heritage Facades
                BuildLandmarksAndFacades();

                // 5. Reconstruct Botanical Landscape (Schinus molle weeping trees, palms, bougainvilleas)
                BuildBotanicalLandscape();

                // 6. Reconstruct Street Furniture, Lamps, Benches, Bollards & Signs
                BuildStreetFurniture();

                PreserveRestaurantEntrance();

                // 7. Setup Citizens & Pedestrian Life System
                SetupPedestrianLife();
            }

            if (missingSprites.Count > 0)
                Debug.LogWarning($"[VicunaCityWorldManager] Missing {missingSprites.Count} sprites: {string.Join(", ", missingSprites)}", this);
            Debug.Log($"[VicunaCityWorldManager] Urban layout rebuilt (plazaOnly={plazaOnly}); missing sprites: {missingSprites.Count}. Visual and walkability review is still required.", this);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ClearCity()
        {
            EnsureRoots();
            var spawner = pedestriansRoot.GetComponent<VicunaPedestrianSpawner>();
            if (spawner != null) spawner.enabled = false;
            Transform[] roots = { worldBoundsRoot, streetsRoot, plazaRoot, buildingsRoot, vegetationRoot, streetFurnitureRoot, pedestriansRoot };
            foreach (Transform r in roots)
            {
                if (r != null)
                {
                    // Destroy is deferred in Play Mode; do not wait for childCount to shrink.
                    for (int i = r.childCount - 1; i >= 0; i--)
                    {
                        Transform child = r.GetChild(i);
                        if (Application.isPlaying)
                        {
                            // A same-frame rebuild must not retain old colliders or children.
                            child.gameObject.SetActive(false);
                            child.SetParent(null, true);
                            Destroy(child.gameObject);
                        }
                        else DestroyImmediate(child.gameObject);
                    }
                }
            }
        }

        private void EnsureRoots()
        {
            if (worldBoundsRoot == null) worldBoundsRoot = GetOrCreateChild("00_World_Boundaries");
            if (streetsRoot == null) streetsRoot = GetOrCreateChild("01_Streets_Calzadas_Veredas");
            if (plazaRoot == null) plazaRoot = GetOrCreateChild("02_Plaza_Gabriela_Mistral");
            if (buildingsRoot == null) buildingsRoot = GetOrCreateChild("03_Landmarks_Facades_Stores");
            if (vegetationRoot == null) vegetationRoot = GetOrCreateChild("04_Botanical_Trees_Planters");
            if (streetFurnitureRoot == null) streetFurnitureRoot = GetOrCreateChild("05_Street_Furniture_Lamps");
            if (pedestriansRoot == null) pedestriansRoot = GetOrCreateChild("06_Citizens_Pedestrians");
        }

        private Transform GetOrCreateChild(string name)
        {
            Transform t = transform.Find(name);
            if (t == null)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(transform, false);
                t = go.transform;
            }
            return t;
        }

        #region 0. World Boundaries (Blindaje perimetral contra la zona negra)

        /// <summary>
        /// Crea colisionadores perimetrales infranqueables alrededor de toda la red urbana y el bulevar del restaurante,
        /// impidiendo que el jugador camine hacia la zona negra o vacío infinito exterior.
        /// </summary>
        private void BuildWorldBoundaries()
        {
            if (worldBoundsRoot == null) return;

            // 1. Límites perimetrales del mundo (ampliación Plaza V2: X -14.5..90.5, Y -22.5..60.5)
            // Límite Norte (detrás de las fachadas de Gabriela Mistral)
            CreateBoundary("WorldBounds_North", new Vector3(38f, 60.5f, 0f), new Vector2(107f, 2f), worldBoundsRoot);
            // Límite Sur (al sur de Calle Infante)
            CreateBoundary("WorldBounds_South", new Vector3(38f, -22.5f, 0f), new Vector2(107f, 2f), worldBoundsRoot);
            // Límite Este (detrás de las casonas de Arturo Prat)
            CreateBoundary("WorldBounds_East", new Vector3(90.5f, 19f, 0f), new Vector2(2f, 85f), worldBoundsRoot);
            // Límite Oeste (detrás del perímetro del restaurante)
            CreateBoundary("WorldBounds_West", new Vector3(-14.5f, 19f, 0f), new Vector2(2f, 85f), worldBoundsRoot);

            // 2. El bulevar conecta libremente con Calle San Martín y la Plaza Gabriela Mistral.
            // Los límites exteriores (WorldBounds_North, South, East, West) blindan todo el mundo.
        }

        private void CreateBoundary(string name, Vector3 pos, Vector2 size, Transform parent)
        {
            Transform existing = parent.Find(name);
            if (existing != null) return;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        #endregion

        #region 1. Streets, Sidewalks & Urban Blocks

        /// <summary>
        /// Base universal de pavimento continuo de cemento gris neutro a sortingOrder = -60.
        /// Cubre todo el rango visible de cámara (bounds X: 18..76, Y: -24..44)
        /// eliminando cualquier vacío o azul de cámara en toda la ciudad.
        /// </summary>
        private void BuildBasePavement()
        {
            Sprite cement = (LoadSprite("Floor/floor_cement_vicuna") is var spriteRef && spriteRef != null ? spriteRef : LoadSprite("Floor/floor_vereda_vicuna"));
            if (cement == null) return;

            Transform baseRoot = streetsRoot.Find("00_UrbanBase_Pavement");
            if (baseRoot == null)
            {
                GameObject go = new GameObject("00_UrbanBase_Pavement");
                go.transform.SetParent(streetsRoot, false);
                baseRoot = go.transform;
            }

            // Excluir estrictamente el recinto del restaurante (X < 18). Solo pavimentar la ciudad/plaza (X: 18 a 76).
            for (int x = 18; x <= 76; x += 4)
            {
                for (int y = -24; y <= 44; y += 4)
                {
                    CreateTile("Urban_Base_Cement", cement, new Vector3(x + 2f, y + 2f, 0f), 4f, 4f, -60, baseRoot);
                }
            }
        }

        /// <summary>
        /// Reconstruye los 5 ejes viales principales de Vicuña:
        /// San Martín, Arturo Prat, Gabriela Mistral, Chacabuco y la paralela sur Calle Infante,
        /// con sus calzadas de asfalto gris, veredas de cemento gris, soleras de andesita y cruces peatonales.
        /// </summary>
        private void BuildPerimeterStreets()
        {
            Sprite road = (LoadSprite("Floor/road_asphalt_vicuna") is var spriteRef && spriteRef != null ? spriteRef : (LoadSprite("Floor/road_asphalt") is var spriteRef3 && spriteRef3 != null ? spriteRef3 : LoadSprite("Floor/road_cobblestone_elqui")));
            Sprite vereda = (LoadSprite("Floor/floor_cement_vicuna") is var spriteRef2 && spriteRef2 != null ? spriteRef2 : LoadSprite("Floor/floor_vereda_vicuna"));
            Sprite solera = LoadSprite("Floor/floor_solera_vicuna");

            // 1. Calle San Martín (Eje Oeste: X: 20 a 26, extendida de Y: -22 a 42)
            for (int y = -22; y <= 42; y += 2)
            {
                CreateTile("SanMartin_Road", road, new Vector3(22f, y, 0f), 4f, 2f, -6, streetsRoot);
                CreateTile("SanMartin_Sidewalk_West", vereda, new Vector3(18f, y, 0f), 4f, 2f, -5, streetsRoot);
                CreateTile("SanMartin_Sidewalk_East", vereda, new Vector3(25f, y, 0f), 2f, 2f, -5, streetsRoot);
            }

            // 2. Calle Arturo Prat (Eje Este: X: 56 a 62, extendida de Y: -22 a 42)
            for (int y = -22; y <= 42; y += 2)
            {
                CreateTile("ArturoPrat_Road", road, new Vector3(58f, y, 0f), 4f, 2f, -6, streetsRoot);
                CreateTile("ArturoPrat_Sidewalk_West", vereda, new Vector3(55f, y, 0f), 2f, 2f, -5, streetsRoot);
                CreateTile("ArturoPrat_Sidewalk_East", vereda, new Vector3(63.5f, y, 0f), 5f, 2f, -5, streetsRoot);
            }

            // 3. Calle Gabriela Mistral (Eje Norte: X: 18 a 74, Y: 28 a 34)
            for (int x = 18; x <= 74; x += 2)
            {
                CreateTile("GabrielaMistral_Road", road, new Vector3(x, 31f, 0f), 2f, 4f, -6, streetsRoot, 90f);
                CreateTile("GabrielaMistral_Sidewalk_North", vereda, new Vector3(x, 36f, 0f), 2f, 6f, -5, streetsRoot);
                CreateTile("GabrielaMistral_Sidewalk_South", vereda, new Vector3(x, 28f, 0f), 2f, 2f, -5, streetsRoot);
            }

            // 4. Calle Chacabuco (Eje Sur Plaza: X: 18 a 74, Y: -6 a 0 - NO invadir restaurante X < 18)
            for (int x = 18; x <= 74; x += 2)
            {
                CreateTile("Chacabuco_Road", road, new Vector3(x, -3f, 0f), 2f, 4f, -6, streetsRoot, 90f);
                CreateTile("Chacabuco_Sidewalk_South", vereda, new Vector3(x, -7.5f, 0f), 2f, 5f, -5, streetsRoot);
                CreateTile("Chacabuco_Sidewalk_North", vereda, new Vector3(x, 0f, 0f), 2f, 2f, -5, streetsRoot);
            }

            // 5. Calle Infante (Eje Sur Paralelo Canónico de Vicuña: X: 18 a 74, Y: -22 a -14)
            for (int x = 18; x <= 74; x += 2)
            {
                CreateTile("Infante_Road", road, new Vector3(x, -18f, 0f), 2f, 4f, -6, streetsRoot, 90f);
                CreateTile("Infante_Sidewalk_North", vereda, new Vector3(x, -15f, 0f), 2f, 2f, -5, streetsRoot);
                CreateTile("Infante_Sidewalk_South", vereda, new Vector3(x, -21f, 0f), 2f, 2f, -5, streetsRoot);
            }

            // 6. Bulevar y corredor de expansión del mercado este (X: 8.5 a 18, Y: -12 a 6)
            BuildEastMarketExpansionBulevar();

            // Pasos peatonales (Crosswalks) en las intersecciones viales
            // Gabriela Mistral con San Martín y Arturo Prat
            CreateCrosswalk(new Vector3(22f, 27f, 0f), 0f);
            CreateCrosswalk(new Vector3(22f, 35f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, 27f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, 35f, 0f), 0f);
            // Chacabuco con San Martín y Arturo Prat
            CreateCrosswalk(new Vector3(22f, 1f, 0f), 0f);
            CreateCrosswalk(new Vector3(22f, -7f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, 1f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, -7f, 0f), 0f);
            // Infante con San Martín y Arturo Prat
            CreateCrosswalk(new Vector3(22f, -14f, 0f), 0f);
            CreateCrosswalk(new Vector3(22f, -22f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, -14f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, -22f, 0f), 0f);

            // Soleras de andesita en los ejes viales
            CreateCurbLine("SanMartin_Curb_West", solera, 20f, -22f, 42f, true, streetsRoot);
            CreateCurbLine("SanMartin_Curb_East", solera, 24f, -22f, 42f, true, streetsRoot);
            CreateCurbLine("ArturoPrat_Curb_West", solera, 56f, -22f, 42f, true, streetsRoot);
            CreateCurbLine("ArturoPrat_Curb_East", solera, 60f, -22f, 42f, true, streetsRoot);

            CreateCurbLine("GabrielaMistral_Curb_South", solera, 20f, 29f, 74f, false, streetsRoot);
            CreateCurbLine("GabrielaMistral_Curb_North", solera, 20f, 33f, 74f, false, streetsRoot);
            CreateCurbLine("Chacabuco_Curb_North", solera, 20f, -1f, 74f, false, streetsRoot);
            CreateCurbLine("Chacabuco_Curb_South", solera, 20f, -5f, 74f, false, streetsRoot);
            CreateCurbLine("Infante_Curb_North", solera, 20f, -16f, 74f, false, streetsRoot);
            CreateCurbLine("Infante_Curb_South", solera, 20f, -20f, 74f, false, streetsRoot);
        }

        /// <summary>
        /// Bulevar y corredor de transición de la expansión del mercado este (X: 8.5 a 18, Y: -12 a 6).
        /// Pavimenta el área con baldosas de cemento gris neutro y soleras de delimitación perimetral en X = 18,
        /// resolviendo vacíos negros y garantizando que la expansión no se fusione indiscriminadamente con la plaza.
        /// </summary>
        private void BuildEastMarketExpansionBulevar()
        {
            Sprite cement = (LoadSprite("Floor/floor_cement_vicuna") is var spriteRef && spriteRef != null ? spriteRef : LoadSprite("Floor/floor_vereda_vicuna"));
            Sprite solera = LoadSprite("Floor/floor_solera_vicuna");
            if (cement == null) return;

            Transform marketAlleyRoot = streetsRoot.Find("02_EastMarket_Expansion_Bulevar");
            if (marketAlleyRoot == null)
            {
                GameObject go = new GameObject("02_EastMarket_Expansion_Bulevar");
                go.transform.SetParent(streetsRoot, false);
                marketAlleyRoot = go.transform;
            }

            // Pavimentar el callejón de expansión este entre el restaurante (X = 9) y Calle San Martín (X = 18)
            for (int x = 9; x <= 17; x += 2)
            {
                for (int y = -12; y <= 6; y += 2)
                {
                    CreateTile("MarketExpansion_Ground", cement, new Vector3(x, y, 0f), 2f, 2f, -55, marketAlleyRoot);
                }
            }

            // Solera de andesita que delimita y separa la expansión este de la vereda oeste de San Martín
            if (solera != null)
            {
                CreateCurbLine("MarketExpansion_BoundaryCurb", solera, 18f, -12f, 6f, true, marketAlleyRoot);
            }
        }

        /// <summary>
        /// Pavimentación integral de manzanas adyacentes a la plaza:
        /// Manzana Sur (Casonas y Casa de la Cultura), Manzana Oeste (Tiendas y Municipalidad),
        /// Manzana Norte (Atrio de la Iglesia y Pueblito) y Manzana Este (Casonas de Arturo Prat).
        /// </summary>
        private void BuildUrbanGroundAndAdjacentBlocks()
        {
            Sprite road = (LoadSprite("Floor/road_asphalt_vicuna") is var spriteRef && spriteRef != null ? spriteRef : LoadSprite("Floor/road_cobblestone_elqui"));
            Sprite vereda = (LoadSprite("Floor/floor_cement_vicuna") is var spriteRef2 && spriteRef2 != null ? spriteRef2 : LoadSprite("Floor/floor_vereda_vicuna"));
            Sprite piedra = LoadSprite("Floor/floor_cobblestone");
            if (piedra == null) piedra = road;

            // 1. Manzana Sur (Sector Casonas Coloniales y Casa de la Cultura, Y: -7 a -14, X: 26 a 54)
            // Asiento y vereda frontal bajo las fachadas de las casonas:
            for (int x = 26; x <= 54; x += 2)
            {
                CreateTile("ManzanaSur_Vereda_Casonas", vereda, new Vector3(x, -8f, 0f), 2f, 2f, -5, streetsRoot);
                CreateTile("ManzanaSur_Vereda_Casonas", vereda, new Vector3(x, -10f, 0f), 2f, 2f, -5, streetsRoot);
                // Patios empedrados y solares traseros hacia Calle Infante:
                CreateTile("ManzanaSur_Patio_Empedrado", piedra, new Vector3(x, -12f, 0f), 2f, 2f, -6, streetsRoot);
                CreateTile("ManzanaSur_Patio_Empedrado", piedra, new Vector3(x, -14f, 0f), 2f, 2f, -6, streetsRoot);
            }

            // 2. Manzana Oeste (Sector Tiendas, Municipalidad y Acceso Este, X: 18 a 20, Y: -14 a 30)
            // Excluir estrictamente el recinto del restaurante (X < 18, Y entre -13 y 7)
            for (int x = 18; x <= 20; x += 2)
            {
                for (int y = -14; y <= 30; y += 2)
                {
                    if (y >= -13 && y <= 7) continue; // Respetar huella del restaurante
                    CreateTile("ManzanaOeste_Pavement", vereda, new Vector3(x, y, 0f), 2f, 2f, -5, streetsRoot);
                }
            }

            // 3. Manzana Norte (Sector Atrio Iglesia, Pueblito de Artesanos y Torre Bauer, X: 18 a 62, Y: 36 a 42)
            for (int x = 18; x <= 62; x += 2)
            {
                for (int y = 36; y <= 42; y += 2)
                {
                    CreateTile("ManzanaNorte_Atrio", piedra, new Vector3(x, y, 0f), 2f, 2f, -5, streetsRoot);
                }
            }

            // 4. Manzana Este (Sector Casonas Residenciales de Arturo Prat, X: 62 a 74, Y: -14 a 30)
            for (int x = 62; x <= 74; x += 2)
            {
                for (int y = -14; y <= 30; y += 2)
                {
                    CreateTile("ManzanaEste_Pavement", vereda, new Vector3(x, y, 0f), 2f, 2f, -5, streetsRoot);
                }
            }
        }

        /// <summary>
        /// Soleras de piedra del perímetro de la plaza. Se generan después de
        /// BuildCentralPlaza y en ambas rutas (plazaOnly y ciudad completa),
        /// para que la plaza nunca quede sin el remate de andesita.
        /// </summary>
        private void BuildPlazaSoleras()
        {
            Sprite solera = LoadSprite("Floor/floor_solera_vicuna");
            if (solera == null) return;
            CreateCurbLine("Plaza_Curb_West", solera, 24f, 0f, 28f, true, plazaRoot);
            CreateCurbLine("Plaza_Curb_East", solera, 56f, 0f, 28f, true, plazaRoot);
            CreateCurbLine("Plaza_Curb_South", solera, 24f, 0f, 56f, false, plazaRoot);
            CreateCurbLine("Plaza_Curb_North", solera, 24f, 28f, 56f, false, plazaRoot);
        }

        private void CreateCurbLine(string name, Sprite sprite, float fixedAxis, float from, float to,
            bool vertical, Transform parent)
        {
            if (sprite == null) return;
            float step = Mathf.Max(0.5f, sprite.bounds.size.x);
            for (float cursor = from; cursor < to; cursor += step)
            {
                float length = Mathf.Min(step, to - cursor);
                if (length <= 0.1f) continue;
                Vector3 cityPosition = vertical
                    ? new Vector3(fixedAxis, cursor + length * 0.5f, 0f)
                    : new Vector3(cursor + length * 0.5f, fixedAxis, 0f);
                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.position = CityToWorld(cityPosition);
                go.transform.localScale = new Vector3(length / step, 1f, 1f) * EffectiveGridUnit;
                if (vertical) go.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                renderer.sprite = sprite;
                renderer.sortingOrder = -4;
            }
        }

        private void CreateCrosswalk(Vector3 pos, float rotZ)
        {
            Sprite s = LoadSprite("Floor/road_crosswalk_vicuna");
            if (s == null) return;
            GameObject go = new GameObject("Crosswalk");
            go.transform.parent = streetsRoot;
            go.transform.position = CityToWorld(pos);
            go.transform.localScale = Vector3.one * EffectiveGridUnit;
            go.transform.rotation = Quaternion.Euler(0, 0, rotZ);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingOrder = -5;
        }

        #endregion

        #region 2. Central Plaza Gabriela Mistral

        private void BuildCentralPlaza()
        {
            Sprite vereda = LoadSprite("Floor/floor_vereda_vicuna");
            Sprite pirca = LoadSprite("Decorations/decor_pirca_elqui");
            Sprite pavimentoCentral = LoadSprite("Floor/floor_vereda_vicuna"); // Usar mismo sprite con variación de patrón
            Sprite adoquinCentral = LoadSprite("Floor/road_cobblestone_elqui"); // Para bandas centrales

            // Plaza Floor paving - Patrón auténtico: bandas concéntricas + pavimento central
            // Anillo exterior: vereda terracota (2 celdas de ancho)
            for (int x = 25; x <= 55; x += 2)
            {
                for (int y = 0; y <= 28; y += 2)
                {
                    bool esBorde = (x <= 27 || x >= 53 || y <= 2 || y >= 26);
                    if (esBorde)
                    {
                        CreateTile("PlazaTile_Borde", vereda, new Vector3(x, y, 0f), 2f, 2f, -5, plazaRoot);
                    }
                }
            }

            // Área central: patrón de adoquines con bandas diagonales (estilo plaza Mistral)
            for (int x = 27; x <= 53; x += 2)
            {
                for (int y = 2; y <= 26; y += 2)
                {
                    // Crear patrón de rombo/espiga en el centro
                    int relX = x - 40;
                    int relY = y - 14;
                    bool esBandaCentral = Mathf.Abs(relX) <= 6 && Mathf.Abs(relY) <= 6;
                    
                    if (esBandaCentral)
                    {
                        // Patrón de adoquines para zona ceremonial central
                        CreateTile("PlazaTile_Central", adoquinCentral, new Vector3(x, y, 0f), 2f, 2f, -4, plazaRoot);
                    }
                    else
                    {
                        // Vereda terracota para resto
                        CreateTile("PlazaTile_Interior", vereda, new Vector3(x, y, 0f), 2f, 2f, -5, plazaRoot);
                    }
                }
            }

            // Ejes ceremoniales: banda Norte-Sur y Este-Oeste en adoquín
            for (int y = 0; y <= 28; y += 2)
            {
                CreateTile("PlazaTile_EjeNS", adoquinCentral, new Vector3(40f, y, 0f), 2f, 2f, -3, plazaRoot);
                CreateTile("PlazaTile_EjeNS_2", adoquinCentral, new Vector3(42f, y, 0f), 2f, 2f, -3, plazaRoot);
            }
            for (int x = 26; x <= 54; x += 2)
            {
                CreateTile("PlazaTile_EjeEO", adoquinCentral, new Vector3(x, 14f, 0f), 2f, 2f, -3, plazaRoot);
                CreateTile("PlazaTile_EjeEO_2", adoquinCentral, new Vector3(x, 16f, 0f), 2f, 2f, -3, plazaRoot);
            }

            // ZIP documentation 02/08 forbids replacing the real stone face memorial
            // with an invented blue fountain or a conventional bust. Keep original art
            // in the repository, but require an explicitly reviewed sprite here.
            if (memorialPlazaOverride != null)
            {
                GameObject memorial = new GameObject("Memorial_Plaza_Reviewed_Override");
                memorial.transform.SetParent(plazaRoot, false);
                memorial.transform.position = CityToWorld(new Vector3(40f, 14f, 0f));
                memorial.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = memorial.AddComponent<SpriteRenderer>();
                sr.sprite = memorialPlazaOverride;
                sr.sortingOrder = 9;
                // No collider: the real footprint has not been validated.
            }
            else
            {
                Debug.LogWarning("[VicunaCityWorldManager] Plaza memorial omitted: assign reviewed art of the actual reclining stone face to memorialPlazaOverride. The legacy plaza layout is illustrative and has not passed geographic fidelity QA.", this);
            }

            // Authentic Cultural Stage (Escenario Cultural Plaza Mistral)
            if (escenarioPlazaOverride != null)
            {
                GameObject escenario = new GameObject("Decor_Escenario_Plaza_Mistral");
                escenario.transform.SetParent(plazaRoot, false);
                escenario.transform.position = CityToWorld(new Vector3(40f, 6f, 0f));
                escenario.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = escenario.AddComponent<SpriteRenderer>();
                sr.sprite = escenarioPlazaOverride;
                sr.sortingOrder = 8;
                BoxCollider2D col = escenario.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.6f, 0.85f);
                col.offset = new Vector2(0f, -0.8f);
            }

            // Traditional Artisan & Papaya Market Cart (East promenade at X: 48, Y: 14)
            Sprite cartSprite = LoadSprite("Decorations/decor_carrito_feria_elqui");
            if (cartSprite != null)
            {
                GameObject cart = new GameObject("Street_Cart_Feria_Artesanal");
                cart.transform.parent = plazaRoot;
                cart.transform.position = CityToWorld(new Vector3(48f, 14f, 0f));
                cart.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = cart.AddComponent<SpriteRenderer>();
                sr.sprite = cartSprite;
                sr.sortingOrder = 7;

                BoxCollider2D col = cart.AddComponent<BoxCollider2D>();
                col.size = new Vector2(1.45f, 0.55f);
                col.offset = new Vector2(0f, -0.2f);
            }

            // Perimeter Pircas (Dry stone walls around garden patches) - EXPANDIDAS
            Vector3[] pircaPositions = {
                // Esquinas principales
                new Vector3(32f, 20f, 0f), new Vector3(48f, 20f, 0f),
                new Vector3(32f, 8f, 0f),  new Vector3(48f, 8f, 0f),
                // Pircas adicionales en zona central
                new Vector3(38f, 14f, 0f), new Vector3(42f, 14f, 0f),
                new Vector3(35f, 18f, 0f), new Vector3(45f, 18f, 0f),
                new Vector3(35f, 10f, 0f), new Vector3(45f, 10f, 0f),
                // Pircas en eje N-S
                new Vector3(40f, 22f, 0f), new Vector3(40f, 6f, 0f),
                new Vector3(41f, 22f, 0f), new Vector3(41f, 6f, 0f),
            };
            foreach (Vector3 pos in pircaPositions)
            {
                if (pirca != null)
                {
                    GameObject p = new GameObject("Pirca_Elqui");
                    p.transform.parent = plazaRoot;
                    p.transform.position = CityToWorld(pos);
                    p.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                    sr.sprite = pirca;
                    sr.sortingOrder = 4;
                    BoxCollider2D bc = p.AddComponent<BoxCollider2D>();
                    bc.size = new Vector2(2f, 0.6f);
                }
            }

            // Detalles adicionales: macetas decorativas en esquinas de la zona central
            Sprite maceta = LoadSprite("Decorations/decor_planter_bougainvillea");
            if (maceta != null)
            {
                Vector3[] macetaPositions = {
                    new Vector3(34f, 18f, 0f), new Vector3(46f, 18f, 0f),
                    new Vector3(34f, 10f, 0f), new Vector3(46f, 10f, 0f),
                };
                foreach (Vector3 pos in macetaPositions)
                {
                    GameObject m = new GameObject("Maceta_Bougainvillea_Plaza");
                    m.transform.parent = plazaRoot;
                    m.transform.position = CityToWorld(pos);
                    m.transform.localScale = Vector3.one * EffectiveGridUnit * 0.8f;
                    SpriteRenderer sr = m.AddComponent<SpriteRenderer>();
                    sr.sprite = maceta;
                    sr.sortingOrder = 5;
                    CircleCollider2D col = m.AddComponent<CircleCollider2D>();
                    col.radius = 0.5f;
                }
            }
        }

        #endregion

        #region 3. Landmarks, Churches, Municipalidad and Stores

        private void BuildLandmarksAndFacades()
        {
            // 1. Torre Bauer (West-Northwest corner: San Martín & Gabriela Mistral - San Martín 275 corner)
            Sprite bauer = torreBauerOverride != null ? torreBauerOverride : LoadSprite("Decorations/decor_torre_bauer");
            if (bauer != null)
            {
                GameObject go = new GameObject("Landmark_Torre_Bauer");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(16.5f, 30.5f, 0f)); // World: (18.5, 30.5, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = bauer;
                sr.sortingOrder = 14;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(2.5f, 0.8f);
                col.offset = new Vector2(0f, -1.5f);
            }

            // 2. Iglesia Inmaculada Concepción (North side corner, Gabriela Mistral #337 esq. San Martín)
            Sprite iglesia = LoadSprite("Exterior/facade_iglesia_inmaculada_vicuna");
            if (iglesia != null)
            {
                GameObject go = new GameObject("Landmark_Iglesia_Inmaculada_Concepcion");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(26f, 37f, 0f)); // World: (28.0, 37.0, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = iglesia;
                sr.sortingOrder = 15;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.7f, 0.9f);
                col.offset = new Vector2(0f, -1.8f);
            }

            // 3. Pueblito de los Artesanos (Contiguous to church/museum on North side, Gabriela Mistral #365)
            Sprite pueblito = LoadSprite("Exterior/facade_pueblito_artesanos_vicuna");
            if (pueblito != null)
            {
                GameObject go = new GameObject("Landmark_Pueblito_de_los_Artesanos");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(44f, 37f, 0f)); // World: (46.0, 37.0, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = pueblito;
                sr.sortingOrder = 13;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.7f, 0.85f);
                col.offset = new Vector2(0f, -1.2f);
            }

            // 4. Municipalidad de Vicuña (West side on Calle San Martín 275, adjacent to Torre Bauer)
            Sprite mun = LoadSprite("Decorations/facade_municipalidad_vicuna");
            if (mun != null)
            {
                GameObject go = new GameObject("Landmark_Municipalidad_Vicuna");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(15.5f, 25f, 0f)); // World: (17.5, 25.0, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = mun;
                sr.sortingOrder = 12;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.2f, 0.85f);
                col.offset = new Vector2(0f, -1.2f);
            }

            // 5. Casa de la Cultura y Biblioteca (South side on Calle Chacabuco #334)
            Sprite cultura = LoadSprite("Exterior/facade_casa_cultura_vicuna");
            if (cultura != null)
            {
                GameObject go = new GameObject("Landmark_Casa_de_la_Cultura");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(38f, -7.5f, 0f)); // World: (40.0, -7.5, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = cultura;
                sr.sortingOrder = 12;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.7f, 0.85f);
                col.offset = new Vector2(0f, -1.2f);
            }

            // 6. Neighboring Local Stores on San Martín (The Restaurant District)
            string[] storeSprites = {
                "Exterior/store_carniceria_bruno",
                "Exterior/store_especias_condimentos",
                "Exterior/store_panaderia_tomas",
                "Exterior/store_verduleria_elena",
                "Exterior/store_pescaderia_lucas",
                "Exterior/store_queseria_sofia",
                "Exterior/store_bazar_amelia"
            };

            float startY = 11f;
            for (int i = 0; i < storeSprites.Length; i++)
            {
                Sprite s = LoadSprite(storeSprites[i]);
                if (s != null)
                {
                    GameObject store = new GameObject($"Store_{s.name}");
                    store.transform.parent = buildingsRoot;
                    store.transform.position = CityToWorld(new Vector3(15.5f, startY - (i * 2.2f), 0f)); // World: (17.5, Y)
                    store.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = store.AddComponent<SpriteRenderer>();
                    sr.sprite = s;
                    sr.sortingOrder = 10;

                    BoxCollider2D col = store.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(2.9f, 0.75f);
                    col.offset = new Vector2(0f, -0.6f);
                }
            }

            // 7. Hotel Terral & Spa (San Martín 387, south of Teatro Municipal)
            Sprite hotel = LoadSprite("Exterior/facade_hotel_viento_vicuna");
            if (hotel != null)
            {
                GameObject go = new GameObject("Hotel_Terral_and_Spa");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(15f, 15f, 0f)); // World: (17.0, 15.0, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = hotel;
                sr.sortingOrder = 12;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.7f, 0.95f);
                col.offset = new Vector2(0f, -1.5f);
            }

            // 8. Heritage Residential Casonas along East (Arturo Prat) and South
            Sprite casona = LoadSprite("Exterior/facade_casona_colonial_vicuna");
            Sprite casonaBlanca = LoadSprite("Exterior/facade_casona_colonial_blanca");
            if (casona != null || casonaBlanca != null)
            {
                Vector3[] casonaPositions = {
                    new Vector3(54f, 37f, 0f),   // Casona Norte 1 (World: 56, 37)
                    new Vector3(61.5f, 24f, 0f), // Casona Este 2 (World: 63.5, 24)
                    new Vector3(61.5f, 14f, 0f), // Casona Este 3 (World: 63.5, 14)
                    new Vector3(61.5f, 4f, 0f),  // Casona Este 4 (World: 63.5, 4)
                    new Vector3(48f, -7.5f, 0f), // Casona Sur 5 (World: 50, -7.5)
                    new Vector3(28f, -7.5f, 0f)  // Casona Sur 6 (World: 30, -7.5)
                };
                for (int i = 0; i < casonaPositions.Length; i++)
                {
                    GameObject c = new GameObject($"Casona_Colonial_{i + 1}");
                    c.transform.parent = buildingsRoot;
                    c.transform.position = CityToWorld(casonaPositions[i]);
                    c.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = c.AddComponent<SpriteRenderer>();
                    sr.sprite = (i % 2 == 1 && casonaBlanca != null) ? casonaBlanca : (casona != null ? casona : casonaBlanca);
                    sr.sortingOrder = 11;
                    BoxCollider2D col = c.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(4.7f, 0.85f);
                    col.offset = new Vector2(0f, -1.2f);
                }
            }

            // 9. Teatro Municipal de Vicuña (San Martín 275, adjacent to Municipalidad)
            if (teatroMunicipalOverride != null)
            {
                GameObject go = new GameObject("Landmark_Teatro_Municipal");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(15.5f, 20f, 0f)); // World: (17.5, 20.0, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = teatroMunicipalOverride;
                sr.sortingOrder = 13;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.2f, 0.85f);
                col.offset = new Vector2(0f, -1.2f);
            }

            // 10. Museo de Arte Sacro de Vicuña (Gabriela Mistral, contiguous to church to the East)
            if (museoArteSacroOverride != null)
            {
                GameObject go = new GameObject("Landmark_Museo_Arte_Sacro");
                go.transform.parent = buildingsRoot;
                go.transform.position = CityToWorld(new Vector3(34f, 37f, 0f)); // World: (36.0, 37.0, 0)
                go.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = museoArteSacroOverride;
                sr.sortingOrder = 13;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4.2f, 0.85f);
                col.offset = new Vector2(0f, -1.2f);
            }

            // 11. Comercio y Servicios de Calle Gabriela Mistral (Heladería La Bilbaína, Café Zamora)
            Sprite comercioRight = LoadSprite("Exterior/facade_cafe_vicuna");
            if (comercioRight != null)
            {
                GameObject bilbaina = new GameObject("Store_Heladeria_La_Bilbaina");
                bilbaina.transform.parent = buildingsRoot;
                bilbaina.transform.position = CityToWorld(new Vector3(54f, 37f, 0f)); // World: (56.0, 37.0, 0)
                bilbaina.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer srB = bilbaina.AddComponent<SpriteRenderer>();
                srB.sprite = comercioRight;
                srB.sortingOrder = 12;
                BoxCollider2D colB = bilbaina.AddComponent<BoxCollider2D>();
                colB.size = new Vector2(3.8f, 0.85f);
                colB.offset = new Vector2(0f, -1.2f);

                // 12. Comercio y Servicios de Calle Chacabuco (Farmacia Cruz Verde, Banco Patito)
                GameObject cruzVerde = new GameObject("Store_Farmacia_Cruz_Verde");
                cruzVerde.transform.parent = buildingsRoot;
                cruzVerde.transform.position = CityToWorld(new Vector3(20f, -7.5f, 0f)); // World: (22.0, -7.5, 0)
                cruzVerde.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer srC = cruzVerde.AddComponent<SpriteRenderer>();
                srC.sprite = comercioRight;
                srC.sortingOrder = 12;
                BoxCollider2D colC = cruzVerde.AddComponent<BoxCollider2D>();
                colC.size = new Vector2(3.8f, 0.85f);
                colC.offset = new Vector2(0f, -1.2f);
            }
        }

        #endregion

        #region 4. Botanical Landscape (Pepper Trees, Palms & Bougainvilleas)

        private void BuildBotanicalLandscape()
        {
            Sprite pimiento = LoadSprite("Decorations/decor_arbol_pimiento");
            Sprite palmera = LoadSprite("Decorations/decor_palmera_patrimonial_vicuna");
            Sprite planter = LoadSprite("Decorations/decor_planter_bougainvillea");

            // Weeping Pepper Trees (Schinus molle) inside the Plaza
            Vector3[] treePositions = {
                new Vector3(31f, 22f, 0f), new Vector3(49f, 22f, 0f),
                new Vector3(31f, 6f, 0f),  new Vector3(49f, 6f, 0f),
                new Vector3(36f, 14f, 0f), new Vector3(44f, 14f, 0f)
            };
            foreach (Vector3 pos in treePositions)
            {
                if (pimiento != null)
                {
                    GameObject tree = new GameObject("Arbol_Pimiento_Elqui");
                    tree.transform.parent = vegetationRoot;
                    tree.transform.position = CityToWorld(pos);
                    tree.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = tree.AddComponent<SpriteRenderer>();
                    sr.sprite = pimiento;
                    sr.sortingOrder = 13;

                    CircleCollider2D col = tree.AddComponent<CircleCollider2D>();
                    col.radius = 0.4f;
                    col.offset = new Vector2(0f, -1.8f);
                }
            }

            // Towering Elqui Palms at the 4 corners of the plaza
            Vector3[] palmPositions = {
                new Vector3(28f, 25f, 0f), new Vector3(52f, 25f, 0f),
                new Vector3(28f, 3f, 0f),  new Vector3(52f, 3f, 0f)
            };
            foreach (Vector3 pos in palmPositions)
            {
                if (palmera != null)
                {
                    GameObject palm = new GameObject("Palmera_Patrimonial_Vicuna");
                    palm.transform.parent = vegetationRoot;
                    palm.transform.position = CityToWorld(pos);
                    palm.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = palm.AddComponent<SpriteRenderer>();
                    sr.sprite = palmera;
                    sr.sortingOrder = 14;

                    CircleCollider2D col = palm.AddComponent<CircleCollider2D>();
                    col.radius = 0.45f;
                    col.offset = new Vector2(0f, -2.6f);
                }
            }

            // Fuchsia Bougainvilleas in clay planters along walkways - EXPANDIDOS
            Vector3[] planterPositions = {
                // Plaza
                new Vector3(34f, 25f, 0f), new Vector3(46f, 25f, 0f),
                new Vector3(34f, 3f, 0f),  new Vector3(46f, 3f, 0f),
                new Vector3(26f, 14f, 0f), new Vector3(54f, 14f, 0f),
                new Vector3(30f, 18f, 0f), new Vector3(50f, 18f, 0f),
                new Vector3(30f, 10f, 0f), new Vector3(50f, 10f, 0f),
                // Calles perimetrales
                new Vector3(24.5f, 26f, 0f), new Vector3(24.5f, 18f, 0f), new Vector3(24.5f, 10f, 0f),
                new Vector3(55.5f, 26f, 0f), new Vector3(55.5f, 18f, 0f), new Vector3(55.5f, 10f, 0f),
                new Vector3(30f, 29.5f, 0f), new Vector3(50f, 29.5f, 0f),
                new Vector3(30f, 0.5f, 0f), new Vector3(50f, 0.5f, 0f),
            };
            foreach (Vector3 pos in planterPositions)
            {
                if (planter != null)
                {
                    GameObject pl = new GameObject("Planter_Bougainvillea");
                    pl.transform.parent = vegetationRoot;
                    pl.transform.position = CityToWorld(pos);
                    pl.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = pl.AddComponent<SpriteRenderer>();
                    sr.sprite = planter;
                    sr.sortingOrder = 5;
                    CircleCollider2D col = pl.AddComponent<CircleCollider2D>();
                    col.radius = 0.5f;
                }
            }

            // Árboles adicionales en calles perimetrales - NUEVOS
            Sprite arbolCalle = LoadSprite("Decorations/decor_arbol_pimiento");
            if (arbolCalle != null)
            {
                Vector3[] treeStreetPositions = {
                    // Calle San Martín
                    new Vector3(23f, 28f, 0f), new Vector3(23f, 20f, 0f), new Vector3(23f, 12f, 0f), new Vector3(23f, 4f, 0f),
                    // Calle Arturo Prat
                    new Vector3(57f, 28f, 0f), new Vector3(57f, 20f, 0f), new Vector3(57f, 12f, 0f), new Vector3(57f, 4f, 0f),
                    // Calle Gabriela Mistral
                    new Vector3(34f, 31f, 0f), new Vector3(46f, 31f, 0f),
                    // Calle Chacabuco
                    new Vector3(34f, -1f, 0f), new Vector3(46f, -1f, 0f),
                };
                foreach (Vector3 pos in treeStreetPositions)
                {
                    GameObject tree = new GameObject("Arbol_Calle_Elqui");
                    tree.transform.parent = vegetationRoot;
                    tree.transform.position = CityToWorld(pos);
                    tree.transform.localScale = Vector3.one * EffectiveGridUnit * 0.9f;
                    SpriteRenderer sr = tree.AddComponent<SpriteRenderer>();
                    sr.sprite = arbolCalle;
                    sr.sortingOrder = 12;
                    CircleCollider2D col = tree.AddComponent<CircleCollider2D>();
                    col.radius = 0.35f;
                    col.offset = new Vector2(0f, -1.5f);
                }
            }
        }

        #endregion

        #region 5. Street Furniture, Lamps, Benches, Bollards & Signs

        private void BuildStreetFurniture()
        {
            Sprite lamp = LoadSprite("Decorations/street_lamp_vicuna");
            Sprite bench = LoadSprite("Decorations/decor_banca_vicuna");
            Sprite sign = LoadSprite("Decorations/street_sign_vicuna");
            Sprite bollards = LoadSprite("Decorations/street_bollards_vicuna");
            Sprite trashBin = LoadSprite("Decorations/city_trash_bin");

            // Postes de luz en bordes de vereda (cada ~12 unidades, alternando lados)
            Vector3[] lampPositions = {
                // Calle San Martin (borde de vereda, alternando lados)
                new Vector3(25.5f, -14f, 0f), new Vector3(19f, -2f, 0f), new Vector3(25.5f, 10f, 0f), new Vector3(19f, 22f, 0f), new Vector3(25.5f, 34f, 0f),
                // Calle Arturo Prat
                new Vector3(55.5f, -14f, 0f), new Vector3(61.5f, -2f, 0f), new Vector3(55.5f, 10f, 0f), new Vector3(61.5f, 22f, 0f), new Vector3(55.5f, 34f, 0f),
                // Calle Gabriela Mistral
                new Vector3(30f, 29.5f, 0f), new Vector3(42f, 35.5f, 0f), new Vector3(54f, 29.5f, 0f), new Vector3(66f, 35.5f, 0f),
                // Calle Chacabuco
                new Vector3(30f, 0.5f, 0f), new Vector3(42f, -5.5f, 0f), new Vector3(54f, 0.5f, 0f), new Vector3(66f, -5.5f, 0f),
                // Calle Infante
                new Vector3(30f, -15f, 0f), new Vector3(42f, -21f, 0f), new Vector3(54f, -15f, 0f), new Vector3(66f, -21f, 0f),
            };
            var placedLamps = new HashSet<Vector2>();
            foreach (Vector3 pos in lampPositions)
            {
                if (lamp == null) continue;
                Vector2 key = new Vector2(Mathf.Round(pos.x * 2f), Mathf.Round(pos.y * 2f));
                if (!placedLamps.Add(key)) continue;
                if (IsNearStreetLampDoorOrCorner(pos)) continue;

                GameObject l = new GameObject("StreetLamp_Vicuna");
                l.transform.parent = streetFurnitureRoot;
                l.transform.position = CityToWorld(pos);
                l.transform.localScale = Vector3.one * EffectiveGridUnit;
                SpriteRenderer sr = l.AddComponent<SpriteRenderer>();
                sr.sprite = lamp;
                sr.sortingOrder = 9;

                CircleCollider2D col = l.AddComponent<CircleCollider2D>();
                col.radius = 0.35f;
                col.offset = new Vector2(0f, -1.2f);

                StreetLampController lampCtrl = l.AddComponent<StreetLampController>();
                lampCtrl.lampOff = lamp;
                lampCtrl.lampLit = LoadSprite("Decorations/street_lamp_vicuna_lit");
                lampCtrl.EnsureNightGlow();
                lampCtrl.EnsureGroundPuddle();
                lampCtrl.UpdateLampLighting();
            }

            // Colonial benches - EXPANDIDAS: más bancas en plaza, calles y Manzana Sur
            Vector3[] benchPositions = {
                // Plaza central
                new Vector3(35f, 18f, 0f), new Vector3(45f, 18f, 0f),
                new Vector3(35f, 10f, 0f), new Vector3(45f, 10f, 0f),
                new Vector3(29f, 14f, 0f), new Vector3(51f, 14f, 0f),
                new Vector3(36f, 22f, 0f), new Vector3(44f, 22f, 0f),
                new Vector3(36f, 6f, 0f), new Vector3(44f, 6f, 0f),
                // Calles perimetrales
                new Vector3(24.5f, 20f, 0f), new Vector3(24.5f, 8f, 0f),
                new Vector3(55.5f, 20f, 0f), new Vector3(55.5f, 8f, 0f),
                new Vector3(32f, 29.5f, 0f), new Vector3(48f, 29.5f, 0f),
                new Vector3(32f, 0.5f, 0f), new Vector3(48f, 0.5f, 0f),
                // Manzana Sur y Calle Infante
                new Vector3(33f, -7f, 0f), new Vector3(43f, -7f, 0f), new Vector3(53f, -7f, 0f),
                new Vector3(34f, -15f, 0f), new Vector3(46f, -15f, 0f),
            };
            foreach (Vector3 pos in benchPositions)
            {
                if (bench != null)
                {
                    GameObject b = new GameObject("Banca_Colonial_Vicuna");
                    b.transform.parent = streetFurnitureRoot;
                    b.transform.position = CityToWorld(pos);
                    b.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
                    sr.sprite = bench;
                    sr.sortingOrder = 6;
                    BoxCollider2D bc = b.AddComponent<BoxCollider2D>();
                    bc.size = new Vector2(2f, 0.8f);
                }
            }

            // Heritage street signs at main corners - EXPANDIDOS
            Vector3[] signPositions = {
                // Esquinas principales
                new Vector3(24.5f, 29.5f, 0f), // San Martín con Gabriela Mistral
                new Vector3(24.5f, 0.5f, 0f),  // San Martín con Chacabuco
                new Vector3(55.5f, 29.5f, 0f), // Arturo Prat con Gabriela Mistral
                new Vector3(55.5f, 0.5f, 0f),  // Arturo Prat con Chacabuco
                new Vector3(24.5f, -15f, 0f),  // San Martín con Infante
                new Vector3(55.5f, -15f, 0f),  // Arturo Prat con Infante
                // Esquinas intermedias
                new Vector3(38f, 29.5f, 0f), new Vector3(46f, 29.5f, 0f),
                new Vector3(38f, 0.5f, 0f), new Vector3(46f, 0.5f, 0f),
                new Vector3(24.5f, 14.5f, 0f), new Vector3(55.5f, 14.5f, 0f),
            };
            foreach (Vector3 pos in signPositions)
            {
                if (sign != null)
                {
                    GameObject s = new GameObject("StreetSign_Vicuna");
                    s.transform.parent = streetFurnitureRoot;
                    s.transform.position = CityToWorld(pos);
                    s.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
                    sr.sprite = sign;
                    sr.sortingOrder = 7;
                }
            }

            // Protective stone bollards - EXPANDIDOS: más bolardos en todas las calles
            // Calle San Martín
            for (float y = -20f; y <= 36f; y += 4f)
            {
                if (bollards != null)
                {
                    GameObject bol = new GameObject("Bollard_SanMartin");
                    bol.transform.parent = streetFurnitureRoot;
                    bol.transform.position = CityToWorld(new Vector3(24.8f, y, 0f));
                    bol.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = bol.AddComponent<SpriteRenderer>();
                    sr.sprite = bollards;
                    sr.sortingOrder = 5;
                }
            }
            // Calle Arturo Prat
            for (float y = -20f; y <= 36f; y += 4f)
            {
                if (bollards != null)
                {
                    GameObject bol = new GameObject("Bollard_ArturoPrat");
                    bol.transform.parent = streetFurnitureRoot;
                    bol.transform.position = CityToWorld(new Vector3(55.8f, y, 0f));
                    bol.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = bol.AddComponent<SpriteRenderer>();
                    sr.sprite = bollards;
                    sr.sortingOrder = 5;
                }
            }
            // Calle Gabriela Mistral
            for (float x = 22f; x <= 58f; x += 4f)
            {
                if (bollards != null)
                {
                    GameObject bol = new GameObject("Bollard_GabrielaMistral_Norte");
                    bol.transform.parent = streetFurnitureRoot;
                    bol.transform.position = CityToWorld(new Vector3(x, 29.8f, 0f));
                    bol.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = bol.AddComponent<SpriteRenderer>();
                    sr.sprite = bollards;
                    sr.sortingOrder = 5;
                }
            }
            // Calle Chacabuco
            for (float x = 22f; x <= 58f; x += 4f)
            {
                if (bollards != null)
                {
                    GameObject bol = new GameObject("Bollard_Chacabuco_Sur");
                    bol.transform.parent = streetFurnitureRoot;
                    bol.transform.position = CityToWorld(new Vector3(x, -3.8f, 0f));
                    bol.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = bol.AddComponent<SpriteRenderer>();
                    sr.sprite = bollards;
                    sr.sortingOrder = 5;
                }
            }
            // Calle Infante
            for (float x = 22f; x <= 58f; x += 4f)
            {
                if (bollards != null)
                {
                    GameObject bol = new GameObject("Bollard_Infante_Sur");
                    bol.transform.parent = streetFurnitureRoot;
                    bol.transform.position = CityToWorld(new Vector3(x, -15.8f, 0f));
                    bol.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = bol.AddComponent<SpriteRenderer>();
                    sr.sprite = bollards;
                    sr.sortingOrder = 5;
                }
            }

            // Basureros urbanos - NUEVOS
            if (trashBin != null)
            {
                Vector3[] trashPositions = {
                    new Vector3(24.5f, 26f, 0f), new Vector3(24.5f, 10f, 0f),
                    new Vector3(55.5f, 26f, 0f), new Vector3(55.5f, 10f, 0f),
                    new Vector3(38f, 29.5f, 0f), new Vector3(46f, 29.5f, 0f),
                    new Vector3(38f, 0.5f, 0f), new Vector3(46f, 0.5f, 0f),
                    new Vector3(34f, 22f, 0f), new Vector3(46f, 22f, 0f),
                    new Vector3(34f, 6f, 0f), new Vector3(46f, 6f, 0f),
                };
                foreach (Vector3 pos in trashPositions)
                {
                    GameObject t = new GameObject("City_TrashBin");
                    t.transform.parent = streetFurnitureRoot;
                    t.transform.position = CityToWorld(pos);
                    t.transform.localScale = Vector3.one * EffectiveGridUnit;
                    SpriteRenderer sr = t.AddComponent<SpriteRenderer>();
                    sr.sprite = trashBin;
                    sr.sortingOrder = 6;
                    BoxCollider2D col = t.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(0.8f, 1f);
                }
            }
        }

        #endregion

        #region 6. Pedestrians & Citizen Life

        private static bool IsNearStreetLampDoorOrCorner(Vector3 pos)
        {
            Vector2 p = new Vector2(pos.x, pos.y);
            Vector2[] doors =
            {
                new Vector2(68.5f, -13f), new Vector2(81.5f, -13f), new Vector2(97f, -13f),
                new Vector2(102f, -13f), new Vector2(107f, -13f), new Vector2(18.5f, 11f),
                new Vector2(18.5f, 19f), new Vector2(31.5f, -13f), new Vector2(41f, -13f),
                new Vector2(48.5f, -13f), new Vector2(63f, -13f), new Vector2(75f, -5.5f),
                new Vector2(18.5f, 48.5f), new Vector2(56f, -5.6f)
            };
            for (int i = 0; i < doors.Length; i++)
            {
                if (Vector2.Distance(p, doors[i]) < 3.2f) return true;
            }

            float[] xs = { 22.5f, 56f, 89.5f };
            float[] ys = { -1.5f, 55.5f, 27f };
            for (int ix = 0; ix < xs.Length; ix++)
            {
                for (int iy = 0; iy < ys.Length; iy++)
                {
                    if (Mathf.Abs(p.x - xs[ix]) < 4.5f && Mathf.Abs(p.y - ys[iy]) < 4.5f)
                        return true;
                }
            }
            return false;
        }

        private void SetupPedestrianLife()
        {
            VicunaPedestrianSpawner spawner = pedestriansRoot.GetComponent<VicunaPedestrianSpawner>();
            if (spawner == null)
            {
                spawner = pedestriansRoot.gameObject.AddComponent<VicunaPedestrianSpawner>();
            }

            spawner.maxActivePedestrians = plazaOnly ? 6 : 10;
            // En modo plaza el elenco es pequeño; un intervalo de 2 s repone con
            // naturalidad a quienes terminan su recorrido hacia el restaurante.
            spawner.spawnInterval = plazaOnly ? 2f : 4f;
            spawner.walkSpeed = 1.5f * EffectiveGridUnit;
            spawner.enabled = true;

            if (plazaOnly)
            {
                // Modo Plaza Only: solo rutas alrededor de la plaza y hacia la entrada del restaurante
                spawner.sidewalkWaypointsWest.Clear();
                spawner.sidewalkWaypointsWest.Add(CityToWorld(new Vector3(30f, 18f, 0f)));  // Lado oeste de la plaza
                spawner.sidewalkWaypointsWest.Add(CityToWorld(new Vector3(30f, 10f, 0f)));  // Hacia entrada restaurante
                spawner.sidewalkWaypointsWest.Add(CityToWorld(new Vector3(30f, 4f, 0f)));   // Entrada restaurante

                spawner.sidewalkWaypointsNorth.Clear();
                spawner.sidewalkWaypointsNorth.Add(CityToWorld(new Vector3(40f, 22f, 0f))); // Norte plaza
                spawner.sidewalkWaypointsNorth.Add(CityToWorld(new Vector3(50f, 22f, 0f))); // Noreste plaza
                spawner.sidewalkWaypointsNorth.Add(CityToWorld(new Vector3(54f, 16f, 0f))); // Hacia restaurante

                // Las rutas de plaza también son coordenadas de referencia y
                // deben transformarse al mundo; de lo contrario los peatones
                // nacen lejos de la plaza y pueden quedar atascados.
                spawner.plazaWaypoints.Clear();
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(30f, 18f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(30f, 10f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(30f, 4f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(54f, 6f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(50f, 18f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(46f, 22f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(40f, 22f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(34f, 18f, 0f)));
                spawner.plazaWaypoints.Add(CityToWorld(new Vector3(30f, 18f, 0f)));

                spawner.plazaToRestaurantPath.Clear();
                spawner.plazaToRestaurantPath.Add(CityToWorld(new Vector3(40f, 22f, 0f)));
                spawner.plazaToRestaurantPath.Add(CityToWorld(new Vector3(40f, 16f, 0f)));
                spawner.plazaToRestaurantPath.Add(CityToWorld(new Vector3(40f, 10f, 0f)));
                spawner.plazaToRestaurantPath.Add(CityToWorld(new Vector3(40f, 4f, 0f)));
                spawner.plazaToRestaurantPath.Add(CityToWorld(new Vector3(40f, 0f, 0f)));

                // Agregar puntos de parada en bancos de la plaza
                spawner.plazaBenchSpots.Clear();
                spawner.plazaBenchSpots.Add(CityToWorld(new Vector3(36f, 18f, 0f)));
                spawner.plazaBenchSpots.Add(CityToWorld(new Vector3(44f, 18f, 0f)));
                spawner.plazaBenchSpots.Add(CityToWorld(new Vector3(40f, 10f, 0f)));
            }
            else
            {
                // Rutas completas de la ciudad
                spawner.sidewalkWaypointsWest.Clear();
                spawner.sidewalkWaypointsWest.Add(CityToWorld(new Vector3(24.5f, 32f, 0f)));
                spawner.sidewalkWaypointsWest.Add(CityToWorld(new Vector3(24.5f, 20f, 0f)));
                spawner.sidewalkWaypointsWest.Add(CityToWorld(new Vector3(24.5f, 10f, 0f)));
                spawner.sidewalkWaypointsWest.Add(CityToWorld(new Vector3(24.5f, -2f, 0f)));

                spawner.sidewalkWaypointsNorth.Clear();
                spawner.sidewalkWaypointsNorth.Add(CityToWorld(new Vector3(20f, 29.5f, 0f)));
                spawner.sidewalkWaypointsNorth.Add(CityToWorld(new Vector3(34f, 29.5f, 0f)));
                spawner.sidewalkWaypointsNorth.Add(CityToWorld(new Vector3(46f, 29.5f, 0f)));
                spawner.sidewalkWaypointsNorth.Add(CityToWorld(new Vector3(58f, 29.5f, 0f)));
            }
        }

        #endregion

        #region Helper Utilities

        private float EffectiveGridUnit => Mathf.Max(0.01f, gridUnit);

        private Vector2 LayoutScale => new Vector2(
            Mathf.Max(1, plazaSize.x) / 28f, Mathf.Max(1, plazaSize.y) / 28f);

        // The authored layout's actual plaza bounds are x=26..54, y=0..28.
        // All positions, roads, and routes share this reference instead of separate offsets.
        private Vector3 CityToWorld(Vector3 referencePosition)
        {
            Vector2 scale = LayoutScale;
            return transform.TransformPoint(new Vector3(
                (plazaCenterGrid.x + (referencePosition.x - 40f) * scale.x) * EffectiveGridUnit,
                (plazaCenterGrid.y + (referencePosition.y - 14f) * scale.y) * EffectiveGridUnit,
                referencePosition.z));
        }

        private void PreserveRestaurantEntrance()
        {
            // Proteger estrictamente todo el recinto del restaurante de cualquier prop o tile de la ciudad
            Transform[] propRoots = { streetsRoot, plazaRoot, buildingsRoot, vegetationRoot, streetFurnitureRoot, pedestriansRoot };
            foreach (Transform root in propRoots)
            {
                if (root == null) continue;
                for (int i = root.childCount - 1; i >= 0; i--)
                {
                    Transform child = root.GetChild(i);
                    Vector3 pos = child.position;
                    // Recinto interior del restaurante: X en [-16, 8.5], Y en [-14, 6.5]
                    // El corredor este (X > 8.5) pertenece a la plaza del mercado de expansión
                    if (pos.x >= -16f && pos.x <= 8.5f && pos.y >= -14f && pos.y <= 6.5f)
                    {
                        child.gameObject.SetActive(false);
                        if (Application.isPlaying)
                        {
                            child.SetParent(null, true);
                            Destroy(child.gameObject);
                        }
                        else DestroyImmediate(child.gameObject);
                    }
                }
            }
        }

        private void CreateTile(string tileName, Sprite sprite, Vector3 pos, float width, float height, int sortingOrder, Transform parent, float rotationZ = 0f)
        {
            if (sprite == null) return;
            Vector2 naturalSize = sprite.bounds.size;
            if (naturalSize.x <= 0f || naturalSize.y <= 0f) return;
            float totalWidth = width * LayoutScale.x;
            float totalHeight = height * LayoutScale.y;
            Vector3 center = CityToWorld(pos);
            // Imported floor sprites use Tight meshes. Repeat ordinary renderers instead
            // of SpriteDrawMode.Tiled, which requires Full Rect import settings.
            // Full-size pieces keep the existing texture density; edge pieces fit exactly.
            int columns = Mathf.CeilToInt(totalWidth / naturalSize.x);
            int rows = Mathf.CeilToInt(totalHeight / naturalSize.y);
            for (int x = 0; x < columns; x++)
            {
                float pieceWidth = Mathf.Min(naturalSize.x, totalWidth - x * naturalSize.x);
                for (int y = 0; y < rows; y++)
                {
                    float pieceHeight = Mathf.Min(naturalSize.y, totalHeight - y * naturalSize.y);
                    GameObject go = new GameObject(tileName);
                    go.transform.SetParent(parent, false);
                    go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
                    go.transform.localScale = new Vector3(pieceWidth / naturalSize.x,
                        pieceHeight / naturalSize.y, 1f) * EffectiveGridUnit;
                    Vector3 offset = new Vector3(-totalWidth * 0.5f + x * naturalSize.x + pieceWidth * 0.5f,
                        -totalHeight * 0.5f + y * naturalSize.y + pieceHeight * 0.5f, 0f) * EffectiveGridUnit;
                    go.transform.position = center + transform.TransformVector(offset);
                    // Compensate the imported pivot so all pieces meet at their edges.
                    go.transform.position -= go.transform.TransformVector(sprite.bounds.center);
                    SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                    sr.sprite = sprite;
                    sr.sortingOrder = sortingOrder;
                    sr.color = Color.white;
                }
            }
        }

        private Sprite LoadSprite(string resourcePath)
        {
            Sprite s = Resources.Load<Sprite>(resourcePath);
            if (s != null) return s;

            // Fallback: search with Art path
            s = Resources.Load<Sprite>($"Art/{resourcePath}");
            if (s != null) return s;

            missingSprites.Add(resourcePath);
            return null;
        }

        #endregion
    }
}
