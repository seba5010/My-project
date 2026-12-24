#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Discovery;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("QA_MAESTRIA")]
    public class MaestriaEditModeTests
    {
        private const BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private class MockSaveManager : SaveManager
        {
            private static readonly FieldInfo BaseCurrentSaveField =
                GetFieldInHierarchy(typeof(SaveManager), "currentSaveData");

            private SaveData mockData = new SaveData();
            public int MarkDirtyCallCount { get; private set; }

            public void SetMockSave(SaveData data)
            {
                mockData = data ?? new SaveData();
                mockData.NormalizeCollections();
                Assert.IsNotNull(BaseCurrentSaveField, "El campo SaveManager.currentSaveData debe existir.");
                BaseCurrentSaveField.SetValue(this, mockData);
            }

            public override SaveData CurrentSave
            {
                get => mockData;
                set => SetMockSave(value);
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                MarkDirtyCallCount++;
                isSaveDirty = true;
            }
        }

        private EditModeStaticScope scope;
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();

        private MockSaveManager mockSaveManager;
        private ProgressionManager progressionManager;
        private EconomyManager economyManager;
        private InventoryManager inventoryManager;
        private RecipeMasteryManager masteryManager;
        private RecipeManager recipeManager;
        private RecipeExperimentService experimentService;
        private RecipeMasteryUI masteryUI;

        [SetUp]
        public void SetUp()
        {
            DestroyPreexistingSingletons();

            scope = new EditModeStaticScope(
                typeof(SaveManager),
                typeof(ProgressionManager),
                typeof(EconomyManager),
                typeof(InventoryManager),
                typeof(RecipeMasteryManager),
                typeof(RecipeManager),
                typeof(RecipeExperimentService),
                typeof(RecipeMasteryUI),
                typeof(FloatingTextManager),
                typeof(TutorialManager));
            scope.IsolateEvents(typeof(EconomyManager));
            scope.IsolateEvents(typeof(RecipeExperimentService));

            // Mock de SaveManager en memoria: nunca invocar Awake (llama DontDestroyOnLoad) ni escribir disco.
            var saveGo = CreateActiveObject("QA_MockSaveManager");
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            var initialSave = new SaveData { level = 5, coins = 0, reputation = 10, hasStartedGame = true };
            initialSave.NormalizeCollections();
            mockSaveManager.SetMockSave(initialSave);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, mockSaveManager);

            var managersGo = CreateActiveObject("QA_MaestriaManagers");
            progressionManager = managersGo.AddComponent<ProgressionManager>();
            EditModeStaticScope.InstanceField(typeof(ProgressionManager)).SetValue(null, progressionManager);
            SetFieldChecked(progressionManager, "currentLevel", 5);

            economyManager = managersGo.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, economyManager);
            SetFieldChecked(economyManager, "coins", 0);
            SetFieldChecked(economyManager, "reputation", 10);

            inventoryManager = managersGo.AddComponent<InventoryManager>();
            EditModeStaticScope.InstanceField(typeof(InventoryManager)).SetValue(null, inventoryManager);

            masteryManager = managersGo.AddComponent<RecipeMasteryManager>();
            EditModeStaticScope.InstanceField(typeof(RecipeMasteryManager)).SetValue(null, masteryManager);

            recipeManager = managersGo.AddComponent<RecipeManager>();
            EditModeStaticScope.InstanceField(typeof(RecipeManager)).SetValue(null, recipeManager);

            // RecipeExperimentService llama DontDestroyOnLoad en Awake: solo registrar su Instance.
            experimentService = managersGo.AddComponent<RecipeExperimentService>();
            EditModeStaticScope.InstanceField(typeof(RecipeExperimentService)).SetValue(null, experimentService);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                InvokeOnDestroyIfPresent(masteryUI);
                InvokeOnDestroyIfPresent(experimentService);
                InvokeOnDestroyIfPresent(recipeManager);
                InvokeOnDestroyIfPresent(masteryManager);
                InvokeOnDestroyIfPresent(inventoryManager);
                InvokeOnDestroyIfPresent(economyManager);
                InvokeOnDestroyIfPresent(progressionManager);
                InvokeOnDestroyIfPresent(mockSaveManager);

                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
                createdObjects.Clear();

                for (int i = createdAssets.Count - 1; i >= 0; i--)
                {
                    if (createdAssets[i] != null)
                        UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
                createdAssets.Clear();
            }
            finally
            {
                masteryUI = null;
                experimentService = null;
                recipeManager = null;
                masteryManager = null;
                inventoryManager = null;
                economyManager = null;
                progressionManager = null;
                mockSaveManager = null;
                scope?.Dispose();
                scope = null;
            }
        }

        [Test]
        public void Estrellas_NoSubenDosVecesPorMismoPlato_YSubenAlAlcanzarUmbral()
        {
            RecipeSO recipe = CreateRecipe("qa_pastel_choclo", "Pastel de Choclo", sellPrice: 1000);
            recipeManager.allRecipes.Add(recipe);
            InitializeRecipeSystem();

            int upgradedEvents = 0;
            int lastStars = 0;
            GameEvents.OnRecipeMasteryUpgraded += (id, stars) =>
            {
                if (id == recipe.recipeID)
                {
                    upgradedEvents++;
                    lastStars = stars;
                }
            };

            // Token duplicado: no debe acreditar dos veces.
            Assert.IsTrue(masteryManager.RecordSuccessfulServing(recipe.recipeID, "visit_1"));
            LogAssert.Expect(LogType.Warning, "[RecipeMasteryManager] Token de servicio ya procesado: visit_1. Ignorando duplicado.");
            Assert.IsFalse(masteryManager.RecordSuccessfulServing(recipe.recipeID, "visit_1"));
            Assert.AreEqual(1, masteryManager.GetServings(recipe.recipeID));
            Assert.AreEqual(0, masteryManager.GetStars(recipe.recipeID));

            // Segundo servicio -> aún 0★.
            Assert.IsTrue(masteryManager.RecordSuccessfulServing(recipe.recipeID, "visit_2"));
            Assert.AreEqual(0, masteryManager.GetStars(recipe.recipeID));
            Assert.AreEqual(0, upgradedEvents);

            // Tercer servicio vía TryPayForMeal -> 1★ una sola vez; segunda llamada en la misma visita no paga ni sube.
            CustomerController customer = CreateCustomerForDish(recipe, patienceRatio: 1f);
            Assert.IsTrue(InvokeTryPayForMeal(customer));
            Assert.IsFalse(InvokeTryPayForMeal(customer));

            Assert.AreEqual(3, masteryManager.GetServings(recipe.recipeID));
            Assert.AreEqual(1, masteryManager.GetStars(recipe.recipeID));
            Assert.AreEqual(1, upgradedEvents);
            Assert.AreEqual(1, lastStars);

            // Cuarto servicio -> mantiene 1★ y no vuelve a disparar subida.
            Assert.IsTrue(masteryManager.RecordSuccessfulServing(recipe.recipeID, "visit_4"));
            Assert.AreEqual(1, masteryManager.GetStars(recipe.recipeID));
            Assert.AreEqual(1, upgradedEvents);
        }

        [Test]
        public void BonosMaestria_UnoPorCientoCincoMonedas_CuatroEstrellasPropina_NoAplicanAOtrasRecetas()
        {
            RecipeSO mastered = CreateRecipe("qa_cazuela", "Cazuela", sellPrice: 1000);
            RecipeSO unmastered = CreateRecipe("qa_humita", "Humita", sellPrice: 1000);
            recipeManager.allRecipes.Add(mastered);
            recipeManager.allRecipes.Add(unmastered);
            InitializeRecipeSystem();

            // 3 servicios para mastered -> 1★ (+5% monedas). unmastered sigue en 0★.
            for (int i = 0; i < 3; i++)
                Assert.IsTrue(masteryManager.RecordSuccessfulServing(mastered.recipeID, "m_" + i));

            Assert.AreEqual(1, masteryManager.GetStars(mastered.recipeID));
            Assert.AreEqual(0, masteryManager.GetStars(unmastered.recipeID));
            Assert.AreEqual(0.05f, masteryManager.GetCoinBonusMultiplier(mastered.recipeID), 0.0001f);
            Assert.AreEqual(0f, masteryManager.GetCoinBonusMultiplier(unmastered.recipeID), 0.0001f);

            // Receta sin estrellas: recibe exactamente el precio base (1000), sin bono.
            int coinsBeforeUnmastered = economyManager.Coins;
            CustomerController customerUnmastered = CreateCustomerForDish(unmastered, patienceRatio: 1f);
            Assert.IsTrue(InvokeTryPayForMeal(customerUnmastered));
            Assert.AreEqual(coinsBeforeUnmastered + 1000, economyManager.Coins);

            // Receta con 1★: recibe +5% monedas (1050) aplicado una sola vez, sin propina de 4★.
            int coinsBeforeOneStar = economyManager.Coins;
            CustomerController customerOneStar = CreateCustomerForDish(mastered, patienceRatio: 1f);
            Assert.IsTrue(InvokeTryPayForMeal(customerOneStar));
            Assert.AreEqual(coinsBeforeOneStar + 1050, economyManager.Coins);
            Assert.AreEqual(0L, economyManager.TotalRegularTips);

            // Subir mastered hasta 25 servicios -> 4★ (+5% monedas y +10% propina).
            for (int i = 4; i < 25; i++)
                Assert.IsTrue(masteryManager.RecordSuccessfulServing(mastered.recipeID, "m4_" + i));

            Assert.AreEqual(4, masteryManager.GetStars(mastered.recipeID));
            Assert.AreEqual(0.10f, masteryManager.GetTipBonusMultiplier(mastered.recipeID), 0.0001f);

            int coinsBeforeFourStars = economyManager.Coins;
            long tipsBeforeFourStars = economyManager.TotalRegularTips;
            CustomerController customerFourStars = CreateCustomerForDish(mastered, patienceRatio: 1f);
            Assert.IsTrue(InvokeTryPayForMeal(customerFourStars));

            // Ambos bonos se calculan sobre el precio base (CustomerController: masteryCoinBonus y masteryTipBonus usan payAmount):
            // 1000 + 50 (5% monedas) + 100 (10% propina) = 1150.
            Assert.AreEqual(coinsBeforeFourStars + 1150, economyManager.Coins);
            Assert.AreEqual(tipsBeforeFourStars + 100L, economyManager.TotalRegularTips);
        }

        [Test]
        public void RecetaExperimental_SeGuardaYNoSeRedescubreAlRecargar()
        {
            IngredientSO harina = CreateIngredient("qa_ing_harina", "Harina");
            IngredientSO queso = CreateIngredient("qa_ing_queso", "Queso");
            RecipeSO secret = CreateRecipe(
                "qa_empanada_queso",
                "Empanada de Queso",
                sellPrice: 1200,
                discoveryMode: RecipeDiscoveryMode.Experimentacion,
                experimentMethod: CookingMethod.Horneado);
            secret.requiredIngredients.Add(new IngredientRequirement { ingredient = harina, amount = 1 });
            secret.requiredIngredients.Add(new IngredientRequirement { ingredient = queso, amount = 1 });

            recipeManager.allRecipes.Add(secret);
            InitializeRecipeSystem();

            Assert.IsFalse(recipeManager.IsRecipeUnlocked(secret.recipeID));

            Assert.IsTrue(inventoryManager.AddItem(harina.ingredientID, 4));
            Assert.IsTrue(inventoryManager.AddItem(queso.ingredientID, 4));

            var selection = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = harina, amount = 1 },
                new IngredientRequirement { ingredient = queso, amount = 1 }
            };

            ExperimentEvaluation first = experimentService.TryExperiment(selection, CookingMethod.Horneado);
            Assert.AreEqual(ExperimentOutcome.Descubierta, first.outcome);
            Assert.IsTrue(recipeManager.IsRecipeUnlocked(secret.recipeID));
            CollectionAssert.Contains(mockSaveManager.CurrentSave.unlockedRecipes, secret.recipeID);
            Assert.Greater(mockSaveManager.MarkDirtyCallCount, 0);

            // Simular recarga desde el guardado persistido y verificar que no se vuelve a descubrir.
            InvokeMethodInHierarchy(recipeManager, "LoadUnlockedRecipes");
            Assert.IsTrue(recipeManager.IsRecipeUnlocked(secret.recipeID));

            // El servicio impone 0,5 s entre intentos (anti-spam intencional) y en EditMode el reloj no avanza.
            var cooldownField = typeof(RecipeExperimentService).GetField("nextAllowedAttemptTime", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(cooldownField, "RecipeExperimentService.nextAllowedAttemptTime debe existir.");
            cooldownField.SetValue(experimentService, 0f);

            ExperimentEvaluation second = experimentService.TryExperiment(selection, CookingMethod.Horneado);
            Assert.AreEqual(ExperimentOutcome.YaConocida, second.outcome);
            Assert.AreEqual(0, masteryManager.GetServings(secret.recipeID),
                "Descubrir una experimental no debe otorgar servicios de maestría.");
        }

        [Test]
        public void PrerequisitosDeMaestria_BloqueanDesbloqueoHastaCumplirEstrellas()
        {
            RecipeSO baseRecipe = CreateRecipe("qa_base_sopa", "Sopa Base", sellPrice: 800);
            RecipeSO gatedRecipe = CreateRecipe("qa_sopa_especial", "Sopa Especial", sellPrice: 1500);
            gatedRecipe.requiredMasteryRecipeID = baseRecipe.recipeID;
            gatedRecipe.requiredMasteryStars = 1;

            recipeManager.allRecipes.Add(baseRecipe);
            recipeManager.allRecipes.Add(gatedRecipe);
            InitializeRecipeSystem();

            Assert.IsTrue(recipeManager.IsRecipeUnlocked(baseRecipe.recipeID));
            Assert.IsFalse(recipeManager.IsRecipeUnlocked(gatedRecipe.recipeID),
                "La receta con prerrequisito de maestría no debe desbloquearse con 0 estrellas.");

            // 2 servicios -> aún 0★: sigue bloqueada.
            Assert.IsTrue(masteryManager.RecordSuccessfulServing(baseRecipe.recipeID, "p1"));
            Assert.IsTrue(masteryManager.RecordSuccessfulServing(baseRecipe.recipeID, "p2"));
            recipeManager.EvaluateMasteryUnlocks(false);
            Assert.IsFalse(recipeManager.IsRecipeUnlocked(gatedRecipe.recipeID));

            // 3er servicio -> 1★: OnStarUpgraded evalúa y desbloquea gatedRecipe.
            Assert.IsTrue(masteryManager.RecordSuccessfulServing(baseRecipe.recipeID, "p3"));
            Assert.AreEqual(1, masteryManager.GetStars(baseRecipe.recipeID));
            Assert.IsTrue(recipeManager.IsRecipeUnlocked(gatedRecipe.recipeID));
        }

        [Test]
        public void PantallaMaestria_SeActualizaTrasCocinarTanda()
        {
            RecipeSO recipe = CreateRecipe("qa_completo", "Completo Italiano", sellPrice: 1200);
            recipeManager.allRecipes.Add(recipe);
            InitializeRecipeSystem();

            var uiRoot = CreateActiveObject("QA_RecipeMasteryUI");
            var listGo = CreateActiveObject("ListContainer", uiRoot.transform);
            var summaryGo = CreateActiveObject("SummaryText", uiRoot.transform);
            masteryUI = uiRoot.AddComponent<RecipeMasteryUI>();
            masteryUI.panelRoot = uiRoot;
            masteryUI.listContainer = listGo.transform;
            masteryUI.totalStarsText = summaryGo.AddComponent<Text>();
            EditModeStaticScope.InstanceField(typeof(RecipeMasteryUI)).SetValue(null, masteryUI);

            InvokeMethodInHierarchy(masteryUI, "SubscribeEvents");
            masteryUI.Open();

            Text detailBefore = FindCardDetailText(listGo.transform, recipe.recipeID);
            Assert.IsNotNull(detailBefore);
            StringAssert.Contains("(0 tandas)", detailBefore.text);

            // Simular depósito/cocción de una tanda desde cocina.
            recipeManager.RecordProductionBatch(recipe.recipeID);

            Text detailAfter = FindCardDetailText(listGo.transform, recipe.recipeID);
            Assert.IsNotNull(detailAfter);
            StringAssert.Contains("(1 tandas)", detailAfter.text);
        }

        private void InitializeRecipeSystem()
        {
            InvokeMethodInHierarchy(masteryManager, "HydrateRecords", mockSaveManager.CurrentSave);
            InvokeMethodInHierarchy(recipeManager, "LoadUnlockedRecipes");
        }

        private RecipeSO CreateRecipe(
            string id,
            string displayName,
            int sellPrice,
            RecipeDiscoveryMode discoveryMode = RecipeDiscoveryMode.Automatico,
            CookingMethod experimentMethod = CookingMethod.Ninguno)
        {
            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = id;
            recipe.recipeName = displayName;
            recipe.sellPrice = sellPrice;
            recipe.experienceReward = 20;
            recipe.unlockLevel = 1;
            recipe.discoveryMode = discoveryMode;
            recipe.experimentMethod = experimentMethod;
            createdAssets.Add(recipe);
            return recipe;
        }

        private IngredientSO CreateIngredient(string id, string displayName)
        {
            IngredientSO ing = ScriptableObject.CreateInstance<IngredientSO>();
            ing.ingredientID = id;
            ing.ingredientName = displayName;
            createdAssets.Add(ing);
            return ing;
        }

        private CustomerController CreateCustomerForDish(RecipeSO dish, float patienceRatio)
        {
            CustomerSO customerSO = ScriptableObject.CreateInstance<CustomerSO>();
            customerSO.customerID = "qa_customer";
            customerSO.basePatienceSeconds = 60f;
            customerSO.tipProbability = 0f;
            customerSO.tipMultiplier = 1f;
            customerSO.reputationReward = 1;
            customerSO.bonusXP = 0;
            createdAssets.Add(customerSO);

            GameObject go = CreateActiveObject("QA_Customer_" + dish.recipeID);
            CustomerController customer = go.AddComponent<CustomerController>();
            customer.customerData = customerSO;
            customer.orderedDish = dish;
            customer.maxPatience = 60f;
            customer.currentPatience = 60f * Mathf.Clamp01(patienceRatio);
            InvokeMethodInHierarchy(customer, "EnsureCustomerSessionId");
            return customer;
        }

        private bool InvokeTryPayForMeal(CustomerController customer)
        {
            MethodInfo method = GetMethodInHierarchy(typeof(CustomerController), "TryPayForMeal");
            Assert.IsNotNull(method, "El método CustomerController.TryPayForMeal debe existir.");
            object[] args = new object[] { false, 0f };
            return (bool)method.Invoke(customer, args);
        }

        private static Text FindCardDetailText(Transform listContainer, string recipeID)
        {
            Transform card = listContainer.Find("MasteryCard_" + recipeID);
            if (card == null) return null;
            Transform detail = card.Find("Detail");
            return detail != null ? detail.GetComponent<Text>() : null;
        }

        private GameObject CreateActiveObject(string name, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.SetActive(true);
            createdObjects.Add(go);
            return go;
        }

        private static void SetFieldChecked(object target, string fieldName, object value)
        {
            FieldInfo field = GetFieldInHierarchy(target.GetType(), fieldName);
            Assert.IsNotNull(field, $"El campo {target.GetType().Name}.{fieldName} debe existir.");
            field.SetValue(target, value);
        }

        private static FieldInfo GetFieldInHierarchy(Type type, string name)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                FieldInfo field = current.GetField(name, AnyInstance);
                if (field != null) return field;
            }
            return null;
        }

        private static MethodInfo GetMethodInHierarchy(Type type, string name)
        {
            for (Type current = type; current != null; current = current.BaseType)
            {
                MethodInfo method = current.GetMethod(name, AnyInstance);
                if (method != null) return method;
            }
            return null;
        }

        private static void InvokeMethodInHierarchy(object target, string methodName, params object[] args)
        {
            MethodInfo method = GetMethodInHierarchy(target.GetType(), methodName);
            Assert.IsNotNull(method, $"El método {target.GetType().Name}.{methodName} debe existir.");
            method.Invoke(target, args);
        }

        private static void InvokeOnDestroyIfPresent(Component component)
        {
            if (component == null) return;
            MethodInfo onDestroy = GetMethodInHierarchy(component.GetType(), "OnDestroy");
            if (onDestroy != null && onDestroy.GetParameters().Length == 0)
                onDestroy.Invoke(component, null);
        }

        private static void DestroyPreexistingSingletons()
        {
            DestroyAllOfType<RecipeMasteryUI>();
            DestroyAllOfType<RecipeExperimentService>();
            DestroyAllOfType<RecipeManager>();
            DestroyAllOfType<RecipeMasteryManager>();
            DestroyAllOfType<InventoryManager>();
            DestroyAllOfType<EconomyManager>();
            DestroyAllOfType<ProgressionManager>();
            DestroyAllOfType<SaveManager>();
        }

        private static void DestroyAllOfType<T>() where T : Component
        {
            T[] found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                if (found[i] == null) continue;
                InvokeOnDestroyIfPresent(found[i]);
                UnityEngine.Object.DestroyImmediate(found[i].gameObject);
            }
        }
    }
}
#endif
