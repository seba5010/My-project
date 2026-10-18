using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Master World Manager for the complete reconstruction of the City of Vicuña
    /// Orchestrates Plaza Gabriela Mistral, the 4 perimeter streets, colonial facades,
    /// pepper trees, street lamps, local suppliers, and pedestrian life.
    /// </summary>
    [ExecuteInEditMode]
    public class VicunaCityWorldManager : MonoBehaviour
    {
        public static VicunaCityWorldManager Instance { get; private set; }

        [Header("City Configuration")]
        public bool buildOnStart = true;
        public Vector2Int plazaCenterGrid = new Vector2Int(42, 14);
        public Vector2Int plazaSize = new Vector2Int(28, 28);
        public float gridUnit = 1f;

        [Header("Hierarchy Roots")]
        public Transform streetsRoot;
        public Transform plazaRoot;
        public Transform buildingsRoot;
        public Transform vegetationRoot;
        public Transform streetFurnitureRoot;
        public Transform pedestriansRoot;

        [Header("Lighting & Atmosphere")]
        public Color warmNightColonialColor = new Color(1f, 0.95f, 0.78f, 1f);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this && Application.isPlaying) Destroy(gameObject);

            if (Application.isPlaying && buildOnStart)
            {
                BuildOrRebuildCity(false);
            }
        }

        /// <summary>
        /// Fully reconstructs the entire city of Vicuña according to the 2026 unified documentation
        /// </summary>
        public void BuildOrRebuildCity(bool clearPrevious = true)
        {
            if (clearPrevious)
            {
                ClearCity();
            }

            EnsureRoots();

            // 1. Reconstruct Streets and Sidewalks (The 4 Perimeter Avenues)
            BuildPerimeterStreets();

            // 2. Reconstruct Plaza Gabriela Mistral (Heart of the city)
            BuildCentralPlaza();

            // 3. Reconstruct Landmarks, Churches, Municipalidad, and Heritage Facades
            BuildLandmarksAndFacades();

            // 4. Reconstruct Botanical Landscape (Schinus molle weeping trees, palms, bougainvilleas)
            BuildBotanicalLandscape();

            // 5. Reconstruct Street Furniture, Lamps, Benches, Bollards & Signs
            BuildStreetFurniture();

            // 6. Setup Citizens & Pedestrian Life System
            SetupPedestrianLife();

            Debug.Log("<color=#27AE60><b>[VicunaCityWorldManager]</b></color> ¡Ciudad de Vicuña y Plaza Gabriela Mistral reconstruidas con éxito con calidad patrimonial!");
        }

        public void ClearCity()
        {
            Transform[] roots = { streetsRoot, plazaRoot, buildingsRoot, vegetationRoot, streetFurnitureRoot, pedestriansRoot };
            foreach (Transform r in roots)
            {
                if (r != null)
                {
                    while (r.childCount > 0)
                    {
                        Transform child = r.GetChild(0);
                        if (Application.isPlaying) Destroy(child.gameObject);
                        else DestroyImmediate(child.gameObject);
                    }
                }
            }
        }

        private void EnsureRoots()
        {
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
                go.transform.parent = transform;
                go.transform.localPosition = Vector3.zero;
                t = go.transform;
            }
            return t;
        }

        #region 1. Streets and Sidewalks

        private void BuildPerimeterStreets()
        {
            Sprite cobblestone = LoadSprite("Floor/road_cobblestone_elqui");
            Sprite asphalt = LoadSprite("Floor/road_asphalt_vicuna");
            Sprite vereda = LoadSprite("Floor/floor_vereda_vicuna");
            Sprite crosswalk = LoadSprite("Floor/road_crosswalk_vicuna");

            // Calle San Martín (West: X: 20 to 26, Y: -6 to 36)
            for (int y = -6; y <= 36; y += 2)
            {
                CreateTile("SanMartin_Road", cobblestone, new Vector3(22f, y, 0f), 4f, 2f, -6, streetsRoot);
                CreateTile("SanMartin_Sidewalk_West", vereda, new Vector3(19f, y, 0f), 2f, 2f, -5, streetsRoot);
                CreateTile("SanMartin_Sidewalk_East", vereda, new Vector3(25f, y, 0f), 2f, 2f, -5, streetsRoot);
            }

            // Calle Gabriela Mistral (North: X: 20 to 64, Y: 28 to 34)
            for (int x = 20; x <= 64; x += 2)
            {
                CreateTile("GabrielaMistral_Road", cobblestone, new Vector3(x, 31f, 0f), 2f, 4f, -6, streetsRoot);
                CreateTile("GabrielaMistral_Sidewalk_North", vereda, new Vector3(x, 34f, 0f), 2f, 2f, -5, streetsRoot);
                CreateTile("GabrielaMistral_Sidewalk_South", vereda, new Vector3(x, 28f, 0f), 2f, 2f, -5, streetsRoot);
            }

            // Calle Chacabuco (South: X: 20 to 64, Y: -6 to 0)
            for (int x = 20; x <= 64; x += 2)
            {
                CreateTile("Chacabuco_Road", asphalt, new Vector3(x, -3f, 0f), 2f, 4f, -6, streetsRoot);
                CreateTile("Chacabuco_Sidewalk_South", vereda, new Vector3(x, -6f, 0f), 2f, 2f, -5, streetsRoot);
                CreateTile("Chacabuco_Sidewalk_North", vereda, new Vector3(x, 0f, 0f), 2f, 2f, -5, streetsRoot);
            }

            // Calle Arturo Prat (East: X: 56 to 62, Y: -6 to 36)
            for (int y = -6; y <= 36; y += 2)
            {
                CreateTile("ArturoPrat_Road", cobblestone, new Vector3(58f, y, 0f), 4f, 2f, -6, streetsRoot);
                CreateTile("ArturoPrat_Sidewalk_West", vereda, new Vector3(55f, y, 0f), 2f, 2f, -5, streetsRoot);
                CreateTile("ArturoPrat_Sidewalk_East", vereda, new Vector3(61f, y, 0f), 2f, 2f, -5, streetsRoot);
            }

            // Crosswalks at 4 intersections
            CreateCrosswalk(new Vector3(22f, 27f, 0f), 0f);
            CreateCrosswalk(new Vector3(22f, 1f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, 27f, 0f), 0f);
            CreateCrosswalk(new Vector3(58f, 1f, 0f), 0f);
        }

        private void CreateCrosswalk(Vector3 pos, float rotZ)
        {
            Sprite s = LoadSprite("Floor/road_crosswalk_vicuna");
            if (s == null) return;
            GameObject go = new GameObject("Crosswalk");
            go.transform.parent = streetsRoot;
            go.transform.position = pos;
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
            Sprite piletaMistral = LoadSprite("Decorations/decor_pileta_mistral");
            Sprite pirca = LoadSprite("Decorations/decor_pirca_elqui");

            // Plaza Floor paving (X: 27 to 53, Y: 2 to 26)
            for (int x = 27; x <= 53; x += 2)
            {
                for (int y = 2; y <= 26; y += 2)
                {
                    CreateTile("PlazaTile", vereda, new Vector3(x, y, 0f), 2f, 2f, -5, plazaRoot);
                }
            }

            // Central Monument to Gabriela Mistral (Center of the plaza at X: 40, Y: 14)
            Vector3 centerPos = new Vector3(40f, 14f, 0f);
            if (piletaMistral != null)
            {
                GameObject monument = new GameObject("Monument_Gabriela_Mistral");
                monument.transform.parent = plazaRoot;
                monument.transform.position = centerPos;
                SpriteRenderer sr = monument.AddComponent<SpriteRenderer>();
                sr.sprite = piletaMistral;
                sr.sortingOrder = 8;

                CircleCollider2D col = monument.AddComponent<CircleCollider2D>();
                col.radius = 1.4f;
            }

            // Perimeter Pircas (Dry stone walls around garden patches)
            Vector3[] pircaPositions = {
                new Vector3(32f, 20f, 0f), new Vector3(48f, 20f, 0f),
                new Vector3(32f, 8f, 0f),  new Vector3(48f, 8f, 0f)
            };
            foreach (Vector3 pos in pircaPositions)
            {
                if (pirca != null)
                {
                    GameObject p = new GameObject("Pirca_Elqui");
                    p.transform.parent = plazaRoot;
                    p.transform.position = pos;
                    SpriteRenderer sr = p.AddComponent<SpriteRenderer>();
                    sr.sprite = pirca;
                    sr.sortingOrder = 4;
                    BoxCollider2D bc = p.AddComponent<BoxCollider2D>();
                    bc.size = new Vector2(2f, 0.6f);
                }
            }
        }

        #endregion

        #region 3. Landmarks, Churches, Municipalidad and Stores

        private void BuildLandmarksAndFacades()
        {
            // 1. Torre Bauer (West-Northwest corner: San Martín & Gabriela Mistral)
            Sprite bauer = LoadSprite("Decorations/decor_torre_bauer");
            if (bauer != null)
            {
                GameObject go = new GameObject("Landmark_Torre_Bauer");
                go.transform.parent = buildingsRoot;
                go.transform.position = new Vector3(21f, 32f, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = bauer;
                sr.sortingOrder = 14;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(3f, 2.5f);
                col.offset = new Vector2(0f, -1.5f);
            }

            // 2. Iglesia Inmaculada Concepción (North side, facing plaza on Gabriela Mistral)
            Sprite iglesia = LoadSprite("Exterior/facade_iglesia_inmaculada_vicuna");
            if (iglesia != null)
            {
                GameObject go = new GameObject("Landmark_Iglesia_Inmaculada_Concepcion");
                go.transform.parent = buildingsRoot;
                go.transform.position = new Vector3(34f, 38f, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = iglesia;
                sr.sortingOrder = 15;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(5.5f, 3f);
                col.offset = new Vector2(0f, -1.8f);
            }

            // 3. Pueblito de los Artesanos (Contiguous to the church on North side)
            Sprite pueblito = LoadSprite("Exterior/facade_pueblito_artesanos_vicuna");
            if (pueblito != null)
            {
                GameObject go = new GameObject("Landmark_Pueblito_de_los_Artesanos");
                go.transform.parent = buildingsRoot;
                go.transform.position = new Vector3(44f, 37f, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = pueblito;
                sr.sortingOrder = 13;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(5.5f, 2.5f);
                col.offset = new Vector2(0f, -1.2f);
            }

            // 4. Municipalidad de Vicuña (West side on Calle San Martín)
            Sprite mun = LoadSprite("Decorations/facade_municipalidad_vicuna");
            if (mun != null)
            {
                GameObject go = new GameObject("Landmark_Municipalidad_Vicuna");
                go.transform.parent = buildingsRoot;
                go.transform.position = new Vector3(15.5f, 22f, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = mun;
                sr.sortingOrder = 12;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(5f, 2.5f);
                col.offset = new Vector2(0f, -1.2f);
            }

            // 5. Casa de la Cultura y Biblioteca (South side on Calle Chacabuco 334)
            Sprite cultura = LoadSprite("Exterior/facade_casa_cultura_vicuna");
            if (cultura != null)
            {
                GameObject go = new GameObject("Landmark_Casa_de_la_Cultura");
                go.transform.parent = buildingsRoot;
                go.transform.position = new Vector3(38f, -9f, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = cultura;
                sr.sortingOrder = 12;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(5.5f, 2.5f);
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

            float startY = 16f;
            for (int i = 0; i < storeSprites.Length; i++)
            {
                Sprite s = LoadSprite(storeSprites[i]);
                if (s != null)
                {
                    GameObject store = new GameObject($"Store_{s.name}");
                    store.transform.parent = buildingsRoot;
                    store.transform.position = new Vector3(16f, startY - (i * 3.8f), 0f);
                    SpriteRenderer sr = store.AddComponent<SpriteRenderer>();
                    sr.sprite = s;
                    sr.sortingOrder = 10;

                    BoxCollider2D col = store.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(3.5f, 2.2f);
                    col.offset = new Vector2(0f, -0.8f);
                }
            }

            // 7. Hotel Terral & Spa (San Martín 387)
            Sprite hotel = LoadSprite("Exterior/facade_hotel_terral_left");
            if (hotel != null)
            {
                GameObject go = new GameObject("Hotel_Terral_and_Spa");
                go.transform.parent = buildingsRoot;
                go.transform.position = new Vector3(15f, 28f, 0f);
                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = hotel;
                sr.sortingOrder = 12;
                BoxCollider2D col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(5.5f, 3.5f);
                col.offset = new Vector2(0f, -1.5f);
            }

            // 8. Heritage Residential Casonas along East (Arturo Prat) and North
            Sprite casona = LoadSprite("Exterior/facade_casona_colonial_vicuna");
            if (casona != null)
            {
                Vector3[] casonaPositions = {
                    new Vector3(54f, 37f, 0f),
                    new Vector3(64f, 24f, 0f),
                    new Vector3(64f, 14f, 0f),
                    new Vector3(64f, 4f, 0f),
                    new Vector3(48f, -9f, 0f),
                    new Vector3(28f, -9f, 0f)
                };
                for (int i = 0; i < casonaPositions.Length; i++)
                {
                    GameObject c = new GameObject($"Casona_Colonial_{i + 1}");
                    c.transform.parent = buildingsRoot;
                    c.transform.position = casonaPositions[i];
                    SpriteRenderer sr = c.AddComponent<SpriteRenderer>();
                    sr.sprite = casona;
                    sr.sortingOrder = 11;
                    BoxCollider2D col = c.AddComponent<BoxCollider2D>();
                    col.size = new Vector2(5.5f, 2.5f);
                    col.offset = new Vector2(0f, -1.2f);
                }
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
                    tree.transform.position = pos;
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
                    palm.transform.position = pos;
                    SpriteRenderer sr = palm.AddComponent<SpriteRenderer>();
                    sr.sprite = palmera;
                    sr.sortingOrder = 14;

                    CircleCollider2D col = palm.AddComponent<CircleCollider2D>();
                    col.radius = 0.45f;
                    col.offset = new Vector2(0f, -2.6f);
                }
            }

            // Fuchsia Bougainvilleas in clay planters along walkways
            Vector3[] planterPositions = {
                new Vector3(34f, 25f, 0f), new Vector3(46f, 25f, 0f),
                new Vector3(34f, 3f, 0f),  new Vector3(46f, 3f, 0f),
                new Vector3(26f, 14f, 0f), new Vector3(54f, 14f, 0f)
            };
            foreach (Vector3 pos in planterPositions)
            {
                if (planter != null)
                {
                    GameObject pl = new GameObject("Planter_Bougainvillea");
                    pl.transform.parent = vegetationRoot;
                    pl.transform.position = pos;
                    SpriteRenderer sr = pl.AddComponent<SpriteRenderer>();
                    sr.sprite = planter;
                    sr.sortingOrder = 5;
                    CircleCollider2D col = pl.AddComponent<CircleCollider2D>();
                    col.radius = 0.5f;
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

            // Colonial street lamps around the perimeter and plaza center
            Vector3[] lampPositions = {
                new Vector3(24.5f, 28f, 0f), new Vector3(24.5f, 14f, 0f), new Vector3(24.5f, 2f, 0f),
                new Vector3(55.5f, 28f, 0f), new Vector3(55.5f, 14f, 0f), new Vector3(55.5f, 2f, 0f),
                new Vector3(35f, 27f, 0f),   new Vector3(45f, 27f, 0f),
                new Vector3(35f, 1f, 0f),    new Vector3(45f, 1f, 0f)
            };
            foreach (Vector3 pos in lampPositions)
            {
                if (lamp != null)
                {
                    GameObject l = new GameObject("StreetLamp_Vicuna");
                    l.transform.parent = streetFurnitureRoot;
                    l.transform.position = pos;
                    SpriteRenderer sr = l.AddComponent<SpriteRenderer>();
                    sr.sprite = lamp;
                    sr.sortingOrder = 9;

                    CircleCollider2D col = l.AddComponent<CircleCollider2D>();
                    col.radius = 0.35f;
                    col.offset = new Vector2(0f, -1.2f);
                }
            }

            // Colonial benches facing plaza pathways
            Vector3[] benchPositions = {
                new Vector3(35f, 18f, 0f), new Vector3(45f, 18f, 0f),
                new Vector3(35f, 10f, 0f), new Vector3(45f, 10f, 0f),
                new Vector3(29f, 14f, 0f), new Vector3(51f, 14f, 0f)
            };
            foreach (Vector3 pos in benchPositions)
            {
                if (bench != null)
                {
                    GameObject b = new GameObject("Banca_Colonial_Vicuna");
                    b.transform.parent = streetFurnitureRoot;
                    b.transform.position = pos;
                    SpriteRenderer sr = b.AddComponent<SpriteRenderer>();
                    sr.sprite = bench;
                    sr.sortingOrder = 6;
                    BoxCollider2D bc = b.AddComponent<BoxCollider2D>();
                    bc.size = new Vector2(2f, 0.8f);
                }
            }

            // Heritage street signs at main corners
            Vector3[] signPositions = {
                new Vector3(24.5f, 29.5f, 0f), // San Martín con Gabriela Mistral
                new Vector3(24.5f, 0.5f, 0f),  // San Martín con Chacabuco
                new Vector3(55.5f, 29.5f, 0f), // Arturo Prat con Gabriela Mistral
                new Vector3(55.5f, 0.5f, 0f)   // Arturo Prat con Chacabuco
            };
            foreach (Vector3 pos in signPositions)
            {
                if (sign != null)
                {
                    GameObject s = new GameObject("StreetSign_Vicuna");
                    s.transform.parent = streetFurnitureRoot;
                    s.transform.position = pos;
                    SpriteRenderer sr = s.AddComponent<SpriteRenderer>();
                    sr.sprite = sign;
                    sr.sortingOrder = 7;
                }
            }

            // Protective stone bollards separating sidewalk from calzada
            for (float y = 4f; y <= 24f; y += 4f)
            {
                if (bollards != null)
                {
                    GameObject bol = new GameObject("Bollard");
                    bol.transform.parent = streetFurnitureRoot;
                    bol.transform.position = new Vector3(24.8f, y, 0f);
                    SpriteRenderer sr = bol.AddComponent<SpriteRenderer>();
                    sr.sprite = bollards;
                    sr.sortingOrder = 5;
                }
            }
        }

        #endregion

        #region 6. Pedestrians & Citizen Life

        private void SetupPedestrianLife()
        {
            VicunaPedestrianSpawner spawner = pedestriansRoot.GetComponent<VicunaPedestrianSpawner>();
            if (spawner == null)
            {
                spawner = pedestriansRoot.gameObject.AddComponent<VicunaPedestrianSpawner>();
            }

            spawner.maxActivePedestrians = 10;
            spawner.spawnInterval = 4f;
            spawner.walkSpeed = 1.5f;

            // Define sidewalk walking routes
            spawner.sidewalkWaypointsWest.Clear();
            spawner.sidewalkWaypointsWest.Add(new Vector3(24.5f, 32f, 0f));
            spawner.sidewalkWaypointsWest.Add(new Vector3(24.5f, 20f, 0f));
            spawner.sidewalkWaypointsWest.Add(new Vector3(24.5f, 10f, 0f));
            spawner.sidewalkWaypointsWest.Add(new Vector3(24.5f, -2f, 0f));

            spawner.sidewalkWaypointsNorth.Clear();
            spawner.sidewalkWaypointsNorth.Add(new Vector3(20f, 29.5f, 0f));
            spawner.sidewalkWaypointsNorth.Add(new Vector3(34f, 29.5f, 0f));
            spawner.sidewalkWaypointsNorth.Add(new Vector3(46f, 29.5f, 0f));
            spawner.sidewalkWaypointsNorth.Add(new Vector3(58f, 29.5f, 0f));
        }

        #endregion

        #region Helper Utilities

        private void CreateTile(string tileName, Sprite sprite, Vector3 pos, float width, float height, int sortingOrder, Transform parent)
        {
            if (sprite == null) return;
            GameObject go = new GameObject(tileName);
            go.transform.parent = parent;
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;
        }

        private Sprite LoadSprite(string resourcePath)
        {
            Sprite s = Resources.Load<Sprite>(resourcePath);
            if (s != null) return s;

            // Fallback: search with Art path
            s = Resources.Load<Sprite>($"Art/{resourcePath}");
            if (s != null) return s;

            return null;
        }

        #endregion
    }
}
