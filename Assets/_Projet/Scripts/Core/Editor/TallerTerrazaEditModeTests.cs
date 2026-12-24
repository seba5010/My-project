#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Crafting;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// QA_TALLER_TERRAZA: auditoría en código de las expansiones Taller (exp_crafting)
    /// y Terraza (exp_terrace) en 02_Restaurant (R37), compras/uso de estaciones de
    /// elaboración, persistencia sin duplicación, mesas en terraza + ruta A* y
    /// recarga de partida con ambas expansiones desbloqueadas.
    /// </summary>
    [Category("VDC_EXPANSIONES")]
    public sealed class TallerTerrazaEditModeTests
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

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<RestaurantExpansionRoom> createdRooms = new List<RestaurantExpansionRoom>();
        private readonly List<ApplianceWorkstation> previousAppliances = new List<ApplianceWorkstation>();

        private ExpansionManager previousExpansionManager;
        private EconomyManager previousEconomyManager;
        private ProgressionManager previousProgressionManager;
        private RecipeMasteryManager previousMasteryManager;
        private CameraController2D previousCameraController;
        private GridManager previousGridManager;
        private BuildManager previousBuildManager;
        private CraftingManager previousCraftingManager;
        private InventoryManager previousInventoryManager;
        private SaveManager previousSaveManager;

        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            previousExpansionManager = ExpansionManager.Instance;
            previousEconomyManager = EconomyManager.Instance;
            previousProgressionManager = ProgressionManager.Instance;
            previousMasteryManager = RecipeMasteryManager.Instance;
            previousCameraController = CameraController2D.Instance;
            previousGridManager = GridManager.Instance;
            previousBuildManager = BuildManager.Instance;
            previousCraftingManager = GetStaticField<CraftingManager>(typeof(CraftingManager), "_instance");
            previousInventoryManager = InventoryManager.Instance;
            previousSaveManager = SaveManager.ExistingInstance;

            previousAppliances.Clear();
            previousAppliances.AddRange(ApplianceWorkstation.Active);
            ApplianceWorkstation.Active.Clear();

            SetStaticMember(typeof(ExpansionManager), "Instance", null);
            SetStaticMember(typeof(EconomyManager), "Instance", null);
            SetStaticMember(typeof(ProgressionManager), "Instance", null);
            SetStaticMember(typeof(RecipeMasteryManager), "_instance", null);
            SetStaticMember(typeof(CameraController2D), "Instance", null);
            SetStaticMember(typeof(GridManager), "Instance", null);
            SetStaticMember(typeof(BuildManager), "Instance", null);
            SetStaticMember(typeof(CraftingManager), "_instance", null);
            SetStaticMember(typeof(InventoryManager), "Instance", null);

            GameObject saveGO = Track(new GameObject("MockSaveManager_TallerTerraza"));
            saveGO.SetActive(false);
            mockSave = saveGO.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData();
            mockSave.CurrentSave.NormalizeCollections();
            SetStaticMember(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = createdRooms.Count - 1; i >= 0; i--)
                {
                    if (createdRooms[i] != null)
                    {
                        typeof(RestaurantExpansionRoom)
                            .GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic)
                            ?.Invoke(createdRooms[i], null);
                    }
                }
                createdRooms.Clear();

                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();
            }
            finally
            {
                ApplianceWorkstation.Active.Clear();
                ApplianceWorkstation.Active.AddRange(previousAppliances);
                previousAppliances.Clear();

                SetStaticMember(typeof(ExpansionManager), "Instance", previousExpansionManager);
                SetStaticMember(typeof(EconomyManager), "Instance", previousEconomyManager);
                SetStaticMember(typeof(ProgressionManager), "Instance", previousProgressionManager);
                SetStaticMember(typeof(RecipeMasteryManager), "_instance", previousMasteryManager);
                SetStaticMember(typeof(CameraController2D), "Instance", previousCameraController);
                SetStaticMember(typeof(GridManager), "Instance", previousGridManager);
                SetStaticMember(typeof(BuildManager), "Instance", previousBuildManager);
                SetStaticMember(typeof(CraftingManager), "_instance", previousCraftingManager);
                SetStaticMember(typeof(InventoryManager), "Instance", previousInventoryManager);
                SetStaticMember(typeof(SaveManager), "_instance", previousSaveManager);
            }
        }

        [Test]
        public void Taller_BaseAppliancesRemainAvailable_AndExpCraftingUnlocksRoomAndAStarRoute()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            CreateEconomyManager(1000000);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            GridManager grid = CreateGridManager();
            CameraController2D cam = CreateCameraController();
            ExpansionManager expManager = CreateExpansionManager();

            ExpansionSO expCrafting = Resources.Load<ExpansionSO>("Expansions/exp_crafting");
            Assert.IsNotNull(expCrafting);

            RoomFixture craftingRoom = CreateRoomWithDoorway(
                "exp_crafting",
                new Rect(9f, -2f, 6.5f, 6.5f),
                doorWorldCenter: new Vector3(8.5f, 1.25f, 0f),
                doorSize: new Vector2(1.8f, 2.4f));

            // Sin exp_crafting: los electrodomésticos y estaciones base siguen siendo comprables y usables en la cocina
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_molino"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_juguera"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_cafetera"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_microondas"));
            Assert.IsTrue(BuildManager.CanPurchaseFurniture("station_prensalactea"));

            GameObject jugueraGO = Track(new GameObject("Test_Juguera"));
            CraftingStation juguera = jugueraGO.AddComponent<CraftingStation>();
            juguera.stationType = CraftingStationType.Juguera;
            juguera.gridPosition = new Vector2Int(14, 5);
            Assert.IsTrue(juguera.CanInteract, "La juguera base debe ser interactuable sin requerir exp_crafting.");

            // Antes de comprar exp_crafting: la sala Taller está bloqueada y A* no puede entrar
            Assert.IsFalse(grid.IsAreaUnlocked(26, 12, 1, 1));
            Assert.IsFalse(craftingRoom.room.IsUnlocked);
            Assert.IsTrue(craftingRoom.blocker.activeSelf);
            Assert.IsNull(GridPathfinding.FindPath(new Vector2Int(22, 12), new Vector2Int(26, 12)),
                "Antes de comprar exp_crafting, A* no debe poder entrar al Taller.");

            // Comprar exp_crafting (con 2da confirmación si aplica)
            expManager.UnlockExpansion(expCrafting);
            if (!expManager.IsExpansionUnlocked("exp_crafting"))
            {
                Assert.IsTrue(expManager.UnlockExpansion(expCrafting));
            }

            Assert.IsTrue(craftingRoom.room.IsUnlocked);
            Assert.IsFalse(craftingRoom.blocker.activeSelf);
            Assert.IsTrue(craftingRoom.openDoor.activeSelf);
            Assert.IsTrue(grid.IsAreaUnlocked(26, 12, 1, 1));
            Assert.AreEqual(ZoneType.Crafting, grid.GetZoneAt(26, 12));
            Assert.IsNotNull(GridPathfinding.FindPath(new Vector2Int(22, 12), new Vector2Int(26, 12)),
                "Tras comprar exp_crafting, A* debe poder cruzar el vano hacia el Taller.");
            Assert.GreaterOrEqual(cam.maxBounds.x, 15.5f);
        }

        [Test]
        public void Taller_InProgressCraft_SavesLoadsWithoutDuplication_AndCollectsOnce()
        {
            CreateProgressionManager(level: 10);
            InventoryManager inventory = CreateInventoryManager();
            ExpansionManager expManager = CreateExpansionManager();
            ExpansionSO expCrafting = Resources.Load<ExpansionSO>("Expansions/exp_crafting");
            Assert.IsNotNull(expCrafting);
            expManager.ApplyExpansion(expCrafting, isPurchase: false);

            CraftingManager craftManager = CreateCraftingManager();

            IngredientSO inputIng = ScriptableObject.CreateInstance<IngredientSO>();
            inputIng.hideFlags = HideFlags.DontSave;
            inputIng.ingredientID = "ing_qa_leche";
            inputIng.ingredientName = "Leche QA";
            Track(inputIng);

            IngredientSO outputIng = ScriptableObject.CreateInstance<IngredientSO>();
            outputIng.hideFlags = HideFlags.DontSave;
            outputIng.ingredientID = "ing_qa_queso";
            outputIng.ingredientName = "Queso QA";
            Track(outputIng);

            CraftingRecipeSO recipe = ScriptableObject.CreateInstance<CraftingRecipeSO>();
            recipe.hideFlags = HideFlags.DontSave;
            recipe.craftID = "craft_qa_queso";
            recipe.recipeName = "Queso Artesanal QA";
            recipe.requiredStation = CraftingStationType.PrensaLactea;
            recipe.availableInRecipeBook = true;
            recipe.craftTimeSeconds = 10f;
            recipe.outputKind = CraftOutputKind.Ingredient;
            recipe.resultIngredient = outputIng;
            recipe.resultAmount = 2;
            recipe.requiredPlayerLevel = 1;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = inputIng, amount = 1 }
            };
            Track(recipe);
            craftManager.allCraftRecipes.Add(recipe);

            inventory.AddItem("ing_qa_leche", 2, out _);

            GameObject stationGO = Track(new GameObject("Station_Prensa_SaveTest"));
            CraftingStation station = stationGO.AddComponent<CraftingStation>();
            station.instanceID = "prensa_qa_1";
            station.stationType = CraftingStationType.PrensaLactea;
            station.gridPosition = new Vector2Int(26, 12);
            craftManager.RegisterStation(station);

            Assert.IsTrue(InvokeStartCraftingImmediate(station, recipe));
            station.TickCrafting(4f, DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            Assert.AreEqual(CraftingState.Crafting, station.currentState);
            Assert.AreEqual(4f, station.currentCraftTimer, 0.01f);

            var snapshot = new SaveData();
            snapshot.NormalizeCollections();
            craftManager.PopulateSaveData(snapshot);
            Assert.AreEqual(1, snapshot.craftingStations.Count);
            mockSave.CurrentSave = snapshot;

            // Simular recarga: nueva estación limpia con el mismo instanceID
            craftManager.UnregisterStation(station);
            GameObject reloadedGO = Track(new GameObject("Station_Prensa_Reloaded"));
            CraftingStation reloaded = reloadedGO.AddComponent<CraftingStation>();
            reloaded.instanceID = "prensa_qa_1";
            reloaded.stationType = CraftingStationType.PrensaLactea;
            reloaded.gridPosition = new Vector2Int(26, 12);
            craftManager.RegisterStation(reloaded);

            Assert.AreEqual(CraftingState.Crafting, reloaded.currentState);
            Assert.AreEqual(4f, reloaded.currentCraftTimer, 0.05f);
            Assert.AreEqual(1, mockSave.CurrentSave.craftingStations.Count);

            // Completar y recolectar una sola vez
            reloaded.SpeedUpInstantly();
            Assert.AreEqual(CraftingState.ReadyToCollect, reloaded.currentState);

            int before = inventory.GetItemCount("ing_qa_queso");
            Assert.IsTrue(InvokeCollectCraftedItemImmediate(reloaded));
            Assert.AreEqual(before + 2, inventory.GetItemCount("ing_qa_queso"));
            Assert.AreEqual(CraftingState.Idle, reloaded.currentState);

            // Segundo intento de recolección no debe duplicar
            Assert.IsFalse(InvokeCollectCraftedItemImmediate(reloaded));
            Assert.AreEqual(before + 2, inventory.GetItemCount("ing_qa_queso"));
        }

        [Test]
        public void Terraza_BlocksBeforePurchase_CountsTablesAndOpensAStarRouteAfterPurchase()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            CreateEconomyManager(1000000);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            GridManager grid = CreateGridManager();
            BuildManager build = CreateBuildManager();
            CameraController2D cam = CreateCameraController();
            ExpansionManager expManager = CreateExpansionManager();

            ExpansionSO expTerrace = Resources.Load<ExpansionSO>("Expansions/exp_terrace");
            Assert.IsNotNull(expTerrace);

            RoomFixture terraceRoom = CreateRoomWithDoorway(
                "exp_terrace",
                new Rect(-9f, 6f, 7f, 5.5f),
                doorWorldCenter: new Vector3(-5.5f, 5f, 0f),
                doorSize: new Vector2(2.4f, 2.8f));

            // Antes de comprar: zona bloqueada, ruta A* bloqueada, sin mesas disponibles
            Assert.IsFalse(grid.IsAreaUnlocked(8, 19, 2, 2));
            Assert.IsFalse(terraceRoom.room.IsUnlocked);
            Assert.IsTrue(terraceRoom.blocker.activeSelf);
            Assert.IsNull(GridPathfinding.FindPath(new Vector2Int(10, 14), new Vector2Int(10, 20)),
                "Antes de comprar exp_terrace, A* no debe poder cruzar Wall_Top_Left hacia la terraza.");

            // Comprar exp_terrace
            expManager.UnlockExpansion(expTerrace);
            if (!expManager.IsExpansionUnlocked("exp_terrace"))
            {
                Assert.IsTrue(expManager.UnlockExpansion(expTerrace));
            }

            Assert.IsTrue(terraceRoom.room.IsUnlocked);
            Assert.IsFalse(terraceRoom.blocker.activeSelf);
            Assert.IsTrue(terraceRoom.openDoor.activeSelf);
            Assert.IsTrue(grid.IsAreaUnlocked(8, 19, 2, 2));
            Assert.AreEqual(ZoneType.Terrace, grid.GetZoneAt(8, 19));
            Assert.GreaterOrEqual(cam.maxBounds.y, 11.5f);

            // Colocar mesa y silla en la terraza
            FurnitureSO tableSO = Resources.Load<FurnitureSO>("Furniture/table_terrace_wicker");
            Assert.IsNotNull(tableSO);
            GameObject tableGO = Track(new GameObject("TerraceTable_QA"));
            Table table = tableGO.AddComponent<Table>();
            table.tableNumber = 99;
            table.Setup(tableSO, new Vector2Int(8, 19), 0);

            GameObject chairGO = Track(new GameObject("TerraceChair_QA"));
            Chair chair = chairGO.AddComponent<Chair>();
            chair.gridPosition = new Vector2Int(10, 19);
            chair.isOccupied = false;
            table.chairs.Add(chair);
            build.activeFurniture.Add(table);

            // Debe contar para capacidad del comedor
            Assert.IsTrue(table.HasAvailableChair());
            Assert.AreSame(table, CustomerPartyController.FindBestTableForParty(1));

            // A* debe encontrar ruta interior válida desde comedor (10, 14) hasta la mesa en terraza (8, 19)
            List<Vector2Int> path = GridPathfinding.FindPath(new Vector2Int(10, 14), table);
            Assert.IsNotNull(path, "Los clientes deben tener ruta A* válida hacia una mesa colocada en la terraza.");
            Assert.Greater(path.Count, 0);
            for (int i = 0; i < path.Count; i++)
            {
                Assert.IsTrue(grid.IsCellFreeForCharacter(path[i].x, path[i].y, requireInterior: true),
                    $"La celda {path[i]} de la ruta a la terraza debe ser transitable e interior.");
            }
        }

        [Test]
        public void ReloadSave_WithBothTallerAndTerrazaUnlocked_OpensDoorsUnlocksZonesAndNoDuplicates()
        {
            ChileEconomyPrices.ApplyToLoadedResources();
            CreateEconomyManager(1500000);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            GridManager grid = CreateGridManager();
            ExpansionManager expManager = CreateExpansionManager();

            ExpansionSO expCrafting = Resources.Load<ExpansionSO>("Expansions/exp_crafting");
            ExpansionSO expTerrace = Resources.Load<ExpansionSO>("Expansions/exp_terrace");
            Assert.IsNotNull(expCrafting);
            Assert.IsNotNull(expTerrace);

            expManager.ApplyExpansion(expCrafting, isPurchase: true);
            expManager.ApplyExpansion(expTerrace, isPurchase: true);

            var savedData = new SaveData();
            savedData.NormalizeCollections();
            expManager.PopulateSaveData(savedData);
            mockSave.CurrentSave = savedData;

            // Simular recarga de escena con nuevo ExpansionManager, GridManager, Camera y habitaciones
            UnityEngine.Object.DestroyImmediate(expManager.gameObject);
            UnityEngine.Object.DestroyImmediate(grid.gameObject);
            SetStaticMember(typeof(ExpansionManager), "Instance", null);
            SetStaticMember(typeof(GridManager), "Instance", null);

            GridManager reloadedGrid = CreateGridManager();
            CameraController2D cam = CreateCameraController();
            ExpansionManager reloadedExp = CreateExpansionManager();

            RoomFixture terraceRoom = CreateRoomWithDoorway(
                "exp_terrace",
                new Rect(-9f, 6f, 7f, 5.5f),
                doorWorldCenter: new Vector3(-5.5f, 5f, 0f),
                doorSize: new Vector2(2.4f, 2.8f));
            RoomFixture craftingRoom = CreateRoomWithDoorway(
                "exp_crafting",
                new Rect(9f, -2f, 6.5f, 6.5f),
                doorWorldCenter: new Vector3(8.5f, 1.25f, 0f),
                doorSize: new Vector2(1.8f, 2.4f));

            ExpansionSign terraceSign = CreateSign("ExpansionSign_exp_terrace", expTerrace);
            ExpansionSign craftingSign = CreateSign("ExpansionSign_exp_crafting", expCrafting);

            reloadedExp.LoadFromSaveData(savedData);
            reloadedExp.RegisterSign(terraceSign);
            reloadedExp.RegisterSign(craftingSign);

            Assert.IsTrue(reloadedExp.IsExpansionUnlocked("exp_terrace"));
            Assert.IsTrue(reloadedExp.IsExpansionUnlocked("exp_crafting"));

            Assert.IsTrue(terraceRoom.room.IsUnlocked);
            Assert.IsFalse(terraceRoom.blocker.activeSelf);
            Assert.IsTrue(terraceRoom.openDoor.activeSelf);
            Assert.IsTrue(terraceRoom.trigger.enabled);

            Assert.IsTrue(craftingRoom.room.IsUnlocked);
            Assert.IsFalse(craftingRoom.blocker.activeSelf);
            Assert.IsTrue(craftingRoom.openDoor.activeSelf);
            Assert.IsTrue(craftingRoom.trigger.enabled);

            Assert.IsTrue(reloadedGrid.IsAreaUnlocked(7, 18, 7, 6));
            Assert.AreEqual(ZoneType.Terrace, reloadedGrid.GetZoneAt(8, 19));
            Assert.IsTrue(reloadedGrid.IsAreaUnlocked(25, 10, 7, 7));
            Assert.AreEqual(ZoneType.Crafting, reloadedGrid.GetZoneAt(26, 12));

            Assert.IsNotNull(GridPathfinding.FindPath(new Vector2Int(10, 14), new Vector2Int(10, 20)),
                "Tras recargar partida con exp_terrace, la ruta A* hacia la terraza debe seguir abierta.");
            Assert.IsNotNull(GridPathfinding.FindPath(new Vector2Int(22, 12), new Vector2Int(26, 12)),
                "Tras recargar partida con exp_crafting, la ruta A* hacia el taller debe seguir abierta.");

            Assert.IsFalse(terraceSign.gameObject.activeSelf);
            Assert.IsFalse(craftingSign.gameObject.activeSelf);
            Assert.IsFalse(terraceSign.CanInteract);
            Assert.IsFalse(craftingSign.CanInteract);
            Assert.AreEqual(2, UnityEngine.Object.FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include).Length);

            Assert.GreaterOrEqual(cam.maxBounds.x, 15.5f);
            Assert.GreaterOrEqual(cam.maxBounds.y, 11.5f);
        }

        private struct RoomFixture
        {
            public RestaurantExpansionRoom room;
            public GameObject blocker;
            public GameObject openDoor;
            public BoxCollider2D trigger;
        }

        private RoomFixture CreateRoomWithDoorway(string expansionId, Rect bounds, Vector3 doorWorldCenter, Vector2 doorSize)
        {
            GameObject roomGO = Track(new GameObject("Room_" + expansionId));
            roomGO.transform.position = doorWorldCenter;
            BoxCollider2D trigger = roomGO.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = doorSize;
            trigger.enabled = false;

            GameObject blocker = Track(new GameObject("Blocker_" + expansionId));
            blocker.transform.SetParent(roomGO.transform, false);

            GameObject openDoor = Track(new GameObject("OpenDoor_" + expansionId));
            openDoor.transform.SetParent(roomGO.transform, false);
            openDoor.SetActive(false);

            RestaurantExpansionRoom room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = expansionId;
            room.roomBounds = bounds;
            room.lockedDoorBlocker = blocker;
            room.openDoorVisual = openDoor;
            room.openDoorTrigger = trigger;
            room.ApplyLockState(false, notifyCamera: false);
            typeof(RestaurantExpansionRoom)
                .GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.Invoke(room, null);
            createdRooms.Add(room);

            return new RoomFixture
            {
                room = room,
                blocker = blocker,
                openDoor = openDoor,
                trigger = trigger
            };
        }

        private ExpansionSign CreateSign(string name, ExpansionSO exp)
        {
            GameObject go = Track(new GameObject(name));
            go.AddComponent<BoxCollider2D>().isTrigger = true;
            ExpansionSign sign = go.AddComponent<ExpansionSign>();
            sign.expansionData = exp;
            return sign;
        }

        private GridManager CreateGridManager()
        {
            GameObject go = Track(new GameObject("GridManager_QA"));
            GridManager grid = go.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            grid.InitializeGrid();
            SetStaticMember(typeof(GridManager), "Instance", grid);
            return grid;
        }

        private BuildManager CreateBuildManager()
        {
            GameObject go = Track(new GameObject("BuildManager_QA"));
            BuildManager build = go.AddComponent<BuildManager>();
            SetStaticMember(typeof(BuildManager), "Instance", build);
            return build;
        }

        private ExpansionManager CreateExpansionManager()
        {
            GameObject go = Track(new GameObject("ExpansionManager_QA"));
            ExpansionManager manager = go.AddComponent<ExpansionManager>();
            SetStaticMember(typeof(ExpansionManager), "Instance", manager);
            var loadMethod = typeof(ExpansionManager).GetMethod("LoadAllExpansionDefinitions", BindingFlags.Instance | BindingFlags.NonPublic);
            loadMethod?.Invoke(manager, null);
            var lockMethod = typeof(ExpansionManager).GetMethod("ApplyInitialLockState", BindingFlags.Instance | BindingFlags.NonPublic);
            lockMethod?.Invoke(manager, null);
            return manager;
        }

        private CameraController2D CreateCameraController()
        {
            GameObject go = Track(new GameObject("CameraController_QA"));
            Camera cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            CameraController2D ctrl = go.AddComponent<CameraController2D>();
            ctrl.targetCamera = cam;
            ctrl.dynamicRoomBounds = true;
            ctrl.useCustomBounds = true;
            ctrl.baseMinBounds = new Vector2(-9f, -12f);
            ctrl.baseMaxBounds = new Vector2(9f, 6f);
            ctrl.minBounds = ctrl.baseMinBounds;
            ctrl.maxBounds = ctrl.baseMaxBounds;
            SetStaticMember(typeof(CameraController2D), "Instance", ctrl);
            return ctrl;
        }

        private EconomyManager CreateEconomyManager(int coins)
        {
            GameObject go = Track(new GameObject("EconomyManager_QA"));
            EconomyManager eco = go.AddComponent<EconomyManager>();
            SetStaticMember(typeof(EconomyManager), "Instance", eco);
            eco.RestoreCoinsSnapshot(coins);
            return eco;
        }

        private ProgressionManager CreateProgressionManager(int level)
        {
            GameObject go = Track(new GameObject("ProgressionManager_QA"));
            ProgressionManager prog = go.AddComponent<ProgressionManager>();
            SetStaticMember(typeof(ProgressionManager), "Instance", prog);
            SetPrivateField(prog, "currentLevel", level);
            return prog;
        }

        private RecipeMasteryManager CreateMasteryManager(int stars)
        {
            GameObject go = Track(new GameObject("RecipeMasteryManager_QA"));
            RecipeMasteryManager mastery = go.AddComponent<RecipeMasteryManager>();
            SetStaticMember(typeof(RecipeMasteryManager), "_instance", mastery);
            var field = typeof(RecipeMasteryManager).GetField("records", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field?.GetValue(mastery) is Dictionary<string, RecipeMasteryManager.RecipeMasteryRecord> dict)
            {
                dict["qa_mastery"] = new RecipeMasteryManager.RecipeMasteryRecord
                {
                    recipeID = "qa_mastery",
                    successfulServings = 40,
                    masteryStars = stars
                };
            }
            return mastery;
        }

        private InventoryManager CreateInventoryManager()
        {
            GameObject go = Track(new GameObject("InventoryManager_QA"));
            InventoryManager inv = go.AddComponent<InventoryManager>();
            SetStaticMember(typeof(InventoryManager), "Instance", inv);
            return inv;
        }

        private CraftingManager CreateCraftingManager()
        {
            GameObject go = Track(new GameObject("CraftingManager_QA"));
            CraftingManager cm = go.AddComponent<CraftingManager>();
            SetStaticMember(typeof(CraftingManager), "_instance", cm);
            return cm;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static T GetStaticField<T>(Type type, string memberName) where T : class
        {
            var field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            return field?.GetValue(null) as T;
        }

        private static void SetStaticMember(Type type, string memberName, object value)
        {
            var prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null)
            {
                prop.SetValue(null, value);
                return;
            }
            var field = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            field?.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            field?.SetValue(target, value);
        }

        private static bool InvokeStartCraftingImmediate(CraftingStation station, CraftingRecipeSO recipe)
        {
            var m = typeof(CraftingStation).GetMethod("StartCraftingImmediate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, "CraftingStation.StartCraftingImmediate debe existir.");
            return (bool)m.Invoke(station, new object[] { recipe });
        }

        private static bool InvokeCollectCraftedItemImmediate(CraftingStation station)
        {
            var m = typeof(CraftingStation).GetMethod("CollectCraftedItemImmediate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, "CraftingStation.CollectCraftedItemImmediate debe existir.");
            return (bool)m.Invoke(station, null);
        }
    }
}
#endif
