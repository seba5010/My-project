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

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_EXPANSIONES_FLUJO: pruebas EditMode complementarias a QaExpansionesEditModeTests
    /// y ExpansionesEditModeTests para cubrir:
    /// - Flujo completo ExpansionSign -> ExpansionUI -> UnlockExpansion -> cierre de UI y cartel.
    /// - Restauración automática vía ExpansionManager.Start() (SyncWithSaveData) con las 4 expansiones
    ///   compradas, sin doble cobro al reintentar compra y con carteles ocultos sin importar orden de Start().
    /// - Desbloqueo de celdas en GridManager por compra y por recarga de SaveData.
    /// - Bloqueo en ExpansionUI cuando la expansión ya está desbloqueada.
    /// </summary>
    [Category("VDC_EXPANSIONES")]
    public sealed partial class ExpansionesFlujoEditModeTests
    {
        private sealed partial class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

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
        }

        private static readonly (string id, Rect roomBounds)[] FourRooms =
        {
            ("exp_crops", new Rect(-16f, -5.5f, 7f, 10f)),
            ("exp_terrace", new Rect(-9f, 6f, 7f, 5.5f)),
            ("exp_crafting", new Rect(9f, -2f, 6.5f, 6.5f)),
            ("exp_market", new Rect(9f, -11.5f, 6.5f, 9f))
        };

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        private ExpansionManager previousExpansionManager;
        private EconomyManager previousEconomyManager;
        private ProgressionManager previousProgressionManager;
        private RecipeMasteryManager previousMasteryManager;
        private CameraController2D previousCameraController;
        private GridManager previousGridManager;
        private SaveManager previousSaveManager;

        private GameObject saveGO;
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            previousExpansionManager = ExpansionManager.Instance;
            SetStaticMember(typeof(ExpansionManager), "Instance", null);

            previousEconomyManager = EconomyManager.Instance;
            SetStaticMember(typeof(EconomyManager), "Instance", null);

            previousProgressionManager = ProgressionManager.Instance;
            SetStaticMember(typeof(ProgressionManager), "Instance", null);

            // El getter Instance crea un GameObject si no existe un gestor previo.
            previousMasteryManager = (RecipeMasteryManager)typeof(RecipeMasteryManager)
                .GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            SetStaticMember(typeof(RecipeMasteryManager), "_instance", null);

            previousCameraController = CameraController2D.Instance;
            SetStaticMember(typeof(CameraController2D), "Instance", null);

            previousGridManager = GridManager.Instance;
            SetStaticMember(typeof(GridManager), "Instance", null);

            previousSaveManager = SaveManager.ExistingInstance;
            saveGO = new GameObject("ExpansionesFlujo_Save");
            mockSave = saveGO.AddComponent<MockSaveManager>();
            mockSave.CurrentSave.NormalizeCollections();
            SetStaticMember(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStaticMember(typeof(SaveManager), "_instance", previousSaveManager);
            previousSaveManager = null;

            if (saveGO != null)
            {
                UnityEngine.Object.DestroyImmediate(saveGO);
                saveGO = null;
            }
            mockSave = null;

            SetStaticMember(typeof(GridManager), "Instance", previousGridManager);
            previousGridManager = null;

            SetStaticMember(typeof(CameraController2D), "Instance", previousCameraController);
            previousCameraController = null;

            SetStaticMember(typeof(RecipeMasteryManager), "_instance", previousMasteryManager);
            previousMasteryManager = null;

            SetStaticMember(typeof(ProgressionManager), "Instance", previousProgressionManager);
            previousProgressionManager = null;

            SetStaticMember(typeof(EconomyManager), "Instance", previousEconomyManager);
            previousEconomyManager = null;

            SetStaticMember(typeof(ExpansionManager), "Instance", previousExpansionManager);
            previousExpansionManager = null;
        }

        [Test]
        public void ExpansionUI_ClickUnlock_RespectsInsufficientCoins_AndCompletesValidPurchase()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            EconomyManager economy = CreateEconomyManager(220299); // 1 CLP menos que exp_crafting (220.300)
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            ExpansionManager expManager = CreateExpansionManager();

            ExpansionSO expCrafting = Resources.Load<ExpansionSO>("Expansions/exp_crafting");
            Assert.IsNotNull(expCrafting);

            ExpansionUI ui = CreateExpansionUI(out GameObject panelGO);
            ui.Open(expCrafting);

            Assert.IsTrue(panelGO.activeSelf, "ExpansionUI debe abrirse.");
            Assert.IsFalse(ui.unlockButton.interactable,
                "Con 1 CLP menos que el precio, el botón de desbloqueo debe quedar deshabilitado.");

            // Incluso si se invoca OnUnlockClicked por código, no debe comprar ni cerrar.
            SetInstanceField(ui, "openedFrame", Time.frameCount - 1);
            InvokeInstanceMethod(ui, "OnUnlockClicked");
            Assert.IsFalse(expManager.IsExpansionUnlocked("exp_crafting"));
            Assert.AreEqual(220299, economy.Coins);
            Assert.IsTrue(panelGO.activeSelf);

            // Ahora con saldo exacto
            economy.RestoreCoinsSnapshot(220300);
            ui.Close();
            ui.Open(expCrafting);
            Assert.IsTrue(ui.unlockButton.interactable, "Con saldo exacto, el botón debe habilitarse.");

            SetInstanceField(ui, "openedFrame", Time.frameCount - 1);
            InvokeInstanceMethod(ui, "OnUnlockClicked");
            Assert.IsTrue(expManager.IsExpansionUnlocked("exp_crafting"), "La compra debe completarse.");
            Assert.AreEqual(0, economy.Coins, "Debe cobrar exactamente 220.300 CLP.");
            Assert.IsFalse(panelGO.activeSelf, "ExpansionUI debe cerrarse tras comprar.");

            // Reabrir UI para expansión ya comprada debe bloquear el botón.
            ui.Open(expCrafting);
            Assert.IsFalse(ui.unlockButton.interactable,
                "ExpansionUI no debe permitir comprar una expansión ya desbloqueada.");
            ui.Close();
        }

        [Test]
        public void ReloadViaStart_WithAllFourExpansionsSaved_OpensAllRooms_HidesSigns_AndPreventsDoubleCharge()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            EconomyManager economy = CreateEconomyManager(500000);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);

            foreach (var def in FourRooms)
            {
                mockSave.CurrentSave.unlockedExpansions.Add(def.id);
            }

            CameraController2D cam = CreateCameraController();
            var gridGO = new GameObject("ExpansionesFlujo_Grid");
            createdObjects.Add(gridGO);
            var grid = gridGO.AddComponent<GridManager>();
            grid.InitializeGrid();
            SetStaticMember(typeof(GridManager), "Instance", grid);

            // Crear salas y carteles antes de ExpansionManager.Start()
            var rooms = new List<RestaurantExpansionRoom>();
            var signsBeforeStart = new List<ExpansionSign>();
            foreach (var def in FourRooms)
            {
                rooms.Add(CreateRoom(def.id, def.roomBounds));
                ExpansionSO so = Resources.Load<ExpansionSO>("Expansions/" + def.id);
                Assert.IsNotNull(so);
                signsBeforeStart.Add(CreateSign("Sign_Before_" + def.id, so));
            }

            ExpansionManager expManager = CreateExpansionManager();
            foreach (var sign in signsBeforeStart)
            {
                expManager.RegisterSign(sign);
            }

            // Simular ExpansionManager.Start() -> ApplyInitialLockState() + SyncWithSaveData()
            InvokeInstanceMethod(expManager, "Start");

            // Verificar que un cartel que llame RegisterSign DESPUÉS de Start() también se oculta
            ExpansionSO cropsSO = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            ExpansionSign signAfterStart = CreateSign("Sign_After_exp_crops", cropsSO);
            expManager.RegisterSign(signAfterStart);
            Assert.IsFalse(signAfterStart.gameObject.activeSelf,
                "Un cartel registrado después de ExpansionManager.Start() debe ocultarse si ya está comprado.");

            for (int i = 0; i < FourRooms.Length; i++)
            {
                string id = FourRooms[i].id;
                ExpansionSO so = Resources.Load<ExpansionSO>("Expansions/" + id);

                Assert.IsTrue(expManager.IsExpansionUnlocked(id), $"{id} debe estar desbloqueada tras Start().");
                Assert.IsTrue(rooms[i].IsUnlocked, $"{id}: sala debe quedar abierta tras recarga.");
                Assert.IsFalse(rooms[i].lockedDoorBlocker.activeSelf, $"{id}: bloqueador debe estar apagado.");
                Assert.IsTrue(rooms[i].openDoorVisual.activeSelf, $"{id}: puerta abierta debe estar encendida.");
                Assert.IsTrue(rooms[i].openDoorTrigger.enabled, $"{id}: trigger de puerta debe estar habilitado.");
                Assert.IsFalse(signsBeforeStart[i].gameObject.activeSelf, $"{id}: cartel previo debe quedar oculto.");
                Assert.IsFalse(signsBeforeStart[i].CanInteract, $"{id}: cartel previo no debe ser interactuable.");

                Assert.IsTrue(grid.IsAreaUnlocked(so.gridBounds.x, so.gridBounds.y, so.gridBounds.width, so.gridBounds.height),
                    $"{id}: celdas de GridManager deben quedar desbloqueadas tras recarga.");

                // Reintentar compra no debe cobrar dos veces
                Assert.IsFalse(expManager.UnlockExpansion(so),
                    $"{id}: no debe permitir recompra tras recargar partida.");
            }

            Assert.AreEqual(500000, economy.Coins, "No debe descontarse dinero al recargar ni al reintentar compra.");
            Assert.AreEqual(-16f, cam.minBounds.x, 0.001f);
            Assert.AreEqual(15.5f, cam.maxBounds.x, 0.001f);
            Assert.AreEqual(11.5f, cam.maxBounds.y, 0.001f);
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno"),
                "Horno a leña debe quedar desbloqueado tras recargar partida con exp_crops.");
        }

        private ExpansionUI CreateExpansionUI(out GameObject panelGO)
        {
            var canvasGO = new GameObject("ExpansionesFlujo_Canvas", typeof(Canvas));
            createdObjects.Add(canvasGO);

            panelGO = new GameObject("ExpansionesFlujo_Modal", typeof(RectTransform));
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

        private EconomyManager CreateEconomyManager(int initialCoins)
        {
            var go = new GameObject("ExpansionesFlujo_Economy");
            createdObjects.Add(go);
            var economy = go.AddComponent<EconomyManager>();
            SetStaticMember(typeof(EconomyManager), "Instance", economy);
            economy.RestoreCoinsSnapshot(initialCoins);
            return economy;
        }

        private ProgressionManager CreateProgressionManager(int level)
        {
            var go = new GameObject("ExpansionesFlujo_Progression");
            createdObjects.Add(go);
            var prog = go.AddComponent<ProgressionManager>();
            SetStaticMember(typeof(ProgressionManager), "Instance", prog);
            SetInstanceField(prog, "currentLevel", level);
            return prog;
        }

        private RecipeMasteryManager CreateMasteryManager(int stars)
        {
            var go = new GameObject("ExpansionesFlujo_Mastery");
            createdObjects.Add(go);
            var mastery = go.AddComponent<RecipeMasteryManager>();
            SetStaticMember(typeof(RecipeMasteryManager), "_instance", mastery);
            var records = new System.Collections.Generic.Dictionary<string, RecipeMasteryManager.RecipeMasteryRecord>
            {
                ["test_mastery"] = new RecipeMasteryManager.RecipeMasteryRecord
                {
                    recipeID = "test_mastery",
                    masteryStars = stars
                }
            };
            SetInstanceField(mastery, "records", records);
            return mastery;
        }

        private CameraController2D CreateCameraController()
        {
            var go = new GameObject("ExpansionesFlujo_Camera");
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
            SetStaticMember(typeof(CameraController2D), "Instance", controller);
            return controller;
        }

        private ExpansionManager CreateExpansionManager()
        {
            var go = new GameObject("ExpansionesFlujo_Manager");
            createdObjects.Add(go);
            var manager = go.AddComponent<ExpansionManager>();
            SetStaticMember(typeof(ExpansionManager), "Instance", manager);
            SetInstanceField(manager, "allExpansions", new List<ExpansionSO>(Resources.LoadAll<ExpansionSO>("Expansions")));
            return manager;
        }

        private RestaurantExpansionRoom CreateRoom(string expansionId, Rect bounds)
        {
            var roomGO = new GameObject("Room_" + expansionId);
            createdObjects.Add(roomGO);

            var blocker = new GameObject("LockedDoorBlocker");
            blocker.transform.SetParent(roomGO.transform, false);

            var openDoor = new GameObject("OpenDoorVisual");
            openDoor.transform.SetParent(roomGO.transform, false);
            openDoor.SetActive(false);

            var triggerGO = new GameObject("OpenDoorTrigger");
            triggerGO.transform.SetParent(roomGO.transform, false);
            var trigger = triggerGO.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.enabled = false;

            var lockedOverlay = new GameObject("LockedInteriorOverlay");
            lockedOverlay.transform.SetParent(roomGO.transform, false);

            var unlockedInterior = new GameObject("UnlockedInteriorGroup");
            unlockedInterior.transform.SetParent(roomGO.transform, false);
            unlockedInterior.SetActive(false);

            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = expansionId;
            room.roomBounds = bounds;
            room.lockedDoorBlocker = blocker;
            room.openDoorVisual = openDoor;
            room.openDoorTrigger = trigger;
            room.lockedInteriorOverlay = lockedOverlay;
            room.unlockedInteriorGroup = unlockedInterior;
            room.ApplyLockState(false, notifyCamera: false);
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
