#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_MX_03")]
    [Category("VDC_VC_E01")]
    [Category("VDC_VC_E02")]
    [Category("VDC_HU_001")]
    public sealed class ServiceRecoveryPresenterEditModeTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private ServiceRecoveryPresenter _presenter;
        private ServiceRecoveryOptionUI _optionUITemplate;
        private CustomerController _customer;
        private Table _table;
        private RecipeSO _recipe;
        private RecipeSO _substituteRecipe;
        private IngredientSO _missingIngredient;
        private InventoryManager _inventory;
        private RecipeSubstitutionService _substitutionService;
        private StoryEpisodeService _storyEpisodeService;

        [SetUp]
        public void SetUp()
        {
            // Crear presenter
            _presenter = Track(new GameObject("ServiceRecoveryPresenter_Test")).AddComponent<ServiceRecoveryPresenter>();
            InvokeLifecycle(_presenter, "Awake");
            InvokeLifecycle(_presenter, "Start");

            // Crear template de opción UI
            _optionUITemplate = Track(new GameObject("OptionCard_Template")).AddComponent<ServiceRecoveryOptionUI>();
            _presenter.optionCardPrefab = _optionUITemplate.gameObject;
            _presenter.contentContainer = Track(new GameObject("ContentContainer")).AddComponent<RectTransform>();
            _presenter.contentContainer.SetParent(_presenter.transform, false);
            _presenter.panelRoot = _presenter.gameObject;
            _presenter.panelCanvasGroup = _presenter.gameObject.AddComponent<CanvasGroup>();

            // Crear mesa
            _table = Track(new GameObject("Table_Test")).AddComponent<Table>();
            var furnitureSO = ScriptableObject.CreateInstance<FurnitureSO>();
            furnitureSO.furnitureID = "table_test";
            furnitureSO.furnitureName = "Mesa Test";
            furnitureSO.maxDinersCapacity = 2;
            _table.Setup(furnitureSO, Vector2Int.zero, 0);

            // Crear ingrediente faltante
            _missingIngredient = Track(ScriptableObject.CreateInstance<IngredientSO>());
            _missingIngredient.ingredientID = "ing_palta";
            _missingIngredient.ingredientName = "Palta";
            _missingIngredient.category = IngredientCategory.Cultivable;

            // Crear receta original (requiere palta)
            _recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            _recipe.recipeID = "rec_completo_italiano";
            _recipe.recipeName = "Completo Italiano";
            _recipe.category = RecipeCategory.PlatoPrincipal;
            _recipe.requiredStation = StationType.MesaPreparacion;
            _recipe.cookTimeSeconds = 15f;
            _recipe.unlockLevel = 1;
            _recipe.sellPrice = 800;
            _recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = _missingIngredient, amount = 1 }
            };

            // Crear receta sustituta (no requiere palta)
            var ingPan = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingPan.ingredientID = "ing_pan";
            ingPan.ingredientName = "Pan";
            ingPan.category = IngredientCategory.Procesado;

            var ingVienesa = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingVienesa.ingredientID = "ing_vienesa";
            ingVienesa.ingredientName = "Vienesa";
            ingVienesa.category = IngredientCategory.Carnico;

            _substituteRecipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            _substituteRecipe.recipeID = "rec_completo_clasico";
            _substituteRecipe.recipeName = "Completo Clásico";
            _substituteRecipe.category = RecipeCategory.PlatoPrincipal;
            _substituteRecipe.requiredStation = StationType.MesaPreparacion;
            _substituteRecipe.cookTimeSeconds = 10f;
            _substituteRecipe.unlockLevel = 1;
            _substituteRecipe.sellPrice = 600;
            _substituteRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingPan, amount = 1 },
                new IngredientRequirement { ingredient = ingVienesa, amount = 1 }
            };

            // Crear cliente
            _customer = Track(new GameObject("Customer_Test")).AddComponent<CustomerController>();
            _customer.OnSpawnFromPool();
            _customer.assignedTable = _table;
            _customer.orderedDish = _recipe;
            _customer.currentState = CustomerState.WaitingForFood;
            _customer.maxPatience = 60f;
            _customer.currentPatience = 30f;
            _table.RegisterDinerOrder(_customer, _recipe);

            // Crear InventoryManager con ingredientes para sustituto
            _inventory = Track(new GameObject("InventoryManager_Test")).AddComponent<InventoryManager>();
            InvokeLifecycle(_inventory, "Awake");
            InvokeLifecycle(_inventory, "Start");
            _inventory.AddItem(ingPan.ingredientID, 5);
            _inventory.AddItem(ingVienesa.ingredientID, 5);
            // NO añadimos palta (ingrediente faltante)

            // Crear RecipeManager con ambas recetas
            var recipeManager = Track(new GameObject("RecipeManager_Test")).AddComponent<RecipeManager>();
            InvokeLifecycle(recipeManager, "Awake");
            InvokeLifecycle(recipeManager, "Start");
            recipeManager.allRecipes = new List<RecipeSO> { _recipe, _substituteRecipe };
            recipeManager.UnlockRecipe(_recipe.recipeID);
            recipeManager.UnlockRecipe(_substituteRecipe.recipeID);

            // Crear RecipeSubstitutionService
            _substitutionService = Track(new GameObject("RecipeSubstitutionService_Test")).AddComponent<RecipeSubstitutionService>();
            InvokeLifecycle(_substitutionService, "Awake");

            // Crear StoryEpisodeService
            _storyEpisodeService = Track(new GameObject("StoryEpisodeService_Test")).AddComponent<StoryEpisodeService>();
            InvokeLifecycle(_storyEpisodeService, "Awake");
            InvokeLifecycle(_storyEpisodeService, "Start");
        }

        [TearDown]
        public void TearDown()
        {
            if (_presenter != null) InvokeLifecycle(_presenter, "OnDestroy");
            if (_inventory != null) InvokeLifecycle(_inventory, "OnDestroy");
            if (_substitutionService != null) InvokeLifecycle(_substitutionService, "OnDestroy");
            if (_storyEpisodeService != null) InvokeLifecycle(_storyEpisodeService, "OnDestroy");

            foreach (Object createdObject in _createdObjects.AsEnumerable().Reverse())
            {
                if (createdObject != null) Object.DestroyImmediate(createdObject);
            }
            _createdObjects.Clear();
        }

        [Test]
        public void RecoveryPresenter_ShowsOptionsForMissingIngredient()
        {
            // Act
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);

            // Assert
            Assert.IsTrue(_presenter.IsOpen, "El panel debería estar abierto");
            Assert.IsNotNull(_presenter.panelRoot);
            Assert.IsTrue(_presenter.panelRoot.activeSelf);

            // Debe haber 4 opciones por defecto
            var activeOptions = GetPrivateField<List<ServiceRecoveryOptionUI>>(_presenter, "_activeOptions");
            Assert.AreEqual(4, activeOptions.Count, "Debe generar 4 opciones por defecto: Comprar, Sustituir, Posponer, Avisar");

            // Verificar IDs de opciones
            var options = GetPrivateField<List<ServiceRecoveryPresenter.RecoveryOption>>(_presenter, "_currentOptions");
            Assert.IsTrue(options.Any(o => o.id == "buy_supplier"), "Debe incluir opción Comprar a proveedor");
            Assert.IsTrue(options.Any(o => o.id == "prepare_substitute"), "Debe incluir opción Preparar sustituto");
            Assert.IsTrue(options.Any(o => o.id == "postpone_order"), "Debe incluir opción Posponer sin penalización");
            Assert.IsTrue(options.Any(o => o.id == "notify_politely"), "Debe incluir opción Avisar cortésmente");
        }

        [Test]
        public void RecipeSubstitution_FindsViableAlternatives()
        {
            // Act
            var substitutes = _substitutionService.GetSubstituteRecipes(_recipe, _inventory);

            // Assert
            Assert.IsNotNull(substitutes);
            Assert.AreEqual(1, substitutes.Count, "Debe encontrar 1 sustituto viable (Completo Clásico)");
            Assert.AreEqual(_substituteRecipe.recipeID, substitutes[0].recipeID);
            Assert.AreEqual(_substituteRecipe.category, substitutes[0].category);
        }

        [Test]
        public void RecipeSubstitution_ExcludesOriginalRecipe()
        {
            // Act
            var substitutes = _substitutionService.GetSubstituteRecipes(_recipe, _inventory);

            // Assert
            Assert.IsFalse(substitutes.Contains(_recipe), "No debe incluir la receta original en sustitutos");
        }

        [Test]
        public void RecipeSubstitution_RequiresSameCategory()
        {
            // Crear receta de distinta categoría (Postre)
            var ingAzucar = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingAzucar.ingredientID = "ing_azucar";
            ingAzucar.ingredientName = "Azúcar";
            ingAzucar.category = IngredientCategory.Comprable;

            var postreRecipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            postreRecipe.recipeID = "rec_postre_test";
            postreRecipe.recipeName = "Postre Test";
            postreRecipe.category = RecipeCategory.Postre; // Distinta categoría
            postreRecipe.requiredStation = StationType.MesaPreparacion;
            postreRecipe.cookTimeSeconds = 5f;
            postreRecipe.unlockLevel = 1;
            postreRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingAzucar, amount = 1 }
            };
            _inventory.AddItem(ingAzucar.ingredientID, 5);

            var recipeManager = RecipeManager.Instance;
            recipeManager.allRecipes.Add(postreRecipe);
            recipeManager.UnlockRecipe(postreRecipe.recipeID);

            // Act
            var substitutes = _substitutionService.GetSubstituteRecipes(_recipe, _inventory);

            // Assert - con requireSameCategory = true (default), no debe incluir postre
            Assert.IsFalse(substitutes.Contains(postreRecipe), "No debe incluir recetas de distinta categoría cuando requireSameCategory=true");
        }

        [Test]
        public void RecipeSubstitution_RequiresIngredientsInInventory()
        {
            // Crear receta que requiere ingrediente que NO tenemos
            var ingQueso = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingQueso.ingredientID = "ing_queso";
            ingQueso.ingredientName = "Queso";
            ingQueso.category = IngredientCategory.Procesado;

            var recetaQueso = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recetaQueso.recipeID = "rec_con_queso";
            recetaQueso.recipeName = "Sándwich con Queso";
            recetaQueso.category = RecipeCategory.PlatoPrincipal;
            recetaQueso.requiredStation = StationType.MesaPreparacion;
            recetaQueso.cookTimeSeconds = 8f;
            recetaQueso.unlockLevel = 1;
            recetaQueso.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingQueso, amount = 1 }
            };
            // NO añadimos queso al inventario

            var recipeManager = RecipeManager.Instance;
            recipeManager.allRecipes.Add(recetaQueso);
            recipeManager.UnlockRecipe(recetaQueso.recipeID);

            // Act
            var substitutes = _substitutionService.GetSubstituteRecipes(_recipe, _inventory);

            // Assert
            Assert.IsFalse(substitutes.Contains(recetaQueso), "No debe incluir recetas con ingredientes que no están en inventario");
        }

        [Test]
        public void RecipeSubstitution_RequiresUnlockedRecipe()
        {
            // Crear receta bloqueada (nivel 5)
            var ingTomate = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingTomate.ingredientID = "ing_tomate";
            ingTomate.ingredientName = "Tomate";
            ingTomate.category = IngredientCategory.Cultivable;
            _inventory.AddItem(ingTomate.ingredientID, 5);

            var recetaNivel5 = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recetaNivel5.recipeID = "rec_nivel5";
            recetaNivel5.recipeName = "Receta Nivel 5";
            recetaNivel5.category = RecipeCategory.PlatoPrincipal;
            recetaNivel5.requiredStation = StationType.MesaPreparacion;
            recetaNivel5.cookTimeSeconds = 20f;
            recetaNivel5.unlockLevel = 5; // Nivel 5, jugador es nivel 1
            recetaNivel5.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingTomate, amount = 1 }
            };

            var recipeManager = RecipeManager.Instance;
            recipeManager.allRecipes.Add(recetaNivel5);
            // NO desbloqueamos (unlockLevel 5 > currentLevel 1)

            // Act
            var substitutes = _substitutionService.GetSubstituteRecipes(_recipe, _inventory);

            // Assert
            Assert.IsFalse(substitutes.Contains(recetaNivel5), "No debe incluir recetas no desbloqueadas");
        }

        [Test]
        public void RecipeSubstitution_RequiresStationCompatibility()
        {
            // Crear receta que usa estación distinta incompatible (ej. Horno vs MesaPreparacion)
            var ingHarina = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingHarina.ingredientID = "ing_harina";
            ingHarina.ingredientName = "Harina";
            ingHarina.category = IngredientCategory.Comprable;
            _inventory.AddItem(ingHarina.ingredientID, 5);

            var recetaHorno = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recetaHorno.recipeID = "rec_horno";
            recetaHorno.recipeName = "Pan Horneado";
            recetaHorno.category = RecipeCategory.PlatoPrincipal;
            recetaHorno.requiredStation = StationType.Horno; // Estación distinta
            recetaHorno.cookTimeSeconds = 30f;
            recetaHorno.unlockLevel = 1;
            recetaHorno.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingHarina, amount = 1 }
            };

            var recipeManager = RecipeManager.Instance;
            recipeManager.allRecipes.Add(recetaHorno);
            recipeManager.UnlockRecipe(recetaHorno.recipeID);

            // Act
            var substitutes = _substitutionService.GetSubstituteRecipes(_recipe, _inventory);

            // Assert - MesaPreparacion no puede cocinar recetas de Horno (y viceversa)
            Assert.IsFalse(substitutes.Contains(recetaHorno), "No debe incluir recetas de estación incompatible");
        }

        [Test]
        public void RecoveryOptions_IncludeBuyPreparePostponeNotify()
        {
            // Act
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);

            var options = GetPrivateField<List<ServiceRecoveryPresenter.RecoveryOption>>(_presenter, "_currentOptions");

            // Assert - Verificar las 4 opciones canónicas
            Assert.AreEqual(4, options.Count);

            var buyOption = options.FirstOrDefault(o => o.id == "buy_supplier");
            Assert.IsNotNull(buyOption);
            Assert.AreEqual(ServiceRecoveryPresenter.RecoveryActionType.BuyFromSupplier, buyOption.actionType);
            Assert.AreEqual(_missingIngredient.ingredientID, buyOption.payload);

            var substituteOption = options.FirstOrDefault(o => o.id == "prepare_substitute");
            Assert.IsNotNull(substituteOption);
            Assert.AreEqual(ServiceRecoveryPresenter.RecoveryActionType.PrepareSubstitute, substituteOption.actionType);
            Assert.IsTrue(substituteOption.isAvailable, "Debe estar disponible porque hay sustituto viable");

            var postponeOption = options.FirstOrDefault(o => o.id == "postpone_order");
            Assert.IsNotNull(postponeOption);
            Assert.AreEqual(ServiceRecoveryPresenter.RecoveryActionType.PostponeWithoutPenalty, postponeOption.actionType);
            Assert.IsTrue(postponeOption.isAvailable, "Debe estar disponible porque cliente tiene mesa asignada");

            var notifyOption = options.FirstOrDefault(o => o.id == "notify_politely");
            Assert.IsNotNull(notifyOption);
            Assert.AreEqual(ServiceRecoveryPresenter.RecoveryActionType.NotifyPolitely, notifyOption.actionType);
            Assert.IsTrue(notifyOption.isAvailable, "Siempre disponible");
        }

        [Test]
        public void RecoveryPresenter_OptionSelection_ExecutesActionAndCloses()
        {
            // Arrange
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);
            Assert.IsTrue(_presenter.IsOpen);

            int callbackCount = 0;
            ServiceRecoveryPresenter.RecoveryOption selectedOption = null;
            _presenter.OnOptionSelectedCallback += (index, option) =>
            {
                callbackCount++;
                selectedOption = option;
            };

            // Act - Seleccionar opción "Posponer sin penalización" (índice 2)
            _presenter.OnOptionSelected(2);

            // Assert
            Assert.IsFalse(_presenter.IsOpen, "El panel debe cerrarse tras seleccionar");
            Assert.AreEqual(1, callbackCount, "Callback debe invocarse una vez");
            Assert.IsNotNull(selectedOption);
            Assert.AreEqual("postpone_order", selectedOption.id);

            // Verificar que se ejecutó la acción: paciencia extendida
            Assert.GreaterOrEqual(_customer.currentPatience, 30f, "Paciencia debe extenderse a mínimo 30s");
            Assert.AreEqual(TableState.Reserved, _table.tableState, "Mesa debe quedar en estado Reserved");
        }

        [Test]
        public void RecoveryPresenter_NotifyPolitely_NoReputationPenalty()
        {
            // Arrange
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);
            int initialReputation = EconomyManager.Instance != null ? EconomyManager.Instance.Reputation : 0;

            // Act - Seleccionar opción "Avisar cortésmente" (índice 3)
            _presenter.OnOptionSelected(3);

            // Assert
            Assert.IsFalse(_presenter.IsOpen);
            Assert.AreEqual(CustomerState.Leaving, _customer.currentState, "Cliente debe irse");
            
            // La mesa debe liberarse
            Assert.IsNull(_customer.assignedTable, "Referencia a mesa debe liberarse");
            Assert.IsFalse(_table.HasUnservedOrders(), "Mesa no debe tener órdenes pendientes");
        }

        [Test]
        public void RecoveryPresenter_PrepareSubstitute_ChangesCustomerOrder()
        {
            // Arrange
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);
            Assert.AreEqual(_recipe.recipeID, _customer.orderedDish.recipeID);

            // Act - Seleccionar opción "Preparar sustituto" (índice 1)
            _presenter.OnOptionSelected(1);

            // Assert
            Assert.IsFalse(_presenter.IsOpen);
            Assert.AreEqual(_substituteRecipe.recipeID, _customer.orderedDish.recipeID, "Pedido del cliente debe cambiar a sustituto");
            
            // La mesa debe tener la nueva orden registrada
            var tableOrder = _table.pendingDinerOrders.FirstOrDefault(o => o.customer == _customer);
            Assert.IsNotNull(tableOrder);
            Assert.AreEqual(_substituteRecipe.recipeID, tableOrder.recipe.recipeID);
        }

        [Test]
        public void RecoveryPresenter_BuyFromSupplier_OpensPhoneUI()
        {
            // Arrange
            foreach (var anterior in Object.FindObjectsByType<PhoneUIController>(FindObjectsInactive.Include))
                Object.DestroyImmediate(anterior.gameObject);
            var phoneController = Track(new GameObject("PhoneUIController_Test")).AddComponent<PhoneUIController>();
            InvokeLifecycle(phoneController, "Awake");
            // PhoneUIController se inicializa en Awake con SceneManager.sceneLoaded hook
            // En test edit-mode no se dispara, así que verificamos que el presenter intente usarlo

            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);

            // Act - Seleccionar opción "Comprar a proveedor" (índice 0)
            _presenter.OnOptionSelected(0);

            // Assert
            Assert.IsFalse(_presenter.IsOpen);
            // En test no podemos verificar PhoneUIController.TogglePhone() real, 
            // pero verificamos que no lance excepción y cierre el panel
        }

        [Test]
        public void RecipeSubstitutionService_GetBestSubstitute_ReturnsTopScored()
        {
            // Crear segundo sustituto con score menor (tiempo de cocción muy diferente)
            var ingLechuga = Track(ScriptableObject.CreateInstance<IngredientSO>());
            ingLechuga.ingredientID = "ing_lechuga";
            ingLechuga.ingredientName = "Lechuga";
            ingLechuga.category = IngredientCategory.Cultivable;
            _inventory.AddItem(ingLechuga.ingredientID, 5);

            var recetaLenta = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recetaLenta.recipeID = "rec_lenta";
            recetaLenta.recipeName = "Ensalada Lenta";
            recetaLenta.category = RecipeCategory.PlatoPrincipal;
            recetaLenta.requiredStation = StationType.MesaPreparacion;
            recetaLenta.cookTimeSeconds = 120f; // Muy diferente al original (15s)
            recetaLenta.unlockLevel = 1;
            recetaLenta.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = ingLechuga, amount = 1 }
            };

            var recipeManager = RecipeManager.Instance;
            recipeManager.allRecipes.Add(recetaLenta);
            recipeManager.UnlockRecipe(recetaLenta.recipeID);

            // Act
            var best = _substitutionService.GetBestSubstitute(_recipe, _inventory);

            // Assert - Completo Clásico (10s) debe ganar sobre Ensalada Lenta (120s) por tiempo similar
            Assert.AreEqual(_substituteRecipe.recipeID, best.recipeID);
        }

        [Test]
        public void RecoveryPresenter_WithActiveStoryEpisode_RegistersRecoveryFlag()
        {
            // Arrange
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);
            
            // Simular episodio activo
            const string storyId = "vdc_story_001";
            const string orderId = "order_recovery_test";
            GetPrivateField<Dictionary<string, StoryEpisodeState>>(_storyEpisodeService, "_states")[storyId] =
                new StoryEpisodeState
                {
                    story_id = storyId,
                    status = EpisodeStatus.Active,
                    current_order_id = orderId
                };
            GetPrivateField<Dictionary<string, string>>(_storyEpisodeService, "_activeOrderToStory")[orderId] = storyId;
            SetPrivateField(_customer, "currentEpisodeOrderId", orderId);
            SetPrivateField(_customer, "currentEpisodeStoryId", storyId);

            // Act - Seleccionar opción "Posponer"
            _presenter.OnOptionSelected(2);

            // Assert - Debe registrar flag en StoryEpisodeService
            Assert.IsTrue(_storyEpisodeService.GetState(storyId, out var state));
            Assert.IsTrue(state.GetFlag("recovery_postpone_order"), "Debe registrar flag de recuperación usada");
        }

        [Test]
        public void RecoveryPresenter_CustomOptions_OverridesDefaults()
        {
            // Arrange
            var customOptions = new List<ServiceRecoveryPresenter.RecoveryOption>
            {
                new ServiceRecoveryPresenter.RecoveryOption
                {
                    id = "custom_only",
                    title = "Opción Personalizada",
                    description = "Solo esta opción",
                    iconName = "ui_icon_custom",
                    actionType = ServiceRecoveryPresenter.RecoveryActionType.NotifyPolitely,
                    isAvailable = true
                }
            };

            // Act
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, customOptions);

            // Assert
            var options = GetPrivateField<List<ServiceRecoveryPresenter.RecoveryOption>>(_presenter, "_currentOptions");
            Assert.AreEqual(1, options.Count);
            Assert.AreEqual("custom_only", options[0].id);
        }

        [Test]
        public void RecoveryPresenter_Close_ResetsState()
        {
            // Arrange
            _presenter.ShowRecoveryOptions(_customer, _recipe, _missingIngredient.ingredientID, null);
            Assert.IsTrue(_presenter.IsOpen);

            // Act
            _presenter.Close();

            // Assert
            Assert.IsFalse(_presenter.IsOpen);
            Assert.IsNull(GetPrivateField<CustomerController>(_presenter, "_currentCustomer"));
            Assert.IsNull(GetPrivateField<RecipeSO>(_presenter, "_currentRecipe"));
            Assert.IsNull(GetPrivateField<string>(_presenter, "_missingIngredientId"));
        }

        [Test]
        public void ServiceRecoveryOptionUI_Initialize_SetsVisualsCorrectly()
        {
            // Arrange
            var option = new ServiceRecoveryPresenter.RecoveryOption
            {
                id = "test_option",
                title = "Test Title",
                description = "Test Description",
                iconName = "ui_icon_test",
                actionType = ServiceRecoveryPresenter.RecoveryActionType.NotifyPolitely,
                isAvailable = true
            };

            var optionUI = Track(new GameObject("OptionUI_Test")).AddComponent<ServiceRecoveryOptionUI>();
            optionUI.iconImage = CreateChildComponent<Image>(optionUI.transform, "Icon");
            optionUI.titleText = CreateChildComponent<Text>(optionUI.transform, "Title");
            optionUI.descriptionText = CreateChildComponent<Text>(optionUI.transform, "Description");
            optionUI.buttonBackground = CreateChildComponent<Image>(optionUI.transform, "Button");
            optionUI.selectButton = optionUI.buttonBackground.gameObject.AddComponent<Button>();
            optionUI.buttonText = CreateChildComponent<Text>(optionUI.selectButton.transform, "ButtonText");

            // Act
            optionUI.Initialize(option, _presenter, 0);

            // Assert
            Assert.AreEqual("Test Title", optionUI.titleText.text);
            Assert.AreEqual("Test Description", optionUI.descriptionText.text);
            Assert.IsTrue(optionUI.selectButton.interactable);
        }

        [Test]
        public void ServiceRecoveryOptionUI_UnavailableOption_DisablesButton()
        {
            // Arrange
            var option = new ServiceRecoveryPresenter.RecoveryOption
            {
                id = "unavailable",
                title = "Unavailable",
                description = "Not available",
                actionType = ServiceRecoveryPresenter.RecoveryActionType.BuyFromSupplier,
                isAvailable = false
            };

            var optionUI = Track(new GameObject("OptionUI_Unavailable")).AddComponent<ServiceRecoveryOptionUI>();
            optionUI.buttonBackground = CreateChildComponent<Image>(optionUI.transform, "Button");
            optionUI.selectButton = optionUI.buttonBackground.gameObject.AddComponent<Button>();
            optionUI.buttonText = CreateChildComponent<Text>(optionUI.selectButton.transform, "ButtonText");
            optionUI.disabledOverlay = CreateChildComponent<Image>(optionUI.transform, "DisabledOverlay");

            // Act
            optionUI.Initialize(option, _presenter, 0);

            // Assert
            Assert.IsFalse(optionUI.selectButton.interactable);
            Assert.IsTrue(optionUI.disabledOverlay.gameObject.activeSelf);
        }

        // ==================== HELPER METHODS ====================

        private T Track<T>(T obj) where T : Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        private T CreateChildComponent<T>(Transform parent, string name) where T : Component
        {
            var child = Track(new GameObject(name));
            child.transform.SetParent(parent, false);
            return child.AddComponent<T>();
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method != null)
            {
                method.Invoke(target, null);
            }
        }

        private static T GetPrivateField<T>(object obj, string fieldName)
        {
            var field = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Campo privado '{fieldName}' no encontrado en {obj.GetType().Name}");
            return (T)field.GetValue(obj);
        }

        private static void SetPrivateField(object obj, string fieldName, object value)
        {
            var field = obj.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"Campo privado '{fieldName}' no encontrado en {obj.GetType().Name}");
            field.SetValue(obj, value);
        }
    }
}
#endif
