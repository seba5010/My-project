using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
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

        // Nombre provisional heredado, pendiente de confirmación del propietario.
        public const string MentorName = "Don Mateo";
        public const string HarvestCropMessage = "¡Bienvenido a Villa del Chef! Comencemos cosechando tu primer ingrediente fresco en la parcela de cultivo.";
        public const string HarvestPhoneShopMessage = "Abre la app Tienda en el teléfono y compra un ingrediente. Para el tutorial conviene la entrega Directo porque llega al instante; Paquete tarda 2 minutos y se retira en la app Paquetes.";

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
            return active && satisfied && step == TutorialStep.ServeCustomer;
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
        /// Detecta si el jugador ya recibió una compra de la tienda del teléfono y aún tiene stock.
        /// </summary>
        public static bool HasDeliveredPhonePurchaseWithStock()
        {
            if (QuestManager.IsCropsExpansionUnlocked()) return false;
            var inv = InventoryManager.Instance;
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (inv == null || save == null || save.phoneShopOrders == null) return false;

            for (int i = 0; i < save.phoneShopOrders.Count; i++)
            {
                var order = save.phoneShopOrders[i];
                if (order == null ||
                    order.status != VillaDelChef.Phone.PhoneOrderStatus.Entregado ||
                    order.quantity <= 0 ||
                    string.IsNullOrWhiteSpace(order.itemID))
                {
                    continue;
                }

                if (inv.GetItemCount(order.itemID) > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public bool TryCompletePhonePurchaseStepFromStock()
        {
            if (!isTutorialActive || currentStep != TutorialStep.HarvestFirstCrop) return false;
            if (!HasDeliveredPhonePurchaseWithStock()) return false;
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
                        : "¡Excelente! Ahora haz clic en la Cocina a Gas (o acércate con WASD y pulsa E) para preparar tu primer platillo.";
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
                    string tableAction = isMobile
                        ? "Toca la mesa (o usa el joystick y el botón de acción) para tomar el pedido."
                        : "Haz clic en la mesa (o acércate con WASD y pulsa E) para tomar el pedido.";
                    string withdrawAction = isMobile
                        ? " Cuando el plato esté listo, toca la estación para retirarlo y sírvelo en la mesa; al cobrar avanzarás."
                        : " Cuando el plato esté listo, haz clic en la estación (o pulsa E) para retirarlo y sírvelo en la mesa; al cobrar avanzarás.";
                    return opening + tableAction + withdrawAction;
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
