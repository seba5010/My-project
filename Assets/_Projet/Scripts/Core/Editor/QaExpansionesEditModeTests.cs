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
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_EXPANSIONES: cobertura end-to-end del flujo de compra de las 4 expansiones
    /// del restaurante (exp_crops, exp_terrace, exp_crafting, exp_market):
    /// precios chilenos, cobro en EconomyManager, GameEvents.OnExpansionUnlocked,
    /// apertura de puerta interior en RestaurantExpansionRoom, ampliación de CameraController2D,
    /// desbloqueo del horno a leña con exp_crops, recarga de partida y bloqueo ante
    /// saldo insuficiente / doble compra.
    /// </summary>
    [Category("VDC_EXPANSIONES")]
    public sealed class QaExpansionesEditModeTests
    {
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

        private static readonly string[] FourExpansionIds =
        {
            "exp_crops", "exp_terrace", "exp_crafting", "exp_market"
        };

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<MonoBehaviour> enabledBehaviours = new List<MonoBehaviour>();

        private ExpansionManager previousExpansionManager;
        private EconomyManager previousEconomyManager;
        private ProgressionManager previousProgressionManager;
        private RecipeMasteryManager previousMasteryManager;
        private CameraController2D previousCameraController;
        private GridManager previousGridManager;
        private FarmingManager previousFarmingManager;
        private InventoryManager previousInventoryManager;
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

            previousMasteryManager = RecipeMasteryManager.Instance;
            SetStaticMember(typeof(RecipeMasteryManager), "_instance", null);

            previousCameraController = CameraController2D.Instance;
            SetStaticMember(typeof(CameraController2D), "Instance", null);

            previousGridManager = GridManager.Instance;
            SetStaticMember(typeof(GridManager), "Instance", null);

            previousFarmingManager = FarmingManager.Instance;
            SetStaticMember(typeof(FarmingManager), "Instance", null);

            previousInventoryManager = InventoryManager.Instance;
            SetStaticMember(typeof(InventoryManager), "Instance", null);

            previousSaveManager = SaveManager.ExistingInstance;
            saveGO = new GameObject("QaExpansiones_Save");
            mockSave = saveGO.AddComponent<MockSaveManager>();
            mockSave.CurrentSave.NormalizeCollections();
            SetStaticMember(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = enabledBehaviours.Count - 1; i >= 0; i--)
            {
                if (enabledBehaviours[i] != null) InvokeInstanceMethod(enabledBehaviours[i], "OnDisable");
            }
            enabledBehaviours.Clear();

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

            SetStaticMember(typeof(InventoryManager), "Instance", previousInventoryManager);
            previousInventoryManager = null;

            SetStaticMember(typeof(FarmingManager), "Instance", previousFarmingManager);
            previousFarmingManager = null;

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
        public void FourExpansions_AreSellable_AndKeepChileEconomyPrices()
        {
            ChileEconomyPrices.ApplyToLoadedResources();

            var expectedPrices = new Dictionary<string, int>(StringComparer.Ordinal)
            {
                { "exp_crafting", 220300 },
                { "exp_crops", 300000 },
                { "exp_terrace", 359100 },
                { "exp_market", 551600 }
            };

            foreach (string id in FourExpansionIds)
            {
                ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + id);
                Assert.IsNotNull(exp, $"Debe existir Resources/Expansions/{id}.asset.");
                Assert.IsTrue(ExpansionCatalogGate.IsSellable(exp.expansionID),
                    $"{id} debe ser vendible en ExpansionCatalogGate.");
                Assert.AreEqual(expectedPrices[id], exp.costGold,
                    $"{id} debe mantener el precio canónico CLP de ChileEconomyPrices.");
            }
        }

        [Test]
        public void PurchaseFlow_ChargesCoins_FiresEvent_OpensDoor_AndExpandsCamera()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            EconomyManager economy = CreateEconomyManager(400000);
            CreateProgressionManager(level: 5);
            CreateMasteryManager(stars: 12);
            CameraController2D cam = CreateCameraController();
            ExpansionManager expManager = CreateExpansionManager();

            RoomParts roomParts = CreateRoom("exp_crops", new Rect(-16f, -5.5f, 7f, 10f));
            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            Assert.IsNotNull(expCrops);

            ExpansionSign sign = CreateSign("Sign_Crops", expCrops);
            expManager.RegisterSign(sign);
            Assert.IsTrue(sign.CanInteract, "El cartel debe permitir interactuar antes de comprar.");

            int eventCount = 0;
            ExpansionSO eventPayload = null;
            Action<ExpansionSO> handler = e =>
            {
                eventCount++;
                eventPayload = e;
            };
            GameEvents.OnExpansionUnlocked += handler;
            bool unlocked;
            try
            {
                unlocked = expManager.UnlockExpansion(expCrops);
            }
            finally
            {
                GameEvents.OnExpansionUnlocked -= handler;
            }

            Assert.IsTrue(unlocked, "La compra con nivel, maestría y saldo suficientes debe aprobarse.");
            Assert.AreEqual(100000, economy.Coins, "Debe descontar exactamente 300.000 CLP de EconomyManager.");
            Assert.AreEqual(1, eventCount, "GameEvents.OnExpansionUnlocked debe dispararse una vez.");
            Assert.AreSame(expCrops, eventPayload, "El evento debe entregar el ExpansionSO comprado.");

            Assert.IsTrue(roomParts.room.IsUnlocked, "La habitación debe quedar desbloqueada.");
            Assert.IsFalse(roomParts.blocker.activeSelf, "El bloqueador de puerta cerrada debe desactivarse.");
            Assert.IsTrue(roomParts.openDoor.activeSelf, "La puerta interior abierta debe activarse.");
            Assert.IsTrue(roomParts.trigger.enabled, "El trigger de paso de la puerta debe habilitarse.");
            Assert.IsTrue(roomParts.unlockedInterior.activeSelf, "El grupo interior debe activarse.");
            Assert.IsFalse(roomParts.lockedOverlay.activeSelf, "El overlay de bloqueo debe desactivarse.");

            Assert.AreEqual(-16f, cam.minBounds.x, 0.001f, "CameraController2D debe ampliar minBounds.x al oeste.");
            Assert.IsFalse(sign.CanInteract, "El cartel comprado no debe volver a ser interactuable.");
        }

        [Test]
        public void PurchaseFlow_BlocksWithoutEnoughCoins_AndPreventsDoublePurchase()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            EconomyManager economy = CreateEconomyManager(299999);
            CreateProgressionManager(level: 5);
            CreateMasteryManager(stars: 12);
            ExpansionManager expManager = CreateExpansionManager();
            RoomParts roomParts = CreateRoom("exp_crops", new Rect(-16f, -5.5f, 7f, 10f));

            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            Assert.IsNotNull(expCrops);

            Assert.IsFalse(expManager.UnlockExpansion(expCrops),
                "No debe permitir comprar si falta aunque sea 1 CLP.");
            Assert.AreEqual(299999, economy.Coins, "No debe descontar dinero en compra rechazada.");
            Assert.IsFalse(roomParts.room.IsUnlocked, "La puerta debe seguir cerrada sin saldo.");

            economy.RestoreCoinsSnapshot(700000);
            Assert.IsTrue(expManager.UnlockExpansion(expCrops), "La primera compra con saldo debe funcionar.");
            Assert.AreEqual(400000, economy.Coins, "Debe cobrar exactamente una vez.");

            Assert.IsFalse(expManager.UnlockExpansion(expCrops),
                "Un segundo toque/llamada sobre la misma expansión no debe volver a comprar ni cobrar.");
            Assert.AreEqual(400000, economy.Coins, "El saldo no debe cambiar tras intento duplicado.");
        }

        [Test]
        public void WoodFiredOven_UnlocksOnlyWithExpCrops()
        {
            CreateEconomyManager(1000000);
            CreateProgressionManager(level: 5);
            CreateMasteryManager(stars: 12);
            ExpansionManager expManager = CreateExpansionManager();

            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno"),
                "Sin expansiones, el horno a leña debe estar bloqueado.");
            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno_stone"),
                "Sin expansiones, el horno de piedra debe estar bloqueado.");

            ExpansionSO expTerrace = Resources.Load<ExpansionSO>("Expansions/exp_terrace");
            Assert.IsNotNull(expTerrace);
            Assert.IsTrue(expManager.UnlockExpansion(expTerrace));

            Assert.IsFalse(BuildManager.CanPurchaseFurniture("station_horno"),
                "Comprar otra expansión (exp_terrace) no debe desbloquear el horno a leña.");

            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            Assert.IsNotNull(expCrops);
            Assert.IsTrue(expManager.UnlockExpansion(expCrops));

            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno"),
                "El horno a leña debe desbloquearse al comprar exp_crops.");
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno_stone"),
                "La variante de horno de piedra debe desbloquearse al comprar exp_crops.");
        }

        [Test]
        public void ReloadSave_PreservesUnlockedExpansions_OpenDoors_CameraBounds_AndOven()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            CreateEconomyManager(1200000);
            CreateProgressionManager(level: 5);
            CreateMasteryManager(stars: 12);
            ExpansionManager expManager = CreateExpansionManager();

            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            ExpansionSO expMarket = Resources.Load<ExpansionSO>("Expansions/exp_market");
            Assert.IsNotNull(expCrops);
            Assert.IsNotNull(expMarket);

            Assert.IsTrue(expManager.UnlockExpansion(expCrops));
            Assert.IsTrue(expManager.UnlockExpansion(expMarket));

            var savedData = new SaveData();
            savedData.NormalizeCollections();
            expManager.PopulateSaveData(savedData);

            // Simular recarga de escena: destruir instancias previas y reconstruir desde cero.
            UnityEngine.Object.DestroyImmediate(expManager.gameObject);
            SetStaticMember(typeof(ExpansionManager), "Instance", null);

            CameraController2D cam = CreateCameraController();
            ExpansionManager reloadedManager = CreateExpansionManager();
            RoomParts cropsRoom = CreateRoom("exp_crops", new Rect(-16f, -5.5f, 7f, 10f));
            RoomParts marketRoom = CreateRoom("exp_market", new Rect(9f, -11.5f, 6.5f, 9f));
            RoomParts terraceRoom = CreateRoom("exp_terrace", new Rect(-9f, 6f, 7f, 5.5f));
            ExpansionSign cropsSign = CreateSign("Sign_Crops_Reload", expCrops);
            ExpansionSign marketSign = CreateSign("Sign_Market_Reload", expMarket);

            reloadedManager.LoadFromSaveData(savedData);
            reloadedManager.RegisterSign(cropsSign);
            reloadedManager.RegisterSign(marketSign);

            Assert.IsTrue(reloadedManager.IsExpansionUnlocked("exp_crops"));
            Assert.IsTrue(reloadedManager.IsExpansionUnlocked("exp_market"));
            Assert.IsFalse(reloadedManager.IsExpansionUnlocked("exp_terrace"));

            Assert.IsTrue(cropsRoom.room.IsUnlocked);
            Assert.IsFalse(cropsRoom.blocker.activeSelf);
            Assert.IsTrue(cropsRoom.openDoor.activeSelf);
            Assert.IsTrue(cropsRoom.trigger.enabled);

            Assert.IsTrue(marketRoom.room.IsUnlocked);
            Assert.IsFalse(marketRoom.blocker.activeSelf);
            Assert.IsTrue(marketRoom.openDoor.activeSelf);
            Assert.IsTrue(marketRoom.trigger.enabled);

            Assert.IsFalse(terraceRoom.room.IsUnlocked);
            Assert.IsTrue(terraceRoom.blocker.activeSelf);

            Assert.AreEqual(-16f, cam.minBounds.x, 0.001f);
            Assert.AreEqual(15.5f, cam.maxBounds.x, 0.001f);

            Assert.IsFalse(cropsSign.gameObject.activeSelf);
            Assert.IsFalse(marketSign.gameObject.activeSelf);
            Assert.IsFalse(cropsSign.CanInteract);
            Assert.IsFalse(marketSign.CanInteract);

            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_horno"),
                "Tras recargar partida con exp_crops, el horno a leña debe seguir desbloqueado.");
        }

        [Test]
        public void AllFourExpansions_PurchaseAndExpandBounds_Sequentially()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            EconomyManager economy = CreateEconomyManager(2000000);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            CameraController2D cam = CreateCameraController();
            ExpansionManager expManager = CreateExpansionManager();

            var roomDefs = new[]
            {
                (id: "exp_crops", bounds: new Rect(-16f, -5.5f, 7f, 10f)),
                (id: "exp_terrace", bounds: new Rect(-9f, 6f, 7f, 5.5f)),
                (id: "exp_crafting", bounds: new Rect(9f, -2f, 6.5f, 6.5f)),
                (id: "exp_market", bounds: new Rect(9f, -11.5f, 6.5f, 9f))
            };

            var rooms = new List<RoomParts>();
            var signs = new List<ExpansionSign>();
            foreach (var def in roomDefs)
            {
                ExpansionSO so = Resources.Load<ExpansionSO>("Expansions/" + def.id);
                Assert.IsNotNull(so);
                rooms.Add(CreateRoom(def.id, def.bounds));
                ExpansionSign sign = CreateSign("Sign_" + def.id, so);
                expManager.RegisterSign(sign);
                signs.Add(sign);
            }

            int expectedCoins = 2000000;
            for (int i = 0; i < roomDefs.Length; i++)
            {
                ExpansionSO so = Resources.Load<ExpansionSO>("Expansions/" + roomDefs[i].id);
                int events = 0;
                Action<ExpansionSO> handler = _ => events++;
                GameEvents.OnExpansionUnlocked += handler;
                bool ok;
                try
                {
                    ok = expManager.UnlockExpansion(so);
                }
                finally
                {
                    GameEvents.OnExpansionUnlocked -= handler;
                }

                expectedCoins -= so.costGold;
                Assert.IsTrue(ok, $"Debe aprobarse la compra de {so.expansionID}.");
                Assert.AreEqual(expectedCoins, economy.Coins, $"Debe cobrar una sola vez por {so.expansionID}.");
                Assert.AreEqual(1, events, $"OnExpansionUnlocked debe dispararse una vez para {so.expansionID}.");
                Assert.IsTrue(rooms[i].room.IsUnlocked, $"{so.expansionID}: la sala debe abrirse.");
                Assert.IsFalse(rooms[i].blocker.activeSelf, $"{so.expansionID}: bloqueador debe desactivarse.");
                Assert.IsTrue(rooms[i].openDoor.activeSelf, $"{so.expansionID}: puerta abierta debe activarse.");
                Assert.IsFalse(signs[i].CanInteract, $"{so.expansionID}: cartel no debe seguir interactuable.");
            }

            Assert.AreEqual(-16f, cam.minBounds.x, 0.001f);
            Assert.AreEqual(15.5f, cam.maxBounds.x, 0.001f);
            Assert.AreEqual(11.5f, cam.maxBounds.y, 0.001f);
        }

        [Test]
        public void HuertoSixPlots_BlockedBeforePurchase_AndAllSixWorkAfterUnlockingExpCrops()
        {
            CreateEconomyManager(500000);
            CreateProgressionManager(level: 5);
            CreateMasteryManager(stars: 12);
            ExpansionManager expManager = CreateExpansionManager();

            var farmingGO = new GameObject("QaExpansiones_Farming");
            createdObjects.Add(farmingGO);
            var farming = farmingGO.AddComponent<FarmingManager>();
            SetStaticMember(typeof(FarmingManager), "Instance", farming);

            var invGO = new GameObject("QaExpansiones_Inventory");
            createdObjects.Add(invGO);
            var inventory = invGO.AddComponent<InventoryManager>();
            SetStaticMember(typeof(InventoryManager), "Instance", inventory);
            InvokeInstanceMethod(inventory, "Awake");
            InvokeInstanceMethod(inventory, "Start");

            IngredientSO ingredient = ScriptableObject.CreateInstance<IngredientSO>();
            ingredient.ingredientID = "ing_qa_tomate";
            ingredient.ingredientName = "Tomate QA";
            createdObjects.Add(ingredient);

            CropSO crop = ScriptableObject.CreateInstance<CropSO>();
            crop.cropID = "crop_qa_tomate";
            crop.cropName = "Tomate QA";
            crop.harvestIngredient = ingredient;
            crop.harvestAmount = 2;
            crop.seedCost = 0;
            crop.totalGrowthTimeSeconds = 10f;
            createdObjects.Add(crop);

            var plots = new CropPlot[6];
            for (int i = 0; i < 6; i++)
            {
                var plotGO = new GameObject($"QaCropPlot_{i}");
                createdObjects.Add(plotGO);
                var plot = plotGO.AddComponent<CropPlot>();
                plot.plotIndex = i;
                InvokeInstanceMethod(plot, "Start");
                plots[i] = plot;

                Assert.IsFalse(plot.CanInteract, $"Parcela {i} debe estar bloqueada antes de comprar exp_crops.");
                Assert.IsFalse(plot.Plant(crop), $"Parcela {i} no debe permitir sembrar antes de comprar exp_crops.");
            }

            Assert.AreEqual(6, farming.activePlots.Count, "Las 6 parcelas deben quedar registradas en FarmingManager.");

            ExpansionSO expCrops = Resources.Load<ExpansionSO>("Expansions/exp_crops");
            Assert.IsNotNull(expCrops);
            Assert.IsTrue(expManager.UnlockExpansion(expCrops));

            long futureNow = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 30L;
            for (int i = 0; i < 6; i++)
            {
                Assert.IsTrue(plots[i].CanInteract, $"Parcela {i} debe ser interactuable tras comprar exp_crops.");
                Assert.IsTrue(plots[i].Plant(crop), $"Parcela {i} debe permitir sembrar tras comprar exp_crops.");
                Assert.AreEqual(PlotState.Growing, plots[i].currentState);

                plots[i].TickGrowth(futureNow);
                Assert.AreEqual(PlotState.ReadyToHarvest, plots[i].currentState, $"Parcela {i} debe madurar.");

                plots[i].Harvest();
                Assert.AreEqual(PlotState.Empty, plots[i].currentState, $"Parcela {i} debe quedar vacía tras cosechar.");
            }

            Assert.AreEqual(12, inventory.GetItemCount("ing_qa_tomate"),
                "Las 6 parcelas deben cosechar 2 unidades cada una (12 total).");
        }

        [Test]
        public void ExpansionSignsAndUI_HaveTitlesR17Sprites_AndFontsAtLeast14Pt()
        {
            CreateEconomyManager(1000000);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            CreateExpansionManager();

            var expectedSpriteNames = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                { "exp_crops", "sign_expansion_crops" },
                { "exp_terrace", "sign_expansion_terrace" },
                { "exp_crafting", "sign_expansion_crafting" },
                { "exp_market", "sign_expansion_market" }
            };

            var canvasGO = new GameObject("QaExpansiones_Canvas", typeof(Canvas));
            createdObjects.Add(canvasGO);

            var modalGO = new GameObject("QaExpansiones_Modal", typeof(RectTransform));
            modalGO.transform.SetParent(canvasGO.transform, false);
            createdObjects.Add(modalGO);

            var expUI = modalGO.AddComponent<ExpansionUI>();
            expUI.panelRoot = modalGO;
            expUI.titleText = CreateUiText(modalGO.transform, "Title");
            expUI.descriptionText = CreateUiText(modalGO.transform, "Description");
            expUI.levelRequirementText = CreateUiText(modalGO.transform, "LevelReq");
            expUI.costText = CreateUiText(modalGO.transform, "Cost");
            expUI.xpRewardText = CreateUiText(modalGO.transform, "XPReward");

            var unlockBtnGO = new GameObject("UnlockBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            unlockBtnGO.transform.SetParent(modalGO.transform, false);
            expUI.unlockButton = unlockBtnGO.GetComponent<Button>();
            expUI.unlockButtonText = CreateUiText(unlockBtnGO.transform, "BtnText");

            InvokeInstanceMethod(expUI, "Awake");
            Text closeBtnText = expUI.closeButton != null ? expUI.closeButton.GetComponentInChildren<Text>() : null;
            Assert.IsNotNull(closeBtnText, "ExpansionUI debe tener botón de cierre con texto.");
            Assert.GreaterOrEqual(closeBtnText.fontSize, 14, "El texto del botón de cierre debe ser >= 14 pt.");

            foreach (string id in FourExpansionIds)
            {
                ExpansionSO exp = Resources.Load<ExpansionSO>("Expansions/" + id);
                Assert.IsNotNull(exp);
                Assert.IsFalse(string.IsNullOrWhiteSpace(exp.displayName), $"{id}: título no puede estar en blanco.");
                Assert.IsFalse(string.IsNullOrWhiteSpace(exp.description), $"{id}: descripción no puede estar en blanco.");

                Sprite sprite = Resources.Load<Sprite>("Construction/" + expectedSpriteNames[id]);
                Assert.IsNotNull(sprite, $"R17: debe existir Resources/Construction/{expectedSpriteNames[id]}.png.");
                Assert.AreEqual(56, sprite.texture.width, $"R17: {expectedSpriteNames[id]} debe tener 56 px de ancho.");
                Assert.AreEqual(48, sprite.texture.height, $"R17: {expectedSpriteNames[id]} debe tener 48 px de alto.");

                ExpansionSign sign = CreateSign("Sign_R17_" + id, exp);
                Assert.IsTrue(sign.InteractionPrompt.Contains(exp.displayName),
                    $"{id}: InteractionPrompt debe incluir el título de la expansión.");

                expUI.Open(exp);
                Assert.IsFalse(string.IsNullOrWhiteSpace(expUI.titleText.text));
                Assert.GreaterOrEqual(expUI.titleText.fontSize, 14, $"{id}: titleText >= 14 pt.");
                Assert.GreaterOrEqual(expUI.descriptionText.fontSize, 14, $"{id}: descriptionText >= 14 pt.");
                Assert.GreaterOrEqual(expUI.levelRequirementText.fontSize, 14, $"{id}: levelRequirementText >= 14 pt.");
                Assert.GreaterOrEqual(expUI.costText.fontSize, 14, $"{id}: costText >= 14 pt.");
                Assert.GreaterOrEqual(expUI.xpRewardText.fontSize, 14, $"{id}: xpRewardText >= 14 pt.");
                Assert.GreaterOrEqual(expUI.unlockButtonText.fontSize, 14, $"{id}: unlockButtonText >= 14 pt.");
                expUI.Close();
            }
        }

        private static Text CreateUiText(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private struct RoomParts
        {
            public RestaurantExpansionRoom room;
            public GameObject blocker;
            public GameObject openDoor;
            public BoxCollider2D trigger;
            public GameObject lockedOverlay;
            public GameObject unlockedInterior;
        }

        private EconomyManager CreateEconomyManager(int initialCoins)
        {
            var go = new GameObject("QaExpansiones_Economy");
            createdObjects.Add(go);
            var economy = go.AddComponent<EconomyManager>();
            SetStaticMember(typeof(EconomyManager), "Instance", economy);
            economy.RestoreCoinsSnapshot(initialCoins);
            return economy;
        }

        private ProgressionManager CreateProgressionManager(int level)
        {
            var go = new GameObject("QaExpansiones_Progression");
            createdObjects.Add(go);
            var prog = go.AddComponent<ProgressionManager>();
            SetStaticMember(typeof(ProgressionManager), "Instance", prog);
            SetInstanceField(prog, "currentLevel", level);
            return prog;
        }

        private RecipeMasteryManager CreateMasteryManager(int stars)
        {
            var go = new GameObject("QaExpansiones_Mastery");
            createdObjects.Add(go);
            var mastery = go.AddComponent<RecipeMasteryManager>();
            SetStaticMember(typeof(RecipeMasteryManager), "_instance", mastery);

            var data = new SaveData();
            data.NormalizeCollections();
            int remainingStars = stars;
            int recipeIndex = 0;
            while (remainingStars > 0)
            {
                int entryStars = Mathf.Min(5, remainingStars);
                int servings = RecipeMasteryManager.CumulativeThresholds[entryStars];
                data.recipeMastery.Add(new RecipeMasteryEntry
                {
                    recipeID = $"rec_test_mastery_{recipeIndex}",
                    successfulServings = servings,
                    masteryStars = entryStars
                });
                remainingStars -= entryStars;
                recipeIndex++;
            }
            mastery.LoadFromSaveData(data);
            return mastery;
        }

        private CameraController2D CreateCameraController()
        {
            var go = new GameObject("QaExpansiones_Camera");
            createdObjects.Add(go);
            go.AddComponent<Camera>().orthographic = true;
            var cam = go.AddComponent<CameraController2D>();
            cam.dynamicRoomBounds = true;
            cam.useCustomBounds = true;
            cam.baseMinBounds = new Vector2(-9f, -12f);
            cam.baseMaxBounds = new Vector2(9f, 6f);
            cam.minBounds = cam.baseMinBounds;
            cam.maxBounds = cam.baseMaxBounds;
            SetStaticMember(typeof(CameraController2D), "Instance", cam);
            InvokeInstanceMethod(cam, "OnEnable");
            enabledBehaviours.Add(cam);
            return cam;
        }

        private ExpansionManager CreateExpansionManager()
        {
            var go = new GameObject("QaExpansiones_Manager");
            createdObjects.Add(go);
            var manager = go.AddComponent<ExpansionManager>();
            SetStaticMember(typeof(ExpansionManager), "Instance", manager);
            SetInstanceField(manager, "allExpansions", new List<ExpansionSO>(Resources.LoadAll<ExpansionSO>("Expansions")));
            return manager;
        }

        private RoomParts CreateRoom(string expansionId, Rect bounds)
        {
            var roomGO = new GameObject("Room_" + expansionId);
            createdObjects.Add(roomGO);

            var blocker = new GameObject("LockedDoorBlocker");
            blocker.transform.SetParent(roomGO.transform, false);

            var openDoor = new GameObject("OpenDoorVisual");
            openDoor.transform.SetParent(roomGO.transform, false);

            var triggerGO = new GameObject("OpenDoorTrigger");
            triggerGO.transform.SetParent(roomGO.transform, false);
            var trigger = triggerGO.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;

            var lockedOverlay = new GameObject("LockedOverlay");
            lockedOverlay.transform.SetParent(roomGO.transform, false);

            var unlockedInterior = new GameObject("UnlockedInterior");
            unlockedInterior.transform.SetParent(roomGO.transform, false);

            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = expansionId;
            room.roomBounds = bounds;
            room.lockedDoorBlocker = blocker;
            room.openDoorVisual = openDoor;
            room.openDoorTrigger = trigger;
            room.lockedInteriorOverlay = lockedOverlay;
            room.unlockedInteriorGroup = unlockedInterior;
            room.ApplyLockState(false, notifyCamera: false);
            InvokeInstanceMethod(room, "OnEnable");
            enabledBehaviours.Add(room);

            return new RoomParts
            {
                room = room,
                blocker = blocker,
                openDoor = openDoor,
                trigger = trigger,
                lockedOverlay = lockedOverlay,
                unlockedInterior = unlockedInterior
            };
        }

        private ExpansionSign CreateSign(string name, ExpansionSO data)
        {
            var go = new GameObject(name);
            createdObjects.Add(go);
            go.AddComponent<BoxCollider2D>();
            var sign = go.AddComponent<ExpansionSign>();
            sign.expansionData = data;
            return sign;
        }

        private static void InvokeInstanceMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método de instancia {methodName} en {target.GetType().Name}.");
            method.Invoke(target, null);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo de instancia {fieldName}.");
            field.SetValue(target, value);
        }

        private static void SetStaticMember(Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName,
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            FieldInfo field = type.GetField($"<{memberName}>k__BackingField",
                                  BindingFlags.Static | BindingFlags.NonPublic)
                              ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el miembro estático {memberName} en {type.Name}.");
            field.SetValue(null, value);
        }
    }
}
#endif
