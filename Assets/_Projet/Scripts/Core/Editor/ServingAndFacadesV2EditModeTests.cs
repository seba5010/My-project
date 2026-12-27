#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools.Tests
{
    /// <summary>
    /// VDC-K4: Suite EditMode para validar Emplatado V1 (persistencia Sims en mesa,
    /// sockets por silla, capas individual < plato < comida < vaso, panera 4+,
    /// bandeja de DeliveryCounter sin colliders ni halos) y Fachadas V2 (conservación
    /// de GUIDs, dimensiones idénticas, respaldo V1 y blindaje patrimonial).
    /// </summary>
    [Category("VDC_K4_SERVING_AND_FACADES")]
    public class ServingAndFacadesV2EditModeTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        private Table CreateTestTable(string name, string furnitureId, int sizeX, int sizeY, int baseSortingOrder = 10)
        {
            var go = new GameObject(name);
            _created.Add(go);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = baseSortingOrder;
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            _created.Add(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 32f);
            _created.Add(sprite);
            sr.sprite = sprite;

            var fData = ScriptableObject.CreateInstance<FurnitureSO>();
            _created.Add(fData);
            fData.furnitureID = furnitureId;
            fData.sizeX = sizeX;
            fData.sizeY = sizeY;
            fData.maxDinersCapacity = (sizeX <= 1 && sizeY <= 1) ? 2 : Mathf.Max(4, sizeX * sizeY);

            var table = go.AddComponent<Table>();
            table.furnitureData = fData;
            table.overrideSizeX = sizeX;
            table.overrideSizeY = sizeY;
            table.gridPosition = new Vector2Int(10, 8);
            table.instanceID = $"test_{furnitureId}_{Guid.NewGuid():N}";
            table.SyncTableSocketsAndSlots();
            return table;
        }

        private Chair AttachChair(Table table, string name, Vector3 offset)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = table.transform.position + offset;
            var chair = go.AddComponent<Chair>();
            table.RegisterChair(chair);
            return chair;
        }

        private DishInstance CreateTestDish(string recipeId = "rec_completo_italiano")
        {
            RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{recipeId}");
            if (recipe == null)
            {
                recipe = ScriptableObject.CreateInstance<RecipeSO>();
                _created.Add(recipe);
                recipe.recipeID = recipeId;
                recipe.recipeName = "Completo Test";
                var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                _created.Add(tex);
                var sp = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 16f);
                _created.Add(sp);
                recipe.finishedDishSprite = sp;
                recipe.icon = sp;
            }

            var dishGo = new GameObject($"Dish_{recipe.recipeID}");
            _created.Add(dishGo);
            var dish = dishGo.AddComponent<DishInstance>();
            dish.Setup(recipe);
            return dish;
        }

        [Test]
        public void ServingSize_CompensatesParentScale_AndKeepsCarryCompact()
        {
            var dish = CreateTestDish("test_serving_size");
            var parent = new GameObject("ScaledStation");
            _created.Add(parent);
            parent.transform.localScale = new Vector3(0.25f, 2f, 1f);
            dish.transform.SetParent(parent.transform, false);
            dish.RefreshPresentationScale();
            Assert.That(dish.dishRenderer.bounds.size.x, Is.EqualTo(0.68f).Within(0.001f));
            Assert.That(dish.dishRenderer.bounds.size.y, Is.EqualTo(0.68f).Within(0.001f));
            dish.SetMotionState(FoodMotionState.Carried);
            Assert.That(dish.dishRenderer.bounds.size.x, Is.EqualTo(0.55f).Within(0.001f));
            dish.SetMotionState(FoodMotionState.IdleFloating);
            Assert.That(dish.dishRenderer.bounds.size.x, Is.EqualTo(0.68f).Within(0.001f));
        }

        [Test]
        public void Table_FourServingsStayInsideWoodTop()
        {
            var table = CreateTestTable("WoodTop", "table_wood", 2, 2);
            var dishes = new List<Bounds>();
            for (int i = 0; i < 4; i++)
            {
                var dish = CreateTestDish("test_serving_size");
                table.PlaceDish(dish);
                Bounds bounds = dish.dishRenderer.bounds;
                Assert.That(bounds.min.x, Is.GreaterThanOrEqualTo(-0.8125f));
                Assert.That(bounds.max.x, Is.LessThanOrEqualTo(0.8125f));
                Assert.That(bounds.min.y, Is.GreaterThanOrEqualTo(-0.15625f));
                Assert.That(bounds.max.y, Is.LessThanOrEqualTo(0.5625f));
                foreach (Bounds other in dishes) Assert.IsFalse(other.Intersects(bounds));
                dishes.Add(bounds);
            }
        }

        [Test]
        public void Table_ServeSaveLoad_PersistsDishAndDirtyPlate_AndCleanRemovesEverything()
        {
            Table table = CreateTestTable("Table_Wood_Test", "table_wood", 2, 2, baseSortingOrder: 10);
            AttachChair(table, "Chair_West", new Vector3(-1.2f, 0f, 0f));
            AttachChair(table, "Chair_East", new Vector3(+1.2f, 0f, 0f));

            DishInstance dish = CreateTestDish("rec_completo_italiano");
            table.PlaceDish(dish);

            Assert.AreEqual(1, table.placedDishes.Count, "Debe haber 1 plato servido en la mesa.");
            TableSurfaceSlot occupiedSlot = table.surfaceSlots.Find(s => s.servingState == TableSlotServingState.Served);
            Assert.IsNotNull(occupiedSlot, "Debe existir un slot en estado Served.");
            Assert.IsNotNull(occupiedSlot.placeSettingVisual, "Debe haberse creado PlaceSetting visual.");
            Assert.IsTrue(occupiedSlot.placeSettingVisual.activeSelf, "PlaceSetting debe estar visible.");

            // Guardar -> JSON -> Cargar (prueba round-trip real con SaveData)
            var saveData = new SaveData();
            Table.PopulateAllTablesSaveData(saveData);
            Assert.IsNotNull(saveData.tableServings);
            Assert.GreaterOrEqual(saveData.tableServings.Count, 1, "SaveData debe contener el estado de la mesa.");

            string json = JsonUtility.ToJson(saveData);
            SaveData loadedSave = JsonUtility.FromJson<SaveData>(json);
            Assert.IsNotNull(loadedSave);
            Assert.IsNotNull(loadedSave.tableServings);

            // Limpiar en memoria y restaurar desde JSON
            table.ClearAllPlacedDishes();
            Assert.AreEqual(0, table.placedDishes.Count);
            Assert.IsFalse(table.HasAnyActiveServingVisuals());

            Table.RestoreAllTablesFromSave(loadedSave);

            TableSurfaceSlot restoredSlot = table.surfaceSlots.Find(s => s.slotId == occupiedSlot.slotId);
            Assert.IsNotNull(restoredSlot);
            // Contrato QA_RECARGA_SERVICIO: los clientes no se guardan, así que un plato servido
            // sin comensal vivo se restaura como plato sucio limpiable para no bloquear la mesa.
            Assert.AreEqual(TableSlotServingState.EmptyDirty, restoredSlot.servingState,
                "Al recargar sin cliente vivo, el plato servido debe quedar sucio y limpiable.");
            Assert.IsNull(restoredSlot.placedDish, "Sin comensal vivo no debe quedar comida huérfana.");
            Assert.IsTrue(restoredSlot.placeSettingVisual != null && restoredSlot.placeSettingVisual.activeSelf,
                "El servicio de mesa (plato sucio) debe restaurarse visible.");

            // Terminar de comer -> queda plato vacío/sucio persistente hasta limpieza
            table.MarkDirty();
            Assert.IsTrue(table.needsCleaning, "La mesa debe quedar marcada para limpieza.");
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.AreEqual(TableSlotServingState.EmptyDirty, restoredSlot.servingState,
                "Al terminar de comer debe quedar el plato vacío/sucio (EmptyDirty) sobre la mesa.");
            Assert.IsNull(restoredSlot.placedDish, "La comida ya fue consumida.");
            Assert.IsTrue(restoredSlot.placeSettingVisual != null && restoredSlot.placeSettingVisual.activeSelf,
                "El plato vacío/sucio (plato_loza + servicio) debe permanecer visible hasta limpieza.");

            // Guardar y recargar estado sucio
            var dirtySave = new SaveData();
            Table.PopulateAllTablesSaveData(dirtySave);
            SaveData reloadedDirty = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(dirtySave));
            table.FinishCleaning();
            Assert.AreEqual(TableState.Available, table.tableState);

            Table.RestoreAllTablesFromSave(reloadedDirty);
            Assert.IsTrue(table.needsCleaning, "El estado sucio debe persistir al recargar.");
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.AreEqual(TableSlotServingState.EmptyDirty, restoredSlot.servingState);
            Assert.IsTrue(restoredSlot.placeSettingVisual != null && restoredSlot.placeSettingVisual.activeSelf);

            // Limpiar mesa (jugador o ayudante) -> desaparece todo
            table.StartCleaning();
            Assert.IsTrue(table.isCleaningReserved);
            table.FinishCleaning();
            Assert.AreEqual(TableState.Available, table.tableState);
            Assert.IsFalse(table.needsCleaning);
            Assert.IsFalse(table.isCleaningReserved);
            Assert.AreEqual(0, table.placedDishes.Count);
            Assert.AreEqual(TableSlotServingState.Empty, restoredSlot.servingState);
            Assert.IsFalse(restoredSlot.placeSettingVisual != null && restoredSlot.placeSettingVisual.activeSelf,
                "Al limpiar la mesa debe desaparecer todo el servicio y los platos.");
        }

        [Test]
        public void Table_SocketsLayersAndMaterials_MatchEmplatadoV1_WithoutColliders()
        {
            Table woodTable = CreateTestTable("Table_Wood_QA", "table_wood", 2, 2, baseSortingOrder: 10);
            Chair westChair = AttachChair(woodTable, "Chair_W", new Vector3(-1.2f, 0f, 0f));
            Chair eastChair = AttachChair(woodTable, "Chair_E", new Vector3(+1.2f, 0f, 0f));
            Chair northChair = AttachChair(woodTable, "Chair_N", new Vector3(0f, +1.2f, 0f));
            Chair southChair = AttachChair(woodTable, "Chair_S", new Vector3(0f, -1.2f, 0f));

            FurnitureSocketHost woodHost = woodTable.GetComponent<FurnitureSocketHost>();
            Assert.IsNotNull(woodHost, "Table debe tener FurnitureSocketHost.");
            Assert.IsNotNull(woodHost.GetSocket("West"));
            Assert.IsNotNull(woodHost.GetSocket("East"));
            Assert.IsNotNull(woodHost.GetSocket("North"));
            Assert.IsNotNull(woodHost.GetSocket("South"));
            Assert.IsFalse(woodTable.UsesElquiIndividual(), "table_wood debe usar individual_greda.");

            // Verificar que cada silla quedó vinculada a su slot
            Assert.AreSame(westChair, woodTable.surfaceSlots.Find(s => s.slotId == "West").boundChair);
            Assert.AreSame(eastChair, woodTable.surfaceSlots.Find(s => s.slotId == "East").boundChair);
            Assert.AreSame(northChair, woodTable.surfaceSlots.Find(s => s.slotId == "North").boundChair);
            Assert.AreSame(southChair, woodTable.surfaceSlots.Find(s => s.slotId == "South").boundChair);

            // Servir en West -> comprobar orden de capas: individual < cubiertos < plato < comida < vaso
            DishInstance dishW = CreateTestDish("rec_completo_italiano");
            woodTable.PlaceDish(dishW);
            Vector3 size = dishW.dishRenderer.bounds.size;
            Assert.That(Mathf.Max(size.x, size.y), Is.EqualTo(0.60f).Within(0.001f));

            TableSurfaceSlot westSlot = woodTable.surfaceSlots.Find(s => s.slotId == "West");
            Assert.IsNotNull(westSlot.placeSettingVisual);

            SpriteRenderer indSr = westSlot.placeSettingVisual.transform.Find("Individual")?.GetComponent<SpriteRenderer>();
            SpriteRenderer cubSr = westSlot.placeSettingVisual.transform.Find("Cubiertos")?.GetComponent<SpriteRenderer>();
            SpriteRenderer plaSr = westSlot.placeSettingVisual.transform.Find("PlatoLoza")?.GetComponent<SpriteRenderer>();
            SpriteRenderer vasSr = westSlot.placeSettingVisual.transform.Find("VasoAgua")?.GetComponent<SpriteRenderer>();
            SpriteRenderer foodSr = dishW.dishRenderer != null ? dishW.dishRenderer : dishW.GetComponent<SpriteRenderer>();

            Assert.IsNotNull(indSr, "Falta renderer Individual.");
            Assert.IsNotNull(cubSr, "Falta renderer Cubiertos.");
            Assert.IsNotNull(plaSr, "Falta renderer PlatoLoza.");
            Assert.IsNotNull(vasSr, "Falta renderer VasoAgua.");
            Assert.IsNotNull(foodSr, "Falta renderer de comida.");

            Assert.Less(indSr.sortingOrder, cubSr.sortingOrder, "individual < cubiertos");
            Assert.Less(cubSr.sortingOrder, plaSr.sortingOrder, "cubiertos < plato_loza");
            Assert.Less(plaSr.sortingOrder, foodSr.sortingOrder, "plato_loza < comida");
            Assert.Less(foodSr.sortingOrder, vasSr.sortingOrder, "comida < vaso_agua");
            Assert.AreEqual(11, indSr.sortingOrder);
            Assert.AreEqual(12, cubSr.sortingOrder);
            Assert.AreEqual(13, plaSr.sortingOrder);
            Assert.AreEqual(14, foodSr.sortingOrder);
            Assert.AreEqual(16, vasSr.sortingOrder);

            // Panera central activa con servicio lateral en mesa de 4+
            Transform visualsRoot = woodTable.transform.Find("TableServingVisuals");
            Assert.IsNotNull(visualsRoot);
            Transform panera = visualsRoot.Find("Panera_Center");
            Assert.IsNotNull(panera, "Mesa de 4+ con servicio lateral debe mostrar panera_amasado.");
            Assert.IsTrue(panera.gameObject.activeSelf);

            // Sin colliders en objetos de mesa
            Assert.AreEqual(0, visualsRoot.GetComponentsInChildren<Collider2D>(true).Length,
                "Ningún objeto de emplatedo en mesa debe tener Collider2D.");

            // Verificar que table_dining_white usa individual_elqui
            Table whiteTable = CreateTestTable("Table_DiningWhite_QA", "table_dining_white", 2, 2, baseSortingOrder: 10);
            Assert.IsTrue(whiteTable.UsesElquiIndividual(), "table_dining_white debe usar individual_elqui.");
        }

        [Test]
        public void DeliveryCounter_UsesBandejaDespacho_AndUnderplates_AtExpectedLayers()
        {
            var counterGo = new GameObject("DeliveryCounter_K4_Test");
            _created.Add(counterGo);
            var sr = counterGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 5;
            var tex = new Texture2D(48, 32, TextureFormat.RGBA32, false);
            _created.Add(tex);
            var sp = Sprite.Create(tex, new Rect(0, 0, 48, 32), new Vector2(0.5f, 0.5f), 32f);
            _created.Add(sp);
            sr.sprite = sp;

            var host = counterGo.AddComponent<FurnitureSocketHost>();
            host.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("bandeja_1", SocketKind.Bandeja, new Vector2(-0.4375f, 0.140625f), 1),
                new FurnitureSocket("bandeja_2", SocketKind.Bandeja, new Vector2(0f, 0.140625f), 1),
                new FurnitureSocket("bandeja_3", SocketKind.Bandeja, new Vector2(0.4375f, 0.140625f), 1)
            };
            host.EnsureSockets();

            var counter = counterGo.AddComponent<DeliveryCounter>();
            DishInstance dish = CreateTestDish("rec_completo_italiano");
            Assert.IsTrue(counter.AddDish(dish));

            Transform visualsRoot = counterGo.transform.Find("ServingVisuals");
            Assert.IsNotNull(visualsRoot, "DeliveryCounter debe crear ServingVisuals.");
            SpriteRenderer traySr = visualsRoot.Find("BandejaDespacho")?.GetComponent<SpriteRenderer>();
            SpriteRenderer underplateSr = visualsRoot.Find("PlatoLoza_bandeja_1")?.GetComponent<SpriteRenderer>();
            SpriteRenderer foodSr = dish.dishRenderer != null ? dish.dishRenderer : dish.GetComponent<SpriteRenderer>();

            Assert.IsNotNull(traySr, "Debe existir BandejaDespacho.");
            Assert.IsNotNull(underplateSr, "Debe existir PlatoLoza_bandeja_1 bajo el plato listo.");
            Assert.AreEqual(8, traySr.sortingOrder, "bandeja_despacho debe estar en sortingOrder 8.");
            Assert.AreEqual(9, underplateSr.sortingOrder, "plato_loza en bandeja debe estar en sortingOrder 9.");
            Assert.AreEqual(10, foodSr.sortingOrder, "La comida en DeliveryCounter debe permanecer en sortingOrder 10.");
            Vector3 size = foodSr.bounds.size;
            Assert.That(Mathf.Max(size.x, size.y), Is.EqualTo(0.46f).Within(0.001f));
            Assert.That(foodSr.bounds.center.x, Is.EqualTo(underplateSr.bounds.center.x).Within(0.001f));
            Assert.AreEqual(0, visualsRoot.GetComponentsInChildren<Collider2D>(true).Length,
                "Ningún objeto de bandeja debe tener Collider2D.");
        }

        [Test]
        public void FacadesV2_AllReplacedBases_PreserveGuidsAndDimensions_AndProtectHeritage()
        {
            string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "_Projet"));
            string backupRoot = Path.Combine(projectRoot, "Documentation", "PlanLanzamiento", "Arte", "_Respaldo_Fachadas_V1");

            var canonicalFacades = new (string relPath, string expectedGuid, int width, int height)[]
            {
                ("Art/Exterior/Facades/VicunaGeo2026/Candidatos/cand_facade_teatro_municipal_vicuna.png", "19d005bc68f64b3db8b6aac7547cffaa", 96, 80),
                ("Art/Exterior/Facades/VicunaGeo2026/Candidatos/cand_facade_museo_arte_sacro_vicuna.png", "dc5c18960e5045a39fdaf87f3dd4441b", 96, 80),
                ("Resources/Decorations/facade_municipalidad_vicuna.png", "3f4beedfc6f045539d2224727e80f89e", 96, 80),
                ("Resources/Exterior/facade_iglesia_inmaculada_vicuna.png", "050afb0dbcc84d75adee0e716d1de1b2", 96, 128),
                ("Resources/Exterior/facade_casa_cultura_vicuna.png", "ff133a79dd7a4855817943c3a6d58191", 96, 80),
                ("Resources/Exterior/facade_pueblito_artesanos_vicuna.png", "8dd097dba3c845cbbb9c402b146dacbd", 96, 80),
                ("Resources/Exterior/facade_casona_colonial_blanca.png", "1392b416af224bb1b9bad76a35be313c", 96, 80),
                ("Resources/Exterior/facade_casona_colonial_vicuna.png", "8e56c6d0989b449091acafc9b5a747e1", 96, 80),
                ("Art/Exterior/Stores/store_pescaderia_lucas.png", "9ab1eefad13ca3888b2dc3c667204048", 64, 80),
                ("Art/Exterior/Stores/store_carniceria_bruno.png", "4a63772aab8279d6e9fe8a7f6380ca99", 64, 80),
                ("Art/Exterior/Stores/store_verduleria_elena.png", "6e5532b59f103db9468fcbeb16d07a10", 64, 80),
                ("Art/Exterior/Stores/store_panaderia_tomas.png", "6735784ec7e86005a880551816499eab", 64, 80),
                ("Art/Exterior/Stores/store_especias_condimentos.png", "543622c6e5d1d0671ceae0773c625fbb", 64, 80),
                ("Art/Exterior/Stores/store_bazar_amelia.png", "0700a20e9589c18781981717454a2779", 64, 80),
                ("Art/Exterior/Stores/store_queseria_sofia.png", "d3510539c52ec1ef6dad4f8a840879cc", 64, 80)
            };

            foreach (var item in canonicalFacades)
            {
                string fullPng = Path.Combine(projectRoot, item.relPath.Replace('/', Path.DirectorySeparatorChar));
                string fullMeta = fullPng + ".meta";
                string backupRelPath = item.relPath.StartsWith("Resources/", StringComparison.Ordinal)
                    ? "Resources_Referencia/" + item.relPath.Substring("Resources/".Length)
                    : item.relPath;
                string backupPng = Path.Combine(backupRoot, backupRelPath.Replace('/', Path.DirectorySeparatorChar));

                Assert.IsTrue(File.Exists(fullPng), $"Falta PNG activo: {item.relPath}");
                Assert.IsTrue(File.Exists(fullMeta), $"Falta .meta activo: {item.relPath}.meta");
                Assert.IsTrue(File.Exists(backupPng), $"Falta respaldo V1: {backupPng}");

                string metaText = File.ReadAllText(fullMeta);
                Match guidMatch = Regex.Match(metaText, @"guid:\s*([0-9a-fA-F]{32})");
                Assert.IsTrue(guidMatch.Success, $"No se pudo leer GUID en {fullMeta}");
                Assert.AreEqual(item.expectedGuid, guidMatch.Groups[1].Value,
                    $"El GUID de {item.relPath} cambió (debe conservar el original).");

                ReadPngDimensions(fullPng, out int w, out int h);
                ReadPngDimensions(backupPng, out int bw, out int bh);
                Assert.AreEqual(item.width, w, $"Ancho inesperado en {item.relPath}");
                Assert.AreEqual(item.height, h, $"Alto inesperado en {item.relPath}");
                Assert.AreEqual(bw, w, $"Ancho distinto del respaldo V1 en {item.relPath}");
                Assert.AreEqual(bh, h, $"Alto distinto del respaldo V1 en {item.relPath}");
            }

            // Verificar fachadas vigentes sin marcas reales (Hotel Viento Tibio, Café La Once y Farmacia La Cataplasma)
            var currentFacades = new (string relPath, string expectedGuid)[]
            {
                ("Resources/Exterior/facade_hotel_viento_vicuna.png", "55e095979b484fa5b32f9ab84f78c2f0"),
                ("Resources/Exterior/facade_cafe_vicuna.png", "f31bd98ec7d84db8ae212e0d5eca4194"),
                ("Resources/Exterior/facade_farmacia_vicuna.png", "d7e6df0dfcd74555b2a851e649ffa503")
            };

            foreach (var current in currentFacades)
            {
                string fullPng = Path.Combine(projectRoot, current.relPath.Replace('/', Path.DirectorySeparatorChar));
                string fullMeta = fullPng + ".meta";
                Assert.IsTrue(File.Exists(fullPng), $"Falta {current.relPath}");
                Assert.IsTrue(File.Exists(fullMeta), $"Falta {current.relPath}.meta");

                string metaText = File.ReadAllText(fullMeta);
                Match guidMatch = Regex.Match(metaText, @"guid:\s*([0-9a-fA-F]{32})");
                Assert.IsTrue(guidMatch.Success, $"No se pudo leer GUID en {fullMeta}");
                Assert.AreEqual(current.expectedGuid, guidMatch.Groups[1].Value,
                    $"El GUID de {current.relPath} cambió.");

                ReadPngDimensions(fullPng, out int cw, out int ch);
                Assert.Greater(cw, 0, $"Ancho inválido en {current.relPath}");
                Assert.Greater(ch, 0, $"Alto inválido en {current.relPath}");
            }

            // Verificar blindaje patrimonial de Mistral v5 y Torre Bauer v4
            AssertSha256(
                Path.Combine(projectRoot, "Art", "Environment", "Decorations", "decor_monumento_mistral.png"),
                "D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8");
            AssertSha256(
                Path.Combine(projectRoot, "Art", "Environment", "Decorations", "decor_torre_bauer.png"),
                "18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59");
        }

        private static void ReadPngDimensions(string path, out int width, out int height)
        {
            byte[] bytes = File.ReadAllBytes(path);
            Assert.GreaterOrEqual(bytes.Length, 24, $"PNG truncado: {path}");
            width = (bytes[16] << 24) | (bytes[17] << 16) | (bytes[18] << 8) | bytes[19];
            height = (bytes[20] << 24) | (bytes[21] << 16) | (bytes[22] << 8) | bytes[23];
        }

        private static void AssertSha256(string path, string expectedHex)
        {
            Assert.IsTrue(File.Exists(path), $"Falta archivo protegido: {path}");
            using var sha = SHA256.Create();
            byte[] hash = sha.ComputeHash(File.ReadAllBytes(path));
            string hex = BitConverter.ToString(hash).Replace("-", "");
            Assert.AreEqual(expectedHex, hex, $"Patrimonio protegido alterado: {path}");
        }
    }
}
#endif
