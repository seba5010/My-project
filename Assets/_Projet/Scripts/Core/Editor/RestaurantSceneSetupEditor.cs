#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.UI.MainMenu;
using VillaDelChef.NPC;
using VillaDelChef.Farming;
using VillaDelChef.Restaurant;
using VillaDelChef.Crafting;
using VillaDelChef.Preservation;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    [NUnit.Framework.Category("VDC_COCINA_CONTINUA")]
    public class KitchenPlanGeometryTests
    {
        [NUnit.Framework.Test]
        public void PaintedRunCoversEachWallExceptDoorAndSupportsAllThreeAppliances()
        {
            var root = new GameObject("QA_KitchenWalls");
            try
            {
                foreach (var slot in KitchenLayoutPlan.Slots)
                {
                    var go = new GameObject(slot.id, typeof(SpriteRenderer), typeof(BoxCollider2D));
                    go.transform.SetParent(root.transform);
                    var module = go.AddComponent<GridObject>();
                    module.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + slot.id);
                    RestaurantSceneSetupEditor.ConfigureCanonicalGridObject(module, slot.position);
                }
                var modules = root.GetComponentsInChildren<GridObject>();
                NUnit.Framework.Assert.IsTrue(KitchenRunContinuity.InstallForModules(modules));
                foreach (var module in modules)
                {
                    if (!KitchenModuleRules.IsCounterAppliance(module.furnitureData)) continue;
                    NUnit.Framework.Assert.IsTrue(KitchenRunContinuity.HasCounterUnder(module.transform.position));
                    var visual = module.transform.Find("KitchenVisual");
                    NUnit.Framework.Assert.IsTrue(visual != null);
                    NUnit.Framework.Assert.Greater(visual.GetComponent<SpriteRenderer>().sortingOrder,
                        module.GetComponent<SpriteRenderer>().sortingOrder);
                }
                for (int y = 1; y <= 5; y++)
                for (int x = 8; x <= 23; x++)
                {
                    bool expected = y == 1 || (y == 5 && x != 13);
                    foreach (float edge in new[] { 0.001f, 0.999f })
                        NUnit.Framework.Assert.AreEqual(expected, KitchenRunContinuity.HasCounterUnder(
                            new Vector3(x - 16f + edge, y - 11.5f)), $"({x},{y})");
                }
            }
            finally
            {
                KitchenRunContinuity.Clear();
                Object.DestroyImmediate(root);
            }
        }

        [NUnit.Framework.Test]
        public void CatalogFootprintsMatchR15AndLeaveAllApproachesOpen()
        {
            var occupied = new System.Collections.Generic.HashSet<Vector2Int>();
            void Check(string id, int x, int y, int width)
            {
                var item = Resources.Load<FurnitureSO>("Furniture/" + id);
                NUnit.Framework.Assert.IsTrue(item != null, id);
                NUnit.Framework.Assert.AreEqual(new Vector2Int(x, y), KitchenLayoutPlan.PositionOf(id, y), id);
                NUnit.Framework.Assert.AreEqual(new Vector2Int(width, 1), KitchenModuleRules.Dimensions(item), id);
                for (int i = x; i < x + width; i++)
                    NUnit.Framework.Assert.IsTrue(occupied.Add(new Vector2Int(i, y)), id);
            }

            NUnit.Framework.Assert.AreEqual(15, KitchenLayoutPlan.Slots.Length);
            Check("kitchen_worktop_compact", 14, 1, 1);
            Check("stove_01", 9, 1, 2);
            Check("station_freidora", 11, 1, 1);
            Check("grill_01", 12, 1, 2);
            Check("station_horno_industrial", 15, 1, 2);
            Check("kitchen_worktop", 17, 1, 2);
            Check("counter_delivery", 20, 1, 2);
            Check("station_fregadero", 9, 5, 2);
            Check("station_procesador", 11, 5, 1);
            Check("station_mesaamasado", 14, 5, 2);
            Check("kitchen_worktop", 16, 5, 2);
            Check("station_congelador", 18, 5, 1);
            Check("station_refrigerador", 19, 5, 2);
            Check("station_molino", 21, 5, 1);
            Check("station_microondas", 22, 5, 1);

            // Side props and the landing surface between grill and ovens.
            foreach (int x in new[] { 8, 19, 22, 23 })
                NUnit.Framework.Assert.IsTrue(occupied.Add(new Vector2Int(x, 1)));
            foreach (int x in new[] { 8, 12, 23 })
                NUnit.Framework.Assert.IsTrue(occupied.Add(new Vector2Int(x, 5)));
            for (int y = 1; y <= 5; y++)
            for (int x = 8; x <= 23; x++)
                NUnit.Framework.Assert.AreEqual(y == 1 || (y == 5 && x != 13),
                    occupied.Contains(new Vector2Int(x, y)), $"({x},{y})");
        }

        [NUnit.Framework.Test]
        public void KitchenDoorSpriteFitsOneCellWideAndNormalDoorHeight()
        {
            Sprite door = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Doors/door_kitchen_closed.png");
            NUnit.Framework.Assert.IsNotNull(door, "Debe existir el sprite de la puerta interior de cocina.");
            float scale = KitchenModuleRules.ComputeDoorScale(door.bounds, 1f);
            NUnit.Framework.Assert.LessOrEqual(door.bounds.size.x * scale, 1.001f,
                "La puerta no puede medir mas de una casilla de ancho.");
            NUnit.Framework.Assert.LessOrEqual(door.bounds.size.y * scale, KitchenModuleRules.DoorHeightCells + 0.001f,
                "La puerta no puede superar el alto normal de puerta.");
            NUnit.Framework.Assert.Greater(door.bounds.size.y * scale, 1.5f,
                "La puerta debe conservar un alto visible de puerta, no quedar aplastada.");
        }
    }
    public static class RestaurantSceneSetupEditor
    {
        [InitializeOnLoadMethod]
        private static void RegisterKitchenPreview()
        {
            EditorSceneManager.sceneOpened -= RefreshKitchenPreview;
            EditorSceneManager.sceneOpened += RefreshKitchenPreview;
        }

        private static void RefreshKitchenPreview(UnityEngine.SceneManagement.Scene scene, OpenSceneMode mode)
        {
            if (mode == OpenSceneMode.Single && scene.path == "Assets/_Projet/Scenes/02_Restaurant.unity")
                KitchenRunContinuity.Install(force: true);
        }

        // The Lote 04 cart is a 256 px sprite at the canonical furniture PPU 32.
        // This scale keeps it comparable to the surrounding 1x1/2x1 modules.
        private const float ServiceCartPresentationScale = 0.18f;
        // BasicPack directional sheets use 627 px cells. These scales keep floor
        // props inside one cell and countertop props visibly smaller than the host.
        private const float WasteBinPresentationScale = 0.05f;
        internal const float BasicPackCountertopScale = 0.04f;
        private const float PantryPresentationScale = 0.18f;

        [InitializeOnLoadMethod]
        private static void AutoSetupScenesOnEditorLoad()
        {
            EditorApplication.delayCall += () =>
            {
                if (!SessionState.GetBool("VDC.KitchenStarterQA.Active", false) &&
                    !VillaDelChef.Save.SaveManager.InMemoryFirstSession)
                    SetPlayModeStartSceneToBoot();

                if (System.IO.File.Exists("Temp/regen_scenes_trigger.flag"))
                {
                    try { System.IO.File.Delete("Temp/regen_scenes_trigger.flag"); } catch {}
                    Debug.Log("[RestaurantSceneSetupEditor] Trigger de regeneración forzada detectado. Reconstruyendo Restaurant y MainMenu...");
                    SetupMainMenuScene();
                    SetupRestaurantScene();
                    Debug.Log("[RestaurantSceneSetupEditor] ¡Escenas Restaurant y MainMenu actualizadas con éxito!");
                    return;
                }

                // Only generate scenes if they are completely missing on disk
                if (!System.IO.File.Exists("Assets/_Projet/Scenes/00_Boot.unity") ||
                    !System.IO.File.Exists("Assets/_Projet/Scenes/01_MainMenu.unity") ||
                    !System.IO.File.Exists("Assets/_Projet/Scenes/02_Restaurant.unity") ||
                    !System.IO.File.Exists("Assets/_Projet/Scenes/03_Prologue.unity"))
                {
                    Debug.Log("[RestaurantSceneSetupEditor] Escenas faltantes en disco. Inicializando configuración automática...");
                    SetupAllScenes();
                }
            };
        }

        public static void SetPlayModeStartSceneToBoot()
        {
            var bootSceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Projet/Scenes/00_Boot.unity");
            if (bootSceneAsset != null)
            {
                EditorSceneManager.playModeStartScene = bootSceneAsset;
            }
        }

        [MenuItem("Tools/Villa del Chef/UI/Dock Clock Widget in TopBar", false, 15)]
        public static void DockClockWidgetInTopBarMenu()
        {
            var topBarGO = GameObject.Find("TopBar");
            if (topBarGO == null)
            {
                Debug.LogWarning("[RestaurantSceneSetupEditor] No se encontró el objeto 'TopBar' en la escena activa.");
                return;
            }

            Transform existingClock = topBarGO.transform.Find("ClockWidget_TopRight");
            GameObject clockGO;
            if (existingClock != null)
            {
                clockGO = existingClock.gameObject;
            }
            else
            {
                clockGO = new GameObject("ClockWidget_TopRight", typeof(RectTransform), typeof(VillaDelChef.UI.DayNightClockUI));
                clockGO.transform.SetParent(topBarGO.transform, false);
                Undo.RegisterCreatedObjectUndo(clockGO, "Dock Clock Widget in TopBar");
            }

            var clockUI = clockGO.GetComponent<VillaDelChef.UI.DayNightClockUI>();
            clockUI.EnsureLayoutIntegrity();
            EditorUtility.SetDirty(clockGO);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("[RestaurantSceneSetupEditor] ¡ClockWidget_TopRight anclado con éxito a la derecha del TopBar!");
        }

        [MenuItem("Tools/Villa del Chef/Abrir Escena del Restaurante (02_Restaurant)", false, -10)]
        public static void OpenRestaurantSceneInEditor()
        {
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                var sceneView = SceneView.lastActiveSceneView;
                if (sceneView != null) sceneView.Focus();
                Debug.Log("<color=green><b>[Villa del Chef] ¡Escena 02_Restaurant abierta en el Editor con éxito!</b></color>");
            }
        }

        [MenuItem("Tools/Villa del Chef/UI/Adaptar Canvas a Cámara (Screen Space Camera)", false, 50)]
        public static void AdaptCanvasToCameraInActiveScene()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[RestaurantSceneSetupEditor] No se encontró ningún Canvas en la escena activa.");
                return;
            }

            Camera mainCam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (mainCam == null)
            {
                Debug.LogWarning("[RestaurantSceneSetupEditor] No se encontró ninguna Cámara en la escena activa.");
                return;
            }

            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = mainCam;
            canvas.planeDistance = 10f;
            canvas.sortingOrder = VillaDelChef.UI.KitchenStationView.HudSortingOrder;
            EditorUtility.SetDirty(canvas);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("<color=green><b>[Villa del Chef] ¡Canvas adaptado exitosamente a ScreenSpaceCamera! Ahora la UI enmarca directamente la cámara y el restaurante en la vista de Escena.</b></color>");
        }

        [MenuItem("Tools/Villa del Chef/UI/Actualizar y Embellecer Interfaz (HD 3D)", false, 40)]
        public static void UpgradeAndBeautifyHUD()
        {
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                Debug.LogWarning("[RestaurantSceneSetupEditor] No se encontró Canvas en la escena activa.");
                return;
            }

            // 1. Asegurar ScreenSpaceCamera y 3x DPI de fuentes
            Camera mainCam = Camera.main ?? Object.FindAnyObjectByType<Camera>();
            if (mainCam != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = mainCam;
                canvas.planeDistance = 10f;
                canvas.sortingOrder = VillaDelChef.UI.KitchenStationView.HudSortingOrder;
            }

            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.matchWidthOrHeight = 0.5f;
                scaler.dynamicPixelsPerUnit = 3f;
                scaler.referencePixelsPerUnit = 100f;
            }

            // 2. Sprites HD 3D
            Sprite topBarSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_topbar_wood_plaque.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_badge_pill_wood.png");
            Sprite starIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/ui_icon_star_3d.png");
            Sprite coinIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/ui_icon_coin_3d.png");
            Sprite heartIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/ui_icon_heart_3d.png");
            Sprite btnClosedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_status_closed.png");
            Sprite btnStaffSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_staff_crest.png");
            Sprite sideBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_action_sidebar.png");

            // 3. Reconstruir TopBar
            Transform topBarTr = canvas.transform.Find("SafeAreaContainer/HUD/TopBar") ?? canvas.transform.Find("HUD/TopBar");
            HUDController hud = Object.FindAnyObjectByType<HUDController>();
            if (topBarTr != null && hud != null)
            {
                Image topBarImg = topBarTr.GetComponent<Image>();
                if (topBarImg != null && topBarSprite != null)
                {
                    topBarImg.sprite = topBarSprite;
                    topBarImg.type = Image.Type.Sliced;
                    topBarImg.color = Color.white;
                }

                // Destruir badges antiguos para recrearlos en HD
                Transform oldLevel = topBarTr.Find("LevelBadge") ?? topBarTr.Find("LevelText");
                if (oldLevel != null) Object.DestroyImmediate(oldLevel.gameObject);

                Transform oldCoins = topBarTr.Find("CoinsBadge") ?? topBarTr.Find("CoinsText");
                if (oldCoins != null) Object.DestroyImmediate(oldCoins.gameObject);

                Transform oldRep = topBarTr.Find("RepBadge") ?? topBarTr.Find("RepText");
                if (oldRep != null) Object.DestroyImmediate(oldRep.gameObject);

                var levelBadge = CreatePillBadge(topBarTr.gameObject, "LevelBadge", starIcon, "Nivel 1", new Vector2(16f, 0f), new Vector2(150f, 48f), new Color(1f, 0.94f, 0.65f), pillSprite);
                hud.levelText = levelBadge.labelText;

                var coinsBadge = CreatePillBadge(topBarTr.gameObject, "CoinsBadge", coinIcon, "$ 250", new Vector2(372f, 0f), new Vector2(160f, 48f), new Color(1f, 0.92f, 0.55f), pillSprite);
                hud.coinsText = coinsBadge.labelText;

                var repBadge = CreatePillBadge(topBarTr.gameObject, "RepBadge", heartIcon, "10", new Vector2(544f, 0f), new Vector2(115f, 48f), new Color(1f, 0.65f, 0.72f), pillSprite);
                hud.reputationText = repBadge.labelText;

                // Botón CERRADO / ABIERTO
                if (hud.openCloseButton != null)
                {
                    var img = hud.openCloseButton.GetComponent<Image>();
                    if (img != null && btnClosedSprite != null) { img.sprite = btnClosedSprite; img.type = Image.Type.Sliced; img.color = Color.white; }
                    var rt = hud.openCloseButton.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(135f, 46f);
                    rt.anchoredPosition = new Vector2(675f, 0f);
                    if (hud.openCloseText != null) { hud.openCloseText.text = "CERRADO"; hud.openCloseText.fontSize = 18; hud.openCloseText.font = UIFontHelper.GetCozyFont(); }
                }

                // Botón PERSONAL
                if (hud.staffButton != null)
                {
                    var img = hud.staffButton.GetComponent<Image>();
                    if (img != null && btnStaffSprite != null) { img.sprite = btnStaffSprite; img.type = Image.Type.Sliced; img.color = Color.white; }
                    var rt = hud.staffButton.GetComponent<RectTransform>();
                    rt.sizeDelta = new Vector2(140f, 46f);
                    rt.anchoredPosition = new Vector2(825f, 0f);
                    var txt = hud.staffButton.GetComponentInChildren<Text>();
                    if (txt != null) { txt.text = "PERSONAL"; txt.fontSize = 17; txt.font = UIFontHelper.GetCozyFont(); }
                }

                // Slider XP HD
                Transform sliderTr = topBarTr.Find("XPSlider");
                if (sliderTr != null)
                {
                    Sprite xpBg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_xp_bar_bg.png");
                    Sprite xpFill = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_xp_bar_fill.png");
                    Image bg = sliderTr.Find("Background")?.GetComponent<Image>();
                    if (bg != null && xpBg != null) { bg.sprite = xpBg; bg.type = Image.Type.Sliced; bg.color = Color.white; }
                    Image fill = sliderTr.Find("Fill Area/Fill")?.GetComponent<Image>();
                    if (fill != null && xpFill != null) { fill.sprite = xpFill; fill.type = Image.Type.Sliced; fill.color = Color.white; }
                    Text xpT = sliderTr.Find("XPText")?.GetComponent<Text>();
                    if (xpT != null) { xpT.font = UIFontHelper.GetCozyFont(); xpT.fontSize = 13; }
                }

                // Botones SideBar
                Transform sideBarTr = canvas.transform.Find("SafeAreaContainer/HUD/SideBar") ?? canvas.transform.Find("HUD/SideBar");
                if (sideBarTr != null && sideBtnSprite != null)
                {
                    foreach (var btn in sideBarTr.GetComponentsInChildren<Button>(true))
                    {
                        var img = btn.GetComponent<Image>();
                        if (img != null) { img.sprite = sideBtnSprite; img.type = Image.Type.Sliced; img.color = Color.white; }
                        var txt = btn.GetComponentInChildren<Text>();
                        if (txt != null) { txt.font = UIFontHelper.GetCozyFont(); txt.fontSize = 18; txt.color = new Color(1f, 0.96f, 0.88f); }
                    }
                }
            }

            // 4. Actualizar todos los Text de la escena completa a Fredoka-Bold con sombras
            Font cozy = UIFontHelper.GetCozyFont();
            Text[] allTexts = Object.FindObjectsByType<Text>(FindObjectsInactive.Include);
            foreach (var t in allTexts)
            {
                if (t != null)
                {
                    t.font = cozy;
                    if (t.GetComponent<Shadow>() == null)
                    {
                        var s = t.gameObject.AddComponent<Shadow>();
                        s.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
                        s.effectDistance = new Vector2(1.5f, -1.5f);
                        s.useGraphicAlpha = true;
                    }
                }
            }

            // 5. Inicializar o Embellecer Teléfono Móvil en la Escena
            SetupPhoneInSceneMenu();

            EditorUtility.SetDirty(canvas);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"<color=green><b>[Villa del Chef] ¡Interfaz embellecida a HD 3D con éxito! {allTexts.Length} textos actualizados con Fredoka-Bold y sombras direccionales.</b></color>");
        }

        [MenuItem("Tools/Villa del Chef/UI/Instanciar o Previsualizar Teléfono en Escena", false, 42)]
        public static void SetupPhoneInSceneMenu()
        {
            var existingPhone = Object.FindAnyObjectByType<PhoneUIController>();
            if (existingPhone == null)
            {
                var phoneGO = new GameObject("VillaPhone_Runtime");
                phoneGO.AddComponent<VillaDelChef.Phone.PhoneShopService>();
                phoneGO.AddComponent<VillaDelChef.Phone.CustomRadioManager>();
#if VDC_ENABLE_STREAMING_BRIDGES // Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md (R29: Spotify desactivado)
                phoneGO.AddComponent<VillaDelChef.Phone.SpotifyRemoteBridge>();
#endif
                existingPhone = phoneGO.AddComponent<PhoneUIController>();
                Undo.RegisterCreatedObjectUndo(phoneGO, "Instantiate VillaPhone");
            }
            existingPhone.EnsureUIBuilt();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("<color=green><b>[Villa del Chef] ¡Teléfono de la Villa instanciado en la escena! Ahora puedes previsualizar y editar el Teléfono directamente en el Editor.</b></color>");
        }

        [MenuItem("Tools/Villa del Chef/Setup ALL Scenes (Boot, Menu, Restaurant, Prologue)", false, 0)]
        public static void SetupAllScenes()
        {
            if (!System.IO.Directory.Exists("Assets/_Projet/Scenes"))
            {
                System.IO.Directory.CreateDirectory("Assets/_Projet/Scenes");
            }

            // 0. Generate procedural floor/stall pixel art and configure ScriptableObjects
            ArtAssetGenerator.GenerateAllSprites();
            PixelArtAssetPostprocessor.ConfigureAllExistingSprites();
            AssetDatabasePopulator.GenerateAllScriptableObjects();

            SetupBootScene();
            SetupMainMenuScene();
            SetupRestaurantScene();
            SetupPrologueScene();

            // Set all 4 in Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene("Assets/_Projet/Scenes/00_Boot.unity", true),
                new EditorBuildSettingsScene("Assets/_Projet/Scenes/01_MainMenu.unity", true),
                new EditorBuildSettingsScene("Assets/_Projet/Scenes/02_Restaurant.unity", true),
                new EditorBuildSettingsScene("Assets/_Projet/Scenes/03_Prologue.unity", true)
            };

            SetPlayModeStartSceneToBoot();

            Debug.Log("[RestaurantSceneSetupEditor] ¡Las 4 escenas (00_Boot, 01_MainMenu, 02_Restaurant, 03_Prologue) han sido generadas y registradas con éxito!");
        }

        private static GameObject FindInScene(UnityEngine.SceneManagement.Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                var trs = root.GetComponentsInChildren<Transform>(true);
                foreach (var tr in trs)
                {
                    if (tr.gameObject.name == name) return tr.gameObject;
                }
            }
            return null;
        }

        private static GameObject EnsureSpriteProp(
            UnityEngine.SceneManagement.Scene scene,
            GameObject parent,
            string name,
            string spritePath,
            Vector3 position,
            float scale,
            int sortingOrder)
        {
            GameObject prop = FindInScene(scene, name);
            if (prop == null) prop = new GameObject(name);
            if (parent != null && prop.transform.parent != parent.transform)
                prop.transform.SetParent(parent.transform, true);

            SpriteRenderer renderer = prop.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = prop.AddComponent<SpriteRenderer>();
            renderer.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            // El margen hasta la base se midió en la vista trasera de estas dos hojas.
            if (name == "Prop_Prep_IngredientContainers" || name == "Prop_Prep_StandMixer")
            {
                string back = System.IO.Path.GetFileNameWithoutExtension(spritePath) + "_back";
                foreach (var asset in AssetDatabase.LoadAllAssetsAtPath(spritePath))
                    if (asset is Sprite sprite && sprite.name == back) renderer.sprite = sprite;
            }
            renderer.enabled = !KitchenFurniturePresentation.IsLegacyUtensil(name);
            renderer.sortingOrder = sortingOrder;

            prop.transform.position = position;
            prop.transform.localRotation = Quaternion.identity;
            prop.transform.localScale = Vector3.one * scale;
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(prop);
            return prop;
        }

        internal static void ConfigureCanonicalGridObject(GridObject gridObject, Vector2Int position)
        {
            if (gridObject == null || gridObject.furnitureData == null) return;
            Vector2Int dimensions = KitchenModuleRules.Dimensions(gridObject.furnitureData);
            gridObject.gridPosition = position;
            gridObject.rotationDegrees = 0;
            gridObject.overrideSizeX = 0;
            gridObject.overrideSizeY = 0;
            gridObject.blocksWalkability = true;
            gridObject.transform.position = GridToWorldEditor(position, dimensions.x, dimensions.y);
            gridObject.transform.localRotation = Quaternion.identity;
            gridObject.transform.localScale = Vector3.one;

            SpriteRenderer renderer = gridObject.GetComponent<SpriteRenderer>();
            if (renderer == null) renderer = gridObject.gameObject.AddComponent<SpriteRenderer>();
            Sprite sprite = gridObject.furnitureData.GetDirectionalSprite(0, out bool flipX);
            if (sprite != null) renderer.sprite = sprite;
            renderer.flipX = flipX;
            renderer.enabled = true;
            renderer.sortingOrder = Mathf.Max(2, renderer.sortingOrder);
            ConfigureCounterStation(gridObject);
            KitchenFurniturePresentation.Ensure(gridObject);
            EditorUtility.SetDirty(gridObject);
            EditorUtility.SetDirty(renderer);
            EditorUtility.SetDirty(gridObject.gameObject);
        }

        internal static void ConfigureCounterStation(GridObject station)
        {
            if (station == null || station.furnitureData == null) return;
            string id = station.furnitureData.furnitureID;
            if (id != "station_procesador" && id != "station_molino" && id != "station_microondas") return;
            var renderer = station.GetComponent<SpriteRenderer>();
            if (renderer != null && station.furnitureData.spriteFront != null)
                renderer.sprite = station.furnitureData.spriteFront;
            // Persist the presenter only. The shared run and visual children are rebuilt on load.
            if (!station.TryGetComponent<KitchenFurniturePresentation>(out _))
                station.gameObject.AddComponent<KitchenFurniturePresentation>();
        }

        private static void EnsureCanonicalKitchenShell(
            UnityEngine.SceneManagement.Scene scene,
            GameObject structureRoot)
        {
            Sprite partitionSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/wall_kitchen_partition.png");
            GameObject left = EnsureSpriteProp(scene, structureRoot, "Wall_Kitchen_Partition_Left",
                "Assets/_Projet/Art/Construction/wall_kitchen_partition.png",
                GridToWorldEditor(new Vector2Int(8, 6), 5, 1), 1f, -10);
            SpriteRenderer leftRenderer = left.GetComponent<SpriteRenderer>();
            leftRenderer.sprite = partitionSprite;
            leftRenderer.drawMode = SpriteDrawMode.Tiled;
            leftRenderer.size = new Vector2(5f, 1f);
            BoxCollider2D leftCollider = left.GetComponent<BoxCollider2D>();
            if (leftCollider == null) leftCollider = left.AddComponent<BoxCollider2D>();
            leftCollider.isTrigger = false;
            leftCollider.size = new Vector2(5f, 1f);

            GameObject right = EnsureSpriteProp(scene, structureRoot, "Wall_Kitchen_Partition_Right",
                "Assets/_Projet/Art/Construction/wall_kitchen_partition.png",
                GridToWorldEditor(new Vector2Int(14, 6), 10, 1), 1f, -10);
            SpriteRenderer rightRenderer = right.GetComponent<SpriteRenderer>();
            rightRenderer.sprite = partitionSprite;
            rightRenderer.drawMode = SpriteDrawMode.Tiled;
            rightRenderer.size = new Vector2(10f, 1f);
            BoxCollider2D rightCollider = right.GetComponent<BoxCollider2D>();
            if (rightCollider == null) rightCollider = right.AddComponent<BoxCollider2D>();
            rightCollider.isTrigger = false;
            rightCollider.size = new Vector2(10f, 1f);

            Sprite kitchenDoorSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Doors/door_kitchen_closed.png");
            // El sprite de la puerta mide 2x4 celdas a PPU 16. Se encoge a una celda de ancho
            // y dos de alto (alto normal de puerta) para no tapar el meson ni los muebles de la fila 5.
            float kitchenDoorScale = kitchenDoorSprite != null
                ? KitchenModuleRules.ComputeDoorScale(kitchenDoorSprite.bounds, 1f)
                : 1f;
            GameObject door = EnsureSpriteProp(scene, structureRoot, "Door_Kitchen",
                "Assets/_Projet/Art/Construction/Doors/door_kitchen_closed.png",
                GridToWorldEditor(new Vector2Int(13, 6), 1, 1) + new Vector3(0f, 0.5f, 0f), kitchenDoorScale, 4);
            DoorController controller = door.GetComponent<DoorController>();
            if (controller == null) controller = door.AddComponent<DoorController>();
            controller.spriteClosed = kitchenDoorSprite;
            controller.spriteOpen = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Doors/door_kitchen_open.png");
            controller.sfxDoorOpen = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_open.wav");
            controller.sfxDoorClose = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_close.wav");
            BoxCollider2D doorCollider = door.GetComponent<BoxCollider2D>();
            if (doorCollider == null) doorCollider = door.AddComponent<BoxCollider2D>();
            doorCollider.isTrigger = true;
            doorCollider.size = new Vector2(1.2f, 1.8f);
            doorCollider.offset = new Vector2(0f, -0.15f);
            EditorUtility.SetDirty(controller);
            EditorUtility.SetDirty(doorCollider);
        }

        private static void SeatFloorProp(GameObject prop, Rect ink, float scale)
        {
            var source = prop.GetComponent<SpriteRenderer>();
            if (source == null || source.sprite == null) return;
            var sprite = source.sprite;
            var child = prop.transform.Find("FloorVisual");
            if (child == null)
            {
                child = new GameObject("FloorVisual", typeof(SpriteRenderer)).transform;
                child.SetParent(prop.transform, false);
            }
            var visual = child.GetComponent<SpriteRenderer>();
            visual.sprite = sprite;
            visual.sortingLayerID = source.sortingLayerID;
            visual.sortingOrder = source.sortingOrder;
            float pixel = scale / sprite.pixelsPerUnit;
            child.localScale = Vector3.one * (scale / prop.transform.localScale.x);
            child.position = prop.transform.position + new Vector3(
                (sprite.pivot.x - ink.center.x) * pixel,
                -0.44f + (sprite.pivot.y - sprite.rect.height + ink.yMax) * pixel, 0);
            source.enabled = false;
            EditorUtility.SetDirty(source);
            EditorUtility.SetDirty(visual);
        }

        private static void EnsureCanonicalKitchenSupportProps(
            UnityEngine.SceneManagement.Scene scene,
            GameObject stationsRoot)
        {
            EnsureSpriteProp(scene, stationsRoot, "Prop_SpiceShelf_Low",
                "Assets/_Projet/Art/Furniture/Kitchen/Shelves/wall_shelf_spices.png",
                new Vector3(-7.50f, -10.50f, 0f), 0.75f, 5);
            EnsureSpriteProp(scene, stationsRoot, "Prop_CookingPot",
                "Assets/_Projet/Art/Kitchen/BasicPack/lidded_pot.png",
                new Vector3(-6.28f, -10.16f, 0f), BasicPackCountertopScale, 5);
            var dishBase = EnsureSpriteProp(scene, stationsRoot, "Prop_DishCounterBase",
                "Assets/_Projet/Art/Furniture/Kitchen/Counters/counter_kitchen_steel_cabinet.png",
                GridToWorldEditor(new Vector2Int(19, 1), 1, 1) + Vector3.up * (KitchenModuleJoin.Foot + 22f / KitchenModuleJoin.PixelsPerCell - 0.5f), 1f, 2);
            dishBase.transform.localScale = Vector3.one;
            var dishRack = EnsureSpriteProp(scene, stationsRoot, "Prop_DishRack",
                "Assets/_Projet/Art/Kitchen/BasicPack/dish_rack.png",
                dishBase.transform.position, BasicPackCountertopScale, 5);

            EnsureSpriteProp(scene, stationsRoot, "Prop_Prep_CuttingBoard",
                "Assets/_Projet/Art/Kitchen/BasicPack/cutting_board.png",
                new Vector3(-1.42f, -6.30f, 0f), BasicPackCountertopScale, 5);
            EnsureSpriteProp(scene, stationsRoot, "Prop_Prep_ChefKnife",
                "Assets/_Projet/Art/Kitchen/BasicPack/chef_knife.png",
                new Vector3(-0.62f, -6.30f, 0f), BasicPackCountertopScale, 5);
            EnsureSpriteProp(scene, stationsRoot, "Prop_Prep_IngredientContainers",
                "Assets/_Projet/Art/Kitchen/BasicPack/ingredient_containers.png",
                new Vector3(0.58f, -6.30f, 0f), BasicPackCountertopScale, 5);
            EnsureSpriteProp(scene, stationsRoot, "Prop_Prep_StandMixer",
                "Assets/_Projet/Art/Kitchen/BasicPack/stand_mixer.png",
                new Vector3(1.45f, -6.27f, 0f), BasicPackCountertopScale, 5);

            // La estantería duplicaba exactamente la celda del molino y aglomeraba la
            // zona norte. El almacenamiento funcional queda representado por sus módulos.
            GameObject obsoletePantry = FindInScene(scene, "Prop_PantryShelf");
            if (obsoletePantry != null) Object.DestroyImmediate(obsoletePantry);
            EnsureSpriteProp(scene, stationsRoot, "Prop_Plant_Wash",
                "Assets/_Projet/Art/Furniture/Plants/plant_potted.png",
                new Vector3(-7.5f, -6.44f, 0f), 1f, 4);
            EnsureSpriteProp(scene, stationsRoot, "Prop_Plant_Storage",
                "Assets/_Projet/Art/Furniture/Plants/plant_potted.png",
                new Vector3(7.5f, -6.44f, 0f), 1f, 4);
            EnsureSpriteProp(scene, stationsRoot, "Prop_Plant_Dispatch",
                "Assets/_Projet/Art/Furniture/Plants/plant_potted.png",
                new Vector3(7.50f, -10.44f, 0f), 1f, 4);

            var bin = EnsureSpriteProp(scene, stationsRoot, "Prop_WasteBin",
                "Assets/_Projet/Art/Kitchen/BasicPack/waste_bin.png",
                GridToWorldEditor(new Vector2Int(12, 5), 1, 1), WasteBinPresentationScale, 6);
            var cart = EnsureSpriteProp(scene, stationsRoot, "Prop_CartService",
                "Assets/_Projet/Art/Furniture/Kitchen/Lote04/cart_service_wood_front.png",
                GridToWorldEditor(new Vector2Int(22, 1), 1, 1), ServiceCartPresentationScale, 4);
            // Painted rectangles in sprite pixels from the top left. Keep interaction roots fixed.
            SeatFloorProp(bin, new Rect(201, 138, 286, 427), WasteBinPresentationScale);
            SeatFloorProp(cart, new Rect(24, 40, 207, 205), 0.145f);

            // Anclar props decorativos sobre la cubierta de sus muebles anfitriones (VDC-K1 / R15)
            ScenePositioningAndTilemapRepairEditor.ConfigureCanonicalKitchenSurfaceAnchors(scene);

            // El escurridor se apoya en la cubierta declarada de su mueble base. Va despues del
            // anclaje canonico para que el margen calibrado no sea sobrescrito.
            // Las bases temporales se conservan en la vista previa con HideFlags.DontSave.
            KitchenRunContinuity.Install(force: true);
            SeatCountertopProp(dishRack, dishBase, "Socket_escurridor", 0.28f);
        }

        /// <summary>
        /// Apoya un prop de encimera sobre la cubierta declarada de su mueble anfitrion.
        /// El sprite del mueble puede tener padding transparente y bounds.max.y no es la linea
        /// visible de la cubierta: se usa la altura del socket declarado en espacio local del
        /// mueble y se deja el KitchenSurfaceAnchor con el margen que reproduce esa altura en
        /// tiempo de ejecucion (sin mover la raiz del prop a mano).
        /// Si el anfitrion esta sobre una fila de cocina con meson continuo (y=1 o y=5), manda
        /// el plano frontal de esa cubierta: el socket local escalado del mueble base puede
        /// dejar el prop flotando sobre el corredor central y=2..4.
        /// </summary>
        internal static float SeatCountertopProp(GameObject prop, GameObject host, string socketName, float fallbackSocketLocalY)
        {
            if (prop == null || host == null) return 0f;

            Transform socket = host.transform.Find(socketName);
            float socketLocalY = socket != null ? socket.localPosition.y : fallbackSocketLocalY;
            float hostScaleY = Mathf.Abs(host.transform.lossyScale.y);
            float targetY = host.transform.position.y + socketLocalY * hostScaleY;

            // FIX_P39: misma superficie de apoyo que los aparatos de encimera (microondas,
            // procesador, molino), calculada por KitchenRunContinuity sobre la fila real.
            if (KitchenRunContinuity.TryGetCounterSurface(host.transform.position, out float counterSurfaceY))
                targetY = counterSurfaceY;

            Vector3 position = prop.transform.position;
            prop.transform.position = new Vector3(host.transform.position.x, targetY, position.z);

            SpriteRenderer hostRenderer = host.GetComponent<SpriteRenderer>();
            SpriteRenderer propRenderer = prop.GetComponent<SpriteRenderer>();
            KitchenSurfaceAnchor anchor = prop.GetComponent<KitchenSurfaceAnchor>();
            if (anchor == null) anchor = prop.AddComponent<KitchenSurfaceAnchor>();
            int orderOffset = anchor.sortingOrderOffset;
            if (propRenderer != null && hostRenderer != null)
                orderOffset = Mathf.Max(orderOffset, propRenderer.sortingOrder - hostRenderer.sortingOrder);
            float topMargin = hostRenderer != null ? Mathf.Max(0f, hostRenderer.bounds.max.y - targetY) : 0f;
            anchor.ConfigureAndSnap(host.transform, Vector2.zero, topMargin, Mathf.Max(1, orderOffset));

            EditorUtility.SetDirty(anchor);
            EditorUtility.SetDirty(prop);
            return targetY;
        }

        [MenuItem("Tools/Villa del Chef/Repair 02_Restaurant Scene Stations", false, 2)]
        public static void RepairRestaurantSceneStations()
        {
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid())
            {
                Debug.LogError($"[RestaurantSceneSetupEditor] No se pudo abrir la escena en {scenePath}");
                return;
            }

            GameObject stationsRoot = FindInScene(scene, "--- KITCHEN STATIONS & APPLIANCES ---") 
                                  ?? FindInScene(scene, "--- KITCHEN STATIONS & FURNITURE ---");
            if (stationsRoot == null)
            {
                var dc = Object.FindAnyObjectByType<DeliveryCounter>();
                if (dc != null && dc.transform.parent != null)
                {
                    stationsRoot = dc.transform.parent.gameObject;
                }
            }
            if (stationsRoot == null)
            {
                stationsRoot = new GameObject("--- KITCHEN STATIONS & APPLIANCES ---");
            }

            // 1. Fregadero Doble (WashStation) -> Zona Lavado Slot (9, 5) -> pos: (-6.0f, -6.5f, 0f)
            var fregadero = FindInScene(scene, "Station_Fregadero Doble");
            if (fregadero != null)
            {
                fregadero.SetActive(true);
                fregadero.transform.position = new Vector3(-6.0f, -6.5f, 0f);
                var ws = fregadero.GetComponent<WashStation>();
                if (ws == null) ws = fregadero.AddComponent<WashStation>();
                ws.gridPosition = new Vector2Int(9, 5);
                ws.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_fregadero");
                ws.stationData = Resources.Load<StationSO>("Stations/station_fregadero");
                ws.stationRenderer = fregadero.GetComponent<SpriteRenderer>();
                ConfigureCanonicalGridObject(ws, KitchenLayoutPlan.PositionOf("station_fregadero"));
                EditorUtility.SetDirty(fregadero);
            }

            // 2. Cocina a Gas -> Zona Cocción Slot (9, 1) -> pos: (-6.0f, -10.5f, 0f)
            var cocina = FindInScene(scene, "Station_Cocina a Gas");
            if (cocina != null)
            {
                cocina.SetActive(true);
                cocina.transform.position = new Vector3(-6.0f, -10.5f, 0f);
                var cs = cocina.GetComponent<CookingStation>();
                if (cs == null) cs = cocina.AddComponent<CookingStation>();
                cs.stationType = StationType.Cocina;
                cs.gridPosition = new Vector2Int(9, 1);
                cs.furnitureData = Resources.Load<FurnitureSO>("Furniture/stove_01");
                cs.stationData = Resources.Load<StationSO>("Stations/station_cocina");
                ConfigureCanonicalGridObject(cs, KitchenLayoutPlan.PositionOf("stove_01"));
                EditorUtility.SetDirty(cocina);
            }

            // 3. Parrilla de Hierro -> Zona Cocción Slot (12, 1) -> pos: (-3.0f, -10.5f, 0f)
            var parrilla = FindInScene(scene, "Station_Parrilla de Hierro");
            if (parrilla != null)
            {
                parrilla.SetActive(true);
                parrilla.transform.position = new Vector3(-3.0f, -10.5f, 0f);
                var cs = parrilla.GetComponent<CookingStation>();
                if (cs == null) cs = parrilla.AddComponent<CookingStation>();
                cs.stationType = StationType.Parrilla;
                cs.gridPosition = new Vector2Int(12, 1);
                cs.furnitureData = Resources.Load<FurnitureSO>("Furniture/grill_01");
                cs.stationData = Resources.Load<StationSO>("Stations/station_parrilla");
                ConfigureCanonicalGridObject(cs, KitchenLayoutPlan.PositionOf("grill_01"));
                EditorUtility.SetDirty(parrilla);
            }

            // Sustituir el horno inicial de escenas anteriores.
            var oldOven = FindInScene(scene, "Station_Horno a la Piedra");
            if (oldOven != null) UnityEngine.Object.DestroyImmediate(oldOven);
            var south = FindInScene(scene, "Station_MesonSur");
            if (south == null)
                SpawnEditorWorkSurface(stationsRoot, "Station_MesonSur", "kitchen_worktop", KitchenLayoutPlan.PositionOf("kitchen_worktop", 1));
            else
            {
                south.SetActive(true);
                foreach (var existing in south.GetComponents<GridObject>())
                    if (!(existing is KitchenWorkSurface)) Object.DestroyImmediate(existing);
                var surface = south.GetComponent<KitchenWorkSurface>() ?? south.AddComponent<KitchenWorkSurface>();
                surface.furnitureData = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
                ConfigureCanonicalGridObject(surface, KitchenLayoutPlan.PositionOf("kitchen_worktop", 1));
            }

            // 5. Horno Industrial -> Zona Cocción Slot (15, 1) -> pos: (0.0f, -10.5f, 0f) [Activo]
            var hornoInd = FindInScene(scene, "Station_Horno Industrial");
            if (hornoInd != null)
            {
                hornoInd.SetActive(true);
                hornoInd.transform.position = new Vector3(0.0f, -10.5f, 0f);
                var cs = hornoInd.GetComponent<CookingStation>();
                if (cs == null) cs = hornoInd.AddComponent<CookingStation>();
                cs.stationType = StationType.HornoIndustrial;
                cs.gridPosition = new Vector2Int(15, 1);
                cs.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_horno_industrial");
                cs.stationData = Resources.Load<StationSO>("Stations/station_horno_industrial");
                ConfigureCanonicalGridObject(cs, KitchenLayoutPlan.PositionOf("station_horno_industrial"));
                EditorUtility.SetDirty(hornoInd);
            }

            // 6. Freidora Profesional -> Zona Cocción Slot (11, 1) -> pos: (-4.5f, -10.5f, 0f)
            var freidoras = System.Linq.Enumerable.ToList(Object.FindObjectsByType<CookingStation>(FindObjectsInactive.Include))
                .FindAll(c => c.gameObject.name == "Station_Freidora Profesional");
            GameObject freidoraGO = null;
            GameObject duplicateFreidora = null;
            if (freidoras.Count > 1)
            {
                var active = freidoras.Find(f => f != null && f.gameObject.activeSelf);
                freidoraGO = active != null ? active.gameObject : freidoras[0].gameObject;
                var duplicate = freidoras.Find(f => f != null && f.gameObject != freidoraGO);
                duplicateFreidora = duplicate != null ? duplicate.gameObject : null;
            }
            else if (freidoras.Count == 1)
            {
                freidoraGO = freidoras[0].gameObject;
            }
            else
            {
                freidoraGO = FindInScene(scene, "Station_Freidora Profesional");
            }

            if (freidoraGO != null)
            {
                freidoraGO.SetActive(true);
                freidoraGO.transform.position = new Vector3(-4.5f, -10.5f, 0f);
                var cs = freidoraGO.GetComponent<CookingStation>();
                if (cs == null) cs = freidoraGO.AddComponent<CookingStation>();
                cs.stationType = StationType.Freidora;
                cs.gridPosition = new Vector2Int(11, 1);
                cs.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_freidora");
                cs.stationData = Resources.Load<StationSO>("Stations/station_freidora");
                ConfigureCanonicalGridObject(cs, KitchenLayoutPlan.PositionOf("station_freidora"));
                EditorUtility.SetDirty(freidoraGO);
            }

            // 7. Refrigerador Alto -> Zona Almacenamiento Slot (19, 5) -> pos: (4.0f, -6.5f, 0f)
            var refri = FindInScene(scene, "Station_Refrigerador Alto");
            if (refri != null)
            {
                refri.SetActive(true);
                refri.transform.position = new Vector3(4.0f, -6.5f, 0f);
                var oldCS = refri.GetComponent<CookingStation>();
                if (oldCS != null) Object.DestroyImmediate(oldCS);
                var cold = refri.GetComponent<ColdStorageStation>();
                if (cold == null) cold = refri.AddComponent<ColdStorageStation>();
                cold.gridPosition = new Vector2Int(19, 5);
                cold.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_refrigerador");
                cold.stationData = Resources.Load<StationSO>("Stations/station_refrigerador");
                cold.stationRenderer = refri.GetComponent<SpriteRenderer>();
                ConfigureCanonicalGridObject(cold, KitchenLayoutPlan.PositionOf("station_refrigerador"));
                EditorUtility.SetDirty(refri);
            }

            // 8. Arcón Congelador -> Zona Almacenamiento Slot (18, 5) -> pos: (2.5f, -6.5f, 0f) [Activo]
            var congelador = FindInScene(scene, "Station_Arcón Congelador") 
                          ?? FindInScene(scene, "Station_Arc\xF3n Congelador")
                          ?? duplicateFreidora;
            if (congelador != null)
            {
                congelador.name = "Station_Arcón Congelador";
                congelador.SetActive(true);
                congelador.transform.position = new Vector3(2.5f, -6.5f, 0f);
                var oldCS = congelador.GetComponent<CookingStation>();
                if (oldCS != null) Object.DestroyImmediate(oldCS);
                var cold = congelador.GetComponent<ColdStorageStation>();
                if (cold == null) cold = congelador.AddComponent<ColdStorageStation>();
                cold.gridPosition = new Vector2Int(18, 5);
                cold.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_congelador");
                cold.stationData = Resources.Load<StationSO>("Stations/station_congelador");
                var sr = congelador.GetComponent<SpriteRenderer>();
                if (sr != null && cold.furnitureData != null && cold.furnitureData.shopIcon != null)
                    sr.sprite = cold.furnitureData.shopIcon;
                cold.stationRenderer = sr;
                ConfigureCanonicalGridObject(cold, KitchenLayoutPlan.PositionOf("station_congelador"));
                EditorUtility.SetDirty(congelador);
            }

            // 9. Mesa de Amasado -> Zona Preparación Slot (14, 5) -> pos: (-1.0f, -6.5f, 0f)
            var amasado = FindInScene(scene, "CraftingStation_Mesa de Amasado");
            if (amasado != null)
            {
                amasado.SetActive(true);
                amasado.transform.position = new Vector3(-1.0f, -6.5f, 0f);
                var cs = amasado.GetComponent<CraftingStation>();
                if (cs != null)
                {
                    cs.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_mesaamasado");
                    ConfigureCanonicalGridObject(cs, KitchenLayoutPlan.PositionOf("station_mesaamasado"));
                }
                EditorUtility.SetDirty(amasado);
            }

            // 10. Mesa de Preparación -> Zona Preparación Slot (16, 5) -> pos: (1.0f, -6.5f, 0f)
            var prep = FindInScene(scene, "Station_Mesa de Preparacion") ?? FindInScene(scene, "Station_Mesa de Preparación");
            if (prep == null)
            {
                prep = new GameObject("Station_Mesa de Preparacion");
                prep.transform.SetParent(stationsRoot.transform);
            }
            prep.name = "Station_Mesa de Preparacion";
            prep.SetActive(true);
            foreach (GridObject existing in prep.GetComponents<GridObject>())
                if (!(existing is KitchenWorkSurface)) Object.DestroyImmediate(existing);
            KitchenWorkSurface worktop = prep.GetComponent<KitchenWorkSurface>();
            if (worktop == null) worktop = prep.AddComponent<KitchenWorkSurface>();
            worktop.furnitureData = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
            ConfigureCanonicalGridObject(worktop, KitchenLayoutPlan.PositionOf("kitchen_worktop"));
            BoxCollider2D worktopCollider = prep.GetComponent<BoxCollider2D>();
            if (worktopCollider == null) worktopCollider = prep.AddComponent<BoxCollider2D>();
            worktopCollider.isTrigger = false;
            worktopCollider.size = new Vector2(1.5f, 0.8f);
            worktopCollider.offset = new Vector2(0f, -0.3f);
            EditorUtility.SetDirty(worktopCollider);
            EditorUtility.SetDirty(prep);

            var compact = FindInScene(scene, "Station_MesonAuxiliar");
            if (compact == null)
                SpawnEditorWorkSurface(stationsRoot, "Station_MesonAuxiliar", "kitchen_worktop_compact",
                    KitchenLayoutPlan.PositionOf("kitchen_worktop_compact"));
            compact = FindInScene(scene, "Station_MesonAuxiliar");
            if (compact != null && compact.TryGetComponent<KitchenWorkSurface>(out var auxiliary))
            {
                auxiliary.furnitureData = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop_compact");
                ConfigureCanonicalGridObject(auxiliary, KitchenLayoutPlan.PositionOf("kitchen_worktop_compact"));
            }

            // 11. Microondas Gourmet -> Zona Almacenamiento Slot (22, 5) -> pos: (6.5f, -6.5f, 0f) [Activo]
            var micro = FindInScene(scene, "Station_Microondas Gourmet");
            if (micro != null)
            {
                micro.SetActive(true);
                micro.transform.position = new Vector3(6.5f, -6.5f, 0f);
                var oldCS = micro.GetComponent<CookingStation>();
                if (oldCS != null && oldCS.GetType().Name != "MicrowaveStation")
                    Object.DestroyImmediate(oldCS);
                var mw = micro.GetComponent<MicrowaveStation>();
                if (mw == null) mw = micro.AddComponent<MicrowaveStation>();
                mw.gridPosition = new Vector2Int(22, 5);
                mw.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_microondas");
                mw.stationData = Resources.Load<StationSO>("Stations/station_microondas");
                mw.stationRenderer = micro.GetComponent<SpriteRenderer>();
                ConfigureCanonicalGridObject(mw, KitchenLayoutPlan.PositionOf("station_microondas"));
                EditorUtility.SetDirty(micro);
            }

            // 12. Mostrador de Despacho (DeliveryCounter) -> Zona Emplatado/Despacho Slot (20, 1) -> pos: (5.0f, -10.5f, 0f)
            var dcObj = Object.FindAnyObjectByType<DeliveryCounter>();
            if (dcObj != null)
            {
                dcObj.furnitureData = Resources.Load<FurnitureSO>("Furniture/counter_delivery");
                ConfigureCanonicalGridObject(dcObj, KitchenLayoutPlan.PositionOf("counter_delivery"));
                EditorUtility.SetDirty(dcObj.gameObject);
            }

            // 13. Procesador Culinario -> Zona Lavado Slot (11, 5) -> pos: (-4.5f, -6.5f, 0f)
            var proc = FindInScene(scene, "CraftingStation_Procesador Culinario");
            if (proc != null)
            {
                proc.SetActive(true);
                proc.transform.position = new Vector3(-4.5f, -6.5f, 0f);
                var cs = proc.GetComponent<CraftingStation>();
                if (cs != null)
                {
                    cs.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_procesador");
                    ConfigureCanonicalGridObject(cs, KitchenLayoutPlan.PositionOf("station_procesador"));
                }
                EditorUtility.SetDirty(proc);
            }

            // 14. Molino de Grano -> Zona Almacenamiento Slot (21, 5) -> pos: (5.5f, -6.5f, 0f)
            var molino = FindInScene(scene, "CraftingStation_Molino de Grano");
            if (molino != null)
            {
                molino.SetActive(true);
                molino.transform.position = new Vector3(5.5f, -6.5f, 0f);
                var cs = molino.GetComponent<CraftingStation>();
                if (cs != null)
                {
                    cs.furnitureData = Resources.Load<FurnitureSO>("Furniture/station_molino");
                    ConfigureCanonicalGridObject(cs, KitchenLayoutPlan.PositionOf("station_molino"));
                }
                EditorUtility.SetDirty(molino);
            }

            // 15. Suelo Damero Azul y Blanco (Floor_Kitchen)
            var floorKitchen = FindInScene(scene, "Floor_Kitchen");
            if (floorKitchen != null)
            {
                var sr = floorKitchen.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    var blueChecker = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_kitchen_checker.png");
                    if (blueChecker != null)
                    {
                        sr.sprite = blueChecker;
                        sr.drawMode = SpriteDrawMode.Tiled;
                        sr.size = new Vector2(16f, 6f);
                        sr.sortingOrder = -30;
                        EditorUtility.SetDirty(floorKitchen);
                    }
                }
            }

            // 15b. Suelo Madera Comedor (Floor_Dining)
            var floorDining = FindInScene(scene, "Floor_Dining");
            if (floorDining != null)
            {
                var sr = floorDining.GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    sr.sortingOrder = -30;
                    EditorUtility.SetDirty(floorDining);
                }
            }

            // 15c. Muros perimetrales (Wall_Left / Wall_Right / Wall_Bottom) -> sortingOrder -20
            foreach (string wallName in new[] { "Wall_Left", "Wall_Right", "Wall_Bottom" })
            {
                var wallGO = FindInScene(scene, wallName);
                if (wallGO != null)
                {
                    var sr = wallGO.GetComponent<SpriteRenderer>();
                    if (sr != null)
                    {
                        sr.sortingOrder = -20;
                        EditorUtility.SetDirty(wallGO);
                    }
                }
            }

            // 16-17. Puerta, tabiques y apoyos visuales del BasicPack V4.
            foreach (string obsoleteShelfName in new[] { "Shelf_Spices", "Shelf_PotRack" })
            {
                GameObject obsoleteShelf = FindInScene(scene, obsoleteShelfName);
                if (obsoleteShelf != null)
                {
                    obsoleteShelf.SetActive(false);
                    EditorUtility.SetDirty(obsoleteShelf);
                }
            }
            GameObject structureRoot = FindInScene(scene, "--- RESTAURANT STRUCTURE & FLOORS ---") ?? stationsRoot;
            EnsureCanonicalKitchenShell(scene, structureRoot);
            EnsureCanonicalKitchenSupportProps(scene, stationsRoot);

            // 18. Reubicar QuestModal a la esquina superior derecha
            var questModal = FindInScene(scene, "QuestModal");
            if (questModal != null)
            {
                var rt = questModal.GetComponent<RectTransform>();
                if (rt != null)
                {
                    rt.anchorMin = new Vector2(1f, 1f);
                    rt.anchorMax = new Vector2(1f, 1f);
                    rt.pivot = new Vector2(1f, 1f);
                    rt.sizeDelta = new Vector2(440f, 560f);
                    rt.anchoredPosition = new Vector2(-16f, -80f);
                    EditorUtility.SetDirty(questModal);
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            var dining = FindInScene(scene, "--- DINING FURNITURE ---");
            ApplyDiningPlan(dining != null ? dining : new GameObject("--- DINING FURNITURE ---"));
            RepairDiningEnvelope(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[RestaurantSceneSetupEditor] ¡Escena 02_Restaurant actualizada y guardada con éxito con la distribución canónica por 5 zonas (media_1792713176376.jpg), suelo damero y props de BasicPack!");
        }

        [MenuItem("Tools/Villa del Chef/Setup Restaurant MVP Scene", false, 1)]
        public static void SetupRestaurantScene()
        {
            // 1. Create or Open 02_Restaurant scene
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 2. Setup Camera
            GameObject camGO = new GameObject("Main Camera");
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 9f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.16f, 0.14f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 100f;
            camGO.tag = "MainCamera";
            camGO.transform.position = new Vector3(0f, -2.5f, -10f);
            camGO.AddComponent<AudioListener>();
            CameraController2D camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = cam;
            camCtrl.minBounds = new Vector2(-25f, -18f);
            camCtrl.maxBounds = new Vector2(70f, 45f);

            // 3. Setup World Scenery Background & Complete City of Vicuña
            SetupWorldBackground();
            VicunaCityBuilderEditor.ReconstructCityInScene();

            // 4. Setup EventSystem
            GameObject eventSystemGO = new GameObject("EventSystem");
            eventSystemGO.AddComponent<EventSystem>();
            eventSystemGO.AddComponent<StandaloneInputModule>();

            // 5. Setup Canvas (ScreenSpaceCamera vinculada a la cámara para que en la vista Scene enmarque el restaurante y no sea una caja gigante de 1920)
            GameObject canvasGO = new GameObject("Canvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 10f;
            canvas.sortingOrder = VillaDelChef.UI.KitchenStationView.HudSortingOrder;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            scaler.dynamicPixelsPerUnit = 3f; // 300% DPI en rasterizado de texto: nitidez cristalina
            scaler.referencePixelsPerUnit = 100f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // Safe Area Root
            GameObject safeAreaGO = new GameObject("SafeAreaContainer");
            safeAreaGO.transform.SetParent(canvasGO.transform, false);
            RectTransform safeAreaRT = safeAreaGO.AddComponent<RectTransform>();
            safeAreaRT.anchorMin = Vector2.zero;
            safeAreaRT.anchorMax = Vector2.one;
            safeAreaRT.offsetMin = Vector2.zero;
            safeAreaRT.offsetMax = Vector2.zero;
            safeAreaGO.AddComponent<SafeAreaFitter>();

            // HUD Root
            GameObject hudGO = new GameObject("HUD");
            hudGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform hudRT = hudGO.AddComponent<RectTransform>();
            hudRT.anchorMin = Vector2.zero;
            hudRT.anchorMax = Vector2.one;
            hudRT.offsetMin = Vector2.zero;
            hudRT.offsetMax = Vector2.zero;
            HUDController hud = hudGO.AddComponent<HUDController>();

            // Sprites for HD 3D Cozy Theme
            Sprite topBarSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_topbar_wood_plaque.png")
                               ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/hud_topbar_plaque.png");
            Sprite pillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_badge_pill_wood.png");
            Sprite starIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/ui_icon_star_3d.png");
            Sprite coinIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/ui_icon_coin_3d.png");
            Sprite heartIcon = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/ui_icon_heart_3d.png");
            Sprite btnClosedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_status_closed.png");
            Sprite btnStaffSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_staff_crest.png");
            Sprite sideBtnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_action_sidebar.png")
                                ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/hud_btn_wood.png");
            Sprite badgeSprite = pillSprite;
            Sprite woodBtnSprite = sideBtnSprite;

            // Top Bar
            GameObject topBarGO = new GameObject("TopBar");
            topBarGO.transform.SetParent(hudGO.transform, false);
            RectTransform topBarRT = topBarGO.AddComponent<RectTransform>();
            topBarRT.anchorMin = new Vector2(0f, 1f);
            topBarRT.anchorMax = new Vector2(1f, 1f);
            topBarRT.pivot = new Vector2(0.5f, 1f);
            topBarRT.sizeDelta = new Vector2(0f, 75f);
            Image topBarBg = topBarGO.AddComponent<Image>();
            if (topBarSprite != null)
            {
                topBarBg.sprite = topBarSprite;
                topBarBg.type = Image.Type.Sliced;
            }
            else
            {
                topBarBg.color = new Color(0.16f, 0.11f, 0.08f, 0.95f);
            }

            // Top Bar Badges & Displays (HD 3D Cozy aesthetic)
            // 1. Star Level Badge Pill
            var levelBadge = CreatePillBadge(topBarGO, "LevelBadge", starIcon, "Nivel 1", new Vector2(16f, 0f), new Vector2(150f, 48f), new Color(1f, 0.94f, 0.65f), pillSprite);
            hud.levelText = levelBadge.labelText;

            // 2. Interactive XP Slider with glowing gradient and recessed groove
            (hud.xpSlider, hud.xpText) = CreateXPSlider(topBarGO, new Vector2(178f, 0f), new Vector2(180f, 28f));

            // 3. Coins Badge Pill
            var coinsBadge = CreatePillBadge(topBarGO, "CoinsBadge", coinIcon, "$ 250", new Vector2(372f, 0f), new Vector2(160f, 48f), new Color(1f, 0.92f, 0.55f), pillSprite);
            hud.coinsText = coinsBadge.labelText;

            // 4. Reputation / Hearts Badge Pill
            var repBadge = CreatePillBadge(topBarGO, "RepBadge", heartIcon, "10", new Vector2(544f, 0f), new Vector2(115f, 48f), new Color(1f, 0.65f, 0.72f), pillSprite);
            hud.reputationText = repBadge.labelText;

            // 5. Open / Close Restaurant Button docked in TopBar
            hud.openCloseButton = CreateButton(topBarGO, "Btn_OpenCloseRestaurant", "CERRADO", new Vector2(675f, 0f), new Vector2(135f, 46f), Color.white, btnClosedSprite, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));
            hud.openCloseText = hud.openCloseButton.GetComponentInChildren<Text>();

            // 6. Staff / Personal Button docked in TopBar
            hud.staffButton = CreateButton(topBarGO, "Btn_StaffMenu", "PERSONAL", new Vector2(825f, 0f), new Vector2(140f, 46f), Color.white, btnStaffSprite, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f));

            // 7. Day / Night Clock Widget docked at top right inside TopBar
            GameObject clockGO = new GameObject("ClockWidget_TopRight", typeof(RectTransform), typeof(VillaDelChef.UI.DayNightClockUI));
            clockGO.transform.SetParent(topBarGO.transform, false);
            var clockUI = clockGO.GetComponent<VillaDelChef.UI.DayNightClockUI>();
            clockUI.EnsureLayoutIntegrity();

            // Lateral Action Buttons (Sidebar with rich wood and icon badges)
            GameObject sideBarGO = new GameObject("SideBar");
            sideBarGO.transform.SetParent(hudGO.transform, false);
            RectTransform sideBarRT = sideBarGO.AddComponent<RectTransform>();
            sideBarRT.anchorMin = new Vector2(1f, 0.5f);
            sideBarRT.anchorMax = new Vector2(1f, 0.5f);
            sideBarRT.pivot = new Vector2(1f, 0.5f);
            sideBarRT.sizeDelta = new Vector2(160f, 440f);
            sideBarRT.anchoredPosition = new Vector2(-12f, 0f);

            // El HUD canónico tiene exactamente 3 acciones: CONSTRUIR, ALMACÉN e INVENTARIO.
            // El comercio se realiza en los puestos de la villa o desde la tienda del teléfono;
            // y las misiones se gestionan exclusivamente desde el smartphone o el tracker flotante.
            hud.buildModeButton = CreateButton(sideBarGO, "BuildBtn", "CONSTRUIR", new Vector2(0f, 60f), new Vector2(150f, 64f), Color.white, sideBtnSprite);
            hud.storageButton = CreateButton(sideBarGO, "StorageBtn", "ALMACÉN", new Vector2(0f, 0f), new Vector2(150f, 64f), Color.white, sideBtnSprite);
            hud.inventoryButton = CreateButton(sideBarGO, "InvBtn", "INVENTARIO", new Vector2(0f, -60f), new Vector2(150f, 64f), Color.white, sideBtnSprite);
            var questBtn = CreateButton(sideBarGO, "QuestBtn", "MISIONES", new Vector2(0f, -120f), new Vector2(150f, 64f), Color.white, sideBtnSprite);
            questBtn.gameObject.SetActive(false);
            hud.questButton = questBtn;


            // Build Mode Bottom Panel
            GameObject buildPanelGO = new GameObject("BuildPanel");
            buildPanelGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform bpRT = buildPanelGO.AddComponent<RectTransform>();
            bpRT.anchorMin = new Vector2(0f, 0f);
            bpRT.anchorMax = new Vector2(1f, 0f);
            bpRT.pivot = new Vector2(0.5f, 0f);
            bpRT.sizeDelta = new Vector2(0f, 170f);
            Image bpBg = buildPanelGO.AddComponent<Image>();
            bpBg.color = new Color(0.10f, 0.10f, 0.14f, 0.95f);

            BuildUI buildUI = buildPanelGO.AddComponent<BuildUI>();
            buildUI.panelRoot = buildPanelGO;
            buildUI.rotateButton = CreateButton(buildPanelGO, "RotateBtn", "ROTAR\n(90°)", new Vector2(25f, 0f), new Vector2(110f, 90f), new Color(0.35f, 0.45f, 0.85f), anchorMin: new Vector2(0f, 0.5f), anchorMax: new Vector2(0f, 0.5f), pivot: new Vector2(0f, 0.5f));
            buildUI.closeButton = CreateButton(buildPanelGO, "DoneBtn", "LISTO", new Vector2(-25f, 0f), new Vector2(110f, 90f), new Color(0.2f, 0.75f, 0.4f), anchorMin: new Vector2(1f, 0.5f), anchorMax: new Vector2(1f, 0.5f), pivot: new Vector2(1f, 0.5f));

            GameObject catalogContainer = new GameObject("CatalogContainer");
            catalogContainer.transform.SetParent(buildPanelGO.transform, false);
            RectTransform ccRT = catalogContainer.AddComponent<RectTransform>();
            ccRT.anchorMin = new Vector2(0.12f, 0.08f);
            ccRT.anchorMax = new Vector2(0.85f, 0.92f);
            ccRT.offsetMin = Vector2.zero;
            ccRT.offsetMax = Vector2.zero;
            GridLayoutGroup glg = catalogContainer.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(130, 130);
            glg.spacing = new Vector2(15, 10);
            buildUI.itemsContainer = catalogContainer.transform;

            hud.buildPanel = buildPanelGO;
            buildPanelGO.SetActive(false);

            // Cook Station UI Dialog
            GameObject cookStationModalGO = new GameObject("CookStationModal");
            cookStationModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform csRT = cookStationModalGO.AddComponent<RectTransform>();
            csRT.anchorMin = new Vector2(0.5f, 0.5f);
            csRT.anchorMax = new Vector2(0.5f, 0.5f);
            csRT.sizeDelta = new Vector2(740f, 520f);
            Image csBg = cookStationModalGO.AddComponent<Image>();
            csBg.color = new Color(0.14f, 0.15f, 0.20f, 0.96f);

            CookStationUI cookUI = cookStationModalGO.AddComponent<CookStationUI>();
            cookUI.panelRoot = cookStationModalGO;
            cookUI.stationTitleText = CreateTextElement(cookStationModalGO, "Title", "Estación de Cocina", 28, new Vector2(0f, -36f), new Vector2(500f, 44f), Color.white, anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            cookUI.closeButton = CreateCloseButton(cookStationModalGO);

            GameObject recipeScroll = new GameObject("RecipeScroll");
            recipeScroll.transform.SetParent(cookStationModalGO.transform, false);
            RectTransform rsRT = recipeScroll.AddComponent<RectTransform>();
            rsRT.anchorMin = new Vector2(0.05f, 0.05f);
            rsRT.anchorMax = new Vector2(0.95f, 0.84f);
            rsRT.offsetMin = Vector2.zero;
            rsRT.offsetMax = Vector2.zero;
            VerticalLayoutGroup vlg = recipeScroll.AddComponent<VerticalLayoutGroup>();
            vlg.spacing = 10;
            vlg.childForceExpandHeight = false;
            cookUI.recipeListContainer = recipeScroll.transform;
            cookStationModalGO.SetActive(false);

            // Inventory Modal Dialog
            GameObject invModalGO = new GameObject("InventoryModal");
            invModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform invRT = invModalGO.AddComponent<RectTransform>();
            invRT.anchorMin = new Vector2(0.5f, 0.5f);
            invRT.anchorMax = new Vector2(0.5f, 0.5f);
            invRT.sizeDelta = new Vector2(760f, 540f);
            Image invBg = invModalGO.AddComponent<Image>();
            invBg.color = new Color(0.12f, 0.14f, 0.18f, 0.96f);

            InventoryUI invUI = invModalGO.AddComponent<InventoryUI>();
            invUI.panelRoot = invModalGO;
            CreateTextElement(invModalGO, "Title", "Mochila de Ingredientes", 28, new Vector2(0f, -36f), new Vector2(500f, 44f), new Color(1f, 0.92f, 0.65f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            invUI.closeButton = CreateCloseButton(invModalGO);

            (var invScrollGO, var invContentRT) = CreateScrollView(invModalGO, "InventoryScroll", new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.84f), true, new Vector2(140, 150), new Vector2(15, 15), 4);
            invUI.emptyMessageText = CreateTextElement(invModalGO, "EmptyMessage", "Tu mochila de ingredientes está vacía.\n¡Cultiva cosechas o compra suministros!", 22, Vector2.zero, new Vector2(520, 80), new Color(0.7f, 0.75f, 0.85f), anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f));
            invUI.itemsContainer = invContentRT;
            hud.inventoryPanel = invModalGO;
            invModalGO.SetActive(false);

            // Quest Modal Dialog
            GameObject questModalGO = new GameObject("QuestModal");
            questModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform qRT = questModalGO.AddComponent<RectTransform>();
            qRT.anchorMin = new Vector2(1f, 1f);
            qRT.anchorMax = new Vector2(1f, 1f);
            qRT.pivot = new Vector2(1f, 1f);
            qRT.sizeDelta = new Vector2(440f, 560f);
            qRT.anchoredPosition = new Vector2(-16f, -80f);
            Image qBg = questModalGO.AddComponent<Image>();
            qBg.color = new Color(0.13f, 0.15f, 0.20f, 0.96f);

            QuestUI questUI = questModalGO.AddComponent<QuestUI>();
            questUI.panelRoot = questModalGO;
            CreateTextElement(questModalGO, "Title", "Misiones del Restaurante", 28, new Vector2(0f, -36f), new Vector2(500f, 44f), new Color(1f, 0.92f, 0.65f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            questUI.closeButton = CreateCloseButton(questModalGO);

            (var qScrollGO, var qContentRT) = CreateScrollView(questModalGO, "QuestScroll", new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.84f), false, Vector2.zero, new Vector2(0, 15), 0);
            questUI.emptyMessageText = CreateTextElement(questModalGO, "EmptyMessage", "¡No tienes misiones pendientes!\nSigue gestionando tu restaurante.", 22, Vector2.zero, new Vector2(520, 80), new Color(0.7f, 0.75f, 0.85f), anchorMin: new Vector2(0.5f, 0.5f), anchorMax: new Vector2(0.5f, 0.5f));
            questUI.questListContainer = qContentRT;
            hud.questPanel = questModalGO;
            questModalGO.SetActive(false);

            // Market Modal Dialog
            GameObject marketModalGO = new GameObject("MarketModal");
            marketModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform mRT = marketModalGO.AddComponent<RectTransform>();
            mRT.anchorMin = new Vector2(0.5f, 0.5f);
            mRT.anchorMax = new Vector2(0.5f, 0.5f);
            mRT.sizeDelta = new Vector2(820f, 560f);
            Image mBg = marketModalGO.AddComponent<Image>();
            mBg.color = new Color(0.12f, 0.14f, 0.19f, 0.97f);

            MarketUI marketUI = marketModalGO.AddComponent<MarketUI>();
            marketUI.panelRoot = marketModalGO;
            CreateTextElement(marketModalGO, "Title", "Mercado de la Villa", 28, new Vector2(0f, -36f), new Vector2(500f, 44f), new Color(1f, 0.88f, 0.35f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            marketUI.closeButton = CreateCloseButton(marketModalGO);

            (var mScrollGO, var mContentRT) = CreateScrollView(marketModalGO, "MarketScroll", new Vector2(0.05f, 0.05f), new Vector2(0.95f, 0.80f), true, new Vector2(170, 190), new Vector2(15, 15), 4);
            marketUI.itemsContainer = mContentRT;
            hud.marketPanel = marketModalGO;
            marketModalGO.SetActive(false);

            // Vendor Modal Dialog (NPC Specialist Shop)
            GameObject vendorModalGO = new GameObject("VendorModal");
            vendorModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform vRT = vendorModalGO.AddComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.5f, 0.5f);
            vRT.anchorMax = new Vector2(0.5f, 0.5f);
            vRT.sizeDelta = new Vector2(860f, 580f);
            Image vBg = vendorModalGO.AddComponent<Image>();
            vBg.color = new Color(0.12f, 0.14f, 0.18f, 0.98f);

            VendorUI vendorUI = vendorModalGO.AddComponent<VendorUI>();
            vendorUI.panelRoot = vendorModalGO;
            vendorUI.closeButton = CreateCloseButton(vendorModalGO);

            // NPC Header: Portrait, Name, Role, Dialogue, Restock Timer
            GameObject vPortraitGO = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
            vPortraitGO.transform.SetParent(vendorModalGO.transform, false);
            RectTransform vpRT = vPortraitGO.GetComponent<RectTransform>();
            vpRT.anchorMin = new Vector2(0f, 1f);
            vpRT.anchorMax = new Vector2(0f, 1f);
            vpRT.pivot = new Vector2(0f, 1f);
            vpRT.sizeDelta = new Vector2(68, 68);
            vpRT.anchoredPosition = new Vector2(24, -14);
            vendorUI.npcPortraitImage = vPortraitGO.GetComponent<Image>();

            vendorUI.npcNameText = CreateTextElement(vendorModalGO, "NPCName", "Elena", 24, new Vector2(105, -20), new Vector2(260, 32), new Color(1f, 0.88f, 0.35f), anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));
            vendorUI.npcNameText.alignment = TextAnchor.MiddleLeft;

            vendorUI.npcRoleText = CreateTextElement(vendorModalGO, "NPCRole", "Agricultora de la Villa", 15, new Vector2(105, -52), new Vector2(260, 24), new Color(0.75f, 0.88f, 0.75f), anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));
            vendorUI.npcRoleText.alignment = TextAnchor.MiddleLeft;

            vendorUI.dialogueText = CreateTextElement(vendorModalGO, "Dialogue", "¡Hola Chef! Aquí tienes los suministros más frescos de la villa.", 14, new Vector2(380, -20), new Vector2(390, 32), Color.white, anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));
            vendorUI.dialogueText.alignment = TextAnchor.MiddleLeft;

            vendorUI.restockTimerText = CreateTextElement(vendorModalGO, "Timer", "Reabastecimiento en: 03:00", 14, new Vector2(380, -52), new Vector2(390, 24), new Color(0.4f, 0.9f, 1f), anchorMin: new Vector2(0f, 1f), anchorMax: new Vector2(0f, 1f), pivot: new Vector2(0f, 1f));
            vendorUI.restockTimerText.alignment = TextAnchor.MiddleLeft;

            GameObject vendorScroll = new GameObject("VendorScroll");
            vendorScroll.transform.SetParent(vendorModalGO.transform, false);
            RectTransform vScrollRT = vendorScroll.AddComponent<RectTransform>();
            vScrollRT.anchorMin = new Vector2(0.04f, 0.04f);
            vScrollRT.anchorMax = new Vector2(0.96f, 0.82f);
            vScrollRT.offsetMin = Vector2.zero;
            vScrollRT.offsetMax = Vector2.zero;
            ScrollRect vSr = vendorScroll.AddComponent<ScrollRect>();
            vSr.horizontal = false;
            vSr.vertical = true;

            GameObject vContent = new GameObject("Content");
            vContent.transform.SetParent(vendorScroll.transform, false);
            RectTransform vContentRT = vContent.AddComponent<RectTransform>();
            vContentRT.anchorMin = new Vector2(0f, 1f);
            vContentRT.anchorMax = new Vector2(1f, 1f);
            vContentRT.pivot = new Vector2(0.5f, 1f);
            vContentRT.sizeDelta = new Vector2(0, 400);

            VerticalLayoutGroup vVlg = vContent.AddComponent<VerticalLayoutGroup>();
            vVlg.spacing = 10;
            vVlg.childControlWidth = true;
            vVlg.childControlHeight = false;
            vVlg.childForceExpandWidth = true;
            vVlg.childForceExpandHeight = false;

            ContentSizeFitter vCsf = vContent.AddComponent<ContentSizeFitter>();
            vCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            vSr.content = vContentRT;
            vendorUI.itemsContainer = vContent.transform;
            vendorModalGO.SetActive(false);

            // Crafting Modal Dialog (Processing Insumos)
            GameObject craftingModalGO = new GameObject("CraftingModal");
            craftingModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform cRT = craftingModalGO.AddComponent<RectTransform>();
            cRT.anchorMin = new Vector2(0.5f, 0.5f);
            cRT.anchorMax = new Vector2(0.5f, 0.5f);
            cRT.sizeDelta = new Vector2(860f, 580f);
            Image cBg = craftingModalGO.AddComponent<Image>();
            cBg.color = new Color(0.13f, 0.12f, 0.17f, 0.98f);

            CraftingUI craftingUI = craftingModalGO.AddComponent<CraftingUI>();
            craftingUI.panelRoot = craftingModalGO;
            craftingUI.closeButton = CreateCloseButton(craftingModalGO);

            craftingUI.titleText = CreateTextElement(craftingModalGO, "Title", "Estación de Elaboración", 26, new Vector2(0f, -28f), new Vector2(600f, 36f), new Color(1f, 0.85f, 0.3f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            craftingUI.subtitleText = CreateTextElement(craftingModalGO, "Subtitle", "Selecciona una receta para procesar:", 16, new Vector2(0f, -60f), new Vector2(600f, 26f), new Color(0.75f, 0.85f, 0.9f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));

            // Recipe Selection View
            GameObject rViewGO = new GameObject("RecipeSelectionView");
            rViewGO.transform.SetParent(craftingModalGO.transform, false);
            RectTransform rvRT = rViewGO.AddComponent<RectTransform>();
            rvRT.anchorMin = Vector2.zero;
            rvRT.anchorMax = Vector2.one;
            rvRT.offsetMin = Vector2.zero;
            rvRT.offsetMax = Vector2.zero;
            craftingUI.recipeSelectionView = rViewGO;

            GameObject craftScroll = new GameObject("CraftScroll");
            craftScroll.transform.SetParent(rViewGO.transform, false);
            RectTransform crsRT = craftScroll.AddComponent<RectTransform>();
            crsRT.anchorMin = new Vector2(0.04f, 0.04f);
            crsRT.anchorMax = new Vector2(0.96f, 0.80f);
            crsRT.offsetMin = Vector2.zero;
            crsRT.offsetMax = Vector2.zero;
            ScrollRect crSr = craftScroll.AddComponent<ScrollRect>();
            crSr.horizontal = false;
            crSr.vertical = true;

            GameObject cContent = new GameObject("Content");
            cContent.transform.SetParent(craftScroll.transform, false);
            RectTransform cContentRT = cContent.AddComponent<RectTransform>();
            cContentRT.anchorMin = new Vector2(0f, 1f);
            cContentRT.anchorMax = new Vector2(1f, 1f);
            cContentRT.pivot = new Vector2(0.5f, 1f);
            cContentRT.sizeDelta = new Vector2(0, 400);

            VerticalLayoutGroup cVlg = cContent.AddComponent<VerticalLayoutGroup>();
            cVlg.spacing = 10;
            cVlg.childControlWidth = true;
            cVlg.childControlHeight = false;
            cVlg.childForceExpandWidth = true;
            cVlg.childForceExpandHeight = false;

            ContentSizeFitter cCsf = cContent.AddComponent<ContentSizeFitter>();
            cCsf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            crSr.content = cContentRT;
            craftingUI.recipesContainer = cContent.transform;

            // Active Crafting View
            GameObject activeViewGO = new GameObject("ActiveCraftingView");
            activeViewGO.transform.SetParent(craftingModalGO.transform, false);
            RectTransform actvRT = activeViewGO.AddComponent<RectTransform>();
            actvRT.anchorMin = Vector2.zero;
            actvRT.anchorMax = Vector2.one;
            actvRT.offsetMin = Vector2.zero;
            actvRT.offsetMax = Vector2.zero;
            craftingUI.activeCraftingView = activeViewGO;

            GameObject pIconGO = new GameObject("ProductIcon", typeof(RectTransform), typeof(Image));
            pIconGO.transform.SetParent(activeViewGO.transform, false);
            RectTransform piRT = pIconGO.GetComponent<RectTransform>();
            piRT.anchorMin = new Vector2(0.5f, 1f);
            piRT.anchorMax = new Vector2(0.5f, 1f);
            piRT.anchoredPosition = new Vector2(0, -180);
            piRT.sizeDelta = new Vector2(96, 96);
            craftingUI.activeProductIcon = pIconGO.GetComponent<Image>();

            craftingUI.activeProductNameText = CreateTextElement(activeViewGO, "ProductName", "Harina Blanca x2", 24, new Vector2(0, -250), new Vector2(500, 36), Color.white, anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));

            // Progress bar
            GameObject pbBg = new GameObject("ProgressBarBg", typeof(RectTransform), typeof(Image));
            pbBg.transform.SetParent(activeViewGO.transform, false);
            RectTransform pbBgRT = pbBg.GetComponent<RectTransform>();
            pbBgRT.anchorMin = new Vector2(0.5f, 1f);
            pbBgRT.anchorMax = new Vector2(0.5f, 1f);
            pbBgRT.anchoredPosition = new Vector2(0, -300);
            pbBgRT.sizeDelta = new Vector2(460, 28);
            pbBg.GetComponent<Image>().color = new Color(0.2f, 0.22f, 0.28f);

            GameObject pbFill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            pbFill.transform.SetParent(pbBg.transform, false);
            RectTransform pbFillRT = pbFill.GetComponent<RectTransform>();
            pbFillRT.anchorMin = Vector2.zero;
            pbFillRT.anchorMax = Vector2.one;
            pbFillRT.offsetMin = Vector2.zero;
            pbFillRT.offsetMax = Vector2.zero;
            Image pbFillImg = pbFill.GetComponent<Image>();
            pbFillImg.color = new Color(0.25f, 0.75f, 0.45f);
            pbFillImg.type = Image.Type.Filled;
            pbFillImg.fillMethod = Image.FillMethod.Horizontal;
            craftingUI.progressBarFill = pbFillImg;

            craftingUI.progressTimerText = CreateTextElement(activeViewGO, "TimerText", "Tiempo restante: 8s", 18, new Vector2(0, -345), new Vector2(300, 30), new Color(0.7f, 0.85f, 1f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));

            craftingUI.speedUpButton = CreateButton(activeViewGO, "SpeedUpBtn", "⚡ Acelerar", new Vector2(-105, -415), new Vector2(170, 48), new Color(0.3f, 0.6f, 0.85f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            craftingUI.collectButton = CreateButton(activeViewGO, "CollectBtn", "✨ ¡Recolectar!", new Vector2(105, -415), new Vector2(180, 52), new Color(0.25f, 0.75f, 0.35f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));

            activeViewGO.SetActive(false);
            craftingModalGO.SetActive(false);

            // Expansion Modal Dialog (Villa Expansions)
            GameObject expansionModalGO = new GameObject("ExpansionModal");
            expansionModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform expRT = expansionModalGO.AddComponent<RectTransform>();
            expRT.anchorMin = new Vector2(0.5f, 0.5f);
            expRT.anchorMax = new Vector2(0.5f, 0.5f);
            expRT.sizeDelta = new Vector2(680f, 480f);
            Image expBg = expansionModalGO.AddComponent<Image>();
            expBg.color = new Color(0.12f, 0.14f, 0.20f, 0.98f);

            ExpansionUI expansionUI = expansionModalGO.AddComponent<ExpansionUI>();
            expansionUI.panelRoot = expansionModalGO;
            expansionUI.closeButton = CreateCloseButton(expansionModalGO);
            expansionUI.titleText = CreateTextElement(expansionModalGO, "Title", "Expansión de la Villa", 26, new Vector2(0f, -36f), new Vector2(500f, 40f), new Color(1f, 0.85f, 0.25f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            expansionUI.descriptionText = CreateTextElement(expansionModalGO, "Desc", "Desbloquea este terreno para ampliar tu restaurante y villa gastronómica.", 18, new Vector2(0f, -110f), new Vector2(560f, 70f), Color.white, anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            expansionUI.levelRequirementText = CreateTextElement(expansionModalGO, "LevelReq", "Nivel requerido: 2", 18, new Vector2(0f, -180f), new Vector2(450f, 30f), new Color(0.4f, 1f, 0.5f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            expansionUI.costText = CreateTextElement(expansionModalGO, "Cost", "Costo: $200 Monedas", 20, new Vector2(0f, -225f), new Vector2(450f, 35f), new Color(1f, 0.9f, 0.3f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            expansionUI.xpRewardText = CreateTextElement(expansionModalGO, "XPReward", "+60 XP", 16, new Vector2(0f, -265f), new Vector2(450f, 25f), new Color(0.6f, 0.85f, 1f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            expansionUI.unlockButton = CreateButton(expansionModalGO, "UnlockBtn", "✨ ¡Desbloquear Zona!", new Vector2(0f, 45f), new Vector2(250f, 56f), new Color(0.25f, 0.75f, 0.35f), anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f));
            expansionUI.unlockButtonText = expansionUI.unlockButton.GetComponentInChildren<Text>();
            expansionModalGO.SetActive(false);

            // Level Up Modal Dialog
            GameObject levelUpModalGO = new GameObject("LevelUpModal");
            levelUpModalGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform luRT = levelUpModalGO.AddComponent<RectTransform>();
            luRT.anchorMin = new Vector2(0.5f, 0.5f);
            luRT.anchorMax = new Vector2(0.5f, 0.5f);
            luRT.sizeDelta = new Vector2(680f, 440f);
            Image luBg = levelUpModalGO.AddComponent<Image>();
            luBg.color = new Color(0.10f, 0.12f, 0.18f, 0.98f);

            LevelUpModalUI levelUpUI = levelUpModalGO.AddComponent<LevelUpModalUI>();
            levelUpUI.panelRoot = levelUpModalGO;
            levelUpUI.levelNumberText = CreateTextElement(levelUpModalGO, "LevelNum", "¡NIVEL 2!", 46, new Vector2(0f, -65f), new Vector2(500f, 70f), new Color(1f, 0.85f, 0.2f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            levelUpUI.rewardText = CreateTextElement(levelUpModalGO, "Reward", "+$100 Monedas de Bonificación", 24, new Vector2(0f, -145f), new Vector2(500f, 50f), new Color(0.4f, 1f, 0.5f), anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            levelUpUI.descriptionText = CreateTextElement(levelUpModalGO, "Desc", "¡Tu restaurante es cada vez más popular! Sigue cocinando para desbloquear nuevas recetas.", 18, new Vector2(0f, -215f), new Vector2(560f, 70f), Color.white, anchorMin: new Vector2(0.5f, 1f), anchorMax: new Vector2(0.5f, 1f));
            levelUpUI.claimButton = CreateButton(levelUpModalGO, "ClaimBtn", "¡GENIAL!", new Vector2(0f, 50f), new Vector2(220f, 60f), new Color(0.2f, 0.75f, 0.4f), anchorMin: new Vector2(0.5f, 0f), anchorMax: new Vector2(0.5f, 0f));
            levelUpModalGO.SetActive(false);

            // Crop Selection Modal Dialog (Farming Crop Menu)
            GameObject cropSelectionModalGO = new GameObject("CropSelectionModal");
            cropSelectionModalGO.transform.SetParent(safeAreaGO.transform, false);
            CropSelectionUI cropSelUI = cropSelectionModalGO.AddComponent<CropSelectionUI>();
            cropSelUI.EnsureLayoutIntegrity();
            cropSelectionModalGO.SetActive(false);

            // Tutorial UI Banner (Modern Visual Novel / Cozy 9-Slice Dialogue Box)
            GameObject tutBannerGO = new GameObject("TutorialBanner");
            tutBannerGO.transform.SetParent(safeAreaGO.transform, false);
            TutorialUI tutUI = tutBannerGO.AddComponent<TutorialUI>();
            tutUI.EnsureVisualHierarchy();


            // 6. Setup Game Systems & Bootstrap
            GameObject systemsGO = new GameObject("--- GAME SYSTEMS ---");
            systemsGO.AddComponent<GridManager>();
            systemsGO.AddComponent<BuildManager>();
            systemsGO.AddComponent<EconomyManager>();
            systemsGO.AddComponent<ProgressionManager>();
            systemsGO.AddComponent<InventoryManager>();
            systemsGO.AddComponent<RecipeManager>();
            systemsGO.AddComponent<FarmingManager>();
            var custMgr = systemsGO.AddComponent<CustomerManager>();
            custMgr.entranceGridPos = new Vector2Int(16, 16);
            custMgr.exitGridPos = new Vector2Int(16, 16);
            systemsGO.AddComponent<WorkerManager>();
            systemsGO.AddComponent<QuestManager>();
            systemsGO.AddComponent<TutorialManager>();
            systemsGO.AddComponent<TouchInputManager>();
            systemsGO.AddComponent<SaveManager>();
            systemsGO.AddComponent<VillaDelChef.Managers.CraftingManager>();
            systemsGO.AddComponent<VillaDelChef.Managers.ExpansionManager>();
            systemsGO.AddComponent<VillaDelChef.Managers.RestaurantOperatingManager>();
            systemsGO.AddComponent<VillaDelChef.Managers.WorldClockManager>();
            systemsGO.AddComponent<VillaDelChef.Environment.DayNightVisualController>();
            systemsGO.AddComponent<RestaurantBootstrap>();

            // 7. Setup Audio System
            GameObject audioGO = new GameObject("AudioManager");
            AudioManager audioMgr = audioGO.AddComponent<AudioManager>();
            audioMgr.musicSource = audioGO.AddComponent<AudioSource>();
            audioMgr.sfxSource = audioGO.AddComponent<AudioSource>();
            audioMgr.backgroundMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav");
            audioMgr.coinSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/coin_clink.wav");
            audioMgr.buttonClickSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/button_click.wav");
            audioMgr.dishReadySFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/dish_ready.wav");
            audioMgr.harvestSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/crop_harvest.wav");
            audioMgr.cookingSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/cooking_sizzle.wav");
            audioMgr.levelUpSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/level_up.wav");

            // 8. Setup Physical World Entities (Option B: Visible & Editable in Scene View)
            SetupPhysicalWorldEntities();

            // Save Scene
            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[RestaurantSceneSetupEditor] Restaurant MVP Scene successfully created at {scenePath}!");
        }

        private static Vector3 GridToWorldEditor(Vector2Int gridPos, int sizeX, int sizeY)
        {
            float worldX = -16f + (gridPos.x + sizeX * 0.5f);
            float worldY = -12f + (gridPos.y + sizeY * 0.5f);
            return new Vector3(worldX, worldY, 0f);
        }

        private static void SetupPhysicalWorldEntities()
        {
            // 1. Structure & Floors
            GameObject floorRoot = new GameObject("--- RESTAURANT STRUCTURE & FLOORS ---");

            Sprite woodFloorSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_restaurant_wood.png");
            Sprite kitchenFloorSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_kitchen_checker.png");
            Sprite wallBorderSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/border_restaurant_wall.png");

            // 0. Exterior Ground / Patio covering the immediate restaurant property (Soft natural cobblestone ground)
            Sprite groundTileSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_cobblestone.png");
            if (groundTileSprite != null)
            {
                GameObject exteriorFloorGO = new GameObject("Floor_Exterior_Ground");
                exteriorFloorGO.transform.SetParent(floorRoot.transform);
                exteriorFloorGO.transform.position = new Vector3(0f, 0f, 0f);
                SpriteRenderer extSR = exteriorFloorGO.AddComponent<SpriteRenderer>();
                extSR.sprite = groundTileSprite;
                extSR.drawMode = SpriteDrawMode.Tiled;
                extSR.size = new Vector2(48f, 36f);
                extSR.sortingOrder = -70;
            }

            // 0b. Vicuña Urban Streets & Plaza de Armas Grid (Año 2026 - Calle San Martín & Calle Gabriela Mistral)
            Sprite asphaltSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/road_asphalt_vicuna.png")
                                ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/road_asphalt.png");
            Sprite crosswalkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/road_crosswalk_vicuna.png");
            Sprite sidewalkSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_vereda_podotactil.png")
                                 ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_vereda_vicuna.png");
            Sprite cobblestoneSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/road_cobblestone_elqui.png");
            Sprite bauerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/decor_torre_bauer.png");
            Sprite muniSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/facade_municipalidad_vicuna.png");
            Sprite streetSignSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/street_sign_vicuna.png");
            Sprite bollardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/street_bollards_vicuna.png");
            Sprite fountainSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/decor_pileta_mistral.png");
            Sprite pepperTreeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/decor_arbol_pimiento.png");
            Sprite benchSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/decor_banca_vicuna.png");
            Sprite lampSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/street_lamp_vicuna.png")
                             ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/street_lamp.png");
            Sprite truckSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/delivery_truck_blue.png");
            Sprite binSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/city_trash_bin.png");
            Sprite pircaSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/decor_pirca_elqui.png");
            Sprite planterSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/decor_planter_bougainvillea.png");

            GameObject townRoot = new GameObject("--- VICUÑA HISTORIC STREETS & PLAZA ---");
            townRoot.transform.SetParent(floorRoot.transform);

            // 1. Sidewalk - Vereda de Calle San Martín con baldosas elquinas (x=13.0f, y=0f, width 3.0, height 34)
            if (sidewalkSprite != null)
            {
                GameObject swGO = new GameObject("Town_Sidewalk_Vicuna");
                swGO.transform.SetParent(townRoot.transform);
                swGO.transform.position = new Vector3(13.0f, 0f, 0f);
                SpriteRenderer swSR = swGO.AddComponent<SpriteRenderer>();
                swSR.sprite = sidewalkSprite;
                swSR.drawMode = SpriteDrawMode.Tiled;
                swSR.size = new Vector2(3.0f, 34f);
                swSR.sortingOrder = -55;
            }

            // 2. Roadway - Calzada Vehicular Asfaltada Calle San Martín (x=18.0f, y=-2.5f, width 6.0, height 29 -> ends before northern sidewalk)
            if (asphaltSprite != null)
            {
                GameObject roadSanMartin = new GameObject("Town_Road_Calle_SanMartin");
                roadSanMartin.transform.SetParent(townRoot.transform);
                roadSanMartin.transform.position = new Vector3(18.0f, -2.5f, 0f);
                SpriteRenderer rSR = roadSanMartin.AddComponent<SpriteRenderer>();
                rSR.sprite = asphaltSprite;
                rSR.drawMode = SpriteDrawMode.Tiled;
                rSR.size = new Vector2(6.0f, 29f);
                rSR.sortingOrder = -60;

                // Calzada Norte Calle Gabriela Mistral (intersección vial en T hacia el este hacia la plaza)
                GameObject roadMistral = new GameObject("Town_Road_Calle_GabrielaMistral");
                roadMistral.transform.SetParent(townRoot.transform);
                roadMistral.transform.position = new Vector3(24.5f, 13.5f, 0f);
                SpriteRenderer rMSR = roadMistral.AddComponent<SpriteRenderer>();
                rMSR.sprite = asphaltSprite;
                rMSR.drawMode = SpriteDrawMode.Tiled;
                rMSR.size = new Vector2(15.0f, 5.0f);
                rMSR.sortingOrder = -60;
            }

            // 3. Paso de Cebra Oficial de Vicuña (Crosswalk en Calle San Martín at y=10.5f)
            if (crosswalkSprite != null)
            {
                GameObject crosswalkGO = new GameObject("Town_Crosswalk_SanMartin");
                crosswalkGO.transform.SetParent(townRoot.transform);
                crosswalkGO.transform.position = new Vector3(18.0f, 10.5f, 0f);
                SpriteRenderer cwSR = crosswalkGO.AddComponent<SpriteRenderer>();
                cwSR.sprite = crosswalkSprite;
                cwSR.sortingOrder = -58;
            }

            // 4. Señalética Vial Oficial Chilena ("CALLE SAN MARTÍN" / "GABRIELA MISTRAL" en la vereda)
            if (streetSignSprite != null)
            {
                GameObject signGO = new GameObject("Town_StreetSign_SanMartin_Mistral");
                signGO.transform.SetParent(townRoot.transform);
                signGO.transform.position = new Vector3(14.6f, 11.2f, 0f);
                SpriteRenderer sSR = signGO.AddComponent<SpriteRenderer>();
                sSR.sprite = streetSignSprite;
                sSR.sortingOrder = 6;

                var sCol = signGO.AddComponent<BoxCollider2D>();
                sCol.size = new Vector2(0.8f, 0.8f);
                sCol.offset = new Vector2(0f, -1.2f);
            }

            // 5. Bolardos Urbanos de Seguridad en la Esquina Peatonal (borde de acera)
            if (bollardSprite != null)
            {
                GameObject b1 = new GameObject("Town_Bollard_1");
                b1.transform.SetParent(townRoot.transform);
                b1.transform.position = new Vector3(14.6f, 9.5f, 0f);
                SpriteRenderer b1SR = b1.AddComponent<SpriteRenderer>();
                b1SR.sprite = bollardSprite;
                b1SR.sortingOrder = 5;

                GameObject b2 = new GameObject("Town_Bollard_2");
                b2.transform.SetParent(townRoot.transform);
                b2.transform.position = new Vector3(14.6f, 4.8f, 0f);
                SpriteRenderer b2SR = b2.AddComponent<SpriteRenderer>();
                b2SR.sprite = bollardSprite;
                b2SR.sortingOrder = 5;
            }

            // 6. Ilustre Municipalidad de Vicuña (Frontis colonial en el lote cívico norte, fuera de la calzada)
            if (muniSprite != null)
            {
                GameObject muniGO = new GameObject("Town_Building_Municipalidad");
                muniGO.transform.SetParent(townRoot.transform);
                muniGO.transform.position = new Vector3(6.5f, 18.0f, 0f);
                SpriteRenderer mSR = muniGO.AddComponent<SpriteRenderer>();
                mSR.sprite = muniSprite;
                mSR.sortingOrder = 7;

                var mCol = muniGO.AddComponent<BoxCollider2D>();
                mCol.size = new Vector2(5.5f, 2.5f);
                mCol.offset = new Vector2(0f, -1.2f);
            }

            // 7. Explanada y Jardines de la Plaza Gabriela Mistral (Al este de Calle San Martín)
            if (sidewalkSprite != null)
            {
                GameObject plazaFloor = new GameObject("Town_Plaza_GabrielaMistral");
                plazaFloor.transform.SetParent(townRoot.transform);
                plazaFloor.transform.position = new Vector3(26.5f, 0f, 0f);
                SpriteRenderer pfSR = plazaFloor.AddComponent<SpriteRenderer>();
                pfSR.sprite = sidewalkSprite;
                pfSR.drawMode = SpriteDrawMode.Tiled;
                pfSR.size = new Vector2(11f, 24f);
                pfSR.sortingOrder = -60;
            }

            // Iconic Monument - Torre Bauer (Emplazada sobre la vereda peatonal de la esquina, orientada al sur)
            if (bauerSprite != null)
            {
                GameObject bauerGO = new GameObject("Town_Monument_TorreBauer");
                bauerGO.transform.SetParent(townRoot.transform);
                bauerGO.transform.position = new Vector3(13.2f, 14.5f, 0f);
                SpriteRenderer bSR = bauerGO.AddComponent<SpriteRenderer>();
                bSR.sprite = bauerSprite;
                bSR.sortingOrder = 8;

                var bCol = bauerGO.AddComponent<BoxCollider2D>();
                bCol.size = new Vector2(2.8f, 1.6f);
                bCol.offset = new Vector2(0f, -3.2f);
            }

            // Pileta Monumental de Gabriela Mistral (En el centro de la Plaza de Armas)
            if (fountainSprite != null)
            {
                GameObject fountainGO = new GameObject("Town_Fountain_Mistral");
                fountainGO.transform.SetParent(townRoot.transform);
                fountainGO.transform.position = new Vector3(26.5f, 0f, 0f);
                SpriteRenderer fSR = fountainGO.AddComponent<SpriteRenderer>();
                fSR.sprite = fountainSprite;
                fSR.sortingOrder = 4;

                var fCol = fountainGO.AddComponent<BoxCollider2D>();
                fCol.size = new Vector2(4.5f, 2.2f);
                fCol.offset = new Vector2(0f, -0.4f);
            }

            // Árboles de Pimiento Patrimoniales de Vicuña (Schinus molle) dentro de la Plaza de Armas
            if (pepperTreeSprite != null)
            {
                GameObject treeNorth = new GameObject("Town_PepperTree_North");
                treeNorth.transform.SetParent(townRoot.transform);
                treeNorth.transform.position = new Vector3(25.5f, 7.5f, 0f);
                SpriteRenderer tnSR = treeNorth.AddComponent<SpriteRenderer>();
                tnSR.sprite = pepperTreeSprite;
                tnSR.sortingOrder = 9;

                var tnCol = treeNorth.AddComponent<BoxCollider2D>();
                tnCol.size = new Vector2(1.2f, 0.8f);
                tnCol.offset = new Vector2(0f, -2.4f);

                GameObject treeSouth = new GameObject("Town_PepperTree_South");
                treeSouth.transform.SetParent(townRoot.transform);
                treeSouth.transform.position = new Vector3(25.5f, -7.5f, 0f);
                SpriteRenderer tsSR = treeSouth.AddComponent<SpriteRenderer>();
                tsSR.sprite = pepperTreeSprite;
                tsSR.sortingOrder = 9;

                var tsCol = treeSouth.AddComponent<BoxCollider2D>();
                tsCol.size = new Vector2(1.2f, 0.8f);
                tsCol.offset = new Vector2(0f, -2.4f);
            }

            // Colonial Wrought-Iron & Teak Plaza Benches along the sidewalk
            if (benchSprite != null)
            {
                GameObject benchNorth = new GameObject("Town_PlazaBench_North");
                benchNorth.transform.SetParent(townRoot.transform);
                benchNorth.transform.position = new Vector3(10.8f, 5.5f, 0f);
                SpriteRenderer bnSR = benchNorth.AddComponent<SpriteRenderer>();
                bnSR.sprite = benchSprite;
                bnSR.sortingOrder = 4;

                var bnCol = benchNorth.AddComponent<BoxCollider2D>();
                bnCol.size = new Vector2(2.4f, 1.2f);
                bnCol.offset = new Vector2(0f, -0.2f);

                GameObject benchSouth = new GameObject("Town_PlazaBench_South");
                benchSouth.transform.SetParent(townRoot.transform);
                benchSouth.transform.position = new Vector3(10.8f, -1.5f, 0f);
                SpriteRenderer bsSR = benchSouth.AddComponent<SpriteRenderer>();
                bsSR.sprite = benchSprite;
                bsSR.sortingOrder = 4;

                var bsCol = benchSouth.AddComponent<BoxCollider2D>();
                bsCol.size = new Vector2(2.4f, 1.2f);
                bsCol.offset = new Vector2(0f, -0.2f);
            }

            // Colonial Wrought-Iron Lampposts of Vicuña along Sidewalk and Plaza
            if (lampSprite != null)
            {
                GameObject lamp1 = new GameObject("Town_StreetLamp_North");
                lamp1.transform.SetParent(townRoot.transform);
                lamp1.transform.position = new Vector3(10.2f, 9f, 0f);
                SpriteRenderer l1SR = lamp1.AddComponent<SpriteRenderer>();
                l1SR.sprite = lampSprite;
                l1SR.sortingOrder = 5;

                GameObject lamp2 = new GameObject("Town_StreetLamp_Center");
                lamp2.transform.SetParent(townRoot.transform);
                lamp2.transform.position = new Vector3(10.2f, 2f, 0f);
                SpriteRenderer l2SR = lamp2.AddComponent<SpriteRenderer>();
                l2SR.sprite = lampSprite;
                l2SR.sortingOrder = 5;

                GameObject lamp3 = new GameObject("Town_StreetLamp_South");
                lamp3.transform.SetParent(townRoot.transform);
                lamp3.transform.position = new Vector3(10.2f, -5f, 0f);
                SpriteRenderer l3SR = lamp3.AddComponent<SpriteRenderer>();
                l3SR.sprite = lampSprite;
                l3SR.sortingOrder = 5;

                GameObject lampBauer = new GameObject("Town_StreetLamp_TorreBauer");
                lampBauer.transform.SetParent(townRoot.transform);
                lampBauer.transform.position = new Vector3(15.5f, 10.5f, 0f);
                SpriteRenderer lbSR = lampBauer.AddComponent<SpriteRenderer>();
                lbSR.sprite = lampSprite;
                lbSR.sortingOrder = 5;
            }

            // Pircas Tradicionales de Piedra del Elqui
            if (pircaSprite != null)
            {
                GameObject pircaNorth = new GameObject("Decor_Pirca_NorthEast");
                pircaNorth.transform.SetParent(townRoot.transform);
                pircaNorth.transform.position = new Vector3(7.2f, 15.5f, 0f);
                SpriteRenderer pnSR = pircaNorth.AddComponent<SpriteRenderer>();
                pnSR.sprite = pircaSprite;
                pnSR.sortingOrder = 2;

                GameObject pircaWest = new GameObject("Decor_Pirca_NorthWest");
                pircaWest.transform.SetParent(townRoot.transform);
                pircaWest.transform.position = new Vector3(-7.5f, 15.5f, 0f);
                SpriteRenderer pwSR = pircaWest.AddComponent<SpriteRenderer>();
                pwSR.sprite = pircaSprite;
                pwSR.sortingOrder = 2;
            }

            // Macetones de Greda con Buganvilias Fucsias del Elqui
            if (planterSprite != null)
            {
                GameObject pl1 = new GameObject("Decor_Planter_Entrance_Left");
                pl1.transform.SetParent(townRoot.transform);
                pl1.transform.position = new Vector3(-2.8f, 3.6f, 0f);
                SpriteRenderer pl1SR = pl1.AddComponent<SpriteRenderer>();
                pl1SR.sprite = planterSprite;
                pl1SR.sortingOrder = 5;

                GameObject pl2 = new GameObject("Decor_Planter_Entrance_Right");
                pl2.transform.SetParent(townRoot.transform);
                pl2.transform.position = new Vector3(2.8f, 3.6f, 0f);
                SpriteRenderer pl2SR = pl2.AddComponent<SpriteRenderer>();
                pl2SR.sprite = planterSprite;
                pl2SR.sortingOrder = 5;

                GameObject pl3 = new GameObject("Decor_Planter_Sidewalk");
                pl3.transform.SetParent(townRoot.transform);
                pl3.transform.position = new Vector3(10.2f, -8.5f, 0f);
                SpriteRenderer pl3SR = pl3.AddComponent<SpriteRenderer>();
                pl3SR.sprite = planterSprite;
                pl3SR.sortingOrder = 5;
            }

            // Parked Blue Delivery Van along the curb
            if (truckSprite != null)
            {
                GameObject truckGO = new GameObject("Town_DeliveryTruck");
                truckGO.transform.SetParent(townRoot.transform);
                truckGO.transform.position = new Vector3(14.8f, 1f, 0f);
                SpriteRenderer tSR = truckGO.AddComponent<SpriteRenderer>();
                tSR.sprite = truckSprite;
                tSR.sortingOrder = 4;

                var truckCol = truckGO.AddComponent<BoxCollider2D>();
                truckCol.size = new Vector2(3.5f, 2.2f);
                truckCol.offset = new Vector2(0f, -0.2f);
            }

            // City Trash Bin / Street decor
            if (binSprite != null)
            {
                GameObject binGO = new GameObject("Town_TrashBin");
                binGO.transform.SetParent(townRoot.transform);
                binGO.transform.position = new Vector3(10.6f, -11f, 0f);
                SpriteRenderer bSR = binGO.AddComponent<SpriteRenderer>();
                bSR.sprite = binSprite;
                bSR.sortingOrder = 3;
            }

            // Kitchen Floor (grid x: 8..23, y: 1..6 -> width: 16, height: 6)
            Vector3 kitchenCenter = GridToWorldEditor(new Vector2Int(8, 1), 16, 6);
            GameObject kitchenFloorGO = new GameObject("Floor_Kitchen");
            kitchenFloorGO.transform.SetParent(floorRoot.transform);
            kitchenFloorGO.transform.position = kitchenCenter;
            SpriteRenderer kSR = kitchenFloorGO.AddComponent<SpriteRenderer>();
            kSR.sprite = kitchenFloorSprite;
            kSR.drawMode = SpriteDrawMode.Tiled;
            kSR.size = new Vector2(16f, 6f);
            kSR.sortingOrder = -30;

            // Dining Floor (grid x: 8..23, y: 7..15 -> width: 16, height: 9)
            Vector3 diningCenter = GridToWorldEditor(new Vector2Int(8, 7), 16, 9);
            GameObject diningFloorGO = new GameObject("Floor_Dining");
            diningFloorGO.transform.SetParent(floorRoot.transform);
            diningFloorGO.transform.position = diningCenter;
            SpriteRenderer dSR = diningFloorGO.AddComponent<SpriteRenderer>();
            dSR.sprite = woodFloorSprite;
            dSR.drawMode = SpriteDrawMode.Tiled;
            dSR.size = new Vector2(16f, 9f);
            dSR.sortingOrder = -30;

            // Boundary Walls with solid physical colliders
            if (wallBorderSprite != null)
            {
                // Left
                GameObject leftWall = new GameObject("Wall_Left");
                leftWall.transform.SetParent(floorRoot.transform);
                leftWall.transform.position = GridToWorldEditor(new Vector2Int(7, 1), 1, 15);
                SpriteRenderer lWSR = leftWall.AddComponent<SpriteRenderer>();
                lWSR.sprite = wallBorderSprite;
                lWSR.drawMode = SpriteDrawMode.Tiled;
                lWSR.size = new Vector2(1f, 15f);
                lWSR.sortingOrder = -20;
                var lCol = leftWall.AddComponent<BoxCollider2D>();
                lCol.size = new Vector2(1f, 15f);

                // Right
                GameObject rightWall = new GameObject("Wall_Right");
                rightWall.transform.SetParent(floorRoot.transform);
                rightWall.transform.position = GridToWorldEditor(new Vector2Int(24, 1), 1, 15);
                SpriteRenderer rWSR = rightWall.AddComponent<SpriteRenderer>();
                rWSR.sprite = wallBorderSprite;
                rWSR.drawMode = SpriteDrawMode.Tiled;
                rWSR.size = new Vector2(1f, 15f);
                rWSR.sortingOrder = -20;
                var rCol = rightWall.AddComponent<BoxCollider2D>();
                rCol.size = new Vector2(1f, 15f);

                // Bottom
                GameObject bottomWall = new GameObject("Wall_Bottom");
                bottomWall.transform.SetParent(floorRoot.transform);
                bottomWall.transform.position = GridToWorldEditor(new Vector2Int(7, 0), 18, 1);
                SpriteRenderer bWSR = bottomWall.AddComponent<SpriteRenderer>();
                bWSR.sprite = wallBorderSprite;
                bWSR.drawMode = SpriteDrawMode.Tiled;
                bWSR.size = new Vector2(18f, 1f);
                bWSR.sortingOrder = -20;
                var bCol = bottomWall.AddComponent<BoxCollider2D>();
                bCol.size = new Vector2(18f, 1f);

                // Top Walls (North Tavern Wall with molded cornice, windows, and entrance doorway)
                Sprite rusticWallSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/wall_wood_rustic.png") ?? wallBorderSprite;
                Sprite windowSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Windows/window_wood_curtains.png");

                // Top Left Wall (7x2 units)
                GameObject topWallL = new GameObject("Wall_Top_Left");
                topWallL.transform.SetParent(floorRoot.transform);
                topWallL.transform.position = new Vector3(-5.5f, 5.0f, 0f);
                SpriteRenderer tWLSR = topWallL.AddComponent<SpriteRenderer>();
                tWLSR.sprite = rusticWallSprite;
                tWLSR.drawMode = SpriteDrawMode.Tiled;
                tWLSR.size = new Vector2(7f, 2f);
                tWLSR.sortingOrder = -20;
                var tlCol = topWallL.AddComponent<BoxCollider2D>();
                tlCol.size = new Vector2(7f, 2f);

                if (windowSprite != null)
                {
                    GameObject winL = new GameObject("Window_Top_Left");
                    winL.transform.SetParent(floorRoot.transform);
                    winL.transform.position = new Vector3(-5.5f, 5.0f, 0f);
                    SpriteRenderer winLSR = winL.AddComponent<SpriteRenderer>();
                    winLSR.sprite = windowSprite;
                    winLSR.sortingOrder = -19;

                    var wlcL = winL.AddComponent<VillaDelChef.URBAN.WindowLightController>();
                    wlcL.dayFacade = windowSprite;
                    wlcL.sunsetFacade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Windows/window_wood_curtains_sunset.png");
                    wlcL.nightLitFacade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Windows/window_wood_curtains_night_lit.png");
                    wlcL.nightUnlitFacade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Windows/window_wood_curtains_night_unlit.png");
                }

                // Top Right Wall (7x2 units)
                GameObject topWallR = new GameObject("Wall_Top_Right");
                topWallR.transform.SetParent(floorRoot.transform);
                topWallR.transform.position = new Vector3(5.5f, 5.0f, 0f);
                SpriteRenderer tWRSR = topWallR.AddComponent<SpriteRenderer>();
                tWRSR.sprite = rusticWallSprite;
                tWRSR.drawMode = SpriteDrawMode.Tiled;
                tWRSR.size = new Vector2(7f, 2f);
                tWRSR.sortingOrder = -20;
                var trCol = topWallR.AddComponent<BoxCollider2D>();
                trCol.size = new Vector2(7f, 2f);

                if (windowSprite != null)
                {
                    GameObject winR = new GameObject("Window_Top_Right");
                    winR.transform.SetParent(floorRoot.transform);
                    winR.transform.position = new Vector3(5.5f, 5.0f, 0f);
                    SpriteRenderer winRSR = winR.AddComponent<SpriteRenderer>();
                    winRSR.sprite = windowSprite;
                    winRSR.sortingOrder = -19;

                    var wlcR = winR.AddComponent<VillaDelChef.URBAN.WindowLightController>();
                    wlcR.dayFacade = windowSprite;
                    wlcR.sunsetFacade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Windows/window_wood_curtains_sunset.png");
                    wlcR.nightLitFacade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Windows/window_wood_curtains_night_lit.png");
                    wlcR.nightUnlitFacade = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Windows/window_wood_curtains_night_unlit.png");
                }
            }

            // 2. Kitchen Partition Walls & Swinging Door (Separating Kitchen from Dining Room)
            Sprite kitchenWallSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/wall_kitchen_partition.png");
            Sprite kitchenDoorClosedSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Doors/door_kitchen_closed.png");
            Sprite kitchenDoorOpenSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/Doors/door_kitchen_open.png");

                // Left Wall Partition (x: 8..12, y: 6 -> width 5, height 1)
                if (kitchenWallSprite != null)
                {
                    GameObject kwL = new GameObject("Wall_Kitchen_Partition_Left");
                    kwL.transform.SetParent(floorRoot.transform);
                    kwL.transform.position = GridToWorldEditor(new Vector2Int(8, 6), 5, 1);
                SpriteRenderer kwLSR = kwL.AddComponent<SpriteRenderer>();
                kwLSR.sprite = kitchenWallSprite;
                kwLSR.drawMode = SpriteDrawMode.Tiled;
                    kwLSR.size = new Vector2(5f, 1f);
                kwLSR.sortingOrder = -20;
                var kwLCol = kwL.AddComponent<BoxCollider2D>();
                    kwLCol.size = new Vector2(5f, 1f);

                    // Right Wall Partition (x: 14..23, y: 6 -> width 10, height 1)
                    GameObject kwR = new GameObject("Wall_Kitchen_Partition_Right");
                    kwR.transform.SetParent(floorRoot.transform);
                    kwR.transform.position = GridToWorldEditor(new Vector2Int(14, 6), 10, 1);
                SpriteRenderer kwRSR = kwR.AddComponent<SpriteRenderer>();
                kwRSR.sprite = kitchenWallSprite;
                kwRSR.drawMode = SpriteDrawMode.Tiled;
                    kwRSR.size = new Vector2(10f, 1f);
                kwRSR.sortingOrder = -20;
                var kwRCol = kwR.AddComponent<BoxCollider2D>();
                    kwRCol.size = new Vector2(10f, 1f);
            }

                // Kitchen Swinging Door with DoorController (x: 13, y: 6 -> width 1.0, height 2.0)
            if (kitchenDoorClosedSprite != null)
            {
                GameObject kDoor = new GameObject("Door_Kitchen");
                kDoor.transform.SetParent(floorRoot.transform);
                    kDoor.transform.position = GridToWorldEditor(new Vector2Int(13, 6), 1, 1) + new Vector3(0f, 0.5f, 0f);
                // Misma escala canonica que la ruta de reparacion: 1 celda de ancho x 2 de alto.
                kDoor.transform.localScale = Vector3.one * KitchenModuleRules.ComputeDoorScale(kitchenDoorClosedSprite.bounds, 1f);
                SpriteRenderer kdSR = kDoor.AddComponent<SpriteRenderer>();
                kdSR.sprite = kitchenDoorClosedSprite;
                kdSR.sortingOrder = -19;

                var dCtrl = kDoor.AddComponent<DoorController>();
                dCtrl.spriteClosed = kitchenDoorClosedSprite;
                dCtrl.spriteOpen = kitchenDoorOpenSprite;
                dCtrl.sfxDoorOpen = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_open.wav");
                dCtrl.sfxDoorClose = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_close.wav");

                var dCol = kDoor.GetComponent<BoxCollider2D>();
                if (dCol == null) dCol = kDoor.AddComponent<BoxCollider2D>();
                dCol.isTrigger = true;
                dCol.size = new Vector2(1.25f, 1.75f);
            }

            // 2b. Kitchen Stations, Professional Furniture & Wall Shelves
            GameObject stationsRoot = new GameObject("--- KITCHEN STATIONS & FURNITURE ---");

            // Canonical 16x6 Starter Kitchen Layout por 5 Zonas Funcionales (media_1792713176376.jpg)
            // 1. ZONA DE COCCIÓN (Pared Sur, y = 1, x: 8..17)
            SpawnEditorCookingStation(stationsRoot, "Cocina a Gas", "stove_01", StationType.Cocina, KitchenLayoutPlan.PositionOf("stove_01"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_stove_pro.png", 2, 1);
            SpawnEditorCookingStation(stationsRoot, "Freidora Profesional", "station_freidora", StationType.Freidora, KitchenLayoutPlan.PositionOf("station_freidora"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_deep_fryer.png", 1, 1);
            SpawnEditorCookingStation(stationsRoot, "Parrilla de Hierro", "grill_01", StationType.Parrilla, KitchenLayoutPlan.PositionOf("grill_01"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_grill_iron.png", 2, 1);
            SpawnEditorCookingStation(stationsRoot, "Horno Industrial", "station_horno_industrial", StationType.HornoIndustrial, KitchenLayoutPlan.PositionOf("station_horno_industrial"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_oven_industrial.png", 2, 1);
            SpawnEditorWorkSurface(stationsRoot, "Station_MesonSur", "kitchen_worktop", KitchenLayoutPlan.PositionOf("kitchen_worktop", 1));

            // 2. ZONA DE EMPLATADO / DESPACHO (Pared Sur, y = 1, x: 18..23)
            SpawnEditorDeliveryCounter(stationsRoot, "counter_delivery", KitchenLayoutPlan.PositionOf("counter_delivery"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/counter_service_steel.png");

            // 3. ZONA DE LAVADO (Pared Norte, y = 5, x: 8..12)
            SpawnEditorCookingStation(stationsRoot, "Fregadero Doble", "station_fregadero", StationType.Fregadero, KitchenLayoutPlan.PositionOf("station_fregadero"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_sink_double.png", 2, 1);
            Sprite procSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Stations/station_procesador.png");
            SpawnEditorCraftingStation(stationsRoot, CraftingStationType.Procesador, "Procesador Culinario", KitchenLayoutPlan.PositionOf("station_procesador"), procSprite);

            // 4. ZONA DE PREPARACIÓN (Pared Norte, y = 5, x: 14..18)
            Sprite doughSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Stations/station_mesaamasado.png");
            SpawnEditorCraftingStation(stationsRoot, CraftingStationType.MesaAmasado, "Mesa de Amasado", KitchenLayoutPlan.PositionOf("station_mesaamasado"), doughSprite);
            SpawnEditorWorkSurface(stationsRoot, "Station_MesonAuxiliar", "kitchen_worktop_compact", KitchenLayoutPlan.PositionOf("kitchen_worktop_compact"));
            SpawnEditorWorkSurface(stationsRoot, "Station_Mesa de Preparacion", "kitchen_worktop", KitchenLayoutPlan.PositionOf("kitchen_worktop"));

            // 5. ZONA DE ALMACENAMIENTO (Pared Norte, y = 5, x: 19..23)
            SpawnEditorCookingStation(stationsRoot, "Arcón Congelador", "station_congelador", StationType.Congelador, KitchenLayoutPlan.PositionOf("station_congelador"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_freezer.png", 1, 1);
            SpawnEditorCookingStation(stationsRoot, "Refrigerador Alto", "station_refrigerador", StationType.Refrigerador, KitchenLayoutPlan.PositionOf("station_refrigerador"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_refrigerator_tall.png", 2, 1);
            Sprite millSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Stations/station_molino.png");
            SpawnEditorCraftingStation(stationsRoot, CraftingStationType.Molino, "Molino de Grano", KitchenLayoutPlan.PositionOf("station_molino"), millSprite);
            SpawnEditorCookingStation(stationsRoot, "Microondas Gourmet", "station_microondas", StationType.Microondas, KitchenLayoutPlan.PositionOf("station_microondas"), "Assets/_Projet/Art/Furniture/Kitchen/Stations/station_microwave.png", 1, 1);

            // Apply the same catalog dimensions, sprites and colliders as the repair path.
            foreach (var module in stationsRoot.GetComponentsInChildren<GridObject>())
                ConfigureCanonicalGridObject(module, module.gridPosition);

            EnsureCanonicalKitchenSupportProps(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), stationsRoot);

            ApplyDiningPlan(new GameObject("--- DINING FURNITURE ---"));

            // 4. Exterior & Farming (Dedicated Chef's Garden in West Patio - zero wall overlap)
            GameObject exteriorRoot = new GameObject("--- EXTERIOR & FARMING ---");
            Sprite plotSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Exterior/Crops/crop_plot.png");
            FurnitureSO plotSO = Resources.Load<FurnitureSO>("Furniture/crop_plot");
            CropSO cropStrawberry = Resources.Load<CropSO>("Crops/crop_strawberry");
            CropSO cropPotato = Resources.Load<CropSO>("Crops/crop_tomate");

            SpawnEditorCropPlot(exteriorRoot, plotSO, new Vector2Int(3, 8), plotSprite, null);
            SpawnEditorCropPlot(exteriorRoot, plotSO, new Vector2Int(3, 11), plotSprite, null);
            SpawnEditorCropPlot(exteriorRoot, plotSO, new Vector2Int(3, 14), plotSprite, null);

            // Grand Restaurant Entrance (Archway, Double Swinging Doors, and Cobblestone Threshold)
            Sprite archSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/arch_restaurant_entrance.png");
            Sprite doorsSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/door_restaurant_double.png");
            cobblestoneSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_cobblestone.png") ?? cobblestoneSprite;

            // Cobblestone Walkway connecting Market Boulevard (y=19) to Restaurant Entrance (y=16)
            if (cobblestoneSprite != null)
            {
                GameObject walkwayGO = new GameObject("Entrance_Cobblestone_Walkway");
                walkwayGO.transform.SetParent(exteriorRoot.transform);
                walkwayGO.transform.position = GridToWorldEditor(new Vector2Int(14, 16), 4, 3);
                SpriteRenderer wSR = walkwayGO.AddComponent<SpriteRenderer>();
                wSR.sprite = cobblestoneSprite;
                wSR.drawMode = SpriteDrawMode.Tiled;
                wSR.size = new Vector2(4f, 3f);
                wSR.sortingOrder = -50;
            }

            // Double Swinging Restaurant Doors (Wooden Frame, Beveled Glass, Brass Handles)
            if (doorsSprite != null)
            {
                GameObject doorsGO = new GameObject("Entrance_DoubleDoors");
                doorsGO.transform.SetParent(exteriorRoot.transform);
                doorsGO.transform.position = GridToWorldEditor(new Vector2Int(14, 16), 4, 1) + new Vector3(0f, 0.25f, 0f);
                SpriteRenderer doorsSR = doorsGO.AddComponent<SpriteRenderer>();
                doorsSR.sprite = doorsSprite;
                doorsSR.sortingOrder = 5;

                var doorCtrl = doorsGO.AddComponent<DoorController>();
                doorCtrl.spriteClosed = doorsSprite;
                doorCtrl.spriteOpen = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/door_restaurant_double_open.png");
                doorCtrl.sfxDoorOpen = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_open.wav");
                doorCtrl.sfxDoorClose = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_close.wav");
            }

            // Grand Entrance Archway with Lanterns
            if (archSprite != null)
            {
                GameObject archGO = new GameObject("Entrance_Archway");
                archGO.transform.SetParent(exteriorRoot.transform);
                archGO.transform.position = GridToWorldEditor(new Vector2Int(14, 16), 4, 1) + new Vector3(0f, 0.95f, 0f);
                SpriteRenderer aSR = archGO.AddComponent<SpriteRenderer>();
                aSR.sprite = archSprite;
                aSR.sortingOrder = 15;
            }


            // Continuous Colonial Street Facades along Gabriela Mistral & Terral
            SpawnEditorStreetFacades(exteriorRoot);

            // Specialist Vendor Buildings at y = 20 (Individualized storefronts for all 7 merchants)
            SpawnEditorVendorBuildings(exteriorRoot);

            // Expansion Signs
            SpawnEditorExpansionSigns(exteriorRoot);

            // 5. Characters Previews in Scene
            GameObject charactersRoot = new GameObject("--- CHARACTERS (AVATAR & WORKER) ---");
            Sprite chefPlayerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Characters/Player/chef_player.png");
            Sprite workerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Characters/NPC/npc_tomas.png");

            if (chefPlayerSprite != null)
            {
                GameObject playerGO = new GameObject("PlayerAvatar_Chef");
                playerGO.tag = "Player";
                playerGO.transform.SetParent(charactersRoot.transform);
                playerGO.transform.position = new Vector3(0f, -7.5f, 0f);
                SpriteRenderer pSR = playerGO.AddComponent<SpriteRenderer>();
                pSR.sortingOrder = 6;

                playerGO.AddComponent<Animator>();
                var app = playerGO.AddComponent<Characters.CharacterAppearanceController>();
                CharacterSO belialSO = Resources.Load<CharacterSO>("Characters/belial") 
                                    ?? Resources.Load<CharacterSO>("Characters/alex");
                if (belialSO != null)
                {
                    app.ApplyCharacter(belialSO, CharacterOutfit.ChefBlack);
                }

                playerGO.AddComponent<Characters.PlayerController>();
            }

            if (workerSprite != null)
            {
                GameObject workerGO = new GameObject("Worker_Tomas");
                workerGO.transform.SetParent(charactersRoot.transform);
                workerGO.transform.position = new Vector3(2.5f, -7.5f, 0f);

                float wHeight = workerSprite.rect.height / workerSprite.pixelsPerUnit;
                float wScale = 1.20f / Mathf.Max(0.1f, wHeight);
                workerGO.transform.localScale = new Vector3(wScale, wScale, 1f);

                SpriteRenderer wSR = workerGO.AddComponent<SpriteRenderer>();
                wSR.sprite = workerSprite;
                wSR.sortingOrder = 6;

                var wc = workerGO.AddComponent<Workers.WorkerController>();
                wc.workerData = Resources.Load<WorkerSO>("Workers/worker_tomas") ?? ScriptableObject.CreateInstance<WorkerSO>();
                wc.workerData.workerID = "worker_tomas";
                wc.workerData.workerName = "Tomás el Ayudante";
                wc.workerData.characterSprite = workerSprite;
                workerGO.AddComponent<Characters.CharacterAppearanceController>();
            }
        }

        private static void SpawnEditorCookingStation(GameObject parent, string name, string soId, StationType type, Vector2Int gridPos, string spritePath, int sizeX = 2, int sizeY = 1)
        {
            GameObject go = new GameObject($"Station_{name}");
            go.transform.SetParent(parent.transform);
            go.transform.position = GridToWorldEditor(gridPos, sizeX, sizeY);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) sr.sprite = sp;
            sr.sortingOrder = 2;

            // Escala unificada idéntica a las mesas (PPU = 32, escala 1.0)
            go.transform.localScale = Vector3.one;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.2f, 0.8f);
            col.offset = new Vector2(0f, -0.3f);

            var furnSO = Resources.Load<FurnitureSO>($"Furniture/{soId}");
            if (furnSO != null)
            {
                Sprite canonicalSprite = furnSO.GetDirectionalSprite(0, out bool flipX);
                if (canonicalSprite != null) sr.sprite = canonicalSprite;
                sr.flipX = flipX;
            }
            var stationSO = System.Array.Find(Resources.LoadAll<StationSO>("Stations"), candidate =>
                candidate != null && candidate.stationType == type);

            if (type == StationType.Microondas)
            {
                var micro = go.AddComponent<MicrowaveStation>();
                micro.gridPosition = gridPos;
                micro.furnitureData = furnSO;
                micro.stationData = stationSO;
                micro.stationRenderer = sr;
                ConfigureCounterStation(micro);
            }
            else if (type == StationType.Refrigerador || type == StationType.Congelador)
            {
                var cold = go.AddComponent<ColdStorageStation>();
                cold.gridPosition = gridPos;
                cold.furnitureData = furnSO;
                cold.stationData = stationSO;
                cold.stationRenderer = sr;
            }
            else if (type == StationType.Fregadero)
            {
                var wash = go.AddComponent<WashStation>();
                wash.gridPosition = gridPos;
                wash.furnitureData = furnSO;
                wash.stationData = stationSO;
                wash.stationRenderer = sr;
            }
            else
            {
                CookingStation station = go.AddComponent<CookingStation>();
                station.stationType = type;
                station.gridPosition = gridPos;
                station.furnitureData = furnSO;
                station.stationData = stationSO;
            }
        }

        private static void SpawnEditorWallShelf(GameObject parent, string name, Vector3 pos, string spritePath)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.position = pos;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) sr.sprite = sp;
            sr.sortingOrder = 5;
            go.transform.localScale = Vector3.one;
        }

        private static void SpawnEditorWorkSurface(GameObject parent, string name, string furnitureID, Vector2Int gridPos)
        {
            FurnitureSO furniture = Resources.Load<FurnitureSO>($"Furniture/{furnitureID}");
            if (furniture == null)
            {
                Debug.LogError($"[RestaurantSceneSetupEditor] Falta Furniture/{furnitureID}.");
                return;
            }

            Vector2Int dimensions = KitchenModuleRules.Dimensions(furniture);
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.position = GridToWorldEditor(gridPos, dimensions.x, dimensions.y);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = furniture.GetDirectionalSprite(0, out bool flipX);
            renderer.flipX = flipX;
            renderer.sortingOrder = 3;

            BoxCollider2D collider = go.AddComponent<BoxCollider2D>();
            collider.isTrigger = false;
            collider.size = new Vector2(dimensions.x * 0.75f, 0.8f);
            collider.offset = new Vector2(0f, -0.3f);

            KitchenWorkSurface surface = go.AddComponent<KitchenWorkSurface>();
            surface.furnitureData = furniture;
            surface.gridPosition = gridPos;
            surface.rotationDegrees = 0;
            surface.blocksWalkability = true;
        }

        private static void SpawnEditorKitchenCounter(GameObject parent, string name, Vector2Int gridPos, string spritePath)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent.transform);
            go.transform.position = GridToWorldEditor(gridPos, 1, 1);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) sr.sprite = sp;
            sr.sortingOrder = 2;
            go.transform.localScale = Vector3.one;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 1f);
        }

        private static void SpawnEditorDeliveryCounter(GameObject parent, string soId, Vector2Int gridPos, string spritePath)
        {
            GameObject go = new GameObject("DeliveryCounter");
            go.transform.SetParent(parent.transform);
            go.transform.position = GridToWorldEditor(gridPos, 2, 1);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            if (sp != null) sr.sprite = sp;
            sr.sortingOrder = 2;

            go.transform.localScale = Vector3.one;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.9f, 0.8f);
            col.offset = new Vector2(0f, -0.1f);

            DeliveryCounter counter = go.AddComponent<DeliveryCounter>();
            counter.gridPosition = gridPos;
            counter.furnitureData = Resources.Load<FurnitureSO>($"Furniture/{soId}");
        }

        private static T DiningComponent<T>(GameObject go) where T : Component
        {
            var component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }

        private static GameObject DiningChild(Transform parent, string id)
        {
            var child = parent.Find(id);
            if (child != null) return child.gameObject;
            var go = new GameObject(id);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static void RemoveDiningPiece(Transform piece, Transform root)
        {
            // Preserve unrelated children even on an obsolete table or chair.
            while (piece.childCount > 0)
                piece.GetChild(0).SetParent(root, true);
            Object.DestroyImmediate(piece.gameObject);
        }

        private static void RepairDiningEnvelope(UnityEngine.SceneManagement.Scene scene)
        {
            var hudObject = FindInScene(scene, "HUD");
            var hud = hudObject != null ? hudObject.GetComponent<HUDController>() : null;
            if (hud != null)
                hud.tutorialPointer = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/tutorial_pointer_arrow.png");

            var arch = FindInScene(scene, "Entrance_Archway");
            if (arch != null) arch.SetActive(false);
            var doors = FindInScene(scene, "Entrance_DoubleDoors");
            var wall = FindInScene(scene, "Wall_Top_Left");
            if (doors != null && wall != null)
            {
                // El marco transparente necesita el mismo revestimiento que los tramos laterales.
                var backing = DiningChild(doors.transform.parent, "Entrance_InteriorWall");
                backing.transform.position = new Vector3(0, 5, 0);
                var lining = DiningComponent<SpriteRenderer>(backing);
                var source = wall.GetComponent<SpriteRenderer>();
                lining.sprite = source.sprite;
                lining.drawMode = SpriteDrawMode.Tiled;
                lining.size = new Vector2(4, 2);
                lining.sortingOrder = source.sortingOrder;
                doors.transform.localScale = new Vector3(0.75f, 0.75f, 1);
                var trigger = doors.GetComponent<BoxCollider2D>();
                if (trigger != null) trigger.size = new Vector2(2.4f, 1.4f) / 0.75f;
            }

            foreach (string roomName in new[] { "Room_Terraza", "Room_Huerto" })
            {
                var roomObject = FindInScene(scene, roomName);
                if (roomObject == null) continue;
                var room = roomObject.GetComponent<RestaurantExpansionRoom>();
                if (room == null) continue;
                var visuals = new System.Collections.Generic.List<SpriteRenderer>();
                foreach (var sr in room.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr.name == roomName + "_Floor" || sr.name.StartsWith(roomName + "_Wall_") ||
                        sr.gameObject == room.lockedInteriorOverlay) visuals.Add(sr);
                }
                if (room.expansionID == "exp_crops")
                {
                    foreach (var root in scene.GetRootGameObjects())
                        foreach (var plot in root.GetComponentsInChildren<CropPlot>(true))
                            if (room.RoomBounds.Contains(plot.transform.position))
                                visuals.AddRange(plot.GetComponentsInChildren<SpriteRenderer>(true));
                }
                room.hiddenWhileLocked = visuals.ToArray();
                room.ApplyLockState(room.IsUnlocked, notifyCamera: false);
            }
        }

        internal static void ApplyDiningPlan(GameObject root)
        {
            const string art = "Assets/_Projet/Art/Furniture/";
            var tables = new System.Collections.Generic.List<Table>(root.GetComponentsInChildren<Table>(true));
            var chairs = new System.Collections.Generic.List<Chair>(root.GetComponentsInChildren<Chair>(true));
            foreach (var spec in DiningLayoutPlan.Tables)
            {
                string id = $"Table_{spec.origin.x}_{spec.origin.y}";
                var table = tables.Find(t => t.name == id);
                if (table == null) table = DiningComponent<Table>(DiningChild(root.transform, id));
                tables.Remove(table);
                table.transform.position = GridToWorldEditor(spec.origin, spec.size.x, spec.size.y);
                table.transform.localScale = Vector3.one;
                table.gridPosition = spec.origin;
                table.tableNumber = spec.tableNumber;
                table.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + spec.furnitureId);
                var top = DiningComponent<SpriteRenderer>(table.gameObject);
                top.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(art + "Tables/table_wood.png");
                top.sortingOrder = 2;
                DiningComponent<BoxCollider2D>(table.gameObject).size = new Vector2(1.8f, 1.8f);
                table.chairs.Clear();
                foreach (var seat in DiningLayoutPlan.Chairs)
                {
                    if (seat.tableId != spec.id) continue;
                    var go = DiningChild(table.transform, seat.id);
                    var chair = DiningComponent<Chair>(go);
                    chairs.Remove(chair);
                    chair.attachedTable = table;
                    chair.gridPosition = seat.cell;
                    chair.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + seat.furnitureId);
                    var sr = DiningComponent<SpriteRenderer>(go);
                    chair.UpdateChairFacing(table);
                    go.transform.position = GridToWorldEditor(seat.cell, 1, 1) + chair.SeatOffset();
                    int angle = chair.rotationDegrees;
                    sr.sortingOrder = angle == 0 ? 1 : angle == 180 ? 3 : 2;
                    DiningComponent<BoxCollider2D>(go).size = new Vector2(0.8f, 0.8f);
                    chair.sitPosition = DiningChild(go.transform, "SitPosition").transform;
                    table.chairs.Add(chair);
                }
            }
            foreach (var chair in chairs)
            {
                var sit = chair.transform.Find("SitPosition");
                if (sit != null && sit.childCount == 0 && sit.GetComponents<Component>().Length == 1)
                    Object.DestroyImmediate(sit.gameObject);
                RemoveDiningPiece(chair.transform, root.transform);
            }
            foreach (var table in tables) RemoveDiningPiece(table.transform, root.transform);

            foreach (var decor in DiningLayoutPlan.Decorations)
            {
                var go = DiningChild(root.transform, decor.id);
                go.transform.position = GridToWorldEditor(decor.cell, decor.size.x, decor.size.y);
                var sr = DiningComponent<SpriteRenderer>(go);
                sr.sprite = decor.blocksWalking ? Resources.Load<Sprite>("Decorations/" + decor.furnitureId)
                    : AssetDatabase.LoadAssetAtPath<Sprite>(art + "Decorations/Lote05/" +
                        (decor.id == "decor_menu_board" ? "menu_chalkboard_elqui.png" : "painting_torre_bauer.png"));
                sr.sortingOrder = decor.blocksWalking ? 2 : -1;
                if (sr.sprite != null)
                {
                    var size = sr.sprite.bounds.size;
                    go.transform.localScale = Vector3.one * Mathf.Min(decor.size.x / size.x, decor.size.y / size.y);
                }
                if (!decor.blocksWalking) continue;
                var plant = DiningComponent<GridObject>(go);
                plant.gridPosition = decor.cell;
                plant.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + decor.fallbackFurnitureId);
                DiningComponent<BoxCollider2D>(go).size = Vector2.one * (0.85f / go.transform.localScale.x);
            }
        }

        private static void SpawnEditorCropPlot(GameObject parent, FurnitureSO plotSO, Vector2Int gridPos, Sprite plotSprite, CropSO initialCrop)
        {
            GameObject go = new GameObject($"CropPlot_{gridPos.x}_{gridPos.y}");
            go.transform.SetParent(parent.transform);
            go.transform.position = GridToWorldEditor(gridPos, 2, 2);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            if (plotSprite != null) sr.sprite = plotSprite;
            sr.sortingOrder = 1;

            go.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.6f, 1.6f);
            col.isTrigger = true;

            GameObject plantLayer = new GameObject("PlantVisual");
            plantLayer.transform.SetParent(go.transform);
            plantLayer.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            SpriteRenderer plantSR = plantLayer.AddComponent<SpriteRenderer>();
            plantSR.sortingOrder = 3;

            CropPlot plot = go.AddComponent<CropPlot>();
            plot.plotBaseRenderer = sr;
            plot.plantRenderer = plantSR;
            plot.gridPosition = gridPos;
            plot.furnitureData = plotSO;

            if (initialCrop != null)
            {
                // G09: Parcela inicial prehorneada lista para cosechar en tutorial
                plot.RestoreState(initialCrop, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - (long)initialCrop.totalGrowthTimeSeconds - 10);
            }
        }

        private static void SpawnEditorCraftingStation(GameObject parent, CraftingStationType type, string name, Vector2Int gridPos, Sprite sprite)
        {
            GameObject go = new GameObject($"CraftingStation_{name}");
            go.transform.SetParent(parent.transform);
            int sizeX = (type == CraftingStationType.MesaAmasado) ? 2 : 1;
            go.transform.position = GridToWorldEditor(gridPos, sizeX, 1);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 3;

            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.5f, 0.8f);
            col.offset = new Vector2(0f, -0.3f);

            CraftingStation station = go.AddComponent<CraftingStation>();
            station.stationType = type;
            station.stationName = name;
            station.stationRenderer = sr;
            station.gridPosition = gridPos;
            station.furnitureData = Resources.Load<FurnitureSO>($"Furniture/station_{type.ToString().ToLower()}");
            ConfigureCounterStation(station);
        }

        private static void SpawnEditorStreetFacades(GameObject parent)
        {
            Sprite facadeTerral = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Exterior/Facades/facade_hotel_viento_vicuna.png");
            Sprite facadeComercio = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Exterior/Facades/facade_cafe_vicuna.png");

            // Hilera continua de fachadas coloniales de adobe elquino detrás de los puestos de Gabriela Mistral (worldY = 12.5f)
            float facadesY = 19.0f;

            if (facadeTerral != null)
            {
                // Casona 1 (Extremo Oeste de la cuadra)
                GameObject f1 = new GameObject("Facade_HotelTerral_West");
                f1.transform.SetParent(parent.transform);
                f1.transform.position = new Vector3(-14.5f, facadesY, 0f);
                SpriteRenderer sr1 = f1.AddComponent<SpriteRenderer>();
                sr1.sprite = facadeTerral;
                sr1.sortingOrder = 3;

                // Casona 3 (Pueblito de Artesanos Central)
                GameObject f3 = new GameObject("Facade_PueblitoArtesanos_Center");
                f3.transform.SetParent(parent.transform);
                f3.transform.position = new Vector3(-2.5f, facadesY, 0f);
                SpriteRenderer sr3 = f3.AddComponent<SpriteRenderer>();
                sr3.sprite = facadeTerral;
                sr3.sortingOrder = 3;

                // Casona 5 (Esquina Calle Gabriela Mistral / San Martín)
                GameObject f5 = new GameObject("Facade_Casona_MistralCorner");
                f5.transform.SetParent(parent.transform);
                f5.transform.position = new Vector3(9.5f, facadesY, 0f);
                SpriteRenderer sr5 = f5.AddComponent<SpriteRenderer>();
                sr5.sprite = facadeTerral;
                sr5.sortingOrder = 3;
            }

            if (facadeComercio != null)
            {
                // Casona 2 (Comercio Centro-Oeste)
                GameObject f2 = new GameObject("Facade_Comercio_CenterWest");
                f2.transform.SetParent(parent.transform);
                f2.transform.position = new Vector3(-8.5f, facadesY, 0f);
                SpriteRenderer sr2 = f2.AddComponent<SpriteRenderer>();
                sr2.sprite = facadeComercio;
                sr2.sortingOrder = 3;

                // Casona 4 (Comercio Centro-Este)
                GameObject f4 = new GameObject("Facade_Comercio_CenterEast");
                f4.transform.SetParent(parent.transform);
                f4.transform.position = new Vector3(3.5f, facadesY, 0f);
                SpriteRenderer sr4 = f4.AddComponent<SpriteRenderer>();
                sr4.sprite = facadeComercio;
                sr4.sortingOrder = 3;
            }
        }

        private static void SpawnEditorVendorBuildings(GameObject parent)
        {
            var shops = new[]
            {
                new {
                    objectName = "Tienda_Pescaderia_Marina",
                    id = "shop_marina",
                    name = "Pescadería de Marina",
                    npcId = "npc_marina",
                    worldX = -18f,
                    gridPos = new Vector2Int(1, 20),
                    spritePath = "Assets/_Projet/Art/Exterior/Stores/store_pescaderia_lucas.png",
                    minLevel = 2
                },
                new {
                    objectName = "Tienda_Carniceria_Bruno",
                    id = "shop_bruno",
                    name = "Carnicería de Bruno",
                    npcId = "npc_bruno",
                    worldX = -12f,
                    gridPos = new Vector2Int(5, 20),
                    spritePath = "Assets/_Projet/Art/Exterior/Stores/store_carniceria_bruno.png",
                    minLevel = 1
                },
                new {
                    objectName = "Tienda_Verduleria_Elena",
                    id = "shop_elena",
                    name = "Verdulería de Elena",
                    npcId = "npc_elena",
                    worldX = -6f,
                    gridPos = new Vector2Int(9, 20),
                    spritePath = "Assets/_Projet/Art/Exterior/Stores/store_verduleria_elena.png",
                    minLevel = 1
                },
                new {
                    objectName = "Tienda_Panaderia_Tomas",
                    id = "shop_tomas",
                    name = "Panadería de Tomás",
                    npcId = "npc_tomas",
                    worldX = 0f,
                    gridPos = new Vector2Int(13, 20),
                    spritePath = "Assets/_Projet/Art/Exterior/Stores/store_panaderia_tomas.png",
                    minLevel = 1
                },
                new {
                    objectName = "Tienda_Especias_Condimentos",
                    id = "shop_condimentos",
                    name = "Especias del Valle",
                    npcId = "npc_condimentos",
                    worldX = 6f,
                    gridPos = new Vector2Int(17, 20),
                    spritePath = "Assets/_Projet/Art/Exterior/Stores/store_especias_condimentos.png",
                    minLevel = 1
                },
                new {
                    objectName = "Tienda_Bazar_Amelia",
                    id = "shop_amelia",
                    name = "Bazar de Amelia",
                    npcId = "npc_amelia",
                    worldX = 12f,
                    gridPos = new Vector2Int(21, 20),
                    spritePath = "Assets/_Projet/Art/Exterior/Stores/store_bazar_amelia.png",
                    minLevel = 3
                },
                new {
                    objectName = "Tienda_Queseria_Sofia",
                    id = "shop_sofia",
                    name = "Quesería de Sofía",
                    npcId = "npc_sofia",
                    worldX = 18f,
                    gridPos = new Vector2Int(25, 20),
                    spritePath = "Assets/_Projet/Art/Exterior/Stores/store_queseria_sofia.png",
                    minLevel = 2
                }
            };

            foreach (var s in shops)
            {
                Vector3 worldPos = new Vector3(s.worldX, 21f, 0f);
                GameObject shopGO = new GameObject(s.objectName);
                shopGO.transform.SetParent(parent.transform);
                shopGO.transform.position = worldPos;

                SpriteRenderer sr = shopGO.AddComponent<SpriteRenderer>();
                Sprite storeSp = AssetDatabase.LoadAssetAtPath<Sprite>(s.spritePath);
                if (storeSp != null) sr.sprite = storeSp;
                sr.sortingOrder = 5;

                BoxCollider2D col = shopGO.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4f, 5f);
                col.offset = new Vector2(0f, 2.5f);
                col.isTrigger = false;

                NPCSO npc = Resources.Load<NPCSO>($"NPC/{s.npcId}");
                VendorBuilding vb = shopGO.AddComponent<VendorBuilding>();
                vb.stallRenderer = sr;
                vb.Setup(s.id, s.name, npc, s.gridPos, storeSp, s.minLevel);

                // Setup recalcula según el sprite; la fachada canónica siempre es 4x5.
                col.size = new Vector2(4f, 5f);
                col.offset = new Vector2(0f, 2.5f);
                col.isTrigger = false;
                shopGO.transform.position = worldPos;
            }
        }

        private static void SpawnEditorExpansionSigns(GameObject parent)
        {
            var expansions = Resources.LoadAll<ExpansionSO>("Expansions");
            if (expansions == null || expansions.Length == 0) return;

            Sprite signSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Construction/sign_wood.png");

            foreach (var exp in expansions)
            {
                if (exp == null) continue;

                GameObject signGO = new GameObject($"ExpansionSign_{exp.expansionID}");
                signGO.transform.SetParent(parent.transform);
                signGO.transform.position = new Vector3(exp.worldSignPosition.x, exp.worldSignPosition.y, 0f);

                SpriteRenderer sr = signGO.AddComponent<SpriteRenderer>();
                if (signSprite != null) sr.sprite = signSprite;
                sr.sortingOrder = 5;

                BoxCollider2D col = signGO.AddComponent<BoxCollider2D>();
                col.size = new Vector2(3.5f, 3.0f);
                col.isTrigger = true;

                ExpansionSign sign = signGO.AddComponent<ExpansionSign>();
                sign.expansionData = exp;
                sign.signRenderer = sr;
            }
        }

        public static void SetupBootScene()
        {
            string scenePath = "Assets/_Projet/Scenes/00_Boot.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGO = new GameObject("Main Camera");
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.1f, 0.12f, 0.15f);

            GameObject bootGO = new GameObject("BootManager");
            bootGO.AddComponent<BootManager>();

            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[RestaurantSceneSetupEditor] 00_Boot scene created at {scenePath}!");
        }
        [MenuItem("Tools/Villa del Chef/Bake Modern Menu Scenes", false, 3)]
        public static void BakeModernMenuScenes()
        {
            SetupMainMenuScene();
            SetupPrologueScene();
            Debug.Log("[RestaurantSceneSetupEditor] MainMenu y Prologue horneadas con estilo cocina 9-slice!");
        }

        [MenuItem("Tools/Villa del Chef/Setup Main Menu Scene", false, 4)]
        public static void SetupMainMenuScene()
        {
            string scenePath = "Assets/_Projet/Scenes/01_MainMenu.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera
            GameObject camGO = new GameObject("Main Camera");
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.08f, 0.05f); // tono cálido acogedor
            camGO.AddComponent<AudioListener>();

            // 2. Event System
            GameObject eventSystemGO = new GameObject("EventSystem");
            eventSystemGO.AddComponent<EventSystem>();
            eventSystemGO.AddComponent<StandaloneInputModule>();

            // 3. Canvas_MainMenu (Scale With Screen Size 1920x1080 match 0.5)
            GameObject canvasGO = new GameObject("Canvas_MainMenu");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // 4. Background (Cover strategy con AspectRatioFitter)
            GameObject bgRootGO = new GameObject("Background");
            bgRootGO.transform.SetParent(canvasGO.transform, false);
            RectTransform bgRootRT = bgRootGO.AddComponent<RectTransform>();
            bgRootRT.anchorMin = Vector2.zero;
            bgRootRT.anchorMax = Vector2.one;
            bgRootRT.offsetMin = Vector2.zero;
            bgRootRT.offsetMax = Vector2.zero;

            GameObject villaBgGO = new GameObject("VillaBackground");
            villaBgGO.transform.SetParent(bgRootGO.transform, false);
            RectTransform villaBgRT = villaBgGO.AddComponent<RectTransform>();
            villaBgRT.anchorMin = Vector2.zero;
            villaBgRT.anchorMax = Vector2.one;
            villaBgRT.offsetMin = Vector2.zero;
            villaBgRT.offsetMax = Vector2.zero;

            Image villaBgImg = villaBgGO.AddComponent<Image>();
            Sprite officialBg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/MainMenu/villa_del_chef_main_menu_background.png");
            if (officialBg != null)
            {
                villaBgImg.sprite = officialBg;
                villaBgImg.color = Color.white;
            }
            villaBgImg.raycastTarget = false;

            AspectRatioFitter fitter = villaBgGO.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = 1672f / 941f;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;

            // 5. AmbientWorld
            GameObject ambientWorldGO = new GameObject("AmbientWorld");
            ambientWorldGO.transform.SetParent(canvasGO.transform, false);
            RectTransform ambientWorldRT = ambientWorldGO.AddComponent<RectTransform>();
            ambientWorldRT.anchorMin = Vector2.zero;
            ambientWorldRT.anchorMax = Vector2.one;
            ambientWorldRT.offsetMin = Vector2.zero;
            ambientWorldRT.offsetMax = Vector2.zero;
            ambientWorldGO.SetActive(true); // Living Main Menu: Personajes ambientales paseando por la plaza

            GameObject backCharGO = new GameObject("BackCharacters");
            backCharGO.transform.SetParent(ambientWorldGO.transform, false);
            backCharGO.AddComponent<RectTransform>();

            GameObject midCharGO = new GameObject("MidCharacters");
            midCharGO.transform.SetParent(ambientWorldGO.transform, false);
            midCharGO.AddComponent<RectTransform>();

            GameObject frontCharGO = new GameObject("FrontCharacters");
            frontCharGO.transform.SetParent(ambientWorldGO.transform, false);
            frontCharGO.AddComponent<RectTransform>();

            // 6. UI Root (Safe Area para no tapar controles en móviles)
            GameObject uiRootGO = new GameObject("UI");
            uiRootGO.transform.SetParent(canvasGO.transform, false);
            RectTransform uiRootRT = uiRootGO.AddComponent<RectTransform>();
            uiRootRT.anchorMin = Vector2.zero;
            uiRootRT.anchorMax = Vector2.one;
            uiRootRT.offsetMin = Vector2.zero;
            uiRootRT.offsetMax = Vector2.zero;
            uiRootGO.AddComponent<SafeAreaController>();

            // 7. StartPrompt (Toca para comenzar)
            GameObject startPromptGO = new GameObject("StartPrompt");
            startPromptGO.transform.SetParent(uiRootGO.transform, false);
            RectTransform spRT = startPromptGO.AddComponent<RectTransform>();
            spRT.anchorMin = Vector2.zero;
            spRT.anchorMax = Vector2.one;
            spRT.offsetMin = Vector2.zero;
            spRT.offsetMax = Vector2.zero;

            Button spBtn = startPromptGO.AddComponent<Button>();
            Image spClickImg = startPromptGO.AddComponent<Image>();
            spClickImg.color = new Color(0, 0, 0, 0); // invisible click target

            CanvasGroup spCG = startPromptGO.AddComponent<CanvasGroup>();

            GameObject spTextHolder = new GameObject("PromptTextContainer");
            spTextHolder.transform.SetParent(startPromptGO.transform, false);
            RectTransform spthRT = spTextHolder.AddComponent<RectTransform>();
            spthRT.anchorMin = new Vector2(0.5f, 0.5f);
            spthRT.anchorMax = new Vector2(0.5f, 0.5f);
            spthRT.anchoredPosition = new Vector2(0f, -380f);
            spthRT.sizeDelta = new Vector2(500f, 60f);

            Text spText = CreateTextElement(spTextHolder, "PromptText", "✦ TOCA PARA COMENZAR ✦", 28, Vector2.zero, new Vector2(480, 50), UIDesignTheme.ColorTextLight);
            spText.fontStyle = FontStyle.Bold;

            // 8. MainMenuPanel (Diseño moderno ambientado a cocina con 9-slice y madera/pergamino)
            Sprite panelKitchenSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_panel_kitchen_menu.png");
            Sprite panelParchmentSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_panel_parchment.png");
            Sprite btnPrimarySprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_primary.png");
            Sprite btnWoodSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_wood.png");
            Sprite btnSuccessSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_success.png");
            Sprite btnDangerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_danger.png");

            GameObject menuPanelGO = new GameObject("MainMenuPanel");
            menuPanelGO.transform.SetParent(uiRootGO.transform, false);
            RectTransform mpRT = menuPanelGO.AddComponent<RectTransform>();
            mpRT.anchorMin = new Vector2(0.5f, 0.5f);
            mpRT.anchorMax = new Vector2(0.5f, 0.5f);
            mpRT.sizeDelta = new Vector2(380f, 440f);
            mpRT.anchoredPosition = new Vector2(0f, -140f);

            Image mpFrameImg = menuPanelGO.AddComponent<Image>();
            if (panelKitchenSprite != null)
            {
                mpFrameImg.sprite = panelKitchenSprite;
                mpFrameImg.type = Image.Type.Sliced;
                mpFrameImg.color = Color.white;
            }
            else
            {
                mpFrameImg.color = UIDesignTheme.ColorWoodDark;
            }

            GameObject mpInnerGO = new GameObject("InnerParchment");
            mpInnerGO.transform.SetParent(menuPanelGO.transform, false);
            RectTransform mpiRT = mpInnerGO.AddComponent<RectTransform>();
            mpiRT.anchorMin = Vector2.zero;
            mpiRT.anchorMax = Vector2.one;
            mpiRT.offsetMin = Vector2.zero;
            mpiRT.offsetMax = Vector2.zero;

            Button continueBtn = CreateThemeButton(mpInnerGO, "ContinueBtn", "▶  CONTINUAR", new Vector2(0f, 130f), new Vector2(310f, 54f), UIDesignTheme.ColorSuccess, UIDesignTheme.ColorTextLight, btnSuccessSprite);
            Button playBtn = CreateThemeButton(mpInnerGO, "PlayBtn", "🍽️  NUEVA PARTIDA", new Vector2(0f, 65f), new Vector2(310f, 54f), UIDesignTheme.ColorAccentWarm, UIDesignTheme.ColorTextLight, btnPrimarySprite);
            Button optionsBtn = CreateThemeButton(mpInnerGO, "OptionsBtn", "⚙️  OPCIONES", new Vector2(0f, 0f), new Vector2(310f, 50f), UIDesignTheme.ColorWoodBase, UIDesignTheme.ColorTextLight, btnWoodSprite);
            Button creditsBtn = CreateThemeButton(mpInnerGO, "CreditsBtn", "📜  CRÉDITOS", new Vector2(0f, -60f), new Vector2(310f, 50f), UIDesignTheme.ColorWoodBase, UIDesignTheme.ColorTextLight, btnWoodSprite);
            Button quitBtn = CreateThemeButton(mpInnerGO, "QuitBtn", "🚪  SALIR", new Vector2(0f, -120f), new Vector2(310f, 48f), UIDesignTheme.ColorDanger, UIDesignTheme.ColorTextLight, btnDangerSprite);

            // 9. OptionsPanel (Con Sliders para Música, Efectos de Sonido y selectores de 30/60 FPS)
            GameObject optPanelGO = CreateModalPanel(uiRootGO, "OptionsPanel", new Vector2(660f, 540f), panelKitchenSprite);
            CreateTextElement(optPanelGO, "OptTitle", "OPCIONES", 34, new Vector2(0f, 215f), new Vector2(400f, 45f), UIDesignTheme.ColorTextDark);

            // Control de Música de Fondo
            CreateTextElement(optPanelGO, "MusicLabel", "🎵  Música de Fondo", 22, new Vector2(0f, 155f), new Vector2(450f, 30f), UIDesignTheme.ColorTextDark);
            Slider musicSlider = CreateThemeSlider(optPanelGO, "MusicSlider", new Vector2(0f, 115f), new Vector2(420f, 32f), 1.0f);

            // Control de Efectos de Sonido
            CreateTextElement(optPanelGO, "SFXLabel", "🔊  Efectos de Sonido", 22, new Vector2(0f, 60f), new Vector2(450f, 30f), UIDesignTheme.ColorTextDark);
            Slider sfxSlider = CreateThemeSlider(optPanelGO, "SFXSlider", new Vector2(0f, 20f), new Vector2(420f, 32f), 1.0f);

            // Control de Rendimiento / FPS
            CreateTextElement(optPanelGO, "FPSLabel", "⚡  Rendimiento (Cuadros por segundo)", 20, new Vector2(0f, -35f), new Vector2(450f, 28f), UIDesignTheme.ColorTextDark);
            Button fps30Btn = CreateThemeButton(optPanelGO, "FPS30Btn", "30 FPS", new Vector2(-85f, -80f), new Vector2(150f, 44f), UIDesignTheme.ColorWoodBase, UIDesignTheme.ColorTextLight, btnWoodSprite);
            Button fps60Btn = CreateThemeButton(optPanelGO, "FPS60Btn", "60 FPS", new Vector2(85f, -80f), new Vector2(150f, 44f), UIDesignTheme.ColorAccentWarm, UIDesignTheme.ColorTextLight, btnPrimarySprite);

            // Botón Volver
            Button closeOptBtn = CreateThemeButton(optPanelGO, "CloseOptBtn", "VOLVER", new Vector2(0f, -190f), new Vector2(220f, 52f), UIDesignTheme.ColorWoodBase, UIDesignTheme.ColorTextLight, btnWoodSprite);
            optPanelGO.SetActive(false);

            // 10. CreditsPanel
            GameObject credPanelGO = CreateModalPanel(uiRootGO, "CreditsPanel", new Vector2(660f, 500f), panelKitchenSprite);
            CreateTextElement(credPanelGO, "CredTitle", "CRÉDITOS", 34, new Vector2(0f, 185f), new Vector2(400f, 50f), UIDesignTheme.ColorTextDark);
            CreateTextElement(credPanelGO, "CredBody", "VILLA DEL CHEF\n\nDesarrollo, Diseño y Arte Pixel Art\nHecho por seba5010\n(o como me conocen en Instagram: @code_seba5010)\n\nHecho con pasión en Unity 6", 20, new Vector2(0f, 20f), new Vector2(560f, 220f), UIDesignTheme.ColorTextDark);
            Button closeCredBtn = CreateThemeButton(credPanelGO, "CloseCredBtn", "VOLVER", new Vector2(0f, -180f), new Vector2(220f, 52f), UIDesignTheme.ColorWoodBase, UIDesignTheme.ColorTextLight, btnWoodSprite);
            credPanelGO.SetActive(false);

            // 11. ConfirmNewGamePanel
            GameObject cnfPanelGO = CreateModalPanel(uiRootGO, "ConfirmNewGamePanel", new Vector2(640f, 320f), panelKitchenSprite);
            CreateTextElement(cnfPanelGO, "CnfText", "¿Comenzar una nueva partida?\nSe perderá el progreso guardado actual.", 22, new Vector2(0f, 40f), new Vector2(560f, 110f), UIDesignTheme.ColorTextDark);
            Button confirmNewGameBtn = CreateThemeButton(cnfPanelGO, "ConfirmBtn", "CONFIRMAR", new Vector2(130f, -80f), new Vector2(180f, 52f), UIDesignTheme.ColorDanger, UIDesignTheme.ColorTextLight, btnDangerSprite);
            Button cancelNewGameBtn = CreateThemeButton(cnfPanelGO, "CancelBtn", "CANCELAR", new Vector2(-130f, -80f), new Vector2(180f, 52f), UIDesignTheme.ColorWoodBase, UIDesignTheme.ColorTextLight, btnWoodSprite);
            cnfPanelGO.SetActive(false);

            // 12. TransitionOverlay
            GameObject transOverlayGO = new GameObject("TransitionOverlay");
            transOverlayGO.transform.SetParent(canvasGO.transform, false);
            RectTransform toRT = transOverlayGO.AddComponent<RectTransform>();
            toRT.anchorMin = Vector2.zero;
            toRT.anchorMax = Vector2.one;
            toRT.offsetMin = Vector2.zero;
            toRT.offsetMax = Vector2.zero;
            Image toImg = transOverlayGO.AddComponent<Image>();
            toImg.color = new Color(0.071f, 0.035f, 0.016f, 1f); // #120904
            toImg.raycastTarget = false;

            // 13. MainMenuSystems
            GameObject systemsGO = new GameObject("MainMenuSystems");
            MainMenuController menuController = systemsGO.AddComponent<MainMenuController>();
            MainMenuVisualController visualController = systemsGO.AddComponent<MainMenuVisualController>();
            AmbientCharacterSpawner spawner = systemsGO.AddComponent<AmbientCharacterSpawner>();

            // Cableado MainMenuController
            menuController.playButton = playBtn;
            menuController.continueButton = continueBtn;
            menuController.optionsButton = optionsBtn;
            menuController.creditsButton = creditsBtn;
            menuController.quitButton = quitBtn;
            menuController.confirmNewGamePanel = cnfPanelGO;
            menuController.confirmNewGameBtn = confirmNewGameBtn;
            menuController.cancelNewGameBtn = cancelNewGameBtn;
            menuController.optionsPanel = optPanelGO;
            menuController.musicVolumeSlider = musicSlider;
            menuController.sfxVolumeSlider = sfxSlider;
            menuController.fpsToggle30Button = fps30Btn;
            menuController.fpsToggle60Button = fps60Btn;
            menuController.closeOptionsButton = closeOptBtn;
            menuController.creditsPanel = credPanelGO;
            menuController.closeCreditsButton = closeCredBtn;
            menuController.visualController = visualController;

            // Cableado MainMenuVisualController
            visualController.villaBackgroundImage = villaBgImg;
            visualController.backgroundAspectFitter = fitter;
            visualController.startPromptRoot = startPromptGO;
            visualController.startPromptCanvasGroup = spCG;
            visualController.startPromptButton = spBtn;
            visualController.menuButtonsPanel = mpRT;
            visualController.transitionOverlay = toImg;

            // Cableado AmbientCharacterSpawner (Living Main Menu: Personajes ambientales paseando por la plaza)
            spawner.enabled = true;
            spawner.enableAmbientSpawning = true;
            spawner.ambientContainer = midCharGO.GetComponent<RectTransform>();
            spawner.initialAmbientCharacters = 4;
            spawner.maxAmbientCharacters = 6;
            spawner.spawnIntervalMin = 5.0f;
            spawner.spawnIntervalMax = 10.0f;

            // 14. Save & Audio Managers
            GameObject saveGO = new GameObject("SaveManager");
            saveGO.AddComponent<SaveManager>();

            GameObject audioGO = new GameObject("AudioManager");
            AudioManager audioMgr = audioGO.AddComponent<AudioManager>();
            audioMgr.musicSource = audioGO.AddComponent<AudioSource>();
            audioMgr.sfxSource = audioGO.AddComponent<AudioSource>();
            audioMgr.backgroundMusic = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav");
            audioMgr.buttonClickSFX = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/button_click.wav");

            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[RestaurantSceneSetupEditor] 01_MainMenu Living Menu scene created successfully at {scenePath}!");
        }

        private static Button CreateThemeButton(GameObject parent, string name, string label, Vector2 anchoredPos, Vector2 size, Color btnColor, Color textColor, Sprite btnSprite = null)
        {
            GameObject btnGO = new GameObject(name);
            btnGO.transform.SetParent(parent.transform, false);
            RectTransform rt = btnGO.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            Image img = btnGO.AddComponent<Image>();
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }
            else
            {
                img.color = btnColor;
            }

            Button btn = btnGO.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.85f, 0.85f, 0.85f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            btn.colors = cb;

            GameObject textGO = new GameObject("Text");
            textGO.transform.SetParent(btnGO.transform, false);
            RectTransform textRT = textGO.AddComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(4, 4);
            textRT.offsetMax = new Vector2(-4, -4);

            Text t = textGO.AddComponent<Text>();
            t.text = label;
            t.fontSize = 18;
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.alignment = TextAnchor.MiddleCenter;
            t.color = textColor;
            t.fontStyle = FontStyle.Bold;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = 20;

            Shadow shadow = textGO.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            return btn;
        }

        private static GameObject CreateModalPanel(GameObject parent, string name, Vector2 size, Sprite panelSprite = null)
        {
            GameObject modalGO = new GameObject(name);
            modalGO.transform.SetParent(parent.transform, false);
            RectTransform rt = modalGO.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size;
            rt.anchoredPosition = Vector2.zero;

            Image frameImg = modalGO.AddComponent<Image>();
            if (panelSprite != null)
            {
                frameImg.sprite = panelSprite;
                frameImg.type = Image.Type.Sliced;
                frameImg.color = Color.white;
            }
            else
            {
                frameImg.color = UIDesignTheme.ColorWoodDark;
            }

            return modalGO;
        }

        private static Slider CreateThemeSlider(GameObject parent, string name, Vector2 anchoredPos, Vector2 size, float initialValue = 1.0f)
        {
            Sprite troughSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Controls/ui_slider_trough.png");
            Sprite fillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Controls/ui_slider_fill.png");
            Sprite knobSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Controls/ui_slider_knob.png");

            GameObject sliderGO = new GameObject(name);
            sliderGO.transform.SetParent(parent.transform, false);
            RectTransform sliderRT = sliderGO.AddComponent<RectTransform>();
            sliderRT.sizeDelta = size;
            sliderRT.anchoredPosition = anchoredPos;

            // 1. Background (Rail)
            GameObject bgGO = new GameObject("Background");
            bgGO.transform.SetParent(sliderGO.transform, false);
            RectTransform bgRT = bgGO.AddComponent<RectTransform>();
            bgRT.anchorMin = new Vector2(0f, 0.25f);
            bgRT.anchorMax = new Vector2(1f, 0.75f);
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            Image bgImg = bgGO.AddComponent<Image>();
            if (troughSprite != null)
            {
                bgImg.sprite = troughSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = new Color(0.18f, 0.10f, 0.05f, 1f);
            }

            // 2. Fill Area
            GameObject fillAreaGO = new GameObject("Fill Area");
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform fillAreaRT = fillAreaGO.AddComponent<RectTransform>();
            fillAreaRT.anchorMin = new Vector2(0f, 0.25f);
            fillAreaRT.anchorMax = new Vector2(1f, 0.75f);
            fillAreaRT.offsetMin = new Vector2(5f, 0f);
            fillAreaRT.offsetMax = new Vector2(-5f, 0f);

            GameObject fillGO = new GameObject("Fill");
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            RectTransform fillRT = fillGO.AddComponent<RectTransform>();
            fillRT.sizeDelta = Vector2.zero;
            Image fillImg = fillGO.AddComponent<Image>();
            if (fillSprite != null)
            {
                fillImg.sprite = fillSprite;
                fillImg.type = Image.Type.Sliced;
                fillImg.color = Color.white;
            }
            else
            {
                fillImg.color = new Color(0.92f, 0.62f, 0.18f, 1f);
            }

            // 3. Handle Slide Area
            GameObject handleAreaGO = new GameObject("Handle Slide Area");
            handleAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform handleAreaRT = handleAreaGO.AddComponent<RectTransform>();
            handleAreaRT.anchorMin = Vector2.zero;
            handleAreaRT.anchorMax = Vector2.one;
            handleAreaRT.offsetMin = new Vector2(10f, 0f);
            handleAreaRT.offsetMax = new Vector2(-10f, 0f);

            GameObject handleGO = new GameObject("Handle");
            handleGO.transform.SetParent(handleAreaGO.transform, false);
            RectTransform handleRT = handleGO.AddComponent<RectTransform>();
            handleRT.sizeDelta = new Vector2(28f, 28f);
            Image handleImg = handleGO.AddComponent<Image>();
            if (knobSprite != null)
            {
                handleImg.sprite = knobSprite;
                handleImg.color = Color.white;
            }
            else
            {
                handleImg.color = new Color(0.95f, 0.82f, 0.55f, 1f);
            }

            // 4. Slider Component
            Slider slider = sliderGO.AddComponent<Slider>();
            slider.fillRect = fillRT;
            slider.handleRect = handleRT;
            slider.targetGraphic = handleImg;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.value = initialValue;
            slider.interactable = true;

            return slider;
        }

        private static void SetupWorldBackground()
        {
            Sprite panoBg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/esenario/esenario_panorama_seamless.png");
            Sprite leftBg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/esenario/esenario.png");
            Sprite rightBg = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/esenario/ecenario lado derecho.png");

            GameObject bgRoot = new GameObject("Scenery_Background");
            float bgScale = 2.4f;
            float bgY = 4.5f;

            if (panoBg != null)
            {
                GameObject panoGO = new GameObject("Scenery_Panorama_Seamless");
                panoGO.transform.SetParent(bgRoot.transform);
                panoGO.transform.localScale = new Vector3(bgScale, bgScale, 1f);
                SpriteRenderer sr = panoGO.AddComponent<SpriteRenderer>();
                sr.sprite = panoBg;
                sr.sortingOrder = -100;
                panoGO.transform.position = new Vector3(0f, bgY, 0f);
            }
            else if (leftBg != null || rightBg != null)
            {
                if (leftBg != null)
                {
                    GameObject leftGO = new GameObject("Scenery_Left");
                    leftGO.transform.SetParent(bgRoot.transform);
                    leftGO.transform.localScale = new Vector3(bgScale, bgScale, 1f);
                    SpriteRenderer sr = leftGO.AddComponent<SpriteRenderer>();
                    sr.sprite = leftBg;
                    sr.sortingOrder = -100;
                    float width = leftBg.bounds.size.x * bgScale;
                    leftGO.transform.position = new Vector3(-width * 0.5f, bgY, 0f);
                }

                if (rightBg != null)
                {
                    GameObject rightGO = new GameObject("Scenery_Right");
                    rightGO.transform.SetParent(bgRoot.transform);
                    rightGO.transform.localScale = new Vector3(bgScale, bgScale, 1f);
                    SpriteRenderer sr = rightGO.AddComponent<SpriteRenderer>();
                    sr.sprite = rightBg;
                    sr.sortingOrder = -100;
                    float width = rightBg.bounds.size.x * bgScale;
                    rightGO.transform.position = new Vector3(width * 0.5f, bgY, 0f);
                }
            }
        }


        private static (GameObject scrollRoot, RectTransform contentRT) CreateScrollView(
            GameObject parent, 
            string name, 
            Vector2 anchorMin, 
            Vector2 anchorMax, 
            bool isGrid, 
            Vector2 cellSize, 
            Vector2 spacing, 
            int constraintCount = 0)
        {
            // 1. ScrollRoot with ScrollRect
            GameObject scrollRoot = new GameObject(name);
            scrollRoot.transform.SetParent(parent.transform, false);
            RectTransform scrollRT = scrollRoot.AddComponent<RectTransform>();
            scrollRT.anchorMin = anchorMin;
            scrollRT.anchorMax = anchorMax;
            scrollRT.offsetMin = Vector2.zero;
            scrollRT.offsetMax = Vector2.zero;

            ScrollRect sr = scrollRoot.AddComponent<ScrollRect>();
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 35f;

            // 2. Viewport with RectMask2D and transparent raycast target
            GameObject viewportGO = new GameObject("Viewport");
            viewportGO.transform.SetParent(scrollRoot.transform, false);
            RectTransform vpRT = viewportGO.AddComponent<RectTransform>();
            vpRT.anchorMin = Vector2.zero;
            vpRT.anchorMax = Vector2.one;
            vpRT.offsetMin = Vector2.zero;
            vpRT.offsetMax = Vector2.zero;
            vpRT.pivot = new Vector2(0f, 1f);

            Image vpImg = viewportGO.AddComponent<Image>();
            vpImg.color = new Color(0, 0, 0, 0.001f);
            vpImg.raycastTarget = true;
            viewportGO.AddComponent<RectMask2D>();
            sr.viewport = vpRT;

            // 3. Content
            GameObject contentGO = new GameObject("Content");
            contentGO.transform.SetParent(viewportGO.transform, false);
            RectTransform contentRT = contentGO.AddComponent<RectTransform>();
            contentRT.anchorMin = new Vector2(0f, 1f);
            contentRT.anchorMax = new Vector2(1f, 1f);
            contentRT.pivot = new Vector2(0.5f, 1f);
            contentRT.anchoredPosition = Vector2.zero;
            contentRT.sizeDelta = new Vector2(0f, 0f);

            if (isGrid)
            {
                GridLayoutGroup glg = contentGO.AddComponent<GridLayoutGroup>();
                glg.cellSize = cellSize;
                glg.spacing = spacing;
                glg.childAlignment = TextAnchor.UpperCenter;
                if (constraintCount > 0)
                {
                    glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    glg.constraintCount = constraintCount;
                }
            }
            else
            {
                VerticalLayoutGroup vlg = contentGO.AddComponent<VerticalLayoutGroup>();
                vlg.spacing = spacing.y;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
            }

            ContentSizeFitter csf = contentGO.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            csf.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            sr.content = contentRT;

            return (scrollRoot, contentRT);
        }

        private static (Slider slider, Text xpText) CreateXPSlider(GameObject parent, Vector2 anchoredPos, Vector2 size)
        {
            GameObject sliderGO = new GameObject("XPSlider");
            sliderGO.transform.SetParent(parent.transform, false);
            RectTransform sRT = sliderGO.AddComponent<RectTransform>();
            sRT.anchorMin = new Vector2(0f, 0.5f);
            sRT.anchorMax = new Vector2(0f, 0.5f);
            sRT.pivot = new Vector2(0f, 0.5f);
            sRT.anchoredPosition = anchoredPos;
            sRT.sizeDelta = size;

            Slider slider = sliderGO.AddComponent<Slider>();
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            slider.minValue = 0;
            slider.maxValue = 100;
            slider.value = 0;

            // Background (Carved trough)
            GameObject bgGO = new GameObject("Background");
            bgGO.transform.SetParent(sliderGO.transform, false);
            RectTransform bgRT = bgGO.AddComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            Image bgImg = bgGO.AddComponent<Image>();
            Sprite xpBgSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_xp_bar_bg.png");
            if (xpBgSprite != null)
            {
                bgImg.sprite = xpBgSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = new Color(0.12f, 0.14f, 0.18f, 0.95f);
            }

            // Fill Area
            GameObject fillAreaGO = new GameObject("Fill Area");
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            RectTransform faRT = fillAreaGO.AddComponent<RectTransform>();
            faRT.anchorMin = new Vector2(0f, 0f);
            faRT.anchorMax = new Vector2(1f, 1f);
            faRT.offsetMin = new Vector2(4f, 3f);
            faRT.offsetMax = new Vector2(-4f, -3f);

            // Fill (Glowing sapphire/cyan gradient)
            GameObject fillGO = new GameObject("Fill");
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            RectTransform fRT = fillGO.AddComponent<RectTransform>();
            fRT.sizeDelta = Vector2.zero;
            Image fillImg = fillGO.AddComponent<Image>();
            Sprite xpFillSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/ui_xp_bar_fill.png");
            if (xpFillSprite != null)
            {
                fillImg.sprite = xpFillSprite;
                fillImg.type = Image.Type.Sliced;
                fillImg.color = Color.white;
            }
            else
            {
                fillImg.color = new Color(0.0f, 0.65f, 0.95f, 1f);
            }
            slider.fillRect = fRT;

            // XP Text centered over bar
            GameObject textGO = new GameObject("XPText");
            textGO.transform.SetParent(sliderGO.transform, false);
            RectTransform tRT = textGO.AddComponent<RectTransform>();
            tRT.anchorMin = Vector2.zero;
            tRT.anchorMax = Vector2.one;
            tRT.offsetMin = Vector2.zero;
            tRT.offsetMax = Vector2.zero;
            Text xpTxt = textGO.AddComponent<Text>();
            xpTxt.text = "0 / 100 XP";
            xpTxt.font = UIFontHelper.GetCozyFont();
            xpTxt.fontSize = 13;
            xpTxt.fontStyle = FontStyle.Normal;
            xpTxt.alignment = TextAnchor.MiddleCenter;
            xpTxt.color = Color.white;
            xpTxt.raycastTarget = false;

            Shadow shadow = textGO.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.90f);
            shadow.effectDistance = new Vector2(1.2f, -1.2f);
            shadow.useGraphicAlpha = true;

            return (slider, xpTxt);
        }

        private static (GameObject container, Text labelText) CreatePillBadge(GameObject parent, string name, Sprite iconSprite, string initialText, Vector2 pos, Vector2 size, Color textColor, Sprite pillSprite)
        {
            GameObject pillGO = new GameObject(name);
            pillGO.transform.SetParent(parent.transform, false);
            RectTransform pillRT = pillGO.AddComponent<RectTransform>();
            pillRT.anchorMin = new Vector2(0f, 0.5f);
            pillRT.anchorMax = new Vector2(0f, 0.5f);
            pillRT.pivot = new Vector2(0f, 0.5f);
            pillRT.anchoredPosition = pos;
            pillRT.sizeDelta = size;

            Image pillImg = pillGO.AddComponent<Image>();
            if (pillSprite != null)
            {
                pillImg.sprite = pillSprite;
                pillImg.type = Image.Type.Sliced;
                pillImg.color = Color.white;
            }
            else
            {
                pillImg.color = new Color(0.18f, 0.11f, 0.07f, 0.95f);
            }

            // Dedicated 3D Icon on Left
            if (iconSprite != null)
            {
                GameObject iconGO = new GameObject("Icon");
                iconGO.transform.SetParent(pillGO.transform, false);
                RectTransform iconRT = iconGO.AddComponent<RectTransform>();
                iconRT.anchorMin = new Vector2(0f, 0.5f);
                iconRT.anchorMax = new Vector2(0f, 0.5f);
                iconRT.pivot = new Vector2(0f, 0.5f);
                iconRT.anchoredPosition = new Vector2(8f, 0f);
                float iconSize = size.y - 12f;
                iconRT.sizeDelta = new Vector2(iconSize, iconSize);
                Image iconImg = iconGO.AddComponent<Image>();
                iconImg.sprite = iconSprite;
                iconImg.raycastTarget = false;
            }

            // Label Text on Right
            GameObject textGO = new GameObject("Text");
            textGO.transform.SetParent(pillGO.transform, false);
            RectTransform textRT = textGO.AddComponent<RectTransform>();
            float textOffsetLeft = (iconSprite != null) ? (size.y + 2f) : 10f;
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(textOffsetLeft, 0f);
            textRT.offsetMax = new Vector2(-12f, 0f);

            Text label = textGO.AddComponent<Text>();
            label.text = initialText;
            label.font = UIFontHelper.GetCozyFont();
            label.fontSize = 19;
            label.fontStyle = FontStyle.Normal;
            label.alignment = TextAnchor.MiddleCenter;
            label.color = textColor;
            label.raycastTarget = false;

            Shadow shadow = textGO.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.10f, 0.05f, 0.02f, 0.95f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.useGraphicAlpha = true;

            return (pillGO, label);
        }

        private static Text CreateTextElement(GameObject parent, string name, string initialText, int fontSize, Vector2 anchoredPos, Vector2 size, Color? color = null, Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
        {
            GameObject textGO = new GameObject(name);
            textGO.transform.SetParent(parent.transform, false);
            RectTransform rt = textGO.AddComponent<RectTransform>();
            if (anchorMin.HasValue) rt.anchorMin = anchorMin.Value;
            if (anchorMax.HasValue) rt.anchorMax = anchorMax.Value;
            if (pivot.HasValue) rt.pivot = pivot.Value;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            Text t = textGO.AddComponent<Text>();
            t.text = initialText;
            t.fontSize = fontSize;
            t.font = UIFontHelper.GetCozyFont();
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color.HasValue ? color.Value : Color.white;
            t.raycastTarget = false;

            Shadow shadow = textGO.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.useGraphicAlpha = true;

            return t;
        }

        private static Button CreateButton(GameObject parent, string name, string label, Vector2 anchoredPos, Vector2 size, Color? btnColor = null, Sprite btnSprite = null, Vector2? anchorMin = null, Vector2? anchorMax = null, Vector2? pivot = null)
        {
            GameObject btnGO = new GameObject(name);
            btnGO.transform.SetParent(parent.transform, false);
            RectTransform rt = btnGO.AddComponent<RectTransform>();
            if (anchorMin.HasValue) rt.anchorMin = anchorMin.Value;
            if (anchorMax.HasValue) rt.anchorMax = anchorMax.Value;
            if (pivot.HasValue) rt.pivot = pivot.Value;
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            Image img = btnGO.AddComponent<Image>();
            if (btnSprite == null)
            {
                btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_action_sidebar.png")
                         ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_primary.png");
            }

            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
                img.color = btnColor.HasValue ? btnColor.Value : Color.white;
            }
            else
            {
                img.color = btnColor.HasValue ? btnColor.Value : new Color(0.24f, 0.50f, 0.85f, 0.95f);
            }

            Button btn = btnGO.AddComponent<Button>();
            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
            cb.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
            cb.selectedColor = Color.white;
            cb.disabledColor = new Color(0.6f, 0.6f, 0.6f, 0.5f);
            btn.colors = cb;

            GameObject textGO = new GameObject("Text");
            textGO.transform.SetParent(btnGO.transform, false);
            RectTransform textRT = textGO.AddComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(4, 4);
            textRT.offsetMax = new Vector2(-4, -4);

            Text t = textGO.AddComponent<Text>();
            t.text = label;
            t.fontSize = 18;
            t.font = UIFontHelper.GetCozyFont();
            t.alignment = TextAnchor.MiddleCenter;
            t.color = Color.white;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 11;
            t.resizeTextMaxSize = 22;
            t.fontStyle = FontStyle.Normal;
            t.raycastTarget = false;

            Shadow shadow = textGO.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.90f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            shadow.useGraphicAlpha = true;

            return btn;
        }

        private static Button CreateCloseButton(GameObject parentModal, string name = "CloseBtn")
        {
            Sprite dangerSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_danger_9slice.png")
                               ?? AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_danger.png");

            return CreateButton(
                parentModal,
                name,
                "X",
                new Vector2(-14f, -14f),
                new Vector2(46f, 46f),
                new Color(0.92f, 0.25f, 0.25f, 1f),
                dangerSprite,
                anchorMin: new Vector2(1f, 1f),
                anchorMax: new Vector2(1f, 1f),
                pivot: new Vector2(1f, 1f)
            );
        }

        public static void SetupPrologueScene()
        {
            string scenePath = "Assets/_Projet/Scenes/03_Prologue.unity";
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Camera
            GameObject camGO = new GameObject("Main Camera");
            Camera cam = camGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.12f, 0.14f, 0.18f);
            camGO.AddComponent<AudioListener>();

            // 2. Background Scenery
            SetupWorldBackground();

            // 3. Event System
            GameObject eventSystemGO = new GameObject("EventSystem");
            eventSystemGO.AddComponent<EventSystem>();
            eventSystemGO.AddComponent<StandaloneInputModule>();

            // 4. Canvas
            GameObject canvasGO = new GameObject("Canvas");
            Canvas canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGO.AddComponent<GraphicRaycaster>();

            // 5. SafeArea Container
            GameObject safeAreaGO = new GameObject("SafeAreaContainer");
            safeAreaGO.transform.SetParent(canvasGO.transform, false);
            RectTransform safeAreaRT = safeAreaGO.AddComponent<RectTransform>();
            safeAreaRT.anchorMin = Vector2.zero;
            safeAreaRT.anchorMax = Vector2.one;
            safeAreaRT.offsetMin = Vector2.zero;
            safeAreaRT.offsetMax = Vector2.zero;
            safeAreaGO.AddComponent<SafeAreaFitter>();

            var prologue = safeAreaGO.AddComponent<PrologueController>();

            // Background Shade (Overlay ambiental translúcido cálido - no bloquea raycasts ni oculta el fondo)
            GameObject bgShadeGO = new GameObject("BackgroundShade");
            bgShadeGO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform bgRT = bgShadeGO.AddComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            Image bgImg = bgShadeGO.AddComponent<Image>();
            bgImg.color = new Color(0.12f, 0.08f, 0.04f, 0.40f);
            bgImg.raycastTarget = false;

            // Managers de soporte en caso de ejecutar directamente la escena
            GameObject prologueManagersGO = new GameObject("PrologueManagers");
            prologueManagersGO.AddComponent<SaveManager>();
            prologueManagersGO.AddComponent<AudioManager>();

            Sprite panelKitchenSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_panel_kitchen_menu.png");
            Sprite panelParchmentSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_panel_parchment.png");
            Sprite btnPrimarySprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_primary.png");
            Sprite btnWoodSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_wood.png");
            Sprite btnSuccessSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_btn_kitchen_success.png");

            // ==========================================
            // PANEL 1: NOMBRE
            // ==========================================
            GameObject p1GO = new GameObject("Step1_NameInputPanel");
            p1GO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform p1RT = p1GO.AddComponent<RectTransform>();
            p1RT.anchorMin = new Vector2(0.5f, 0.5f);
            p1RT.anchorMax = new Vector2(0.5f, 0.5f);
            p1RT.sizeDelta = new Vector2(760, 480);
            p1RT.anchoredPosition = Vector2.zero;
            Image p1Bg = p1GO.AddComponent<Image>();
            if (panelKitchenSprite != null)
            {
                p1Bg.sprite = panelKitchenSprite;
                p1Bg.type = Image.Type.Sliced;
                p1Bg.color = Color.white;
            }
            else
            {
                p1Bg.color = new Color(0.14f, 0.16f, 0.22f, 0.98f);
            }

            CreateTextElement(p1GO, "Title", "¡BIENVENIDO A VILLA DEL CHEF!", 34, new Vector2(0, 160), new Vector2(700, 50), new Color(0.40f, 0.22f, 0.08f));
            CreateTextElement(p1GO, "Prompt", "Hola... ¿cómo te llamas, nuevo Chef?", 24, new Vector2(0, 80), new Vector2(650, 40), new Color(0.28f, 0.16f, 0.08f));
            prologue.nameInputField = CreateInputField(p1GO, "InputField", "Ingresa tu nombre...", new Vector2(0, 0), new Vector2(420, 60), panelParchmentSprite);
            prologue.submitNameBtn = CreateButton(p1GO, "SubmitBtn", "CONTINUAR ▶", new Vector2(0, -90), new Vector2(260, 60), null, btnSuccessSprite);
            prologue.nameErrorText = CreateTextElement(p1GO, "ErrorText", "", 18, new Vector2(0, -170), new Vector2(600, 30), new Color(0.85f, 0.2f, 0.2f));
            prologue.nameInputPanel = p1GO;

            // ==========================================
            // PANEL 2: SELECTOR DE PERSONAJE (Preview rnormal)
            // ==========================================
            GameObject p2GO = new GameObject("Step2_CharacterSelectPanel");
            p2GO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform p2RT = p2GO.AddComponent<RectTransform>();
            p2RT.anchorMin = new Vector2(0.5f, 0.5f);
            p2RT.anchorMax = new Vector2(0.5f, 0.5f);
            p2RT.sizeDelta = new Vector2(900, 640);
            p2RT.anchoredPosition = Vector2.zero;
            Image p2Bg = p2GO.AddComponent<Image>();
            if (panelKitchenSprite != null)
            {
                p2Bg.sprite = panelKitchenSprite;
                p2Bg.type = Image.Type.Sliced;
                p2Bg.color = Color.white;
            }
            else
            {
                p2Bg.color = new Color(0.14f, 0.16f, 0.22f, 0.98f);
            }

            CreateTextElement(p2GO, "Title", "ELIGE A TU PROTAGONISTA", 34, new Vector2(0, 250), new Vector2(800, 50), new Color(0.40f, 0.22f, 0.08f));
            CreateTextElement(p2GO, "Subtitle", "Ropa casual — Este aspecto te identificará como habitante de la villa", 18, new Vector2(0, 205), new Vector2(800, 30), new Color(0.45f, 0.30f, 0.18f));

            // Preview Box
            GameObject prevBoxGO = new GameObject("PreviewBox");
            prevBoxGO.transform.SetParent(p2GO.transform, false);
            RectTransform pbRT = prevBoxGO.AddComponent<RectTransform>();
            pbRT.sizeDelta = new Vector2(280, 360);
            pbRT.anchoredPosition = new Vector2(0, 20);
            Image pbBg = prevBoxGO.AddComponent<Image>();
            if (panelParchmentSprite != null)
            {
                pbBg.sprite = panelParchmentSprite;
                pbBg.type = Image.Type.Sliced;
                pbBg.color = Color.white;
            }
            else
            {
                pbBg.color = new Color(0.08f, 0.1f, 0.14f, 0.7f);
            }

            GameObject prevImgGO = new GameObject("CharacterImage");
            prevImgGO.transform.SetParent(prevBoxGO.transform, false);
            RectTransform piRT = prevImgGO.AddComponent<RectTransform>();
            piRT.sizeDelta = new Vector2(260, 340);
            piRT.anchoredPosition = Vector2.zero;
            prologue.characterPreviewImage = prevImgGO.AddComponent<Image>();
            prologue.characterPreviewImage.preserveAspect = true;

            // Nav Buttons
            prologue.prevCharacterBtn = CreateButton(p2GO, "PrevBtn", "◀", new Vector2(-220, 20), new Vector2(70, 70), null, btnWoodSprite);
            prologue.nextCharacterBtn = CreateButton(p2GO, "NextBtn", "▶", new Vector2(220, 20), new Vector2(70, 70), null, btnWoodSprite);

            prologue.characterNameText = CreateTextElement(p2GO, "CharName", "Nombre de Personaje", 28, new Vector2(0, -185), new Vector2(500, 40), new Color(0.32f, 0.18f, 0.08f));
            prologue.characterLoreText = CreateTextElement(p2GO, "CharLore", "Descripción", 16, new Vector2(0, -225), new Vector2(700, 40), new Color(0.48f, 0.32f, 0.18f));
            prologue.selectCharacterBtn = CreateButton(p2GO, "SelectBtn", "ELEGIR ESTE CHEF ▶", new Vector2(0, -275), new Vector2(300, 55), null, btnPrimarySprite);
            prologue.characterSelectPanel = p2GO;
            p2GO.SetActive(false);

            // ==========================================
            // PANEL 3: CONFIRMACIÓN PERMANENTE
            // ==========================================
            GameObject p3GO = new GameObject("Step3_ConfirmPanel");
            p3GO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform p3RT = p3GO.AddComponent<RectTransform>();
            p3RT.anchorMin = new Vector2(0.5f, 0.5f);
            p3RT.anchorMax = new Vector2(0.5f, 0.5f);
            p3RT.sizeDelta = new Vector2(720, 420);
            p3RT.anchoredPosition = Vector2.zero;
            Image p3Bg = p3GO.AddComponent<Image>();
            if (panelKitchenSprite != null)
            {
                p3Bg.sprite = panelKitchenSprite;
                p3Bg.type = Image.Type.Sliced;
                p3Bg.color = Color.white;
            }
            else
            {
                p3Bg.color = new Color(0.12f, 0.14f, 0.20f, 0.99f);
            }

            CreateTextElement(p3GO, "Title", "CONFIRMAR PROTAGONISTA", 32, new Vector2(0, 140), new Vector2(650, 45), new Color(0.40f, 0.22f, 0.08f));
            prologue.confirmPromptText = CreateTextElement(p3GO, "Prompt", "¿Estás seguro?\n\nEste será el protagonista de tu historia.\nNo podrás cambiarlo durante esta partida.", 22, new Vector2(0, 20), new Vector2(620, 160), new Color(0.32f, 0.18f, 0.08f));
            prologue.confirmCharacterBtn = CreateButton(p3GO, "ConfirmBtn", "CONFIRMAR", new Vector2(150, -130), new Vector2(220, 60), null, btnSuccessSprite);
            prologue.backToSelectionBtn = CreateButton(p3GO, "BackBtn", "VOLVER", new Vector2(-150, -130), new Vector2(220, 60), null, btnWoodSprite);
            prologue.confirmCharacterPanel = p3GO;
            p3GO.SetActive(false);

            // ==========================================
            // PANEL 4: ELECCIÓN DE UNIFORME
            // ==========================================
            GameObject p4GO = new GameObject("Step4_OutfitPanel");
            p4GO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform p4RT = p4GO.AddComponent<RectTransform>();
            p4RT.anchorMin = new Vector2(0.5f, 0.5f);
            p4RT.anchorMax = new Vector2(0.5f, 0.5f);
            p4RT.sizeDelta = new Vector2(980, 680);
            p4RT.anchoredPosition = Vector2.zero;
            Image p4Bg = p4GO.AddComponent<Image>();
            if (panelKitchenSprite != null)
            {
                p4Bg.sprite = panelKitchenSprite;
                p4Bg.type = Image.Type.Sliced;
                p4Bg.color = Color.white;
            }
            else
            {
                p4Bg.color = new Color(0.14f, 0.16f, 0.22f, 0.98f);
            }

            CreateTextElement(p4GO, "Title", "¿QUÉ UNIFORME DE CHEF QUIERES USAR?", 34, new Vector2(0, 270), new Vector2(900, 50), new Color(0.40f, 0.22f, 0.08f));
            CreateTextElement(p4GO, "Subtitle", "Elige tu vestimenta para trabajar dentro de la cocina del restaurante", 18, new Vector2(0, 225), new Vector2(850, 30), new Color(0.45f, 0.30f, 0.18f));

            // Card 1: Chef Negro
            GameObject cardBlackGO = new GameObject("Card_ChefBlack");
            cardBlackGO.transform.SetParent(p4GO.transform, false);
            RectTransform cbRT = cardBlackGO.AddComponent<RectTransform>();
            cbRT.sizeDelta = new Vector2(360, 460);
            cbRT.anchoredPosition = new Vector2(-220, -20);
            Image cbBg = cardBlackGO.AddComponent<Image>();
            if (panelParchmentSprite != null)
            {
                cbBg.sprite = panelParchmentSprite;
                cbBg.type = Image.Type.Sliced;
                cbBg.color = Color.white;
            }
            else
            {
                cbBg.color = new Color(0.18f, 0.2f, 0.26f, 0.95f);
            }

            CreateTextElement(cardBlackGO, "Title", "UNIFORME NEGRO", 24, new Vector2(0, 185), new Vector2(320, 35), new Color(0.28f, 0.16f, 0.08f));
            GameObject bImgGO = new GameObject("BlackImg");
            bImgGO.transform.SetParent(cardBlackGO.transform, false);
            RectTransform biRT = bImgGO.AddComponent<RectTransform>();
            biRT.sizeDelta = new Vector2(240, 300);
            biRT.anchoredPosition = new Vector2(0, 10);
            prologue.blackUniformPreviewImage = bImgGO.AddComponent<Image>();
            prologue.blackUniformPreviewImage.preserveAspect = true;
            prologue.chooseBlackOutfitBtn = CreateButton(cardBlackGO, "ChooseBlackBtn", "ELEGIR CHEF NEGRO", new Vector2(0, -180), new Vector2(280, 50), null, btnWoodSprite);

            // Card 2: Chef Blanco
            GameObject cardWhiteGO = new GameObject("Card_ChefWhite");
            cardWhiteGO.transform.SetParent(p4GO.transform, false);
            RectTransform cwRT = cardWhiteGO.AddComponent<RectTransform>();
            cwRT.sizeDelta = new Vector2(360, 460);
            cwRT.anchoredPosition = new Vector2(220, -20);
            Image cwBg = cardWhiteGO.AddComponent<Image>();
            if (panelParchmentSprite != null)
            {
                cwBg.sprite = panelParchmentSprite;
                cwBg.type = Image.Type.Sliced;
                cwBg.color = Color.white;
            }
            else
            {
                cwBg.color = new Color(0.24f, 0.27f, 0.35f, 0.95f);
            }

            CreateTextElement(cardWhiteGO, "Title", "UNIFORME BLANCO", 24, new Vector2(0, 185), new Vector2(320, 35), new Color(0.28f, 0.16f, 0.08f));
            GameObject wImgGO = new GameObject("WhiteImg");
            wImgGO.transform.SetParent(cardWhiteGO.transform, false);
            RectTransform wiRT = wImgGO.AddComponent<RectTransform>();
            wiRT.sizeDelta = new Vector2(240, 300);
            wiRT.anchoredPosition = new Vector2(0, 10);
            prologue.whiteUniformPreviewImage = wImgGO.AddComponent<Image>();
            prologue.whiteUniformPreviewImage.preserveAspect = true;
            prologue.chooseWhiteOutfitBtn = CreateButton(cardWhiteGO, "ChooseWhiteBtn", "ELEGIR CHEF BLANCO", new Vector2(0, -180), new Vector2(280, 50), null, btnPrimarySprite);

            prologue.outfitSelectPanel = p4GO;
            p4GO.SetActive(false);

            // ==========================================
            // PANEL 5: BIENVENIDA Y APERTURA
            // ==========================================
            GameObject p5GO = new GameObject("Step5_WelcomeStoryPanel");
            p5GO.transform.SetParent(safeAreaGO.transform, false);
            RectTransform p5RT = p5GO.AddComponent<RectTransform>();
            p5RT.anchorMin = new Vector2(0.5f, 0.5f);
            p5RT.anchorMax = new Vector2(0.5f, 0.5f);
            p5RT.sizeDelta = new Vector2(800, 500);
            p5RT.anchoredPosition = Vector2.zero;
            Image p5Bg = p5GO.AddComponent<Image>();
            if (panelKitchenSprite != null)
            {
                p5Bg.sprite = panelKitchenSprite;
                p5Bg.type = Image.Type.Sliced;
                p5Bg.color = Color.white;
            }
            else
            {
                p5Bg.color = new Color(0.12f, 0.14f, 0.20f, 0.99f);
            }

            CreateTextElement(p5GO, "Title", "¡LAS PUERTAS SE ABREN!", 36, new Vector2(0, 170), new Vector2(750, 50), new Color(0.40f, 0.22f, 0.08f));
            prologue.welcomeStoryText = CreateTextElement(p5GO, "Story", "¡Bienvenido a Villa del Chef!\n\nLas mesas están puestas, la huerta tiene sus primeros brotes y los clientes comenzarán a llegar pronto.\n\nPrepara tus fogones para deleitar al valle.", 22, new Vector2(0, 30), new Vector2(700, 180), new Color(0.32f, 0.18f, 0.08f));
            prologue.enterRestaurantBtn = CreateButton(p5GO, "EnterBtn", "ENTRAR AL RESTAURANTE 🍽️", new Vector2(0, -160), new Vector2(360, 65), null, btnPrimarySprite);
            prologue.welcomeStoryPanel = p5GO;
            p5GO.SetActive(false);

            EditorSceneManager.SaveScene(scene, scenePath);
            Debug.Log($"[RestaurantSceneSetupEditor] 03_Prologue scene successfully created at {scenePath}!");
        }

        private static InputField CreateInputField(GameObject parent, string name, string placeholderText, Vector2 anchoredPos, Vector2 size, Sprite bgSprite = null)
        {
            GameObject inputGO = new GameObject(name);
            inputGO.transform.SetParent(parent.transform, false);
            RectTransform rt = inputGO.AddComponent<RectTransform>();
            rt.sizeDelta = size;
            rt.anchoredPosition = anchoredPos;

            Image bg = inputGO.AddComponent<Image>();
            if (bgSprite != null)
            {
                bg.sprite = bgSprite;
                bg.type = Image.Type.Sliced;
                bg.color = Color.white;
            }
            else
            {
                bg.color = new Color(0.18f, 0.22f, 0.30f);
            }
            bg.raycastTarget = true;

            InputField inputField = inputGO.AddComponent<InputField>();
            inputField.targetGraphic = bg;

            GameObject textGO = new GameObject("Text");
            textGO.transform.SetParent(inputGO.transform, false);
            RectTransform textRT = textGO.AddComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(15, 8);
            textRT.offsetMax = new Vector2(-15, -8);

            Text text = textGO.AddComponent<Text>();
            text.fontSize = 22;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.color = bgSprite != null ? new Color(0.20f, 0.10f, 0.05f) : Color.white;
            text.alignment = TextAnchor.MiddleLeft;
            text.raycastTarget = false; // CRÍTICO: No debe bloquear raycasts al InputField

            GameObject phGO = new GameObject("Placeholder");
            phGO.transform.SetParent(inputGO.transform, false);
            RectTransform phRT = phGO.AddComponent<RectTransform>();
            phRT.anchorMin = Vector2.zero;
            phRT.anchorMax = Vector2.one;
            phRT.offsetMin = new Vector2(15, 8);
            phRT.offsetMax = new Vector2(-15, -8);

            Text placeholder = phGO.AddComponent<Text>();
            placeholder.text = placeholderText;
            placeholder.fontSize = 20;
            placeholder.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            placeholder.fontStyle = FontStyle.Italic;
            placeholder.color = bgSprite != null ? new Color(0.55f, 0.45f, 0.35f, 0.85f) : new Color(0.65f, 0.70f, 0.80f, 0.8f);
            placeholder.alignment = TextAnchor.MiddleLeft;
            placeholder.raycastTarget = false; // CRÍTICO: No debe bloquear raycasts al InputField

            inputField.textComponent = text;
            inputField.placeholder = placeholder;
            inputField.interactable = true;
            inputField.customCaretColor = true;
            inputField.caretColor = new Color(0.20f, 0.10f, 0.05f, 1f);
            inputField.selectionColor = new Color(0.85f, 0.65f, 0.30f, 0.5f);

            return inputField;
        }
    }
}
#endif
