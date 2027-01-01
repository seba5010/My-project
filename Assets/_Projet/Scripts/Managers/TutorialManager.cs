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
        public const float HintClearDelaySeconds = 12f;
        public const float HintPathDelaySeconds = 25f;
        public const float HelpOfferDelaySeconds = 45f;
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
                // Los carteles del nivel 5 usan la misma pausa: no corre el reloj ni la paciencia.
                if (TutorialNivel5.PausaActiva) return true;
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
        public event Action OnTutorialHintChanged;

        public float SecondsInCurrentStep => float.IsNaN(stepEnteredAtUnscaled) ? 0f : Mathf.Max(0f, Time.unscaledTime - stepEnteredAtUnscaled);
        public int CurrentHintLevel => hintLevel;
        public bool HelpAvailable => isTutorialActive && helpOffered &&
            currentStep > TutorialStep.Bienvenida && currentStep < TutorialStep.ExplainQuestsAndFinish;

        public void ResetStepTimerForCurrentStep()
        {
            stepEnteredAtUnscaled = Time.unscaledTime;
            hintLevel = 0;
            helpOffered = false;
            helpUsedForCurrentStep = false;
        }

        private void RefreshHintLevelInternal()
        {
            if (!isTutorialActive || currentStep == TutorialStep.Bienvenida || currentStep >= TutorialStep.ExplainQuestsAndFinish)
            {
                hintLevel = 0;
                helpOffered = false;
                return;
            }
            float t = SecondsInCurrentStep;
            hintLevel = t >= HintPathDelaySeconds ? 2 : (t >= HintClearDelaySeconds ? 1 : 0);
            helpOffered = t >= HelpOfferDelaySeconds;
        }

        public void RefreshHintLevel()
        {
            if (!isTutorialActive || currentStep == TutorialStep.Bienvenida || currentStep >= TutorialStep.ExplainQuestsAndFinish)
            {
                if (hintLevel != 0 || helpOffered)
                {
                    hintLevel = 0;
                    helpOffered = false;
                    OnTutorialHintChanged?.Invoke();
                }
                return;
            }
            float t = SecondsInCurrentStep;
            int newLevel = t >= HintPathDelaySeconds ? 2 : (t >= HintClearDelaySeconds ? 1 : 0);
            bool newHelp = t >= HelpOfferDelaySeconds;
            if (newLevel != hintLevel || newHelp != helpOffered)
            {
                hintLevel = newLevel;
                helpOffered = newHelp;
                OnTutorialHintChanged?.Invoke();
                TriggerCurrentStepMessage(true);
            }
        }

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
        private float stepEnteredAtUnscaled = float.NaN;
        private int hintLevel;
        private bool helpOffered;
        private bool helpUsedForCurrentStep;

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
            ResetStepTimerForCurrentStep();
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

            if (currentStep > TutorialStep.Bienvenida && currentStep < TutorialStep.ExplainQuestsAndFinish && !IsAwaitingAcknowledge && !PauseMenuUI.IsPaused)
            {
                RefreshHintLevel();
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
            if (servedCustomerSatisfied || currentStep < TutorialStep.AbrirRestaurante ||
                currentStep > TutorialStep.CobrarCuenta) return;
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
                ResetStepTimerForCurrentStep();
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

        public bool TryDoCurrentStepForPlayer()
        {
            if (!isTutorialActive || currentStep <= TutorialStep.Bienvenida || currentStep >= TutorialStep.ExplainQuestsAndFinish)
                return false;
            helpUsedForCurrentStep = true;
            switch (currentStep)
            {
                case TutorialStep.Moverse:
                {
                    var player = PlayerController.Instance;
                    if (player != null) player.transform.position += Vector3.right * 0.4f;
                    walkedDistance = RequiredWalkDistance;
                    hasLastPlayerPos = false;
                    AdvanceStep(TutorialStep.AbrirRestaurante);
                    return true;
                }
                case TutorialStep.AbrirRestaurante:
                {
                    var op = RestaurantOperatingManager.Instance;
                    if (op != null && op.State != RestaurantOperatingState.Open && op.State != RestaurantOperatingState.Opening)
                        op.OpenRestaurant();
                    EvaluateServiceProgress();
                    return true;
                }
                case TutorialStep.TomarPedido:
                {
                    var c = FindWaitingOrderCustomer();
                    if (c != null) c.ConfirmOrderTaken(null);
                    EvaluateServiceProgress();
                    return true;
                }
                case TutorialStep.CookFirstDish:
                {
                    TryHelpCookFirstDish();
                    EvaluateServiceProgress();
                    return true;
                }
                case TutorialStep.RetirarPlato:
                {
                    TryHelpRetirarPlato();
                    EvaluateServiceProgress();
                    return true;
                }
                case TutorialStep.ServeCustomer:
                {
                    TryHelpServeCustomer();
                    EvaluateServiceProgress();
                    return true;
                }
                case TutorialStep.CobrarCuenta:
                {
                    TryHelpCobrarCuenta();
                    EvaluateServiceProgress();
                    return true;
                }
                case TutorialStep.ComprarIngredientes:
                {
                    TryHelpComprarIngredientes();
                    return true;
                }
                default:
                    return false;
            }
        }

        private static CustomerController FindWaitingOrderCustomer()
        {
            var cm = CustomerManager.Instance;
            if (cm == null || cm.activeCustomers == null) return null;
            for (int i = 0; i < cm.activeCustomers.Count; i++)
            {
                var c = cm.activeCustomers[i];
                if (c != null && c.isActiveAndEnabled && c.currentState == CustomerState.WaitingForOrderTaking)
                    return c;
            }
            return null;
        }

        private static CustomerController FindActiveTutorialCustomerAny()
        {
            var cm = CustomerManager.Instance;
            if (cm == null || cm.activeCustomers == null) return null;
            CustomerController fallback = null;
            for (int i = 0; i < cm.activeCustomers.Count; i++)
            {
                var c = cm.activeCustomers[i];
                if (c == null || !c.isActiveAndEnabled) continue;
                if (c.currentState == CustomerState.WaitingForFood || c.currentState == CustomerState.WaitingForOrderTaking ||
                    c.currentState == CustomerState.Eating || c.BillRequested) return c;
                if (fallback == null) fallback = c;
            }
            return fallback;
        }

        private static CookingStation FindTutorialStationForRecipe(RecipeSO recipe)
        {
            var stations = CookingStation.allActiveStations;
            if (stations == null) return null;
            CookingStation any = null;
            for (int i = 0; i < stations.Count; i++)
            {
                var s = stations[i];
                if (s == null || !s.isActiveAndEnabled) continue;
                if (any == null) any = s;
                if (recipe != null && ProductionProfiles.CanCook(s.stationType, recipe.requiredStation)) return s;
            }
            return any;
        }

        private void TryHelpCookFirstDish()
        {
            RecipeSO recipe = GetActiveCustomerRecipe();
            if (recipe == null) return;
            var inv = InventoryManager.Instance;
            if (inv != null && !inv.HasIngredients(recipe.requiredIngredients))
                RegalarIngredientesFaltantes(recipe, inv);

            var stations = CookingStation.allActiveStations;
            if (stations != null)
            {
                for (int i = 0; i < stations.Count; i++)
                {
                    var s = stations[i];
                    if (s == null || !s.isActiveAndEnabled) continue;
                    if (s.State == StationState.Cooking && ProducesDish(s.DisplayRecipe)) return;
                    if (s.State == StationState.DishReady && ProducesDish(s.DisplayRecipe)) return;
                }
            }

            CookingStation station = FindTutorialStationForRecipe(recipe);
            if (station == null) return;

            if (station.State == StationState.Preparing)
            {
                ForceCompletePreparation(station);
                return;
            }
            if (station.State == StationState.Burnt)
            {
                var limpiador = KitchenActor.DefaultActor;
                if (limpiador != null)
                {
                    if (limpiador.IsBusy) limpiador.CancelTask();
                    limpiador.RequestClean(station);
                }
                return;
            }
            if (station.State == StationState.Idle)
            {
                var actor = KitchenActor.DefaultActor;
                if (actor != null && actor.IsBusy) actor.CancelTask();
                bool started = station.StartCooking(recipe);
                if (!started)
                {
                    ForceStartCooking(station, recipe);
                }
            }
        }

        private void ForceCompletePreparation(CookingStation station)
        {
            if (station == null || station.State != StationState.Preparing) return;
            StartCoroutine(ForceCompletePreparationRoutine(station));
        }

        private System.Collections.IEnumerator ForceCompletePreparationRoutine(CookingStation station)
        {
            if (station == null) yield break;
            var actor = station.TaskOwner != null ? station.TaskOwner : KitchenActor.DefaultActor;
            int guard = 0;
            while (station != null && station.State == StationState.Preparing && guard < 40)
            {
                guard++;
                if (actor == null) actor = KitchenActor.DefaultActor;
                if (!station.IsPreparingAtStation && actor != null)
                    station.ArriveForPreparation(actor);

                int step = station.PreparationStep;
                station.AdvancePreparation(step);
                if (station.PreparationStep >= station.PreparationStepCount) break;
                if (station.PreparationStep == step)
                    yield return new WaitForSeconds(0.45f);
                else
                    yield return null;
            }
            if (station != null && station.State == StationState.Preparing && station.PreparationStep >= station.PreparationStepCount)
            {
                var owner = station.TaskOwner != null ? station.TaskOwner : KitchenActor.DefaultActor;
                if (owner != null) station.CommitCooking(owner);
            }
            EvaluateServiceProgress();
        }

        private void ForceStartCooking(CookingStation station, RecipeSO recipe)
        {
            if (station == null || recipe == null || station.State != StationState.Idle) return;
            var actor = KitchenActor.DefaultActor;
            if (actor == null) return;
            if (actor.IsBusy) actor.CancelTask();
            if (!station.ReservePreparation(actor, recipe))
            {
                // último intento: iniciar normal
                station.StartCooking(recipe);
                return;
            }
            station.ArriveForPreparation(actor);
            StartCoroutine(ForceCompletePreparationRoutine(station));
        }

        private void TryHelpRetirarPlato()
        {
            var stations = CookingStation.allActiveStations;
            if (stations == null) return;
            for (int i = 0; i < stations.Count; i++)
            {
                var s = stations[i];
                if (s == null || !s.isActiveAndEnabled) continue;
                if (s.State == StationState.Burnt)
                {
                    var actor = KitchenActor.DefaultActor;
                    if (actor != null)
                    {
                        if (actor.IsBusy) actor.CancelTask();
                        actor.RequestClean(s);
                    }
                    giftedForCurrentOrder = false;
                    return;
                }
                if (s.State == StationState.DishReady && ProducesDish(s.DisplayRecipe))
                {
                    var actor = KitchenActor.DefaultActor;
                    if (actor != null && actor.IsBusy) actor.CancelTask();
                    s.CollectFinishedDish();
                    return;
                }
                if (s.State == StationState.Preparing && ProducesDish(s.DisplayRecipe))
                {
                    ForceCompletePreparation(s);
                    return;
                }
                if (s.State == StationState.Cooking && ProducesDish(s.DisplayRecipe))
                {
                    // dejar que termine; acercar al jugador
                    return;
                }
            }
        }

        private void TryHelpServeCustomer()
        {
            var actor = KitchenActor.DefaultActor;
            var cm = CustomerManager.Instance;
            CustomerController customer = null;
            if (cm != null && cm.activeCustomers != null)
            {
                for (int i = 0; i < cm.activeCustomers.Count; i++)
                {
                    var c = cm.activeCustomers[i];
                    if (c != null && c.isActiveAndEnabled && c.currentState == CustomerState.WaitingForFood)
                    { customer = c; break; }
                }
            }
            if (customer == null) customer = FindActiveTutorialCustomerAny();
            if (customer == null) return;

            if (actor != null && actor.CarriedDish != null)
            {
                var dish = actor.CarriedDish;
                bool match = dish.recipeData != null && customer.orderedDish != null &&
                    dish.recipeData.recipeID == customer.orderedDish.recipeID;
                if (match || customer.orderedDish == null)
                {
                    if (customer.ReceiveDishFrom(dish, null))
                    {
                        actor.ConsumeCarriedDish(dish);
                        var table = customer.assignedTable;
                        if (table != null)
                        {
                            for (int i = 0; i < table.pendingDinerOrders.Count; i++)
                            {
                                var o = table.pendingDinerOrders[i];
                                if (o != null && !o.isServed && o.customer == customer)
                                { table.FulfillDinerOrder(o, dish); break; }
                            }
                        }
                        GameEvents.TriggerDishDelivered(dish, table);
                        servedCustomerSatisfied = true;
                        return;
                    }
                }
            }

            // Si el plato está en el mesón, usar la ruta normal del actor.
            var counter = DeliveryCounter.Instance;
            if (counter != null && actor != null)
            {
                Table table = customer.assignedTable;
                if (table != null)
                {
                    if (actor.IsBusy) actor.CancelTask();
                    if (actor.RequestServeTable(table)) return;
                }
            }

            // Último recurso: entregar directo desde el mesón.
            if (counter != null && counter.readyDishes.Count > 0 && customer.orderedDish != null)
            {
                DishInstance matchDish = counter.FindMatchingDish(customer.orderedDish);
                if (matchDish == null) matchDish = counter.readyDishes[0];
                if (matchDish != null && customer.ReceiveDishFrom(matchDish, null))
                {
                    counter.readyDishes.Remove(matchDish);
                    var table = customer.assignedTable;
                    if (table != null)
                    {
                        for (int i = 0; i < table.pendingDinerOrders.Count; i++)
                        {
                            var o = table.pendingDinerOrders[i];
                            if (o != null && !o.isServed && o.customer == customer)
                            { table.FulfillDinerOrder(o, matchDish); break; }
                        }
                    }
                    GameEvents.TriggerDishDelivered(matchDish, table);
                    servedCustomerSatisfied = true;
                }
            }
        }

        private void TryHelpCobrarCuenta()
        {
            var cm = CustomerManager.Instance;
            if (cm == null || cm.activeCustomers == null) return;
            for (int i = 0; i < cm.activeCustomers.Count; i++)
            {
                var c = cm.activeCustomers[i];
                if (c == null || !c.isActiveAndEnabled) continue;
                if (c.BillRequested)
                {
                    c.DeliverBill(true);
                    return;
                }
                if (c.currentState == CustomerState.Eating || c.currentState == CustomerState.Paying)
                {
                    // acelerar: si ya está pidiendo cuenta internamente, DeliverBill lo maneja; si no, no forzamos.
                    c.DeliverBill(true);
                    return;
                }
            }
        }

        private void TryHelpComprarIngredientes()
        {
            if (TryCompletePhonePurchaseStepFromStock()) return;
            var inv = InventoryManager.Instance;
            if (inv == null) return;
            RecipeSO recipe = GetActiveCustomerRecipe();
            string itemId = "ing_tomate";
            if (recipe != null && recipe.requiredIngredients != null)
            {
                for (int i = 0; i < recipe.requiredIngredients.Count; i++)
                {
                    var req = recipe.requiredIngredients[i];
                    if (req != null && req.ingredient != null && !string.IsNullOrWhiteSpace(req.ingredient.ingredientID))
                    { itemId = req.ingredient.ingredientID; break; }
                }
            }
            inv.AddItem(itemId, 1, out _);
            AdvanceStep(TutorialStep.ExplainQuestsAndFinish);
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
            ResetStepTimerForCurrentStep();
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
            TriggerCurrentStepMessage(false);
        }

        public void TriggerCurrentStepMessage(bool force)
        {
            if (!isTutorialActive) return;
            if (enabled && gameObject.activeInHierarchy) SubscribeOperatingManager();

            RefreshHintLevelInternal();

            string message = GetMessageForStep(currentStep);
            if (currentStep > TutorialStep.Bienvenida && currentStep < TutorialStep.ExplainQuestsAndFinish)
            {
                if (hintLevel >= 2)
                {
                    string path = GetStepByStepForStep(currentStep);
                    if (!string.IsNullOrEmpty(path)) message = message + "\n" + path;
                }
                else if (hintLevel >= 1)
                {
                    string hint = GetHintForStep(currentStep);
                    if (!string.IsNullOrEmpty(hint)) message = message + "\n" + hint;
                }
            }
            if ((currentStep == TutorialStep.Bienvenida || currentStep == TutorialStep.ExplainQuestsAndFinish) &&
                lastAcknowledgedStep != (int)currentStep)
            {
                awaitingAcknowledgeStep = (int)currentStep;
            }
            else
            {
                awaitingAcknowledgeStep = -1;
            }

            if (!force && lastEmittedStep == currentStep && string.Equals(lastEmittedMessage, message, StringComparison.Ordinal))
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

        public string GetHintForStep(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Moverse: return "Pista: mueve al chef un poco para seguir.";
                case TutorialStep.AbrirRestaurante: return "Pista: busca el botón CERRADO arriba y púlsalo.";
                case TutorialStep.TomarPedido: return "Pista: acércate al cliente que tiene un globo y tócalo.";
                case TutorialStep.CookFirstDish: return "Pista: ve a la cocina, elige la receta y pulsa ¡Comenzar!";
                case TutorialStep.RetirarPlato: return "Pista: vuelve a la estación y tócala para retirar el plato.";
                case TutorialStep.ServeCustomer: return "Pista: con el plato en la mano, toca al cliente que espera.";
                case TutorialStep.CobrarCuenta: return "Pista: cuando pida la cuenta, toca al cliente para cobrar.";
                case TutorialStep.ComprarIngredientes: return "Pista: abre el teléfono, entra a Tienda y compra con Directo.";
                default: return string.Empty;
            }
        }

        public string GetStepByStepForStep(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.Moverse: return "Paso a paso: 1) Camina hacia cualquier lado. 2) Con un par de pasos basta.";
                case TutorialStep.AbrirRestaurante: return "Paso a paso: 1) Mira la barra de arriba. 2) Toca CERRADO. 3) Cambia a ABIERTO y llegan clientes.";
                case TutorialStep.TomarPedido: return "Paso a paso: 1) Acércate al cliente. 2) Tócalo. 3) Queda anotado.";
                case TutorialStep.CookFirstDish: return "Paso a paso: 1) Toca la cocina. 2) Elige la receta. 3) Pulsa ¡Comenzar! 4) Haz los pasos.";
                case TutorialStep.RetirarPlato: return "Paso a paso: 1) Espera que esté listo. 2) Toca la cocina. 3) Retira el plato.";
                case TutorialStep.ServeCustomer: return "Paso a paso: 1) Lleva el plato. 2) Acércate al cliente. 3) Tócalo para servir.";
                case TutorialStep.CobrarCuenta: return "Paso a paso: 1) Espera la cuenta. 2) Toca al cliente. 3) Cobra.";
                case TutorialStep.ComprarIngredientes: return "Paso a paso: 1) Abre el teléfono. 2) Entra a Tienda. 3) Compra con Directo.";
                default: return string.Empty;
            }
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
                    return "Se está cocinando. Espera un momento (en el tutorial no se quema) y retíralo cuando esté listo.";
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
