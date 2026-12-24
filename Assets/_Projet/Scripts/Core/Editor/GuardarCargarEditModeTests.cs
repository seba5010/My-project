#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_GUARDAR_CARGAR: Pruebas EditMode del ciclo guardar/cargar de 02_Restaurant
    /// del lado de los sistemas consumidores, usando un SaveManager simulado en memoria
    /// que nunca escribe el save real y evitando Awake de managers con DontDestroyOnLoad.
    /// </summary>
    [Category("L4_12_QA_GUARDAR_CARGAR")]
    public sealed class GuardarCargarEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public int SaveGameCallCount { get; private set; }
            public int MarkDirtyCallCount { get; private set; }

            public override bool SaveGame()
            {
                SaveGameCallCount++;
                return true;
            }

            public override void RequestSaveSoon(string motivo)
            {
                MarkDirty();
            }

            public override void MarkDirty()
            {
                MarkDirtyCallCount++;
                isSaveDirty = true;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private MockSaveManager mockSave;
        private SaveData activeSaveData;

        [SetUp]
        public void SetUp()
        {
            CleanupAllSingletons();

            activeSaveData = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                hasStartedGame = true,
                starterLayoutInitialized = true
            };
            activeSaveData.NormalizeCollections();

            // Host inactivo: nunca invoca Awake (que llamaría DontDestroyOnLoad).
            var saveGO = CreateInactiveObject("MockSaveManager_QA");
            mockSave = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
            mockSave.CurrentSave = activeSaveData;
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
            }
            finally
            {
                CleanupAllSingletons();
            }
        }

        [Test]
        public void MueblesColocados_RotacionYPosicion_SeRestauranSinDuplicadosAlCargarDosVeces()
        {
            FurnitureSO stoveSO = Resources.Load<FurnitureSO>("Furniture/stove_01");
            if (stoveSO == null) Assert.Ignore("No se encontró Furniture/stove_01 en Resources.");

            var grid = CreateManager<GridManager>("GridManager_QA");
            grid.gridWidth = 30;
            grid.gridHeight = 30;
            grid.cellSize = 1f;
            grid.InitializeGrid();
            grid.UnlockZoneArea(new RectInt(0, 0, 30, 30), ZoneType.Kitchen);

            var build = CreateManager<BuildManager>("BuildManager_QA");
            SetField(build, "furnitureLayoutInitialized", true);

            GridObject placed = build.CreateFunctionalFurniture(stoveSO);
            Assert.IsNotNull(placed, "Debe poder crear el mueble funcional.");
            createdObjects.Add(placed.gameObject);

            placed.instanceID = "stove_qa_rot_90";
            build.activeFurniture.Add(placed);
            placed.Setup(stoveSO, new Vector2Int(10, 2), 90);

            build.PopulateSaveData(activeSaveData);
            Assert.AreEqual(1, activeSaveData.placedFurniture.Count);
            Assert.AreEqual(90, activeSaveData.placedFurniture[0].rotationDegrees);
            Assert.AreEqual(10, activeSaveData.placedFurniture[0].gridX);
            Assert.AreEqual(2, activeSaveData.placedFurniture[0].gridY);

            // Cargar dos veces seguidas el mismo save
            build.RestoreFromSave(activeSaveData);
            build.RestoreFromSave(activeSaveData);

            Assert.AreEqual(1, build.activeFurniture.Count, "Cargar dos veces no debe duplicar muebles.");
            GridObject restored = build.activeFurniture[0];
            Assert.IsNotNull(restored);
            Assert.AreEqual(new Vector2Int(10, 2), restored.gridPosition);
            Assert.AreEqual(90, restored.rotationDegrees);
            Assert.AreEqual("stove_qa_rot_90", restored.instanceID);
            Assert.AreSame(restored, grid.GetCell(10, 2).occupyingObject);
        }

        [Test]
        public void CookingStation_CoccionAMedias_NoPierdeNiDuplicaNiRecobraIngredientes()
        {
            RecipeSO recipe = FindCocinaRecipeWithIngredients();
            if (recipe == null) Assert.Ignore("No se encontró receta de Cocina con ingredientes en Resources/Recipes.");

            var inv = CreateManager<InventoryManager>("InventoryManager_QA");
            InvokeMethod(inv, "OnEnable");

            string ingID = recipe.requiredIngredients[0].ingredient.ingredientID;
            int requiredQty = recipe.requiredIngredients[0].amount;
            int stockAfterCommit = 5;
            activeSaveData.starterItemsGranted = true;
            activeSaveData.inventory.Add(new InventoryItemEntry { itemID = ingID, amount = stockAfterCommit });
            InvokeNotifyLoadGame(activeSaveData);
            Assert.AreEqual(stockAfterCommit, inv.GetItemCount(ingID));

            var stationGO = CreateInactiveObject("CookingStation_QA");
            var station = stationGO.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            station.gridPosition = new Vector2Int(9, 1);
            station.instanceID = "station_qa_midcook";
            station.currentRecipe = recipe;
            station.totalCookTime = 12f;
            station.currentCookTimer = 4.5f;
            station.currentState = StationState.Cooking;
            InvokeMethod(station, "OnEnable");

            CookingStation.PopulateAllStationsSaveData(activeSaveData);
            Assert.AreEqual(1, activeSaveData.activeCookingStations.Count);
            Assert.IsTrue(activeSaveData.activeCookingStations[0].isCooking);
            Assert.AreEqual(4.5f, activeSaveData.activeCookingStations[0].currentTimer, 0.01f);

            // Simular nueva instancia tras recarga y restaurar dos veces seguidas
            station.currentState = StationState.Idle;
            station.currentRecipe = null;
            station.currentCookTimer = 0f;
            station.finishedDish = null;

            station.RestoreStationState(activeSaveData);
            station.RestoreStationState(activeSaveData);

            Assert.AreEqual(StationState.Cooking, station.currentState);
            Assert.AreSame(recipe, station.currentRecipe);
            Assert.AreEqual(4.5f, station.currentCookTimer, 0.5f);
            Assert.IsNull(station.finishedDish, "No debe crear plato duplicado mientras sigue cocinando.");
            Assert.AreEqual(stockAfterCommit, inv.GetItemCount(ingID),
                "Restaurar cocción a medias no debe volver a cobrar ingredientes.");
        }

        [Test]
        public void ExpansionesCompradas_ReabrenPuertasYDesbloqueanAlCargarInclusoCaseInsensitive()
        {
            var grid = CreateManager<GridManager>("GridManager_ExpQA");
            grid.gridWidth = 30;
            grid.gridHeight = 30;
            grid.cellSize = 1f;
            grid.InitializeGrid();

            var expSO = ScriptableObject.CreateInstance<ExpansionSO>();
            createdObjects.Add(expSO);
            expSO.expansionID = "exp_terrace";
            expSO.targetZone = ZoneType.Dining;
            expSO.gridBounds = new RectInt(2, 2, 3, 3);

            var expMgr = CreateManager<ExpansionManager>("ExpansionManager_QA");
            SetField(expMgr, "allExpansions", new List<ExpansionSO> { expSO });
            InvokeMethod(expMgr, "OnEnable");

            var roomCtrlGO = CreateInactiveObject("ExpansionRoomCtrl_QA");
            var roomCtrl = roomCtrlGO.AddComponent<ExpansionRoomController>();
            roomCtrl.expansionId = "exp_terrace";
            roomCtrl.lockedWallBlocker = CreateInactiveObject("LockedBlocker_Ctrl");
            roomCtrl.openDoorVisual = CreateInactiveObject("OpenDoor_Ctrl");
            roomCtrl.lockedWallBlocker.SetActive(true);
            roomCtrl.openDoorVisual.SetActive(false);

            var roomGO = CreateInactiveObject("RestaurantExpRoom_QA");
            var room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_terrace";
            room.lockedDoorBlocker = CreateInactiveObject("LockedBlocker_Room");
            room.openDoorVisual = CreateInactiveObject("OpenDoor_Room");
            room.lockedDoorBlocker.SetActive(true);
            room.openDoorVisual.SetActive(false);

            // Cargar save con expansión desbloqueada (mayúsculas mixtas para validar case-insensitive)
            activeSaveData.unlockedExpansions.Add("EXP_TERRACE");
            InvokeNotifyLoadGame(activeSaveData);
            InvokeNotifyLoadGame(activeSaveData);

            Assert.IsTrue(expMgr.IsExpansionUnlocked("exp_terrace"));
            Assert.IsTrue(roomCtrl.IsUnlocked);
            Assert.IsTrue(roomCtrl.openDoorVisual.activeSelf);
            Assert.IsFalse(roomCtrl.lockedWallBlocker.activeSelf);
            Assert.IsTrue(room.IsUnlocked);
            Assert.IsTrue(room.openDoorVisual.activeSelf);
            Assert.IsFalse(room.lockedDoorBlocker.activeSelf);
            Assert.IsTrue(grid.GetCell(2, 2).isUnlocked);

            // Cargar un segundo save sin la expansión debe volver a cerrar puerta y bloquear grilla
            var emptyExpansionSave = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, hasStartedGame = true };
            emptyExpansionSave.NormalizeCollections();
            mockSave.CurrentSave = emptyExpansionSave;
            InvokeNotifyLoadGame(emptyExpansionSave);

            Assert.IsFalse(expMgr.IsExpansionUnlocked("exp_terrace"));
            Assert.IsFalse(roomCtrl.IsUnlocked);
            Assert.IsFalse(roomCtrl.openDoorVisual.activeSelf);
            Assert.IsTrue(roomCtrl.lockedWallBlocker.activeSelf);
            Assert.IsFalse(room.IsUnlocked);
            Assert.IsFalse(grid.GetCell(2, 2).isUnlocked);
        }

        [Test]
        public void AyudanteContratado_ReapareceUnaSolaVez_AlCargarDosVeces()
        {
            CharacterSO helper = FindValidHelperCharacter();
            if (helper == null) Assert.Ignore("No se encontró CharacterSO válido como ayudante en Resources.");

            var grid = CreateManager<GridManager>("GridManager_WorkerQA");
            grid.gridWidth = 30;
            grid.gridHeight = 30;
            grid.cellSize = 1f;
            grid.InitializeGrid();

            var workerMgr = CreateManager<WorkerManager>("WorkerManager_QA");
            activeSaveData.selectedHelperCharacterID = helper.characterID;
            activeSaveData.helperChefOutfit = helper.HasCompleteOutfit(CharacterOutfit.ChefWhite)
                ? CharacterOutfit.ChefWhite : CharacterOutfit.ChefBlack;

            // Simular carga inicial + recarga doble del mismo save
            InvokeMethod(workerMgr, "OnLoadGame", activeSaveData);
            InvokeMethod(workerMgr, "OnLoadGame", activeSaveData);

            Assert.AreEqual(1, workerMgr.activeWorkers.Count, "No debe duplicar al ayudante al cargar dos veces.");
            WorkerController active = workerMgr.GetActiveHelper(activeSaveData);
            Assert.IsNotNull(active, "El ayudante contratado debe reaparecer al cargar.");
            Assert.AreEqual($"worker_{helper.characterID}", active.workerData.workerID);

            createdObjects.Add(active.gameObject);
        }

        [Test]
        public void RelojDiaYEstadoRestaurante_SeRestauranCoherentemente_AlCargarDosVeces()
        {
            var clock = CreateManager<WorldClockManager>("WorldClockManager_QA");
            InvokeMethod(clock, "OnEnable");

            var operating = CreateManager<RestaurantOperatingManager>("RestaurantOperatingManager_QA");
            InvokeMethod(operating, "OnEnable");

            // Save A: Día 3, 12:30, Abierto
            activeSaveData.gameDay = 3;
            activeSaveData.currentDay = 3;
            activeSaveData.gameTimeMinutes = 750;
            activeSaveData.worldClockInitialized = true;
            activeSaveData.restaurantOpen = true;
            InvokeNotifyLoadGame(activeSaveData);

            Assert.AreEqual(3, clock.DayOfPlaythrough);
            Assert.AreEqual(750, clock.CurrentMinutesOfDay);
            Assert.IsTrue(operating.IsOpen);
            Assert.AreEqual(RestaurantOperatingState.Open, operating.State);

            // Save B: Día 5, 00:00 (medianoche válida), Cerrado (cargar dos veces)
            var saveB = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                hasStartedGame = true,
                gameDay = 5,
                currentDay = 5,
                gameTimeMinutes = 0,
                worldClockInitialized = true,
                restaurantOpen = false
            };
            saveB.NormalizeCollections();
            mockSave.CurrentSave = saveB;
            InvokeNotifyLoadGame(saveB);
            InvokeNotifyLoadGame(saveB);

            Assert.AreEqual(5, clock.DayOfPlaythrough);
            Assert.AreEqual(0, clock.CurrentMinutesOfDay);
            Assert.IsFalse(operating.IsOpen);
            Assert.AreEqual(RestaurantOperatingState.Closed, operating.State);
        }

        [Test]
        public void InventarioYFrio_SeRestauranSinUnidadesDeMasNiDeMenos_AlCargarDosVeces()
        {
            var inv = CreateManager<InventoryManager>("InventoryManager_QA");
            InvokeMethod(inv, "OnEnable");

            var pres = CreateManager<PreservationManager>("PreservationManager_QA");
            InvokeMethod(pres, "OnEnable");

            activeSaveData.starterItemsGranted = true;
            activeSaveData.inventory.Add(new InventoryItemEntry { itemID = "ing_tomate", amount = 7 });
            activeSaveData.coldStorageInventory.Add(new ColdStorageItemEntry
            {
                itemID = "ing_palta",
                amount = 4,
                isFrozen = true,
                freshnessTimerSeconds = 12.5f
            });

            InvokeNotifyLoadGame(activeSaveData);
            InvokeNotifyLoadGame(activeSaveData);

            Assert.AreEqual(7, inv.GetItemCount("ing_tomate"));
            Assert.IsTrue(pres.HasColdItem("ing_palta", frozen: true, amount: 4));
            Assert.IsFalse(pres.HasColdItem("ing_palta", frozen: true, amount: 5));

            pres.SyncToSave();
            Assert.AreEqual(1, activeSaveData.coldStorageInventory.Count);
            Assert.AreEqual(4, activeSaveData.coldStorageInventory[0].amount);
            Assert.AreEqual(1, activeSaveData.inventory.Count);
            Assert.AreEqual(7, activeSaveData.inventory[0].amount);
        }

        private GameObject CreateInactiveObject(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);
            createdObjects.Add(go);
            return go;
        }

        private T CreateManager<T>(string name) where T : MonoBehaviour
        {
            var go = CreateInactiveObject(name);
            var comp = go.AddComponent<T>();
            PropertyInfo prop = typeof(T).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.SetMethod != null)
            {
                prop.SetValue(null, comp);
            }
            return comp;
        }

        private void InvokeNotifyLoadGame(SaveData data)
        {
            InvokeMethod(mockSave, "NotifyLoadGame", data);
        }

        private static RecipeSO FindCocinaRecipeWithIngredients()
        {
            var recipes = Resources.LoadAll<RecipeSO>("Recipes");
            for (int i = 0; i < recipes.Length; i++)
            {
                RecipeSO r = recipes[i];
                if (r != null && ProductionProfiles.CanCook(StationType.Cocina, r.requiredStation)
                    && r.requiredIngredients != null && r.requiredIngredients.Count > 0
                    && r.requiredIngredients[0] != null && r.requiredIngredients[0].ingredient != null)
                {
                    return r;
                }
            }
            return null;
        }

        private static CharacterSO FindValidHelperCharacter()
        {
            var chars = Resources.LoadAll<CharacterSO>("Characters");
            for (int i = 0; i < chars.Length; i++)
            {
                CharacterSO c = chars[i];
                if (c != null && c.selectableAsHelper && !string.IsNullOrWhiteSpace(c.characterID)
                    && (c.HasCompleteOutfit(CharacterOutfit.ChefWhite) || c.HasCompleteOutfit(CharacterOutfit.ChefBlack)))
                {
                    return c;
                }
            }
            return null;
        }

        private static void CleanupAllSingletons()
        {
            DestroyExistingSingleton<SaveManager>("_instance");
            DestroyExistingSingleton<BuildManager>("Instance");
            DestroyExistingSingleton<GridManager>("Instance");
            DestroyExistingSingleton<ExpansionManager>("Instance");
            DestroyExistingSingleton<WorkerManager>("Instance");
            DestroyExistingSingleton<WorldClockManager>("Instance");
            DestroyExistingSingleton<RestaurantOperatingManager>("Instance");
            DestroyExistingSingleton<InventoryManager>("Instance");
            DestroyExistingSingleton<PreservationManager>("Instance");
        }

        private static void DestroyExistingSingleton<T>(string memberName) where T : MonoBehaviour
        {
            MemberInfo[] members = typeof(T).GetMember(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            for (int i = 0; i < members.Length; i++)
            {
                if (members[i] is PropertyInfo prop)
                {
                    var existing = prop.GetValue(null) as MonoBehaviour;
                    if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
                    if (prop.SetMethod != null) prop.SetValue(null, null);
                }
                else if (members[i] is FieldInfo field)
                {
                    var existing = field.GetValue(null) as MonoBehaviour;
                    if (existing != null) UnityEngine.Object.DestroyImmediate(existing.gameObject);
                    field.SetValue(null, null);
                }
            }
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(target, value);
        }

        private static void InvokeMethod(object target, string methodName, params object[] args)
        {
            MethodInfo method = null;
            for (System.Type t = target.GetType(); t != null && method == null; t = t.BaseType)
                method = t.GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.DeclaredOnly);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            method.Invoke(target, args);
        }
    }
}
#endif
