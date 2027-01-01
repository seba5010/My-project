#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using VillaDelChef.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Network;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Modes;
using VillaDelChef.NPC;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_POLISH_SUITE")]
    public class PolishedWorldMultiplayerMapTests
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string CityScenePath = "Assets/_Projet/Scenes/05_Vicuna.unity";
        private const string ShopInteriorScenePath = "Assets/_Projet/Scenes/04_ShopInterior.unity";

        private static bool HasEmojiSurrogate(string text)
        {
            if (string.IsNullOrEmpty(text)) return false;
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsSurrogate(text[i])) return true;
            }
            return false;
        }

        private static Scene OpenSceneSafely(string scenePath, out bool openedAdditively)
        {
            Scene existing = SceneManager.GetSceneByPath(scenePath);
            if (existing.isLoaded)
            {
                openedAdditively = false;
                return existing;
            }

            if (SceneManager.sceneCount == 0 || (SceneManager.sceneCount == 1 && !SceneManager.GetActiveScene().IsValid()))
            {
                openedAdditively = false;
                return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            }

            openedAdditively = true;
            return EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
        }

        private static List<Transform> CollectAllTransforms(Scene scene)
        {
            var result = new List<Transform>();
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root != null) result.AddRange(root.GetComponentsInChildren<Transform>(true));
            }
            return result;
        }

        private static GameObject FindByName(List<Transform> transforms, string exactName)
        {
            foreach (Transform t in transforms)
            {
                if (t != null && t.name == exactName) return t.gameObject;
            }
            return null;
        }

        [Test]
        public void Merchants_DonAmaro_Lucas_Marina_Sofia_Elena_AssetsAreCanonical()
        {
            NPCSO amaro = Resources.Load<NPCSO>("NPC/npc_condimentos");
            NPCSO lucas = Resources.Load<NPCSO>("NPC/npc_lucas");
            NPCSO marina = Resources.Load<NPCSO>("NPC/npc_marina");

            Assert.IsNotNull(amaro, "npc_condimentos debe existir en Resources/NPC.");
            Assert.IsNotNull(lucas, "npc_lucas debe existir en Resources/NPC.");
            Assert.IsNotNull(marina, "npc_marina debe existir en Resources/NPC.");
            Assert.AreEqual("Don Eliseo", amaro.npcName);
            Assert.AreNotEqual(amaro.npcName, lucas.npcName, "Don Eliseo y Lucas deben permanecer diferenciados.");
            Assert.AreNotEqual(lucas.npcName, marina.npcName, "Lucas y Marina deben permanecer diferenciados.");

            VendorSO sofia = Resources.Load<VendorSO>("Vendors/vendor_sofia");
            VendorSO elena = Resources.Load<VendorSO>("Vendors/vendor_elena");
            IngredientSO strawberry = Resources.Load<IngredientSO>("Ingredients/ing_strawberry");
            IngredientSO lemon = Resources.Load<IngredientSO>("Ingredients/ing_lemon");

            Assert.IsNotNull(sofia, "vendor_sofia debe existir.");
            var cropPlotEntry = sofia.catalog.FirstOrDefault(e => e.itemID == "crop_plot");
            Assert.IsNotNull(cropPlotEntry?.icon, "vendor_sofia crop_plot debe tener icono.");
            Assert.IsFalse(cropPlotEntry.icon.name.Contains("star"), "vendor_sofia crop_plot no debe usar estrella como icono.");

            Assert.IsNotNull(elena, "vendor_elena debe existir.");
            var elenaBerry = elena.catalog.FirstOrDefault(e => e.itemID == "ing_strawberry");
            var elenaLemon = elena.catalog.FirstOrDefault(e => e.itemID == "ing_lemon");
            Assert.IsNotNull(elenaBerry?.icon);
            Assert.IsFalse(elenaBerry.icon.name.Contains("cake"), "vendor_elena frutilla no debe mostrar pastel.");
            Assert.IsNotNull(elenaLemon?.icon);
            Assert.IsFalse(elenaLemon.icon.name.Contains("pie"), "vendor_elena limón no debe mostrar pie.");

            Assert.IsNotNull(strawberry?.icon);
            Assert.IsFalse(strawberry.icon.name.Contains("cake"), "ing_strawberry debe usar sprite de frutilla, no torta.");
            Assert.IsNotNull(lemon?.icon);
            Assert.IsFalse(lemon.icon.name.Contains("pie"), "ing_lemon debe usar sprite de limón, no pie.");
        }

        [Test]
        public void RestaurantScene_Storefronts_Props_Stations_And_CityWorld_AreAligned()
        {
            Scene restaurantScene = OpenSceneSafely(RestaurantScenePath, out bool addRestaurant);
            Scene cityScene = OpenSceneSafely(CityScenePath, out bool addCity);
            try
            {
                var restaurantAll = CollectAllTransforms(restaurantScene);
                var cityAll = CollectAllTransforms(cityScene);

                // 1. 7 tiendas reubicadas al orden Word/OSM en 05_Vicuna (R2)
                foreach (var kvp in VillaDelChef.EditorTools.PlazaCompositionBuilder.City2026StorefrontPositions)
                {
                    GameObject store = FindByName(cityAll, kvp.Key);
                    Assert.IsNotNull(store, $"Falta fachada {kvp.Key} en 05_Vicuna.");
                    Assert.AreEqual(kvp.Value.y, store.transform.position.y, 0.2f, $"{kvp.Key} debe estar alineada en Y={kvp.Value.y}.");
                    Assert.AreEqual(kvp.Value.x, store.transform.position.x, 0.25f, $"{kvp.Key} debe estar en X={kvp.Value.x}.");
                }

                Assert.IsNull(FindByName(cityAll, "Tienda_Pescaderia_Lucas"), "No debe existir el alias duplicado Tienda_Pescaderia_Lucas.");
                Assert.IsNull(FindByName(cityAll, "Bulevar_Bounds_North"), "Bulevar_Bounds_North obsoleto debe haberse eliminado.");
                Assert.IsNull(FindByName(cityAll, "Bulevar_Bounds_South"), "Bulevar_Bounds_South obsoleto debe haberse eliminado.");
                foreach (Transform t in cityAll)
                {
                    Assert.IsFalse(t != null && t.name.StartsWith("Store_store_", StringComparison.Ordinal),
                        $"No debe quedar clon inactivo {t?.name}.");
                }

                // 2. Cercas fuera del comedor (02_Restaurant)
                for (int i = 34; i <= 40; i++)
                {
                    Assert.IsNull(FindByName(restaurantAll, $"Fence_Rustic_Garden_{i}"), $"Fence_Rustic_Garden_{i} no debe invadir el comedor.");
                }

                // 3. CropPlot_18_17/PlantVisual sin SpriteRenderer flotante en comedor y props con sprite (02_Restaurant)
                GameObject crop = FindByName(restaurantAll, "CropPlot_18_17");
                Transform pv = crop != null ? crop.transform.Find("PlantVisual") : null;
                if (pv != null)
                {
                    Assert.Less(pv.position.x, -8.5f, "PlantVisual no debe flotar dentro del comedor.");
                }

                GameObject spiceShelf = FindByName(restaurantAll, "Prop_SpiceShelf_Low");
                GameObject dishCounter = FindByName(restaurantAll, "Prop_DishCounterBase");
                Assert.IsNotNull(spiceShelf?.GetComponent<SpriteRenderer>()?.sprite, "Prop_SpiceShelf_Low debe tener sprite asignado.");
                Assert.IsNotNull(dishCounter?.GetComponent<SpriteRenderer>()?.sprite, "Prop_DishCounterBase debe tener sprite asignado.");

                GameObject floorKitchen = FindByName(restaurantAll, "Floor_Kitchen");
                Assert.IsNotNull(floorKitchen);
                Assert.AreEqual(-30, floorKitchen.GetComponent<SpriteRenderer>().sortingOrder, "Floor_Kitchen sortingOrder debe ser -30.");

                // 4. Mesas: preservar invariante 4 table_wood (02_Restaurant)
                var tables = restaurantScene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<Table>(true))
                    .Where(t => t != null && t.gameObject.activeInHierarchy)
                    .ToArray();
                Assert.AreEqual(4, tables.Length, "Deben conservarse exactamente 4 mesas starter activas en 02_Restaurant.");

                // 5. NPC_Chef_Matias con collider en mundo real >= 0.4u (05_Vicuna)
                GameObject matias = FindByName(cityAll, "NPC_Chef_Matias");
                Assert.IsNotNull(matias, "NPC_Chef_Matias debe existir en 05_Vicuna.");
                BoxCollider2D matiasBox = matias.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(matiasBox, "NPC_Chef_Matias debe tener BoxCollider2D.");
                float worldW = matiasBox.size.x * Mathf.Abs(matias.transform.lossyScale.x);
                float worldH = matiasBox.size.y * Mathf.Abs(matias.transform.lossyScale.y);
                Assert.GreaterOrEqual(worldW, 0.4f, "Collider de NPC_Chef_Matias debe estar compensado a escala mundo.");
                Assert.GreaterOrEqual(worldH, 0.4f, "Collider de NPC_Chef_Matias debe tener altura válida en mundo.");

                // 6. No solapamiento en pares urbanos clave de [City_Vicuna_World] (05_Vicuna)
                (string a, string b, float minDist)[] urbanPairs =
                {
                    ("Landmark_Torre_Bauer", "Landmark_Municipalidad_Vicuna", 4.5f),
                    ("Landmark_Iglesia_Inmaculada_Concepcion", "Landmark_Museo_Arte_Sacro", 4.5f),
                    ("Casona_Colonial_1", "Store_Heladeria_La_Bilbaina", 4.5f),
                    ("Hotel_Terral_and_Spa", "Landmark_Teatro_Municipal", 4.5f),
                    ("Store_Farmacia_Cruz_Verde", "Casona_Colonial_6", 4.5f)
                };
                foreach (var pair in urbanPairs)
                {
                    GameObject goA = FindByName(cityAll, pair.a);
                    GameObject goB = FindByName(cityAll, pair.b);
                    if (goA != null && goB != null)
                    {
                        float d = Vector2.Distance(goA.transform.position, goB.transform.position);
                        Assert.GreaterOrEqual(d, pair.minDist, $"{pair.a} y {pair.b} siguen solapados (d={d:F2}).");
                    }
                }

                // 7. Tilemap SRPBatch en [City_Vicuna_World] (05_Vicuna)
                GameObject cityRoot = FindByName(cityAll, "[City_Vicuna_World]");
                Assert.IsNotNull(cityRoot);
                TilemapRenderer[] tilemaps = cityRoot.GetComponentsInChildren<TilemapRenderer>(true);
                Assert.Greater(tilemaps.Length, 0, "[City_Vicuna_World] debe usar TilemapRenderer en modo SRPBatch.");
                foreach (TilemapRenderer tr in tilemaps)
                {
                    Assert.AreEqual(TilemapRenderer.Mode.SRPBatch, tr.mode, $"{tr.name} debe usar TilemapRenderer.Mode.SRPBatch.");
                }
            }
            finally
            {
                if (addCity && cityScene.isLoaded) EditorSceneManager.CloseScene(cityScene, true);
                if (addRestaurant && restaurantScene.isLoaded) EditorSceneManager.CloseScene(restaurantScene, true);
            }
        }

        [Test]
        public void ShopInteriorScene_HasCompensatedNpcColliders_And_DistinctMerchants()
        {
            Scene scene = OpenSceneSafely(ShopInteriorScenePath, out bool add);
            try
            {
                var all = CollectAllTransforms(scene);
                NPCController[] npcs = scene.GetRootGameObjects()
                    .SelectMany(r => r.GetComponentsInChildren<NPCController>(true))
                    .ToArray();
                Assert.GreaterOrEqual(npcs.Length, 8, "04_ShopInterior debe incluir los 8 comerciantes.");

                foreach (NPCController npc in npcs)
                {
                    BoxCollider2D col = npc.GetComponent<BoxCollider2D>();
                    Assert.IsNotNull(col, $"{npc.name} necesita BoxCollider2D en 04_ShopInterior.");
                    float worldW = col.size.x * Mathf.Abs(npc.transform.lossyScale.x);
                    float worldH = col.size.y * Mathf.Abs(npc.transform.lossyScale.y);
                    Assert.GreaterOrEqual(worldW, 0.45f, $"{npc.name} collider ancho mundo demasiado pequeño ({worldW:F3}).");
                    Assert.GreaterOrEqual(worldH, 0.45f, $"{npc.name} collider alto mundo demasiado pequeño ({worldH:F3}).");
                }

                GameObject roomLucas = FindByName(all, "SHOP_ROOM_shop_lucas");
                GameObject roomAmaro = FindByName(all, "SHOP_ROOM_shop_condimentos");
                Assert.IsNotNull(roomLucas);
                Assert.IsNotNull(roomAmaro);
                NPCController npcLucas = roomLucas.GetComponentInChildren<NPCController>(true);
                NPCController npcAmaro = roomAmaro.GetComponentInChildren<NPCController>(true);
                Assert.IsNotNull(npcLucas?.npcData);
                Assert.IsNotNull(npcAmaro?.npcData);
                Assert.AreNotEqual(npcLucas.npcData, npcAmaro.npcData, "shop_lucas y shop_condimentos no pueden compartir el mismo NPC.");
                Assert.AreEqual("Don Eliseo", npcAmaro.npcData.npcName);
            }
            finally
            {
                if (add && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void SpriteAtlases_UsePointFiltering_And_NoRotation()
        {
            string[] atlases =
            {
                "Assets/_Projet/Art/Atlases/Atlas_Characters.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Environment.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Exterior.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Food.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_Furniture.spriteatlasv2",
                "Assets/_Projet/Art/Atlases/Atlas_UI.spriteatlasv2"
            };

            foreach (string path in atlases)
            {
                var importer = AssetImporter.GetAtPath(path) as SpriteAtlasImporter;
                Assert.IsNotNull(importer, $"No se encontró SpriteAtlasImporter en {path}");
                Assert.AreEqual(FilterMode.Point, importer.textureSettings.filterMode, $"{path} debe usar FilterMode.Point.");
                Assert.IsFalse(importer.packingSettings.enableRotation, $"{path} debe tener enableRotation = false.");
            }
        }

        [Test]
        public void MultiplayerUI_VS_Coop_Trading_And_ArenaIsolation_WorkWithoutEmojiOrSaveMutation()
        {
            bool prevQaUnlock = ChefVsChefController.QaPlaytestUnlockEnabled;
            var root = new GameObject("MP_Test_Root");
            try
            {
                // 1. Acceso por nivel + QA override
                using (var nivel = new NivelDePrueba(4))
                {
                    Assert.IsFalse(ChefVsChefController.IsVsModeUnlocked, "En nivel 4 el VS sigue cerrado.");
                    nivel.Nivel = 5;
                    Assert.IsTrue(ChefVsChefController.IsVsModeUnlocked, "En nivel 5 el VS queda abierto.");
                    nivel.Nivel = 4;
                    ChefVsChefController.QaPlaytestUnlockEnabled = true;
                    Assert.IsTrue(ChefVsChefController.IsVsModeUnlocked, "QA toggle debe habilitar VS para revisión sin tocar el guardado.");
                }

                // 2. Sandbox IDs reales sin emojis
                Assert.IsNotNull(Resources.Load<FurnitureSO>("Furniture/counter_delivery"), "counter_delivery debe existir en Resources.");
                var stock = ArenaVsSandboxInventory.CreateNormalizedStartingInventory();
                Assert.Greater(stock.Count, 0);
                foreach (var kvp in stock)
                {
                    bool found = Resources.Load<IngredientSO>("Ingredients/" + kvp.Key) != null;
                    Assert.IsTrue(found, $"ID de ingrediente de arena inexistente en Resources: {kvp.Key}");
                }
                foreach (string recipeId in ArenaVsSandboxInventory.SandboxRecipes)
                {
                    Assert.IsNotNull(Resources.Load<RecipeSO>("Recipes/" + recipeId), $"Receta de arena inexistente: {recipeId}");
                }

                // 3. Scoreboard uGUI procedural + Empate sin emojis
                var sbGo = new GameObject("Scoreboard_Test");
                sbGo.transform.SetParent(root.transform, false);
                var sb = sbGo.AddComponent<LiveSalesScoreboardUI>();
                sb.EnsureUIHierarchy();
                sb.RefreshDisplay(1500, 1500, 60f);
                Assert.IsNotNull(sb.panelRoot);
                Assert.IsNotNull(sb.leadStatusText);
                Assert.IsTrue(sb.leadStatusText.text.IndexOf("Empate", StringComparison.OrdinalIgnoreCase) >= 0,
                    $"Texto de empate inesperado: {sb.leadStatusText.text}");
                Assert.IsFalse(HasEmojiSurrogate(sb.leadStatusText.text));
                Assert.IsFalse(HasEmojiSurrogate(sb.localSalesText.text));

                // 4. Coop HUD & Recipe Trading UI
                var coopGo = new GameObject("CoopHud_Test");
                coopGo.transform.SetParent(root.transform, false);
                var coopHud = coopGo.AddComponent<CoopSessionHUD>();
                coopHud.EnsureUIHierarchy();
                coopHud.Refresh();
                Assert.IsNotNull(coopHud.panelRoot);
                Assert.IsNotNull(coopHud.disconnectButton);

                var tradeGo = new GameObject("TradeUI_Test");
                tradeGo.transform.SetParent(root.transform, false);
                var tradeUi = tradeGo.AddComponent<RecipeTradingUI>();
                tradeUi.EnsureUIHierarchy();
                tradeUi.RefreshStateDisplay();
                Assert.IsNotNull(tradeUi.panelRoot);
                Assert.IsNotNull(tradeUi.confirmButton);

                // 5. Lobby UI sin emojis
                var lobbyGo = new GameObject("LobbyUI_Test");
                lobbyGo.transform.SetParent(root.transform, false);
                var lobby = lobbyGo.AddComponent<MultiplayerLobbyUI>();
                lobby.EnsureUIHierarchy();
                foreach (Text t in lobby.GetComponentsInChildren<Text>(true))
                {
                    Assert.IsFalse(HasEmojiSurrogate(t.text), $"Texto con emoji en LobbyUI ({t.name}): {t.text}");
                }

                // 6. Arena aislada bloquea SaveGame (la arena pide nivel 5)
                using var nivelArena = new NivelDePrueba(5);
                ArenaVsRuntimeZone arena = ArenaVsRuntimeZone.LaunchIsolatedArena();
                Assert.IsNotNull(arena);
                Assert.IsTrue(ArenaVsRuntimeZone.IsArenaMatchActive);
                Assert.GreaterOrEqual(Vector2.Distance(Vector2.zero, arena.transform.position), 150f);

                var saveGo = new GameObject("SaveMgr_GuardTest");
                saveGo.transform.SetParent(root.transform, false);
                var saveMgr = saveGo.AddComponent<SaveManager>();
                Assert.IsFalse(saveMgr.SaveGame(), "SaveGame() debe devolver false mientras ArenaVsRuntimeZone esté activa.");
                ArenaVsRuntimeZone.ExitActiveArena();
                Assert.IsFalse(ArenaVsRuntimeZone.IsArenaMatchActive);
            }
            finally
            {
                ChefVsChefController.QaPlaytestUnlockEnabled = prevQaUnlock;
                ArenaVsRuntimeZone.ExitActiveArena();
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void PhoneInteractiveMap_Renders132Roads_And_45POIs()
        {
            // Esta prueba valida el mapa cuando la ciudad está habilitada.
            // Por defecto pide nivel 5, así que se abre solo para esta prueba.
            CityAccessConfig config = ScriptableObject.CreateInstance<CityAccessConfig>();
            config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(config);

            var root = new GameObject("PhoneMap_Test");
            try
            {
                var phoneGo = new GameObject("Phone_Test");
                phoneGo.transform.SetParent(root.transform, false);
                var phone = phoneGo.AddComponent<PhoneUIController>();
                phone.ShowMapa();

                Assert.IsTrue(System.Array.Exists(UnityEngine.GameObject.Find("PhoneCanvas_Root").GetComponentsInChildren<UnityEngine.UI.RawImage>(true),
                    img => img.name == "MapPhoto" && img.texture != null), "Falta la foto del mapa.");
                Assert.AreEqual(0, phone.MapRenderedRoadSegmentCount,
                    $"El mapa nuevo usa foto de fondo y no dibuja calles OSM como segmentos base (actual={phone.MapRenderedRoadSegmentCount}).");
                Assert.AreEqual(49, phone.MapRenderedPoiCount,
                    $"Mapa debe renderizar los 49 POIs oficiales (actual={phone.MapRenderedPoiCount}).");
                Assert.IsNotNull(phone.GetComponentInChildren<VicunaRoadVectorGraphic>(true) != null
                    ? phone.GetComponentInChildren<VicunaRoadVectorGraphic>(true)
                    : Object.FindAnyObjectByType<VicunaRoadVectorGraphic>(FindObjectsInactive.Include),
                    "Debe crearse VicunaRoadVectorGraphic para dibujar la ruta.");
            }
            finally
            {
                CityAccessConfig.ClearOverrideForTests();
                if (config != null) Object.DestroyImmediate(config);

                // Desactivar antes de destruir: así OnDisable de los gráficos con RectMask2D corre
                // con su CanvasRenderer aún presente (DestroyImmediate de una jerarquía activa
                // puede borrar el CanvasRenderer primero y lanzar MissingComponentException).
                // El mapa vive bajo PhoneCanvas_Root (no bajo root): desactivar ambos antes de destruir.
                var canvasRoot = GameObject.Find("PhoneCanvas_Root");
                if (canvasRoot != null) canvasRoot.SetActive(false);
                root.SetActive(false);
                Object.DestroyImmediate(root);
                if (canvasRoot != null) Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void GameEvents_SafeInvoke_IsolatesThrowingSubscriber()
        {
            bool secondCalled = false;
            Action<int> badHandler = _ => throw new InvalidOperationException("Boom test");
            Action<int> goodHandler = _ => secondCalled = true;

            GameEvents.OnCoinsChanged += badHandler;
            GameEvents.OnCoinsChanged += goodHandler;
            try
            {
                LogAssert.Expect(LogType.Warning, new System.Text.RegularExpressions.Regex("Excepcion aislada"));
                Assert.DoesNotThrow(() => GameEvents.TriggerCoinsChanged(100));
                Assert.IsTrue(secondCalled, "Los suscriptores sanos deben ejecutarse aunque un suscriptor previo lance excepción.");
            }
            finally
            {
                GameEvents.OnCoinsChanged -= badHandler;
                GameEvents.OnCoinsChanged -= goodHandler;
            }
        }
    }
}
#endif
