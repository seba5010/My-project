using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// El dueño (2026-12-24): "siento que los tiempos no cuadran". Un pedido debe poder cumplirse a
    /// buen ritmo contando cocción, etapas previas, traslados y cola, con cualquier tipo de cliente.
    /// </summary>
    public class TiemposServicioEditModeTests
    {
        private const float Buffer = 18f;
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<Object> created = new List<Object>();

        private T Track<T>(T item) where T : Object { created.Add(item); return item; }

        private T Make<T>() where T : Component
        {
            var go = Track(new GameObject(typeof(T).Name));
            go.SetActive(false);
            return go.AddComponent<T>();
        }

        [TearDown]
        public void TearDown()
        {
            CookingStation.allActiveStations.RemoveAll(s => s == null || created.Contains(s.gameObject));
            ApplianceWorkstation.Active.RemoveAll(a => a == null || created.Contains(a.gameObject));
            foreach (var item in created) if (item != null) Object.DestroyImmediate(item);
            created.Clear();
        }

        private static IEnumerable<RecipeSO> SellableDishes(RecipeSO[] recipes)
        {
            foreach (var recipe in recipes)
                if (recipe != null && recipe.outputIngredient == null && recipe.sellPrice > 0) yield return recipe;
        }

        [Test]
        public void TodoPlato_AlcanzaATiempo_ConCualquierCliente_DesdeCero()
        {
            var recipes = Resources.LoadAll<RecipeSO>("Recipes");
            var crafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            var customers = Resources.LoadAll<CustomerSO>("Customers");
            Assert.Greater(customers.Length, 0);
            int count = 0;
            foreach (var recipe in SellableDishes(recipes))
            {
                var work = RecipePreparationTime.EstimateService(recipe, recipes, crafts);
                float real = CustomerController.ComputeExpectedServiceSeconds(work.seconds, work.stages, Buffer);
                foreach (var customer in customers)
                {
                    float patience = CustomerController.ComputeServicePatience(
                        customer.basePatienceSeconds, work.seconds, work.stages, 0f, Buffer);
                    // Hora punta (1,15) sin contar siquiera el alivio de 0,6 mientras se cocina.
                    Assert.Greater(patience, real * 1.15f, recipe.recipeID + " con " + customer.customerID);
                }
                count++;
            }
            Assert.Greater(count, 50);
        }

        [Test]
        public void ClienteNormal_ABuenRitmo_QuedaContentoParaDarPropina()
        {
            var recipes = Resources.LoadAll<RecipeSO>("Recipes");
            var crafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            foreach (var recipe in SellableDishes(recipes))
            {
                var work = RecipePreparationTime.EstimateService(recipe, recipes, crafts);
                float real = CustomerController.ComputeExpectedServiceSeconds(work.seconds, work.stages, Buffer);
                float patience = CustomerController.ComputeServicePatience(60f, work.seconds, work.stages, 0f, Buffer);
                // Los segundos de cocción y elaboración corren a 0,6; traslados y toques, a ritmo normal.
                float spent = work.seconds * 0.6f + (real - work.seconds);
                Assert.Greater(1f - spent / patience, 0.5f, recipe.recipeID + " debe terminar satisfecho");
            }
        }

        [Test]
        public void ElCaracterDelCliente_SigueImportandoEnPlatosLargos()
        {
            float impatient = CustomerController.ComputeServicePatience(30f, 40f, 5, 0f, Buffer);
            float normal = CustomerController.ComputeServicePatience(60f, 40f, 5, 0f, Buffer);
            float generous = CustomerController.ComputeServicePatience(75f, 40f, 5, 0f, Buffer);
            Assert.Less(impatient, normal);
            Assert.Less(normal, generous);
        }

        [Test]
        public void PlatoRapido_ConservaLaPacienciaBase()
        {
            Assert.AreEqual(60f, CustomerController.ComputeServicePatience(60f, 6f, 0, 0f, Buffer), 0.001f);
        }

        [Test]
        public void PedidosEnCola_DanMasEspera_ConTope()
        {
            float alone = CustomerController.ComputeServicePatience(60f, 30f, 3, 0f, Buffer);
            float queued = CustomerController.ComputeServicePatience(60f, 30f, 3, 40f, Buffer);
            float huge = CustomerController.ComputeServicePatience(60f, 30f, 3, 5000f, Buffer);
            Assert.Greater(queued, alone);
            Assert.AreEqual(CustomerController.ComputeServicePatience(60f, 30f, 3, CustomerController.MaxQueueSeconds, Buffer), huge, 0.001f);
        }

        [Test]
        public void Etapas_CuentanCadaTandaNecesaria()
        {
            var chopped = Track(ScriptableObject.CreateInstance<IngredientSO>());
            chopped.ingredientID = "qa_picado";
            var craft = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            craft.resultIngredient = chopped; craft.resultAmount = 1; craft.craftTimeSeconds = 5f;
            var dish = Track(ScriptableObject.CreateInstance<RecipeSO>());
            dish.recipeID = "qa_plato"; dish.cookTimeSeconds = 10f;
            dish.requiredIngredients = new List<IngredientRequirement> { new IngredientRequirement { ingredient = chopped, amount = 2 } };

            var work = RecipePreparationTime.EstimateService(dish, new List<RecipeSO>(), new List<CraftingRecipeSO> { craft });
            Assert.AreEqual(2, work.stages);
            Assert.AreEqual(20f, work.seconds, 0.001f);
        }

        [Test]
        public void PrepararInsumoDelPlato_TambienCalmaAlCliente()
        {
            var chopped = Track(ScriptableObject.CreateInstance<IngredientSO>());
            chopped.ingredientID = "qa_dorado";
            var dish = Track(ScriptableObject.CreateInstance<RecipeSO>());
            dish.recipeID = "qa_plato_dorado";
            dish.requiredIngredients = new List<IngredientRequirement> { new IngredientRequirement { ingredient = chopped, amount = 1 } };
            var step = Track(ScriptableObject.CreateInstance<RecipeSO>());
            step.recipeID = "qa_paso"; step.outputIngredient = chopped;

            var diner = Make<CustomerController>();
            diner.orderedDish = dish; diner.currentState = CustomerState.WaitingForFood; diner.maxPatience = 60f;
            var station = Make<CookingStation>();
            station.gameObject.SetActive(true);
            if (!CookingStation.allActiveStations.Contains(station)) CookingStation.allActiveStations.Add(station);

            station.currentRecipe = step;
            float Decay(StationState state)
            {
                station.currentState = state;
                diner.currentPatience = 30f;
                diner.AdvancePatience(1f);
                return 30f - diner.currentPatience;
            }
            float idle = Decay(StationState.Idle);
            Assert.AreEqual(0.6f, Decay(StationState.Cooking) / idle, 0.001f);
            Assert.AreEqual(0.6f, Decay(StationState.Preparing) / idle, 0.001f);
            Assert.AreEqual(1f, Decay(StationState.DishReady) / idle, 0.001f);
        }

        [Test]
        public void Grupo_SiUnoSeCansa_QuienYaComeSeQuedaYPaga()
        {
            var partyGO = Track(new GameObject("Grupo"));
            var party = partyGO.AddComponent<CustomerPartyController>();
            CustomerController Member()
            {
                var member = Track(new GameObject("Comensal")).AddComponent<CustomerController>();
                return member;
            }
            var eating = Member(); var tired = Member();
            party.Setup(PartyType.Pareja, new List<CustomerController> { eating, tired });
            eating.currentState = CustomerState.Eating;
            tired.currentState = CustomerState.WaitingForFood;
            tired.maxPatience = 30f; tired.currentPatience = 0f;

            var table = Track(new GameObject("Mesa")).AddComponent<Table>();
            var chairA = Track(new GameObject("SillaA")).AddComponent<Chair>();
            var chairB = Track(new GameObject("SillaB")).AddComponent<Chair>();
            table.chairs = new List<Chair> { chairA, chairB };
            party.targetTable = table; table.currentParty = party; table.isReserved = true;
            eating.assignedTable = tired.assignedTable = table;
            eating.assignedChair = chairA; tired.assignedChair = chairB;

            var wait = typeof(CustomerController).GetMethod("WaitEatPayAndLeave", Private);
            var routine = (IEnumerator)wait.Invoke(tired, new object[] { true });
            routine.MoveNext();

            Assert.AreEqual(CustomerState.Leaving, tired.currentState);
            Assert.AreEqual(CustomerState.Eating, eating.currentState, "Quien ya tiene su plato no puede irse sin pagar.");
            Assert.AreSame(party, table.currentParty, "La mesa sigue siendo del grupo hasta que termine.");
            Assert.IsFalse(party.hasFinishedEating);
        }

        [Test]
        public void TareaAnotada_SeCancelaConLaTarea()
        {
            var chef = Track(new GameObject("Chef")).AddComponent<KitchenActor>();
            var table = Track(new GameObject("Mesa")).AddComponent<Table>();
            var enqueue = typeof(KitchenActor).GetMethod("Enqueue", Private);
            Assert.IsTrue((bool)enqueue.Invoke(chef, new object[] { table }));
            Assert.IsTrue((bool)enqueue.Invoke(chef, new object[] { table }), "Repetir el toque no duplica la tarea.");
            var queue = (System.Collections.ICollection)typeof(KitchenActor).GetField("queuedTasks", Private).GetValue(chef);
            Assert.AreEqual(1, queue.Count);
            chef.CancelTask();
            Assert.AreEqual(0, queue.Count);
        }
    }
}
