#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_AYUDANTE_IA: verifica los invariantes de sección 4.5 y regla R19 de AGENTS.md
    /// sobre WorkerController, WorkerManager, StaffMenuUI y KitchenActor.
    /// </summary>
    public sealed class AyudanteIaEditModeTests
    {
        private sealed class MemorySave : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData();
            public override SaveData SaveData => CurrentSave;
            public override void MarkDirty() => isSaveDirty = true;
        }

        private const BindingFlags AnyStatic = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();

        private MemorySave save;
        private WorkerManager workerManager;
        private GridManager gridManager;

        [SetUp]
        public void SetUp()
        {
            DestroyExistingSingletons();

            SetStatic(typeof(RuntimeLifecycle), "quitting", false);
            SetStatic(typeof(SaveManager), "_applicationQuitting", false);
            SetStatic(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles), false);

            save = CreateComponent<MemorySave>("MemorySave_QA");
            SetStatic(typeof(SaveManager), "_instance", save);

            gridManager = CreateComponent<GridManager>("GridManager_QA");
            InvokeLifecycle(gridManager, "Awake");
            gridManager.InitializeGrid();

            workerManager = CreateComponent<WorkerManager>("WorkerManager_QA");
            InvokeLifecycle(workerManager, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (workerManager != null)
                {
                    workerManager.ReconcileHelper(new SaveData());
                }
            }
            finally
            {
                try
                {
                    for (int i = created.Count - 1; i >= 0; i--)
                    {
                        if (created[i] != null)
                        {
                            UnityEngine.Object.DestroyImmediate(created[i]);
                        }
                    }
                    created.Clear();
                }
                finally
                {
                    CookingStation.allActiveStations.Clear();
                    KitchenActor.ActiveActors.Clear();

                    foreach (KeyValuePair<FieldInfo, object> pair in previousStatics)
                    {
                        pair.Key.SetValue(null, pair.Value);
                    }
                    previousStatics.Clear();
                }
            }
        }

        private void DestroyExistingSingletons()
        {
            DestroySingletonComponent(SaveManager.ExistingInstance);
            DestroySingletonComponent(WorkerManager.Instance);
            DestroySingletonComponent(CustomerManager.Instance);
            DestroySingletonComponent(GridManager.Instance);
            DestroySingletonComponent(DeliveryCounter.Instance);
            DestroySingletonComponent(BuildManager.Instance);
            DestroySingletonComponent(InventoryManager.Instance);
            DestroySingletonComponent(RecipeManager.Instance);
            DestroySingletonComponent(PreservationManager.Instance);
            DestroySingletonComponent(StaffMenuUI.Instance);
        }

        private static void DestroySingletonComponent(Component existing)
        {
            if (existing != null && existing.gameObject != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
        }

        private T CreateComponent<T>(string name) where T : Component
        {
            GameObject go = new GameObject(name);
            created.Add(go);
            return go.AddComponent<T>();
        }

        private T TrackAsset<T>(T asset) where T : UnityEngine.Object
        {
            created.Add(asset);
            return asset;
        }

        private void SetStatic(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, AnyStatic);
            if (field == null) return;
            if (!previousStatics.ContainsKey(field))
            {
                previousStatics[field] = field.GetValue(null);
            }
            field.SetValue(null, value);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, AnyInstance);
            Assert.IsNotNull(method, $"Método no encontrado: {target.GetType().Name}.{methodName}");
            method.Invoke(target, null);
        }

        private static List<CharacterSO> LoadEligibleFriends()
        {
            List<string> ids = CharacterCatalog.GetIds(CharacterFilter.Helper);
            var result = new List<CharacterSO>();
            for (int i = 0; i < ids.Count; i++)
            {
                CharacterSO ch = CharacterCatalog.Load(ids[i]);
                if (ch != null && ch.selectableAsHelper && ch.canAppearAsCustomer &&
                    (ch.HasCompleteOutfit(CharacterOutfit.ChefWhite) || ch.HasCompleteOutfit(CharacterOutfit.ChefBlack)))
                {
                    result.Add(ch);
                }
            }
            return result;
        }

        private static CharacterOutfit PickValidChefOutfit(CharacterSO ch)
        {
            if (ch.HasCompleteOutfit(CharacterOutfit.ChefWhite)) return CharacterOutfit.ChefWhite;
            return CharacterOutfit.ChefBlack;
        }

        [Test]
        public void SinAyudanteContratado_NoSeInstanciaNingunNpcEnCocina()
        {
            save.CurrentSave.selectedHelperCharacterID = "";
            workerManager.ReconcileHelper(save.CurrentSave);

            WorkerSO dummySO = TrackAsset(ScriptableObject.CreateInstance<WorkerSO>());
            dummySO.workerID = "worker_tomas";
            workerManager.SpawnWorker(dummySO, new Vector2Int(16, 4));

            Assert.AreEqual(0, workerManager.activeWorkers.Count);
            Assert.IsNull(workerManager.GetActiveHelper(save.CurrentSave));
            Assert.AreEqual(0, UnityEngine.Object.FindObjectsByType<WorkerController>().Length);
        }

        [Test]
        public void AyudanteSiempreEsFriend_NuncaDummyNiMonoTomas()
        {
            List<CharacterSO> friends = LoadEligibleFriends();
            Assert.GreaterOrEqual(friends.Count, 1, "Debe existir al menos un Friend elegible en Resources/Characters.");

            // Ningún Friend elegible debe ser el mono Tomás ni un dummy.
            foreach (CharacterSO ch in friends)
            {
                StringAssert.DoesNotContain("tomas", ch.characterID.ToLowerInvariant());
                StringAssert.DoesNotContain("dummy", ch.characterID.ToLowerInvariant());
            }

            // Un ID inválido o del mono no debe resolver ni instanciar ayudante.
            save.CurrentSave.selectedHelperCharacterID = "worker_tomas";
            workerManager.ReconcileHelper(save.CurrentSave);
            Assert.IsNull(save.CurrentSave.ResolveHelper());
            Assert.AreEqual(0, workerManager.activeWorkers.Count);

            // Al asignar un Friend real, se instancia exactamente ese personaje.
            CharacterSO friend = friends[0];
            save.CurrentSave.selectedHelperCharacterID = friend.characterID;
            save.CurrentSave.helperChefOutfit = PickValidChefOutfit(friend);
            workerManager.ReconcileHelper(save.CurrentSave);

            WorkerController active = workerManager.GetActiveHelper(save.CurrentSave);
            Assert.IsNotNull(active);
            Assert.AreEqual($"worker_{friend.characterID}", active.workerData.workerID);
            CharacterAppearanceController appearance = active.GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearance);
            Assert.AreEqual(friend, appearance.CurrentCharacter);
        }

        [Test]
        public void AyudanteYJugadorSalenDelPoolDeClientes_YAlCambiarAyudanteElAnteriorVuelveASerCliente()
        {
            List<CharacterSO> friends = LoadEligibleFriends();
            if (friends.Count < 3)
            {
                Assert.Ignore("Se requieren al menos 3 Friends elegibles para probar relevo en pool de clientes.");
                return;
            }

            CustomerManager customerManager = CreateComponent<CustomerManager>("CustomerManager_QA");
            InvokeLifecycle(customerManager, "Awake");
            customerManager.availableFriends = new List<CharacterSO>(friends);

            CharacterSO playerFriend = friends[0];
            CharacterSO helperA = friends[1];
            CharacterSO helperB = friends[2];

            save.CurrentSave.selectedPlayerCharacterID = playerFriend.characterID;
            save.CurrentSave.selectedHelperCharacterID = helperA.characterID;

            MethodInfo getEligible = typeof(CustomerManager).GetMethod("GetEligibleFriends", AnyInstance);
            Assert.IsNotNull(getEligible);

            var poolBefore = (List<CharacterSO>)getEligible.Invoke(customerManager, null);
            Assert.IsFalse(poolBefore.Exists(c => c.characterID == playerFriend.characterID), "Jugador no debe estar en pool de clientes.");
            Assert.IsFalse(poolBefore.Exists(c => c.characterID == helperA.characterID), "Ayudante A no debe estar en pool de clientes.");
            Assert.IsTrue(poolBefore.Exists(c => c.characterID == helperB.characterID), "Friend B debe estar en pool de clientes.");

            // Relevo de ayudante: helperA -> helperB
            save.CurrentSave.selectedHelperCharacterID = helperB.characterID;
            var poolAfter = (List<CharacterSO>)getEligible.Invoke(customerManager, null);
            Assert.IsFalse(poolAfter.Exists(c => c.characterID == playerFriend.characterID), "Jugador sigue fuera del pool.");
            Assert.IsFalse(poolAfter.Exists(c => c.characterID == helperB.characterID), "Nuevo ayudante B sale del pool.");
            Assert.IsTrue(poolAfter.Exists(c => c.characterID == helperA.characterID), "Antiguo ayudante A vuelve a ser cliente elegible.");
        }

        [Test]
        public void ReleaseReservations_LimpiaCleaningYOrderTaking_YLlamaKitchenActorCancelTask()
        {
            WorkerController worker = CreateComponent<WorkerController>("Worker_QA");
            InvokeLifecycle(worker, "Awake");
            worker.transform.position = gridManager.GridToWorld(new Vector2Int(13, 3));
            worker.idleGridPos = new Vector2Int(13, 3);

            KitchenActor actor = worker.GetComponent<KitchenActor>();
            Assert.IsNotNull(actor);
            InvokeLifecycle(actor, "Awake");
            InvokeLifecycle(actor, "OnEnable");

            Table table = CreateComponent<Table>("Table_QA");
            table.gridPosition = new Vector2Int(13, 4);
            table.tableState = TableState.Cleaning;
            table.isCleaningReserved = true;
            table.isOrderTakingReserved = true;
            typeof(WorkerController).GetField("currentlyReservedTable", AnyInstance).SetValue(worker, table);

            // También simular tarea activa en KitchenActor sobre una estación.
            RecipeManager recipeManager = CreateComponent<RecipeManager>("RecipeManager_QA");
            InvokeLifecycle(recipeManager, "Awake");
            InventoryManager inventoryManager = CreateComponent<InventoryManager>("InventoryManager_QA");
            InvokeLifecycle(inventoryManager, "Awake");

            IngredientSO ing = TrackAsset(ScriptableObject.CreateInstance<IngredientSO>());
            ing.ingredientID = "ing_test_qa";
            ing.ingredientName = "Ingrediente QA";
            inventoryManager.AddItem(ing.ingredientID, 2);

            CookingStation station = CreateComponent<CookingStation>("Station_QA");
            station.gridPosition = new Vector2Int(9, 1);
            station.stationType = StationType.Cocina;
            station.stationData = TrackAsset(ScriptableObject.CreateInstance<StationSO>());
            station.stationData.stationType = StationType.Cocina;
            station.RegisterWithGrid();

            RecipeSO recipe = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_test_qa";
            recipe.recipeName = "Receta QA";
            recipe.requiredStation = StationType.Cocina;
            recipe.cookTimeSeconds = 1f;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ing, amount = 1 }
            };
            recipeManager.UnlockRecipe(recipe.recipeID);

            Assert.IsTrue(actor.RequestCook(station, recipe));
            Assert.IsTrue(actor.IsBusy);
            Assert.AreEqual(actor, station.TaskOwner);
            Assert.AreEqual(StationState.Preparing, station.currentState);

            worker.ReleaseReservations();

            Assert.IsFalse(table.isCleaningReserved, "isCleaningReserved debe limpiarse.");
            Assert.IsFalse(table.isOrderTakingReserved, "isOrderTakingReserved debe limpiarse.");
            Assert.AreEqual(TableState.Dirty, table.tableState);
            Assert.IsFalse(actor.IsBusy, "KitchenActor.CancelTask debe liberar IsBusy.");
            Assert.IsNull(station.TaskOwner, "La estación no debe quedar reservada.");
            Assert.AreEqual(StationState.Idle, station.currentState);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }

        [Test]
        public void PasilloCentralFilas2A4_YPuertaDeVaiven_EstanLibresYTransitables()
        {
            // 1. Verificar que KitchenLayoutPlan no coloca módulos en las filas 2..4.
            foreach (KitchenLayoutPlan.Slot slot in KitchenLayoutPlan.Slots)
            {
                Assert.IsFalse(slot.position.y >= 2 && slot.position.y <= 4,
                    $"Slot '{slot.id}' invade el pasillo central en y={slot.position.y}.");
            }

            // 2. Verificar transitabilidad en el pasillo central (y=2..4) y a través de la puerta de vaivén (13,6)->(13,7).
            GridObject door = CreateComponent<GridObject>("Door_Kitchen_QA");
            FurnitureSO doorData = TrackAsset(ScriptableObject.CreateInstance<FurnitureSO>());
            doorData.furnitureID = "door_kitchen_wood";
            doorData.category = FurnitureCategory.Decoracion;
            door.blocksWalkability = false; // Mismo contrato que BuildManager para KitchenModuleRules.IsDoor.
            door.Setup(doorData, DiningLayoutPlan.KitchenDoorCell, 0);

            List<Vector2Int> corridorPath = GridPathfinding.FindPath(new Vector2Int(8, 3), new Vector2Int(23, 3));
            Assert.IsNotNull(corridorPath, "El pasillo central (y=3) debe ser completamente transitable.");

            List<Vector2Int> doorPath = GridPathfinding.FindPath(new Vector2Int(13, 4), DiningLayoutPlan.KitchenDoorApproach);
            Assert.IsNotNull(doorPath, "El ayudante debe poder cruzar la puerta de vaivén sin atascos.");
            Assert.IsTrue(doorPath.Contains(DiningLayoutPlan.KitchenDoorCell),
                "La ruta debe atravesar la celda de la puerta de vaivén (13,6).");
        }

        [Test]
        public void DespedirOCambiarAyudanteAMitadDeTarea_NoDejaEstacionesNiMesasReservadas()
        {
            List<CharacterSO> friends = LoadEligibleFriends();
            if (friends.Count < 2)
            {
                Assert.Ignore("Se requieren al menos 2 Friends elegibles para probar cambio de ayudante.");
                return;
            }

            CharacterSO helperA = friends[0];
            CharacterSO helperB = friends[1];

            save.CurrentSave.selectedHelperCharacterID = helperA.characterID;
            save.CurrentSave.helperChefOutfit = PickValidChefOutfit(helperA);
            workerManager.ReconcileHelper(save.CurrentSave);

            WorkerController workerA = workerManager.GetActiveHelper(save.CurrentSave);
            Assert.IsNotNull(workerA);
            InvokeLifecycle(workerA, "Awake");
            KitchenActor actorA = workerA.GetComponent<KitchenActor>();
            InvokeLifecycle(actorA, "Awake");
            InvokeLifecycle(actorA, "OnEnable");

            Table table = CreateComponent<Table>("Table_MidTask_QA");
            table.gridPosition = new Vector2Int(13, 4);
            CustomerController customer = CreateComponent<CustomerController>("Customer_MidTask_QA");
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(workerA.TryReserveOrderTaking(table, customer));
            Assert.IsTrue(table.isOrderTakingReserved);

            CookingStation station = CreateComponent<CookingStation>("Station_MidTask_QA");
            station.gridPosition = new Vector2Int(9, 1);
            station.stationType = StationType.Cocina;
            station.stationData = TrackAsset(ScriptableObject.CreateInstance<StationSO>());
            station.stationData.stationType = StationType.Cocina;
            station.currentState = StationState.Burnt;
            station.RegisterWithGrid();

            // Liberar control de orden para simular reserva de estación simultánea/sucesiva antes de cambiar.
            typeof(WorkerController).GetField("currentState", AnyInstance).SetValue(workerA, WorkerState.Idle);
            Assert.IsTrue(actorA.RequestClean(station));
            Assert.AreEqual(actorA, station.TaskOwner);

            // 1. Cambiar de ayudante a mitad de tarea
            save.CurrentSave.selectedHelperCharacterID = helperB.characterID;
            save.CurrentSave.helperChefOutfit = PickValidChefOutfit(helperB);
            workerManager.ReconcileHelper(save.CurrentSave);

            Assert.IsTrue(workerA == null, "El ayudante anterior debe haber sido destruido.");
            Assert.IsFalse(table.isOrderTakingReserved, "La mesa no debe quedar reservada tras cambiar ayudante.");
            Assert.IsFalse(table.isCleaningReserved, "La limpieza no debe quedar reservada tras cambiar ayudante.");
            Assert.IsNull(station.TaskOwner, "La estación no debe quedar reservada tras cambiar ayudante.");
            Assert.AreEqual(1, workerManager.activeWorkers.Count);

            // 2. Despedir al nuevo ayudante a mitad de limpieza de mesa
            WorkerController workerB = workerManager.GetActiveHelper(save.CurrentSave);
            Assert.IsNotNull(workerB);
            table.tableState = TableState.Cleaning;
            table.isCleaningReserved = true;
            typeof(WorkerController).GetField("currentlyReservedTable", AnyInstance).SetValue(workerB, table);

            save.CurrentSave.selectedHelperCharacterID = "";
            workerManager.ReconcileHelper(save.CurrentSave);

            Assert.IsTrue(workerB == null, "El ayudante despedido debe haber sido destruido.");
            Assert.AreEqual(0, workerManager.activeWorkers.Count);
            Assert.IsFalse(table.isCleaningReserved, "Despedir no debe dejar la mesa reservada para limpieza.");
            Assert.AreEqual(TableState.Dirty, table.tableState);
        }

        [Test]
        public void GuardarYRecargar_ConservaElMismoAyudante()
        {
            List<CharacterSO> friends = LoadEligibleFriends();
            Assert.GreaterOrEqual(friends.Count, 1);

            CharacterSO helper = friends[0];
            CharacterOutfit outfit = PickValidChefOutfit(helper);

            save.CurrentSave.selectedHelperCharacterID = helper.characterID;
            save.CurrentSave.helperChefOutfit = outfit;
            workerManager.ReconcileHelper(save.CurrentSave);

            string json = JsonUtility.ToJson(save.CurrentSave);
            SaveData reloaded = JsonUtility.FromJson<SaveData>(json);
            save.CurrentSave = reloaded;

            workerManager.ReconcileHelper(reloaded);

            WorkerController active = workerManager.GetActiveHelper(reloaded);
            Assert.IsNotNull(active);
            Assert.AreEqual(helper, reloaded.ResolveHelper());
            Assert.AreEqual($"worker_{helper.characterID}", active.workerData.workerID);
            Assert.AreEqual(outfit, reloaded.helperChefOutfit);
        }
    }
}
#endif
