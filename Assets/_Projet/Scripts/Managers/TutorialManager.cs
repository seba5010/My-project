using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Phone;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Managers
{
    public enum TutorialStep
    {
        Bienvenida = 0,
        Moverse = 1,
        AbrirRestaurante = 2,
        TomarPedido = 3,
        CookFirstDish = 4,
        RetirarPlato = 5,
        ServeCustomer = 6,
        CobrarCuenta = 7,
        ComprarIngredientes = 8,
        ExplainQuestsAndFinish = 9,
        Completed = 10
    }

    public struct EstadoServicio
    {
        public bool abierto;
        public bool clienteEsperaPedido;
        public bool clienteEsperaPlato;
        public bool platoCocinando;
        public bool platoListoOQuemado;
        public bool llevaPlato;
        public bool comiendoOPidiendoCuenta;
    }

    public class TutorialManager : MonoBehaviour
    {
        private static TutorialManager _instance;
        public static TutorialManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = UnityEngine.Object.FindAnyObjectByType<TutorialManager>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        public const int CurrentTutorialVersion = 2;
        public const int TutorialCompletionRewardCoins = 15000;
        public const float RequiredWalkDistance = 2f;
        public const float MaxWalkStepDelta = 1f;
        public const float ServiceEvalInterval = 0.2f;
        public const string MentorName = "Don Mateo";

        public TutorialStep currentStep = TutorialStep.Bienvenida;
        public bool isTutorialActive = true;

        private int awaitingAcknowledgeStep = -1;
        private int lastAcknowledgedStep = -1;
        private int highestCelebratedStep = 0;

        /// <summary>True mientras el tutorial sigue en curso (sin completar ni saltar).</summary>
        public static bool IsTutorialInProgress
        {
            get
            {
                var tm = _instance;
                return tm != null && tm.isTutorialActive && tm.currentStep < TutorialStep.Completed;
            }
        }

        /// <summary>True mientras el cartel de Bienvenida o del paso final espera confirmación.</summary>
        public static bool IsAwaitingAcknowledge
        {
            get
            {
                var tm = _instance;
                if (tm == null || !tm.isTutorialActive || tm.currentStep >= TutorialStep.Completed) return false;
                if (tm.currentStep != TutorialStep.Bienvenida && tm.currentStep != TutorialStep.ExplainQuestsAndFinish) return false;
                if (tm.awaitingAcknowledgeStep != (int)tm.currentStep) return false;
                return TutorialUI.IsPanelShowing;
            }
        }

        /// <summary>Marca como leído el cartel actual y reanuda el flujo.</summary>
        public void AcknowledgeCurrentStep()
        {
            lastAcknowledgedStep = (int)currentStep;
            awaitingAcknowledgeStep = -1;
        }

        public event Action<TutorialStep, string> OnTutorialStepChanged;
        public event Action<TutorialStep> OnStepCelebrated;
        public event Action OnTutorialFinished;

        private bool eventsRegistered;
        private RestaurantOperatingManager subscribedOperatingManager;
        private bool shopBaselineCaptured;
        private bool shopStockBaselineCaptured;
        private bool pendingShopInventoryCheck;
        private readonly HashSet<string> baselineDeliveredOrderIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<PhoneShopOrder> baselineDeliveredOrders = new HashSet<PhoneShopOrder>();
        private readonly Dictionary<string, int> baselineStockByNormalizedId = new Dictionary<string, int>(StringComparer.Ordinal);

        private float walkedDistance;
        private bool hasLastPlayerPos;
        private Vector3 lastPlayerPos;
        private float nextServiceEvalTime;
        private bool servedCustomerSatisfied;
        private TipoEntrada lastInputType;
        private bool hasLastInputType;
        private TutorialStep? lastEmittedStep;
        private string lastEmittedMessage;
        private bool giftedForCurrentOrder;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                if (save.tutorialCompleted)
                {
                    currentStep = TutorialStep.Completed;
                    isTutorialActive = false;
                }
                else if (save.tutorialVersion < CurrentTutorialVersion)
                {
                    // Partida a medio tutorial de versión anterior: reinicia en Bienvenida y actualiza versión.
                    currentStep = TutorialStep.Bienvenida;
                    save.tutorialStep = (int)TutorialStep.Bienvenida;
                    save.tutorialVersion = CurrentTutorialVersion;
                    SaveManager.Instance.SaveGame();
                    isTutorialActive = true;
                }
                else
                {
                    currentStep = (TutorialStep)Mathf.Clamp(save.tutorialStep, 0, (int)TutorialStep.Completed);
                    isTutorialActive = currentStep != TutorialStep.Completed;
                }

                int expectedFlag = isTutorialActive ? 0 : 1;
                if (!SaveManager.InMemoryFirstSession && PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) != expectedFlag)
                {
                    PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", expectedFlag);
                    PlayerPrefs.Save();
                }
            }
            else if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                isTutorialActive = false;
                currentStep = TutorialStep.Completed;
            }

            if (!isTutorialActive) return;

            highestCelebratedStep = (int)currentStep;
            if (currentStep == TutorialStep.ComprarIngredientes)
            {
                CapturePhoneShopBaseline(save);
            }
            else if (currentStep >= TutorialStep.AbrirRestaurante && currentStep <= TutorialStep.CobrarCuenta)
            {
                TutorialStep evaluated = PasoDelServicio(ReadWorldServiceState());
                if (evaluated != currentStep)
                {
                    currentStep = evaluated;
                    SaveProgress();
                }
            }

            RegisterEvents();
            TriggerCurrentStepMessage();
        }

        private void Update()
        {
            if (!isTutorialActive || currentStep >= TutorialStep.Completed) return;

            TipoEntrada currentInput = EntradaActual.Tipo;
            if (!hasLastInputType || currentInput != lastInputType)
            {
                lastInputType = currentInput;
                hasLastInputType = true;
                TriggerCurrentStepMessage();
            }

            if (currentStep == TutorialStep.Moverse)
            {
                var player = PlayerController.Instance;
                if (player != null)
                {
                    if (AccumulateWalkDistance(player.transform.position))
                    {
                        AdvanceStep(TutorialStep.AbrirRestaurante);
                        return;
                    }
                }
            }

            if (currentStep >= TutorialStep.AbrirRestaurante && currentStep <= TutorialStep.CobrarCuenta)
            {
                if (Time.unscaledTime >= nextServiceEvalTime)
                {
                    nextServiceEvalTime = Time.unscaledTime + ServiceEvalInterval;
                    EvaluateServiceProgress();
                }
            }

            if (currentStep == TutorialStep.ComprarIngredientes)
            {
                if (pendingShopInventoryCheck && InventoryManager.Instance != null)
                {
                    pendingShopInventoryCheck = false;
                    if (TryCompletePhonePurchaseStepFromStock()) return;
                }
                TriggerCurrentStepMessage();
            }
        }

        private void OnEnable()
        {
            SubscribeOperatingManager();
        }

        private void OnDisable()
        {
            UnsubscribeOperatingManager();
        }

        private void RegisterEvents()
        {
            if (!eventsRegistered)
            {
                GameEvents.OnPhoneShopDelivered += HandlePhoneShopDelivered;
                GameEvents.OnCookingStarted += HandleCookingStarted;
                GameEvents.OnDishBurnt += HandleDishBurnt;
                GameEvents.OnCustomerServed += HandleCustomerServed;
                eventsRegistered = true;
            }
            SubscribeOperatingManager();
        }

        private void SubscribeOperatingManager()
        {
            var restaurant = RestaurantOperatingManager.Instance;
            if (restaurant == null || subscribedOperatingManager == restaurant) return;
            UnsubscribeOperatingManager();
            restaurant.OnOperatingStateChanged += HandleOperatingStateChanged;
            subscribedOperatingManager = restaurant;
        }

        private void UnsubscribeOperatingManager()
        {
            if (subscribedOperatingManager == null) return;
            subscribedOperatingManager.OnOperatingStateChanged -= HandleOperatingStateChanged;
            subscribedOperatingManager = null;
        }

        private void HandleOperatingStateChanged(bool _)
        {
            if (!isTutorialActive) return;
            if (currentStep >= TutorialStep.AbrirRestaurante && currentStep <= TutorialStep.CobrarCuenta)
            {
                EvaluateServiceProgress();
            }
        }

        private void HandleDishBurnt(object _)
        {
            if (!isTutorialActive) return;
            if (currentStep >= TutorialStep.AbrirRestaurante && currentStep <= TutorialStep.CobrarCuenta)
            {
                giftedForCurrentOrder = false;
                EvaluateServiceProgress();
            }
        }

        private void HandlePhoneShopDelivered(string itemID, int quantity)
        {
            if (quantity > 0 && ShouldAdvanceAfterPhonePurchase(currentStep, isTutorialActive) &&
                InventoryManager.Instance != null && InventoryManager.Instance.GetItemCount(itemID) > 0)
            {
                AdvanceStep(TutorialStep.ExplainQuestsAndFinish);
            }
        }

        private void HandleCookingStarted(object station, RecipeSO recipe)
        {
            if (!isTutorialActive || !ProducesDish(recipe)) return;
            if (currentStep >= TutorialStep.AbrirRestaurante && currentStep <= TutorialStep.CobrarCuenta)
            {
                EvaluateServiceProgress();
            }
        }

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            if (!isTutorialActive || !satisfied) return;
            if (ShouldAdvanceAfterPaidService(currentStep, isTutorialActive, satisfied))
            {
                servedCustomerSatisfied = true;
                AdvanceStep(TutorialStep.ComprarIngredientes);
            }
        }

        /// <summary>Acumula desplazamiento del jugador; ignora teletransportes mayores a 1 unidad.</summary>
        public bool AccumulateWalkDistance(Vector3 currentPos)
        {
            if (!hasLastPlayerPos)
            {
                lastPlayerPos = currentPos;
                hasLastPlayerPos = true;
                return false;
            }

            float delta = Vector3.Distance(currentPos, lastPlayerPos);
            lastPlayerPos = currentPos;
            if (delta > 0f && delta <= MaxWalkStepDelta)
            {
                walkedDistance += delta;
            }
            return walkedDistance >= RequiredWalkDistance;
        }

        public void ResetWalkTracking()
        {
            walkedDistance = 0f;
            hasLastPlayerPos = false;
        }

        /// <summary>Función pura que determina el paso de servicio (2..7) a partir del estado del mundo.</summary>
        public static TutorialStep PasoDelServicio(EstadoServicio e)
        {
            if (!e.abierto) return TutorialStep.AbrirRestaurante;
            if (e.comiendoOPidiendoCuenta) return TutorialStep.CobrarCuenta;
            if (e.llevaPlato) return TutorialStep.ServeCustomer;
            if (!e.clienteEsperaPlato) return TutorialStep.TomarPedido;
            if (e.platoCocinando || e.platoListoOQuemado) return TutorialStep.RetirarPlato;
            return TutorialStep.CookFirstDish;
        }

        private EstadoServicio ReadWorldServiceState()
        {
            var operating = RestaurantOperatingManager.Instance;
            bool isOpen = operating != null &&
                (operating.State == RestaurantOperatingState.Open || operating.State == RestaurantOperatingState.Opening);

            bool waitingOrder = false;
            bool waitingFood = false;
            bool eatingOrBill = false;
            var cm = CustomerManager.Instance;
            if (cm != null && cm.activeCustomers != null)
            {
                for (int i = 0; i < cm.activeCustomers.Count; i++)
                {
                    var c = cm.activeCustomers[i];
                    if (c == null || !c.isActiveAndEnabled) continue;
                    if (c.currentState == CustomerState.WaitingForOrderTaking) waitingOrder = true;
                    else if (c.currentState == CustomerState.WaitingForFood) waitingFood = true;
                    else if (c.currentState == CustomerState.Eating || c.currentState == CustomerState.Paying ||
                             c.Bill == CustomerController.BillStage.Waiting || c.Bill == CustomerController.BillStage.Writing)
                    {
                        eatingOrBill = true;
                    }
                }
            }

            bool cooking = false;
            bool readyOrBurnt = false;
            var stations = CookingStation.allActiveStations;
            if (stations != null)
            {
                for (int i = 0; i < stations.Count; i++)
                {
                    var st = stations[i];
                    if (st == null || !st.isActiveAndEnabled) continue;
                    if ((st.State == StationState.Preparing || st.State == StationState.Cooking) && ProducesDish(st.DisplayRecipe))
                        cooking = true;
                    else if ((st.State == StationState.DishReady && ProducesDish(st.DisplayRecipe)) || st.State == StationState.Burnt)
                        readyOrBurnt = true;
                }
            }

            bool carrying = false;
            var actor = KitchenActor.DefaultActor;
            if (actor != null && actor.CarriedDish != null) carrying = true;
            else if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes.Count > 0) carrying = true;

            return new EstadoServicio
            {
                abierto = isOpen,
                clienteEsperaPedido = waitingOrder,
                clienteEsperaPlato = waitingFood,
                platoCocinando = cooking,
                platoListoOQuemado = readyOrBurnt,
                llevaPlato = carrying,
                comiendoOPidiendoCuenta = eatingOrBill
            };
        }

        private void EvaluateServiceProgress()
        {
            if (servedCustomerSatisfied) return;
            TutorialStep target = PasoDelServicio(ReadWorldServiceState());
            if (target == TutorialStep.CookFirstDish)
            {
                TryGiftMissingIngredientsForCurrentOrder();
            }

            if (target != currentStep)
            {
                bool forwardNew = (int)target > highestCelebratedStep;
                if (forwardNew)
                {
                    highestCelebratedStep = (int)target;
                    OnStepCelebrated?.Invoke(currentStep);
                }
                currentStep = target;
                SaveProgress();
            }
            TriggerCurrentStepMessage();
        }

        /// <summary>Regala al inventario solo los ingredientes faltantes para preparar un plato de la receta dada.</summary>
        public static int RegalarIngredientesFaltantes(RecipeSO recipe, InventoryManager inventory)
        {
            if (recipe == null || recipe.requiredIngredients == null || inventory == null) return 0;
            int totalAdded = 0;
            for (int i = 0; i < recipe.requiredIngredients.Count; i++)
            {
                var req = recipe.requiredIngredients[i];
                if (req == null || req.ingredient == null || req.amount <= 0) continue;
                int have = inventory.GetItemCount(req.ingredient.ingredientID);
                int missing = req.amount - have;
                if (missing > 0 && inventory.AddItem(req.ingredient.ingredientID, missing, out int added))
                {
                    totalAdded += added;
                }
            }
            return totalAdded;
        }

        private void TryGiftMissingIngredientsForCurrentOrder()
        {
            if (giftedForCurrentOrder) return;
            var inv = InventoryManager.Instance;
            if (inv == null) return;
            RecipeSO recipe = GetActiveCustomerRecipe();
            if (recipe == null) return;
            if (inv.HasIngredients(recipe.requiredIngredients)) return;

            int added = RegalarIngredientesFaltantes(recipe, inv);
            if (added > 0)
            {
                giftedForCurrentOrder = true;
                HUDController.NotifyPlayer("Te presto lo que falta. ¡Otra vez!", 4f);
            }
        }

        public static bool ProducesDish(RecipeSO recipe)
        {
            return recipe != null && recipe.outputIngredient == null;
        }

        public static bool ShouldAdvanceAfterPaidService(TutorialStep step, bool active, bool satisfied)
        {
            return active && step >= TutorialStep.AbrirRestaurante && step <= TutorialStep.CobrarCuenta && satisfied;
        }

        public static bool ShouldAdvanceAfterPhonePurchase(TutorialStep step, bool active)
        {
            return active && step == TutorialStep.ComprarIngredientes;
        }

        /// <summary>
        /// Toma marcador de órdenes entregadas y stock al entrar al paso ComprarIngredientes,
        /// para no contar órdenes antiguas ni el paquete inicial.
        /// </summary>
        public void CapturePhoneShopBaseline(SaveData save)
        {
            baselineDeliveredOrderIds.Clear();
            baselineDeliveredOrders.Clear();
            baselineStockByNormalizedId.Clear();
            shopBaselineCaptured = true;

            if (save != null && save.phoneShopOrders != null)
            {
                for (int i = 0; i < save.phoneShopOrders.Count; i++)
                {
                    var order = save.phoneShopOrders[i];
                    if (order == null || order.status != PhoneOrderStatus.Entregado) continue;
                    baselineDeliveredOrders.Add(order);
                    if (!string.IsNullOrWhiteSpace(order.orderID))
                    {
                        baselineDeliveredOrderIds.Add(order.orderID);
                    }
                }
            }

            CapturePhoneShopStockBaseline(InventoryManager.Instance);
        }

        private void CapturePhoneShopStockBaseline(InventoryManager inv)
        {
            baselineStockByNormalizedId.Clear();
            if (inv == null)
            {
                shopStockBaselineCaptured = false;
                pendingShopInventoryCheck = true;
                return;
            }

            foreach (var pair in inv.GetAllItems())
            {
                if (pair.Value <= 0) continue;
                string key = InventoryManager.NormalizeItemID(pair.Key);
                if (string.IsNullOrEmpty(key)) continue;
                baselineStockByNormalizedId.TryGetValue(key, out int existing);
                baselineStockByNormalizedId[key] = existing + pair.Value;
            }
            shopStockBaselineCaptured = true;
            pendingShopInventoryCheck = false;
        }

        private bool IsBaselineDeliveredOrder(PhoneShopOrder order)
        {
            if (order == null) return false;
            if (baselineDeliveredOrders.Contains(order)) return true;
            return !string.IsNullOrWhiteSpace(order.orderID) && baselineDeliveredOrderIds.Contains(order.orderID);
        }

        /// <summary>
        /// Detecta si el jugador recibió una compra de la tienda del teléfono durante ComprarIngredientes
        /// y aún tiene el stock correspondiente por encima del marcador tomado al entrar al paso.
        /// </summary>
        public static bool HasDeliveredPhonePurchaseWithStock()
        {
            return Instance != null && Instance.HasDeliveredPhonePurchaseWithStockForSession();
        }

        private bool HasDeliveredPhonePurchaseWithStockForSession()
        {
            if (!shopBaselineCaptured) return false;
            var inv = InventoryManager.Instance;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (inv == null || save == null || save.phoneShopOrders == null) return false;

            for (int i = 0; i < save.phoneShopOrders.Count; i++)
            {
                var order = save.phoneShopOrders[i];
                if (order == null ||
                    order.status != PhoneOrderStatus.Entregado ||
                    order.quantity <= 0 ||
                    string.IsNullOrWhiteSpace(order.itemID) ||
                    IsBaselineDeliveredOrder(order))
                {
                    continue;
                }

                string normKey = InventoryManager.NormalizeItemID(order.itemID);
                int baselineStock = 0;
                if (shopStockBaselineCaptured && !string.IsNullOrEmpty(normKey))
                {
                    baselineStockByNormalizedId.TryGetValue(normKey, out baselineStock);
                }

                int currentStock = inv.GetItemCount(order.itemID);
                if (currentStock > 0 && currentStock >= baselineStock + order.quantity)
                {
                    return true;
                }
            }

            if (!shopStockBaselineCaptured)
            {
                CapturePhoneShopStockBaseline(inv);
            }
            return false;
        }

        public bool TryCompletePhonePurchaseStepFromStock()
        {
            if (!isTutorialActive || currentStep != TutorialStep.ComprarIngredientes) return false;
            if (!HasDeliveredPhonePurchaseWithStockForSession()) return false;
            AdvanceStep(TutorialStep.ExplainQuestsAndFinish);
            return true;
        }

        private void OnDestroy()
        {
            UnsubscribeOperatingManager();
            if (eventsRegistered)
            {
                GameEvents.OnPhoneShopDelivered -= HandlePhoneShopDelivered;
                GameEvents.OnCookingStarted -= HandleCookingStarted;
                GameEvents.OnDishBurnt -= HandleDishBurnt;
                GameEvents.OnCustomerServed -= HandleCustomerServed;
                eventsRegistered = false;
            }
            if (Instance == this) Instance = null;
        }

        public void AdvanceStep(TutorialStep nextStep)
        {
            if (nextStep <= currentStep) return;
            isTutorialActive = true;

            if ((int)nextStep > highestCelebratedStep)
            {
                highestCelebratedStep = (int)nextStep;
                if (currentStep > TutorialStep.Bienvenida)
                {
                    OnStepCelebrated?.Invoke(currentStep);
                }
            }

            currentStep = nextStep;
            if (currentStep == TutorialStep.Moverse)
            {
                ResetWalkTracking();
            }
            else if (currentStep == TutorialStep.ComprarIngredientes)
            {
                CapturePhoneShopBaseline(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null);
            }

            if (currentStep >= TutorialStep.Completed)
            {
                CompleteTutorial();
            }
            else
            {
                SaveProgress();
                TriggerCurrentStepMessage();
            }
        }

        public void NextStepFromButton()
        {
            if (!isTutorialActive) return;
            if (currentStep != TutorialStep.Bienvenida && currentStep != TutorialStep.ExplainQuestsAndFinish) return;
            AcknowledgeCurrentStep();
            if (currentStep < TutorialStep.Completed)
            {
                AdvanceStep(currentStep + 1);
            }
            else
            {
                CompleteTutorial();
            }
        }

        public void SkipTutorial()
        {
            CompleteTutorial();
        }

        public void TriggerCurrentStepMessage()
        {
            if (!isTutorialActive) return;
            if (enabled && gameObject.activeInHierarchy) SubscribeOperatingManager();

            string message = GetMessageForStep(currentStep);
            if ((currentStep == TutorialStep.Bienvenida || currentStep == TutorialStep.ExplainQuestsAndFinish) &&
                lastAcknowledgedStep != (int)currentStep)
            {
                awaitingAcknowledgeStep = (int)currentStep;
            }
            else
            {
                awaitingAcknowledgeStep = -1;
            }

            if (lastEmittedStep == currentStep && string.Equals(lastEmittedMessage, message, StringComparison.Ordinal))
            {
                return;
            }

            lastEmittedStep = currentStep;
            lastEmittedMessage = message;
            OnTutorialStepChanged?.Invoke(currentStep, message);
        }

        private static RecipeSO GetActiveCustomerRecipe()
        {
            var cm = CustomerManager.Instance;
            if (cm != null && cm.activeCustomers != null)
            {
                for (int i = 0; i < cm.activeCustomers.Count; i++)
                {
                    var c = cm.activeCustomers[i];
                    if (c != null && c.isActiveAndEnabled && c.orderedDish != null)
                    {
                        return c.orderedDish;
                    }
                }
            }
            return RecipeManager.Instance != null ? RecipeManager.Instance.GetRecipeByID("rec_ensalada_chilena") : null;
        }

        private static string ResolveStationDisplayName(RecipeSO recipe)
        {
            StationType targetType = recipe != null ? recipe.requiredStation : StationType.Cocina;
            var stations = CookingStation.allActiveStations;
            if (stations != null)
            {
                for (int i = 0; i < stations.Count; i++)
                {
                    var st = stations[i];
                    if (st != null && st.isActiveAndEnabled && ProductionProfiles.CanCook(st.stationType, targetType))
                    {
                        if (st.stationData != null && !string.IsNullOrWhiteSpace(st.stationData.stationName))
                            return st.stationData.stationName;
                    }
                }
            }
            return targetType == StationType.Cocina ? "Cocina a Gas" : targetType.ToString();
        }

        /// <summary>Mensaje canónico del paso según EntradaActual.Tipo y el estado actual del mundo.</summary>
        public string GetMessageForStep(TutorialStep step)
        {
            TipoEntrada entrada = EntradaActual.Tipo;
            switch (step)
            {
                case TutorialStep.Bienvenida:
                    return $"¡Hola, chef! Soy {MentorName}. Hoy atendemos juntos a tu primer cliente.";

                case TutorialStep.Moverse:
                {
                    var touchControls = MobileTouchControlsUI.Instance;
                    bool touchJoystickVisible = touchControls != null && touchControls.isActiveAndEnabled &&
                        MobileTouchControlsUI.IsMobilePlatform();
                    if (entrada == TipoEntrada.Pantalla && touchJoystickVisible)
                        return "Desliza el círculo de la izquierda para caminar.";
                    if (entrada == TipoEntrada.Mando)
                        return "Camina con la palanca izquierda.";
                    return "Camina con W, A, S, D o con las flechas.";
                }

                case TutorialStep.AbrirRestaurante:
                    return entrada == TipoEntrada.Teclado
                        ? "Abre el restaurante: haz clic en CERRADO, arriba."
                        : "Abre el restaurante: toca CERRADO, arriba.";

                case TutorialStep.TomarPedido:
                {
                    bool readyForOrder = false;
                    var cm = CustomerManager.Instance;
                    if (cm != null && cm.activeCustomers != null)
                    {
                        for (int i = 0; i < cm.activeCustomers.Count; i++)
                        {
                            var c = cm.activeCustomers[i];
                            if (c != null && c.isActiveAndEnabled && c.currentState == CustomerState.WaitingForOrderTaking)
                            {
                                readyForOrder = true;
                                break;
                            }
                        }
                    }
                    if (!readyForOrder)
                        return "Ya viene tu primer cliente. Espéralo en el comedor.";
                    return entrada == TipoEntrada.Teclado
                        ? "¡Ya está listo para pedir! Acércate y pulsa E, o haz clic en él."
                        : "¡Ya está listo para pedir! Toca al cliente para anotar su pedido.";
                }

                case TutorialStep.CookFirstDish:
                {
                    RecipeSO recipe = GetActiveCustomerRecipe();
                    string dishName = recipe != null && !string.IsNullOrWhiteSpace(recipe.recipeName)
                        ? recipe.recipeName : "Ensalada Chilena";
                    string stationName = ResolveStationDisplayName(recipe);
                    return $"Pidió {dishName}. Toca la {stationName} y pulsa ¡Comenzar!";
                }

                case TutorialStep.RetirarPlato:
                {
                    bool hasBurnt = false;
                    bool hasReady = false;
                    bool hasPreparing = false;
                    var stations = CookingStation.allActiveStations;
                    if (stations != null)
                    {
                        for (int i = 0; i < stations.Count; i++)
                        {
                            var st = stations[i];
                            if (st == null || !st.isActiveAndEnabled) continue;
                            if (st.State == StationState.Burnt) hasBurnt = true;
                            else if (st.State == StationState.DishReady && ProducesDish(st.DisplayRecipe)) hasReady = true;
                            else if (st.State == StationState.Preparing && ProducesDish(st.DisplayRecipe)) hasPreparing = true;
                        }
                    }
                    if (hasReady)
                        return "¡Está listo! Toca la cocina para retirar el plato.";
                    if (hasBurnt)
                        return "Se quemó, no pasa nada. Toca la cocina para limpiarla y prepara otro.";
                    if (hasPreparing)
                        return "Toca los pasos sobre la estación para preparar el plato.";
                    return "Se está cocinando. No te alejes: si pasa mucho rato, se quema.";
                }

                case TutorialStep.ServeCustomer:
                    return "Lleva el plato: toca al cliente para servirle.";

                case TutorialStep.CobrarCuenta:
                {
                    bool billWriting = false;
                    bool billRequested = false;
                    var cm = CustomerManager.Instance;
                    if (cm != null && cm.activeCustomers != null)
                    {
                        for (int i = 0; i < cm.activeCustomers.Count; i++)
                        {
                            var c = cm.activeCustomers[i];
                            if (c == null || !c.isActiveAndEnabled) continue;
                            if (c.Bill == CustomerController.BillStage.Writing) billWriting = true;
                            else if (c.BillRequested) billRequested = true;
                        }
                    }
                    if (billWriting) return "Haciendo la boleta…";
                    if (billRequested) return "¡Pidió la cuenta! Toca al cliente para cobrarle.";
                    return "Déjalo comer tranquilo. Cuando termine te pedirá la cuenta.";
                }

                case TutorialStep.ComprarIngredientes:
                {
                    var phone = PhoneUIController.Instance;
                    bool phoneOpen = phone != null && phone.BlocksWorldInput;
                    if (!phoneOpen)
                    {
                        return entrada == TipoEntrada.Teclado
                            ? "¡Tu primera venta! Abre el teléfono con P o tocando abajo a la derecha."
                            : "¡Tu primera venta! Ahora repón la despensa: abre el teléfono.";
                    }
                    if (phone.CurrentView != PhoneUIController.View.Tienda)
                        return "Entra en Tienda.";
                    return "Elige un ingrediente y cómpralo con Directo: llega al instante.";
                }

                case TutorialStep.ExplainQuestsAndFinish:
                    return $"¡Lo lograste, chef! Toma {ChileanCurrency.Format(TutorialCompletionRewardCoins)} para partir. En Misiones del teléfono te espera «Abrir las puertas».";

                default:
                    return "";
            }
        }

        private void CompleteTutorial()
        {
            if (!isTutorialActive && currentStep == TutorialStep.Completed) return;
            AcknowledgeCurrentStep();
            isTutorialActive = false;
            currentStep = TutorialStep.Completed;

            var eco = EconomyManager.Instance;
            if (eco != null) eco.AddCoins(TutorialCompletionRewardCoins, CoinSource.Recompensa);
            var prog = ProgressionManager.Instance;
            if (prog != null) prog.AddExperience(25);
            var audio = AudioManager.Instance;
            if (audio != null) audio.PlayLevelUp();

            var qm = QuestManager.Instance;
            if (qm != null) qm.ReloadQuests();

            SaveProgress();
            OnTutorialFinished?.Invoke();
        }

        private void SaveProgress()
        {
            if (currentStep == TutorialStep.Completed && !SaveManager.InMemoryFirstSession)
            {
                PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
                PlayerPrefs.Save();
            }

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.tutorialStep = (int)currentStep;
                SaveManager.Instance.CurrentSave.tutorialCompleted = (currentStep == TutorialStep.Completed);
                SaveManager.Instance.CurrentSave.tutorialVersion = CurrentTutorialVersion;
                SaveManager.Instance.SaveGame();
            }
        }
    }
}
