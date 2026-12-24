#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_EXPANSIONES: regresiones de las salas de expansión del restaurante (R37).
    /// Cubre los puntos verificados del informe QA_EXPANSIONES y los arreglos menores:
    /// - ApplyLockState abre/cierra puerta, bloqueador y grupo interior.
    /// - Start resuelve la compra desde SaveData aunque ExpansionManager aún no exista.
    /// - La cámara expande sus límites sólo con habitaciones desbloqueadas.
    /// - La compra dispara OnExpansionUnlocked una sola vez (la carga NO lo dispara).
    /// - El cartel y la UI respetan ExpansionCatalogGate.
    /// - La fachada usa el estado vivo de expansiones y no el SaveData aún sin sincronizar.
    /// - La UI no permite comprar si los requisitos no se cumplen (SetupButton no debe pisar el gate).
    /// </summary>
    [Category("VDC_EXPANSIONES")]
    public sealed class ExpansionesEditModeTests
    {
        // R19: mock polimórfico de SaveManager. El campo privado base
        // currentSaveData queda en null, así que SaveGame() no escribe a disco.
        private sealed class MockSaveManager : SaveManager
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

        private readonly List<Object> createdObjects = new List<Object>();

        private GameObject saveGO;
        private MockSaveManager save;
        private ExpansionManager previousExpansionManager;
        private GridManager previousGridManager;
        private SaveManager previousSaveManager;
        private CameraController2D previousCameraController;

        [SetUp]
        public void SetUp()
        {
            // Aislamiento de singletons: no heredar estado de otras suites.
            previousExpansionManager = ExpansionManager.Instance;
            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", null);

            previousGridManager = GridManager.Instance;
            SetStaticPropertyOrField(typeof(GridManager), "Instance", null);

            previousCameraController = CameraController2D.Instance;
            SetStaticPropertyOrField(typeof(CameraController2D), "Instance", null);

            previousSaveManager = SaveManager.ExistingInstance;
            saveGO = new GameObject("Expansiones_Test_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", save);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveManager);
            previousSaveManager = null;

            if (saveGO != null)
            {
                Object.DestroyImmediate(saveGO);
                saveGO = null;
            }
            save = null;

            SetStaticPropertyOrField(typeof(CameraController2D), "Instance", previousCameraController);
            previousCameraController = null;

            SetStaticPropertyOrField(typeof(GridManager), "Instance", previousGridManager);
            previousGridManager = null;

            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", previousExpansionManager);
            previousExpansionManager = null;
        }

        // ---------------------------------------------------------------- salas

        [Test]
        public void Room_ApplyLockState_TogglesSealedBlockerDoorTriggerAndInterior()
        {
            var roomGO = new GameObject("Room_Test");
            createdObjects.Add(roomGO);

            var blocker = CreateChild(roomGO.transform, "LockedDoorBlocker");
            var openDoor = CreateChild(roomGO.transform, "OpenDoorVisual");
            var trigger = CreateChild(roomGO.transform, "DoorTrigger").AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.enabled = false;
            var overlay = CreateChild(roomGO.transform, "LockedInteriorOverlay");
            var unlockedGroup = CreateChild(roomGO.transform, "UnlockedFurniture");
            var hiddenRenderer = CreateChild(roomGO.transform, "Floor").AddComponent<SpriteRenderer>();

            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_test_room";
            room.lockedDoorBlocker = blocker;
            room.openDoorVisual = openDoor;
            room.openDoorTrigger = trigger;
            room.lockedInteriorOverlay = overlay;
            room.unlockedInteriorGroup = unlockedGroup;
            room.hiddenWhileLocked = new[] { hiddenRenderer };

            var sealRenderer = CreateChild(blocker.transform, "ClosedDoorVisual").AddComponent<SpriteRenderer>();

            room.ApplyLockState(false, notifyCamera: false);
            Assert.IsFalse(room.IsUnlocked, "La sala debe quedar bloqueada.");
            Assert.IsFalse(sealRenderer.enabled, "El sello no debe dibujar un letrero vacio sobre el muro.");
            Assert.IsTrue(blocker.activeSelf, "El muro sellado debe estar activo mientras está bloqueada.");
            Assert.IsFalse(openDoor.activeSelf, "La puerta abierta debe estar oculta mientras está bloqueada.");
            Assert.IsFalse(trigger.enabled, "El trigger de paso debe estar deshabilitado mientras está bloqueada.");
            Assert.IsTrue(overlay.activeSelf, "El cierre visual interior debe estar activo mientras está bloqueada.");
            Assert.IsFalse(unlockedGroup.activeSelf, "El mobiliario interior debe estar oculto mientras está bloqueada.");
            Assert.IsFalse(hiddenRenderer.enabled, "Los visuales de hiddenWhileLocked deben estar ocultos mientras está bloqueada.");

            room.ApplyLockState(true, notifyCamera: false);
            Assert.IsTrue(room.IsUnlocked, "La sala debe quedar desbloqueada.");
            Assert.IsFalse(blocker.activeSelf, "El muro sellado debe desactivarse al comprar.");
            Assert.IsTrue(openDoor.activeSelf, "La puerta abierta debe mostrarse al comprar.");
            Assert.IsTrue(trigger.enabled, "El trigger de paso debe habilitarse al comprar.");
            Assert.IsFalse(overlay.activeSelf, "El cierre visual interior debe desactivarse al comprar.");
            Assert.IsTrue(unlockedGroup.activeSelf, "El mobiliario interior debe mostrarse al comprar.");
            Assert.IsTrue(hiddenRenderer.enabled, "Los visuales de hiddenWhileLocked deben mostrarse al comprar.");
        }

        [Test]
        public void Room_Start_ResolvesPurchaseFromSaveDataWhenExpansionManagerIsAbsent()
        {
            save.CurrentSave.unlockedExpansions.Add("exp_test_room");

            var roomGO = new GameObject("Room_SaveFallback");
            createdObjects.Add(roomGO);
            var blocker = CreateChild(roomGO.transform, "LockedDoorBlocker");

            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_test_room";
            room.lockedDoorBlocker = blocker;

            Assert.IsNull(ExpansionManager.Instance, "La prueba debe correr sin ExpansionManager para ejercitar el fallback.");
            InvokePrivate(room, "Start");

            Assert.IsTrue(room.IsUnlocked, "Start debe resolver la compra desde SaveData cuando ExpansionManager aún no existe.");
            Assert.IsFalse(blocker.activeSelf, "La sala comprada en el save debe abrir su muro sellado.");
        }

        // --------------------------------------------------------------- cámara

        [Test]
        public void Camera_RefreshInteriorRoomBounds_ExpandsOnlyForUnlockedRooms()
        {
            var cameraGO = new GameObject("Test_Camera");
            createdObjects.Add(cameraGO);
            var cam = cameraGO.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;

            var controller = cameraGO.AddComponent<CameraController2D>();
            controller.targetCamera = cam;
            controller.baseMinBounds = new Vector2(-9f, -12f);
            controller.baseMaxBounds = new Vector2(9f, 6f);
            controller.minBounds = controller.baseMinBounds;
            controller.maxBounds = controller.baseMaxBounds;
            controller.dynamicRoomBounds = true;

            var lockedGO = new GameObject("Room_Locked");
            createdObjects.Add(lockedGO);
            var locked = lockedGO.AddComponent<RestaurantExpansionRoom>();
            locked.roomBounds = new Rect(-16f, -5.5f, 7f, 10f);
            locked.ApplyLockState(false, notifyCamera: false);

            var unlockedGO = new GameObject("Room_Unlocked");
            createdObjects.Add(unlockedGO);
            var unlocked = unlockedGO.AddComponent<RestaurantExpansionRoom>();
            unlocked.roomBounds = new Rect(9f, -11.5f, 6.5f, 9f);
            unlocked.ApplyLockState(true, notifyCamera: false);

            controller.RefreshInteriorRoomBounds();

            Assert.AreEqual(-9f, controller.minBounds.x, 0.001f,
                "Una habitación bloqueada no debe ampliar la cámara hacia el oeste.");
            Assert.AreEqual(-12f, controller.minBounds.y, 0.001f,
                "Una habitación bloqueada no debe ampliar la cámara hacia el sur.");
            Assert.AreEqual(15.5f, controller.maxBounds.x, 0.001f,
                "La habitación desbloqueada sí debe ampliar la cámara hacia el este.");
            Assert.AreEqual(6f, controller.maxBounds.y, 0.001f,
                "Sin habitación desbloqueada al norte, maxBounds.y debe conservar el edificio base.");

            unlocked.ApplyLockState(false, notifyCamera: false);
            controller.RefreshInteriorRoomBounds();
            Assert.AreEqual(-9f, controller.minBounds.x, 0.001f,
                "Al volver a bloquearse, los límites deben recalcularse desde baseMinBounds.");
            Assert.AreEqual(9f, controller.maxBounds.x, 0.001f,
                "Al volver a bloquearse, los límites deben recalcularse desde baseMaxBounds.");
        }

        // -------------------------------------------------------------- eventos

        [Test]
        public void ExpansionManager_UnlockExpansion_TriggersOnExpansionUnlockedExactlyOnce()
        {
            var managerGO = new GameObject("ExpansionManager_Event");
            createdObjects.Add(managerGO);
            var manager = managerGO.AddComponent<ExpansionManager>();

            ExpansionSO expansion = CreateExpansion("exp_event_test", 0);
            int eventCount = 0;
            System.Action<ExpansionSO> handler = _ => eventCount++;
            GameEvents.OnExpansionUnlocked += handler;
            try
            {
                Assert.IsTrue(manager.UnlockExpansion(expansion), "La compra de prueba sin costo debe completarse.");
            }
            finally
            {
                GameEvents.OnExpansionUnlocked -= handler;
            }

            Assert.AreEqual(1, eventCount, "OnExpansionUnlocked debe dispararse exactamente una vez por compra.");
            Assert.IsTrue(manager.IsExpansionUnlocked("exp_event_test"), "La compra debe quedar registrada.");
        }

        [Test]
        public void ExpansionManager_LoadFromSaveData_DoesNotTriggerPurchaseEvent()
        {
            var managerGO = new GameObject("ExpansionManager_Load");
            createdObjects.Add(managerGO);
            var manager = managerGO.AddComponent<ExpansionManager>();

            var data = new SaveData();
            data.NormalizeCollections();
            data.unlockedExpansions.Add("exp_crops");

            int eventCount = 0;
            System.Action<ExpansionSO> handler = _ => eventCount++;
            GameEvents.OnExpansionUnlocked += handler;
            try
            {
                manager.LoadFromSaveData(data);
            }
            finally
            {
                GameEvents.OnExpansionUnlocked -= handler;
            }

            Assert.AreEqual(0, eventCount, "Cargar un save no es una compra: no debe re-disparar OnExpansionUnlocked.");
            Assert.IsTrue(manager.IsExpansionUnlocked("exp_crops"), "La expansión guardada debe cargar.");
        }

        // ------------------------------------------------------- carteles y UI

        [Test]
        public void ExpansionSign_CanInteract_RespectsUnlockedStateAndCatalogGate()
        {
            var signGO = new GameObject("ExpansionSign_Test");
            createdObjects.Add(signGO);
            signGO.AddComponent<BoxCollider2D>();
            var sign = signGO.AddComponent<ExpansionSign>();
            sign.expansionData = CreateExpansion("exp_sign_test", 0);

            Assert.IsTrue(sign.CanInteract, "Un cartel de expansión vendible y no comprada debe ser interactuable.");

            var managerGO = new GameObject("ExpansionManager_Sign");
            createdObjects.Add(managerGO);
            var manager = managerGO.AddComponent<ExpansionManager>();
            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", manager);
            SetPrivateField(manager, "allExpansions", new List<ExpansionSO>(Resources.LoadAll<ExpansionSO>("Expansions")));
            var data = new SaveData();
            data.NormalizeCollections();
            data.unlockedExpansions.Add("exp_sign_test");
            manager.LoadFromSaveData(data);

            Assert.IsFalse(sign.CanInteract, "Un cartel de una expansión ya comprada no debe poder interactuarse.");

            var gatedGO = new GameObject("ExpansionSign_Gated");
            createdObjects.Add(gatedGO);
            gatedGO.AddComponent<BoxCollider2D>();
            var gated = gatedGO.AddComponent<ExpansionSign>();
            gated.expansionData = CreateExpansion(ExpansionCatalogGate.KitchenExpansionID, 0);

            Assert.IsFalse(gated.CanInteract,
                "exp_kitchen no debe ofrecer compra desde el cartel: la compuerta de catálogo es única.");
        }

        [Test]
        public void ExpansionUI_UnlockButton_RespectsRequirementsAndCatalogGate()
        {
            var canvasGO = new GameObject("Canvas_Test", typeof(Canvas));
            createdObjects.Add(canvasGO);

            var modalGO = new GameObject("ExpansionModal_Test", typeof(RectTransform));
            modalGO.transform.SetParent(canvasGO.transform, false);
            createdObjects.Add(modalGO);

            var expUI = modalGO.AddComponent<ExpansionUI>();
            expUI.panelRoot = modalGO;

            var buttonGO = new GameObject("UnlockBtn", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(UnityEngine.UI.Button));
            buttonGO.transform.SetParent(modalGO.transform, false);
            expUI.unlockButton = buttonGO.GetComponent<UnityEngine.UI.Button>();

            expUI.Open(CreateExpansion(ExpansionCatalogGate.KitchenExpansionID, 0));
            Assert.IsFalse(expUI.unlockButton.interactable,
                "La compuerta de catálogo debe mantener desactivado el botón de compra de exp_kitchen.");

            expUI.Open(CreateExpansion("exp_ui_control", 0));
            Assert.IsTrue(expUI.unlockButton.interactable,
                "Una expansión vendible que cumple requisitos debe habilitar el botón de compra.");
        }

        // -------------------------------------------------------------- fachada

        [Test]
        public void Facade_UnlockedExpansionCount_UsesLiveRuntimeStateOverStaleSave()
        {
            Assert.AreEqual(0, save.CurrentSave.unlockedExpansions.Count,
                "El SaveData simulado arranca sin expansiones (aún no sincronizado).");

            var managerGO = new GameObject("ExpansionManager_Facade");
            createdObjects.Add(managerGO);
            var manager = managerGO.AddComponent<ExpansionManager>();
            SetStaticPropertyOrField(typeof(ExpansionManager), "Instance", manager);
            SetPrivateField(manager, "allExpansions", new List<ExpansionSO>(Resources.LoadAll<ExpansionSO>("Expansions")));

            var data = new SaveData();
            data.NormalizeCollections();
            data.unlockedExpansions.Add("exp_crops");
            manager.LoadFromSaveData(data);

            Assert.AreEqual(1, RestaurantFacadeStage.GetUnlockedExpansionCount(),
                "Tras comprar una expansión el estado vivo debe prevalecer sobre el SaveData aún no sincronizado.");
        }

        // -------------------------------------------------------------- helpers

        private static GameObject CreateChild(Transform parent, string name)
        {
            var child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        private ExpansionSO CreateExpansion(string id, int costGold)
        {
            ExpansionSO exp = ScriptableObject.CreateInstance<ExpansionSO>();
            exp.expansionID = id;
            exp.displayName = id;
            exp.requiredRestaurantLevel = 1;
            exp.costGold = costGold;
            exp.requiredMasteryStars = 0;
            exp.rewardXP = 0;
            createdObjects.Add(exp);
            return exp;
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName}.");
            field.SetValue(target, value);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo estático {fieldName}.");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(System.Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField",
                                    BindingFlags.Static | BindingFlags.NonPublic)
                                ?? type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)
                                ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(backing, $"No se encontró el miembro estático {memberName}.");
            backing.SetValue(null, value);
        }

        private static void InvokePrivate(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {methodName}.");
            method.Invoke(target, null);
        }
    }
}
#endif
