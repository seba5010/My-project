using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel UI de rescate de pedido (Service Recovery) — ADR-ORDER-05, MX-03, VC-E01, VC-E02, HU-001.
    /// MonoBehaviour singleton con DontDestroyOnLoad. Muestra opciones modales NO pausantes cuando falta un ingrediente.
    /// Opciones dinámicas según contexto:
    /// - "Comprar a proveedor" → abre PhoneUIController en tienda con filtro ingrediente
    /// - "Preparar sustituto compatible" → lista recetas alternativas (RecipeSubstitutionService)
    /// - "Posponer sin penalización" → CustomerController.PausePatience() + Table.ExtendReservation()
    /// - "Avisar cortésmente" → muestra diálogo LeavingAngry pero sin penalización reputación
    /// UI responsive: 16:9/20:9, SafeAreaFitter, botones 44-48px, accesibilidad (icono+texto, no solo color).
    /// </summary>
    public class ServiceRecoveryPresenter : MonoBehaviour
    {
        public static ServiceRecoveryPresenter Instance { get; private set; }

        [Header("UI References")]
        public GameObject panelRoot;
        public RectTransform contentContainer;
        public GameObject optionCardPrefab;
        public Button closeButton;
        public Text titleText;
        public Text subtitleText;
        public CanvasGroup panelCanvasGroup;
        public Image backgroundImage;
        public ScrollRect scrollRect;

        [Header("Visual Config")]
        public Color panelBackgroundColor = new Color(0.12f, 0.08f, 0.04f, 0.95f);
        public Color accentColor = new Color(0.85f, 0.47f, 0.14f, 1f); // ColorAccentWarm
        public Color successColor = new Color(0.31f, 0.55f, 0.23f, 1f); // ColorSuccess
        public Color warningColor = new Color(0.83f, 0.63f, 0.09f, 1f); // ColorWarning
        public Color dangerColor = new Color(0.72f, 0.23f, 0.18f, 1f); // ColorDanger
        public float fadeInDuration = 0.15f;
        public float fadeOutDuration = 0.1f;

        [Header("Accessibility")]
        public Font uiFont;
        public int titleFontSize = 22;
        public int optionTitleFontSize = 16;
        public int optionDescFontSize = 14;
        public float minButtonHeight = 48f;

        // Estado
        private bool _isOpen = false;
        private float _targetAlpha = 0f;
        private readonly List<ServiceRecoveryOptionUI> _activeOptions = new List<ServiceRecoveryOptionUI>();
        private CustomerController _currentCustomer;
        private RecipeSO _currentRecipe;
        private string _missingIngredientId;
        private List<RecoveryOption> _currentOptions;
        private bool _subscribedToEvents = false;

        // Callback de selección
        public event Action<int, RecoveryOption> OnOptionSelectedCallback;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                SceneManager.sceneLoaded += HandleSceneLoaded;
            }
            else if (Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            if (panelRoot != null) panelRoot.SetActive(false);
            if (panelCanvasGroup == null) panelCanvasGroup = (panelRoot != null ? panelRoot.GetComponent<CanvasGroup>() : null);
            if (panelCanvasGroup == null && panelRoot != null) panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();
            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.blocksRaycasts = false;
                panelCanvasGroup.interactable = false;
            }

            SetupCloseButton();
            EnsureUIFont();
        }

        private void Start()
        {
            SubscribeToEvents();
            ApplySafeArea();
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnsubscribeFromEvents();
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (!scene.IsValid()) return;
            if (scene.name != "02_Restaurant" && scene.name != "Restaurant")
            {
                ResetForSceneExit();
            }
        }

        /// <summary>
        /// Cierra el panel y limpia referencias a objetos de escena al salir del restaurante.
        /// </summary>
        public void ResetForSceneExit()
        {
            _isOpen = false;
            _targetAlpha = 0f;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.blocksRaycasts = false;
                panelCanvasGroup.interactable = false;
            }
            _currentCustomer = null;
            _currentRecipe = null;
            _missingIngredientId = null;
            _currentOptions = null;
        }

        private void Update()
        {
            // Animación de fade in/out
            if (panelCanvasGroup != null && !Mathf.Approximately(panelCanvasGroup.alpha, _targetAlpha))
            {
                float speed = _targetAlpha > panelCanvasGroup.alpha ? (1f / fadeInDuration) : (1f / fadeOutDuration);
                panelCanvasGroup.alpha = Mathf.MoveTowards(panelCanvasGroup.alpha, _targetAlpha, speed * Time.unscaledDeltaTime);

                if (panelCanvasGroup.alpha <= 0f && !_isOpen)
                {
                    if (panelRoot != null) panelRoot.SetActive(false);
                    panelCanvasGroup.blocksRaycasts = false;
                    panelCanvasGroup.interactable = false;
                }
            }

            if (_isOpen && (_currentCustomer == null || !_currentCustomer.gameObject.activeInHierarchy || _currentCustomer.currentState == CustomerState.Leaving))
            {
                Close();
                return;
            }

            // Cerrar con ESC
            if (_isOpen && EscapeRouter.TryConsume(EscapePriority.Dialog))
            {
                Close();
            }
        }

        private void EnsureUIFont()
        {
            if (uiFont == null)
            {
                uiFont = UIFontHelper.GetCozyFont();
            }
        }

        private void ApplySafeArea()
        {
            GameObject safeAreaTarget = panelRoot != null ? panelRoot : gameObject;
            if (safeAreaTarget.GetComponent<Canvas>() == null && safeAreaTarget.GetComponent<SafeAreaFitter>() == null)
            {
                safeAreaTarget.AddComponent<SafeAreaFitter>();
            }

            if (panelRoot != null && panelRoot.transform is RectTransform panelRect)
            {
                RectTransform parentRect = panelRect.parent as RectTransform;
                Vector2 available = parentRect != null && parentRect.rect.width > 0f && parentRect.rect.height > 0f
                    ? parentRect.rect.size
                    : new Vector2(Screen.safeArea.width, Screen.safeArea.height);
                panelRect.sizeDelta = CalculateResponsivePanelSize(available);
            }
        }

        public static Vector2 CalculateResponsivePanelSize(Vector2 availableSize)
        {
            const float margin = 24f;
            float maxWidth = Mathf.Min(560f, availableSize.x - margin);
            float maxHeight = Mathf.Min(720f, availableSize.y - margin);
            return new Vector2(Mathf.Max(1f, maxWidth), Mathf.Max(1f, maxHeight));
        }

        private void SetupCloseButton()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
                UIFontHelper.SetupButton(closeButton);
                var btnText = closeButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    UIFontHelper.ApplyCozyStyle(btnText, 16, Color.white, true);
                    btnText.text = "✕";
                }

                var layoutElement = closeButton.GetComponent<LayoutElement>();
                if (layoutElement == null) layoutElement = closeButton.gameObject.AddComponent<LayoutElement>();
                layoutElement.minHeight = minButtonHeight;
                layoutElement.preferredHeight = minButtonHeight;
            }
        }

        private void SubscribeToEvents()
        {
            if (_subscribedToEvents) return;
            GameEvents.OnCustomerOrdered += OnCustomerOrderedHandler;
            _subscribedToEvents = true;
        }

        private void UnsubscribeFromEvents()
        {
            if (!_subscribedToEvents) return;
            GameEvents.OnCustomerOrdered -= OnCustomerOrderedHandler;
            _subscribedToEvents = false;
        }

        private void OnCustomerOrderedHandler(object customerObj)
        {
            // Este presenter se muestra explícitamente vía ShowRecoveryOptions, no automáticamente.
            // El handler está aquí para futuras extensiones (ej. auto-mostrar en ciertos casos).
        }

        /// <summary>
        /// Muestra el panel de opciones de rescate para un ingrediente faltante.
        /// </summary>
        /// <param name="customer">Cliente afectado</param>
        /// <param name="recipe">Receta que no se puede completar</param>
        /// <param name="missingIngredientId">ID del ingrediente faltante</param>
        /// <param name="options">Opciones personalizadas (null = generar automáticamente)</param>
        public void ShowRecoveryOptions(CustomerController customer, RecipeSO recipe, string missingIngredientId, List<RecoveryOption> options = null)
        {
            if (customer == null || recipe == null || string.IsNullOrEmpty(missingIngredientId))
            {
                Debug.LogWarning("[ServiceRecoveryPresenter] Parámetros inválidos para ShowRecoveryOptions");
                return;
            }

            _currentCustomer = customer;
            _currentRecipe = recipe;
            _missingIngredientId = missingIngredientId;

            // Generar opciones si no se proporcionan
            if (options == null || options.Count == 0)
            {
                _currentOptions = GenerateDefaultOptions(customer, recipe, missingIngredientId);
            }
            else
            {
                _currentOptions = options;
            }

            ApplySafeArea();
            RebuildOptionsList();

            _isOpen = true;
            _targetAlpha = 1f;

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                if (panelCanvasGroup != null)
                {
                    panelCanvasGroup.alpha = 0f;
                    panelCanvasGroup.blocksRaycasts = true;
                    panelCanvasGroup.interactable = true;
                }
            }

            // Asegurar que esté al frente
            if (panelRoot != null)
            {
                panelRoot.transform.SetAsLastSibling();
            }

            // Accesibilidad: anunciar apertura sobre el cliente (coordenada de mundo, no de UI)
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null)
            {
                Vector3 worldPos = customer != null ? customer.transform.position + Vector3.up * 1.5f : Vector3.zero;
                floatingTextManagerRef.Show("Opciones de Rescate", worldPos, Color.white);
            }
        }

        /// <summary>
        /// Genera las opciones por defecto según el contexto actual.
        /// </summary>
        private List<RecoveryOption> GenerateDefaultOptions(CustomerController customer, RecipeSO recipe, string missingIngredientId)
        {
            var options = new List<RecoveryOption>();
            var inventory = InventoryManager.Instance;
            var ingredientSO = (Resources.Load<IngredientSO>($"Ingredients/{missingIngredientId}") is var ingredientSORef && ingredientSORef != null ? ingredientSORef 
                : FindIngredientById(missingIngredientId));
            string ingredientName = ingredientSO != null ? ingredientSO.ingredientName : missingIngredientId;

            // Opción 1: Comprar a proveedor
            options.Add(new RecoveryOption
            {
                id = "buy_supplier",
                title = "Comprar a proveedor",
                description = $"Abre la tienda del teléfono filtrada por \"{ingredientName}\"",
                iconName = "ui_icon_shopping_cart",
                actionType = RecoveryActionType.BuyFromSupplier,
                isAvailable = PhoneUIController.Instance != null,
                payload = missingIngredientId
            });

            // Opción 2: Preparar sustituto compatible
            var substitutes = (RecipeSubstitutionService.Instance is var recipeSubstitutionServiceRef && recipeSubstitutionServiceRef != null ? recipeSubstitutionServiceRef.GetSubstituteRecipes(recipe, inventory) : null);
            bool hasSubstitutes = substitutes != null && substitutes.Count > 0;
            options.Add(new RecoveryOption
            {
                id = "prepare_substitute",
                title = "Preparar sustituto",
                description = hasSubstitutes 
                    ? $"Recetas alternativas disponibles: {substitutes.Count}" 
                    : "No hay sustitutos viables con inventario actual",
                iconName = "ui_icon_swap_recipe",
                actionType = RecoveryActionType.PrepareSubstitute,
                isAvailable = hasSubstitutes,
                payload = substitutes
            });

            // Opción 3: Posponer sin penalización
            options.Add(new RecoveryOption
            {
                id = "postpone_order",
                title = "Posponer sin penalización",
                description = "Pausa la paciencia del cliente y extiende la reserva de mesa",
                iconName = "ui_icon_pause_clock",
                actionType = RecoveryActionType.PostponeWithoutPenalty,
                isAvailable = customer != null && customer.assignedTable != null,
                payload = null
            });

            // Opción 4: Avisar cortésmente (sin penalización de reputación)
            options.Add(new RecoveryOption
            {
                id = "notify_politely",
                title = "Avisar cortésmente",
                description = "El cliente se va molesto pero SIN penalización de reputación",
                iconName = "ui_icon_speech_bubble",
                actionType = RecoveryActionType.NotifyPolitely,
                isAvailable = true,
                payload = null
            });

            return options;
        }

        private IngredientSO FindIngredientById(string ingredientId)
        {
            var allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            foreach (var ing in allIngredients)
            {
                if (ing != null && ing.ingredientID == ingredientId) return ing;
            }
            return null;
        }

        private void RebuildOptionsList()
        {
            if (contentContainer == null || optionCardPrefab == null) return;

            // Limpiar opciones existentes
            foreach (var option in _activeOptions)
            {
                if (option != null) Destroy(option.gameObject);
            }
            _activeOptions.Clear();

            // Actualizar textos de cabecera
            if (titleText != null)
            {
                titleText.text = "Rescate de Pedido";
                UIFontHelper.ApplyCozyStyle(titleText, titleFontSize, new Color(0.96f, 0.85f, 0.60f, 1f), true);
            }

            if (subtitleText != null)
            {
                var missingIng = FindIngredientById(_missingIngredientId);
                string ingName = missingIng != null ? missingIng.ingredientName : _missingIngredientId;
                subtitleText.text = $"Falta \"{ingName}\" para \"{_currentRecipe.recipeName}\"";
                UIFontHelper.ApplyCozyStyle(subtitleText, 14, UIDesignTheme.ColorParchmentDark, false);
            }

            // Configurar fondo
            if (backgroundImage != null)
            {
                backgroundImage.color = panelBackgroundColor;
            }

            // Crear tarjeta por cada opción
            foreach (var option in _currentOptions)
            {
                CreateOptionCard(option);
            }

            // Forzar rebuild del layout
            LayoutRebuilder.ForceRebuildLayoutImmediate(contentContainer);

            // Scroll al inicio
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private void CreateOptionCard(RecoveryOption option)
        {
            GameObject cardGO = Instantiate(optionCardPrefab, contentContainer);
            var optionUI = cardGO.GetComponent<ServiceRecoveryOptionUI>();

            if (optionUI == null)
            {
                optionUI = cardGO.AddComponent<ServiceRecoveryOptionUI>();
            }

            optionUI.Initialize(option, this, _activeOptions.Count);
            _activeOptions.Add(optionUI);
        }

        /// <summary>
        /// Callback invocado cuando se selecciona una opción.
        /// </summary>
        public void OnOptionSelected(int optionIndex)
        {
            if (optionIndex < 0 || optionIndex >= _currentOptions.Count) return;

            var selectedOption = _currentOptions[optionIndex];
            if (!selectedOption.isAvailable) return;

            ExecuteOptionAction(selectedOption);

            // Registrar en StoryEpisodeService si hay episodio activo
            if (!string.IsNullOrEmpty((_currentCustomer != null ? _currentCustomer.CurrentEpisodeOrderId : null)) 
                && StoryEpisodeService.Instance != null)
            {
                if (StoryEpisodeService.Instance.TryGetStoryIdByOrderId(_currentCustomer.CurrentEpisodeOrderId, out string storyId))
                {
                    // Podríamos añadir un flag narrativo aquí
                    StoryEpisodeService.Instance.SetEpisodeFlag(storyId, $"recovery_{selectedOption.id}", true);
                }
            }

            Close();
            OnOptionSelectedCallback?.Invoke(optionIndex, selectedOption);
        }

        private void ExecuteOptionAction(RecoveryOption option)
        {
            switch (option.actionType)
            {
                case RecoveryActionType.BuyFromSupplier:
                    ExecuteBuyFromSupplier(option.payload as string);
                    break;
                case RecoveryActionType.PrepareSubstitute:
                    ExecutePrepareSubstitute(option.payload as List<RecipeSO>);
                    break;
                case RecoveryActionType.PostponeWithoutPenalty:
                    ExecutePostponeWithoutPenalty();
                    break;
                case RecoveryActionType.NotifyPolitely:
                    ExecuteNotifyPolitely();
                    break;
            }
        }

        private void ExecuteBuyFromSupplier(string ingredientId)
        {
            if (PhoneUIController.Instance != null)
            {
                PhoneUIController.Instance.TogglePhone();
                // Navegar a la tienda con filtro del ingrediente
                // PhoneUIController tiene lógica interna para filtrar por categoría/ingrediente
                // Aquí podríamos añadir un método público en PhoneUIController para filtrar
                Vector3 worldPos = _currentCustomer != null ? _currentCustomer.transform.position + Vector3.up * 1.5f : Vector3.up * 2f;
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"Buscando {ingredientId} en la tienda...", worldPos, UIDesignTheme.ColorAccentWarm);
            }
        }

        private void ExecutePrepareSubstitute(List<RecipeSO> substitutes)
        {
            if (substitutes == null || substitutes.Count == 0) return;

            // Si hay una sola opción, usarla directamente
            if (substitutes.Count == 1)
            {
                ApplySubstituteRecipe(substitutes[0]);
                return;
            }

            // Si hay múltiples, podríamos mostrar un sub-menú de selección
            // Por ahora usamos la primera (mejor prioridad)
            ApplySubstituteRecipe(substitutes[0]);
        }

        private void ApplySubstituteRecipe(RecipeSO substituteRecipe)
        {
            if (_currentCustomer == null || substituteRecipe == null) return;

            // Cambiar el pedido del cliente a la receta sustituta
            _currentCustomer.orderedDish = substituteRecipe;
            _currentCustomer.RefreshOrderBubblePresentation();

            // Actualizar la orden en la mesa
            if (_currentCustomer.assignedTable != null)
            {
                _currentCustomer.assignedTable.RegisterDinerOrder(_currentCustomer, substituteRecipe);
            }

            // Publicar evento de nuevo pedido
            GameEvents.TriggerCustomerOrdered(_currentCustomer);

            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"¡Cambio a {substituteRecipe.recipeName}!", _currentCustomer.transform.position + Vector3.up * 1.5f, UIDesignTheme.ColorSuccess);
        }

        private void ExecutePostponeWithoutPenalty()
        {
            if (_currentCustomer == null) return;

            // Pausar paciencia del cliente
            _currentCustomer.currentPatience = Mathf.Max(_currentCustomer.currentPatience, 30f); // Mínimo 30s extra
            _currentCustomer.maxPatience = Mathf.Max(_currentCustomer.maxPatience, _currentCustomer.currentPatience);

            // Extender reserva de mesa
            if (_currentCustomer.assignedTable != null)
            {
                Table table = _currentCustomer.assignedTable;
                table.isReserved = true;
                table.tableState = TableState.Reserved;

                // Garantizar liberación al expirar o al irse el cliente (no dejar Reserved huérfano).
                StartCoroutine(ReleaseReservationWhenCustomerLeavesOrExpires(_currentCustomer, table));
            }

            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show("Pedido pospuesto sin penalización", _currentCustomer.transform.position + Vector3.up * 1.5f, UIDesignTheme.ColorSuccess);
        }

        private System.Collections.IEnumerator ReleaseReservationWhenCustomerLeavesOrExpires(CustomerController customer, Table table)
        {
            // Esperar mientras el cliente siga activo y con paciencia; liberar al expirar o irse.
            while (customer != null && table != null)
            {
                bool customerLeaving = customer.currentState == CustomerState.Leaving || !customer.gameObject.activeInHierarchy;
                bool patienceExpired = customer.currentPatience <= 0f;
                if (customerLeaving || patienceExpired)
                {
                    break;
                }

                // Si la mesa ya no está reservada/ocupada por este contexto, salir sin tocar nada.
                bool sameCustomerContext = table.currentCustomer == customer || customer.assignedTable == table;
                bool samePartyContext = table.currentParty != null && (customer.isPartyMember || customer.isParty);
                if (!sameCustomerContext && !samePartyContext)
                {
                    yield break;
                }

                if (!table.isReserved && table.tableState != TableState.Reserved)
                {
                    yield break;
                }

                yield return null;
            }

            if (customer == null || table == null) yield break;
            if (!table.isReserved && table.tableState != TableState.Reserved) yield break;

            bool sameCustomerContextFinal = table.currentCustomer == customer || customer.assignedTable == table;
            bool samePartyContextFinal = table.currentParty != null && (customer.isPartyMember || customer.isParty);
            if (!sameCustomerContextFinal && !samePartyContextFinal) yield break;

            bool isPartyGroup = customer.isPartyMember || customer.isParty || table.currentParty != null;
            if (isPartyGroup)
            {
                table.RemoveDinerOrder(customer);
                ReleaseOnlyAffectedGroupMember(table, customer);
                customer.ReleaseTableReference();
            }
            else
            {
                table.CancelCustomerReservation(customer);
                customer.ReleaseTableReference();
            }
        }

        private void ExecuteNotifyPolitely()
        {
            if (_currentCustomer == null) return;

            // Mostrar diálogo LeavingAngry PERO sin penalización de reputación
            // Usamos el sistema de diálogos narrativos
            if (NarrativeBubbleUI.Instance != null)
            {
                NarrativeBubbleUI.Instance.ShowNarrativeDialogue(
                    _currentCustomer,
                    "Lo siento mucho, no podemos preparar tu pedido hoy. ¡Vuelve pronto!",
                    3.5f,
                    DialogueMoment.Failure);
            }

            // Cliente se va SIN penalización de reputación
            // Forzar estado Leaving pero sin llamar a TriggerCustomerServed con false
            _currentCustomer.currentState = CustomerState.Leaving;

            // Liberar mesa y silla
            if (_currentCustomer.assignedTable != null)
            {
                Table table = _currentCustomer.assignedTable;
                table.RemoveDinerOrder(_currentCustomer);

                bool isPartyGroup = _currentCustomer.isPartyMember || _currentCustomer.isParty || table.currentParty != null;
                if (isPartyGroup)
                {
                    ReleaseOnlyAffectedGroupMember(table, _currentCustomer);
                }
                else
                {
                    table.CancelCustomerReservation(_currentCustomer);
                }
            }

            _currentCustomer.ReleaseTableReference();

            // Despawn limpio
            _currentCustomer.LeaveRestaurant();
        }

        private static void ReleaseOnlyAffectedGroupMember(Table table, CustomerController customer)
        {
            if (table == null || customer == null) return;

            // Liberar solo la silla del cliente afectado; no tocar el resto del grupo.
            if (customer.assignedChair != null)
            {
                customer.assignedChair.SetOccupied(false);
            }

            bool anyOtherActive = false;
            if (table.currentParty != null && table.currentParty.members != null)
            {
                for (int i = 0; i < table.currentParty.members.Count; i++)
                {
                    CustomerController member = table.currentParty.members[i];
                    if (member == null || member == customer) continue;
                    if (member.assignedTable == table)
                    {
                        anyOtherActive = true;
                        break;
                    }
                }
            }
            else
            {
                // Grupo sin controlador: verificar sillas ocupadas por otros clientes.
                for (int i = 0; i < table.chairs.Count; i++)
                {
                    Chair chair = table.chairs[i];
                    if (chair == null || chair == customer.assignedChair) continue;
                    if (chair.isOccupied)
                    {
                        anyOtherActive = true;
                        break;
                    }
                }
            }

            if (!anyOtherActive)
            {
                // Era el último miembro activo: liberar reserva del grupo/mesa de forma segura.
                if (table.currentParty != null)
                {
                    table.CancelPartyReservation(table.currentParty);
                }
                else
                {
                    table.CancelCustomerReservation(customer);
                }
            }
        }

        /// <summary>
        /// Cierra el panel de rescate.
        /// </summary>
        public void Close()
        {
            if (!_isOpen) return;

            _isOpen = false;
            _targetAlpha = 0f;

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.blocksRaycasts = false;
                panelCanvasGroup.interactable = false;
            }

            // Limpiar referencias
            _currentCustomer = null;
            _currentRecipe = null;
            _missingIngredientId = null;
            _currentOptions = null;
        }

        /// <summary>
        /// Alterna apertura/cierre (para testing).
        /// </summary>
        public void Toggle()
        {
            if (_isOpen) Close();
        }

        public bool IsOpen => _isOpen;

        // ==================== DATA STRUCTURES ====================

        /// <summary>
        /// Tipo de acción de rescate.
        /// </summary>
        public enum RecoveryActionType
        {
            BuyFromSupplier,
            PrepareSubstitute,
            PostponeWithoutPenalty,
            NotifyPolitely
        }

        /// <summary>
        /// Opción de rescate individual.
        /// </summary>
        [Serializable]
        public class RecoveryOption
        {
            public string id;
            public string title;
            public string description;
            public string iconName;
            public RecoveryActionType actionType;
            public bool isAvailable = true;
            [System.NonSerialized] public object payload; // ingredientId, List<RecipeSO>, etc.
        }
    }
}
