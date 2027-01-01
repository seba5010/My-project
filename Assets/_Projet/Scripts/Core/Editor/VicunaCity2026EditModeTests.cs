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
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("VicunaCity2026");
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

            // 2. El muro inicial ocupa cinco de las ocho casillas del lote.
            GameObject restaurant = FindInScene("RestaurantFacade");
            Assert.IsNotNull(restaurant, "Debe existir RestaurantFacade.");
            Assert.That(restaurant.transform.position.x, Is.EqualTo(56f).Within(0.05f));
            Assert.That(restaurant.transform.position.y, Is.EqualTo(-11f).Within(0.05f));
            BoxCollider2D restCol = restaurant.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(restCol);
            Assert.That(restCol.size.x, Is.EqualTo(5f).Within(0.01f));
            Assert.That(restCol.offset.x, Is.Zero.Within(0.01f));
            Assert.That(restaurant.transform.position.y + restCol.offset.y - restCol.size.y / 2,
                Is.EqualTo(-11.75f).Within(0.01f));
            Assert.IsNotNull(restaurant.transform.Find("RestaurantDoor"), "Debe existir RestaurantDoor trigger.");

            GameObject panaderia = FindInScene("Tienda_Panaderia_Tomas");
            GameObject carniceria = FindInScene("Tienda_Carniceria_Bruno");
            GameObject condimentos = FindInScene("Tienda_Especias_Condimentos");
            GameObject verduras = FindInScene("Tienda_Verduleria_Elena");
            GameObject marina = FindInScene("Tienda_Pescaderia_Marina");
            Assert.IsNotNull(panaderia);
            Assert.IsNotNull(carniceria);
            Assert.IsNotNull(condimentos);
            Assert.IsNotNull(verduras);
            Assert.IsNotNull(marina);

            // Orden real en Chacabuco: Restaurante (56) < Verduras Elena (68.5) < Pescaderia Marina (81.5)
            // y al este de Arturo Prat: Panaderia (97) < Carniceria (102) < Condimentos (107)
            Assert.Less(restaurant.transform.position.x, verduras.transform.position.x);
            Assert.Less(verduras.transform.position.x, marina.transform.position.x);
            Assert.Less(marina.transform.position.x, panaderia.transform.position.x);
            Assert.Less(panaderia.transform.position.x, carniceria.transform.position.x);
            Assert.Less(carniceria.transform.position.x, condimentos.transform.position.x);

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
                "facade_farmacia_vicuna",
                "facade_supermercado_vicuna",
                "facade_museo_entomologico_vicuna",
                "facade_banco_patito_vicuna",
                "facade_hotel_viento_vicuna",
                "facade_hotel_siesta_vicuna",
                "facade_hotel_damasco_vicuna",
                "facade_hostal_cachurero_vicuna",
                "facade_restoran_cuchara_vicuna",
                "facade_hostal_sabana_vicuna",
                "facade_correo_vicuna",
                "facade_optica_vicuna",
                "facade_restaurante_reloj_vicuna",
                "facade_bomberos_vicuna",
                "facade_registro_civil_vicuna",
                "facade_hostal_cieloraso_vicuna",
                "facade_bar_guatero_vicuna",
                "facade_hostal_nana_vicuna",
                "facade_liceo_vicuna",
                "facade_colegio_aplicados_vicuna",
                "facade_colegio_recreo_vicuna",
                "facade_tienda_cachivache_vicuna",
                "facade_escuela_trabalenguas_vicuna",
                "facade_carniceria_huachalomo_vicuna",
                "facade_municipalidad_vicuna_v2",
                "facade_iglesia_vicuna_v2",
                "facade_museo_arte_sacro_vicuna_v2",
                "facade_pueblo_artesanos_vicuna_v2",
                "facade_casa_cultura_vicuna_v2",
                "facade_teatro_municipal_vicuna_v2",
                "facade_heladeria_vicuna",
                "facade_restaurante_esquina_vicuna",
                "facade_cafe_vicuna",
                "facade_club_social_vicuna",
                "facade_panaderia_vicuna",
                "facade_fuente_soda_vicuna",
                "facade_restaurante_chancha_vicuna",
                "facade_cafeteria_tacita_vicuna",
                "facade_farmacia_alivio_vicuna",
                "facade_zapateria_vicuna",
                "facade_bodega_vicuna",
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

            int expectedTodoMarkers = 2; // EXT-CAFE y EXT-ASPAHAY (CiudadViva)
            if (AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Exterior/Facades/facade_pool_taco_vicuna.png") == null)
                expectedTodoMarkers++;
            bool hasTerminalPatio = FindInScene("Terminal_Patio_Vicuna") != null;
            PlazaCompositionBuilder.VicunaTramaData trama = PlazaCompositionBuilder.LoadVicunaTrama();
            if (trama?.pois != null)
            {
                for (int i = 0; i < trama.pois.Length; i++)
                {
                    var poi = trama.pois[i];
                    if (poi == null || string.IsNullOrEmpty(poi.id)) continue;
                    if (string.Equals(poi.category, "borde_no_caminable", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(poi.category, "mirador", StringComparison.OrdinalIgnoreCase)) continue;
                    if (string.Equals(poi.id, "VIC-001", StringComparison.OrdinalIgnoreCase)) continue;
                    if (hasTerminalPatio && string.Equals(poi.id, "VIC-032", StringComparison.OrdinalIgnoreCase)) continue;
                    if (!PlazaCompositionBuilder.HasDedicatedPoiFacade(poi.id))
                        expectedTodoMarkers++;
                }
            }

            Assert.AreEqual(expectedTodoMarkers, todoFacadeMarkers,
                "Debe haber un marcador TODO_ARTE_fachada_* por cada POI sin fachada propia en DedicatedPoiFacadePaths y ninguno por los que sí la tienen.");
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

            HashSet<Vector2Int> reachable = RunBfs(new Vector2Int(56, -5), solidColliders, -10, 115, -45, 75);

            (string label, Vector2Int target)[] destinations =
            {
                ("Panadería Tomás",      new Vector2Int(97, -13)),
                ("Carnicería Bruno",     new Vector2Int(102, -13)),
                ("Condimentos",          new Vector2Int(107, -13)),
                ("Verdulería Elena",     new Vector2Int(68, -13)),
                ("Pescadería Marina",    new Vector2Int(81, -13)),
                ("Quesería Sofía",       new Vector2Int(16, 10)),
                ("Bazar Amelia",         new Vector2Int(16, 18)),
                ("Plaza Explanada Sur",  new Vector2Int(56,  8)),
                ("Plaza Anillo Norte",   new Vector2Int(56, 45)),
                ("Terminal de Buses",    new Vector2Int(83, -30)),
                ("Terminal Salida OHiggins", new Vector2Int(73, -37))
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
            var blocked = BlockedCells(colliders, 0.35f);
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
                    if (blocked.Contains(next))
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
            var blocked = BlockedCells(colliders, 0.35f);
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
                    if (blocked.Contains(next))
                        continue;
                    visited.Add(next);
                    q.Enqueue(next);
                }
            }

            return visited;
        }

        // Misma intersección estricta que el BFS original. Calcular una vez por caja,
        // evitando consultar miles de Transform por cada paso.
        private static HashSet<Vector2Int> BlockedCells(List<BoxCollider2D> colliders, float radius)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var col in colliders)
            {
                Vector2 center = (Vector2)col.transform.position + Vector2.Scale(col.offset, col.transform.lossyScale);
                Vector2 half = Vector2.Scale(col.size, col.transform.lossyScale) * 0.5f;
                for (int x = Mathf.FloorToInt(center.x - half.x - radius) + 1; x < center.x + half.x + radius; x++)
                    for (int y = Mathf.FloorToInt(center.y - half.y - radius) + 1; y < center.y + half.y + radius; y++)
                        cells.Add(new Vector2Int(x, y));
            }
            return cells;
        }

        private static readonly RectInt ChacabucoCommercialStrip = new RectInt(26, -12, 61, 7);

        private static bool IsChacabucoCommercialObject(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (PlazaCompositionBuilder.City2026StorefrontPositions.ContainsKey(name)) return true;
            if (name == "RestaurantFacade") return true;
            if (name.StartsWith("Chacabuco_Jardinera_", StringComparison.Ordinal)) return true;
            return name == "Store_Supermercado_Unimarc" ||
                   name == "Store_Farmacia_Cruz_Verde" ||
                   name == "Landmark_Casa_de_la_Cultura" ||
                   name == "Landmark_Museo_Entomologico" ||
                   name == "Store_BancoPatito_Vicuna";
        }

        private static IEnumerable<(Vector2Int origin, HashSet<Vector3Int> cells)> CentralInteriors(
            Tilemap roads, Tilemap walks, Tilemap water, Tilemap trails)
        {
            var core = new RectInt(-100, -95, 310, 289);
            var land = new HashSet<Vector3Int>();
            foreach (var p in core.allPositionsWithin)
                if (!roads.HasTile((Vector3Int)p) && !walks.HasTile((Vector3Int)p)) land.Add((Vector3Int)p);
            var dirs = new[] { Vector3Int.left, Vector3Int.right, Vector3Int.up, Vector3Int.down };
            var queue = new Queue<Vector3Int>();
            foreach (var origin in core.allPositionsWithin)
            {
                if (!land.Remove((Vector3Int)origin)) continue;
                var block = new HashSet<Vector3Int>();
                queue.Enqueue((Vector3Int)origin);
                bool closed = true;
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    block.Add(c);
                    foreach (var dir in dirs)
                    {
                        var next = c + dir;
                        if (!core.Contains((Vector2Int)next)) closed = false;
                        else if (land.Remove(next)) queue.Enqueue(next);
                    }
                }
                if (!closed || block.Count < 120) continue;
                // La hilera de Chacabuco (X 26..86, Y -12..-6) separada por el paseo Y -16..-13
                // es una franja comercial sin patios ni techos interiores; no se evalua como manzana residencial.
                if (ChacabucoCommercialStrip.Contains(origin)) continue;
                // Retirar tres capas del contorno real, incluso en esquinas irregulares.
                for (int i = 0; i < 3; i++)
                {
                    var edge = new List<Vector3Int>();
                    foreach (var c in block)
                        foreach (var dir in dirs)
                            if (!block.Contains(c + dir)) { edge.Add(c); break; }
                    block.ExceptWith(edge);
                }
                var plaza = new RectInt(26, 2, 61, 51);
                block.RemoveWhere(c => plaza.Contains((Vector2Int)c) || water.HasTile(c) || trails.HasTile(c));
                if (block.Count > 0) yield return (origin, block);
            }
        }

        [Test]
        public void Manzanas5_CuatroPatiosConPircasPorCuadra()
        {
            var city = SeedMinimalCityObjects();
            Tilemap Map(string name) => FindInScene("Tilemap_" + name).GetComponent<Tilemap>();
            var walls = new[] { Map("PircaIzquierda"), Map("PircaDerecha"), Map("PircaFondo") };
            var soil = Map("TierraPatios");
            var yards = new HashSet<Vector3Int>();
            foreach (var go in city.GetComponentsInChildren<Transform>(true))
            {
                if (go.name != "PatioPrivado") continue;
                var center = Vector3Int.FloorToInt(go.position);
                Assert.IsTrue(yards.Add(center), $"Patio duplicado en {center}");
                Assert.IsTrue(soil.HasTile(center));
                var boxes = go.GetComponents<BoxCollider2D>();
                Assert.AreEqual(3, boxes.Length);
                for (int i = 0; i < boxes.Length; i++)
                {
                    Assert.IsTrue(boxes[i].enabled && !boxes[i].isTrigger);
                    var cell = Vector3Int.FloorToInt(go.position + (Vector3)boxes[i].offset);
                    var sprite = walls[i].GetSprite(cell);
                    Assert.IsTrue(sprite && sprite.name.StartsWith("pirca_baja_", StringComparison.Ordinal),
                        $"División ausente en {cell}");
                }
                Assert.AreEqual(boxes[0].offset, -boxes[1].offset);
                Assert.AreEqual(0f, Vector2.Dot(boxes[0].offset, boxes[2].offset));
            }
            int count = 0;
            foreach (var (origin, block) in CentralInteriors(Map("Roads"), Map("Sidewalks"), Map("Water"), Map("Trails")))
            {
                int separated = 0;
                foreach (var c in block) if (yards.Contains(c)) separated++;
                Assert.GreaterOrEqual(separated, 4, $"Patios separados en {origin}");
                count++;
            }
            Assert.GreaterOrEqual(count, 35);
        }

        [Test]
        public void Manzanas5_PlazoletasAccesiblesDesdeSuVereda()
        {
            var city = SeedMinimalCityObjects();
            var walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();
            var paving = FindInScene("Tilemap_PavimentoPatios").GetComponent<Tilemap>();
            var solids = new List<BoxCollider2D>();
            foreach (var box in city.GetComponentsInChildren<BoxCollider2D>(true))
                if (box.enabled && !box.isTrigger) solids.Add(box);
            var blocked = BlockedCells(solids, .35f);
            var squares = new HashSet<Vector2Int>();
            foreach (var go in city.GetComponentsInChildren<Transform>(true))
            {
                if (!go.name.StartsWith("Plazoleta_", StringComparison.Ordinal)) continue;
                var center = Vector2Int.FloorToInt(go.position);
                Assert.IsTrue(squares.Add(center));
                bool north = go.name == "Plazoleta_Norte";
                var curb = center + Vector2Int.up * (north ? 5 : -5);
                Assert.IsTrue(walks.HasTile((Vector3Int)curb), $"Falta vereda en {curb}");
                Assert.IsFalse(blocked.Contains(curb), $"Acceso ocupado en {curb}");
                var site = new RectInt(center.x - 4, center.y - 4, 9, 9);
                foreach (var p in site.allPositionsWithin)
                    Assert.AreEqual("adoquin", paving.GetSprite((Vector3Int)p)?.name, p.ToString());
                // Restringir la búsqueda a la plaza y su lado de entrada.
                var reached = RunBfs(curb, solids, site.x, site.xMax - 1,
                    Mathf.Min(site.y, curb.y), Mathf.Max(site.yMax - 1, curb.y));
                Assert.IsTrue(reached.Contains(center), $"Plazoleta inaccesible en {center}");
            }
            Assert.GreaterOrEqual(squares.Count, 3);
        }

        [Test]
        public void Manzanas5_InteriorConTechosYCopasYTierraLimitada()
        {
            var city = SeedMinimalCityObjects();
            Tilemap Map(string name) => FindInScene("Tilemap_" + name).GetComponent<Tilemap>();
            var roads = Map("Roads");
            var walks = Map("Sidewalks");
            var water = Map("Water");
            var trails = Map("Trails");
            var paving = Map("PavimentoPatios");
            var patios = Map("Patios");
            var built = new HashSet<Vector3Int>();
            var shade = new HashSet<Vector3Int>();
            foreach (var box in city.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (!box.enabled || box.isTrigger) continue;
                bool module = box.name.StartsWith("Interior_", StringComparison.Ordinal);
                bool house = box.name.StartsWith("Manzana_", StringComparison.Ordinal) ||
                             box.name.StartsWith("POI_", StringComparison.Ordinal);
                if (!module && !house) continue;
                Vector2 center = (Vector2)box.transform.position + box.offset;
                var sprite = module ? patios.GetSprite(Vector3Int.FloorToInt(center)) : null;
                bool covered = house || (sprite != null &&
                    (sprite.name.StartsWith("tejado_manzana_", StringComparison.Ordinal) ||
                     sprite.name == "decor_arbol_pimiento"));
                var min = Vector2Int.RoundToInt(center - box.size * .5f);
                foreach (var p in new RectInt(min, Vector2Int.RoundToInt(box.size)).allPositionsWithin)
                {
                    built.Add((Vector3Int)p);
                    if (covered) shade.Add((Vector3Int)p);
                }
            }

            bool hasTerminalPatio = FindInScene("Terminal_Patio_Vicuna") != null;
            RectInt terminalRect = PlazaCompositionBuilder.TerminalTerrainReserveRect;
            int checkedBlocks = 0;
            foreach (var (origin, block) in CentralInteriors(roads, walks, water, trails))
            {
                int area = 0, coveredCells = 0, bare = 0;
                foreach (var c in block)
                {
                    if (hasTerminalPatio && terminalRect.Contains((Vector2Int)c)) continue;
                    area++;
                    if (shade.Contains(c)) coveredCells++;
                    if (!built.Contains(c) && !paving.HasTile(c)) bare++;
                }
                if (area == 0) continue;
                Assert.GreaterOrEqual(coveredCells * 2, area, $"Techo o copa en {origin}: {coveredCells}/{area}");
                Assert.LessOrEqual(bare * 5, area, $"Tierra en {origin}: {bare}/{area}");
                checkedBlocks++;
            }
            Assert.GreaterOrEqual(checkedBlocks, 35);
        }

        [Test]
        public void Manzanas3_TechosConcentradosEnPocosBloquesPorCuadra()
        {
            var city = SeedMinimalCityObjects();
            var roads = FindInScene("Tilemap_Roads").GetComponent<Tilemap>();
            var walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();
            var core = new RectInt(-100, -95, 310, 289);
            var land = new HashSet<Vector2Int>();
            var roofs = new HashSet<Vector2Int>();
            foreach (var p in core.allPositionsWithin)
                if (!roads.HasTile((Vector3Int)p) && !walks.HasTile((Vector3Int)p)) land.Add(p);

            // El Tilemap solo guarda el ancla. Las cajas contienen toda la huella.
            foreach (var box in city.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (!box.enabled || box.isTrigger ||
                    !box.name.StartsWith("Interior_tejado_manzana_", StringComparison.Ordinal)) continue;
                var min = Vector2Int.RoundToInt((Vector2)box.transform.position + box.offset - box.size * .5f);
                foreach (var p in new RectInt(min, Vector2Int.RoundToInt(box.size)).allPositionsWithin)
                    roofs.Add(p);
            }

            var directions = new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            var queue = new Queue<Vector2Int>();
            int Flood(Vector2Int start, HashSet<Vector2Int> remaining, Action<Vector2Int> visit)
            {
                remaining.Remove(start);
                queue.Enqueue(start);
                int area = 0;
                while (queue.Count > 0)
                {
                    var p = queue.Dequeue();
                    area++;
                    visit?.Invoke(p);
                    foreach (var dir in directions)
                        if (remaining.Remove(p + dir)) queue.Enqueue(p + dir);
                }
                return area;
            }

            int checkedBlocks = 0;
            var inner = new RectInt(core.x + 1, core.y + 1, core.width - 2, core.height - 2);
            foreach (var start in core.allPositionsWithin)
            {
                if (!land.Contains(start)) continue;
                bool closed = true;
                var tiles = new List<Vector2Int>();
                int area = Flood(start, land, p =>
                {
                    if (!inner.Contains(p)) closed = false;
                    if (roofs.Contains(p)) tiles.Add(p);
                });
                if (!closed || area < 120 || tiles.Count < 100) continue;
                var sizes = new List<int>();
                foreach (var p in tiles)
                    if (roofs.Contains(p)) sizes.Add(Flood(p, roofs, null));
                sizes.Sort((a, b) => b.CompareTo(a));
                // Cuatro costados y margen para reservas, talleres del Pueblito y veredas de dos casillas.
                Assert.LessOrEqual(sizes.Count, 10, $"Techos dispersos en {start}");
                int main = 0;
                for (int i = 0; i < Mathf.Min(4, sizes.Count); i++) main += sizes[i];
                // Con ocho anchos de casa distintos y la fachada dedicada del Hostal La Nana (VIC-039)
                // en la manzana (134, 102) (69,3 %), se exige 68 % en los cuatro costados principales.
                Assert.GreaterOrEqual(main * 100, tiles.Count * 68, $"Techos pequeños en {start}");
                checkedBlocks++;
            }
            Assert.GreaterOrEqual(checkedBlocks, 20);
        }

        [Test]
        public void Manzanas2_CoberturaPorCuadraYAccesoDesdeGabrielaMistral()
        {
            var legacy = new GameObject("00_World_Boundaries");
            SceneManager.MoveGameObjectToScene(legacy, _testScene);
            var wall = new GameObject("WorldBounds_North");
            wall.transform.SetParent(legacy.transform);
            wall.transform.position = new Vector3(38, 60.5f);
            wall.AddComponent<BoxCollider2D>().size = new Vector2(107, 2);
            var city = SeedMinimalCityObjects();
            Assert.IsFalse(wall.activeInHierarchy);
            Tilemap Map(string name) => FindInScene("Tilemap_" + name).GetComponent<Tilemap>();
            var roads = Map("Roads");
            var walks = Map("Sidewalks");
            var paving = Map("PavimentoPatios");
            var patios = Map("Patios");
            var water = Map("Water");
            var trails = Map("Trails");
            var core = new RectInt(-100, -95, 310, 289);
            var remaining = new HashSet<Vector3Int>();
            var covered = new HashSet<Vector3Int>();
            var reserved = new HashSet<Vector3Int>();
            var solids = new List<BoxCollider2D>();
            var counters = new List<Vector2Int>();
            var buildings = new HashSet<Vector3Int>();
            int roofs = 0;
            foreach (var box in city.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (!box.enabled || box.isTrigger) continue;
                solids.Add(box);
                bool module = box.name.StartsWith("Interior_", StringComparison.Ordinal);
                bool commercial = IsChacabucoCommercialObject(box.name);
                if (!module && !commercial &&
                    !box.name.StartsWith("Manzana_", StringComparison.Ordinal) &&
                    !box.name.StartsWith("POI_", StringComparison.Ordinal)) continue;
                Vector2 center = (Vector2)box.transform.position + box.offset;
                var min = Vector2Int.RoundToInt(center - box.size * .5f);
                if (module) Assert.IsTrue(patios.HasTile(Vector3Int.FloorToInt(center)), box.name);
                if (box.name.StartsWith("Interior_tejado_manzana_", StringComparison.Ordinal)) roofs++;
                if (box.name.StartsWith("Interior_puesto_", StringComparison.Ordinal))
                    counters.Add(new Vector2Int(Mathf.RoundToInt(center.x), min.y - 1));
                foreach (var p in new RectInt(min, Vector2Int.RoundToInt(box.size)).allPositionsWithin)
                {
                    var cell = (Vector3Int)p;
                    buildings.Add(cell);
                    if (!module) reserved.Add(cell);
                    else
                    {
                        Assert.IsFalse(roads.HasTile(cell) || walks.HasTile(cell), box.name);
                        Assert.IsTrue(covered.Add(cell), box.name);
                    }
                }
            }
            Assert.Greater(roofs, 100);
            Assert.AreEqual(5, counters.Count);
            var reachable = RunBfs(new Vector2Int(51, 56), solids, 36, 66, 56, 86);
            foreach (var counter in counters) Assert.IsTrue(reachable.Contains(counter), counter.ToString());
            for (int y = 57; y < 65; y++)
                Assert.IsTrue(reachable.Contains(new Vector2Int(51, y)), "Zaguán bloqueado en " + y);

            // MANZANAS4. Medir el solar completo, incluidas las fachadas y los patios.
            // Una cuadra solo embaldosada tampoco debe pasar.
            void CheckBlock(Vector2Int origin, int land, int bare, int occupied)
            {
                Assert.Greater(occupied, 0, $"Sin construcción en {origin}");
                Assert.LessOrEqual(100 * bare, 35 * land, $"Tierra en {origin}: {bare}/{land}");
            }
            bool hasTerminalPatio = FindInScene("Terminal_Patio_Vicuna") != null;
            RectInt terminalRect = PlazaCompositionBuilder.TerminalTerrainReserveRect;
            // Reconstruir las cuadras desde las capas finales, sin consultar el plan.
            foreach (var p in core.allPositionsWithin)
            {
                var c = (Vector3Int)p;
                if (roads.HasTile(c) || walks.HasTile(c))
                {
                    Assert.IsFalse(paving.HasTile(c) || patios.HasTile(c));
                    continue;
                }
                remaining.Add(c);
                if (paving.HasTile(c) || (hasTerminalPatio && terminalRect.Contains(p))) covered.Add(c);
                if (water.HasTile(c) || trails.HasTile(c) || new RectInt(26, 2, 61, 51).Contains(p) ||
                    (hasTerminalPatio && terminalRect.Contains(p)))
                    reserved.Add(c);
            }
            var queue = new Queue<Vector3Int>();
            var dirs = new[] { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };
            int blocks = 0;
            foreach (var p in core.allPositionsWithin)
            {
                if (!remaining.Remove((Vector3Int)p)) continue;
                queue.Enqueue((Vector3Int)p);
                int total = 0, area = 0, built = 0;
                int land = 0, bare = 0, occupied = 0;
                bool closed = true;
                while (queue.Count > 0)
                {
                    var c = queue.Dequeue();
                    total++;
                    if (!water.HasTile(c) && !trails.HasTile(c) && !new RectInt(26, 2, 61, 51).Contains((Vector2Int)c))
                    {
                        land++;
                        bool isTerminalPaved = hasTerminalPatio && terminalRect.Contains((Vector2Int)c);
                        if (buildings.Contains(c)) occupied++;
                        else if (!paving.HasTile(c) && !isTerminalPaved) bare++;
                    }
                    if (!reserved.Contains(c))
                    {
                        area++;
                        if (covered.Contains(c)) built++;
                    }
                    foreach (var dir in dirs)
                    {
                        var next = c + dir;
                        if (!core.Contains((Vector2Int)next)) closed = false;
                        else if (remaining.Remove(next)) queue.Enqueue(next);
                    }
                }
                if (!closed || total < 120 || land == 0) continue;
                if (ChacabucoCommercialStrip.Contains(p))
                {
                    Assert.Greater(occupied, 0, $"Franja comercial sin comercios en {p}");
                    Assert.AreEqual(0, bare, $"Tierra pelada en franja comercial {p}: {bare}/{land}");
                    continue;
                }
                CheckBlock(p, land, bare, occupied);
                if (area == 0) continue;
                Assert.GreaterOrEqual(4 * built, 3 * area, $"Manzana {p}: {built}/{area}");
                blocks++;
            }
            Assert.GreaterOrEqual(blocks, 35);
            // Las bandas de Baquedano siguen abiertas al este. Verificar cada una por separado.
            foreach (var (south, north) in new[] { (-85, -45), (-41, -2), (2, 53), (57, 129), (132, 190) })
            {
                var strip = new RectInt(200, south, 10, north - south);
                int land = 0, bare = 0, occupied = 0;
                foreach (var p in strip.allPositionsWithin)
                {
                    var c = (Vector3Int)p;
                    if (roads.HasTile(c) || walks.HasTile(c) || trails.HasTile(c) || water.HasTile(c)) continue;
                    land++;
                    if (buildings.Contains(c)) occupied++;
                    else if (!paving.HasTile(c)) bare++;
                }
                CheckBlock(strip.min, land, bare, occupied);
            }
        }

        [Test]
        public void Afueras1_CoberturaYRespetoDeVias()
        {
            var city = SeedMinimalCityObjects();
            var pb = PlazaCompositionBuilder.LoadVicunaTrama().meta.playable_bounds;
            var core = new RectInt(-100, -95, 310, 289);
            Tilemap Map(string id) => FindInScene("Tilemap_" + id).GetComponent<Tilemap>();
            var roads = Map("Roads");
            var walks = Map("Sidewalks");
            var water = Map("Water");
            var trails = Map("Trails");
            bool Protected(Vector3Int p) => roads.HasTile(p) || walks.HasTile(p) ||
                water.HasTile(p) || trails.HasTile(p);
            var covered = new HashSet<Vector3Int>();
            void Check(Vector3Int p)
            {
                if (core.Contains((Vector2Int)p) || Protected(p)) Assert.Fail("Invasión rural en " + p);
            }
            var fronts = Map("Manzanas");
            int homes = 0;
            foreach (var box in city.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (box.name != "Afueras_Solidos") continue;
                var center = box.transform.TransformPoint(box.offset);
                if (fronts.HasTile(Vector3Int.FloorToInt(center))) homes++;
                var min = (Vector2)box.transform.position + box.offset - box.size * .5f;
                foreach (var p in new RectInt(Vector2Int.RoundToInt(min), Vector2Int.RoundToInt(box.size)).allPositionsWithin)
                    Check((Vector3Int)p);
            }
            Assert.Greater(homes, 100, "Faltan casas en las afueras");
            var paths = Map("CaminosAgricolas");
            foreach (var p in paths.cellBounds.allPositionsWithin)
                if (paths.HasTile(p)) Check(p);
            // Medir el rectángulo dibujado, sin acreditar caminos ni huecos entre plantas.
            var fields = Map("Afueras");
            foreach (var p in fields.cellBounds.allPositionsWithin)
            {
                var sprite = fields.GetSprite(p);
                if (!sprite) continue;
                var m = fields.GetTransformMatrix(p);
                var corner = fields.GetCellCenterLocal(p) + m.MultiplyPoint3x4(-sprite.pivot / sprite.pixelsPerUnit);
                var size = m.MultiplyVector(sprite.rect.size / sprite.pixelsPerUnit);
                var rect = new RectInt(Vector2Int.RoundToInt(corner), Vector2Int.RoundToInt(size));
                foreach (var cell in rect.allPositionsWithin)
                {
                    Check((Vector3Int)cell);
                    covered.Add((Vector3Int)cell);
                }
            }
            int total = 0, bare = 0;
            for (int y = Mathf.CeilToInt(pb.min_y); y < Mathf.FloorToInt(pb.max_y); y++)
            for (int x = Mathf.CeilToInt(pb.min_x); x < Mathf.FloorToInt(pb.max_x); x++)
            {
                var p = new Vector3Int(x, y, 0);
                if (core.Contains((Vector2Int)p) || Protected(p)) continue;
                total++;
                if (!covered.Contains(p)) bare++;
            }
            Assert.Greater(total, 0);
            Assert.Less(bare / (float)total, .65f, $"Tierra sin cobertura vegetal o rural {bare}/{total}");
        }

        [Test]
        public void Manzanas1_FachadasSolidasFueraDeCalzadaYVereda()
        {
            var city = SeedMinimalCityObjects();
            var roads = FindInScene("Tilemap_Roads").GetComponent<Tilemap>();
            var walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();
            var fronts = FindInScene("Tilemap_Manzanas").GetComponent<Tilemap>();
            var occupied = new HashSet<Vector3Int>();
            int count = 0;
            var boxes = new List<BoxCollider2D>();
            foreach (var candidate in city.GetComponentsInChildren<BoxCollider2D>(true))
                if (candidate.name.StartsWith("Manzana_", StringComparison.Ordinal) ||
                    candidate.name.StartsWith("POI_", StringComparison.Ordinal) ||
                    candidate.name.StartsWith("Chacabuco_Jardinera_", StringComparison.Ordinal)) boxes.Add(candidate);
            foreach (var name in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
                boxes.Add(FindInScene(name).GetComponent<BoxCollider2D>());
            boxes.Add(FindInScene("RestaurantFacade").GetComponent<BoxCollider2D>());
            foreach (string landmarkName in new[]
            {
                "Store_Supermercado_Unimarc",
                "Store_Farmacia_Cruz_Verde",
                "Landmark_Casa_de_la_Cultura",
                "Landmark_Museo_Entomologico",
                "Store_BancoPatito_Vicuna"
            })
            {
                var go = FindInScene(landmarkName);
                if (go != null && go.GetComponent<BoxCollider2D>() != null)
                    boxes.Add(go.GetComponent<BoxCollider2D>());
            }
            foreach (var box in boxes)
            {
                Assert.IsTrue(box.enabled && !box.isTrigger, box.name);
                Vector2 center = (Vector2)box.transform.position + box.offset;
                Vector2 min = center - box.size * 0.5f;
                if (box.name.StartsWith("Manzana_", StringComparison.Ordinal))
                {
                    Assert.IsTrue(fronts.HasTile(Vector3Int.FloorToInt((Vector3)center)), box.name);
                    count++;
                }
                // Contar también la última media casilla del muro (53,5 a 58,5).
                int widthCells = box.name == "RestaurantFacade"
                    ? Mathf.CeilToInt(min.x + box.size.x) - Mathf.FloorToInt(min.x)
                    : Mathf.CeilToInt(box.size.x);
                int heightCells = Mathf.CeilToInt(box.size.y);
                int minCellX = Mathf.FloorToInt(min.x);
                int minCellY = Mathf.FloorToInt(min.y);
                for (int x = 0; x < widthCells; x++)
                    for (int y = 0; y < heightCells; y++)
                    {
                        var cell = new Vector3Int(minCellX + x, minCellY + y, 0);
                        Assert.IsFalse(roads.HasTile(cell) || walks.HasTile(cell), $"{box.name} pisa calle/vereda en {cell}");
                        Assert.IsTrue(occupied.Add(cell), $"{box.name} se solapa en {cell}");
                    }
            }
            Assert.Greater(count, 100);
            Assert.Greater(FindInScene("Tilemap_Patios").GetComponent<Tilemap>().GetUsedTilesCount(), 0);
            // Además del pasaje este, los dos lados del lote quedan libres para circular.
            RectInt passage = PlazaCompositionBuilder.ChacabucoEastPassageRect;
            for (int x = 26; x < 87; x++)
            {
                if (x >= passage.xMin && x < passage.xMax) continue;
                if (x == 52 || x == 59)
                {
                    for (int y = -12; y < -7; y++)
                        Assert.IsFalse(occupied.Contains(new Vector3Int(x, y, 0)), $"Paso lateral bloqueado en {x},{y}");
                    continue;
                }
                Assert.IsTrue(occupied.Contains(new Vector3Int(x, -10, 0)),
                    "Hueco frente a Chacabuco en X=" + x);
            }
        }

        [Test]
        public void ChacabucoYSitioTerminal_UsanCementoGrisSinTerracota()
        {
            SeedMinimalCityObjects();
            var paving = FindInScene("Tilemap_PavimentoPatios").GetComponent<Tilemap>();
            Assert.IsNotNull(paving);

            int chacabucoCement = 0;
            foreach (var p in new RectInt(26, -12, 61, 7).allPositionsWithin)
            {
                var cell = (Vector3Int)p;
                if (!paving.HasTile(cell)) continue;
                var sprite = paving.GetSprite(cell);
                Assert.IsNotNull(sprite, $"Tile sin sprite en franja Chacabuco {cell}");
                Assert.AreEqual("floor_cement_vicuna", sprite.name,
                    $"La franja comercial de Chacabuco debe usar floor_cement_vicuna en {cell}");
                Assert.AreEqual(Color.white, paving.GetColor(cell),
                    $"La franja comercial de Chacabuco no debe tener tinte terracota en {cell}");
                chacabucoCement++;
            }
            Assert.GreaterOrEqual(chacabucoCement, 300, "La franja comercial de Chacabuco debe quedar pavimentada con cemento gris.");

            GameObject terminalPatio = FindInScene("Terminal_Patio_Vicuna");
            if (terminalPatio != null)
            {
                SpriteRenderer pisoSr = null;
                foreach (var sr in terminalPatio.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr != null && sr.gameObject.name.EndsWith("_piso", StringComparison.OrdinalIgnoreCase))
                    {
                        pisoSr = sr;
                        break;
                    }
                }
                Assert.IsNotNull(pisoSr, "Terminal_Patio_Vicuna debe tener su pieza piso.");
                Assert.IsTrue(pisoSr.enabled && pisoSr.sprite != null, "La pieza piso del terminal debe tener dibujo.");
                float ox = PlazaCompositionBuilder.TerminalOriginX;
                float oy = PlazaCompositionBuilder.TerminalOriginY;
                Bounds pisoBounds = pisoSr.bounds;
                Assert.LessOrEqual(pisoBounds.min.x, ox + 0.05f, "La pieza piso debe cubrir el borde oeste del terreno.");
                Assert.LessOrEqual(pisoBounds.min.y, oy + 0.05f, "La pieza piso debe cubrir el borde sur del terreno.");
                Assert.GreaterOrEqual(pisoBounds.max.x, ox + 28f - 0.05f, "La pieza piso debe cubrir el borde este del terreno.");
                Assert.GreaterOrEqual(pisoBounds.max.y, oy + 21f - 0.05f, "La pieza piso debe cubrir el borde norte del terreno.");

                foreach (var p in new RectInt(57, -18, 28, 2).allPositionsWithin)
                {
                    var cell = (Vector3Int)p;
                    Assert.IsTrue(paving.HasTile(cell), $"Falta cemento gris sobre el terminal en {cell}");
                    var sprite = paving.GetSprite(cell);
                    Assert.IsNotNull(sprite, $"Tile sin sprite sobre el terminal en {cell}");
                    Assert.AreEqual("floor_cement_vicuna", sprite.name,
                        $"La franja sobre el terminal debe usar floor_cement_vicuna en {cell}");
                    Assert.AreEqual(Color.white, paving.GetColor(cell),
                        $"La franja sobre el terminal no debe tener tinte en {cell}");
                }
            }
            else
            {
                int terminalCement = 0;
                foreach (var p in new RectInt(74, -26, 10, 7).allPositionsWithin)
                {
                    var cell = (Vector3Int)p;
                    if (!paving.HasTile(cell)) continue;
                    var sprite = paving.GetSprite(cell);
                    Assert.IsNotNull(sprite, $"Tile sin sprite en sitio terminal {cell}");
                    Assert.AreEqual("floor_cement_vicuna", sprite.name,
                        $"El sitio chico cerca de (75, -20) debe usar floor_cement_vicuna en {cell}");
                    Assert.AreEqual(Color.white, paving.GetColor(cell),
                        $"El sitio chico cerca de (75, -20) no debe tener tinte terracota en {cell}");
                    terminalCement++;
                }
                Assert.Greater(terminalCement, 0, "El sitio chico cerca de (75, -20) debe tener pavimento de cemento gris.");
            }
        }

        [Test]
        public void ManzanasCentro_CasillaPegadaAVeredaSinPatio_UsaCementoGrisEnSueloBase()
        {
            SeedMinimalCityObjects();
            Tilemap Map(string name) => FindInScene("Tilemap_" + name).GetComponent<Tilemap>();
            var ground = Map("GroundBase");
            var roads = Map("Roads");
            var walks = Map("Sidewalks");
            var water = Map("Water");
            var trails = Map("Trails");
            var soil = Map("TierraPatios");

            RectInt centro = CiudadSecciones.LimitesCentro;
            int plazaMinX = Mathf.FloorToInt(PlazaCompositionBuilder.PlazaV3MinX);
            int plazaMaxX = Mathf.CeilToInt(PlazaCompositionBuilder.PlazaV3MaxX);
            int plazaMinY = Mathf.FloorToInt(PlazaCompositionBuilder.PlazaV3MinY);
            int plazaMaxY = Mathf.CeilToInt(PlazaCompositionBuilder.PlazaV3MaxY);
            Vector3Int[] dirs = { Vector3Int.up, Vector3Int.down, Vector3Int.left, Vector3Int.right };

            int checkedCells = 0;
            foreach (var p in centro.allPositionsWithin)
            {
                var cell = (Vector3Int)p;
                if (roads.HasTile(cell) || walks.HasTile(cell) || water.HasTile(cell) || trails.HasTile(cell))
                    continue;
                if (p.x >= plazaMinX && p.x <= plazaMaxX && p.y >= plazaMinY && p.y <= plazaMaxY)
                    continue;
                if (soil.HasTile(cell))
                    continue;

                bool touchesSidewalk = false;
                for (int d = 0; d < 4; d++)
                {
                    if (walks.HasTile(cell + dirs[d]))
                    {
                        touchesSidewalk = true;
                        break;
                    }
                }
                if (!touchesSidewalk) continue;

                Sprite sp = ground.GetSprite(cell);
                Assert.IsNotNull(sp, $"Falta sprite en Tilemap_GroundBase en {cell}");
                Assert.AreEqual("floor_cement_vicuna", sp.name,
                    $"Casilla de manzana pegada a vereda sin patio debe usar floor_cement_vicuna en {cell}");
                checkedCells++;
            }
            Assert.Greater(checkedCells, 0, "Debe verificarse al menos una casilla de manzana pegada a vereda en LimitesCentro.");
        }
    }
}
#endif
