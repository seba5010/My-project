#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.EditorTools;
using VillaDelChef.NPC;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para CIUDAD_233 (PlazaCompositionBuilder.CiudadViva):
    /// - Puntas sueltas dentro del límite, unión <= 6 casillas, poda < 10 casillas y filtros de misma calle.
    /// - Nuevos lugares (EXT-CAFE en pasaje 3x, EXT-ASPAHAY en Gabriela Mistral 180, EventoChalla 12x8)
    ///   alcanzables caminando desde la plaza y presentes en city_map.json.
    /// - Función pura y determinista de lotes por manzana sin solapes, sin pisar calles,
    ///   cubriendo todas las fachadas actuales y respetando el paso libre de vereda.
    /// - Tope de objetos (<= 300) y elementos protegidos sin moverse.
    /// </summary>
    [Category("VDC_CIUDAD_233")]
    public sealed class CiudadVivaEditModeTests
    {
        private Scene _testScene;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("CiudadViva");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);
        }

        [TearDown]
        public void TearDown()
        {
            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);
        }

        private GameObject SeedCity()
        {
            GameObject memorial = new GameObject("Memorial_Plaza_Reviewed_Override");
            SceneManager.MoveGameObjectToScene(memorial, _testScene);
            memorial.AddComponent<SpriteRenderer>();

            GameObject torre = new GameObject("Landmark_Torre_Bauer");
            SceneManager.MoveGameObjectToScene(torre, _testScene);
            torre.AddComponent<SpriteRenderer>();

            foreach (string name in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
            {
                GameObject tienda = new GameObject(name);
                SceneManager.MoveGameObjectToScene(tienda, _testScene);
                tienda.AddComponent<SpriteRenderer>();
            }

            return PlazaCompositionBuilder.BuildVicunaCity2026InScene(_testScene);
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

        private GameObject FindByPrefix(string prefix)
        {
            GameObject[] roots = _testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Transform[] ts = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < ts.Length; i++)
                {
                    if (ts[i].name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                        return ts[i].gameObject;
                }
            }
            return null;
        }

        [Test]
        public void PuntasSueltas_DentroDelLimite_Y_FiltroMismaCalle()
        {
            // 1. Prueba pura de filtro de pasaje de tierra que vuelve a la misma calle
            var pavedNodesByStreet = new Dictionary<Vector2, string>
            {
                { new Vector2(10f, 10f), "Alameda Las Delicias" },
                { new Vector2(40f, 10f), "Alameda Las Delicias" },
                { new Vector2(40f, 50f), "Arturo Prat" }
            };

            var sameStreetLoop = new PlazaCompositionBuilder.TramaStreet
            {
                id = "loop_1",
                name = "",
                highway = "service",
                points = new[]
                {
                    new PlazaCompositionBuilder.TramaPoint { x = 10f, y = 10f },
                    new PlazaCompositionBuilder.TramaPoint { x = 25f, y = 16f },
                    new PlazaCompositionBuilder.TramaPoint { x = 40f, y = 10f }
                }
            };
            var crossStreetLink = new PlazaCompositionBuilder.TramaStreet
            {
                id = "link_1",
                name = "",
                highway = "service",
                points = new[]
                {
                    new PlazaCompositionBuilder.TramaPoint { x = 40f, y = 10f },
                    new PlazaCompositionBuilder.TramaPoint { x = 40f, y = 50f }
                }
            };

            Vector2 Identity(PlazaCompositionBuilder.TramaPoint p) => new Vector2(p.x, p.y);
            Assert.IsTrue(PlazaCompositionBuilder.IsSameStreetDirtLoop(sameStreetLoop, Identity, pavedNodesByStreet));
            Assert.IsFalse(PlazaCompositionBuilder.IsSameStreetDirtLoop(crossStreetLink, Identity, pavedNodesByStreet));

            // 2. Prueba en escena: las puntas largas de calles en Tilemap_Roads quedan dentro de world_bounds
            GameObject cityRoot = SeedCity();
            Assert.IsNotNull(cityRoot);

            var trama = PlazaCompositionBuilder.LoadVicunaTrama();
            var wb = trama.meta.world_bounds;
            Tilemap roadMap = FindInScene("Tilemap_Roads")?.GetComponent<Tilemap>();
            Assert.IsNotNull(roadMap);

            foreach (Vector3Int pos in roadMap.cellBounds.allPositionsWithin)
            {
                if (!roadMap.HasTile(pos)) continue;
                Assert.GreaterOrEqual(pos.x, Mathf.FloorToInt(wb.min_x) - 4);
                Assert.LessOrEqual(pos.x, Mathf.CeilToInt(wb.max_x) + 4);
                Assert.GreaterOrEqual(pos.y, Mathf.FloorToInt(wb.min_y) - 4);
                Assert.LessOrEqual(pos.y, Mathf.CeilToInt(wb.max_y) + 4);
            }
        }

        [Test]
        public void LugaresNuevos_Existen_AlcanzablesDesdePlaza_Y_EnMapaTelefono()
        {
            GameObject cityRoot = SeedCity();
            Assert.IsNotNull(cityRoot);

            // 1. Verificar EXT-CAFE y EXT-ASPAHAY en escena con marcador TODO_ARTE limpio
            GameObject cafe = FindByPrefix("POI_ext_cafe_");
            Assert.IsNotNull(cafe, "Debe existir EXT-CAFE (Tienda Escondida del Café).");
            Assert.That(Vector2.Distance(cafe.transform.position, new Vector2(72f, 180f)), Is.LessThanOrEqualTo(30f),
                "EXT-CAFE debe estar a una cuadra o menos del Hospital (72, 180).");
            Transform cafeTodo = cafe.transform.Find("TODO_ARTE_fachada_ext_cafe");
            Assert.IsNotNull(cafeTodo);
            Assert.IsNull(cafeTodo.GetComponent<SpriteRenderer>());
            Assert.IsNull(cafeTodo.GetComponent<Collider2D>());

            GameObject aspahay = FindByPrefix("POI_ext_aspahay_");
            Assert.IsNotNull(aspahay, "Debe existir EXT-ASPAHAY (Hostal Aspahay).");
            Assert.Less(aspahay.transform.position.x, PlazaCompositionBuilder.PlazaV3MinX,
                "EXT-ASPAHAY debe estar al oeste de la plaza.");
            Assert.That(Mathf.Abs(aspahay.transform.position.y - 54.5f), Is.LessThanOrEqualTo(14f),
                "EXT-ASPAHAY debe estar sobre Gabriela Mistral.");
            Transform aspahayTodo = aspahay.transform.Find("TODO_ARTE_fachada_ext_aspahay");
            Assert.IsNotNull(aspahayTodo);
            Assert.IsNull(aspahayTodo.GetComponent<SpriteRenderer>());

            // 2. Verificar EventoChalla dentro de la plaza, 12x8, sin colisionadores y sin solapar obstáculos
            GameObject challa = FindInScene("EventoChalla");
            Assert.IsNotNull(challa, "Debe existir el objeto vacío EventoChalla.");
            Assert.AreEqual(0, challa.GetComponents<Collider2D>().Length, "EventoChalla no debe tener colisionadores.");
            Assert.That(challa.transform.localScale.x, Is.EqualTo(12f).Within(0.01f));
            Assert.That(challa.transform.localScale.y, Is.EqualTo(8f).Within(0.01f));
            Assert.GreaterOrEqual(challa.transform.position.x - 6f, PlazaCompositionBuilder.PlazaV3MinX);
            Assert.LessOrEqual(challa.transform.position.x + 6f, PlazaCompositionBuilder.PlazaV3MaxX);
            Assert.GreaterOrEqual(challa.transform.position.y - 4f, PlazaCompositionBuilder.PlazaV3MinY);
            Assert.LessOrEqual(challa.transform.position.y + 4f, PlazaCompositionBuilder.PlazaV3MaxY);

            // 3. Verificar BFS caminable desde la Plaza (56, 51) hacia EXT-CAFE (pasaje 3x en X:58..60) y EXT-ASPAHAY
            List<BoxCollider2D> solids = new List<BoxCollider2D>();
            foreach (var box in cityRoot.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (box != null && box.enabled && !box.isTrigger)
                    solids.Add(box);
            }
            var blocked = BuildBlockedCells(solids, 0.35f);
            var reachable = RunBfs(new Vector2Int(56, 50), blocked, -100, 120, -20, 200);

            // Pasaje peatonal de 3 casillas hacia EXT-CAFE (X: 58, 59, 60) en Y=180..186
            Assert.IsTrue(reachable.Contains(new Vector2Int(59, 177)),
                "El pasaje peatonal de EXT-CAFE debe ser alcanzable caminando desde la plaza.");
            Assert.IsFalse(blocked.Contains(new Vector2Int(58, 180)) ||
                           blocked.Contains(new Vector2Int(59, 180)) ||
                           blocked.Contains(new Vector2Int(60, 180)),
                "El pasaje peatonal de EXT-CAFE debe tener 3 casillas libres de ancho.");

            // Vereda frente a EXT-ASPAHAY en Gabriela Mistral
            Vector2Int aspahayDoor = new Vector2Int(
                Mathf.RoundToInt(aspahay.transform.position.x),
                Mathf.RoundToInt(aspahay.transform.position.y) - 4);
            bool reachedAspahay = false;
            for (int dx = -4; dx <= 4 && !reachedAspahay; dx++)
                for (int dy = -4; dy <= 4 && !reachedAspahay; dy++)
                    if (reachable.Contains(new Vector2Int(aspahayDoor.x + dx, aspahayDoor.y + dy)))
                        reachedAspahay = true;
            Assert.IsTrue(reachedAspahay, "EXT-ASPAHAY debe ser alcanzable caminando desde la plaza.");

            // 4. Verificar que ambos existen en city_map.json del teléfono
            TextAsset cityMapAsset = Resources.Load<TextAsset>("Urban/Vicuna2026/city_map");
            Assert.IsNotNull(cityMapAsset);
            Assert.IsTrue(cityMapAsset.text.Contains("\"EXT-CAFE\""), "Falta EXT-CAFE en city_map.json.");
            Assert.IsTrue(cityMapAsset.text.Contains("Tienda Escondida del Café"), "Falta nombre de EXT-CAFE en city_map.json.");
            Assert.IsTrue(cityMapAsset.text.Contains("\"EXT-ASPAHAY\""), "Falta EXT-ASPAHAY en city_map.json.");
            Assert.IsTrue(cityMapAsset.text.Contains("Hostal Aspahay"), "Falta nombre de EXT-ASPAHAY en city_map.json.");
        }

        [Test]
        public void LotesPorManzana_Deterministas_SinSolapes_SinCalles_CubrenFachadas_Y_VeredaLibre()
        {
            var trama = PlazaCompositionBuilder.LoadVicunaTrama();
            var planA = PlazaCompositionBuilder.ComputeCiudadVivaBlockPlansPure(trama);
            var planB = PlazaCompositionBuilder.ComputeCiudadVivaBlockPlansPure(trama);

            Assert.GreaterOrEqual(planA.Count, 35, "Debe haber al menos 35 manzanas en el casco.");
            Assert.AreEqual(planA.Count, planB.Count, "La función de lotes debe ser determinista.");

            // Verificar determinismo y reglas por manzana
            var allLotCells = new HashSet<Vector2Int>();
            for (int b = 0; b < planA.Count; b++)
            {
                var a = planA[b];
                var c = planB[b];
                Assert.AreEqual(a.BlockId, c.BlockId);
                Assert.AreEqual(a.CenterFreeRect, c.CenterFreeRect);
                Assert.AreEqual(a.Lots.Count, c.Lots.Count);

                var blockLotCells = new HashSet<Vector2Int>();
                for (int i = 0; i < a.Lots.Count; i++)
                {
                    Assert.AreEqual(a.Lots[i].Rect, c.Lots[i].Rect);
                    Assert.AreEqual(a.Lots[i].StreetSide, c.Lots[i].StreetSide);
                    Assert.AreEqual(a.Lots[i].FrontageWidth, c.Lots[i].FrontageWidth);
                    Assert.AreEqual(a.Lots[i].PoiId, c.Lots[i].PoiId);
                    Assert.Greater(a.Lots[i].FrontageWidth, 0);

                    foreach (Vector2Int cell in a.Lots[i].Rect.allPositionsWithin)
                    {
                        Assert.IsTrue(blockLotCells.Add(cell),
                            $"Solape entre lotes en {a.BlockId} celda {cell}.");
                        allLotCells.Add(cell);
                    }

                    if (a.CenterFreeRect.width > 0 && a.CenterFreeRect.height > 0)
                    {
                        Assert.IsFalse(a.Lots[i].Rect.Overlaps(a.CenterFreeRect),
                            $"El rectángulo libre central pisa un lote en {a.BlockId}.");
                    }
                }
            }

            // Verificar contra la escena construida: ningún lote pisa calles ni veredas, y todas las fachadas actuales están cubiertas
            GameObject cityRoot = SeedCity();
            Tilemap roads = FindInScene("Tilemap_Roads").GetComponent<Tilemap>();
            Tilemap walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();

            foreach (Vector2Int cell in allLotCells)
            {
                var c3 = (Vector3Int)cell;
                Assert.IsFalse(roads.HasTile(c3), $"Lote pisa calzada en {cell}.");
                Assert.IsFalse(walks.HasTile(c3), $"Lote pisa vereda en {cell}.");
            }

            // Todas las fachadas actuales (Manzana_*) en la zona de manzanas deben estar cubiertas por algún lote
            int checkedFacades = 0;
            foreach (BoxCollider2D box in cityRoot.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (!box.enabled || box.isTrigger) continue;
                if (!box.name.StartsWith("Manzana_", StringComparison.Ordinal)) continue;
                // Las dos casas de relleno de Chacabuco van en la franja comercial reservada, fuera de los lotes calculados.
                if (box.name.StartsWith("Manzana_Chacabuco_", StringComparison.Ordinal)) continue;
                Vector2Int centerCell = Vector2Int.FloorToInt((Vector2)box.transform.position + box.offset);
                Assert.IsTrue(allLotCells.Contains(centerCell),
                    $"Fachada {box.name} en {centerCell} no está cubierta por los lotes calculados.");
                checkedFacades++;
            }
            Assert.Greater(checkedFacades, 100);

            // Paso libre de vereda respetado: ninguna vereda tiene colisionador sólido de manzana/POI
            var solidBoxes = new List<BoxCollider2D>();
            foreach (BoxCollider2D box in cityRoot.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (box.enabled && !box.isTrigger &&
                    (box.name.StartsWith("Manzana_", StringComparison.Ordinal) ||
                     box.name.StartsWith("POI_", StringComparison.Ordinal)))
                {
                    solidBoxes.Add(box);
                }
            }
            foreach (BoxCollider2D box in solidBoxes)
            {
                Vector2 center = (Vector2)box.transform.position + box.offset;
                Vector2 min = center - box.size * 0.5f;
                for (int x = 0; x < Mathf.RoundToInt(box.size.x); x++)
                    for (int y = 0; y < Mathf.RoundToInt(box.size.y); y++)
                    {
                        var cell = new Vector3Int(Mathf.RoundToInt(min.x) + x, Mathf.RoundToInt(min.y) + y, 0);
                        Assert.IsFalse(walks.HasTile(cell), $"El edificio {box.name} invade la vereda en {cell}.");
                    }
            }
        }

        [Test]
        public void TopeDeObjetos_Y_ProtegidosSinMoverse()
        {
            GameObject cityRoot = SeedCity();
            Assert.IsNotNull(cityRoot);

            // 1. Tope de objetos agregados por CIUDAD_233 <= 300
            int ciudadVivaObjects = 0;
            foreach (Transform t in cityRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.StartsWith("POI_ext_cafe", StringComparison.OrdinalIgnoreCase) ||
                    t.name.StartsWith("POI_ext_aspahay", StringComparison.OrdinalIgnoreCase) ||
                    t.name == "EventoChalla" ||
                    t.name == "TODO_ARTE_fachada_ext_cafe" ||
                    t.name == "TODO_ARTE_fachada_ext_aspahay")
                {
                    ciudadVivaObjects++;
                }
            }
            Assert.LessOrEqual(ciudadVivaObjects, 300);
            Assert.GreaterOrEqual(ciudadVivaObjects, 3);

            // 2. Protegidos sin moverse
            GameObject memorial = FindInScene("Memorial_Plaza_Reviewed_Override");
            Assert.IsNotNull(memorial);
            Assert.That(memorial.transform.position.x, Is.EqualTo(56f).Within(0.05f));
            Assert.That(memorial.transform.position.y, Is.EqualTo(27f).Within(0.05f));

            GameObject torre = FindInScene("Landmark_Torre_Bauer");
            Assert.IsNotNull(torre);
            Assert.That(torre.transform.position.x, Is.EqualTo(PlazaCompositionBuilder.City2026TorreBauerPosition.x).Within(0.05f));
            Assert.That(torre.transform.position.y, Is.EqualTo(PlazaCompositionBuilder.City2026TorreBauerPosition.y).Within(0.05f));

            GameObject escenario = FindInScene("Decor_Escenario_Plaza_Mistral");
            Assert.IsNotNull(escenario);
            Assert.That(escenario.transform.position.x, Is.EqualTo(56f).Within(0.05f));
            Assert.That(escenario.transform.position.y, Is.EqualTo(6f).Within(0.05f));

            Assert.IsNotNull(FindInScene("WorldBounds_North"));
            Assert.IsNotNull(FindInScene("WorldBounds_South"));
            Assert.IsNotNull(FindInScene("WorldBounds_East"));
            Assert.IsNotNull(FindInScene("WorldBounds_West"));
        }

        [Test]
        public void BancoPatito_NombreEnMapaYTrama_SinBancoEstado()
        {
            TextAsset cityMapAsset = Resources.Load<TextAsset>("Urban/Vicuna2026/city_map");
            Assert.IsNotNull(cityMapAsset);
            Assert.IsFalse(cityMapAsset.text.Contains("BancoEstado", StringComparison.OrdinalIgnoreCase),
                "city_map.json no debe contener BancoEstado.");
            Assert.IsFalse(cityMapAsset.text.Contains("Banco Estado", StringComparison.OrdinalIgnoreCase),
                "city_map.json no debe contener Banco Estado.");
            Assert.IsTrue(cityMapAsset.text.Contains("\"VIC-021\""), "Falta VIC-021 en city_map.json.");
            Assert.IsTrue(cityMapAsset.text.Contains("Banco Patito"), "VIC-021 debe llamarse Banco Patito en city_map.json.");

            var trama = PlazaCompositionBuilder.LoadVicunaTrama();
            Assert.IsNotNull(trama.pois);
            PlazaCompositionBuilder.TramaPoi poi21 = Array.Find(trama.pois, p => p != null && p.id == "VIC-021");
            Assert.IsNotNull(poi21, "Falta VIC-021 en vicuna_trama.json.");
            Assert.IsTrue(poi21.name.Contains("Banco Patito", StringComparison.Ordinal),
                "VIC-021 debe llamarse Banco Patito en vicuna_trama.json.");
            Assert.IsFalse(poi21.name.Contains("BancoEstado", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(poi21.name.Contains("Banco Estado", StringComparison.OrdinalIgnoreCase));

            Assert.IsNotNull(trama.buildings);
            PlazaCompositionBuilder.TramaBuilding bldg = Array.Find(trama.buildings, b => b != null && b.id == "bldg_738663727");
            Assert.IsNotNull(bldg, "Falta bldg_738663727 en vicuna_trama.json.");
            Assert.IsTrue(bldg.name.Contains("Banco Patito", StringComparison.Ordinal),
                "bldg_738663727 debe llamarse Banco Patito en vicuna_trama.json.");
            Assert.IsFalse(bldg.name.Contains("BancoEstado", StringComparison.OrdinalIgnoreCase));
            Assert.IsFalse(bldg.name.Contains("Banco Estado", StringComparison.OrdinalIgnoreCase));
        }

        [Test]
        public void BancoPatito_TrasConstruir_UnSoloObjeto_ConLetreroYAlSurDeChacabuco()
        {
            GameObject cityRoot = SeedCity();
            Assert.IsNotNull(cityRoot);

            List<GameObject> patitoObjects = new List<GameObject>();
            List<GameObject> estadoObjects = new List<GameObject>();
            CollectBancoObjects(_testScene, patitoObjects, estadoObjects);

            Assert.AreEqual(1, patitoObjects.Count, "Debe haber exactamente un Store_BancoPatito_Vicuna.");
            Assert.AreEqual(0, estadoObjects.Count, "No debe quedar ningun objeto con BancoEstado en el nombre.");

            GameObject bank = patitoObjects[0];
            SpriteRenderer facadeSr = bank.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(facadeSr);
            Assert.IsNotNull(facadeSr.sprite);
            Assert.AreEqual("facade_banco_patito_vicuna", facadeSr.sprite.name);

            Assert.IsNull(bank.transform.Find("Letrero_BancoPatito"), "Letrero_BancoPatito no debe existir con la fachada propia.");

            BoxCollider2D bankCol = bank.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(bankCol, "Store_BancoPatito_Vicuna debe tener BoxCollider2D.");
            Assert.IsTrue(bankCol.enabled && !bankCol.isTrigger, "El colisionador del banco debe ser solido.");
            Assert.That(bankCol.size.x, Is.EqualTo(8f).Within(0.01f), "El colisionador del banco debe medir 8 de ancho.");
            Assert.That(bankCol.size.y, Is.EqualTo(6f).Within(0.01f), "El colisionador del banco debe medir 6 de alto.");
            Assert.That(bank.transform.position.x, Is.EqualTo(75f).Within(0.01f), "El banco debe centrarse en X=75 (celdas 71..78).");
            Assert.That(bank.transform.position.y, Is.EqualTo(-9f).Within(0.01f), "El banco debe centrarse en Y=-9 (celdas -12..-7).");

            Assert.Less(bank.transform.position.y, -0.5f, "El banco debe quedar al sur de Calle Chacabuco.");
            Assert.IsNull(bank.transform.Find("TODO_ARTE_fachada_vic_021_banco_patito_chacabuco_384"));
            Assert.IsNull(bank.transform.Find("TODO_ARTE_fachada_vic_021_bancoestado_chacabuco_384"));
        }

        [Test]
        public void BancoPatito_PartiendoDeNombreViejo_RenombraYEsIdempotente()
        {
            GameObject oldBank = new GameObject("Store_BancoEstado_Vicuna");
            SceneManager.MoveGameObjectToScene(oldBank, _testScene);
            oldBank.AddComponent<SpriteRenderer>();
            GameObject oldMarker = new GameObject("TODO_ARTE_fachada_vic_021_bancoestado_chacabuco_384");
            oldMarker.transform.SetParent(oldBank.transform, false);
            GameObject oldSign = new GameObject("Letrero_BancoPatito");
            oldSign.transform.SetParent(oldBank.transform, false);

            SeedCity();
            PlazaCompositionBuilder.BuildVicunaCity2026InScene(_testScene);

            List<GameObject> patitoObjects = new List<GameObject>();
            List<GameObject> estadoObjects = new List<GameObject>();
            CollectBancoObjects(_testScene, patitoObjects, estadoObjects);

            Assert.AreEqual(1, patitoObjects.Count, "Construir dos veces desde nombre viejo debe dejar exactamente un banco.");
            Assert.AreEqual(0, estadoObjects.Count, "No debe quedar ningun objeto con BancoEstado en el nombre.");

            GameObject bank = patitoObjects[0];
            Assert.IsNull(bank.transform.Find("Letrero_BancoPatito"), "El constructor debe eliminar Letrero_BancoPatito si existia.");
            Assert.IsNull(bank.transform.Find("TODO_ARTE_fachada_vic_021_bancoestado_chacabuco_384"));
            Assert.IsNull(bank.transform.Find("TODO_ARTE_fachada_vic_021_banco_patito_chacabuco_384"));
            Assert.AreEqual("facade_banco_patito_vicuna", bank.GetComponent<SpriteRenderer>().sprite.name);
        }

        [Test]
        public void BancoPatito_SeisVariantesEnResources_Miden128x96_Y_16PPU()
        {
            string[] variants =
            {
                "Exterior/facade_banco_patito_vicuna",
                "Exterior/facade_banco_patito_vicuna_dawn",
                "Exterior/facade_banco_patito_vicuna_sunset",
                "Exterior/facade_banco_patito_vicuna_night",
                "Exterior/facade_banco_patito_vicuna_night_lit",
                "Exterior/facade_banco_patito_vicuna_night_unlit"
            };

            foreach (string resPath in variants)
            {
                Sprite sp = Resources.Load<Sprite>(resPath);
                Assert.IsNotNull(sp, $"Falta variante en Resources: {resPath}");
                Assert.That(sp.rect.width, Is.EqualTo(128f).Within(0.01f), $"Ancho inesperado en {resPath}");
                Assert.That(sp.rect.height, Is.EqualTo(96f).Within(0.01f), $"Alto inesperado en {resPath}");
                Assert.That(sp.pixelsPerUnit, Is.EqualTo(16f).Within(0.01f), $"PPU inesperado en {resPath}");
            }
        }

        [Test]
        public void BancoPatito_ControladorEncuentraVariantes_YCambiaSegunHorario()
        {
            SeedCity();
            GameObject bank = FindInScene("Store_BancoPatito_Vicuna");
            Assert.IsNotNull(bank);

            SpriteRenderer sr = bank.GetComponent<SpriteRenderer>();
            WindowLightController controller = bank.GetComponent<WindowLightController>();
            Assert.IsNotNull(sr);
            Assert.IsNotNull(controller, "El banco debe tener WindowLightController para el ciclo horario.");
            Assert.IsNull(bank.GetComponent<VillaDelChef.Environment.NightVariantController>(),
                "No debe quedar NightVariantController compitiendo con WindowLightController.");

            Assert.IsNotNull(controller.dayFacade, "Falta dayFacade en WindowLightController del banco.");
            Assert.IsNotNull(controller.dawnFacade, "Falta dawnFacade en WindowLightController del banco.");
            Assert.IsNotNull(controller.sunsetFacade, "Falta sunsetFacade en WindowLightController del banco.");
            Assert.IsNotNull(controller.nightLitFacade, "Falta nightLitFacade en WindowLightController del banco.");
            Assert.IsNotNull(controller.nightUnlitFacade, "Falta nightUnlitFacade en WindowLightController del banco.");

            controller.UpdateFacadeState(12f);
            Assert.AreSame(controller.dayFacade, sr.sprite, "A las 12:00 debe mostrar dayFacade.");
            controller.UpdateFacadeState(6.5f);
            Assert.AreSame(controller.dawnFacade, sr.sprite, "A las 06:30 debe mostrar dawnFacade.");
            controller.UpdateFacadeState(19f);
            Assert.AreSame(controller.sunsetFacade, sr.sprite, "A las 19:00 debe mostrar sunsetFacade.");
            controller.UpdateFacadeState(21.5f);
            Assert.AreSame(controller.nightLitFacade, sr.sprite, "A las 21:30 debe mostrar nightLitFacade.");
            controller.UpdateFacadeState(1f);
            Assert.AreSame(controller.nightUnlitFacade, sr.sprite, "A las 01:00 debe mostrar nightUnlitFacade.");
        }

        [Test]
        public void BancoPatito_FrenteYPuerta_PasoLibreHastaChacabuco()
        {
            SeedCity();
            Tilemap walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();
            Tilemap roads = FindInScene("Tilemap_Roads").GetComponent<Tilemap>();

            var solidBoxes = new List<BoxCollider2D>();
            foreach (BoxCollider2D box in CollectAllColliders(_testScene))
            {
                if (box != null && box.enabled && !box.isTrigger)
                    solidBoxes.Add(box);
            }
            HashSet<Vector2Int> blocked = BuildBlockedCells(solidBoxes, 0.30f);

            for (int x = 15; x <= 90; x++)
                for (int y = -20; y <= 25; y++)
                {
                    var c3 = new Vector3Int(x, y, 0);
                    if (!walks.HasTile(c3) && !roads.HasTile(c3))
                        blocked.Add(new Vector2Int(x, y));
                }

            HashSet<Vector2Int> reachable = RunBfs(new Vector2Int(56, -4), blocked, 15, 90, -20, 25);

            // Puerta de vidrio centrada en x = 62 px desde la izquierda (x = 74.875, base en Y = -12 -> frente en Y = -13)
            Assert.IsTrue(reachable.Contains(new Vector2Int(74, -13)) || reachable.Contains(new Vector2Int(75, -13)),
                "El frente de la puerta del Banco Patito (Y=-13, X=74..75) debe ser alcanzable caminando desde Chacabuco.");
        }

        [Test]
        public void BancoPatito_TieneUnaSolaPuerta_Y_RetornoFueraDeColisionadores()
        {
            SeedCity();
            // Rearmar la ciudad debe ser idempotente y no duplicar la puerta
            PlazaCompositionBuilder.BuildVicunaCity2026InScene(_testScene);

            GameObject bank = FindInScene("Store_BancoPatito_Vicuna");
            Assert.IsNotNull(bank, "Debe existir Store_BancoPatito_Vicuna.");

            ShopDoorTrigger[] doors = bank.GetComponentsInChildren<ShopDoorTrigger>(true);
            Assert.AreEqual(1, doors.Length, "El Banco Patito debe tener exactamente una puerta.");

            ShopDoorTrigger door = doors[0];
            Assert.AreEqual("banco_patito", door.shopID);
            Assert.AreEqual("Banco Patito", door.shopName);
            Assert.IsTrue(string.IsNullOrEmpty(door.npcID), "El Banco Patito no debe tener vendedor.");

            BoxCollider2D trigCol = door.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(trigCol);
            Assert.IsTrue(trigCol.enabled && trigCol.isTrigger);

            Vector3 returnPos = (door.transform.parent != null ? door.transform.parent.position : door.transform.position) + door.returnOffset;
            List<BoxCollider2D> allColliders = CollectAllColliders(_testScene);
            foreach (BoxCollider2D col in allColliders)
            {
                if (col == null || !col.enabled) continue;
                Assert.IsFalse(col.bounds.Contains(returnPos),
                    $"El punto de regreso {returnPos} no debe caer dentro del colisionador '{col.name}'.");
            }
        }

        private static void CollectBancoObjects(Scene scene, List<GameObject> patito, List<GameObject> estado)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                Transform[] ts = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < ts.Length; i++)
                {
                    if (ts[i] == null) continue;
                    string n = ts[i].name;
                    if (string.Equals(n, "Store_BancoPatito_Vicuna", StringComparison.Ordinal))
                        patito.Add(ts[i].gameObject);
                    if (n.IndexOf("BancoEstado", StringComparison.OrdinalIgnoreCase) >= 0)
                        estado.Add(ts[i].gameObject);
                }
            }
        }

        private static HashSet<Vector2Int> BuildBlockedCells(List<BoxCollider2D> colliders, float radius)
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

        private static HashSet<Vector2Int> RunBfs(
            Vector2Int start,
            HashSet<Vector2Int> blocked,
            int minX, int maxX, int minY, int maxY)
        {
            var visited = new HashSet<Vector2Int>();
            var q = new Queue<Vector2Int>();
            visited.Add(start);
            q.Enqueue(start);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Vector2Int next = cur + dirs[d];
                    if (next.x < minX || next.x > maxX || next.y < minY || next.y > maxY) continue;
                    if (visited.Contains(next) || blocked.Contains(next)) continue;
                    visited.Add(next);
                    q.Enqueue(next);
                }
            }

            return visited;
        }

        [Test]
        public void Tiendas_PuertasEnBordeInferior_SinDibujoDuplicado_Y_AlcanzablesPorVereda()
        {
            SeedCity();
            Tilemap walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();
            Tilemap roads = FindInScene("Tilemap_Roads").GetComponent<Tilemap>();

            var solidBoxes = new List<BoxCollider2D>();
            foreach (BoxCollider2D box in _testScene.GetRootGameObjects()[0].scene.GetRootGameObjects().Length > 0
                ? CollectAllColliders(_testScene) : new List<BoxCollider2D>())
            {
                if (box != null && box.enabled && !box.isTrigger)
                    solidBoxes.Add(box);
            }
            HashSet<Vector2Int> blocked = BuildBlockedCells(solidBoxes, 0.30f);

            // Caminar solo por veredas y calzadas transitables desde Chacabuco (56, -4)
            for (int x = 15; x <= 115; x++)
                for (int y = -20; y <= 25; y++)
                {
                    var c3 = new Vector3Int(x, y, 0);
                    if (!walks.HasTile(c3) && !roads.HasTile(c3))
                        blocked.Add(new Vector2Int(x, y));
                }

            HashSet<Vector2Int> reachable = RunBfs(new Vector2Int(56, -4), blocked, 15, 115, -20, 25);

            foreach (string name in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
            {
                GameObject tienda = FindInScene(name);
                Assert.IsNotNull(tienda, $"Falta {name}.");

                var vendor = tienda.GetComponent<VendorBuilding>();
                Assert.IsNotNull(vendor, $"Falta VendorBuilding en {name}.");
                Assert.IsNotNull(vendor.doorTrigger, $"Falta doorTrigger en {name}.");

                // Puerta en borde inferior de la fachada y sin SpriteRenderer duplicado
                Assert.That(vendor.doorTrigger.transform.localPosition.y, Is.EqualTo(0f).Within(0.15f),
                    $"La puerta de {name} debe estar en el borde inferior de la fachada.");
                foreach (SpriteRenderer sr in vendor.doorTrigger.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    Assert.IsFalse(sr.enabled, $"La puerta de {name} no debe tener dibujo duplicado ({sr.name}).");
                }

                // Trigger alcanzable caminando desde Chacabuco por la vereda
                BoxCollider2D trigCol = vendor.doorTrigger.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(trigCol);
                Assert.IsTrue(trigCol.enabled && trigCol.isTrigger);
                Vector2 trigCenter = (Vector2)vendor.doorTrigger.transform.position + trigCol.offset;
                Vector2Int trigCell = new Vector2Int(Mathf.FloorToInt(trigCenter.x), Mathf.FloorToInt(trigCenter.y - 0.5f));
                Assert.IsTrue(reachable.Contains(trigCell),
                    $"El trigger de {name} en {trigCell} no es alcanzable caminando desde la calle.");
            }
        }

        [Test]
        public void Tiendas_VendedoresEnVeredaCaminable_YCercaDeSuPuerta()
        {
            SeedCity();
            Tilemap walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();
            List<BoxCollider2D> allColliders = CollectAllColliders(_testScene);

            foreach (string name in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
            {
                GameObject tienda = FindInScene(name);
                Assert.IsNotNull(tienda);
                var vendor = tienda.GetComponent<VendorBuilding>();
                Assert.IsNotNull(vendor);
                Assert.IsNotNull(vendor.associatedNPC, $"Falta vendedor en {name}.");
                Assert.IsNotNull(vendor.doorTrigger, $"Falta puerta en {name}.");

                Vector3 npcPos = vendor.associatedNPC.transform.position;
                Vector3Int npcCell = new Vector3Int(Mathf.FloorToInt(npcPos.x), Mathf.FloorToInt(npcPos.y), 0);
                Assert.IsTrue(walks.HasTile(npcCell),
                    $"Vendedor de {name} en {npcCell} no está sobre suelo caminable (vereda).");

                foreach (BoxCollider2D box in allColliders)
                {
                    if (!box.enabled || box.isTrigger) continue;
                    Assert.IsFalse(box.bounds.Contains(npcPos),
                        $"Vendedor de {name} está dentro de un colisionador sólido ({box.name}).");
                }

                float dist = Vector2.Distance(npcPos, vendor.doorTrigger.transform.position);
                Assert.Less(dist, 3.0f, $"Vendedor de {name} está a {dist:0.2f} casillas de su puerta (>= 3).");
            }
        }

        [Test]
        public void Tiendas_UnSoloLetreroVisible_Y_EspeciasConDonEliseo()
        {
            SeedCity();

            foreach (string name in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
            {
                GameObject tienda = FindInScene(name);
                Assert.IsNotNull(tienda);
                var vendor = tienda.GetComponent<VendorBuilding>();
                Assert.IsNotNull(vendor);

                // Solo debe quedar visible el letrero dibujado en la fachada (Sign_Indicator apagado)
                Transform signChild = tienda.transform.Find("Sign_Indicator");
                if (signChild != null)
                {
                    var sr = signChild.GetComponent<SpriteRenderer>();
                    Assert.IsFalse(signChild.gameObject.activeSelf && sr != null && sr.enabled,
                        $"{name} tiene Sign_Indicator activo además del rótulo de su fachada.");
                }
                if (vendor.floatingSign != null)
                {
                    var sr = vendor.floatingSign.GetComponent<SpriteRenderer>();
                    Assert.IsFalse(vendor.floatingSign.activeSelf && sr != null && sr.enabled,
                        $"{name} tiene floatingSign activo además del rótulo de su fachada.");
                }
            }

            GameObject especias = FindInScene("Tienda_Especias_Condimentos");
            Assert.IsNotNull(especias);
            var especiasVendor = especias.GetComponent<VendorBuilding>();
            Assert.AreEqual("shop_condimentos", especiasVendor.shopID);
            Assert.IsNotNull(especiasVendor.npcData);
            Assert.AreEqual("npc_condimentos", especiasVendor.npcData.npcID);
            Assert.AreEqual("Don Eliseo", especiasVendor.npcData.npcName);
        }

        [Test]
        public void Chacabuco_FarolesYCartelesSinSolapeConFachadasBancasNiCruces()
        {
            SeedCity();
            List<BoxCollider2D> allColliders = CollectAllColliders(_testScene);

            var facadeBounds = new List<Bounds>();
            foreach (BoxCollider2D box in allColliders)
            {
                if (!box.enabled || box.isTrigger) continue;
                if (box.name.StartsWith("Tienda_", StringComparison.Ordinal) ||
                    box.name == "RestaurantFacade" ||
                    box.name == "Store_BancoPatito_Vicuna" ||
                    box.name.StartsWith("Manzana_", StringComparison.Ordinal))
                {
                    facadeBounds.Add(box.bounds);
                }
            }

            var benchAndCrosswalkBounds = new List<Bounds>();
            foreach (SpriteRenderer sr in CollectAllRenderers(_testScene))
            {
                if (sr == null || !sr.enabled) continue;
                if (sr.name.StartsWith("PasoCebra_", StringComparison.Ordinal) ||
                    sr.name.IndexOf("Banca", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    benchAndCrosswalkBounds.Add(sr.bounds);
                }
            }

            foreach (SpriteRenderer sr in CollectAllRenderers(_testScene))
            {
                if (sr == null || !sr.enabled) continue;
                bool isCheckedProp = sr.name.StartsWith("VeredaComercial_Farol_", StringComparison.Ordinal) ||
                                     sr.name == "Cartel_Calle_chacabuco";
                if (!isCheckedProp) continue;

                // Usar pie del objeto (tercio inferior) para comprobar huella en el suelo
                Bounds foot = new Bounds(
                    new Vector3(sr.bounds.center.x, sr.bounds.min.y + 0.35f, 0f),
                    new Vector3(Mathf.Min(0.8f, sr.bounds.size.x * 0.6f), 0.6f, 1f));

                foreach (Bounds fb in facadeBounds)
                    Assert.IsFalse(foot.Intersects(fb), $"{sr.name} solapa una fachada en {sr.transform.position}.");
                foreach (Bounds bc in benchAndCrosswalkBounds)
                    Assert.IsFalse(foot.Intersects(bc), $"{sr.name} solapa banca o paso de cebra en {sr.transform.position}.");
            }
        }

        private static List<BoxCollider2D> CollectAllColliders(Scene scene)
        {
            var list = new List<BoxCollider2D>();
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root != null) list.AddRange(root.GetComponentsInChildren<BoxCollider2D>(true));
            return list;
        }

        private static List<SpriteRenderer> CollectAllRenderers(Scene scene)
        {
            var list = new List<SpriteRenderer>();
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root != null) list.AddRange(root.GetComponentsInChildren<SpriteRenderer>(true));
            return list;
        }
    }
}
#endif
