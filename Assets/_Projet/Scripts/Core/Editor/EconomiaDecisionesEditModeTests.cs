#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Environment;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Fija las decisiones del dueño para economía/servicio inicial.
    /// Solo lectura de código/assets y pruebas en memoria: no toca SaveData real,
    /// no usa DontDestroyOnLoad, no usa reflexión.
    /// </summary>
    [Category("VDC_L4_12_ECONOMIA_DECISIONES")]
    public sealed class EconomiaDecisionesEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                UnityEngine.Object obj = createdObjects[i];
                if (obj != null)
                {
                    UnityEngine.Object.DestroyImmediate(obj);
                }
            }

            createdObjects.Clear();
            CookingStation.activeStations.Clear();
        }

        [Test]
        public void CapitalInicial_PartidaNueva_Es250000CLP()
        {
            Assert.AreEqual(250000, ChileEconomyPrices.InitialWorkingCapital,
                "La constante canónica de capital inicial debe ser 250000 CLP.");

            SaveData save = new SaveData();
            Assert.AreEqual(250000, save.coins,
                "Una partida nueva (SaveData por defecto) debe iniciar con 250000 CLP.");
        }

        [Test]
        public void ExpansionesVendibles_PreciosEntre220300y551600_TalComoHoy()
        {
            // Fuente de verdad runtime: ChileEconomyPrices.ApplyToLoadedResources()
            // aplica el mapa CLP canónico sobre los ExpansionSO cargados.
            ChileEconomyPrices.ApplyToLoadedResources();

            string[] sellableExpansionIds = { "exp_crafting", "exp_crops", "exp_terrace", "exp_market" };
            int[] expectedPrices = { 220300, 300000, 359100, 551600 };

            Assert.AreEqual(4, sellableExpansionIds.Length, "La decisión fija 4 expansiones vendibles.");

            for (int i = 0; i < sellableExpansionIds.Length; i++)
            {
                string expansionId = sellableExpansionIds[i];
                ExpansionSO expansion = Resources.Load<ExpansionSO>("Expansions/" + expansionId);

                Assert.IsNotNull(expansion, $"Debe existir el asset de expansión {expansionId}.");
                Assert.IsTrue(ExpansionCatalogGate.IsSellable(expansion.expansionID),
                    $"{expansionId} debe ser vendible según ExpansionCatalogGate.");
                Assert.AreEqual(expectedPrices[i], expansion.costGold,
                    $"{expansionId} debe conservar su precio CLP canónico actual.");
                Assert.That(expansion.costGold, Is.InRange(220300, 551600),
                    $"{expansionId} debe estar en el rango 220.300-551.600 CLP.");
            }

            // exp_kitchen existe pero no está a la venta (gate cerrado). Se verifica aparte
            // para que la decisión de "4 expansiones" quede trazable.
            ExpansionSO kitchen = Resources.Load<ExpansionSO>("Expansions/exp_kitchen");
            Assert.IsNotNull(kitchen, "Debe existir exp_kitchen como asset conservado.");
            Assert.IsFalse(ExpansionCatalogGate.IsSellable(kitchen.expansionID),
                "exp_kitchen no debe venderse mientras su sala interior no exista (ExpansionCatalogGate).");
            Assert.AreEqual(476300, kitchen.costGold,
                "exp_kitchen conserva su precio CLP canónico aunque no esté a la venta.");
            Assert.That(kitchen.costGold, Is.InRange(220300, 551600),
                "exp_kitchen también queda dentro del rango 220.300-551.600 CLP.");
        }

        [Test]
        public void ClientesSimultaneos_Niveles1y2_Maximo2_PorCodigoCanonico()
        {
            // La decisión pide máximo 2 simultáneos en niveles 1 y 2.
            // CustomerManager codifica esto en SpawnLimit (privado) y también en
            // maxSimultaneousCustomers=5 como techo global de niveles superiores.
            // Sin reflexión no podemos invocar SpawnLimit/CanAdmitCustomers; se fija
            // el contrato de código fuente y los valores públicos observables.
            string customerManagerSource = File.ReadAllText(
                Path.Combine(Application.dataPath, "_Projet/Scripts/Managers/CustomerManager.cs"));

            StringAssert.Contains("public int maxSimultaneousCustomers = 5;", customerManagerSource,
                "El techo global por defecto debe seguir siendo 5.");
            StringAssert.Contains("return level <= 2 ? Mathf.Min(2, maxSimultaneousCustomers) : maxSimultaneousCustomers;", customerManagerSource,
                "El límite efectivo de clientes simultáneos debe ser 2 en niveles 1 y 2.");

            // Cobertura runtime existente sin reflexión: OwnerDecisionsEditModeTests.Admission_RespectsLevelAndWholeParty
            // y QaProgresionEditModeTests.CustomerManager_Levels1And2_MaxTwoCustomers ya ejercitan este contrato.
            Assert.Pass("Contrato de límite por nivel verificado en fuente; ejecución runtime cubierta por pruebas existentes.");
        }

        [Test]
        public void Paciencia_SeMultiplicaPor0_6_MientrasLaCocinaTrabajaElPedido()
        {
            RecipeSO orderedRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            createdObjects.Add(orderedRecipe);
            orderedRecipe.recipeID = "rec_test_paciencia";
            orderedRecipe.recipeName = "Receta Paciencia";

            RecipeSO otherRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            createdObjects.Add(otherRecipe);
            otherRecipe.recipeID = "rec_test_otra";
            otherRecipe.recipeName = "Otra Receta";

            CustomerController diner = CreateInactiveCustomer(orderedRecipe);

            CookingStation station = CreateInactiveCookingStation(otherRecipe, StationState.Cooking);
            // OnEnable (al activar el GO) ya registra la estación en activeStations; evitar duplicados manuales.

            // Mide proporción (con cocina trabajando / sin match) para no acoplar el test a la hora/fase.
            // Receta distinta en cocina => baseline 1.0
            station.currentRecipe = otherRecipe;
            diner.currentPatience = 30f;
            diner.AdvancePatience(1f);
            float baselineDecay = 30f - diner.currentPatience;
            Assert.Greater(baselineDecay, 0f, "El decaimiento base de paciencia debe ser positivo.");

            // Misma receta en cocina => 0.6 del baseline
            station.currentRecipe = orderedRecipe;
            diner.currentPatience = 30f;
            diner.AdvancePatience(1f);
            float withKitchenDecay = 30f - diner.currentPatience;
            Assert.AreEqual(0.6f, withKitchenDecay / baselineDecay, 0.0001f,
                "Cuando la cocina trabaja el pedido del cliente, la paciencia debe decaer al 60% del decaimiento base.");

            // Mismo pedido pero estación ya no está cocinando => vuelve a baseline (1.0)
            station.currentState = StationState.DishReady;
            diner.currentPatience = 30f;
            diner.AdvancePatience(1f);
            float notCookingDecay = 30f - diner.currentPatience;
            Assert.AreEqual(1.0f, notCookingDecay / baselineDecay, 0.0001f,
                "La reducción 0.6 solo aplica mientras la cocina está trabajando el pedido (estado Cooking).");
        }

        [Test]
        public void ComedorInicial_Tiene4Mesas_TableWood_SegunPlanoCanonico()
        {
            Assert.AreEqual(4, DiningLayoutPlan.Tables.Length,
                "El comedor inicial debe tener exactamente 4 mesas.");
            Assert.AreEqual("table_wood", DiningLayoutPlan.StarterTableFurnitureId,
                "El mobiliario inicial humilde debe usar table_wood.");
            Assert.AreEqual("chair_wood", DiningLayoutPlan.StarterChairFurnitureId,
                "El mobiliario inicial humilde debe usar chair_wood.");

            for (int i = 0; i < DiningLayoutPlan.Tables.Length; i++)
            {
                DiningLayoutPlan.TableSpec table = DiningLayoutPlan.Tables[i];
                Assert.IsNotNull(table, $"La mesa {i + 1} no debe ser nula.");
                Assert.AreEqual("table_wood", table.furnitureId,
                    $"La mesa {table.id} debe ser table_wood.");
                Assert.AreEqual(2, table.size.x, $"La mesa {table.id} debe ser 2x2.");
                Assert.AreEqual(2, table.size.y, $"La mesa {table.id} debe ser 2x2.");
            }

            Assert.AreEqual(16, DiningLayoutPlan.Chairs.Length,
                "El plano inicial debe tener 16 sillas (4 por mesa de madera).");
            for (int i = 0; i < DiningLayoutPlan.Chairs.Length; i++)
            {
                DiningLayoutPlan.ChairSpec chair = DiningLayoutPlan.Chairs[i];
                Assert.AreEqual("chair_wood", chair.furnitureId,
                    $"La silla {chair.id} debe ser chair_wood.");
            }
        }

        private CustomerController CreateInactiveCustomer(RecipeSO orderedRecipe)
        {
            GameObject go = new GameObject("TestCustomer_Patience");
            go.SetActive(false);
            CustomerController customer = go.AddComponent<CustomerController>();
            createdObjects.Add(go);

            customer.currentState = CustomerState.WaitingForFood;
            customer.currentPatience = 30f;
            customer.maxPatience = 30f;
            customer.orderedDish = orderedRecipe;
            customer.assignedTable = null;
            return customer;
        }

        private CookingStation CreateInactiveCookingStation(RecipeSO recipe, StationState state)
        {
            GameObject go = new GameObject("TestStation_Patience");
            go.SetActive(false);
            CookingStation station = go.AddComponent<CookingStation>();
            createdObjects.Add(go);

            station.currentRecipe = recipe;
            station.currentState = state;
            // Activar para que isActiveAndEnabled sea true y OnEnable registre en activeStations
            // (el código de producción ignora estaciones inactivas).
            go.SetActive(true);
            // En EditMode el lifecycle puede no registrar OnEnable de forma fiable; garantizar setup.
            if (!CookingStation.activeStations.Contains(station))
                CookingStation.activeStations.Add(station);
            return station;
        }
    }
}
#endif
