#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.Economy;
using VillaDelChef.EditorTools;
using VillaDelChef.Farming;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode R2 para el mapa completo de Vicuña 2026 (<c>BuildVicunaCity2026InScene</c>):
    /// - Calles reales OSM presentes y carteles de calle.
    /// - Plaza Gabriela Mistral ampliada 60×50 sin asfalto (R24), memorial v5 y escenario intactos.
    /// - Restaurante con frente de 10 tiles frente a la plaza cruzando el paso de cebra, con
    ///   proveedores a ambos lados (Panadería, Carnicería Bruno | Restaurante | Condimentos, Verduras Elena)
    ///   y sin restos del huerto viejo.
    /// - 45 POIs de la leyenda + hitos extra en su manzana, sin letreros de negocio repetidos en dos fachadas.
    /// - Cero vacíos en Tilemap_GroundBase dentro de WorldBounds y conectividad caminable BFS desde
    ///   la puerta del restaurante a todas las tiendas, plaza y terminal de buses.
    /// - Culling móvil por chunks 32×32 (<see cref="VicunaChunkCuller"/>).
    /// </summary>
    [Category("VDC_R2_CITY")]
    public sealed class VicunaCity2026EditModeTests
    {
        private Scene _testScene;

        [SetUp]
        public void SetUp()
        {
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);
        }

        [TearDown]
        public void TearDown()
        {
            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);
        }

        private GameObject SeedMinimalCityObjects()
        {
            // Memorial protegido y Torre Bauer protegida
            GameObject memorial = new GameObject("Memorial_Plaza_Reviewed_Override");
            SceneManager.MoveGameObjectToScene(memorial, _testScene);
            memorial.AddComponent<SpriteRenderer>();

            GameObject torre = new GameObject("Landmark_Torre_Bauer");
            SceneManager.MoveGameObjectToScene(torre, _testScene);
            torre.AddComponent<SpriteRenderer>();

            // 7 tiendas existentes
            foreach (string name in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
            {
                GameObject tienda = new GameObject(name);
                SceneManager.MoveGameObjectToScene(tienda, _testScene);
                tienda.AddComponent<SpriteRenderer>();
            }

            // Restos simulados del huerto viejo que BuildVicunaCity2026InScene debe eliminar
            GameObject oldCrop = new GameObject("CropPlot_OldRemnant");
            SceneManager.MoveGameObjectToScene(oldCrop, _testScene);
            oldCrop.AddComponent<CropPlot>();

            GameObject oldShed = new GameObject("SV1_galpon_huerto_200");
            SceneManager.MoveGameObjectToScene(oldShed, _testScene);

            return PlazaCompositionBuilder.BuildVicunaCity2026InScene(_testScene);
        }

        [Test]
        public void TramaOsm_HasRequiredStreets_AndCityBuilderCreatesStreetSigns()
        {
            PlazaCompositionBuilder.VicunaTramaData trama = PlazaCompositionBuilder.LoadVicunaTrama();
            Assert.IsNotNull(trama);
            Assert.GreaterOrEqual(trama.streets.Length, 200, "vicuna_trama.json debe contener la trama real OSM completa.");
            Assert.GreaterOrEqual(trama.pois.Length, 50, "vicuna_trama.json debe contener los 45 POIs + hitos extra.");

            HashSet<string> named = new HashSet<string>(trama.named_streets, StringComparer.OrdinalIgnoreCase);
            string[] coreStreets =
            {
                "Sargento Aldea", "Freire", "Infante", "San Martín", "Arturo Prat",
                "José Miguel Carrera", "Condell", "Baquedano", "Riquelme",
                "Yungay", "Gabriela Mistral", "Chacabuco", "O'Higgins", "Alameda Las Delicias"
            };
            for (int i = 0; i < coreStreets.Length; i++)
            {
                Assert.IsTrue(named.Contains(coreStreets[i]),
                    "Falta calle real OSM en vicuna_trama.json: " + coreStreets[i]);
            }

            GameObject cityRoot = SeedMinimalCityObjects();
            Assert.IsNotNull(cityRoot);

            Transform markings = cityRoot.transform.Find("Senaletica_Y_Cruces");
            Assert.IsNotNull(markings, "Debe existir el grupo Senaletica_Y_Cruces.");

            int streetSigns = 0;
            int streetTodoMarkers = 0;
            Transform[] all = markings.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name.StartsWith("Cartel_Calle_", StringComparison.Ordinal))
                    streetSigns++;
                if (all[i].name.StartsWith("TODO_ARTE_cartel_calle_", StringComparison.Ordinal))
                {
                    streetTodoMarkers++;
                    Assert.IsNull(all[i].GetComponent<SpriteRenderer>(), "Marcador TODO_ARTE no debe tener SpriteRenderer.");
                }
            }

            Assert.GreaterOrEqual(streetSigns, PlazaCompositionBuilder.RequiredCity2026StreetNames.Length,
                "Cada arteria principal debe tener su cartel de calle.");
            Assert.AreEqual(streetSigns, streetTodoMarkers);
        }

        [Test]
        public void RestaurantFrontage_FacesPlazaWithProviders_NoOldHuertoRemnants_AndPlaza60x50HasNoAsphalt()
        {
            GameObject cityRoot = SeedMinimalCityObjects();
            Assert.IsNotNull(cityRoot);

            // 1. Cero restos del huerto viejo en 05_Vicuna
            GameObject[] roots = _testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Assert.AreEqual(0, roots[r].GetComponentsInChildren<CropPlot>(true).Length,
                    "No deben quedar CropPlot del huerto viejo en 05_Vicuna.");
                Transform[] ts = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < ts.Length; i++)
                {
                    Assert.IsFalse(ts[i].name.IndexOf("galpon_huerto", StringComparison.OrdinalIgnoreCase) >= 0,
                        "No debe quedar galpon_huerto en 05_Vicuna.");
                }
            }

            // 2. Restaurante de 10 tiles frente a la plaza con proveedores a ambos lados
            GameObject restaurant = FindInScene("RestaurantFacade");
            Assert.IsNotNull(restaurant, "Debe existir RestaurantFacade.");
            Assert.That(restaurant.transform.position.x, Is.EqualTo(56f).Within(0.05f));
            Assert.That(restaurant.transform.position.y, Is.EqualTo(-11f).Within(0.05f));
            BoxCollider2D restCol = restaurant.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(restCol);
            Assert.That(restCol.size.x, Is.EqualTo(10f).Within(0.1f), "El lote del restaurante debe tener 10 tiles de frente.");
            Assert.IsNotNull(restaurant.transform.Find("RestaurantDoor"), "Debe existir RestaurantDoor trigger.");

            GameObject panaderia = FindInScene("Tienda_Panaderia_Tomas");
            GameObject carniceria = FindInScene("Tienda_Carniceria_Bruno");
            GameObject condimentos = FindInScene("Tienda_Especias_Condimentos");
            GameObject verduras = FindInScene("Tienda_Verduleria_Elena");
            Assert.IsNotNull(panaderia);
            Assert.IsNotNull(carniceria);
            Assert.IsNotNull(condimentos);
            Assert.IsNotNull(verduras);

            // Orden izquierda -> derecha del esquema del Word: Panadería < Carnicería < Restaurante < Condimentos < Verduras
            Assert.Less(panaderia.transform.position.x, carniceria.transform.position.x);
            Assert.Less(carniceria.transform.position.x, restaurant.transform.position.x);
            Assert.Less(restaurant.transform.position.x, condimentos.transform.position.x);
            Assert.Less(condimentos.transform.position.x, verduras.transform.position.x);

            // Paso de cebra frente al restaurante hacia la plaza
            GameObject crosswalk = FindInScene("PasoCebra_Restaurante_Plaza");
            Assert.IsNotNull(crosswalk, "Debe existir PasoCebra_Restaurante_Plaza.");
            Assert.That(crosswalk.transform.position.x, Is.EqualTo(restaurant.transform.position.x).Within(0.5f));

            // 3. Plaza 60×50: Memorial v5 en (56, 27), Escenario en (56, 6), 8 puestos, CERO asfalto en plaza (R24)
            GameObject memorial = FindInScene("Memorial_Plaza_Reviewed_Override");
            Assert.IsNotNull(memorial);
            Assert.That(memorial.transform.position.x, Is.EqualTo(56f).Within(0.05f));
            Assert.That(memorial.transform.position.y, Is.EqualTo(27f).Within(0.05f));

            GameObject escenario = FindInScene("Decor_Escenario_Plaza_Mistral");
            Assert.IsNotNull(escenario);
            Assert.That(escenario.transform.position.x, Is.EqualTo(56f).Within(0.05f));
            Assert.That(escenario.transform.position.y, Is.EqualTo(6f).Within(0.05f));

            Tilemap roadMap = FindInScene("Tilemap_Roads")?.GetComponent<Tilemap>();
            Assert.IsNotNull(roadMap, "Debe existir Tilemap_Roads.");
            for (int x = (int)PlazaCompositionBuilder.PlazaV3MinX; x <= (int)PlazaCompositionBuilder.PlazaV3MaxX; x++)
            {
                for (int y = (int)PlazaCompositionBuilder.PlazaV3MinY; y <= (int)PlazaCompositionBuilder.PlazaV3MaxY; y++)
                {
                    Assert.IsNull(roadMap.GetTile(new Vector3Int(x, y, 0)),
                        "R24 violada: hay asfalto dentro de Plaza Gabriela Mistral en (" + x + "," + y + ").");
                }
            }
        }

        [Test]
        public void PoisInBlocks_NoDuplicateBusinessSignSprites_AndTodoMarkersClean()
        {
            GameObject cityRoot = SeedMinimalCityObjects();
            Assert.IsNotNull(cityRoot);

            // Ningún sprite con letrero de negocio dedicado puede repetirse en dos fachadas distintas
            HashSet<string> dedicatedBusinessSprites = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "facade_comercio_vicuna_right_cruz_verde",
                "facade_hotel_terral_left",
                "facade_municipalidad_vicuna",
                "facade_iglesia_inmaculada_vicuna",
                "cand_facade_museo_arte_sacro_vicuna",
                "facade_pueblito_artesanos_vicuna",
                "facade_casa_cultura_vicuna",
                "cand_facade_teatro_municipal_vicuna",
                "store_carniceria_bruno",
                "store_verduleria_elena",
                "store_panaderia_tomas",
                "store_especias_condimentos",
                "store_pescaderia_lucas",
                "store_bazar_amelia",
                "store_queseria_sofia"
            };

            Dictionary<string, string> spriteUsage = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            int todoFacadeMarkers = 0;

            GameObject[] roots = _testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                SpriteRenderer[] srs = roots[r].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    if (srs[i] == null || srs[i].sprite == null)
                        continue;

                    string spName = srs[i].sprite.name;
                    if (dedicatedBusinessSprites.Contains(spName))
                    {
                        if (spriteUsage.TryGetValue(spName, out string firstOwner))
                        {
                            Assert.Fail("Letrero de negocio repetido en dos fachadas: sprite '" + spName +
                                        "' usado tanto en '" + firstOwner + "' como en '" + srs[i].gameObject.name + "'.");
                        }
                        spriteUsage[spName] = srs[i].gameObject.name;
                    }
                }

                Transform[] ts = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < ts.Length; i++)
                {
                    if (ts[i].name.StartsWith("TODO_ARTE_fachada_", StringComparison.Ordinal))
                    {
                        todoFacadeMarkers++;
                        Assert.IsNull(ts[i].GetComponent<SpriteRenderer>(),
                            "TODO_ARTE_fachada_* no debe tener SpriteRenderer: " + ts[i].name);
                        Assert.IsNull(ts[i].GetComponent<Collider2D>(),
                            "TODO_ARTE_fachada_* no debe tener Collider2D: " + ts[i].name);
                    }
                }
            }

            Assert.GreaterOrEqual(todoFacadeMarkers, 30,
                "Los POIs sin fachada propia deben llevar marcador TODO_ARTE_fachada_* para Codex.");
            Assert.IsNotNull(FindInScene("Landmark_Torre_Bauer"));
        }

        [Test]
        public void NoGroundVoids_WalkableConnectivityBfs_AndMobileChunkCulling()
        {
            GameObject cityRoot = SeedMinimalCityObjects();
            Assert.IsNotNull(cityRoot);

            PlazaCompositionBuilder.VicunaTramaData trama = PlazaCompositionBuilder.LoadVicunaTrama();
            Tilemap groundMap = FindInScene("Tilemap_GroundBase")?.GetComponent<Tilemap>();
            Assert.IsNotNull(groundMap, "Debe existir Tilemap_GroundBase.");

            // 1. Cero vacíos dentro de playable_bounds (muestreo cada 8 tiles)
            var pb = trama.meta.playable_bounds;
            for (int x = Mathf.CeilToInt(pb.min_x); x <= Mathf.FloorToInt(pb.max_x); x += 8)
            {
                for (int y = Mathf.CeilToInt(pb.min_y); y <= Mathf.FloorToInt(pb.max_y); y += 8)
                {
                    Assert.IsNotNull(groundMap.GetTile(new Vector3Int(x, y, 0)),
                        "Vacío sin suelo en Tilemap_GroundBase en (" + x + "," + y + ").");
                }
            }

            // 2. WorldBounds cerrados en los 4 lados
            Assert.IsNotNull(FindInScene("WorldBounds_North"));
            Assert.IsNotNull(FindInScene("WorldBounds_South"));
            Assert.IsNotNull(FindInScene("WorldBounds_East"));
            Assert.IsNotNull(FindInScene("WorldBounds_West"));

            // 3. Culling por chunks 32×32 activo
            VicunaChunkCuller culler = cityRoot.GetComponent<VicunaChunkCuller>();
            Assert.IsNotNull(culler, "Debe existir VicunaChunkCuller para rendimiento móvil.");
            Assert.Greater(culler.Chunks.Count, 10, "La ciudad completa debe dividirse en múltiples chunks.");

            int activeChunks = culler.UpdateCulling(PlazaCompositionBuilder.PlazaV3Center);
            int activeRenderers = culler.CountActiveRenderers();
            Assert.Less(activeChunks, culler.Chunks.Count, "El culling debe desactivar chunks periféricos lejanos.");
            Assert.Less(activeRenderers, 120,
                "En una vista típica centrada en la plaza, los renderers de chunks activos deben mantenerse acotados.");

            // 4. Conectividad caminable BFS (paso 1 tile) desde la puerta del restaurante (56, -5.5)
            //    hacia las 7 tiendas, la plaza y el Terminal de Buses (VIC-032)
            List<BoxCollider2D> solidColliders = new List<BoxCollider2D>();
            GameObject[] roots = _testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                BoxCollider2D[] boxes = roots[r].GetComponentsInChildren<BoxCollider2D>(false);
                for (int i = 0; i < boxes.Length; i++)
                {
                    if (boxes[i] != null && !boxes[i].isTrigger)
                        solidColliders.Add(boxes[i]);
                }
            }

            HashSet<Vector2Int> reachable = RunBfs(new Vector2Int(56, -5), solidColliders, -10, 110, -45, 75);

            (string label, Vector2Int target)[] destinations =
            {
                ("Panadería Tomás",      new Vector2Int(43, -5)),
                ("Carnicería Bruno",     new Vector2Int(48, -5)),
                ("Condimentos",          new Vector2Int(64, -5)),
                ("Verdulería Elena",     new Vector2Int(69, -5)),
                ("Pescadería Marina",    new Vector2Int(81, -5)),
                ("Quesería Sofía",       new Vector2Int(16, 12)),
                ("Bazar Amelia",         new Vector2Int(16, 18)),
                ("Plaza Explanada Sur",  new Vector2Int(56,  8)),
                ("Plaza Anillo Norte",   new Vector2Int(56, 45)),
                ("Terminal de Buses",    new Vector2Int(78, -22))
            };

            for (int i = 0; i < destinations.Length; i++)
            {
                Assert.IsTrue(reachable.Contains(destinations[i].target),
                    "Destino no alcanzable por BFS desde la puerta del restaurante: " +
                    destinations[i].label + " " + destinations[i].target);
            }
        }

        [Test]
        [Category("VDC_R2B_FULL_CITY")]
        public void FullVicunaRings_BfsConnectivityAcrossRings_AndZeroWorldBoundsVoids()
        {
            GameObject cityRoot = SeedMinimalCityObjects();
            Assert.IsNotNull(cityRoot);

            PlazaCompositionBuilder.VicunaTramaData trama = PlazaCompositionBuilder.LoadVicunaTrama();
            Assert.That(trama.meta.center_meters_per_tile, Is.EqualTo(3f).Within(0.01f));
            Assert.That(trama.meta.outer_meters_per_tile, Is.EqualTo(5f).Within(0.01f));
            Assert.IsNotNull(trama.meta.center_ring_bounds);
            Assert.IsNotNull(trama.meta.transition_ring_bounds);

            // Verificar calles clave de los barrios exteriores (poniente, norte, oriente, sur y cerro)
            HashSet<string> named = new HashSet<string>(trama.named_streets, StringComparer.OrdinalIgnoreCase);
            string[] outerRequired =
            {
                "Los Guindos", "Néstor Iribarren", "Maipú",
                "Callejón Las Purísimas", "Hierro Viejo", "San Isidro",
                "Alameda Las Delicias", "Cerro de La Virgen"
            };
            for (int i = 0; i < outerRequired.Length; i++)
            {
                Assert.IsTrue(named.Contains(outerRequired[i]),
                    "Falta calle/barrio exterior R2B en vicuna_trama.json: " + outerRequired[i]);
            }

            // Cero vacíos dentro de TODO world_bounds en Tilemap_GroundBase
            Tilemap groundMap = FindInScene("Tilemap_GroundBase")?.GetComponent<Tilemap>();
            Assert.IsNotNull(groundMap);
            var wb = trama.meta.world_bounds;
            for (int x = Mathf.CeilToInt(wb.min_x); x <= Mathf.FloorToInt(wb.max_x); x += 12)
            {
                for (int y = Mathf.CeilToInt(wb.min_y); y <= Mathf.FloorToInt(wb.max_y); y += 12)
                {
                    Assert.IsNotNull(groundMap.GetTile(new Vector3Int(x, y, 0)),
                        "Vacío sin suelo en Tilemap_GroundBase dentro de WorldBounds en (" + x + "," + y + ").");
                }
            }

            // Recolectar TODOS los colisionadores sólidos (incluyendo chunks inactivos) para BFS entre anillos
            List<BoxCollider2D> solidColliders = new List<BoxCollider2D>();
            GameObject[] roots = _testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                BoxCollider2D[] boxes = roots[r].GetComponentsInChildren<BoxCollider2D>(true);
                for (int i = 0; i < boxes.Length; i++)
                {
                    if (boxes[i] != null && !boxes[i].isTrigger)
                        solidColliders.Add(boxes[i]);
                }
            }

            // BFS con paso de 2 tiles desde la puerta del restaurante (anillo central) cruzando la zona de transición
            // hacia todos los sectores del anillo exterior dentro de playable_bounds
            var pb = trama.meta.playable_bounds;
            int minX = Mathf.CeilToInt(pb.min_x / 2f) * 2;
            int maxX = Mathf.FloorToInt(pb.max_x / 2f) * 2;
            int minY = Mathf.CeilToInt(pb.min_y / 2f) * 2;
            int maxY = Mathf.FloorToInt(pb.max_y / 2f) * 2;

            HashSet<Vector2Int> reachable = RunSteppedBfs(
                new Vector2Int(56, -6), 2, solidColliders, minX, maxX, minY, maxY);

            // Verificar que se alcanza cada cuadrante del anillo exterior y cada paradero
            bool reachedWestOuter = false;
            bool reachedEastOuter = false;
            bool reachedNorthOuter = false;
            bool reachedSouthOuter = false;
            var tb = trama.meta.transition_ring_bounds;

            foreach (Vector2Int cell in reachable)
            {
                if (cell.x < tb.min_x) reachedWestOuter = true;
                if (cell.x > tb.max_x) reachedEastOuter = true;
                if (cell.y > tb.max_y) reachedNorthOuter = true;
                if (cell.y < tb.min_y) reachedSouthOuter = true;
            }

            Assert.IsTrue(reachedWestOuter, "BFS debe cruzar del anillo central al sector poniente exterior (Los Guindos/Maipú).");
            Assert.IsTrue(reachedEastOuter, "BFS debe cruzar del anillo central al sector oriente exterior (La Purísima/Hierro Viejo/San Isidro).");
            Assert.IsTrue(reachedNorthOuter, "BFS debe cruzar del anillo central al sector norte exterior (Hospital/Cerro de La Virgen).");
            Assert.IsTrue(reachedSouthOuter, "BFS debe cruzar del anillo central al sector sur exterior (Av. Las Delicias).");

            // Verificar alcanzabilidad de cada punto de llegada de paradero (radio 4 tiles)
            FastTravelStop[] stops = cityRoot.GetComponentsInChildren<FastTravelStop>(true);
            Assert.AreEqual(5, stops.Length);
            for (int i = 0; i < stops.Length; i++)
            {
                Vector3 arr = stops[i].ArrivalPosition;
                int ax = Mathf.RoundToInt(arr.x / 2f) * 2;
                int ay = Mathf.RoundToInt(arr.y / 2f) * 2;
                bool nearReachable = false;
                for (int dx = -4; dx <= 4 && !nearReachable; dx += 2)
                {
                    for (int dy = -4; dy <= 4 && !nearReachable; dy += 2)
                    {
                        if (reachable.Contains(new Vector2Int(ax + dx, ay + dy)))
                            nearReachable = true;
                    }
                }
                Assert.IsTrue(nearReachable,
                    "Paradero no alcanzable por calles BFS desde el restaurante: " + stops[i].stopId + " en " + arr);
            }
        }

        [Test]
        [Category("VDC_R2B_FULL_CITY")]
        public void FastTravelStops_AllFiveLinked_TutorialGate_ClpFareAndTeleport()
        {
            GameObject cityRoot = SeedMinimalCityObjects();
            Assert.IsNotNull(cityRoot);

            FastTravelStop[] stops = cityRoot.GetComponentsInChildren<FastTravelStop>(true);
            Assert.AreEqual(5, stops.Length, "Deben existir exactamente 5 paraderos (Restaurante, Plaza, Terminal, Hospital, Mirador).");

            Dictionary<string, FastTravelStop> byId = new Dictionary<string, FastTravelStop>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < stops.Length; i++)
            {
                FastTravelStop s = stops[i];
                byId[s.stopId] = s;
                Assert.AreEqual(4, s.LinkedStops.Count,
                    "Cada paradero debe estar enlazado con los otros 4: " + s.stopId);

                // Verificar marcador TODO_ARTE_paradero_* limpio (sin SpriteRenderer ni Collider2D)
                bool foundMarker = false;
                Transform[] children = s.GetComponentsInChildren<Transform>(true);
                for (int c = 0; c < children.Length; c++)
                {
                    if (children[c].name.StartsWith("TODO_ARTE_paradero_", StringComparison.Ordinal))
                    {
                        foundMarker = true;
                        Assert.IsNull(children[c].GetComponent<SpriteRenderer>());
                        Assert.IsNull(children[c].GetComponent<Collider2D>());
                    }
                }
                Assert.IsTrue(foundMarker, "Falta marcador TODO_ARTE_paradero_* en " + s.stopId);
            }

            Assert.IsTrue(byId.ContainsKey("paradero_restaurante"));
            Assert.IsTrue(byId.ContainsKey("paradero_plaza"));
            Assert.IsTrue(byId.ContainsKey("paradero_terminal"));
            Assert.IsTrue(byId.ContainsKey("paradero_hospital"));
            Assert.IsTrue(byId.ContainsKey("paradero_mirador"));

            FastTravelStop restStop = byId["paradero_restaurante"];
            FastTravelStop hospStop = byId["paradero_hospital"];
            FastTravelStop miradorStop = byId["paradero_mirador"];

            Assert.AreEqual(ChileEconomyPrices.MicroFareLocalVicunaClp, restStop.GetFareTo(hospStop));
            Assert.AreEqual(ChileEconomyPrices.MicroFareMiradorVicunaClp, hospStop.GetFareTo(miradorStop));

            GameObject playerGo = new GameObject("TestPlayer_FastTravel");
            SceneManager.MoveGameObjectToScene(playerGo, _testScene);
            playerGo.transform.position = restStop.ArrivalPosition;

            GameObject econGo = new GameObject("TestEconomy_FastTravel");
            SceneManager.MoveGameObjectToScene(econGo, _testScene);
            EconomyManager econ = econGo.AddComponent<EconomyManager>();
            econ.RestoreCoinsSnapshot(2000);

            // 1. Bloqueado durante tutorial
            bool blocked = restStop.TryTravelTo(hospStop, playerGo.transform, out string lockedReason, econ, tutorialUnlockedOverride: false);
            Assert.IsFalse(blocked);
            Assert.AreEqual(FastTravelStop.TutorialLockedMessage, lockedReason);
            Assert.AreEqual(2000, econ.Coins);

            // 2. Viaje urbano desbloqueado ($700 CLP)
            bool urbanOk = restStop.TryTravelTo(hospStop, playerGo.transform, out string urbanErr, econ, tutorialUnlockedOverride: true);
            Assert.IsTrue(urbanOk, urbanErr);
            Assert.AreEqual(2000 - ChileEconomyPrices.MicroFareLocalVicunaClp, econ.Coins);
            Assert.That(Vector2.Distance(playerGo.transform.position, hospStop.ArrivalPosition), Is.LessThan(0.05f));

            // 3. Viaje al Mirador ($1.000 CLP)
            bool miradorOk = hospStop.TryTravelTo(miradorStop, playerGo.transform, out string miradorErr, econ, tutorialUnlockedOverride: true);
            Assert.IsTrue(miradorOk, miradorErr);
            Assert.AreEqual(2000 - ChileEconomyPrices.MicroFareLocalVicunaClp - ChileEconomyPrices.MicroFareMiradorVicunaClp, econ.Coins);
            Assert.That(Vector2.Distance(playerGo.transform.position, miradorStop.ArrivalPosition), Is.LessThan(0.05f));

            // 4. Saldo insuficiente ($300 CLP restantes < $1.000 CLP)
            bool insufficient = miradorStop.TryTravelTo(restStop, playerGo.transform, out string insufErr, econ, tutorialUnlockedOverride: true);
            Assert.IsFalse(insufficient);
            Assert.IsNotEmpty(insufErr);
        }

        [Test]
        [Category("VDC_R2B_FULL_CITY")]
        public void FullVicunaPerformance_ChunkCullingReport_BoundedRenderersAndMemory()
        {
            GameObject cityRoot = SeedMinimalCityObjects();
            Assert.IsNotNull(cityRoot);

            VicunaChunkCuller culler = cityRoot.GetComponent<VicunaChunkCuller>();
            Assert.IsNotNull(culler);
            Assert.Greater(culler.Chunks.Count, 20, "La ciudad completa R2B debe distribuirse en más de 20 chunks 32×32.");
            Assert.Greater(culler.totalTilemapCells, 100000);

            Vector2[] samplePoints =
            {
                PlazaCompositionBuilder.PlazaV3Center,
                new Vector2(72f, 180f),   // Hospital
                new Vector2(274f, 248f)   // Mirador Cerro de La Virgen
            };

            for (int i = 0; i < samplePoints.Length; i++)
            {
                VicunaChunkCuller.PerformanceReport report = culler.BuildPerformanceReport(samplePoints[i]);
                Assert.Less(report.activeChunks, report.totalChunks,
                    "El culling por chunks debe desactivar sectores lejanos desde " + samplePoints[i]);
                Assert.Less(report.activeChunkRenderers, 180,
                    "Renderers activos por chunks acotados para móvil en " + samplePoints[i] + ": " + report.ToSummaryString());
                Assert.Less(report.EstimatedMemoryMB, 80f,
                    "Memoria aproximada debe mantenerse acotada para móvil: " + report.ToSummaryString());
            }
        }

        private GameObject FindInScene(string exactName)
        {
            GameObject[] roots = _testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] ts = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < ts.Length; i++)
                {
                    if (ts[i].name == exactName)
                        return ts[i].gameObject;
                }
            }
            return null;
        }

        private static HashSet<Vector2Int> RunBfs(
            Vector2Int start,
            List<BoxCollider2D> colliders,
            int minX,
            int maxX,
            int minY,
            int maxY)
        {
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Queue<Vector2Int> q = new Queue<Vector2Int>();
            visited.Add(start);
            q.Enqueue(start);

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Vector2Int next = cur + dirs[d];
                    if (next.x < minX || next.x > maxX || next.y < minY || next.y > maxY)
                        continue;
                    if (visited.Contains(next))
                        continue;
                    if (IsBlocked(new Vector2(next.x, next.y), 0.35f, colliders))
                        continue;
                    visited.Add(next);
                    q.Enqueue(next);
                }
            }

            return visited;
        }

        private static HashSet<Vector2Int> RunSteppedBfs(
            Vector2Int start,
            int step,
            List<BoxCollider2D> colliders,
            int minX,
            int maxX,
            int minY,
            int maxY)
        {
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Queue<Vector2Int> q = new Queue<Vector2Int>();
            visited.Add(start);
            q.Enqueue(start);

            Vector2Int[] dirs =
            {
                new Vector2Int(0, step),
                new Vector2Int(0, -step),
                new Vector2Int(-step, 0),
                new Vector2Int(step, 0)
            };

            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Vector2Int next = cur + dirs[d];
                    if (next.x < minX || next.x > maxX || next.y < minY || next.y > maxY)
                        continue;
                    if (visited.Contains(next))
                        continue;
                    if (IsBlocked(new Vector2(next.x, next.y), 0.35f, colliders))
                        continue;
                    visited.Add(next);
                    q.Enqueue(next);
                }
            }

            return visited;
        }

        private static bool IsBlocked(Vector2 pt, float radius, List<BoxCollider2D> colliders)
        {
            for (int i = 0; i < colliders.Count; i++)
            {
                BoxCollider2D col = colliders[i];
                Vector2 center = (Vector2)col.transform.position + Vector2.Scale(col.offset, col.transform.lossyScale);
                Vector2 half = Vector2.Scale(col.size, col.transform.lossyScale) * 0.5f;
                if (pt.x + radius > center.x - half.x && pt.x - radius < center.x + half.x &&
                    pt.y + radius > center.y - half.y && pt.y - radius < center.y + half.y)
                    return true;
            }
            return false;
        }
    }
}
#endif
