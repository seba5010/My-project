#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public class TableOrderCohesionAndVariationEditModeTests
    {
        private List<Object> createdObjects;
        private RecipeManager recipeManager;
        private CookingStation station;
        private RecipeSO pizzaRecipe;
        private RecipeSO cakeRecipe;
        private RecipeSO cazuelaRecipe;
        private RecipeSO teaRecipe;

        [SetUp]
        public void SetUp()
        {
            createdObjects = new List<Object>();
            CookingStation.allActiveStations.Clear();

            var rmGo = new GameObject("RecipeManager_Test");
            createdObjects.Add(rmGo);
            recipeManager = rmGo.AddComponent<RecipeManager>();

            var stationGo = new GameObject("CookingStation_Test");
            createdObjects.Add(stationGo);
            station = stationGo.AddComponent<CookingStation>();
            station.stationType = StationType.Cocina;
            CookingStation.allActiveStations.Add(station);

            pizzaRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            pizzaRecipe.recipeID = "rec_pizza";
            pizzaRecipe.recipeName = "Pizza Margarita";
            pizzaRecipe.category = RecipeCategory.PlatoPrincipal;
            pizzaRecipe.requiredStation = StationType.Cocina;
            createdObjects.Add(pizzaRecipe);

            cakeRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            cakeRecipe.recipeID = "rec_queque_chocolate";
            cakeRecipe.recipeName = "Queque de Chocolate";
            cakeRecipe.category = RecipeCategory.Postre;
            cakeRecipe.requiredStation = StationType.Cocina;
            createdObjects.Add(cakeRecipe);

            cazuelaRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            cazuelaRecipe.recipeID = "rec_cazuela";
            cazuelaRecipe.recipeName = "Cazuela de Vacuno";
            cazuelaRecipe.category = RecipeCategory.PlatoPrincipal;
            cazuelaRecipe.requiredStation = StationType.Cocina;
            createdObjects.Add(cazuelaRecipe);

            teaRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            teaRecipe.recipeID = "rec_te";
            teaRecipe.recipeName = "Te Silvestre";
            teaRecipe.category = RecipeCategory.Bebida;
            teaRecipe.requiredStation = StationType.Cocina;
            createdObjects.Add(teaRecipe);

            recipeManager.allRecipes = new List<RecipeSO> { pizzaRecipe, cakeRecipe, cazuelaRecipe, teaRecipe };
            foreach (var r in recipeManager.allRecipes)
            {
                recipeManager.UnlockRecipe(r.recipeID);
            }
            recipeManager.ClearRecentTableOrders();
        }

        [TearDown]
        public void TearDown()
        {
            CookingStation.allActiveStations.Clear();
            if (recipeManager != null)
            {
                recipeManager.ClearRecentTableOrders();
            }
            if (createdObjects != null)
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();
            }
        }

        [Test]
        public void CompanionWithMainDish_HeavilyPrioritizesMainDishOverDessert()
        {
            // Simular la situación de la imagen: un comensal pide pizza y el otro decide comanda
            var candidates = new List<RecipeSO> { pizzaRecipe, cakeRecipe };

            // Con pizza como plato del compañero de mesa:
            // Debe elegir pizza (o plato principal) y NO el queque de chocolate
            int pizzaChosenCount = 0;
            int cakeChosenCount = 0;
            int iterations = 100;

            for (int i = 0; i < iterations; i++)
            {
                var chosen = recipeManager.ChooseOrderRecipe(candidates, tableCompanionDish: pizzaRecipe);
                if (chosen == pizzaRecipe) pizzaChosenCount++;
                if (chosen == cakeRecipe) cakeChosenCount++;
            }

            Assert.Greater(pizzaChosenCount, 95, "El plato fuerte (pizza) debe ser elegido con abrumadora prioridad al estar con un companero comiendo plato fuerte.");
            Assert.LessOrEqual(cakeChosenCount, 5, "El postre aislado (queque de chocolate) no debe pedirse como comida principal junto a una pizza.");
        }

        [Test]
        public void CompanionWithDessert_HarmonizesWithDessertOrTeaOverHeavyStew()
        {
            // Si el compañero pide queque/dulce (Once o merienda):
            // Debe favorecer el queque o té frente a una cazuela caliente pesada
            var candidates = new List<RecipeSO> { cazuelaRecipe, cakeRecipe, teaRecipe };

            int sweetOrTeaCount = 0;
            int cazuelaCount = 0;
            int iterations = 100;

            for (int i = 0; i < iterations; i++)
            {
                var chosen = recipeManager.ChooseOrderRecipe(candidates, tableCompanionDish: cakeRecipe);
                if (chosen == cakeRecipe || chosen == teaRecipe) sweetOrTeaCount++;
                if (chosen == cazuelaRecipe) cazuelaCount++;
            }

            Assert.Greater(sweetOrTeaCount, 90, "En una mesa con postre/merienda, los comensales deben armonizar con dulces o bebidas.");
            Assert.LessOrEqual(cazuelaCount, 10, "La cazuela pesada debe estar suprimida en una mesa dulce de once.");
        }

        [Test]
        public void CrossTableRotation_ReducesWeightOfRecentlyOrderedDishForNewTable()
        {
            // Mesa 1 pide pizza
            recipeManager.RecordTableOrder(pizzaRecipe.recipeID);

            Assert.AreEqual(1, recipeManager.RecentTableOrderIDs.Count);
            Assert.AreEqual("rec_pizza", recipeManager.RecentTableOrderIDs[0]);

            // Mesa 2 tiene candidatos pizza y cazuela
            var candidates = new List<RecipeSO> { pizzaRecipe, cazuelaRecipe };

            int cazuelaChosenCount = 0;
            int pizzaChosenCount = 0;
            int iterations = 100;

            for (int i = 0; i < iterations; i++)
            {
                var chosen = recipeManager.ChooseOrderRecipe(candidates, tableCompanionDish: null, isNewTableLead: true);
                if (chosen == cazuelaRecipe) cazuelaChosenCount++;
                if (chosen == pizzaRecipe) pizzaChosenCount++;
            }

            // Cazuela debe salir elegida más veces que pizza gracias a la rotación anti-monotonía
            Assert.Greater(cazuelaChosenCount, pizzaChosenCount, "La cazuela debe tener mayor peso debido a la rotación anti-monotonía que penaliza el plato de la mesa previa.");
        }

        [Test]
        public void TableCoordinatedDish_SynchronizesBetweenTableAndCustomers()
        {
            var tableGo = new GameObject("Table_Test");
            createdObjects.Add(tableGo);
            var table = tableGo.AddComponent<Table>();

            var custGo1 = new GameObject("Customer1_Test");
            createdObjects.Add(custGo1);
            var cust1 = custGo1.AddComponent<CustomerController>();
            cust1.assignedTable = table;

            var custGo2 = new GameObject("Customer2_Test");
            createdObjects.Add(custGo2);
            var cust2 = custGo2.AddComponent<CustomerController>();
            cust2.assignedTable = table;

            // Cliente 1 lidera la mesa y fija su comanda
            cust1.orderedDish = pizzaRecipe;
            cust1.RegisterTableLeadDish(pizzaRecipe);

            Assert.AreEqual(pizzaRecipe, table.tableCoordinatedDish, "La mesa debe registrar el plato lider coordinado.");

            // Cliente 2 consulta el plato del companero
            var companionDish = cust2.GetTableCompanionDish();
            Assert.AreEqual(pizzaRecipe, companionDish, "El cliente 2 debe detectar correctamente el plato del cliente 1 en la misma mesa.");

            // Al limpiar la mesa, se resetea la coordinación
            table.FinishCleaning();
            Assert.IsNull(table.tableCoordinatedDish, "Al terminar la limpieza de la mesa, el plato coordinado debe resetearse a null.");
        }

        [Test]
        public void PartyCoordinatedDish_SynchronizesBetweenPartyMembers()
        {
            var partyGo = new GameObject("Party_Test");
            createdObjects.Add(partyGo);
            var party = partyGo.AddComponent<CustomerPartyController>();

            var custGo1 = new GameObject("PartyCust1_Test");
            createdObjects.Add(custGo1);
            var cust1 = custGo1.AddComponent<CustomerController>();
            cust1.partyController = party;

            var custGo2 = new GameObject("PartyCust2_Test");
            createdObjects.Add(custGo2);
            var cust2 = custGo2.AddComponent<CustomerController>();
            cust2.partyController = party;

            party.members = new List<CustomerController> { cust1, cust2 };

            // Cliente 1 registra plato en la partida
            cust1.orderedDish = pizzaRecipe;
            cust1.RegisterTableLeadDish(pizzaRecipe);

            Assert.AreEqual(pizzaRecipe, party.partyCoordinatedDish, "El partyController debe sincronizar el plato coordinado de la partida.");

            // Cliente 2 consulta el plato del companero
            var companionDish = cust2.GetTableCompanionDish();
            Assert.AreEqual(pizzaRecipe, companionDish, "El miembro 2 debe obtener el plato coordinado del miembro 1.");
        }
    }
}
#endif
