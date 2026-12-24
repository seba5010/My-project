#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("QA_COCCION_ESTADOS")]
    public sealed class CoccionEstadosEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;

            public override void MarkDirty() => isSaveDirty = true;

            public override bool SaveGame()
            {
                isSaveDirty = false;
                return true;
            }
        }

        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private readonly Stack<Action> restoreActions = new Stack<Action>();
        private GameObject root;
        private MockSaveManager mockSave;
        private float originalTimeScale;

        [SetUp]
        public void SetUp()
        {
            originalTimeScale = Time.timeScale;
            Time.timeScale = 1f;

            // Limpiar singletons previos con DestroyImmediate antes de Awake.
            DestroyExistingSingleton<SaveManager>("_instance");
            DestroyExistingSingleton<InventoryManager>("Instance");
            DestroyExistingSingleton<RecipeManager>("_instance");
            DestroyExistingSingleton<DeliveryCounter>("Instance");
            DestroyExistingSingleton<CookStationUI>("_instance");

            ResetStaticList(typeof(CookingStation), "allActiveStations");
            ResetStaticList(typeof(KitchenActor), "ActiveActors");
            SetStaticField(typeof(KitchenActor), "Selected", null);
            SetStaticField(typeof(KitchenActor), "playerActor", null);

            root = new GameObject(nameof(CoccionEstadosEditModeTests));

            var saveGo = new GameObject("MockSaveManager");
            saveGo.transform.SetParent(root.transform, false);
            saveGo.SetActive(false);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            BindStatic<SaveManager>("_instance", mockSave);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                Time.timeScale = originalTimeScale;

                while (restoreActions.Count > 0)
                {
                    try { restoreActions.Pop()?.Invoke(); }
                    catch (Exception ex) { Debug.LogWarning($"[CoccionEstadosEditModeTests] Error restaurando estado: {ex.Message}"); }
                }

                for (int i = createdAssets.Count - 1; i >= 0; i--)
                {
                    if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
                createdAssets.Clear();
            }
            finally
            {
                if (root != null) UnityEngine.Object.DestroyImmediate(root);
                root = null;
                mockSave = null;

                ResetStaticList(typeof(CookingStation), "allActiveStations");
                ResetStaticList(typeof(KitchenActor), "ActiveActors");
                SetStaticField(typeof(KitchenActor), "Selected", null);
                SetStaticField(typeof(KitchenActor), "playerActor", null);
            }
        }

        [Test]
        public void IniciarCoccion_DobleToqueODobleLlamada_DescuentaIngredientesUnaSolaVez()
        {
            var inv = CreateManager<InventoryManager>("Inventory");
            var recipeMgr = CreateManager<RecipeManager>("Recipes");
            var ingredient = CreateIngredient("ing_qa_tomate", "Tomate QA");
            var recipe = CreateRecipe("rec_qa_salsa", "Salsa QA", StationType.Cocina, 10f, ingredient, 2);

            recipeMgr.allRecipes.Add(recipe);
            UnlockRecipe(recipeMgr, recipe.recipeID);
            Assert.IsTrue(inv.AddItem(ingredient.ingredientID, 5));

            var station = CreateStation("Station_DoubleTap", StationType.Cocina, Vector2Int.zero);
            var chef = CreateActor("Chef_DoubleTap", asHelper: false);

            Assert.IsTrue(station.ReservePreparation(chef, recipe));
            // Segundo toque/reserva sobre la misma estación ocupada no debe proceder.
            Assert.IsFalse(station.ReservePreparation(chef, recipe));
            Assert.AreEqual(5, inv.GetItemCount(ingredient.ingredientID));

            station.ArriveForPreparation(chef);
            AdvanceAllPrepSteps(station);

            Assert.IsTrue(station.CommitCooking(chef));
            Assert.AreEqual(3, inv.GetItemCount(ingredient.ingredientID));
            Assert.AreEqual(StationState.Cooking, station.currentState);

            // Segundo CommitCooking no debe volver a descontar ingredientes.
            Assert.IsFalse(station.CommitCooking(chef));
            Assert.AreEqual(3, inv.GetItemCount(ingredient.ingredientID));
        }

        [Test]
        public void CancelarCoccionAMedias_DurantePreparacion_NoPierdeIngredientesYLiberaEstacion()
        {
            var inv = CreateManager<InventoryManager>("Inventory");
            var recipeMgr = CreateManager<RecipeManager>("Recipes");
            var ingredient = CreateIngredient("ing_qa_cebolla", "Cebolla QA");
            var recipe = CreateRecipe("rec_qa_sofrito", "Sofrito QA", StationType.Cocina, 8f, ingredient, 3);

            recipeMgr.allRecipes.Add(recipe);
            UnlockRecipe(recipeMgr, recipe.recipeID);
            Assert.IsTrue(inv.AddItem(ingredient.ingredientID, 4));

            var station = CreateStation("Station_Cancel", StationType.Cocina, new Vector2Int(1, 0));
            var chef = CreateActor("Chef_Cancel", asHelper: false);

            Assert.IsTrue(station.ReservePreparation(chef, recipe));
            SetField(chef, "station", station);
            SetField(chef, "IsBusy", true);
            station.ArriveForPreparation(chef);
            station.AdvancePreparation(0);

            chef.CancelTask();

            Assert.AreEqual(4, inv.GetItemCount(ingredient.ingredientID), "Cancelar antes de CommitCooking no debe consumir ingredientes.");
            Assert.AreEqual(StationState.Idle, station.currentState, "La estación debe quedar libre en Idle.");
            Assert.IsNull(station.TaskOwner);
            Assert.IsNull(station.currentRecipe);
            Assert.IsFalse(chef.IsBusy);
        }

        [Test]
        public void PlatoListoSinRetirar_PasaAQuemadoUnaSolaVezSinEstadoIntermedio()
        {
            var inv = CreateManager<InventoryManager>("Inventory");
            var recipeMgr = CreateManager<RecipeManager>("Recipes");
            var ingredient = CreateIngredient("ing_qa_papa", "Papa QA");
            var recipe = CreateRecipe("rec_qa_papas", "Papas QA", StationType.Cocina, 4f, ingredient, 1);
            recipe.canSpoilOnStation = true;
            recipe.collectionGraceSeconds = 5f;

            recipeMgr.allRecipes.Add(recipe);
            UnlockRecipe(recipeMgr, recipe.recipeID);
            Assert.IsTrue(inv.AddItem(ingredient.ingredientID, 2));

            var station = CreateStation("Station_Burn", StationType.Cocina, new Vector2Int(2, 0));
            var chef = CreateActor("Chef_Burn", asHelper: false);

            Assert.IsTrue(station.ReservePreparation(chef, recipe));
            station.ArriveForPreparation(chef);
            AdvanceAllPrepSteps(station);
            Assert.IsTrue(station.CommitCooking(chef));

            int burntEvents = 0;
            void OnBurnt(object s)
            {
                if (ReferenceEquals(s, station)) burntEvents++;
            }
            GameEvents.OnDishBurnt += OnBurnt;
            try
            {
                station.AdvanceSuspendedTime(4f);
                Assert.AreEqual(StationState.DishReady, station.currentState);
                Assert.IsNotNull(station.finishedDish);
                Assert.IsTrue(station.finishedDish.isCooked);
                Assert.AreEqual(0, burntEvents);

                // Superar el tiempo de gracia: pasa a Burnt una sola vez.
                station.AdvanceSuspendedTime(6f);
                Assert.AreEqual(StationState.Burnt, station.currentState);
                Assert.IsFalse(station.finishedDish.isCooked);
                Assert.AreEqual(1, burntEvents);

                // Avanzar más tiempo no vuelve a quemar ni dispara eventos duplicados.
                station.AdvanceSuspendedTime(20f);
                Assert.AreEqual(StationState.Burnt, station.currentState);
                Assert.AreEqual(1, burntEvents);
            }
            finally
            {
                GameEvents.OnDishBurnt -= OnBurnt;
            }
        }

        [Test]
        public void RetirarPlato_ConInventarioOBandejaLlena_NoPierdeNiDuplica()
        {
            var inv = CreateManager<InventoryManager>("Inventory");
            var recipeMgr = CreateManager<RecipeManager>("Recipes");
            var counter = CreateManager<DeliveryCounter>("Counter");
            counter.counterLevel = 1; // Capacidad 2

            var baseIng = CreateIngredient("ing_qa_base", "Base QA");
            var outIng = CreateIngredient("ing_qa_harina", "Harina QA");

            // Caso A: Salida a inventario con stock al límite (overflow guard).
            var prepRecipe = CreateRecipe("rec_qa_prep", "Prep QA", StationType.Cocina, 2f, baseIng, 1);
            prepRecipe.outputIngredient = outIng;
            prepRecipe.outputAmount = 2;
            recipeMgr.allRecipes.Add(prepRecipe);
            UnlockRecipe(recipeMgr, prepRecipe.recipeID);
            Assert.IsTrue(inv.AddItem(baseIng.ingredientID, 1));
            Assert.IsTrue(inv.AddItem(outIng.ingredientID, int.MaxValue - 1));

            var stationPrep = CreateStation("Station_FullInv", StationType.Cocina, new Vector2Int(3, 0));
            var chef = CreateActor("Chef_Full", asHelper: false);

            Assert.IsTrue(stationPrep.ReservePreparation(chef, prepRecipe));
            stationPrep.ArriveForPreparation(chef);
            AdvanceAllPrepSteps(stationPrep);
            Assert.IsTrue(stationPrep.CommitCooking(chef));
            stationPrep.AdvanceSuspendedTime(2f);

            Assert.IsTrue(stationPrep.ReservePickup(chef));
            Assert.IsFalse(stationPrep.CollectPreparedIngredient(chef));
            Assert.AreEqual(StationState.DishReady, stationPrep.currentState);
            Assert.IsNotNull(stationPrep.finishedDish);
            Assert.AreEqual(int.MaxValue - 1, inv.GetItemCount(outIng.ingredientID));
            stationPrep.ReleaseTask(chef);

            // Caso B: Mostrador lleno al retirar plato terminado.
            for (int i = 0; i < 2; i++)
            {
                var filler = new GameObject("Filler_" + i).AddComponent<DishInstance>();
                filler.transform.SetParent(root.transform, false);
                Assert.IsTrue(counter.AddDish(filler));
            }
            Assert.IsFalse(counter.HasSpace());

            var dishRecipe = CreateRecipe("rec_qa_plato", "Plato QA", StationType.Cocina, 2f, baseIng, 1);
            recipeMgr.allRecipes.Add(dishRecipe);
            UnlockRecipe(recipeMgr, dishRecipe.recipeID);
            Assert.IsTrue(inv.AddItem(baseIng.ingredientID, 1));

            var stationDish = CreateStation("Station_FullCounter", StationType.Cocina, new Vector2Int(4, 0));
            Assert.IsTrue(stationDish.ReservePreparation(chef, dishRecipe));
            stationDish.ArriveForPreparation(chef);
            AdvanceAllPrepSteps(stationDish);
            Assert.IsTrue(stationDish.CommitCooking(chef));
            stationDish.AdvanceSuspendedTime(2f);

            // Sin espacio en el mostrador, TryReserveKitchenSlot falla antes de retirar el plato.
            Assert.IsFalse(counter.TryReserveKitchenSlot(chef));
            Assert.AreEqual(StationState.DishReady, stationDish.currentState);
            Assert.IsNotNull(stationDish.finishedDish);
            Assert.AreEqual(2, counter.readyDishes.Count);
        }

        [Test]
        public void VariasEstacionesSimultaneas_JugadorYAyudante_NoSeRobanPlatoNiTaskOwner()
        {
            var inv = CreateManager<InventoryManager>("Inventory");
            var recipeMgr = CreateManager<RecipeManager>("Recipes");
            var ing = CreateIngredient("ing_qa_carne", "Carne QA");
            var recipe = CreateRecipe("rec_qa_asado", "Asado QA", StationType.Cocina, 5f, ing, 1);

            recipeMgr.allRecipes.Add(recipe);
            UnlockRecipe(recipeMgr, recipe.recipeID);
            Assert.IsTrue(inv.AddItem(ing.ingredientID, 4));

            var stationA = CreateStation("Station_A", StationType.Cocina, new Vector2Int(5, 0));
            var stationB = CreateStation("Station_B", StationType.Cocina, new Vector2Int(6, 0));
            var chef = CreateActor("Chef_Multi", asHelper: false);
            var helper = CreateActor("Helper_Multi", asHelper: true);

            Assert.IsTrue(stationA.ReservePreparation(chef, recipe));
            Assert.IsTrue(stationB.ReservePreparation(helper, recipe));
            Assert.AreSame(chef, stationA.TaskOwner);
            Assert.AreSame(helper, stationB.TaskOwner);

            // El ayudante no puede robar la estación del chef ni el chef la del ayudante.
            Assert.IsFalse(stationA.ReservePreparation(helper, recipe));
            Assert.IsFalse(stationB.ReservePreparation(chef, recipe));
            Assert.AreSame(chef, stationA.TaskOwner);
            Assert.AreSame(helper, stationB.TaskOwner);

            stationA.ArriveForPreparation(chef);
            stationB.ArriveForPreparation(helper);
            AdvanceAllPrepSteps(stationA);
            AdvanceAllPrepSteps(stationB);

            Assert.IsTrue(stationA.CommitCooking(chef));
            Assert.IsTrue(stationB.CommitCooking(helper));

            stationA.AdvanceSuspendedTime(5f);
            stationB.AdvanceSuspendedTime(5f);

            Assert.IsTrue(stationA.ReservePickup(chef));
            Assert.IsTrue(stationB.ReservePickup(helper));

            // Ninguno puede retirar el plato reservado por el otro.
            Assert.IsNull(stationA.TakeFinishedDish(helper));
            Assert.IsNull(stationB.TakeFinishedDish(chef));
            Assert.IsNotNull(stationA.finishedDish);
            Assert.IsNotNull(stationB.finishedDish);

            var dishA = stationA.TakeFinishedDish(chef);
            var dishB = stationB.TakeFinishedDish(helper);
            Assert.IsNotNull(dishA);
            Assert.IsNotNull(dishB);
            Assert.AreNotSame(dishA, dishB);
        }

        [Test]
        public void PausarJuego_TimeScaleCero_CongelaTemporizadoresDeCoccionYQuemado()
        {
            var inv = CreateManager<InventoryManager>("Inventory");
            var recipeMgr = CreateManager<RecipeManager>("Recipes");
            var ing = CreateIngredient("ing_qa_huevo", "Huevo QA");
            var recipe = CreateRecipe("rec_qa_omelette", "Omelette QA", StationType.Cocina, 10f, ing, 1);
            recipe.canSpoilOnStation = true;
            recipe.collectionGraceSeconds = 10f;

            recipeMgr.allRecipes.Add(recipe);
            UnlockRecipe(recipeMgr, recipe.recipeID);
            Assert.IsTrue(inv.AddItem(ing.ingredientID, 1));

            var station = CreateStation("Station_Pause", StationType.Cocina, new Vector2Int(7, 0));
            var chef = CreateActor("Chef_Pause", asHelper: false);

            Assert.IsTrue(station.ReservePreparation(chef, recipe));
            station.ArriveForPreparation(chef);
            AdvanceAllPrepSteps(station);
            Assert.IsTrue(station.CommitCooking(chef));

            station.currentCookTimer = 3.5f;
            Time.timeScale = 0f;
            InvokeLifecycle(station, "Update");
            Assert.AreEqual(3.5f, station.currentCookTimer, 0.0001f);
            Assert.AreEqual(StationState.Cooking, station.currentState);

            // Pasar a DishReady y verificar que readyElapsed tampoco avanza con Time.timeScale == 0.
            Time.timeScale = 1f;
            station.AdvanceSuspendedTime(6.5f);
            Assert.AreEqual(StationState.DishReady, station.currentState);
            station.readyElapsed = 4.25f;

            Time.timeScale = 0f;
            InvokeLifecycle(station, "Update");
            Assert.AreEqual(4.25f, station.readyElapsed, 0.0001f);
            Assert.AreEqual(StationState.DishReady, station.currentState);
        }

        [Test]
        public void GuardarYRecargar_ConEstacionCocinandoYLista_NoDuplicaNiPierdePlato()
        {
            var recipes = Resources.LoadAll<RecipeSO>("Recipes");
            Assert.IsNotNull(recipes);
            Assert.Greater(recipes.Length, 0, "Se requiere al menos una receta en Resources/Recipes para validar RestoreStationState.");

            RecipeSO realRecipe = null;
            for (int i = 0; i < recipes.Length; i++)
            {
                if (recipes[i] != null && !string.IsNullOrEmpty(recipes[i].recipeID) && recipes[i].requiredStation != StationType.None)
                {
                    realRecipe = recipes[i];
                    break;
                }
            }
            Assert.IsNotNull(realRecipe);

            var inv = CreateManager<InventoryManager>("Inventory");
            var recipeMgr = CreateManager<RecipeManager>("Recipes");
            recipeMgr.allRecipes.Add(realRecipe);
            UnlockRecipe(recipeMgr, realRecipe.recipeID);

            if (realRecipe.requiredIngredients != null)
            {
                foreach (var req in realRecipe.requiredIngredients)
                {
                    if (req != null && req.ingredient != null && req.amount > 0)
                        inv.AddItem(req.ingredient.ingredientID, req.amount);
                }
            }

            var station = CreateStation("Station_SaveOrig", realRecipe.requiredStation, new Vector2Int(8, 0));
            station.instanceID = "qa_station_save_1";
            var chef = CreateActor("Chef_Save", asHelper: false);

            Assert.IsTrue(station.ReservePreparation(chef, realRecipe));
            station.ArriveForPreparation(chef);
            AdvanceAllPrepSteps(station);
            Assert.IsTrue(station.CommitCooking(chef));
            station.currentCookTimer = station.totalCookTime * 0.5f;

            // Guardar en estado Cooking.
            CookingStation.PopulateAllStationsSaveData(mockSave.CurrentSave);
            Assert.AreEqual(1, mockSave.CurrentSave.activeCookingStations.Count);

            // Simular descarga de escena antes de instanciar la estación recargada.
            InvokeLifecycle(station, "OnDisable");
            UnityEngine.Object.DestroyImmediate(station.gameObject);

            var stationReloaded = CreateStation("Station_Reloaded", realRecipe.requiredStation, new Vector2Int(8, 0));
            stationReloaded.instanceID = "qa_station_save_1";
            stationReloaded.RestoreStationState(mockSave.CurrentSave);
            // Segunda llamada idempotente no debe duplicar ni alterar el estado.
            stationReloaded.RestoreStationState(mockSave.CurrentSave);

            Assert.AreEqual(StationState.Cooking, stationReloaded.currentState);
            Assert.AreEqual(station.totalCookTime * 0.5f, stationReloaded.currentCookTimer, 0.05f);
            Assert.IsNull(stationReloaded.finishedDish);

            // Finalizar cocción, guardar en DishReady y recargar en nueva estación.
            stationReloaded.AdvanceSuspendedTime(stationReloaded.totalCookTime);
            Assert.AreEqual(StationState.DishReady, stationReloaded.currentState);
            Assert.IsNotNull(stationReloaded.finishedDish);

            CookingStation.PopulateAllStationsSaveData(mockSave.CurrentSave);
            Assert.AreEqual(1, mockSave.CurrentSave.activeCookingStations.Count);

            InvokeLifecycle(stationReloaded, "OnDisable");
            UnityEngine.Object.DestroyImmediate(stationReloaded.gameObject);

            var stationReadyReloaded = CreateStation("Station_ReadyReloaded", realRecipe.requiredStation, new Vector2Int(8, 0));
            stationReadyReloaded.instanceID = "qa_station_save_1";
            stationReadyReloaded.RestoreStationState(mockSave.CurrentSave);
            stationReadyReloaded.RestoreStationState(mockSave.CurrentSave);

            Assert.AreEqual(StationState.DishReady, stationReadyReloaded.currentState);
            Assert.IsNotNull(stationReadyReloaded.finishedDish);
            Assert.AreEqual(realRecipe.recipeID, stationReadyReloaded.finishedDish.recipeData.recipeID);
            Assert.AreEqual(1, stationReadyReloaded.GetComponentsInChildren<DishInstance>(true).Length);
        }

        private T CreateManager<T>(string name) where T : MonoBehaviour
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var comp = go.AddComponent<T>();
            InvokeLifecycle(comp, "Awake");
            return comp;
        }

        private CookingStation CreateStation(string name, StationType type, Vector2Int gridPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var station = go.AddComponent<CookingStation>();
            station.stationType = type;
            station.gridPosition = gridPos;
            InvokeLifecycle(station, "OnEnable");
            return station;
        }

        private KitchenActor CreateActor(string name, bool asHelper)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            if (asHelper)
            {
                go.AddComponent<WorkerController>();
            }
            var actor = go.AddComponent<KitchenActor>();
            InvokeLifecycle(actor, "Awake");
            return actor;
        }

        private IngredientSO CreateIngredient(string id, string displayName)
        {
            var ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = id;
            ing.ingredientName = displayName;
            createdAssets.Add(ing);
            return ing;
        }

        private RecipeSO CreateRecipe(string id, string displayName, StationType stationType, float cookSeconds, IngredientSO ingredient, int amount)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = id;
            recipe.recipeName = displayName;
            recipe.requiredStation = stationType;
            recipe.cookTimeSeconds = cookSeconds;
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingredient, amount = amount }
            };
            createdAssets.Add(recipe);
            return recipe;
        }

        private static void AdvanceAllPrepSteps(CookingStation station)
        {
            int safety = 20;
            while (station.PreparationStep < station.PreparationStepCount && safety-- > 0)
            {
                SetField(station, "nextPrepTime", 0f);
                station.AdvancePreparation(station.PreparationStep);
            }
            Assert.GreaterOrEqual(station.PreparationStep, station.PreparationStepCount);
        }

        private static void UnlockRecipe(RecipeManager manager, string recipeID)
        {
            var set = typeof(RecipeManager).GetField("unlockedRecipeIDs", InstanceMembers)?.GetValue(manager) as HashSet<string>;
            Assert.IsNotNull(set);
            set.Add(recipeID);
        }

        private void DestroyExistingSingleton<T>(string fieldName) where T : Component
        {
            var field = typeof(T).GetField(fieldName, StaticMembers);
            var existing = field?.GetValue(null) as T;
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            field?.SetValue(null, null);

            var inScene = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var obj in inScene)
            {
                if (obj != null) UnityEngine.Object.DestroyImmediate(obj.gameObject);
            }
        }

        private void BindStatic<T>(string fieldName, object value)
        {
            var field = typeof(T).GetField(fieldName, StaticMembers);
            Assert.IsNotNull(field, $"No se encontró el campo estático {typeof(T).Name}.{fieldName}");
            object previous = field.GetValue(null);
            field.SetValue(null, value);
            restoreActions.Push(() => field.SetValue(null, previous));
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, StaticMembers);
            field?.SetValue(null, value);
        }

        private static void ResetStaticList(Type type, string fieldName)
        {
            var list = type.GetField(fieldName, StaticMembers)?.GetValue(null) as System.Collections.IList;
            list?.Clear();
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var type = target.GetType();
            var field = type.GetField(fieldName, InstanceMembers);
            if (field != null)
            {
                field.SetValue(target, value);
                return;
            }
            var prop = type.GetProperty(fieldName, InstanceMembers);
            Assert.IsNotNull(prop, $"No se encontró {type.Name}.{fieldName}");
            prop.SetValue(target, value);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, InstanceMembers);
            method?.Invoke(target, null);
        }
    }
}
#endif
