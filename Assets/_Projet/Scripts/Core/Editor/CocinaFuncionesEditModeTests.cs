#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// COCINA_FUNCIONES (2026-12-17): mini funciones de los props decorativos de cocina.
    /// Cubre el instalador idempotente, el riego diario de plantas, la papelera de
    /// descompuestos, la pista del especiero y el carrito de servicio.
    /// Sin escena cargada: instancia objetos de prueba y limpia los singletons al final.
    /// </summary>
    [Category("COCINA_FUNCIONES")]
    public class CocinaFuncionesEditModeTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<ScriptableObject> createdAssets = new List<ScriptableObject>();

        private readonly Dictionary<FieldInfo, object> previous = new Dictionary<FieldInfo, object>();

        [SetUp]
        public void SetUp()
        {
            foreach (var type in new[] { typeof(InventoryManager), typeof(DeliveryCounter),
                typeof(ProgressionManager), typeof(RecipeSubstitutionService), typeof(MiracleManager), typeof(SaveManager) })
            {
                var field = InstanceField(type);
                previous.Add(field, field.GetValue(null));
                field.SetValue(null, null);
            }
            // El getter busca en la escena si el campo queda nulo. Evitar tocar la partida abierta.
            var save = Track(new GameObject("Test_Save"));
            save.SetActive(false);
            InstanceField(typeof(SaveManager)).SetValue(null, save.AddComponent<SaveManager>());
            KitchenPropDailyState.Clear("TEST_Plant_A");
            KitchenPropDailyState.Clear("TEST_Plant_B");
            KitchenPropDailyState.Clear("TEST_Plant_Stale");
        }

        [TearDown]
        public void TearDown()
        {
            KitchenPropDailyState.Clear("TEST_Plant_A");
            KitchenPropDailyState.Clear("TEST_Plant_B");
            KitchenPropDailyState.Clear("TEST_Plant_Stale");


            for (int i = 0; i < createdObjects.Count; i++)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            for (int i = 0; i < createdAssets.Count; i++)
            {
                if (createdAssets[i] != null) Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();
            foreach (var entry in previous) entry.Key.SetValue(null, entry.Value);
            previous.Clear();
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private T TrackAsset<T>(T asset) where T : ScriptableObject
        {
            createdAssets.Add(asset);
            return asset;
        }

        // ------------------------------------------------------------------
        // 1. Instalador idempotente y collider de interacción
        // ------------------------------------------------------------------

        [Test]
        public void Installer_AddsComponentAndTriggerCollider_OnlyOnce()
        {
            var go = Track(new GameObject("Prop_Plant_Wash"));

            PlantWateringFunction first = KitchenPropFunctionsInstaller.InstallComponent<PlantWateringFunction>(
                go, new Vector2(0.5f, 0.7f), new Vector2(0f, 0.3f));
            PlantWateringFunction second = KitchenPropFunctionsInstaller.InstallComponent<PlantWateringFunction>(
                go, new Vector2(9f, 9f), new Vector2(5f, 5f));

            Assert.IsNotNull(first);
            Assert.AreSame(first, second, "Una segunda pasada debe devolver el mismo componente.");
            Assert.AreEqual(1, go.GetComponents<PlantWateringFunction>().Length);

            BoxCollider2D collider = go.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(collider, "El prop debe recibir collider de interacción.");
            Assert.AreEqual(1, go.GetComponents<BoxCollider2D>().Length);
            Assert.IsTrue(collider.isTrigger, "El collider de interacción no debe bloquear el paso.");
            Assert.AreEqual(0.5f, collider.size.x, 0.001f, "La segunda pasada no debe redimensionar el collider existente.");
            Assert.AreEqual(0.3f, collider.offset.y, 0.001f);
        }

        [Test]
        public void Installer_ScalesColliderToWorldSize_ForTinyProps()
        {
            var go = Track(new GameObject("Prop_WasteBin"));
            go.transform.localScale = new Vector3(0.05f, 0.05f, 0.05f);

            BoxCollider2D collider = KitchenPropFunctionsInstaller.EnsureInteractionCollider(
                go, new Vector2(0.45f, 0.45f), new Vector2(0f, 0.2f));

            Assert.IsNotNull(collider);
            Assert.AreEqual(9f, collider.size.x, 0.01f, "0.45 de mundo / escala 0.05 = 9 locales.");
            Assert.AreEqual(4f, collider.offset.y, 0.01f);
        }

        [Test]
        public void Installer_DoesNotTouchAuthoredCollider()
        {
            var go = Track(new GameObject("Prop_SpiceShelf_Low"));
            BoxCollider2D authored = go.AddComponent<BoxCollider2D>();
            authored.size = new Vector2(1f, 1f);
            authored.isTrigger = false;

            BoxCollider2D returned = KitchenPropFunctionsInstaller.EnsureInteractionCollider(go, new Vector2(2f, 2f), Vector2.zero);

            Assert.AreSame(authored, returned);
            Assert.AreEqual(new Vector2(1f, 1f), authored.size, "No se debe alterar un collider de autoría.");
            Assert.IsFalse(authored.isTrigger);
        }

        [Test]
        public void InstalledProps_DoNotAddLightsHalosOrRenderers()
        {
            var go = Track(new GameObject("Prop_Plant_Storage"));
            KitchenPropFunctionsInstaller.InstallComponent<PlantWateringFunction>(
                go, new Vector2(0.5f, 0.7f), new Vector2(0f, 0.3f));

            foreach (Component component in go.GetComponents<Component>())
            {
                string typeName = component.GetType().Name;
                Assert.IsFalse(typeName.Contains("Light"), $"R10: sin luces frontales en cocina (encontrado {typeName}).");
                Assert.IsFalse(typeName.Contains("Halo"), $"R10: sin halos frontales en cocina (encontrado {typeName}).");
            }
            Assert.IsNull(go.GetComponent<SpriteRenderer>(), "El instalador no debe crear sprites nuevos.");
        }

        // ------------------------------------------------------------------
        // 2. Plantas: riego diario por planta
        // ------------------------------------------------------------------

        [Test]
        public void Plants_WaterOncePerDay_PerPlant_AndAgainNextDay()
        {
            var a = Track(new GameObject("Prop_Plant_Wash")).AddComponent<PlantWateringFunction>();
            a.propID = "TEST_Plant_A";
            var b = Track(new GameObject("Prop_Plant_Storage")).AddComponent<PlantWateringFunction>();
            b.propID = "TEST_Plant_B";

            Assert.IsFalse(a.TryWater(0));
            Assert.IsTrue(a.TryWater(3), "Primer riego del día.");
            Assert.IsFalse(a.TryWater(3), "La misma planta no se riega dos veces el mismo día.");
            Assert.IsTrue(b.TryWater(3), "Cada planta lleva su propio estado diario.");
            Assert.IsTrue(a.IsWateredOnDay(3));
            Assert.IsTrue(b.IsWateredOnDay(3));
            Assert.IsTrue(a.TryWater(4), "Al día siguiente se puede regar otra vez.");
            Assert.IsFalse(a.IsWateredOnDay(3), "El estado diario se reemplaza por el nuevo día.");
        }

        [Test]
        public void PlantDailyState_StaleDayFromPreviousPlaythrough_DoesNotBlock()
        {
            KitchenPropDailyState.MarkToday("TEST_Plant_Stale", 10);
            Assert.IsTrue(KitchenPropDailyState.IsMarkedToday("TEST_Plant_Stale", 10));
            Assert.IsFalse(KitchenPropDailyState.IsMarkedToday("TEST_Plant_Stale", 1),
                "Un día guardado mayor al actual es de otra partida y no debe bloquear.");
            Assert.AreNotEqual(KitchenPropDailyState.DayKey("TEST_Plant_A"), KitchenPropDailyState.DayKey("TEST_Plant_B"));
        }

        [Test]
        public void Plant_FirstWaterOfDay_GrantsTwoXP_AndNotTheSecond()
        {
            var progressionGO = Track(new GameObject("Test_Progression"));
            ProgressionManager progression = progressionGO.AddComponent<ProgressionManager>();
            InstanceField(typeof(ProgressionManager)).SetValue(null, progression);

            var plant = Track(new GameObject("Prop_Plant_Dispatch")).AddComponent<PlantWateringFunction>();
            plant.propID = "TEST_Plant_A";
            Assert.IsTrue(plant.TryWater(7));
            Assert.AreEqual(PlantWateringFunction.WaterExperience, progression.CurrentExperience);
            Assert.IsFalse(plant.TryWater(7));
            Assert.AreEqual(PlantWateringFunction.WaterExperience, progression.CurrentExperience,
                "El segundo riego del día no debe dar XP.");
        }

        [Test]
        public void PlantSway_IsBoundedAndReturnsToRest()
        {
            Assert.AreEqual(0f, PlantWateringFunction.SwayAngleAt(0f), 0.001f);
            Assert.AreEqual(0f, PlantWateringFunction.SwayAngleAt(1f), 0.001f);
            for (int i = 0; i <= 20; i++)
            {
                float angle = PlantWateringFunction.SwayAngleAt(i / 20f);
                Assert.LessOrEqual(Mathf.Abs(angle), PlantWateringFunction.SwayMaxAngleDegrees + 0.001f);
            }
            Assert.Greater(PlantWateringFunction.SwayAngleAt(0.125f), 0f);
        }

        // ------------------------------------------------------------------
        // 3. Papelera: descarta descompuestos
        // ------------------------------------------------------------------

        [Test]
        public void WasteBin_DetectsSpoiledIngredientStates()
        {
            IngredientSO spoiled = TrackAsset(ScriptableObject.CreateInstance<IngredientSO>());
            spoiled.ingredientID = "ing_test_spoiled";
            spoiled.preservationState = PreservationState.Descompuesto;

            IngredientSO fresh = TrackAsset(ScriptableObject.CreateInstance<IngredientSO>());
            fresh.ingredientID = "ing_test_fresh";
            fresh.preservationState = PreservationState.Ambiente;

            Assert.IsTrue(WasteBinFunction.IsSpoiledItem(spoiled.ingredientID, spoiled));
            Assert.IsFalse(WasteBinFunction.IsSpoiledItem(fresh.ingredientID, fresh));
            Assert.IsFalse(WasteBinFunction.IsSpoiledItem("ing_descompresor", null));
            Assert.IsTrue(WasteBinFunction.IsSpoiledItem("Comida Descompuesta", null));
            Assert.IsTrue(WasteBinFunction.IsSpoiledItem(WasteBinFunction.SpoiledIngredientID, null),
                "El ítem canónico de comida descompuesta siempre es basura.");
        }

        [Test]
        public void WasteBin_DiscardsOnlySpoiledItems_FromInventory()
        {
            var inventoryGO = Track(new GameObject("Test_Inventory"));
            InventoryManager inventory = inventoryGO.AddComponent<InventoryManager>();
            InstanceField(typeof(InventoryManager)).SetValue(null, inventory);
            inventory.AddItem("ing_sal", 2);
            inventory.AddItem(WasteBinFunction.SpoiledIngredientID, 3);

            var bin = Track(new GameObject("Prop_WasteBin")).AddComponent<WasteBinFunction>();
            List<KeyValuePair<string, int>> discarded = bin.DiscardSpoiledFromInventory();

            Assert.AreEqual(3, WasteBinFunction.CountUnits(discarded));
            Assert.AreEqual(0, inventory.GetItemCount(WasteBinFunction.SpoiledIngredientID));
            Assert.AreEqual(2, inventory.GetItemCount("ing_sal"), "Los ingredientes sanos no se tocan.");
            Assert.AreEqual(0, bin.DiscardSpoiledFromInventory().Count, "Sin descompuestos no hay nada que botar.");
        }

        // ------------------------------------------------------------------
        // 4. Especiero: pista del día / stock de condimentos
        // ------------------------------------------------------------------

        [Test]
        public void SpiceShelf_FormatsSubstitutionHint_WithRealRecipeNames()
        {
            RecipeSO original = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            original.recipeID = "rec_cazuela";
            original.recipeName = "Cazuela de Pollo";
            RecipeSO substitute = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            substitute.recipeID = "rec_caldo";
            substitute.recipeName = "Caldo de Huesillos";

            string hint = SpiceShelfFunction.FormatSubstitutionHint(original, substitute);

            StringAssert.StartsWith(SpiceShelfFunction.HintPrefix, hint);
            StringAssert.Contains("Cazuela de Pollo", hint);
            StringAssert.Contains("Caldo de Huesillos", hint);
            StringAssert.Contains("→", hint);
        }

        [Test]
        public void SpiceShelf_FormatsCondimentStock_AndEmptyFallback()
        {
            var entries = new List<KeyValuePair<string, int>>
            {
                new KeyValuePair<string, int>("Sal", 2),
                new KeyValuePair<string, int>("Orégano", 1)
            };

            string line = SpiceShelfFunction.FormatCondimentStock(entries);
            StringAssert.StartsWith(SpiceShelfFunction.PantryPrefix, line);
            StringAssert.Contains("Sal x2", line);
            StringAssert.Contains("Orégano x1", line);

            Assert.AreEqual(SpiceShelfFunction.EmptyPantryMessage, SpiceShelfFunction.FormatCondimentStock(null));
            Assert.AreEqual(SpiceShelfFunction.EmptyPantryMessage, SpiceShelfFunction.FormatCondimentStock(new List<KeyValuePair<string, int>>()));
        }

        [Test]
        public void SpiceShelf_WithoutServices_FallsBackToEmptyPantry()
        {
            var shelf = Track(new GameObject("Prop_SpiceShelf_Low")).AddComponent<SpiceShelfFunction>();
            Assert.AreEqual(SpiceShelfFunction.EmptyPantryMessage, shelf.BuildDailyHint(),
                "Sin servicio de sustitución ni despensa, el aviso debe ser el fallback corto.");
        }

        // ------------------------------------------------------------------
        // 5. Carrito de servicio: ventana de 30 s y marcadores
        // ------------------------------------------------------------------

        [Test]
        public void ServiceCart_MarksReadyDishes_AndClearsOnStop()
        {
            var counterGO = Track(new GameObject("Test_DeliveryCounter"));
            DeliveryCounter counter = counterGO.AddComponent<DeliveryCounter>();
            InstanceField(typeof(DeliveryCounter)).SetValue(null, counter);

            var dishGO = Track(new GameObject("Test_ReadyDish"));
            DishInstance dish = dishGO.AddComponent<DishInstance>();
            counter.readyDishes.Add(dish);

            var cart = Track(new GameObject("Prop_CartService")).AddComponent<ServiceCartFunction>();
            cart.ActivateServiceWindow(ServiceCartFunction.ServiceWindowSeconds);

            Assert.IsTrue(cart.IsActive);
            Assert.AreEqual(ServiceCartFunction.ServiceWindowSeconds, cart.RemainingSeconds, 0.01f);
            Assert.AreEqual(1, cart.MarkedDishCount);

            Transform marker = dish.transform.Find(ServiceCartFunction.MarkerObjectName);
            Assert.IsNotNull(marker, "El plato listo debe quedar marcado con el ícono pequeño.");
            SpriteRenderer markerRenderer = marker.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(markerRenderer);
            Assert.AreEqual(markerRenderer.sprite != null, markerRenderer.enabled,
                "R27: sin sprite no debe renderizarse un cuadro blanco.");

            cart.StopService();
            Assert.IsFalse(cart.IsActive);
            Assert.AreEqual(0, cart.RefreshMarkers(), "Sin ventana activa no se recrean marcas.");
            Assert.AreEqual(0, cart.MarkedDishCount);
            Assert.IsNull(dish.transform.Find(ServiceCartFunction.MarkerObjectName));
        }

        [Test]
        public void ServiceCart_RemovesMarker_WhenDishLeavesCounter()
        {
            var counterGO = Track(new GameObject("Test_DeliveryCounter"));
            DeliveryCounter counter = counterGO.AddComponent<DeliveryCounter>();
            InstanceField(typeof(DeliveryCounter)).SetValue(null, counter);

            var dishGO = Track(new GameObject("Test_ReadyDish"));
            DishInstance dish = dishGO.AddComponent<DishInstance>();
            counter.readyDishes.Add(dish);

            var cart = Track(new GameObject("Prop_CartService")).AddComponent<ServiceCartFunction>();
            cart.ActivateServiceWindow(30f);
            Assert.AreEqual(1, cart.MarkedDishCount);

            Object.DestroyImmediate(dish);
            cart.RefreshMarkers();
            Assert.IsNull(dishGO.transform.Find(ServiceCartFunction.MarkerObjectName));
            dish = dishGO.AddComponent<DishInstance>();
            counter.readyDishes.Clear();
            counter.readyDishes.Add(dish);
            Assert.AreEqual(1, cart.RefreshMarkers());
            counter.readyDishes.Clear();
            cart.RefreshMarkers();

            Assert.AreEqual(0, cart.MarkedDishCount);
            Assert.IsNull(dish.transform.Find(ServiceCartFunction.MarkerObjectName),
                "Si el plato deja el mostrador, su marca desaparece.");
            cart.StopService();
        }

        // ------------------------------------------------------------------
        // 6. Prompts del contrato IInteractable
        // ------------------------------------------------------------------

        [Test]
        public void Props_ExposeNonEmptyInteractionPrompts()
        {
            var shelf = Track(new GameObject("Prop_SpiceShelf_Low")).AddComponent<SpiceShelfFunction>();
            var plant = Track(new GameObject("Prop_Plant_Wash")).AddComponent<PlantWateringFunction>();
            var bin = Track(new GameObject("Prop_WasteBin")).AddComponent<WasteBinFunction>();
            var cart = Track(new GameObject("Prop_CartService")).AddComponent<ServiceCartFunction>();

            Assert.IsNotEmpty(shelf.InteractionPrompt);
            Assert.IsNotEmpty(plant.InteractionPrompt);
            Assert.IsNotEmpty(bin.InteractionPrompt);
            Assert.IsNotEmpty(cart.InteractionPrompt);
            Assert.IsTrue(shelf.CanInteract);
            Assert.IsTrue(plant.CanInteract);
            Assert.IsTrue(bin.CanInteract);
            Assert.IsTrue(cart.CanInteract);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static FieldInfo InstanceField(System.Type type)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic;
            return type.GetField("<Instance>k__BackingField", flags)
                ?? type.GetField("_instance", flags)
                ?? throw new System.MissingFieldException(type.FullName, "Instance");
        }
    }
}
#endif
