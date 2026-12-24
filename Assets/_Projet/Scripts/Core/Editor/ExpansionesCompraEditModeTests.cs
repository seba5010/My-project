#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.Utilities;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_EXPANSIONES")]
    public sealed class ExpansionesCompraEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            protected override bool IsLoadingSession => false;
            public string Snapshot { get; private set; }
            public int ExpansionSaveRequests { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override void RequestSaveSoon(string motivo)
            {
                if (motivo == "compra_expansion") ExpansionSaveRequests++;
                base.RequestSaveSoon(motivo);
            }

            public override bool SaveGame()
            {
                if (ExpansionManager.Instance != null)
                {
                    ExpansionManager.Instance.PopulateSaveData(CurrentSave);
                }
                Snapshot = JsonUtility.ToJson(CurrentSave);
                return true;
            }
        }

        private readonly struct ExpansionCase
        {
            public readonly string Id;
            public readonly int ExpectedPrice;
            public readonly Rect RoomBounds;
            public readonly Vector3 DoorWorldCenter;
            public readonly Vector2 DoorSize;
            public readonly Vector2Int PathFrom;
            public readonly Vector2Int PathTo;

            public ExpansionCase(
                string id,
                int expectedPrice,
                Rect roomBounds,
                Vector3 doorWorldCenter,
                Vector2 doorSize,
                Vector2Int pathFrom,
                Vector2Int pathTo)
            {
                Id = id;
                ExpectedPrice = expectedPrice;
                RoomBounds = roomBounds;
                DoorWorldCenter = doorWorldCenter;
                DoorSize = doorSize;
                PathFrom = pathFrom;
                PathTo = pathTo;
            }
        }

        private static readonly ExpansionCase[] FourExpansions =
        {
            new ExpansionCase(
                "exp_crafting",
                220300,
                new Rect(9f, -2f, 6.5f, 6.5f),
                new Vector3(8.5f, 1.25f, 0f),
                new Vector2(1.8f, 2.4f),
                new Vector2Int(22, 12),
                new Vector2Int(26, 12)),
            new ExpansionCase(
                "exp_crops",
                300000,
                new Rect(-16f, -5.5f, 7f, 10f),
                new Vector3(-8.5f, -0.5f, 0f),
                new Vector2(1.8f, 2.4f),
                new Vector2Int(10, 11),
                new Vector2Int(6, 11)),
            new ExpansionCase(
                "exp_terrace",
                359100,
                new Rect(-9f, 6f, 7f, 5.5f),
                new Vector3(-5.5f, 5f, 0f),
                new Vector2(2.4f, 2.8f),
                new Vector2Int(10, 14),
                new Vector2Int(10, 20)),
            new ExpansionCase(
                "exp_market",
                551600,
                new Rect(9f, -11.5f, 6.5f, 9f),
                new Vector3(8.5f, -7f, 0f),
                new Vector2(1.8f, 2.4f),
                new Vector2Int(22, 5),
                new Vector2Int(26, 5))
        };

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        private SaveManager previousSaveManager;
        private EconomyManager previousEconomyManager;
        private ProgressionManager previousProgressionManager;
        private RecipeMasteryManager previousMasteryManager;
        private ExpansionManager previousExpansionManager;
        private CameraController2D previousCameraController;
        private GridManager previousGridManager;

        private GameObject saveGO;
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            ChileEconomyPrices.ApplyToLoadedResources();

            previousSaveManager = SaveManager.ExistingInstance;
            previousEconomyManager = GetStaticField<EconomyManager>(typeof(EconomyManager), "_instance");
            previousProgressionManager = ProgressionManager.Instance;
            previousMasteryManager = GetStaticField<RecipeMasteryManager>(typeof(RecipeMasteryManager), "_instance");
            previousExpansionManager = ExpansionManager.Instance;
            previousCameraController = CameraController2D.Instance;
            previousGridManager = GridManager.Instance;

            ClearSingleton<SaveManager>("_instance");
            ClearSingleton<EconomyManager>("_instance");
            ClearSingleton<ProgressionManager>("Instance");
            ClearSingleton<RecipeMasteryManager>("_instance");
            ClearSingleton<ExpansionManager>("Instance");
            ClearSingleton<CameraController2D>("Instance");
            ClearSingleton<GridManager>("Instance");

            saveGO = new GameObject("ExpansionesCompra_Save");
            mockSave = saveGO.AddComponent<MockSaveManager>();
            mockSave.CurrentSave.NormalizeCollections();
            mockSave.CurrentSave.hasStartedGame = true;
            SetStaticMember(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();

                if (saveGO != null)
                {
                    UnityEngine.Object.DestroyImmediate(saveGO);
                    saveGO = null;
                }
                mockSave = null;
            }
            finally
            {
                SetStaticMember(typeof(GridManager), "Instance", previousGridManager);
                SetStaticMember(typeof(CameraController2D), "Instance", previousCameraController);
                SetStaticMember(typeof(ExpansionManager), "Instance", previousExpansionManager);
                SetStaticMember(typeof(RecipeMasteryManager), "_instance", previousMasteryManager);
                SetStaticMember(typeof(ProgressionManager), "Instance", previousProgressionManager);
                SetStaticMember(typeof(EconomyManager), "_instance", previousEconomyManager);
                SetStaticMember(typeof(SaveManager), "_instance", previousSaveManager);

                previousGridManager = null;
                previousCameraController = null;
                previousExpansionManager = null;
                previousMasteryManager = null;
                previousProgressionManager = null;
                previousEconomyManager = null;
                previousSaveManager = null;
            }
        }

        [Test]
        public void CuatroExpansiones_PreciosEnRango_CompraExacta_DobleToqueNoCobra_YAbrePuertaCamaraYCartel()
        {
            foreach (ExpansionCase def in FourExpansions)
            {
                ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + def.Id);
                Assert.IsNotNull(exp, $"Debe existir Expansions/{def.Id}.");
                Assert.AreEqual(def.ExpectedPrice, exp.costGold, $"Precio inesperado para {def.Id}.");
                Assert.GreaterOrEqual(exp.costGold, 220300);
                Assert.LessOrEqual(exp.costGold, 551600);
            }

            const int initialCoins = 2000000;
            EconomyManager economy = CreateEconomyManager(initialCoins);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            GridManager grid = CreateGridManager();
            CameraController2D cam = CreateCameraController();
            ExpansionManager expManager = CreateExpansionManager();

            var rooms = new List<RestaurantExpansionRoom>();
            var signs = new List<ExpansionSign>();
            foreach (ExpansionCase def in FourExpansions)
            {
                ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + def.Id);
                RestaurantExpansionRoom room = CreateRoom(def);
                ExpansionSign sign = CreateSign("Sign_" + def.Id, exp);
                InvokeInstanceMethod(room, "OnEnable");
                InvokeInstanceMethod(room, "Start");
                InvokeInstanceMethod(sign, "Start");
                rooms.Add(room);
                signs.Add(sign);
            }

            InvokeInstanceMethod(expManager, "Start");

            var unlockedEvents = new List<ExpansionSO>();
            GameEvents.OnExpansionUnlocked += unlockedEvents.Add;
            try
            {
                int expectedCoins = initialCoins;
                for (int i = 0; i < FourExpansions.Length; i++)
                {
                    ExpansionCase def = FourExpansions[i];
                    ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + def.Id);
                    RestaurantExpansionRoom room = rooms[i];
                    ExpansionSign sign = signs[i];

                    Assert.IsFalse(expManager.IsExpansionUnlocked(def.Id));
                    Assert.IsFalse(room.IsUnlocked);
                    Assert.IsNull(GridPathfinding.FindPath(def.PathFrom, def.PathTo),
                        $"Antes de comprar {def.Id}, la ruta A* debe estar bloqueada.");
                    Assert.IsTrue(sign.CanInteract);

                    // Primera compra válida
                    Assert.IsTrue(expManager.UnlockExpansion(exp), $"Debe permitir comprar {def.Id}.");
                    expectedCoins -= def.ExpectedPrice;
                    Assert.AreEqual(expectedCoins, economy.Coins, $"Debe descontar exactamente {def.ExpectedPrice} para {def.Id}.");

                    // Doble toque no cobra dos veces
                    Assert.IsFalse(expManager.UnlockExpansion(exp), $"Doble toque en {def.Id} no debe volver a comprar.");
                    Assert.AreEqual(expectedCoins, economy.Coins, $"Doble toque en {def.Id} no debe cobrar dos veces.");

                    // Estado de puerta, A*, cámara y cartel
                    Assert.IsTrue(room.IsUnlocked, $"{def.Id}: la sala debe abrirse con OnExpansionUnlocked.");
                    Assert.IsFalse(room.lockedDoorBlocker.activeSelf);
                    Assert.IsTrue(room.openDoorVisual.activeSelf);
                    Assert.IsTrue(room.openDoorTrigger.enabled);
                    Assert.IsNotNull(GridPathfinding.FindPath(def.PathFrom, def.PathTo),
                        $"{def.Id}: el vano A* debe quedar abierto tras comprar.");

                    Assert.LessOrEqual(cam.minBounds.x, Mathf.Min(cam.baseMinBounds.x, def.RoomBounds.xMin) + 0.001f);
                    Assert.LessOrEqual(cam.minBounds.y, Mathf.Min(cam.baseMinBounds.y, def.RoomBounds.yMin) + 0.001f);
                    Assert.GreaterOrEqual(cam.maxBounds.x, Mathf.Max(cam.baseMaxBounds.x, def.RoomBounds.xMax) - 0.001f);
                    Assert.GreaterOrEqual(cam.maxBounds.y, Mathf.Max(cam.baseMaxBounds.y, def.RoomBounds.yMax) - 0.001f);

                    Assert.IsFalse(sign.CanInteract, $"{def.Id}: el cartel no debe seguir interactuable tras comprar.");
                    Assert.IsTrue(GetInstanceField<bool>(sign, "isPurchased"), $"{def.Id}: el cartel debe quedar marcado como comprado para desaparecer.");
                }

                Assert.AreEqual(FourExpansions.Length, unlockedEvents.Count);
            }
            finally
            {
                GameEvents.OnExpansionUnlocked -= unlockedEvents.Add;
                for (int i = 0; i < rooms.Count; i++)
                {
                    InvokeInstanceMethod(rooms[i], "OnDisable");
                }
            }
        }

        [Test]
        public void CompraConOroInsuficiente_NoCobraNiAbreNada_YMuestraAvisoEnUI()
        {
            ExpansionCase def = FourExpansions[0]; // exp_crafting (220.300)
            ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + def.Id);
            Assert.IsNotNull(exp);

            EconomyManager economy = CreateEconomyManager(def.ExpectedPrice - 1);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            CreateGridManager();
            CameraController2D cam = CreateCameraController();
            ExpansionManager expManager = CreateExpansionManager();
            RestaurantExpansionRoom room = CreateRoom(def);
            ExpansionSign sign = CreateSign("Sign_" + def.Id, exp);
            ExpansionUI ui = CreateExpansionUI(out GameObject panelGO);

            InvokeInstanceMethod(room, "OnEnable");
            InvokeInstanceMethod(room, "Start");
            InvokeInstanceMethod(sign, "Start");
            InvokeInstanceMethod(expManager, "Start");

            var events = new List<ExpansionSO>();
            GameEvents.OnExpansionUnlocked += events.Add;
            try
            {
                ui.Open(exp);
                Assert.IsTrue(panelGO.activeSelf);
                Assert.IsFalse(ui.unlockButton.interactable);
                Assert.AreEqual("🪙 Monedas Insuficientes", ui.unlockButtonText.text);

                SetInstanceField(ui, "openedFrame", Time.frameCount - 1);
                InvokeInstanceMethod(ui, "OnUnlockClicked");

                Assert.AreEqual(def.ExpectedPrice - 1, economy.Coins);
                Assert.IsFalse(expManager.IsExpansionUnlocked(def.Id));
                Assert.IsFalse(room.IsUnlocked);
                Assert.IsTrue(room.lockedDoorBlocker.activeSelf);
                Assert.IsFalse(room.openDoorVisual.activeSelf);
                Assert.IsNull(GridPathfinding.FindPath(def.PathFrom, def.PathTo));
                Assert.AreEqual(cam.baseMinBounds, cam.minBounds);
                Assert.AreEqual(cam.baseMaxBounds, cam.maxBounds);
                Assert.IsTrue(sign.gameObject.activeSelf);
                Assert.IsTrue(sign.CanInteract);
                Assert.IsEmpty(events);

                ui.Close();
            }
            finally
            {
                GameEvents.OnExpansionUnlocked -= events.Add;
                InvokeInstanceMethod(room, "OnDisable");
            }
        }

        [Test]
        public void HornoALena_SoloDisponibleConExpCrops_YElectrodomesticosBaseSinExpCrafting()
        {
            CreateEconomyManager(2000000);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            CreateGridManager();
            ExpansionManager expManager = CreateExpansionManager();
            InvokeInstanceMethod(expManager, "Start");

            // Sin expansiones: horno bloqueado, electrodomésticos base disponibles sin exp_crafting
            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno"));
            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno_stone"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_juguera"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_cafetera"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_molino"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_microondas"));

            // Comprar exp_terrace, exp_crafting y exp_market NO debe desbloquear horno a leña
            Assert.IsTrue(expManager.UnlockExpansion(Resources.Load<ExpansionSO>("Expansions/exp_terrace")));
            Assert.IsTrue(expManager.UnlockExpansion(Resources.Load<ExpansionSO>("Expansions/exp_crafting")));
            Assert.IsTrue(expManager.UnlockExpansion(Resources.Load<ExpansionSO>("Expansions/exp_market")));
            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno"));
            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno_stone"));

            // Solo exp_crops desbloquea el horno a leña
            Assert.IsTrue(expManager.UnlockExpansion(Resources.Load<ExpansionSO>("Expansions/exp_crops")));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno_stone"));
        }

        [Test]
        public void GuardarYRecargar_MantieneExpansionesCompradas_SinCobrarDeNuevoNiDuplicarObjetos()
        {
            const int initialCoins = 2000000;
            EconomyManager economy = CreateEconomyManager(initialCoins);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            GridManager grid = CreateGridManager();
            CameraController2D cam = CreateCameraController();
            ExpansionManager expManager = CreateExpansionManager();
            InvokeInstanceMethod(expManager, "Start");

            int expectedCoins = initialCoins;
            foreach (ExpansionCase def in FourExpansions)
            {
                ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + def.Id);
                Assert.IsTrue(expManager.UnlockExpansion(exp));
                expectedCoins -= def.ExpectedPrice;
            }
            Assert.AreEqual(expectedCoins, economy.Coins);
            Assert.IsFalse(string.IsNullOrEmpty(mockSave.Snapshot));

            // Simular recarga completa desde snapshot guardado
            SaveData reloadedData = JsonUtility.FromJson<SaveData>(mockSave.Snapshot);
            reloadedData.NormalizeCollections();
            mockSave.CurrentSave = reloadedData;

            UnityEngine.Object.DestroyImmediate(expManager.gameObject);
            UnityEngine.Object.DestroyImmediate(grid.gameObject);
            UnityEngine.Object.DestroyImmediate(cam.gameObject);
            SetStaticMember(typeof(ExpansionManager), "Instance", null);
            SetStaticMember(typeof(GridManager), "Instance", null);
            SetStaticMember(typeof(CameraController2D), "Instance", null);

            GridManager reloadedGrid = CreateGridManager();
            CameraController2D reloadedCam = CreateCameraController();
            ExpansionManager reloadedExp = CreateExpansionManager();

            var rooms = new List<RestaurantExpansionRoom>();
            var signs = new List<ExpansionSign>();
            foreach (ExpansionCase def in FourExpansions)
            {
                ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + def.Id);
                RestaurantExpansionRoom room = CreateRoom(def);
                ExpansionSign sign = CreateSign("Sign_Reload_" + def.Id, exp);
                InvokeInstanceMethod(room, "OnEnable");
                InvokeInstanceMethod(room, "Start");
                rooms.Add(room);
                signs.Add(sign);
            }

            try
            {
                InvokeInstanceMethod(reloadedExp, "Start");
                for (int i = 0; i < signs.Count; i++)
                {
                    InvokeInstanceMethod(signs[i], "Start");
                }

                for (int i = 0; i < FourExpansions.Length; i++)
                {
                    ExpansionCase def = FourExpansions[i];
                    ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + def.Id);

                    Assert.IsTrue(reloadedExp.IsExpansionUnlocked(def.Id));
                    Assert.IsTrue(rooms[i].IsUnlocked);
                    Assert.IsFalse(rooms[i].lockedDoorBlocker.activeSelf);
                    Assert.IsTrue(rooms[i].openDoorVisual.activeSelf);
                    Assert.IsFalse(signs[i].gameObject.activeSelf);
                    Assert.IsNotNull(GridPathfinding.FindPath(def.PathFrom, def.PathTo));
                    Assert.IsFalse(reloadedExp.UnlockExpansion(exp), "No debe cobrar ni recomprar tras recargar.");
                }

                Assert.AreEqual(expectedCoins, economy.Coins);
                Assert.AreEqual(FourExpansions.Length, UnityEngine.Object.FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include).Length);
                Assert.AreEqual(FourExpansions.Length, UnityEngine.Object.FindObjectsByType<RestaurantExpansionRoom>(FindObjectsInactive.Include).Length);
                Assert.IsTrue(reloadedGrid.IsAreaUnlocked(7, 18, 7, 6));
                Assert.GreaterOrEqual(reloadedCam.maxBounds.x, 15.5f);
                Assert.GreaterOrEqual(reloadedCam.maxBounds.y, 11.5f);
            }
            finally
            {
                for (int i = 0; i < rooms.Count; i++)
                {
                    InvokeInstanceMethod(rooms[i], "OnDisable");
                }
            }
        }

        private EconomyManager CreateEconomyManager(int coins)
        {
            ClearSingleton<EconomyManager>("_instance");
            var go = new GameObject("ExpansionesCompra_Economy");
            createdObjects.Add(go);
            var economy = go.AddComponent<EconomyManager>();
            InvokeInstanceMethod(economy, "Awake");
            economy.RestoreCoinsSnapshot(coins);
            return economy;
        }

        private ProgressionManager CreateProgressionManager(int level)
        {
            ClearSingleton<ProgressionManager>("Instance");
            var go = new GameObject("ExpansionesCompra_Progression");
            createdObjects.Add(go);
            var prog = go.AddComponent<ProgressionManager>();
            InvokeInstanceMethod(prog, "Awake");
            SetInstanceField(prog, "currentLevel", level);
            return prog;
        }

        private RecipeMasteryManager CreateMasteryManager(int stars)
        {
            ClearSingleton<RecipeMasteryManager>("_instance");
            var go = new GameObject("ExpansionesCompra_Mastery");
            createdObjects.Add(go);
            var mastery = go.AddComponent<RecipeMasteryManager>();
            InvokeInstanceMethod(mastery, "Awake");
            var records = new Dictionary<string, RecipeMasteryManager.RecipeMasteryRecord>
            {
                ["qa_mastery"] = new RecipeMasteryManager.RecipeMasteryRecord
                {
                    recipeID = "qa_mastery",
                    masteryStars = stars
                }
            };
            SetInstanceField(mastery, "records", records);
            return mastery;
        }

        private GridManager CreateGridManager()
        {
            ClearSingleton<GridManager>("Instance");
            var go = new GameObject("ExpansionesCompra_Grid");
            createdObjects.Add(go);
            var grid = go.AddComponent<GridManager>();
            InvokeInstanceMethod(grid, "Awake");
            return grid;
        }

        private CameraController2D CreateCameraController()
        {
            ClearSingleton<CameraController2D>("Instance");
            var go = new GameObject("ExpansionesCompra_Camera");
            createdObjects.Add(go);
            var cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;

            var controller = go.AddComponent<CameraController2D>();
            controller.targetCamera = cam;
            controller.baseMinBounds = new Vector2(-9f, -12f);
            controller.baseMaxBounds = new Vector2(9f, 6f);
            controller.minBounds = controller.baseMinBounds;
            controller.maxBounds = controller.baseMaxBounds;
            controller.dynamicRoomBounds = true;
            InvokeInstanceMethod(controller, "Awake");
            return controller;
        }

        private ExpansionManager CreateExpansionManager()
        {
            ClearSingleton<ExpansionManager>("Instance");
            var go = new GameObject("ExpansionesCompra_ExpansionManager");
            createdObjects.Add(go);
            var manager = go.AddComponent<ExpansionManager>();
            InvokeInstanceMethod(manager, "Awake");
            return manager;
        }

        private RestaurantExpansionRoom CreateRoom(ExpansionCase def)
        {
            var roomGO = new GameObject("Room_" + def.Id);
            createdObjects.Add(roomGO);

            var blocker = new GameObject("LockedDoorBlocker");
            blocker.transform.SetParent(roomGO.transform, false);

            var openDoor = new GameObject("OpenDoorVisual");
            openDoor.transform.SetParent(roomGO.transform, false);
            openDoor.SetActive(false);

            var triggerGO = new GameObject("OpenDoorTrigger");
            triggerGO.transform.SetParent(roomGO.transform, false);
            triggerGO.transform.position = def.DoorWorldCenter;
            var trigger = triggerGO.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = def.DoorSize;
            trigger.enabled = false;

            var lockedOverlay = new GameObject("LockedInteriorOverlay");
            lockedOverlay.transform.SetParent(roomGO.transform, false);

            var unlockedInterior = new GameObject("UnlockedInteriorGroup");
            unlockedInterior.transform.SetParent(roomGO.transform, false);
            unlockedInterior.SetActive(false);

            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = def.Id;
            room.roomBounds = def.RoomBounds;
            room.lockedDoorBlocker = blocker;
            room.openDoorVisual = openDoor;
            room.openDoorTrigger = trigger;
            room.lockedInteriorOverlay = lockedOverlay;
            room.unlockedInteriorGroup = unlockedInterior;
            return room;
        }

        private ExpansionSign CreateSign(string name, ExpansionSO exp)
        {
            var go = new GameObject(name);
            createdObjects.Add(go);
            go.AddComponent<BoxCollider2D>().isTrigger = true;
            var sign = go.AddComponent<ExpansionSign>();
            sign.expansionData = exp;
            return sign;
        }

        private ExpansionUI CreateExpansionUI(out GameObject panelGO)
        {
            var canvasGO = new GameObject("ExpansionesCompra_Canvas", typeof(Canvas));
            createdObjects.Add(canvasGO);

            panelGO = new GameObject("ExpansionesCompra_Modal", typeof(RectTransform));
            panelGO.transform.SetParent(canvasGO.transform, false);
            createdObjects.Add(panelGO);

            var ui = panelGO.AddComponent<ExpansionUI>();
            ui.panelRoot = panelGO;
            ui.titleText = CreateUiText(panelGO.transform, "Title");
            ui.descriptionText = CreateUiText(panelGO.transform, "Description");
            ui.levelRequirementText = CreateUiText(panelGO.transform, "LevelReq");
            ui.costText = CreateUiText(panelGO.transform, "Cost");
            ui.xpRewardText = CreateUiText(panelGO.transform, "XPReward");

            var btnGO = new GameObject("UnlockBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(panelGO.transform, false);
            ui.unlockButton = btnGO.GetComponent<Button>();
            ui.unlockButtonText = CreateUiText(btnGO.transform, "BtnText");

            InvokeInstanceMethod(ui, "Awake");
            return ui;
        }

        private static Text CreateUiText(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private static void ClearSingleton<T>(string memberName) where T : Component
        {
            T[] existing = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include);
            for (int i = 0; i < existing.Length; i++)
            {
                if (existing[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(existing[i].gameObject);
                }
            }
            SetStaticMember(typeof(T), memberName, null);
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticMember(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo field = type.GetField(memberName, flags);
            Assert.IsNotNull(field, $"No se encontró {type.Name}.{memberName}.");
            field.SetValue(null, value);
        }

        private static T GetInstanceField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"No se encontró {target.GetType().Name}.{fieldName}.");
            return (T)field.GetValue(target);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"No se encontró {target.GetType().Name}.{fieldName}.");
            field.SetValue(target, value);
        }

        private static void InvokeInstanceMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method, $"No se encontró {target.GetType().Name}.{methodName}().");
            method.Invoke(target, null);
        }
    }
}
#endif
