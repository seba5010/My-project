#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de regresión para los hallazgos 4, 6 y 12
    /// de PROPUESTA_GUARDADO_SERVICIO.md (FIX_GUARDADO2).
    /// </summary>
    [Category("L4_12_GUARDADO_SERVICIO")]
    public class GuardadoServicio2EditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
            public override bool SaveGame() => true;
        }

        // ResumeWaiting es internal y los tests viven en otro ensamblado: se invoca por reflexion.
        private static void CallResumeWaiting(CustomerController c, object entry, object table, object chair, object recipe)
        {
            var m = typeof(CustomerController).GetMethod("ResumeWaiting",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
            m.Invoke(c, new[] { entry, table, chair, recipe });
        }

        private readonly List<Object> created = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            SetStatic(typeof(SaveManager), "_instance", null);
            if (CookingStation.allActiveStations != null) CookingStation.allActiveStations.Clear();
            if (ApplianceWorkstation.Active != null) ApplianceWorkstation.Active.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            SetStatic(typeof(SaveManager), "_instance", null);
            if (CookingStation.allActiveStations != null) CookingStation.allActiveStations.Clear();
            if (ApplianceWorkstation.Active != null) ApplianceWorkstation.Active.Clear();

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            }
            created.Clear();
        }

        [Test]
        public void CustomerRestorePose_SetsSeatedPoseActive_AndDisablesAppearanceController()
        {
            var tableGo = NewGO("Table_F04_A");
            var tableSR = tableGo.AddComponent<SpriteRenderer>();
            tableSR.sortingOrder = 10;
            var table = tableGo.AddComponent<Table>();
            table.surfaceSlots = new List<TableSurfaceSlot>
            {
                new TableSurfaceSlot { slotIndex = 0, slotId = "A" }
            };

            var chairGo = NewGO("Chair_F04_A");
            chairGo.transform.position = new Vector3(0f, -1f, 0f);
            var chair = chairGo.AddComponent<Chair>();
            chair.rotationDegrees = 0;

            var custGo = NewGO("Customer_F04_A");
            var sr = custGo.AddComponent<SpriteRenderer>();
            var appearance = custGo.AddComponent<CharacterAppearanceController>();
            appearance.enabled = true;
            var customer = custGo.AddComponent<CustomerController>();
            customer.characterRenderer = sr;
            customer.appearanceController = appearance;

            var recipe = NewRecipe("rec_f04_a", "Plato F04 A");
            var entry = new WaitingDinerSaveEntry
            {
                recipeID = recipe.recipeID,
                patience = 30f,
                maxPatience = 60f
            };

            CallResumeWaiting(customer, entry, table, chair, recipe);

            Assert.IsTrue(GetField<bool>(customer, "seatedPoseActive"),
                "ResumeWaiting debe activar seatedPoseActive para mantener la pose sentada.");
            Assert.IsFalse(appearance.enabled,
                "ResumeWaiting debe deshabilitar CharacterAppearanceController durante el sentado.");
        }

        [Test]
        public void CustomerRestorePose_AppliesNorthSouthSortingOrder()
        {
            var tableGo = NewGO("Table_F04_NS");
            tableGo.transform.position = Vector3.zero;
            var tableSR = tableGo.AddComponent<SpriteRenderer>();
            tableSR.sortingOrder = 10;
            var table = tableGo.AddComponent<Table>();
            table.surfaceSlots = new List<TableSurfaceSlot>
            {
                new TableSurfaceSlot { slotIndex = 0, slotId = "A" },
                new TableSurfaceSlot { slotIndex = 1, slotId = "B" }
            };

            var northChairGo = NewGO("Chair_North_F04");
            northChairGo.transform.position = new Vector3(0f, 1f, 0f);
            var northChair = northChairGo.AddComponent<Chair>();
            northChair.rotationDegrees = 0;

            var southChairGo = NewGO("Chair_South_F04");
            southChairGo.transform.position = new Vector3(0f, -1f, 0f);
            var southChair = southChairGo.AddComponent<Chair>();
            southChair.rotationDegrees = 180;

            var northCustGo = NewGO("Customer_North_F04");
            var northSR = northCustGo.AddComponent<SpriteRenderer>();
            var northCust = northCustGo.AddComponent<CustomerController>();
            northCust.characterRenderer = northSR;

            var southCustGo = NewGO("Customer_South_F04");
            var southSR = southCustGo.AddComponent<SpriteRenderer>();
            var southCust = southCustGo.AddComponent<CustomerController>();
            southCust.characterRenderer = southSR;

            var recipe = NewRecipe("rec_f04_ns", "Plato F04 NS");
            var entry = new WaitingDinerSaveEntry
            {
                recipeID = recipe.recipeID,
                patience = 30f,
                maxPatience = 60f
            };

            CallResumeWaiting(northCust, entry, table, northChair, recipe);
            CallResumeWaiting(southCust, entry, table, southChair, recipe);

            Assert.AreEqual(9, northSR.sortingOrder,
                "Comensal restaurado en silla norte debe quedar detrás de la mesa (tableOrder - 1).");
            Assert.AreEqual(14, southSR.sortingOrder,
                "Comensal restaurado en silla sur debe quedar delante de la mesa (tableOrder + 4).");
        }

        [Test]
        public void OnApplicationPause_Resume_DoesNotBurnCookingStationDish()
        {
            var saveGo = NewGO("Save_F06_Burn");
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            SetStatic(typeof(SaveManager), "_instance", mockSave);

            var recipe = NewRecipe("rec_f06_burn", "Plato F06");
            recipe.cookTimeSeconds = 10f;
            recipe.canSpoilOnStation = true;
            recipe.collectionGraceSeconds = 5f;

            var stationGo = NewGO("Station_F06_Burn");
            var station = stationGo.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            station.currentState = StationState.DishReady;
            station.currentRecipe = recipe;
            station.totalCookTime = 10f;
            station.currentCookTimer = 10f;
            station.readyElapsed = 0f;
            CookingStation.allActiveStations.Add(station);

            long oneHourAgo = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 3600;
            SetField(mockSave, "kitchenPauseTimestamp", oneHourAgo);

            Invoke(mockSave, "OnApplicationPause", false);

            Assert.AreEqual(StationState.DishReady, station.currentState,
                "Al reanudar tras una pausa larga, el plato no debe quemarse en segundo plano.");
            Assert.AreEqual(0f, station.readyElapsed, 0.0001f,
                "readyElapsed no debe avanzar durante la pausa.");
            Assert.AreEqual(0L, GetField<long>(mockSave, "kitchenPauseTimestamp"),
                "kitchenPauseTimestamp debe reiniciarse a 0 al reanudar.");
        }

        [Test]
        public void OnApplicationPause_CookingAndAppliance_StaySynchronized()
        {
            var saveGo = NewGO("Save_F06_Sync");
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            SetStatic(typeof(SaveManager), "_instance", mockSave);

            var recipe = NewRecipe("rec_f06_sync", "Plato Sync F06");
            recipe.cookTimeSeconds = 20f;

            var stationGo = NewGO("Station_F06_Sync");
            var station = stationGo.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            station.currentState = StationState.Cooking;
            station.currentRecipe = recipe;
            station.totalCookTime = 20f;
            station.currentCookTimer = 2f;
            CookingStation.allActiveStations.Add(station);

            var appGo = NewGO("Appliance_F06_Sync");
            var appliance = appGo.AddComponent<ApplianceWorkstation>();
            SetField(appliance, "state", StationState.Cooking);
            SetField(appliance, "elapsed", 2f);
            SetField(appliance, "duration", 20f);
            ApplianceWorkstation.Active.Add(appliance);

            long tenMinutesAgo = DateTimeOffset.UtcNow.ToUnixTimeSeconds() - 600;
            SetField(mockSave, "kitchenPauseTimestamp", tenMinutesAgo);

            Invoke(mockSave, "OnApplicationPause", false);

            Assert.AreEqual(2f, station.currentCookTimer, 0.0001f,
                "CookingStation no debe avanzar cocción durante pausa de app.");
            Assert.AreEqual(2f, appliance.Elapsed, 0.0001f,
                "ApplianceWorkstation debe mantener paridad congelada durante pausa de app.");
        }

        [Test]
        public void DiscardUnsafeDishes_RemovesExpiredUnreservedDish_AndPreservesSafeOrReserved()
        {
            var counterGo = NewGO("Counter_F12");
            var counter = counterGo.AddComponent<DeliveryCounter>();
            counter.counterLevel = 2;
            counter.maxCapacity = 4;

            var recipe = NewRecipe("rec_f12", "Plato F12");

            var expiredUnreserved = NewDish(recipe, "Dish_ExpiredUnreserved");
            expiredUnreserved.MarkExpired();
            expiredUnreserved.isReserved = false;

            var expiredReserved = NewDish(recipe, "Dish_ExpiredReserved");
            expiredReserved.MarkExpired();
            expiredReserved.isReserved = true;

            var safeDish = NewDish(recipe, "Dish_Safe");
            safeDish.isReserved = false;

            counter.readyDishes.Add(expiredUnreserved);
            counter.readyDishes.Add(expiredReserved);
            counter.readyDishes.Add(safeDish);

            bool hasSpace = counter.HasSpace();

            Assert.IsTrue(hasSpace, "Tras descartar el plato vencido no reservado debe haber espacio.");
            Assert.AreEqual(2, counter.readyDishes.Count,
                "Solo debe eliminarse el plato vencido no reservado.");
            Assert.IsTrue(expiredUnreserved == null,
                "El GameObject del plato vencido no reservado debe destruirse.");
            Assert.IsTrue(counter.readyDishes.Contains(expiredReserved),
                "El plato vencido reservado por un ayudante debe conservarse.");
            Assert.IsTrue(counter.readyDishes.Contains(safeDish),
                "El plato vigente debe conservarse.");
        }

        private RecipeSO NewRecipe(string id, string name)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            created.Add(recipe);
            recipe.recipeID = id;
            recipe.recipeName = name;
            return recipe;
        }

        private DishInstance NewDish(RecipeSO recipe, string goName)
        {
            var go = NewGO(goName);
            var dish = go.AddComponent<DishInstance>();
            dish.Setup(recipe);
            return dish;
        }

        private GameObject NewGO(string name)
        {
            var go = new GameObject(name);
            created.Add(go);
            return go;
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.NotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }

        private static FieldInfo FindField(Type type, string fieldName)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(fieldName, flags);
                if (field != null) return field;
            }
            return null;
        }

        private static MethodInfo FindMethod(Type type, string methodName)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
            for (Type current = type; current != null; current = current.BaseType)
            {
                MethodInfo method = current.GetMethod(methodName, flags);
                if (method != null) return method;
            }
            return null;
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = FindField(target.GetType(), fieldName);
            Assert.NotNull(field, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = FindField(target.GetType(), fieldName);
            Assert.NotNull(field, $"No se encontró el campo {target.GetType().Name}.{fieldName}");
            field.SetValue(target, value);
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = FindMethod(target.GetType(), methodName);
            Assert.NotNull(method, $"No se encontró el método {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }
    }
}
#endif
