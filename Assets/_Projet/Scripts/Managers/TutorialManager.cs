using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Phone;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.Managers
{
    public enum TutorialStep
    {
        HarvestFirstCrop = 0,
        CookFirstDish = 1,
        ServeCustomer = 2,
        ExplainMarketAndFarming = 3,
        ExplainQuestsAndFinish = 4,
        Completed = 5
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

        public TutorialStep currentStep = TutorialStep.HarvestFirstCrop;
        public bool isTutorialActive = true;

        // Pausa de lectura (partida del dueño 2026-12-24): mientras el cartel de un paso nuevo espera
        // Siguiente, la paciencia de los clientes, el reloj y la llegada de clientes quedan detenidos.
        private int awaitingAcknowledgeStep = -1;
        private int lastAcknowledgedStep = -1;

        /// <summary>True mientras el tutorial sigue en curso (sin completar ni saltar).</summary>
        public static bool IsTutorialInProgress
        {
            get
            {
                var tm = _instance;
                return tm != null && tm.isTutorialActive && tm.currentStep < TutorialStep.Completed;
            }
        }

        /// <summary>True mientras el cartel de un paso nuevo del tutorial espera que el jugador pulse Siguiente.</summary>
        public static bool IsAwaitingAcknowledge
        {
            get
            {
                var tm = _instance;
                if (tm == null || !tm.isTutorialActive || tm.currentStep >= TutorialStep.Completed) return false;
                if (tm.awaitingAcknowledgeStep != (int)tm.currentStep) return false;
                return VillaDelChef.UI.TutorialUI.IsPanelShowing;
            }
        }

        /// <summary>Marca como leído el cartel actual y reanuda el tiempo del juego.</summary>
        public void AcknowledgeCurrentStep()
        {
            lastAcknowledgedStep = (int)currentStep;
            awaitingAcknowledgeStep = -1;
        }

        // Nombre provisional heredado, pendiente de confirmación del propietario.
        public const string MentorName = "Don Mateo";
        public const string HarvestCropMessage = "¡Bienvenido a Villa del Chef! Comencemos cosechando tu primer ingrediente fresco en la parcela de cultivo.";
        public const string HarvestPhoneShopMessage = "Abre el teléfono en la pestaña de la esquina inferior derecha y compra en la app Tienda. Directo llega al instante; Paquete tarda 2 minutos y retíralo en la app Paquetes.";

        /// <summary>
        /// LANZ2: mensaje del paso 0 según el huerto. Sin exp_crops se guía a comprar por
        /// teléfono; con el huerto desbloqueado se mantiene el texto de cosecha original.
        /// </summary>
        public static string GetHarvestStepMessage(bool cropsExpansionUnlocked)
        {
            return cropsExpansionUnlocked ? HarvestCropMessage : HarvestPhoneShopMessage;
        }

        public event Action<TutorialStep, string> OnTutorialStepChanged;
        public event Action OnTutorialFinished;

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
            // La partida guardada es la autoridad: PlayerPrefs pertenece al dispositivo,
            // no a una partida. Una nueva partida nunca debe heredar el tutorial anterior.
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                currentStep = save.tutorialCompleted
                    ? TutorialStep.Completed
                    : (TutorialStep)Mathf.Clamp(save.tutorialStep, 0, (int)TutorialStep.Completed);
                isTutorialActive = currentStep != TutorialStep.Completed;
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
            if (currentStep == TutorialStep.HarvestFirstCrop)
            {
                CaptureStep0Baseline(save);
            }
            TutorialStep resolvedStep = ResolveEffectiveStep(currentStep);
            if (resolvedStep != currentStep)
            {
                currentStep = resolvedStep;
                SaveProgress();
            }
            RegisterEvents();
            TriggerCurrentStepMessage();
        }

        private bool eventsRegistered;
        private bool cookedDishBeforeStep;
        private bool servedCustomerBeforeStep;
        private RestaurantOperatingManager subscribedOperatingManager;
        private bool step0BaselineCaptured;
        private bool step0StockBaselineCaptured;
        private bool pendingStep0InventoryCheck;
        private readonly HashSet<string> baselineDeliveredOrderIds = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<PhoneShopOrder> baselineDeliveredOrders = new HashSet<PhoneShopOrder>();
        private readonly Dictionary<string, int> baselineStockByNormalizedId = new Dictionary<string, int>(StringComparer.Ordinal);

        private void Update()
        {
            if (pendingStep0InventoryCheck && isTutorialActive && currentStep == TutorialStep.HarvestFirstCrop)
            {
                if (InventoryManager.Instance != null)
                {
                    pendingStep0InventoryCheck = false;
                    TryCompletePhonePurchaseStepFromStock();
                }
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
                GameEvents.OnCropHarvested += HandleCropHarvested;
                GameEvents.OnPhoneShopDelivered += HandlePhoneShopDelivered;
                GameEvents.OnCookingStarted += HandleCookingStarted;
                GameEvents.OnDishBurnt += HandleDishBurnt;
                // Se avanza al cobrar, no solo al entregar el plato.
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
            if (!isTutorialActive || currentStep != TutorialStep.ServeCustomer) return;
            TriggerCurrentStepMessage();
        }

        private void HandleDishBurnt(object _)
        {
            if (!isTutorialActive) return;
            if (currentStep != TutorialStep.CookFirstDish && currentStep != TutorialStep.ServeCustomer) return;
            TriggerCurrentStepMessage();
        }

        private void HandleCropHarvested(object plot, VillaDelChef.ScriptableObjects.CropSO crop, int amount)
        {
            if (isTutorialActive && currentStep == TutorialStep.HarvestFirstCrop)
                AdvanceStep(TutorialStep.CookFirstDish);
        }

        // Un pedido en camino no cuenta, aunque ya haya existencias de ese producto.
        private void HandlePhoneShopDelivered(string itemID, int quantity)
        {
            if (quantity > 0 && ShouldAdvanceAfterPhonePurchase(currentStep, isTutorialActive, QuestManager.IsCropsExpansionUnlocked()) &&
                InventoryManager.Instance != null && InventoryManager.Instance.GetItemCount(itemID) > 0)
                AdvanceStep(TutorialStep.CookFirstDish);
        }

        private void HandleCookingStarted(object station, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (!isTutorialActive || !ProducesDish(recipe)) return;
            if (currentStep == TutorialStep.CookFirstDish)
                AdvanceStep(TutorialStep.ServeCustomer);
            else if (currentStep < TutorialStep.CookFirstDish)
                cookedDishBeforeStep = true;
        }

        public static bool ProducesDish(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            return recipe != null && recipe.outputIngredient == null;
        }

        public static bool ShouldAdvanceAfterPaidService(TutorialStep step, bool active, bool satisfied)
        {
            return active && step == TutorialStep.ServeCustomer && satisfied;
        }

        /// <summary>
        /// LANZ2: decide si una compra del teléfono cumple el paso 0. Solo aplica mientras
        /// el huerto siga bloqueado; con exp_crops desbloqueado el paso exige cosechar.
        /// </summary>
        public static bool ShouldAdvanceAfterPhonePurchase(TutorialStep step, bool active, bool cropsExpansionUnlocked)
        {
            return active && step == TutorialStep.HarvestFirstCrop && !cropsExpansionUnlocked;
        }

        /// <summary>
        /// Toma un marcador de órdenes entregadas y stock al iniciar el paso 0,
        /// para no contar órdenes antiguas ni el pack inicial.
        /// </summary>
        private void CaptureStep0Baseline(SaveData save)
        {
            baselineDeliveredOrderIds.Clear();
            baselineDeliveredOrders.Clear();
            baselineStockByNormalizedId.Clear();
            step0BaselineCaptured = true;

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

            CaptureStep0StockBaseline(InventoryManager.Instance);
        }

        private void CaptureStep0StockBaseline(InventoryManager inv)
        {
            baselineStockByNormalizedId.Clear();
            if (inv == null)
            {
                step0StockBaselineCaptured = false;
                pendingStep0InventoryCheck = true;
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
            step0StockBaselineCaptured = true;
            pendingStep0InventoryCheck = false;
        }

        private bool IsBaselineDeliveredOrder(PhoneShopOrder order)
        {
            if (order == null) return false;
            if (baselineDeliveredOrders.Contains(order)) return true;
            return !string.IsNullOrWhiteSpace(order.orderID) && baselineDeliveredOrderIds.Contains(order.orderID);
        }

        /// <summary>
        /// Detecta si el jugador recibió una compra de la tienda del teléfono DURANTE el tutorial
        /// y aún tiene el stock correspondiente por encima del marcador inicial.
        /// </summary>
        public static bool HasDeliveredPhonePurchaseWithStock()
        {
            return Instance != null && Instance.HasDeliveredPhonePurchaseWithStockForSession();
        }

        private bool HasDeliveredPhonePurchaseWithStockForSession()
        {
            if (QuestManager.IsCropsExpansionUnlocked()) return false;
            if (!step0BaselineCaptured) return false;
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
                if (step0StockBaselineCaptured && !string.IsNullOrEmpty(normKey))
                {
                    baselineStockByNormalizedId.TryGetValue(normKey, out baselineStock);
                }

                int currentStock = inv.GetItemCount(order.itemID);
                if (currentStock > 0 && currentStock >= baselineStock + order.quantity)
                {
                    return true;
                }
            }

            if (!step0StockBaselineCaptured)
            {
                CaptureStep0StockBaseline(inv);
            }
            return false;
        }

        public bool TryCompletePhonePurchaseStepFromStock()
        {
            if (!isTutorialActive || currentStep != TutorialStep.HarvestFirstCrop) return false;
            if (!HasDeliveredPhonePurchaseWithStockForSession()) return false;
            AdvanceStep(TutorialStep.CookFirstDish);
            return true;
        }

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            if (!isTutorialActive || !satisfied) return;
            if (ShouldAdvanceAfterPaidService(currentStep, isTutorialActive, satisfied))
                AdvanceStep(TutorialStep.ExplainMarketAndFarming);
            else if (currentStep < TutorialStep.ServeCustomer)
                servedCustomerBeforeStep = true;
        }

        private void OnDestroy()
        {
            UnsubscribeOperatingManager();
            if (eventsRegistered)
            {
                GameEvents.OnCropHarvested -= HandleCropHarvested;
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
            currentStep = ResolveEffectiveStep(nextStep);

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

        private TutorialStep ResolveEffectiveStep(TutorialStep step)
        {
            if (step == TutorialStep.HarvestFirstCrop && HasDeliveredPhonePurchaseWithStock())
            {
                step = TutorialStep.CookFirstDish;
            }
            if (step == TutorialStep.CookFirstDish &&
                (cookedDishBeforeStep || HasActiveOrReadyDishOnStation()))
            {
                step = TutorialStep.ServeCustomer;
            }
            if (step == TutorialStep.ServeCustomer && servedCustomerBeforeStep)
            {
                step = TutorialStep.ExplainMarketAndFarming;
            }
            return step;
        }

        private static bool HasActiveOrReadyDishOnStation()
        {
            var stations = VillaDelChef.Cooking.CookingStation.allActiveStations;
            if (stations == null) return false;
            for (int i = 0; i < stations.Count; i++)
            {
                var station = stations[i];
                if (station == null) continue;
                if ((station.State == VillaDelChef.Cooking.StationState.Cooking ||
                     station.State == VillaDelChef.Cooking.StationState.Preparing ||
                     station.State == VillaDelChef.Cooking.StationState.DishReady) &&
                    ProducesDish(station.DisplayRecipe))
                {
                    return true;
                }
            }
            return false;
        }

        private static bool HasBurntDishOnStation()
        {
            var stations = VillaDelChef.Cooking.CookingStation.allActiveStations;
            if (stations == null) return false;
            for (int i = 0; i < stations.Count; i++)
            {
                var station = stations[i];
                if (station != null && station.State == VillaDelChef.Cooking.StationState.Burnt)
                {
                    return true;
                }
            }
            return false;
        }

        private static string GetBurntDishMessage(bool isMobile)
        {
            bool cityAllowed = CityAccessConfig.IsCityAccessAllowed(out _);
            if (isMobile)
            {
                return cityAllowed
                    ? "¡Se quemó el plato! Limpia la estación tocándola y puedes cocinar otro. Si te faltan ingredientes, consíguelos en la parcela, los puestos de la villa o la tienda del teléfono."
                    : "¡Se quemó el plato! Limpia la estación tocándola y puedes cocinar otro. Si te faltan ingredientes, abre la tienda del teléfono en la pestaña de la esquina inferior derecha.";
            }
            return cityAllowed
                ? "¡Se quemó el plato! Limpia la estación con clic o E y puedes cocinar otro. Si te faltan ingredientes, consíguelos en la parcela, los puestos de la villa o la tienda del teléfono."
                : "¡Se quemó el plato! Limpia la estación con clic o E y puedes cocinar otro. Si te faltan ingredientes, abre la tienda del teléfono con P o en la esquina inferior derecha.";
        }

        public void NextStepFromButton()
        {
            if (!isTutorialActive) return;
            AcknowledgeCurrentStep();
            if (currentStep == TutorialStep.ServeCustomer)
            {
                // Siguiente recuerda la guía, solo el cobro satisfactorio acredita el servicio.
                TriggerCurrentStepMessage();
                return;
            }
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
            if (currentStep < TutorialStep.Completed && lastAcknowledgedStep != (int)currentStep)
            {
                awaitingAcknowledgeStep = (int)currentStep;
            }
            OnTutorialStepChanged?.Invoke(currentStep, message);
        }

        /// <summary>Mensaje canónico del paso, usado por TutorialUI y las pruebas.</summary>
        public string GetMessageForStep(TutorialStep step)
        {
            bool isMobile = VillaDelChef.UI.MobileTouchControlsUI.IsMobilePlatform();
            switch (step)
            {
                case TutorialStep.HarvestFirstCrop:
                    return GetHarvestStepMessage(QuestManager.IsCropsExpansionUnlocked());
                case TutorialStep.CookFirstDish:
                    if (HasBurntDishOnStation())
                        return GetBurntDishMessage(isMobile);
                    return isMobile
                        ? "¡Excelente! Ahora toca la Cocina a Gas (o usa el joystick y el botón de acción) para preparar tu primer platillo."
                        : "¡Excelente! Ahora haz clic en la Cocina a Gas (o acércate con W, A, S, D y pulsa E) para preparar tu primer platillo.";
                case TutorialStep.ServeCustomer:
                    var restaurant = RestaurantOperatingManager.Instance;
                    bool isClosed = restaurant == null ||
                        restaurant.State == RestaurantOperatingState.Closed ||
                        restaurant.State == RestaurantOperatingState.Closing;
                    string opening = isClosed
                        ? (isMobile ? "Si está cerrado, toca CERRADO para abrir. " : "Si está cerrado, haz clic en CERRADO para abrir. ")
                        : "";
                    if (HasBurntDishOnStation())
                        return opening + GetBurntDishMessage(isMobile);
                    return isMobile
                        ? opening + "Usa el joystick, toca la estación para retirar el plato, llévalo a la mesa y cobra al cliente contento."
                        : opening + "Muévete con W, A, S, D; haz clic en la estación o pulsa E para retirar el plato, llévalo a la mesa y cobra al cliente contento.";
                case TutorialStep.ExplainMarketAndFarming:
                    string openPhoneHint = isMobile
                        ? "Abre el teléfono tocando la pestaña de la esquina inferior derecha"
                        : "Abre el teléfono con P o haz clic en la pestaña de la esquina inferior derecha";
                    if (!CityAccessConfig.IsCityAccessAllowed(out _))
                        return $"¡Primer servicio cobrado! {openPhoneHint} y usa su tienda para reponer ingredientes. Pulsa Siguiente para continuar.";
                    return $"¡Primer servicio cobrado! Repón ingredientes en los puestos de la villa o en la tienda del teléfono. {openPhoneHint}. Pulsa Siguiente para continuar.";
                case TutorialStep.ExplainQuestsAndFinish:
                    return "Al terminar el tutorial, busca «Abrir las puertas» en Misiones del teléfono. Atiende a tres clientes y cobra tu recompensa.";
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

            // Reward (CoinSource.Recompensa para no alimentar misiones EarnCoins, L2-03)
            var eco = EconomyManager.Instance; if (eco != null) eco.AddCoins(15000, CoinSource.Recompensa);
            var prog = ProgressionManager.Instance; if (prog != null) prog.AddExperience(25);
            var audio = AudioManager.Instance; if (audio != null) audio.PlayLevelUp();

            var qm = QuestManager.Instance; if (qm != null) qm.ReloadQuests();

            SaveProgress();
            OnTutorialFinished?.Invoke();
            Debug.Log("[TutorialManager] ¡Tutorial completado con éxito! Recompensa otorgada y guardado permanente.");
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
                SaveManager.Instance.SaveGame();
            }
        }
    }
}
