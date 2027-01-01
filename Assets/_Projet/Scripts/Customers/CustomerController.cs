using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Managers;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.Customers
{
    public enum CustomerState
    {
        Entering,
        FindingTable,
        WalkingToTable,
        DecidingOrder,
        WaitingForOrderTaking,
        WaitingForFood,
        Eating,
        Paying,
        Leaving
    }

    public class CustomerController : MonoBehaviour, IPoolable, VillaDelChef.Interaction.IInteractable
    {
        private static readonly WaitForSeconds Wait200ms = new WaitForSeconds(0.2f);
        private static readonly WaitForSeconds Wait500ms = new WaitForSeconds(0.5f);
        private static readonly WaitForSeconds Wait2000ms = new WaitForSeconds(2.0f);
        private static readonly WaitForSeconds Wait300ms = new WaitForSeconds(0.3f);

        [Header("Data")]
        public CustomerSO customerData;
        public CustomerState currentState = CustomerState.Entering;

        [Header("Target Info")]
        public Table assignedTable;
        public Chair assignedChair;
        public RecipeSO orderedDish;
        public RecipeSO orderedRecipe { get => orderedDish; set => orderedDish = value; }
        public DishInstance personalDish;
        public Vector2Int exitGridPos;

        [Header("Story Episode Integration")]
        private string currentEpisodeOrderId;
        private string currentEpisodeStoryId;

        /// <summary>
        /// ID de la comanda de episodio narrativo activo (StoryEpisodeService).
        /// </summary>
        public string CurrentEpisodeOrderId => currentEpisodeOrderId;
        
        /// <summary>
        /// ID de la historia del episodio narrativo activo.
        /// </summary>
        public string CurrentEpisodeStoryId => currentEpisodeStoryId;

        [Header("Timers & Patience")]
        public float currentPatience = 60f;
        public float maxPatience = 60f;
        public float eatingDuration = 6f;
        [Tooltip("Margen mínimo para desplazarse, cocinar y entregar sin depender de un ayudante.")]
        [SerializeField] private float serviceBufferSeconds = 18f;

        private float recuerdoPatienceMultiplier = 1f;
        public float RecuerdoPatienceMultiplier => recuerdoPatienceMultiplier;

        public void SetRecuerdoPatienceMultiplier(float multiplier)
        {
            recuerdoPatienceMultiplier = Mathf.Max(0.05f, multiplier);
        }

        public void ResetRecuerdoPatienceMultiplier()
        {
            recuerdoPatienceMultiplier = 1f;
        }

        public void RestorePatienceSeconds(float seconds)
        {
            if (seconds <= 0f) return;
            currentPatience = Mathf.Min(maxPatience, currentPatience + seconds);
        }

        public void ReducePatienceSecondsWithFloor(float seconds, float minRemainingSeconds)
        {
            if (seconds <= 0f) return;
            if (VillaDelChef.Managers.TutorialManager.IsTutorialInProgress) return;
            float reduced = currentPatience - seconds;
            currentPatience = currentPatience <= minRemainingSeconds
                ? currentPatience
                : Mathf.Max(minRemainingSeconds, reduced);
        }

        /// <summary>
        /// La paciencia efectiva nunca debe ser menor que el tiempo real de preparación más el
        /// desplazamiento/entrega. Evita que un cliente impaciente pida una receta de 22 s
        /// con 30 s de paciencia y quede matemáticamente condenado (UAT-018).
        /// </summary>
        public static float ComputePatienceForRecipe(float basePatienceSeconds, float preparationTimeSeconds, float bufferSeconds)
        {
            float basePatience = Mathf.Max(1f, basePatienceSeconds);
            float required = Mathf.Max(0f, preparationTimeSeconds) + Mathf.Max(0f, bufferSeconds);
            return Mathf.Max(basePatience, required);
        }

        /// <summary>Ir, tocar los pasos y recoger una etapa previa (lavar, picar, amasar, dorar).</summary>
        public const float StageHandlingSeconds = 8f;
        /// <summary>Un solo cocinero reparte su tiempo: tope de espera sumado por los pedidos anteriores.</summary>
        public const float MaxQueueSeconds = 90f;
        private const float QueueShare = 0.5f;
        private const float UnknownOrderSeconds = 24f;

        /// <summary>
        /// Posición del aviso de comanda: sobre la mesa asignada (o al lado del cliente)
        /// para no tapar el globo ni la frase sobre la cabeza.
        /// </summary>
        public static Vector3 GetOrderNoticePosition(Vector3 customerPos, Vector3? tablePos)
        {
            if (tablePos.HasValue)
                return tablePos.Value + Vector3.down * 0.4f; // el aviso sube al nacer: más arriba pisaba la frase
            return customerPos + Vector3.right * 0.75f + Vector3.up * 0.2f;
        }

        /// <summary>
        /// Holgura sobre el tiempo real del pedido. El carácter del cliente sigue pesando en
        /// platos largos: el impaciente da poco margen y el generoso bastante.
        /// </summary>
        public static float PatienceSlack(float basePatienceSeconds)
            => Mathf.Lerp(1.6f, 2.2f, Mathf.InverseLerp(30f, 75f, basePatienceSeconds));

        /// <summary>Lo que tarda de verdad un pedido atendido a buen ritmo por una persona.</summary>
        public static float ComputeExpectedServiceSeconds(float preparationSeconds, int stages, float bufferSeconds)
            => Mathf.Max(0f, preparationSeconds) + Mathf.Max(0, stages) * StageHandlingSeconds + Mathf.Max(0f, bufferSeconds);

        /// <summary>
        /// Paciencia de un pedido: nunca menos que la regla base (UAT-018), y proporcional al
        /// trabajo completo (cocción, etapas previas, traslados y pedidos que ya estaban en cola).
        /// </summary>
        public static float ComputeServicePatience(float basePatienceSeconds, float preparationSeconds, int stages,
            float queueSeconds, float bufferSeconds)
        {
            float work = ComputeExpectedServiceSeconds(preparationSeconds, stages, bufferSeconds) +
                Mathf.Clamp(queueSeconds, 0f, MaxQueueSeconds);
            return Mathf.Max(ComputePatienceForRecipe(basePatienceSeconds, preparationSeconds, bufferSeconds),
                work * PatienceSlack(basePatienceSeconds));
        }

        /// <summary>Trabajo estimado de este pedido; lo usan los pedidos siguientes para calcular su cola.</summary>
        public float ExpectedServiceSeconds { get; private set; }

        /// <summary>Parte del trabajo de los pedidos abiertos que retrasará a uno nuevo.</summary>
        internal static float PendingWorkSeconds(CustomerController newcomer)
        {
            var build = BuildManager.Instance;
            if (build == null || build.activeFurniture == null) return 0f;
            float total = 0f;
            foreach (var furniture in build.activeFurniture)
            {
                if (!(furniture is Table table) || !table.isActiveAndEnabled || table.pendingDinerOrders == null) continue;
                foreach (var order in table.pendingDinerOrders)
                {
                    if (order == null || order.isServed || order.isDeliveryReserved || order.customer == null ||
                        order.customer == newcomer || order.customer.currentState != CustomerState.WaitingForFood) continue;
                    float work = order.customer.ExpectedServiceSeconds;
                    total += (work > 0f ? work : UnknownOrderSeconds) * QueueShare;
                }
            }
            return total;
        }

        // ---------------------------------------------------------------- la cuenta
        // Pedido del dueño 2026-12-24: al terminar de comer el cliente llama para pedir la cuenta,
        // la boleta tarda unos segundos en escribirse, paga y se retira. Durante toda la espera
        // sigue en estado Eating, así cierre, mesa y grupo se comportan como siempre.

        public enum BillStage { None, Waiting, Writing, Paid, EnCaja }

        /// <summary>Si nadie le lleva la cuenta, deja el pago en la caja y se va sin molestarse.</summary>
        public const float BillWaitSeconds = 20f;
        /// <summary>Ventaja del jugador antes de que el ayudante lleve la cuenta.</summary>
        public const float BillHelperDelaySeconds = 5f;

        public BillStage Bill { get; private set; }
        public float BillWaited { get; private set; }
        private float billStartedAt;
        private float billSeconds;
        private bool billByPlayer;
        private bool? billByCard;

        /// <summary>Entre 3 y 5 segundos según los platos de la mesa.</summary>
        public static float BillSecondsFor(int dishes) => Mathf.Clamp(2.5f + 0.5f * dishes, 3f, 5f);

        private CustomerPartyController BillParty => isParty ? partyController : null;

        /// <summary>La mesa completa terminó de comer y espera la cuenta.</summary>
        public bool BillRequested => Bill == BillStage.Waiting && (BillParty == null || BillParty.EveryoneAskedForBill());

        /// <summary>Lleva la cuenta a la mesa: una sola boleta para todos los que comieron juntos.</summary>
        public bool DeliverBill(bool byPlayer)
        {
            if (!BillRequested || !RestaurantPayments.IsReady) return false;
            List<CustomerController> payers = BillParty != null
                ? BillParty.MembersWaitingForBill()
                : new List<CustomerController> { this };
            bool card = RestaurantPayments.RollCard();
            float seconds = BillSecondsFor(payers.Count);
            foreach (CustomerController payer in payers) payer.BeginBill(card, byPlayer, seconds);
            RestaurantPayments.Instance.ShowBillDraft(payers, card, seconds);
            return true;
        }

        private void BeginBill(bool card, bool byPlayer, float seconds)
        {
            Bill = BillStage.Writing;
            billByCard = card;
            billByPlayer = byPlayer;
            billSeconds = seconds;
            billStartedAt = Time.time;
            raiseHandAnimation?.RequestStop();
        }

        private IEnumerator RequestBillRoutine()
        {
            Bill = BillStage.Waiting;
            BillWaited = 0f;
            bool announced = false;
            while (Bill == BillStage.Waiting && BillWaited < BillWaitSeconds && IsAssignedSeatValid())
            {
                if (BillRequested)
                {
                    if (!HasActiveDialogue && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress) BillWaited += Time.deltaTime;
                    var pendientes = BillParty?.MembersWaitingForBill();
                    bool calls = pendientes == null || (pendientes.Count > 0 && pendientes[0] == this);
                    if (calls && !announced)
                    {
                        announced = true;
                        RestaurantPayments.Instance?.AnnounceBill();
                    }
                    if (calls) ShowBillBubble(BillWaited);
                }
                yield return null;
            }

            if (BillRequested && BillWaited >= BillWaitSeconds && IsAssignedSeatValid())
            {
                // Un representante por mesa. Todos conservan el mismo ciclo de pago.
                var mesa = BillParty?.MembersWaitingForBill() ?? new List<CustomerController> { this };
                foreach (var cliente in mesa)
                {
                    cliente.Bill = BillStage.EnCaja;
                    cliente.HideBillBubble();
                }
                yield return IrALaCaja();
                foreach (var cliente in mesa)
                    if (cliente != null && cliente.Bill == BillStage.EnCaja) cliente.Bill = BillStage.Paid;
            }
            float limiteCaja = Time.time + 18f;
            while (Bill == BillStage.EnCaja && Time.time < limiteCaja) yield return null;
            while (Bill == BillStage.Writing && Time.time - billStartedAt < billSeconds && IsAssignedSeatValid())
            {
                if (BillParty == null || orderBubble != null && orderBubble.activeSelf)
                    ShowBillProgress(Mathf.Clamp01((Time.time - billStartedAt) / billSeconds));
                yield return null;
            }
            Bill = BillStage.Paid;
            HideBillBubble();
        }

        /// <summary>Globo que aparece de un salto y se agita cada par de segundos, como quien levanta la mano.</summary>
        private void ShowBillBubble(float age)
        {
            if (orderBubble == null || isDialogueActive) return;
            if (!orderBubble.activeSelf)
            {
                if (patienceBar != null) patienceBar.SetActive(false);
                orderBubble.SetActive(true);
                RefreshOrderBubblePresentation();
            }
            if (raiseHandAnimation != null) raiseHandAnimation.TryBegin();
            if (orderIconRenderer == null) return;
            float cycle = Mathf.Repeat(age, 2f);
            orderIconRenderer.transform.localRotation = Quaternion.Euler(0f, 0f,
                cycle < 0.7f ? Mathf.Sin(cycle * 27f) * 16f * (1f - cycle / 0.7f) : 0f);
        }

        /// <summary>La barra del globo se llena mientras se escribe la boleta.</summary>
        private void ShowBillProgress(float progress)
        {
            if (orderBubble == null || isDialogueActive) return;
            if (!orderBubble.activeSelf || patienceBar != null && !patienceBar.activeSelf)
            {
                orderBubble.SetActive(true);
                if (patienceBar != null) patienceBar.SetActive(true);
                RefreshOrderBubblePresentation();
                if (orderIconRenderer != null) orderIconRenderer.transform.localRotation = Quaternion.identity;
            }
            if (patienceBarFillTransform != null)
                patienceBarFillTransform.localScale = new Vector3(patienceFillBaseScale.x * progress, patienceFillBaseScale.y, 1f);
            if (patienceBarFillRenderer != null) patienceBarFillRenderer.color = new Color(0.25f, 0.62f, 0.95f);
            if (patienceCountdownUI != null && patienceCountdownUI.CountdownText != null)
                patienceCountdownUI.CountdownText.text = string.Empty;
        }

        private void HideBillBubble()
        {
            if (raiseHandAnimation != null) raiseHandAnimation.ForceRestore();
            if (orderIconRenderer != null) orderIconRenderer.transform.localRotation = Quaternion.identity;
            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
        }

        private IEnumerator IrALaCaja()
        {
            var caja = RestaurantPayments.Instance;
            var grid = GridManager.Instance;
            if (caja == null || grid == null) yield break;
            var destino = grid.WorldToGrid(caja.transform.position);
            var origen = grid.WorldToGrid(transform.position);
            foreach (var lado in ExitOffsets)
            {
                var celda = destino + lado;
                if (!grid.IsWalkable(celda.x, celda.y) || !IsCustomerNavigableCell(grid, celda.x, celda.y)) continue;
                if (GridPathfinding.FindPath(origen, celda, 1, 1, (x, y) => IsCustomerNavigableCell(grid, x, y)) == null) continue;
                ExitSeatedPose();
                bool llego = false;
                float limite = Time.time + 12f;
                yield return WalkToRoutineCore(celda, ok => llego = ok,
                    () => Time.time < limite && caja != null && Bill == BillStage.EnCaja);
                if (!llego || caja == null) yield break;
                try
                {
                    limite = Time.time + 4f;
                    while (caja != null && Time.time < limite && caja.TomarTurno(this) > 0)
                        yield return null;
                    if (caja != null && Time.time < limite) yield return new WaitForSeconds(0.8f);
                }
                finally
                {
                    if (caja != null) caja.DejarTurno(this);
                }
                yield break;
            }
        }

        private void ResetBill()
        {
            Bill = BillStage.None;
            BillWaited = 0f;
            billByPlayer = false;
            billByCard = null;
            if (raiseHandAnimation != null) raiseHandAnimation.ForceRestore();
            if (orderIconRenderer != null) orderIconRenderer.transform.localRotation = Quaternion.identity;
        }

        [Header("Visual Components")]
        public SpriteRenderer characterRenderer;
        public GameObject orderBubble;
        public SpriteRenderer orderIconRenderer;
        public GameObject patienceBar;
        public SpriteRenderer patienceBarFillRenderer;
        public Transform patienceBarFillTransform;
        public TextMesh customerNameText;
        public TextMesh recipeNameText;
        public CustomerPatienceCountdownUI patienceCountdownUI;

        [Header("Social Identity (Friends Integration)")]
        public CharacterSO characterAppearance;
        public Characters.CharacterAppearanceController appearanceController;
        private Animator animator;
        private Characters.CharacterExtendedAnimationPlayer extendedAnimationPlayer;
        private Characters.RaiseHandAnimation raiseHandAnimation;
        private CharacterDirection seatedDirection = CharacterDirection.Down;

        [Header("Party Membership")]
        public bool isPartyMember = false;
        public CustomerPartyController partyController;
        public bool isParty => isPartyMember || partyController != null;
        public string CustomerSessionId { get; private set; }

        private List<Vector2Int> currentPath;
        private int currentPathIndex = 0;
        private float moveSpeed = 2.5f;
        private bool patienceTimeoutHandled;
        private float kitchenCheckRemaining;
        private float kitchenDecayMultiplier = 1f;
        private float nextMissingOrderWarningTime;
        private bool orderEventPublished;
        private bool paymentCommitted;
        private bool idleDialogueConsidered;
        private float idleDialogueTimer;
        private const float IdleDialogueDelaySeconds = 8f;

        // La burbuja se dimensiona en proporción al ancho real del personaje, no con
        // una escala mundial fija: una nube enorme sobre un chibi de 1.20 u se veía
        // desproporcionada y empujaba el ícono fuera de sus límites.
        private const float OrderBubbleWidthFactor = 1.05f;
        private const float OrderBubbleMinWorldWidth = 0.55f;
        private const float OrderBubbleMaxWorldWidth = 1.0f;
        private const float OrderBubbleHeadPadding = 0.12f;
        private const float OrderIconBubbleRatio = 0.42f;
        private const float OrderNameWorldCharacterSize = 0.09f;
        private const float OrderRecipeWorldCharacterSize = 0.07f;
        private const float OrderCountdownWorldCharacterSize = 0.06f;

        private float playerFocusUntilTime = 0f;
        private bool isDialogueActive = false;
        /// <summary>Identifica la última frase mostrada: una anterior que termina tarde no cierra la nueva.</summary>
        private int dialogueTurn;
        private const int SpeechSortingStep = 6;
        private bool departureStarted;
        private Coroutine lifecycleRoutine;
        private Coroutine partySeatRoutine;
        private Coroutine waitEatPayRoutine;
        private bool seatedPoseActive = false;
        private float seatedVisualHeadOffset = -1f;
        private float seatedVisualWidth = -1f;
        private bool recipeNameVisibleInBubble = false;
        private Vector3 patienceFillBaseScale = Vector3.one;

        public bool IsDialogueActive => isDialogueActive;

        public bool HasActiveDialogue
        {
            get
            {
                if (isDialogueActive) return true;
                var coordinator = VillaDelChef.Narrative.V8.V8ConversationCoordinator.GetExistingInstance();
                if (coordinator != null && coordinator.IsOwnerBusy(this))
                {
                    return coordinator.BubbleUI != null && coordinator.BubbleUI.IsShowing;
                }
                return false;
            }
        }

        /// <summary>
        /// Indica si el usuario/jugador tiene el foco activo sobre este cliente
        /// (lo está atendiendo, viendo o interactuando con su diálogo).
        /// Cuando está activo, ningún ayudante NPC puede intervenir ni quitarle el cliente al usuario.
        /// </summary>
        public bool HasPlayerFocus => (Time.time < playerFocusUntilTime) || HasActiveDialogue;

        /// <summary>
        /// Indica si la última acción relevante (comanda/servicio) fue atendida por el ayudante NPC.
        /// Cuando es atendido por el ayudante, las acciones son 100% directas y no despliegan modales de chat en pantalla.
        /// </summary>
        public bool attendedByWorker { get; set; } = false;

        /// <summary>
        /// Indica si este comensal llegó a completar su comida en esta visita.
        /// Se usa para no otorgar afinidad de "comer juntos" cuando salió sin comer.
        /// </summary>
        public bool HadEatenMeal { get; set; }

        /// <summary>
        /// Muestra un texto en la burbuja de pensamiento del mundo sobre la cabeza del comensal sin abrir modal de pantalla.
        /// </summary>
        public void ShowInWorldSpeech(string text, float duration = 2.2f)
        {
            if (gameObject.activeInHierarchy && !string.IsNullOrWhiteSpace(text))
            {
                StartCoroutine(ShowNarrativeDialogue(text, duration));
            }
        }

        /// <summary>
        /// Registra que el jugador presionó o está interactuando activamente con este cliente.
        /// Desaloja de inmediato al ayudante NPC y le prohíbe intervenir.
        /// </summary>
        public void SetPlayerFocus(float duration = 20f)
        {
            float targetTime = Time.time + duration;
            if (playerFocusUntilTime >= targetTime) return;
            playerFocusUntilTime = targetTime;
            if (assignedTable != null)
            {
                assignedTable.SetPlayerFocus(duration);
            }
            VillaDelChef.Workers.WorkerController.NotifyPlayerAttending(this, assignedTable);
        }

        public void ClearPlayerFocus()
        {
            if (playerFocusUntilTime <= 0f) return;
            playerFocusUntilTime = 0f;
            if (assignedTable != null)
            {
                assignedTable.ClearPlayerFocus();
            }
        }

        public string InteractionPrompt => (currentState == CustomerState.WaitingForOrderTaking)
            ? "📝 Tomar Pedido (+Propina)"
            : (currentState == CustomerState.DecidingOrder)
                ? "💭 Viendo la carta..."
                : (currentState == CustomerState.Eating)
                    ? (BillRequested ? "Llevar la cuenta" : "😋 Comiendo rico...")
                    : ((orderedDish != null) ? $"Pedido: {orderedDish.recipeName}" : "Comensal");
        public bool CanInteract => currentState == CustomerState.WaitingForFood || 
                                   currentState == CustomerState.WaitingForOrderTaking ||
                                   currentState == CustomerState.DecidingOrder ||
                                   currentState == CustomerState.Eating;

        public void Interact()
        {
            // Directiva expresa del usuario: al presionar a un cliente, el usuario lo está viendo
            // y el ayudante NPC no debe intervenir.
            SetPlayerFocus(20f);

            if (currentState == CustomerState.DecidingOrder)
            {
                var decidingFloatingText = FloatingTextManager.Instance;
                if (decidingFloatingText != null)
                {
                    decidingFloatingText.Show("💭 Decidiendo qué pedir...", transform.position + Vector3.up * 1.5f, new Color(1f, 0.9f, 0.4f));
                }
                return;
            }

            if (currentState == CustomerState.WaitingForOrderTaking)
            {
                ConfirmOrderTaken(null);
                return;
            }

            if (currentState == CustomerState.Eating)
            {
                if (DeliverBill(true) || Bill == BillStage.Writing) return;
                OpenDirectConversationDialogue();
                return;
            }

            if (currentState != CustomerState.WaitingForFood) return;

            var actor = KitchenActor.DefaultActor;
            // 1. Si el chef o el ayudante lleva el plato en sus manos (sin tarea activa), entregarlo directamente
            if (actor != null && !actor.IsBusy && actor.CarriedDish != null && actor.CarriedDish.recipeData != null && orderedDish != null)
            {
                if (actor.CarriedDish.recipeData.recipeID == orderedDish.recipeID)
                {
                    DishInstance dish = actor.CarriedDish;
                    if (ReceiveDishFrom(dish, actor.GetComponent<Workers.WorkerController>()))
                    {
                        actor.ConsumeCarriedDish(dish);
                        GameEvents.TriggerDishDelivered(dish, assignedTable);
                        var servedFloatingText = FloatingTextManager.Instance;
                        if (servedFloatingText != null)
                        {
                            servedFloatingText.ShowSuccess($"¡Servido: {orderedDish.recipeName}!", transform.position + Vector3.up * 1.2f);
                        }
                        return;
                    }
                }
            }

            // 1b. El chef viene ocupado con este plato: queda anotado y lo sirve al terminar.
            if (actor != null && actor.IsBusy && actor.TryQueueServe(assignedTable)) return;

            // 2. Si el mostrador tiene el plato listo, despachar al personal para que lo sirva a la mesa
            if (assignedTable != null && DeliveryCounter.Instance != null && orderedDish != null)
            {
                var readyDish = DeliveryCounter.Instance.FindMatchingDish(orderedDish);
                if (readyDish != null && !readyDish.isReserved)
                {
                    if (actor != null && actor.RequestServeTable(assignedTable))
                    {
                        return;
                    }
                }
            }

            // 2b. El plato está listo en la cocina: con un solo toque se retira y se trae a la mesa.
            if (actor != null && actor.RequestCollectAndServe(assignedTable, orderedDish)) return;

            // 2c. Si el chef o el ayudante ya está sirviendo esta mesa, no mostrar aviso ni abrir conversación.
            if (IsBeingServedByStaff()) return;

            // 3. Recordatorio flotante si el plato aún no está cocinado e interacción directa de conversación
            OpenDirectConversationDialogue();
            var reminderFloatingText = FloatingTextManager.Instance;
            if (reminderFloatingText != null && Time.unscaledTime - lastOrderReminderTime >= 1.2f)
            {
                lastOrderReminderTime = Time.unscaledTime;
                string wantedDishName = orderedDish != null ? orderedDish.recipeName : string.Empty;
                // Encima del globo del pedido, para no tapar el dibujo del plato.
                bool bubbleShown = orderBubble != null && orderBubble.activeInHierarchy && orderIconRenderer != null;
                float reminderY = bubbleShown ? orderIconRenderer.bounds.max.y + 0.45f : transform.position.y + 1.5f;
                reminderFloatingText.Show($"💭 ¡Quiere: {wantedDishName}!", new Vector3(transform.position.x, reminderY, transform.position.z), new Color(1f, 0.9f, 0.4f));
            }
        }

        private float lastOrderReminderTime = -10f;

        /// <summary>True si el chef o un ayudante ya va en camino o tiene reservada la entrega de este cliente/mesa.</summary>
        public bool IsBeingServedByStaff()
        {
            if (assignedTable != null && assignedTable.pendingDinerOrders != null)
            {
                for (int i = 0; i < assignedTable.pendingDinerOrders.Count; i++)
                {
                    var order = assignedTable.pendingDinerOrders[i];
                    if (order != null && !order.isServed && order.isDeliveryReserved && order.customer == this)
                        return true;
                }
            }

            foreach (var actor in KitchenActor.ActiveActors)
            {
                if (actor == null || !actor.isActiveAndEnabled || actor.CarriedDish == null) continue;
                var dish = actor.CarriedDish;
                if (dish.targetCustomer != null
                    ? ReferenceEquals(dish.targetCustomer, this)
                    : (assignedTable != null && ReferenceEquals(dish.targetTable, assignedTable)))
                    return true;
            }

            var wm = WorkerManager.Instance;
            if (wm != null && wm.activeWorkers != null)
            {
                for (int i = 0; i < wm.activeWorkers.Count; i++)
                {
                    var w = wm.activeWorkers[i];
                    if (w == null || !w.isActiveAndEnabled || w.carryingDish == null) continue;
                    var dish = w.carryingDish;
                    if (dish.targetCustomer != null
                        ? ReferenceEquals(dish.targetCustomer, this)
                        : (assignedTable != null && ReferenceEquals(dish.targetTable, assignedTable)))
                        return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Inicia una conversación interactiva explícita (modal de chat en pantalla con botones Cerrar, Omitir, Siguiente)
        /// con este comensal, solicitada directamente por interacción expresa del jugador al hacer clic sobre el comensal.
        /// </summary>
        public bool OpenDirectConversationDialogue()
        {
            string charId = null;
            if (characterAppearance != null && !string.IsNullOrEmpty(characterAppearance.characterID))
            {
                charId = V8IdentityResolver.NormalizeId(characterAppearance.characterID);
            }
            else if (customerData != null && !string.IsNullOrEmpty(customerData.customerID))
            {
                charId = V8IdentityResolver.NormalizeId(customerData.customerID);
            }
            if (string.IsNullOrEmpty(charId))
            {
                charId = "camilo";
            }

            var coordinator = V8ConversationCoordinator.EnsureInstance();
            if (coordinator == null) return false;

            string soloKey = currentState switch
            {
                CustomerState.WaitingForFood => "solo_wait",
                CustomerState.Eating => "solo_served",
                CustomerState.WaitingForOrderTaking => "solo_arrival",
                _ => "solo_idle"
            };

            EnsureCustomerSessionId();
            var context = new V8DialogueContext
            {
                Topic = soloKey,
                EventKey = soloKey == "solo_wait" ? "waiting_60" : soloKey.Replace("solo_", ""),
                Location = "restaurant",
                PartySize = 1,
                RelationshipLevel = V8SocialMemory.GetFamiliarity(charId),
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                SpeakersAreNearAndVisible = true,
                IsGameplayBlocked = V8GameplayState.IsBlocked,
                EventSessionId = CustomerSessionId,
                PlayerCharacterId = V8IdentityResolver.PlayerCharacterId,
                HelperCharacterId = V8IdentityResolver.HelperCharacterId,
                DishName = orderedDish != null && !string.IsNullOrWhiteSpace(orderedDish.recipeName) ? orderedDish.recipeName : null
            };

            SetPlayerFocus(20f);
            return coordinator.TryRequestSolo(charId, soloKey, context, this, 100, out _, null, isExplicitPlayerInteraction: true);
        }

        private void Awake()
        {
            EnsureCustomerSessionId();
            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();
            Characters.CharacterContactShadow.Ensure(gameObject, characterRenderer);
            EnsureOrderBubbleVisual();
        }

        private float _lastPatienceBarRatio = -1f;
        private float _lastPatienceColorRatio = -1f;
        private int _lastPatienceCountdownSecond = -1;

        private void Update()
        {
            // Segundos reales; el juego pausado no genera escucha ni propinas.
            TrackMusicEnjoyment(Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f);
            if (orderBubble != null && orderBubble.activeSelf)
            {
                // Suave balanceo vertical (bobbing)
                float bob = Mathf.Sin(Time.time * 2.8f) * 0.04f;
                UpdateOrderBubbleBobbingOrLayout(bob);

                // Actualizar barra de paciencia
                if (currentState == CustomerState.WaitingForFood && maxPatience > 0f)
                {
                    float ratio = Mathf.Clamp01(currentPatience / maxPatience);
                    if (patienceBarFillTransform != null &&
                        Mathf.Abs(ratio - _lastPatienceBarRatio) > 0.001f)
                    {
                        _lastPatienceBarRatio = ratio;
                        patienceBarFillTransform.localScale = new Vector3(
                            patienceFillBaseScale.x * ratio,
                            patienceFillBaseScale.y,
                            1f);
                    }
                    if (patienceBarFillRenderer != null &&
                        (Mathf.Abs(ratio - _lastPatienceColorRatio) > 0.004f ||
                         (ratio <= 0f && _lastPatienceColorRatio > 0f) ||
                         (ratio >= 1f && _lastPatienceColorRatio < 1f)))
                    {
                        _lastPatienceColorRatio = ratio;
                        Color c = (ratio > 0.5f)
                            ? Color.Lerp(Color.yellow, new Color(0.2f, 0.85f, 0.35f), (ratio - 0.5f) * 2f)
                            : Color.Lerp(new Color(0.95f, 0.25f, 0.2f), Color.yellow, ratio * 2f);
                        patienceBarFillRenderer.color = c;
                    }
                    if (patienceCountdownUI != null)
                    {
                        int currentSec = Mathf.Max(0, Mathf.FloorToInt(currentPatience));
                        if (currentSec != _lastPatienceCountdownSecond)
                        {
                            _lastPatienceCountdownSecond = currentSec;
                            patienceCountdownUI.Refresh();
                        }
                    }
                }
                else
                {
                    _lastPatienceBarRatio = -1f;
                    _lastPatienceColorRatio = -1f;
                    _lastPatienceCountdownSecond = -1;
                }
            }
            else if (_lastPatienceCountdownSecond != -1)
            {
                _lastPatienceBarRatio = -1f;
                _lastPatienceColorRatio = -1f;
                _lastPatienceCountdownSecond = -1;
            }
        }

        // El jugador puede poner musica mientras llegan los clientes. Se cuenta
        // solo una escucha real de un genero compatible estando en una mesa.
        private string[] preferredMusicGenres = new string[0];
        private string lastMusicGenre;
        private string[] lastMusicPreferences;
        private bool lastGenreMatched;
        private float musicListeningSeconds;
        private readonly MusicVisitReactions musicReactions = new MusicVisitReactions();
        private int reactedPlayback = -1;
        private bool enjoyingMusic;
        public float MusicListeningSeconds => musicListeningSeconds;

        private void TrackMusicEnjoyment(float elapsedSeconds)
        {
            bool atTable = assignedTable != null && (currentState == CustomerState.WaitingForOrderTaking ||
                currentState == CustomerState.WaitingForFood || currentState == CustomerState.Eating);
            VillaDelChef.Phone.VillaMusicTrack track = null;
            int sequence = -1;
            enjoyingMusic = atTable && elapsedSeconds > 0f &&
                MusicTasteTipPolicy.TryGetEffectiveTrack(out track, out sequence) &&
                MatchesMusicPreferences(track.genre);
            musicListeningSeconds = MusicTasteTipPolicy.AccumulateListeningSeconds(
                musicListeningSeconds, elapsedSeconds, enjoyingMusic);
            if (!enjoyingMusic) return;
            if (reactedPlayback == sequence) return;
            reactedPlayback = sequence;
            ReactToMusicTrack(track.title, track.artist, track.genre);
        }

        private bool MatchesMusicPreferences(string genre)
        {
            // Setup y el pool reemplazan el arreglo completo al cambiar de visita.
            if (lastMusicPreferences != preferredMusicGenres || lastMusicGenre != genre)
            {
                lastGenreMatched = MusicTasteTipPolicy.IsGenreCompatible(genre, preferredMusicGenres);
                lastMusicGenre = genre;
                lastMusicPreferences = preferredMusicGenres;
            }
            return lastGenreMatched;
        }

        /// <summary>
        /// Reacción inmediata ante un cambio de canción desde el reproductor in-game (GDD Sección 19 y 20).
        /// Si la canción coincide con su preferencia musical, emite feedback visual una vez por reproducción.
        /// </summary>
        public void ReactToMusicTrack(string title, string artist, string genre)
        {
            if (!enjoyingMusic || !gameObject.activeInHierarchy || !MatchesMusicPreferences(genre)) return;
            if (!musicReactions.TryReact(title, artist, genre, preferredMusicGenres)) return;
            string fallback = $"♪ ¡Le encanta {genre}!";
            string characterId = characterAppearance != null ? characterAppearance.characterID : string.Empty;
            string reaction = PersonalityDatabase.GetLine(characterId, PersonalityDatabase.MusicaGusta, fallback);
            var musicFloatingText = UI.FloatingTextManager.Instance;
            if (musicFloatingText != null)
            {
                musicFloatingText.Show(reaction, transform.position + Vector3.up * 1.5f, new Color(0.95f, 0.45f, 0.95f));
            }
        }

        private bool TryApplyMusicAffinityOnArrival()
        {
            musicArrivalPatienceMultiplier = 1f;
            string characterId = characterAppearance != null ? characterAppearance.characterID : string.Empty;
            if (string.IsNullOrEmpty(characterId)) return false;
            if (!VillaDelChef.Characters.AfinidadMusical.TryGetReaccionLlegada(characterId, out float mult, out string comment))
                return false;

            musicArrivalPatienceMultiplier = Mathf.Clamp(mult, 1f, 1f + VillaDelChef.Characters.AfinidadMusical.BonusPacienciaMaximo);
            maxPatience = Mathf.Max(1f, maxPatience * musicArrivalPatienceMultiplier);
            currentPatience = Mathf.Max(0f, maxPatience);

            if (!string.IsNullOrEmpty(comment))
            {
                StartCoroutine(ShowNarrativeDialogue(comment, 2.5f));
                return true;
            }
            return false;
        }

        private static Sprite cachedOrderBubbleSprite;
        private static Sprite cachedOrderBubbleFallbackSprite;
        private static Sprite cachedPatienceBgSprite;
        private static Sprite cachedPatienceFillSprite;

        private static Sprite LoadUiSpriteCached(ref Sprite cache, string path)
        {
            if (cache == null)
                cache = Resources.Load<Sprite>(path);
            return cache;
        }

        public void EnsureOrderBubbleVisual()
        {
            if (orderBubble == null)
            {
                Transform existingBubble = transform.Find("OrderBubbleRoot");
                if (existingBubble != null)
                {
                    orderBubble = existingBubble.gameObject;
                }
            }

            if (orderBubble == null)
            {
                orderBubble = new GameObject("OrderBubbleRoot");
                orderBubble.transform.SetParent(transform, false);
            }

            // Directiva del propietario: burbujas, etiquetas y UI en mundo NUNCA
            // llevan collider. Se retiran también los que dejaron versiones anteriores.
            Collider2D bubbleCollider = orderBubble.GetComponent<Collider2D>();
            if (bubbleCollider != null)
            {
                if (Application.isPlaying) Destroy(bubbleCollider);
                else DestroyImmediate(bubbleCollider);
            }

            Transform bgTransform = orderBubble.transform.Find("BubbleBG");
            if (bgTransform == null)
            {
                GameObject bgGO = new GameObject("BubbleBG");
                bgGO.transform.SetParent(orderBubble.transform, false);
                bgTransform = bgGO.transform;
            }
            bgTransform.localPosition = Vector3.zero;
            SpriteRenderer bgSR = bgTransform.GetComponent<SpriteRenderer>();
            if (bgSR == null)
            {
                bgSR = bgTransform.gameObject.AddComponent<SpriteRenderer>();
            }
            if (bgSR.sprite == null)
            {
                Sprite bubbleSprite = LoadUiSpriteCached(ref cachedOrderBubbleSprite, "UI/HUD/bubble_thought_customer");
                if (bubbleSprite == null)
                {
                    bubbleSprite = LoadUiSpriteCached(ref cachedOrderBubbleFallbackSprite, "UI/Phone/ui_chat_bubble_in_9slice");
                }
                bgSR.sprite = bubbleSprite;
            }
            ConfigureBubbleRenderer(bgSR, 20);

            Transform iconTransform = orderBubble.transform.Find("OrderIcon");
            if (iconTransform == null)
            {
                GameObject iconGO = new GameObject("OrderIcon");
                iconGO.transform.SetParent(orderBubble.transform, false);
                iconTransform = iconGO.transform;
            }
            iconTransform.localPosition = new Vector3(0f, 2.10f, 0f);
            orderIconRenderer = iconTransform.GetComponent<SpriteRenderer>();
            if (orderIconRenderer == null)
            {
                orderIconRenderer = iconTransform.gameObject.AddComponent<SpriteRenderer>();
            }
            ConfigureBubbleRenderer(orderIconRenderer, 22);

            Transform patienceTransform = orderBubble.transform.Find("PatienceBarRoot");
            if (patienceTransform == null)
            {
                GameObject patienceGO = new GameObject("PatienceBarRoot");
                patienceGO.transform.SetParent(orderBubble.transform, false);
                patienceTransform = patienceGO.transform;
            }
            patienceTransform.localPosition = new Vector3(0f, 1.25f, 0f);
            patienceBar = patienceTransform.gameObject;
            patienceCountdownUI = patienceTransform.GetComponent<CustomerPatienceCountdownUI>();
            if (patienceCountdownUI == null)
            {
                patienceCountdownUI = patienceTransform.gameObject.AddComponent<CustomerPatienceCountdownUI>();
            }
            patienceCountdownUI.Bind(this);

            Transform patienceBgTransform = patienceTransform.Find("PBarBG");
            if (patienceBgTransform == null)
            {
                GameObject patienceBgGO = new GameObject("PBarBG");
                patienceBgGO.transform.SetParent(patienceTransform, false);
                patienceBgTransform = patienceBgGO.transform;
            }
            patienceBgTransform.localPosition = Vector3.zero;
            SpriteRenderer patienceBgRenderer = patienceBgTransform.GetComponent<SpriteRenderer>();
            if (patienceBgRenderer == null)
            {
                patienceBgRenderer = patienceBgTransform.gameObject.AddComponent<SpriteRenderer>();
            }
            if (patienceBgRenderer.sprite == null)
            {
                patienceBgRenderer.sprite = LoadUiSpriteCached(ref cachedPatienceBgSprite, "UI/HUD/bubble_patience_bg");
            }
            ConfigureBubbleRenderer(patienceBgRenderer, 21);

            Transform fillTransform = patienceTransform.Find("PBarFill");
            if (fillTransform == null)
            {
                GameObject fillGO = new GameObject("PBarFill");
                fillGO.transform.SetParent(patienceTransform, false);
                fillTransform = fillGO.transform;
            }
            fillTransform.localPosition = new Vector3(-0.625f, 0f, 0f);
            patienceBarFillRenderer = fillTransform.GetComponent<SpriteRenderer>();
            if (patienceBarFillRenderer == null)
            {
                patienceBarFillRenderer = fillTransform.gameObject.AddComponent<SpriteRenderer>();
            }
            if (patienceBarFillRenderer.sprite == null)
            {
                patienceBarFillRenderer.sprite = LoadUiSpriteCached(ref cachedPatienceFillSprite, "UI/HUD/bubble_patience_fill");
            }
            patienceBarFillRenderer.color = new Color(0.2f, 0.85f, 0.35f);
            patienceBarFillTransform = fillTransform;
            ConfigureBubbleRenderer(patienceBarFillRenderer, 23);

            customerNameText = EnsureBubbleText(
                "CustomerNameText",
                new Vector3(0f, 3.45f, 0f),
                0.075f,
                new Color(1f, 0.91f, 0.48f),
                25);
            recipeNameText = EnsureBubbleText(
                "RecipeNameText",
                new Vector3(0f, 2.80f, 0f),
                0.052f,
                new Color(0.22f, 0.12f, 0.08f),
                24);

            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<CircleCollider2D>();
                col.radius = 0.6f;
                col.offset = new Vector2(0f, 0.6f);
            }
            // El comensal es un actor, no un obstáculo: su collider sirve para
            // interacción (raycast) y jamás debe bloquear al jugador.
            col.isTrigger = true;

            // Los renderers acaban de volver a su orden base: hay que recalcularlos sobre el personaje.
            _lastBubbleSortingBase = int.MinValue;
            UpdateOrderBubbleText();
            UpdateOrderBubbleLayout(0f);
        }

        private GameObject _cachedBubbleOwner;
        private Transform _cachedBubbleBgTransform;
        private SpriteRenderer _cachedBubbleBgRenderer;
        private Transform _cachedOrderIconTransform;
        private Transform _cachedPatienceTransform;
        private Transform _cachedBarBgTransform;
        private SpriteRenderer _cachedBarBgRenderer;
        private readonly List<SpriteRenderer> _cachedBubbleRenderers = new List<SpriteRenderer>(8);
        private bool _hasBubbleLayoutCache;
        private Vector3 _cachedBubbleBaseLocalPos;
        private Vector3 _cachedBubbleBobLocalStep;
        private Sprite _lastBubbleLayoutSprite;
        private Sprite _lastBubbleLayoutIconSprite;
        private float _lastBubbleLayoutScaleX;
        private float _lastBubbleLayoutScaleY;
        private bool _lastBubbleLayoutSeated;
        private CustomerState _lastBubbleLayoutState;
        private bool _lastBubbleLayoutDialogue;
        private bool _lastBubbleLayoutPatienceBarActive;
        private bool _lastBubbleLayoutRecipeVisible;
        private string _lastBubbleLayoutRecipeText;
        private Vector3 _lastBubbleLayoutPos;
        private int _lastBubbleSortingBase = int.MinValue;
        private Vector3 _lastNeighborBubbleOffset;
        private float _nextNeighborBubbleCheckTime;
        private int _lastNeighborBubbleCustomerCount = -1;

        private static readonly List<CustomerController> _activeBubbleCustomers = new List<CustomerController>(16);
        private const float NeighborBubbleMinHorizSep = 0.85f;
        private const float NeighborBubbleMinVertSep = 0.85f;
        private const float NeighborBubbleVerticalStep = 0.65f;

        private void EnsureBubbleChildCache()
        {
            if (orderBubble == null) return;
            if (_cachedBubbleOwner == orderBubble && _cachedBubbleBgTransform != null) return;

            _cachedBubbleOwner = orderBubble;
            _cachedBubbleBgTransform = orderBubble.transform.Find("BubbleBG");
            _cachedBubbleBgRenderer = _cachedBubbleBgTransform != null ? _cachedBubbleBgTransform.GetComponent<SpriteRenderer>() : null;
            _cachedOrderIconTransform = orderBubble.transform.Find("OrderIcon");
            _cachedPatienceTransform = orderBubble.transform.Find("PatienceBarRoot");
            _cachedBarBgTransform = _cachedPatienceTransform != null ? _cachedPatienceTransform.Find("PBarBG") : null;
            _cachedBarBgRenderer = _cachedBarBgTransform != null ? _cachedBarBgTransform.GetComponent<SpriteRenderer>() : null;
            _cachedBubbleRenderers.Clear();
            orderBubble.GetComponentsInChildren(true, _cachedBubbleRenderers);
            _hasBubbleLayoutCache = false;
        }

        private string VisibleRecipeText =>
            recipeNameVisibleInBubble && recipeNameText != null ? recipeNameText.text : null;

        private void UpdateOrderBubbleBobbingOrLayout(float bobOffset)
        {
            if (orderBubble == null) return;
            EnsureBubbleChildCache();

            SpriteRenderer visualRenderer = ResolveCharacterRenderer();
            Sprite currentSprite = visualRenderer != null ? visualRenderer.sprite : null;
            Sprite currentIconSprite = orderIconRenderer != null ? orderIconRenderer.sprite : null;
            Vector3 lossy = transform.lossyScale;
            Vector3 pos = transform.position;

            bool patienceBarActive = patienceBar != null && patienceBar.activeSelf;
            string recipeText = VisibleRecipeText;
            bool shouldRefreshNeighbor = !_hasBubbleLayoutCache ||
                _lastBubbleLayoutSeated != seatedPoseActive ||
                _lastBubbleLayoutState != currentState ||
                _lastNeighborBubbleCustomerCount != _activeBubbleCustomers.Count ||
                Mathf.Abs(pos.x - _lastBubbleLayoutPos.x) > 0.02f ||
                Mathf.Abs(pos.y - _lastBubbleLayoutPos.y) > 0.02f ||
                Time.unscaledTime >= _nextNeighborBubbleCheckTime;
            Vector3 neighborOffset;
            if (shouldRefreshNeighbor)
            {
                neighborOffset = ComputeNeighborBubbleOffset();
                _lastNeighborBubbleCustomerCount = _activeBubbleCustomers.Count;
                _nextNeighborBubbleCheckTime = Time.unscaledTime + 0.15f;
            }
            else
            {
                neighborOffset = _lastNeighborBubbleOffset;
            }
            int bubbleBaseOrder = GetBubbleBaseSortingOrder();
            bool needsFullLayout = !_hasBubbleLayoutCache ||
                _lastBubbleLayoutSprite != currentSprite ||
                _lastBubbleLayoutIconSprite != currentIconSprite ||
                _lastBubbleLayoutSeated != seatedPoseActive ||
                _lastBubbleLayoutState != currentState ||
                _lastBubbleLayoutDialogue != isDialogueActive ||
                _lastBubbleLayoutPatienceBarActive != patienceBarActive ||
                _lastBubbleLayoutRecipeVisible != recipeNameVisibleInBubble ||
                !string.Equals(_lastBubbleLayoutRecipeText, recipeText) ||
                _lastBubbleSortingBase != bubbleBaseOrder ||
                (neighborOffset - _lastNeighborBubbleOffset).sqrMagnitude > 0.0001f ||
                Mathf.Abs(lossy.x - _lastBubbleLayoutScaleX) > 0.001f ||
                Mathf.Abs(lossy.y - _lastBubbleLayoutScaleY) > 0.001f ||
                Mathf.Abs(pos.x - _lastBubbleLayoutPos.x) > 0.001f ||
                Mathf.Abs(pos.y - _lastBubbleLayoutPos.y) > 0.001f;

            if (needsFullLayout)
            {
                UpdateOrderBubbleLayout(bobOffset);
                return;
            }

            orderBubble.transform.localPosition = _cachedBubbleBaseLocalPos + _cachedBubbleBobLocalStep * bobOffset;
        }

        private void NormalizeIconScale(SpriteRenderer iconRenderer, Sprite iconSprite)
        {
            if (iconRenderer == null || iconSprite == null || orderBubble == null) return;
            EnsureBubbleChildCache();

            SpriteRenderer bgRenderer = _cachedBubbleBgRenderer;
            float bubbleLocalWidth = (bgRenderer != null && bgRenderer.sprite != null)
                ? bgRenderer.sprite.bounds.size.x
                : 2f;
            float bubbleLocalHeight = (bgRenderer != null && bgRenderer.sprite != null)
                ? bgRenderer.sprite.bounds.size.y
                : 2f;

            Vector3 bubbleLossy = orderBubble.transform.lossyScale;
            float bubbleWorldWidth = bubbleLocalWidth * Mathf.Abs(bubbleLossy.x);
            float bubbleWorldHeight = bubbleLocalHeight * Mathf.Abs(bubbleLossy.y);
            float iconWorldSize = Mathf.Min(bubbleWorldWidth, bubbleWorldHeight) * OrderIconBubbleRatio;

            float maxDim = Mathf.Max(iconSprite.bounds.size.x, iconSprite.bounds.size.y);
            float parentScale = Mathf.Max(Mathf.Abs(bubbleLossy.x), Mathf.Abs(bubbleLossy.y));
            float factor = (maxDim > 0.001f && parentScale > 0.001f)
                ? iconWorldSize / (maxDim * parentScale)
                : 1f;
            iconRenderer.transform.localScale = new Vector3(factor, factor, 1f);
        }

        public void RefreshOrderBubblePresentation()
        {
            EnsureOrderBubbleVisual();
            UpdateOrderBubbleLayout(0f);

            if (orderIconRenderer != null)
            {
                Sprite dishSprite = GetOrderDisplaySprite();
                orderIconRenderer.sprite = dishSprite;
                orderIconRenderer.enabled = dishSprite != null;
                if (dishSprite != null)
                {
                    NormalizeIconScale(orderIconRenderer, dishSprite);
                }
            }

            UpdateOrderBubbleText();
        }

        private void UpdateOrderBubbleLayout(float bobOffset)
        {
            if (orderBubble == null) return;
            EnsureBubbleChildCache();

            float parentScaleX = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float parentScaleY = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.y));

            SpriteRenderer visualRenderer = ResolveCharacterRenderer();
            float characterWidth = 0.7f;
            if (seatedPoseActive && seatedVisualWidth > 0f)
            {
                characterWidth = seatedVisualWidth;
            }
            else if (visualRenderer != null && visualRenderer.enabled && visualRenderer.sprite != null)
            {
                Bounds characterBounds = visualRenderer.bounds;
                if (characterBounds.size.x > 0.05f) characterWidth = characterBounds.size.x;
            }

            SpriteRenderer bgRenderer = _cachedBubbleBgRenderer;
            Vector2 bubbleLocalSize = (bgRenderer != null && bgRenderer.sprite != null)
                ? (Vector2)bgRenderer.sprite.bounds.size
                : new Vector2(2f, 2f);
            Vector3 bubbleLocalCenter = (bgRenderer != null && bgRenderer.sprite != null)
                ? bgRenderer.sprite.bounds.center
                : Vector3.zero;

            // Nube proporcional al ancho del personaje (no una nube gigante fija).
            float targetWorldWidth = Mathf.Clamp(
                characterWidth * OrderBubbleWidthFactor,
                OrderBubbleMinWorldWidth,
                OrderBubbleMaxWorldWidth);
            float bubbleScale = bubbleLocalSize.x > 0.001f ? targetWorldWidth / bubbleLocalSize.x : 1f;

            orderBubble.transform.localScale = new Vector3(
                bubbleScale / parentScaleX,
                bubbleScale / parentScaleY,
                1f);
            orderBubble.transform.rotation = Quaternion.identity;

            LayoutOrderIcon(bubbleLocalSize, bubbleLocalCenter);
            LayoutPatienceBar(bubbleLocalSize, bubbleLocalCenter);
            LayoutBubbleTexts(bubbleLocalSize, bubbleLocalCenter);

            Vector3 baseWorldAnchor = transform.position + Vector3.up * (Characters.CharacterAppearanceController.TargetWorldHeight + OrderBubbleHeadPadding);
            if (seatedPoseActive && seatedVisualHeadOffset > 0f)
            {
                // Ancla con la silueta normal cacheada: la celda Extended es 8x8 u
                // y su tope superior dejaría la burbuja flotando muy arriba.
                baseWorldAnchor.x = transform.position.x;
                baseWorldAnchor.y = transform.position.y + seatedVisualHeadOffset
                    + OrderBubbleHeadPadding + GetBubbleBottomOffset();
            }
            else if (visualRenderer != null && visualRenderer.enabled && visualRenderer.sprite != null)
            {
                baseWorldAnchor.x = visualRenderer.bounds.center.x;
                baseWorldAnchor.y = visualRenderer.bounds.max.y + OrderBubbleHeadPadding + GetBubbleBottomOffset();
            }
            Vector3 neighborOffset = ComputeNeighborBubbleOffset();
            baseWorldAnchor += neighborOffset;
            baseWorldAnchor.z = transform.position.z;

            UpdateOrderBubbleSortingOrder();

            _cachedBubbleBaseLocalPos = transform.InverseTransformPoint(baseWorldAnchor);
            _cachedBubbleBobLocalStep = transform.InverseTransformVector(Vector3.up);
            _lastBubbleLayoutSprite = visualRenderer != null ? visualRenderer.sprite : null;
            _lastBubbleLayoutIconSprite = orderIconRenderer != null ? orderIconRenderer.sprite : null;
            _lastBubbleLayoutScaleX = transform.lossyScale.x;
            _lastBubbleLayoutScaleY = transform.lossyScale.y;
            _lastBubbleLayoutSeated = seatedPoseActive;
            _lastBubbleLayoutState = currentState;
            _lastBubbleLayoutDialogue = isDialogueActive;
            _lastBubbleLayoutPatienceBarActive = patienceBar != null && patienceBar.activeSelf;
            _lastBubbleLayoutRecipeVisible = recipeNameVisibleInBubble;
            _lastBubbleLayoutRecipeText = VisibleRecipeText;
            _lastBubbleLayoutPos = transform.position;
            _lastNeighborBubbleOffset = neighborOffset;
            _lastNeighborBubbleCustomerCount = _activeBubbleCustomers.Count;
            _nextNeighborBubbleCheckTime = Time.unscaledTime + 0.15f;
            _hasBubbleLayoutCache = true;

            orderBubble.transform.localPosition = _cachedBubbleBaseLocalPos + _cachedBubbleBobLocalStep * bobOffset;
        }

        /// <summary>
        /// Coloca el ícono del plato centrado dentro de la nube (nunca flotando fuera).
        /// </summary>
        private void LayoutOrderIcon(Vector2 bubbleLocalSize, Vector3 bubbleLocalCenter)
        {
            if (orderBubble == null) return;
            EnsureBubbleChildCache();
            Transform iconTransform = _cachedOrderIconTransform;
            if (iconTransform == null) return;

            iconTransform.localPosition = new Vector3(
                bubbleLocalCenter.x,
                bubbleLocalCenter.y + bubbleLocalSize.y * 0.08f,
                0f);

            if (orderIconRenderer != null && orderIconRenderer.sprite != null)
            {
                NormalizeIconScale(orderIconRenderer, orderIconRenderer.sprite);
            }
        }

        /// <summary>
        /// Pega la barra de paciencia al borde inferior de la nube sin taparla y
        /// mantiene legible el contador mm:ss que cuelga de ella.
        /// </summary>
        private void LayoutPatienceBar(Vector2 bubbleLocalSize, Vector3 bubbleLocalCenter)
        {
            if (orderBubble == null) return;
            EnsureBubbleChildCache();
            Transform patienceTransform = _cachedPatienceTransform;
            if (patienceTransform == null) return;

            SpriteRenderer barBgRenderer = _cachedBarBgRenderer;
            float barHalfHeight = (barBgRenderer != null && barBgRenderer.sprite != null)
                ? barBgRenderer.sprite.bounds.size.y * 0.5f
                : 0.15f;

            patienceTransform.localPosition = new Vector3(
                bubbleLocalCenter.x,
                bubbleLocalCenter.y - bubbleLocalSize.y * 0.5f - barHalfHeight - 0.02f,
                0f);

            if (patienceBarFillTransform != null && patienceBarFillRenderer != null && patienceBarFillRenderer.sprite != null)
            {
                float barWidth = (barBgRenderer != null && barBgRenderer.sprite != null)
                    ? barBgRenderer.sprite.bounds.size.x
                    : 1f;
                float fillWidth = patienceBarFillRenderer.sprite.bounds.size.x;
                patienceFillBaseScale = new Vector3(
                    fillWidth > 0.0001f ? barWidth / fillWidth : 1f,
                    1f,
                    1f);
                float bgLeft = (barBgRenderer != null && barBgRenderer.sprite != null)
                    ? barBgRenderer.sprite.bounds.min.x
                    : -barWidth * 0.5f;
                float fillLeft = patienceBarFillRenderer.sprite.bounds.min.x * patienceFillBaseScale.x;
                patienceBarFillTransform.localPosition = new Vector3(bgLeft - fillLeft, 0f, 0f);
            }

            if (patienceCountdownUI != null && patienceCountdownUI.CountdownText != null)
            {
                TextMesh countdown = patienceCountdownUI.CountdownText;
                float bubbleLossy = Mathf.Max(0.0001f, Mathf.Abs(orderBubble.transform.lossyScale.y));
                float inverse = 1f / bubbleLossy;
                countdown.transform.localScale = new Vector3(inverse, inverse, 1f);
                countdown.characterSize = OrderCountdownWorldCharacterSize;
                countdown.transform.localPosition = new Vector3(0f, -(barHalfHeight + 0.08f * inverse), 0f);
            }
        }

        /// <summary>
        /// Mantiene el nombre del cliente legible en el mundo y el texto secundario
        /// dentro de la nube solo cuando no hay ícono de plato.
        /// </summary>
        private void LayoutBubbleTexts(Vector2 bubbleLocalSize, Vector3 bubbleLocalCenter)
        {
            if (orderBubble == null) return;
            float bubbleLossy = Mathf.Max(0.0001f, Mathf.Abs(orderBubble.transform.lossyScale.y));
            float inverse = 1f / bubbleLossy;

            if (customerNameText != null)
            {
                Transform nameTransform = customerNameText.transform;
                nameTransform.localScale = new Vector3(inverse, inverse, 1f);
                customerNameText.characterSize = OrderNameWorldCharacterSize;
                float nameWorldY = (bubbleLocalCenter.y + bubbleLocalSize.y * 0.5f) * bubbleLossy
                    + 0.08f + OrderNameWorldCharacterSize * 0.5f;
                nameTransform.localPosition = new Vector3(0f, nameWorldY * inverse, 0f);
            }

            if (recipeNameText != null)
            {
                bool shouldShow = recipeNameVisibleInBubble && !isDialogueActive;
                recipeNameText.gameObject.SetActive(shouldShow);
                if (shouldShow)
                {
                    Transform recipeTransform = recipeNameText.transform;
                    recipeTransform.localScale = new Vector3(inverse, inverse, 1f);
                    recipeNameText.characterSize = OrderRecipeWorldCharacterSize;
                    // Centro del cuerpo de la nube: abajo quedan los globitos de la cola.
                    recipeTransform.localPosition = new Vector3(
                        bubbleLocalCenter.x,
                        bubbleLocalCenter.y + bubbleLocalSize.y * 0.12f,
                        0f);
                    var recipeRenderer = recipeNameText.GetComponent<MeshRenderer>();
                    float room = bubbleLocalSize.x * bubbleLossy * 0.78f;
                    float width = recipeRenderer != null ? recipeRenderer.bounds.size.x : 0f;
                    if (width > room && room > 0f) recipeNameText.characterSize *= room / width;
                }
            }
        }

        private float GetBubbleBottomOffset()
        {
            EnsureBubbleChildCache();
            float bottomOffset = 0f;
            for (int i = 0; i < _cachedBubbleRenderers.Count; i++)
            {
                SpriteRenderer renderer = _cachedBubbleRenderers[i];
                if (renderer == null || renderer.sprite == null) continue;
                if (!renderer.enabled || !renderer.gameObject.activeInHierarchy) continue;
                bottomOffset = Mathf.Max(bottomOffset, orderBubble.transform.position.y - renderer.bounds.min.y);
            }
            return bottomOffset;
        }

        private bool _characterRendererLookupExhausted;
        private readonly List<SpriteRenderer> _cachedCharacterRenderers = new List<SpriteRenderer>(8);

        private void OnTransformChildrenChanged()
        {
            _characterRendererLookupExhausted = false;
        }

        private SpriteRenderer ResolveCharacterRenderer()
        {
            if (characterRenderer != null &&
                (orderBubble == null || !characterRenderer.transform.IsChildOf(orderBubble.transform)))
            {
                _characterRendererLookupExhausted = false;
                return characterRenderer;
            }

            if (_characterRendererLookupExhausted)
            {
                return null;
            }

            SpriteRenderer rootRenderer = GetComponent<SpriteRenderer>();
            if (rootRenderer != null)
            {
                characterRenderer = rootRenderer;
                return characterRenderer;
            }

            _cachedCharacterRenderers.Clear();
            GetComponentsInChildren(true, _cachedCharacterRenderers);
            for (int i = 0; i < _cachedCharacterRenderers.Count; i++)
            {
                SpriteRenderer candidate = _cachedCharacterRenderers[i];
                if (candidate != null &&
                    (orderBubble == null || !candidate.transform.IsChildOf(orderBubble.transform)))
                {
                    characterRenderer = candidate;
                    return characterRenderer;
                }
            }

            characterRenderer = null;
            _characterRendererLookupExhausted = true;
            return null;
        }

        private Sprite GetOrderDisplaySprite()
        {
            if (Bill != BillStage.None)
                return Resources.Load<Sprite>(billByCard == true ? "UI/Receipts/boleta_digital" : "UI/Receipts/boleta_manual");
            if (orderedDish == null) return null;
            return orderedDish.finishedDishSprite != null ? orderedDish.finishedDishSprite : orderedDish.icon;
        }

        private void UpdateOrderBubbleText()
        {
            if (customerNameText != null)
            {
                customerNameText.text = Bill == BillStage.Waiting ? "¿Me trae la cuenta?"
                    : Bill == BillStage.Writing ? "Escribiendo la boleta" : GetCustomerDisplayName();
            }
            if (recipeNameText != null)
            {
                recipeNameText.text = Bill == BillStage.Waiting ? "La cuenta"
                    : Bill == BillStage.Writing ? "Boleta"
                    : (currentState == CustomerState.WaitingForOrderTaking)
                    ? "¡Tomar\npedido!"
                    : currentState == CustomerState.DecidingOrder ? "¿Qué\npido?"
                    : (orderedDish != null ? orderedDish.recipeName : string.Empty);
            }
            UpdateBubbleContentVisibility();
        }

        /// <summary>
        /// El texto secundario solo se muestra dentro de la nube cuando no hay
        /// ícono de plato: evita la nube vacía y el texto ilegible superpuesto.
        /// </summary>
        private void UpdateBubbleContentVisibility()
        {
            bool hasIcon = orderIconRenderer != null && orderIconRenderer.enabled && orderIconRenderer.sprite != null;
            recipeNameVisibleInBubble = !hasIcon
                && recipeNameText != null
                && !string.IsNullOrEmpty(recipeNameText.text);
            if (recipeNameText != null)
            {
                recipeNameText.gameObject.SetActive(recipeNameVisibleInBubble && !isDialogueActive);
            }
        }

        private string GetCustomerDisplayName()
        {
            if (characterAppearance != null && !string.IsNullOrWhiteSpace(characterAppearance.displayName))
            {
                return characterAppearance.displayName;
            }
            if (customerData != null && !string.IsNullOrWhiteSpace(customerData.customerTitle))
            {
                return customerData.customerTitle;
            }
            return gameObject.name.StartsWith("Customer_")
                ? gameObject.name.Substring("Customer_".Length)
                : "Comensal";
        }

        private TextMesh EnsureBubbleText(string childName, Vector3 localPosition, float characterSize, Color color, int sortingOrder)
        {
            Transform textTransform = orderBubble.transform.Find(childName);
            if (textTransform == null)
            {
                GameObject textGO = new GameObject(childName);
                textGO.transform.SetParent(orderBubble.transform, false);
                textTransform = textGO.transform;
            }

            textTransform.localPosition = localPosition;
            TextMesh textMesh = textTransform.GetComponent<TextMesh>();
            if (textMesh == null)
            {
                textMesh = textTransform.gameObject.AddComponent<TextMesh>();
            }
            textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            textMesh.fontSize = 32;
            textMesh.characterSize = characterSize;
            textMesh.fontStyle = FontStyle.Bold;
            textMesh.alignment = TextAlignment.Center;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.color = color;
            textMesh.richText = false;

            MeshRenderer meshRenderer = textTransform.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                ConfigureBubbleRenderer(meshRenderer, sortingOrder);
            }
            return textMesh;
        }

        private int GetBubbleBaseSortingOrder()
        {
            SpriteRenderer visualRenderer = ResolveCharacterRenderer();
            int charOrder = visualRenderer != null ? visualRenderer.sortingOrder : 0;
            // Siempre por encima de muebles y personaje, pero por debajo de la interfaz (Canvases >= 190).
            return Mathf.Clamp(Mathf.Max(20, charOrder + 10), 20, 170);
        }

        private void UpdateOrderBubbleSortingOrder()
        {
            if (orderBubble == null) return;
            int baseOrder = GetBubbleBaseSortingOrder();
            if (_lastBubbleSortingBase == baseOrder) return;
            _lastBubbleSortingBase = baseOrder;

            EnsureBubbleChildCache();
            if (_cachedBubbleBgRenderer != null) ConfigureBubbleRenderer(_cachedBubbleBgRenderer, baseOrder);
            if (_cachedBarBgRenderer != null) ConfigureBubbleRenderer(_cachedBarBgRenderer, baseOrder + 1);
            if (orderIconRenderer != null) ConfigureBubbleRenderer(orderIconRenderer, baseOrder + 2);
            if (patienceBarFillRenderer != null) ConfigureBubbleRenderer(patienceBarFillRenderer, baseOrder + 3);
            if (recipeNameText != null) ConfigureBubbleRenderer(recipeNameText.GetComponent<MeshRenderer>(), baseOrder + 4);
            if (customerNameText != null) ConfigureBubbleRenderer(customerNameText.GetComponent<MeshRenderer>(), baseOrder + 5);
            if (patienceCountdownUI != null) patienceCountdownUI.SyncSorting();
            Transform narrative = orderBubble.transform.Find(CustomerSpeechPanel.ObjectName);
            CustomerSpeechPanel speech = narrative != null ? narrative.GetComponent<CustomerSpeechPanel>() : null;
            if (speech != null)
            {
                SpriteRenderer body = ResolveCharacterRenderer();
                speech.Sort(body != null ? body.sortingLayerID : 0, baseOrder + SpeechSortingStep);
            }
        }

        private Vector3 ComputeNeighborBubbleOffset()
        {
            if (orderBubble == null || !orderBubble.activeInHierarchy) return Vector3.zero;
            if (!_activeBubbleCustomers.Contains(this)) _activeBubbleCustomers.Add(this);

            int stackIndex = 0;
            Vector3 myPos = transform.position;
            int myIdx = _activeBubbleCustomers.IndexOf(this);
            for (int i = _activeBubbleCustomers.Count - 1; i >= 0; i--)
            {
                CustomerController other = _activeBubbleCustomers[i];
                if (other == null)
                {
                    _activeBubbleCustomers.RemoveAt(i);
                    continue;
                }
                if (other == this || !other.isActiveAndEnabled || other.orderBubble == null || !other.orderBubble.activeInHierarchy)
                    continue;

                Vector3 otherPos = other.transform.position;
                if (Mathf.Abs(myPos.x - otherPos.x) < NeighborBubbleMinHorizSep &&
                    Mathf.Abs(myPos.y - otherPos.y) < NeighborBubbleMinVertSep)
                {
                    // Determinístico: el cliente más al norte (o con registro anterior a igual Y) sube su burbuja.
                    bool otherHasPriority = otherPos.y < myPos.y - 0.05f ||
                        (Mathf.Abs(otherPos.y - myPos.y) <= 0.05f && i < myIdx);
                    if (otherHasPriority) stackIndex++;
                }
            }
            return stackIndex > 0 ? new Vector3(0f, stackIndex * NeighborBubbleVerticalStep, 0f) : Vector3.zero;
        }

        private void ConfigureBubbleRenderer(Renderer renderer, int sortingOrder)
        {
            if (renderer == null) return;
            SpriteRenderer visualRenderer = ResolveCharacterRenderer();
            if (visualRenderer != null)
            {
                renderer.sortingLayerID = visualRenderer.sortingLayerID;
            }
            renderer.sortingOrder = sortingOrder;
        }

        private void ResetDialogueForPool()
        {
            isDialogueActive = false;
            playerFocusUntilTime = 0f;
            if (orderBubble == null) return;
            var narrative = orderBubble.transform.Find(CustomerSpeechPanel.ObjectName);
            if (narrative != null) narrative.gameObject.SetActive(false);
            SetThoughtCloudVisible(true);
            if (customerNameText != null) customerNameText.gameObject.SetActive(true);
            if (recipeNameText != null) recipeNameText.gameObject.SetActive(recipeNameVisibleInBubble);
        }

        public void OnSpawnFromPool()
        {
            StopAllCoroutines();
            lifecycleRoutine = null;
            partySeatRoutine = null;
            waitEatPayRoutine = null;
            ResetBill();
            ResetDialogueForPool();
            // Cachés de presentación: un cliente reutilizado no debe conservar
            // relleno, color, segundo ni profundidad del servicio anterior.
            _lastPatienceBarRatio = -1f;
            _lastPatienceColorRatio = -1f;
            _lastPatienceCountdownSecond = -1;
            _cachedDepthSortingOrder = int.MinValue;
            CustomerOrderDialoguePresenter.Shared.EndOrder(CustomerSessionId);
            CustomerSessionId = System.Guid.NewGuid().ToString("N");
            departureStarted = false;
            currentState = CustomerState.Entering;
            assignedTable = null;
            assignedChair = null;
            standUpPosition = null;
            orderedDish = null;
            personalDish = null;
            currentPath = null;
            currentPatience = Mathf.Max(0f, maxPatience);
            patienceTimeoutHandled = false;
            orderEventPublished = false;
            paymentCommitted = false;
            orderTaken = false;
            manualOrderBonus = false;
            nextMissingOrderWarningTime = 0f;
            HadEatenMeal = false;
            musicListeningSeconds = 0f;
            musicReactions.Clear();
            reactedPlayback = -1;
            enjoyingMusic = false;
            preferredMusicGenres = new string[0];
            attendedByWorker = false;
            // F23: Limpiar estado de grupo al salir del pool
            isPartyMember = false;
            partyController = null;
            if (!RuntimeLifecycle.IsQuitting) transform.SetParent(null);

            ExitSeatedPose();
            EnsureOrderBubbleVisual();
            if (characterRenderer != null) characterRenderer.color = Color.white;
            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            if (orderIconRenderer != null)
            {
                orderIconRenderer.sprite = null;
                orderIconRenderer.enabled = false;
            }
            UpdateOrderBubbleText();
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("IsThinking", false);
            }
            CalibrateScale();
        }

        private string GetCharacterAppearanceId()
        {
            if (characterAppearance == null) return null;
            return !string.IsNullOrWhiteSpace(characterAppearance.characterID)
                ? characterAppearance.characterID.Trim()
                : characterAppearance.name;
        }

        public void OnReturnToPool()
        {
            string releasedCharacterId = GetCharacterAppearanceId();
            StopAllCoroutines();
            lifecycleRoutine = null;
            partySeatRoutine = null;
            waitEatPayRoutine = null;
            ResetBill();
            ResetDialogueForPool();
            ExitSeatedPose();
            CustomerOrderDialoguePresenter.Shared.EndOrder(CustomerSessionId);
            // El coordinador V8 no debe conservar el turno de conversación de esta visita:
            // la instancia vuelve al pool y se reutiliza, heredando burbuja y bloqueo.
            V8ConversationCoordinator v8Coordinator = V8ConversationCoordinator.GetExistingInstance();
            if (v8Coordinator != null) v8Coordinator.CancelForOwner(this);
            if (partyController != null)
            {
                if (assignedTable != null && assignedTable.currentParty == partyController)
                    assignedTable.RemoveDinerOrder(this);
                partyController.ReturnMemberToPool(this);
            }
            else if (!isPartyMember && assignedTable != null)
            {
                assignedTable.CancelCustomerReservation(this);
            }
            else if (isPartyMember && assignedTable != null)
            {
                // Miembro de grupo huérfano (sin controlador): no dejar su pedido colgado en la mesa.
                assignedTable.RemoveDinerOrder(this);
            }
            ReleaseTableReference();
            orderedDish = null;
            if (personalDish != null)
            {
                Destroy(personalDish.gameObject);
            }
            personalDish = null;
            currentPath = null;
            currentPatience = Mathf.Max(0f, maxPatience);
            patienceTimeoutHandled = false;
            orderEventPublished = false;
            paymentCommitted = false;
            orderTaken = false;
            manualOrderBonus = false;
            nextMissingOrderWarningTime = 0f;
            HadEatenMeal = false;
            musicListeningSeconds = 0f;
            musicReactions.Clear();
            reactedPlayback = -1;
            enjoyingMusic = false;
            preferredMusicGenres = new string[0];
            currentEpisodeOrderId = null;
            currentEpisodeStoryId = null;

            // F23: Resetear pertenencia grupal y desvincular del transform de grupo
            isPartyMember = false;
            partyController = null;
            if (!RuntimeLifecycle.IsQuitting) transform.SetParent(null);

            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            if (orderIconRenderer != null)
            {
                orderIconRenderer.sprite = null;
                orderIconRenderer.enabled = false;
            }
            UpdateOrderBubbleText();
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("IsThinking", false);
                animator.SetBool("IsCooking", false);
                animator.SetBool("IsCarrying", false);
                animator.ResetTrigger("Pickup");
                animator.ResetTrigger("Serve");
                animator.ResetTrigger("Celebrate");
            }
            if (appearanceController != null)
            {
                appearanceController.ResetAppearance();
            }
            if (characterRenderer != null)
            {
                characterRenderer.sprite = null;
            }
            characterAppearance = null;
            transform.localScale = Vector3.one;

            if (!RuntimeLifecycle.IsQuitting && Managers.CustomerManager.Instance != null)
            {
                Managers.CustomerManager.Instance.NotifyCustomerRemoved(this, releasedCharacterId);
            }
        }

        private void OnDestroy()
        {
            if (RuntimeLifecycle.IsQuitting) return;
            string releasedCharacterId = GetCharacterAppearanceId();
            characterAppearance = null;
            if (Managers.CustomerManager.Instance != null)
            {
                Managers.CustomerManager.Instance.NotifyCustomerRemoved(this, releasedCharacterId);
            }
        }

        public void ReleaseTableReference()
        {
            if (assignedChair != null)
            {
                assignedChair.SetOccupied(false);
                assignedChair = null;
            }
            if (assignedTable != null)
            {
                if (assignedTable.currentCustomer == this)
                {
                    assignedTable.currentCustomer = null;
                }
                assignedTable = null;
            }
        }

        private void StopTrackedRoutines()
        {
            if (lifecycleRoutine != null) { StopCoroutine(lifecycleRoutine); lifecycleRoutine = null; }
            if (partySeatRoutine != null) { StopCoroutine(partySeatRoutine); partySeatRoutine = null; }
            if (waitEatPayRoutine != null) { StopCoroutine(waitEatPayRoutine); waitEatPayRoutine = null; }
        }

        public void Setup(CustomerSO behaviorData, CharacterSO friendAppearance, Vector2Int spawnGrid, Vector2Int exitGrid, bool asParty = false, bool resuming = false)
        {
            StopTrackedRoutines();
            EnsureCustomerSessionId();
            customerData = behaviorData;
            characterAppearance = friendAppearance;
            preferredMusicGenres = MusicTasteTipPolicy.ResolveGenres(friendAppearance, behaviorData);
            musicListeningSeconds = 0f;
            musicReactions.Clear();
            reactedPlayback = -1;
            enjoyingMusic = false;
            exitGridPos = exitGrid;
            isPartyMember = asParty;

            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();

            // Configuración visual: Si existe Friend real, usar vestuario Normal (rnormal + movimientos_rnormal)
            if (characterAppearance != null)
            {
                if (appearanceController == null)
                {
                    appearanceController = GetComponent<Characters.CharacterAppearanceController>();
                    if (appearanceController == null)
                    {
                        appearanceController = gameObject.AddComponent<Characters.CharacterAppearanceController>();
                    }
                }
                appearanceController.ApplyCharacter(characterAppearance, ScriptableObjects.CharacterOutfit.Normal, allowCrossOutfitFallback: false);
                if (animator == null) animator = GetComponent<Animator>();
                extendedAnimationPlayer = GetComponent<Characters.CharacterExtendedAnimationPlayer>();
                if (extendedAnimationPlayer == null)
                {
                    extendedAnimationPlayer = gameObject.AddComponent<Characters.CharacterExtendedAnimationPlayer>();
                }
                extendedAnimationPlayer.Bind(characterAppearance.characterID, characterRenderer, animator);
                raiseHandAnimation = GetComponent<Characters.RaiseHandAnimation>();
                if (raiseHandAnimation == null) raiseHandAnimation = gameObject.AddComponent<Characters.RaiseHandAnimation>();
                raiseHandAnimation.Bind(characterAppearance.characterID, characterRenderer, animator);
            }
            else
            {
                // Fallback técnico procedural legacy
                if (animator != null) animator.enabled = false;
                if (customerData != null && customerData.characterSprite != null && characterRenderer != null)
                {
                    characterRenderer.sprite = customerData.characterSprite;
                }
            }

            // Calibrar escala universal canónica (1.20 unidades de mundo)
            CalibrateScale();
            RefreshOrderBubblePresentation();

            // INTEGRACIÓN REGULAR CUSTOMER SERVICE: Cargar variantes de diálogo para clientes habituales reconocidos
            if (RegularCustomerService.Instance != null && characterAppearance != null)
            {
                var profile = RegularCustomerService.Instance.GetOrCreateProfile(this);
                if (RegularCustomerService.Instance.ShouldRecognizeProfile(profile))
                {
                    // Pre-cargar una variante de introducción para uso inmediato
                    // La variante real se obtendrá cuando se muestre el diálogo
                    Debug.Log($"[CustomerController] Cliente habitual reconocido: {characterAppearance.characterID} (visitas: {profile.visitCount})");
                }
            }

            moveSpeed = customerData != null ? customerData.movementSpeed : 2.5f;
            maxPatience = customerData != null ? customerData.basePatienceSeconds : 60f;
            currentPatience = maxPatience;
            musicArrivalPatienceMultiplier = 1f;
            patienceTimeoutHandled = false;
            orderEventPublished = false;
            paymentCommitted = false;
            idleDialogueConsidered = false;
            idleDialogueTimer = 0f;
            eatingDuration = 6f;

            transform.position = GridManager.Instance != null ? GridManager.Instance.GridToWorld(spawnGrid) : (Vector3)(Vector2)spawnGrid;
            currentState = CustomerState.Entering;

            // F07: Si es miembro de un grupo, el CustomerPartyController gestiona la mesa y sillas; no arranca el ciclo solitario
            if (!isPartyMember && !resuming)
            {
                lifecycleRoutine = StartCoroutine(CustomerLifecycleRoutine());
            }
        }

        public void Setup(CustomerSO data, Vector2Int spawnGrid, Vector2Int exitGrid)
        {
            Setup(data, null, spawnGrid, exitGrid, false);
        }

        private IEnumerator CustomerLifecycleRoutine()
        {
            yield return Wait200ms;

            // 1. Find Table
            currentState = CustomerState.FindingTable;
            Table foundTable = FindAvailableTable();
            if (foundTable == null)
            {
                // No tables available -> Leave
                yield return LeaveRestaurantRoutine();
                yield break;
            }

            assignedChair = foundTable.GetFirstAvailableChair();
            if (assignedChair == null)
            {
                yield return LeaveRestaurantRoutine();
                yield break;
            }
            assignedTable = foundTable;
            assignedChair.SetOccupied(true);
            assignedTable.ReserveForCustomer(this);

            // 2. Walk to Table
            currentState = CustomerState.WalkingToTable;
            Vector2Int chairGrid = assignedChair != null ? assignedChair.gridPosition : assignedTable.gridPosition;
            bool reachedChair = false;
            bool stuckGaveUp = false;
            System.Func<bool> tableTargetValid = () =>
                assignedTable != null && assignedTable.isActiveAndEnabled &&
                (assignedChair == null || assignedChair.isActiveAndEnabled);
            yield return WalkToRoutineCore(chairGrid, success => reachedChair = success, tableTargetValid, () => stuckGaveUp = true);

            if (!reachedChair)
            {
                bool retryChair = false;
                if (!stuckGaveUp && tableTargetValid())
                {
                    // Hallazgo 4: reintentar una vez antes de cancelar reserva y salir.
                    // Si un mueble movió el camino temporalmente, dar una oportunidad extra de replanificación.
                    yield return Wait500ms;
                    yield return WalkToRoutineCore(chairGrid, success => retryChair = success, tableTargetValid, () => stuckGaveUp = true);
                }
                if (!retryChair)
                {
                    // REGLA CRÍTICA FASE 7.0.2: Si no hay camino a la mesa, NUNCA teletransportar.
                    // Liberación atómica de la reserva antes de anular referencias locales.
                    Debug.LogWarning($"[CustomerController] No se pudo alcanzar la mesa en {chairGrid} tras reintento. Cancelando reserva de mesa de forma segura.");
                    Table failedTable = assignedTable;
                    Chair failedChair = assignedChair;

                    if (failedTable != null)
                    {
                        failedTable.CancelCustomerReservation(this);
                    }
                    else if (failedChair != null)
                    {
                        failedChair.SetOccupied(false);
                    }

                    assignedTable = null;
                    assignedChair = null;

                    yield return LeaveRestaurantRoutine();
                    yield break;
                }
                // El reintento tuvo éxito: se continúa al asiento
                reachedChair = true;
            }

            SeatAtAssignedChair();
            yield return StartCoroutine(PlaySitAnimationForAssignedChair());
            assignedTable.CustomerSeated(this);

            yield return StartCoroutine(OrderAndEatRoutine(isParty: false));
        }

        // Lugar desde el que se levanta: sentado, el cuerpo baja y puede quedar dentro de la mesa.
        private Vector3? standUpPosition;

        private void SitOnAssignedChair()
        {
            if (assignedChair == null) return;
            standUpPosition = assignedChair.transform.position;
            transform.position = assignedChair.GetSitPosition();
        }

        private void StandUpFromChair(Rigidbody2D body)
        {
            if (!standUpPosition.HasValue) return;
            transform.position = standUpPosition.Value;
            if (body != null) body.position = standUpPosition.Value;
            standUpPosition = null;
        }

        private void SeatAtAssignedChair()
        {
            // Seated diners are kinematic with a trigger collider: the chair
            // collider cannot eject them and they never block the player.
            Rigidbody2D seatedBody = GetComponent<Rigidbody2D>();
            if (seatedBody != null)
            {
                seatedBody.bodyType = RigidbodyType2D.Kinematic;
                seatedBody.simulated = true;
                seatedBody.linearVelocity = Vector2.zero;
            }
            CircleCollider2D seatedCol = GetComponent<CircleCollider2D>();
            if (seatedCol != null) seatedCol.isTrigger = true;
            SitOnAssignedChair();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayServiceSfx(ServiceSfx.CustomerSeated);
        }

        public void AssignPartySeat(Table table, Chair chair)
        {
            isPartyMember = true;
            assignedTable = table;
            assignedChair = chair;
            currentState = CustomerState.WalkingToTable;
            StopTrackedRoutines();
            partySeatRoutine = StartCoroutine(PartySeatRoutine(chair));
        }

        private IEnumerator PartySeatRoutine(Chair chair)
        {
            if (chair == null || assignedTable == null)
            {
                if (partyController != null) partyController.DisbandPartyAndLeave();
                else StartCoroutine(LeaveRestaurantRoutine());
                yield break;
            }
            Vector2Int chairGrid = chair != null ? chair.gridPosition : assignedTable.gridPosition;
            bool reached = false;
            yield return StartCoroutine(WalkToRoutineCore(chairGrid, success => reached = success,
                () => assignedTable != null && assignedTable.isActiveAndEnabled && (chair == null || chair.isActiveAndEnabled)));

            if (!reached)
            {
                if (partyController != null) partyController.DisbandPartyAndLeave();
                else yield return StartCoroutine(LeaveRestaurantRoutine());
                yield break;
            }

            Rigidbody2D partyBody = GetComponent<Rigidbody2D>();
            if (partyBody != null)
            {
                // Kinematic (no simulated=false): un collider estático bajo un
                // cuerpo desactivado bloqueaba al jugador junto a las mesas.
                partyBody.bodyType = RigidbodyType2D.Kinematic;
                partyBody.simulated = true;
                partyBody.linearVelocity = Vector2.zero;
            }
            CircleCollider2D partyCol = GetComponent<CircleCollider2D>();
            if (partyCol != null) partyCol.isTrigger = true;
            SitOnAssignedChair();
            yield return StartCoroutine(PlaySitAnimationForAssignedChair());
            if (partyController != null) partyController.NotifyMemberSeated(this);

            yield return StartCoroutine(OrderAndEatRoutine(isParty: true));
        }

        private IEnumerator OrderAndEatRoutine(bool isParty)
        {
            // 3. Deciding Order
            currentState = CustomerState.DecidingOrder;
            // El cliente ya está sentado: se conserva el frame sentado durante la
            // decisión, la toma de comanda y la espera del plato.
            EnsureSeatedIdlePose();
            EnsureOrderBubbleVisual();
            if (orderBubble != null)
            {
                orderBubble.SetActive(true);
                if (orderIconRenderer != null) orderIconRenderer.enabled = false;
                if (patienceBar != null) patienceBar.SetActive(false);
                UpdateBubbleContentVisibility();
            }
            TryApplyMusicAffinityOnArrival();
            yield return Wait2000ms;

            if (!isParty && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress && TryPresentContextualDialogue(CustomerDialogueEvent.Arrival, null, out string arrivalDialogue))
            {
                // V8 devuelve texto vacío cuando su cola tomó el control. Hay que
                // esperar ese turno antes de cambiar a WaitingForOrderTaking; de
                // lo contrario la validación de estado cancelaría la llegada.
                yield return StartCoroutine(ShowNarrativeOrWaitForV8(arrivalDialogue, 3.0f));
            }

            string pendingStoryOrderDialogue = null;

            // Durante el tutorial pide Ensalada Chilena si es ordenable y no activa episodios ni V8.
            if (VillaDelChef.Managers.TutorialManager.IsTutorialInProgress && RecipeManager.Instance != null)
            {
                RecipeSO tutorialDish = RecipeManager.Instance.GetRecipeByID("rec_ensalada_chilena");
                if (tutorialDish != null && RecipeManager.Instance.IsRecipeOrderable(tutorialDish))
                {
                    orderedDish = tutorialDish;
                    RegisterTableLeadDish(orderedDish);
                }
            }

            // --- INTEGRACIÓN STORY EPISODE SERVICE ---
            // Obtener lista de recetas candidatas ordenadas por prioridad (igual que SelectDishFromMenu)
            // y buscar episodios activables para cada una. El primer episodio encontrado (mayor prioridad)
            // determina la receta forzada.
            if (orderedDish == null && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress && StoryEpisodeService.Instance != null && !isParty && customerData != null)
            {
                // Obtener recetas disponibles ordenadas por prioridad de selección y armonía de mesa
                var companionDish = GetTableCompanionDish();
                var candidateRecipes = GetCandidateRecipesOrdered(companionDish);
                
                foreach (var candidateRecipe in candidateRecipes)
                {
                    // Buscar episodios activables para esta receta
                    var activatableEpisodes = StoryEpisodeService.Instance.GetActivatableEpisodesForCustomer(
                        customerData, candidateRecipe, candidateRecipes);

                    if (activatableEpisodes.Count > 0)
                    {
                        // Tomar el de mayor prioridad (ya viene ordenado)
                        var bestEpisode = activatableEpisodes[0];

                        // Activar el episodio
                        if (StoryEpisodeService.Instance.Activate(bestEpisode.story_id, out currentEpisodeOrderId, out string introDialogue))
                        {
                            currentEpisodeStoryId = bestEpisode.story_id;

                            pendingStoryOrderDialogue = introDialogue;

                            // El episodio define la receta objetivo - usarla como pedido forzado
                            RecipeSO episodeRecipe = null;
                            var activeRecipeManager = RecipeManager.Instance;
                            if (activeRecipeManager != null)
                            {
                                episodeRecipe = activeRecipeManager.GetRecipeByID(bestEpisode.recipe.recipe_id);
                            }
                            if (episodeRecipe != null)
                            {
                                orderedDish = episodeRecipe;
                                RegisterTableLeadDish(orderedDish);
                                break; // Salir del bucle: ya tenemos receta forzada por episodio
                            }
                        }
                    }
                }
            }

            // Flujo normal si no hay episodio activado: armonización de comensales y variación entre mesas
            if (orderedDish == null)
            {
                var companionDish = GetTableCompanionDish();
                orderedDish = SelectDishFromMenu(companionDish);
            }
            if (orderedDish == null)
            {
                var companionDish = GetTableCompanionDish();
                orderedDish = RecipeManager.Instance != null ? RecipeManager.Instance.GetRandomUnlockedRecipe(companionDish) : null;
            }

            // F0-06: Validar que la receta elegida tenga estación activa colocada en el restaurante
            if (orderedDish != null && RecipeManager.Instance != null && !RecipeManager.Instance.IsRecipeOrderable(orderedDish))
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning($"[CustomerController] Plato '{orderedDish.recipeName}' no es ordenable (sin estación activa). Buscando alternativa...");
#endif
                var companionDish = GetTableCompanionDish();
                orderedDish = RecipeManager.Instance.GetRandomUnlockedRecipe(companionDish);
            }

            if (orderedDish != null)
            {
                RegisterTableLeadDish(orderedDish);
            }

            if (orderedDish == null)
            {
                if (orderBubble != null) orderBubble.SetActive(false);
                yield return StartCoroutine(LeaveRestaurantRoutine());
                yield break;
            }

            // 3.5. Waiting for Order Taking (Ayudante o Jugador toma la orden)
            currentState = CustomerState.WaitingForOrderTaking;
            orderTaken = false;
            RefreshOrderBubblePresentation();
            if (orderBubble != null) orderBubble.SetActive(true);

            float orderTakingTimer = 0f;
            float maxOrderTakingWait = 25.0f; // Timeout de seguridad

            while (!orderTaken && currentState == CustomerState.WaitingForOrderTaking && orderTakingTimer < maxOrderTakingWait)
            {
                if (!IsAssignedSeatValid())
                {
                    yield return HandleSeatRemovedRoutine(isParty);
                    yield break;
                }
                if (!VillaDelChef.Managers.TutorialManager.IsTutorialInProgress) orderTakingTimer += Time.deltaTime;
                yield return null;
            }

            // Si expiró el tiempo sin tomarse la comanda, auto-confirmar como respaldo de accesibilidad (G10)
            if (!orderTaken && currentState == CustomerState.WaitingForOrderTaking)
            {
                ConfirmOrderTaken(null, isAutoTimeout: true);
            }

            // Una entrega inmediata tras confirmar ya puede haber iniciado la comida.
            if (currentState == CustomerState.Eating)
            {
                yield return WaitEatPayAndLeave(isParty);
                yield break;
            }
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsThinking", true);
            RefreshOrderBubblePresentation();
            if (orderBubble != null) orderBubble.SetActive(true);
            if (patienceBar != null) patienceBar.SetActive(true);
            if (!isParty && !attendedByWorker && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress && HasPlayerFocus && TryPresentContextualDialogue(CustomerDialogueEvent.Order, pendingStoryOrderDialogue, out string orderDialogue))
            {
                yield return StartCoroutine(ShowNarrativeOrWaitForV8(orderDialogue, 3.5f));
            }
            idleDialogueTimer = 0f;
            idleDialogueConsidered = false;

            yield return WaitEatPayAndLeave(isParty);
        }

        internal Save.WaitingDinerSaveEntry CaptureWaitingDiner()
        {
            if (isParty || currentState != CustomerState.WaitingForFood || patienceTimeoutHandled ||
                assignedTable == null || assignedChair == null || characterAppearance == null ||
                customerData == null || orderedDish == null || paymentCommitted) return null;
            return new Save.WaitingDinerSaveEntry
            {
                tableX = assignedTable.gridPosition.x, tableY = assignedTable.gridPosition.y,
                chairX = assignedChair.gridPosition.x, chairY = assignedChair.gridPosition.y,
                characterID = characterAppearance.characterID, customerID = customerData.customerID,
                recipeID = orderedDish.recipeID, episodeOrderID = currentEpisodeOrderId,
                episodeStoryID = currentEpisodeStoryId, patience = currentPatience,
                maxPatience = maxPatience, musicSeconds = musicListeningSeconds,
                manualBonus = manualOrderBonus, worker = attendedByWorker
            };
        }

        internal void ResumeWaiting(Save.WaitingDinerSaveEntry entry, Table table, Chair chair, RecipeSO recipe)
        {
            StopTrackedRoutines();
            assignedTable = table;
            assignedChair = chair;
            chair.SetOccupied(true);
            table.CustomerSeated(this);
            SeatAtAssignedChair();
            seatedDirection = Characters.CharacterExtendedAnimationPlayer.DirectionFromChairRotation(
                assignedChair != null ? assignedChair.rotationDegrees : 0);
            UpdateSeatedSortingOrder();
            EnterSeatedPose();
            EnsureSeatedIdlePose();
            orderedDish = recipe;
            currentEpisodeOrderId = entry.episodeOrderID;
            currentEpisodeStoryId = entry.episodeStoryID;
            maxPatience = Mathf.Max(1f, entry.maxPatience);
            currentPatience = Mathf.Clamp(entry.patience, 0f, maxPatience);
            musicListeningSeconds = entry.musicSeconds;
            manualOrderBonus = entry.manualBonus;
            attendedByWorker = entry.worker;
            orderTaken = orderEventPublished = true;
            currentState = CustomerState.WaitingForFood;
            table.RegisterDinerOrder(this, recipe);
            // Restauración (continuar partida): reconstruir la entrada del tablero sin
            // volver a publicar OnCustomerOrdered ni acreditar estadísticas/misiones.
            if (OrderBoardService.Instance != null)
            {
                OrderBoardService.Instance.RestoreOrderFromTable(table, this, recipe);
            }
            EnsureOrderBubbleVisual();
            RefreshOrderBubblePresentation();
            if (orderBubble != null) orderBubble.SetActive(true);
            if (patienceBar != null) patienceBar.SetActive(true);
            waitEatPayRoutine = StartCoroutine(WaitEatPayAndLeave(false));
        }

        private bool CanWarnMissingOrder()
        {
            if (!isActiveAndEnabled || currentState != CustomerState.WaitingForFood ||
                patienceTimeoutHandled || personalDish != null || orderedDish == null ||
                assignedTable == null || Time.time < nextMissingOrderWarningTime) return false;

            // El menú excluye el plato reservado incluso cuando ya viene hacia este cliente.
            foreach (var order in assignedTable.pendingDinerOrders)
                if (order != null && order.customer == this)
                    return !order.isServed && !order.isDeliveryReserved && order.deliveredDish == null;
            return false;
        }

        private IEnumerator WaitEatPayAndLeave(bool isParty)
        {
            kitchenCheckRemaining = 0f; // También al reutilizar el cliente desde el pool.
            float previousPatienceRatio = maxPatience > 0 ? currentPatience / maxPatience : 0f;
            
            while (currentState == CustomerState.WaitingForFood)
            {
                if (!IsAssignedSeatValid())
                {
                    yield return HandleSeatRemovedRoutine(isParty);
                    yield break;
                }
                // Durante el tutorial la paciencia no baja.
                if (AdvancePatience((VillaDelChef.Managers.TutorialManager.IsAwaitingAcknowledge || VillaDelChef.Managers.TutorialManager.IsTutorialInProgress) ? 0f : Time.deltaTime))
                {
                    if (assignedTable != null)
                    {
                        assignedTable.RemoveDinerOrder(this);
                    }
                    // R07: el plato ya cocinado no se pierde cuando la comanda
                    // caduca. Se conserva en frío y puede entregarse a otro
                    // comensal que pida la misma receta.
                    if (orderedDish != null && DeliveryCounter.Instance != null)
                    {
                        DeliveryCounter.Instance.StoreUnclaimedDishesForRecipe(orderedDish, false);
                    }
                    if (orderBubble != null) orderBubble.SetActive(false);
                    if (patienceBar != null) patienceBar.SetActive(false);
                    if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsThinking", false);
                    int repPenalty = (customerData != null) ? customerData.reputationPenalty : 2;
                    if (EconomyManager.Instance != null)
                    {
                        EconomyManager.Instance.ModifyReputation(-repPenalty);
                    }
                    var penaltyFloatingText = FloatingTextManager.Instance;
                    if (penaltyFloatingText != null)
                    {
                        penaltyFloatingText.ShowReputation(-repPenalty, transform.position + Vector3.up * 0.4f);
                        penaltyFloatingText.ShowWarning("¡Paciencia agotada!", transform.position + Vector3.up * 0.7f);
                    }

                    GameEvents.TriggerCustomerServed(this, false);
                    if (isParty && partyController != null && partyController.AnyoneElseBeingServed(this))
                    {
                        // Quien ya tiene su plato termina de comer y paga; solo se va quien se cansó.
                        Coroutine leaving = StartCoroutine(LeaveRestaurantRoutine());
                        partyController.NotifyMemberFinishedEating(this, false);
                        yield return leaving;
                    }
                    else if (isParty && partyController != null) partyController.DisbandPartyAndLeave();
                    else yield return StartCoroutine(LeaveRestaurantRoutine());
                    yield break;
                }

                float patienceRatio = maxPatience > 0f ? currentPatience / maxPatience : 0f;
                if (!isParty && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress && CustomerOrderDialoguePresenter.Shared.TryReservePatienceEvent(
                        CustomerSessionId,
                        previousPatienceRatio,
                        patienceRatio,
                        out CustomerDialogueEvent patienceEvent))
                {
                    string storyPatienceDialogue = GetStoryDialogue(patienceEvent);
                    if (TryPresentContextualDialogue(patienceEvent, storyPatienceDialogue, out string patienceDialogue))
                    {
                        StartCoroutine(ShowNarrativeDialogue(patienceDialogue, 2.5f));
                    }
                }

                if (!isParty && !idleDialogueConsidered && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress)
                {
                    idleDialogueTimer += Time.deltaTime;
                    if (idleDialogueTimer >= IdleDialogueDelaySeconds)
                    {
                        idleDialogueConsidered = true;
                        V8ConversationCoordinator coordinator = V8ConversationCoordinator.EnsureInstance();
                        // No iniciar charla idle sobre otra conversación activa:
                        // se evita una segunda burbuja y se conserva el turno.
                        if (coordinator == null || !coordinator.IsBusy)
                        {
                            if (TryPresentContextualDialogue(CustomerDialogueEvent.Idle, null,
                                    out string idleDialogue) &&
                                !string.IsNullOrWhiteSpace(idleDialogue))
                            {
                                StartCoroutine(ShowNarrativeDialogue(idleDialogue, 2.5f));
                            }
                        }
                    }
                }

                if (!isParty && CanWarnMissingOrder())
                {
                    RecipeManager recipes = RecipeManager.Instance;
                    if (recipes != null && !recipes.IsRecipeOrderable(orderedDish))
                    {
                        nextMissingOrderWarningTime = Time.time + 12f;
                        var missingFloatingText = FloatingTextManager.Instance;
                        if (missingFloatingText != null)
                        {
                            missingFloatingText.ShowWarning($"Faltan ingredientes o estación para {orderedDish.recipeName}", transform.position + Vector3.up * 1.5f);
                        }
                    }
                }

                previousPatienceRatio = patienceRatio;

                yield return null;
            }

            // Al terminar la espera el multiplicador de Recuerdos vuelve siempre a 1.
            recuerdoPatienceMultiplier = 1f;

            // 5. Eating
            currentState = CustomerState.Eating;
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsThinking", false);
            EnsureSeatedIdlePose();
            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            if (isParty && partyController != null) partyController.NotifyMemberServed(this);

            DishInstance activeDish = personalDish != null ? personalDish : (assignedTable != null ? assignedTable.GetDishForCustomer(this) : null);
            if (activeDish != null)
            {
                activeDish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.Eating);
            }

            float eatTimer = 0f;
            float nextBiteTimer = 0.4f;
            while (eatTimer < eatingDuration)
            {
                if (!IsAssignedSeatValid())
                {
                    yield return HandleSeatRemovedRoutine(isParty);
                    yield break;
                }
                eatTimer += Time.deltaTime;
                nextBiteTimer -= Time.deltaTime;
                if (nextBiteTimer <= 0f)
                {
                    nextBiteTimer = 0.85f;
                    DishInstance biteDish = personalDish != null ? personalDish : (assignedTable != null ? assignedTable.GetDishForCustomer(this) : null);
                    if (biteDish != null)
                    {
                        biteDish.TriggerBiteJiggle(0.04f, 0.22f);
                    }
                }
                yield return null;
            }

            // Tras comer vuelve a la pose sentada mientras paga y se despide.
            EnsureSeatedIdlePose();

            // Sin caja en la escena, o en el tutorial, paga al instante como siempre.
            if (RestaurantPayments.IsReady) yield return RequestBillRoutine();

            if (!TryPayForMeal(isParty, out float satisfactionRatio)) yield break;

            // 7. Leaving
            // Despedida V8 sólo para cliente solo y sólo después del pago real.
            // Si la burbuja ya tomó el control, esperar a que termine antes de
            // iniciar la salida; si no hay perfil, cae al presentador anterior.
            if (!isParty && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress && TryPresentContextualDialogue(CustomerDialogueEvent.Farewell, null,
                    out string farewellDialogue))
            {
                yield return StartCoroutine(ShowNarrativeOrWaitForV8(farewellDialogue, 2.5f));
            }

            // Celebración de pie antes de salir: Jump usa frames de cuerpo completo
            // y solo se reproduce si el cliente ya no está en pose sentada.
            if (!seatedPoseActive && satisfactionRatio > 0.6f &&
                extendedAnimationPlayer != null && extendedAnimationPlayer.IsAvailable)
            {
                yield return extendedAnimationPlayer.PlayOneShot(
                    CharacterExtendedAction.Jump, seatedDirection, holdLastFrame: false);
            }

            // LeaveRestaurantRoutine must observe Paying before changing state to mark the table dirty.
            if (isParty && partyController != null)
            {
                partyController.NotifyMemberFinishedEating(this, HadEatenMeal);
                while (partyController != null && !partyController.hasFinishedEating && !departureStarted)
                    yield return null;
            }
            yield return StartCoroutine(LeaveRestaurantRoutine());
        }

        private bool TryPayForMeal(bool isParty, out float satisfactionRatio)
        {
            // 6. Paying
            HadEatenMeal = true;
            currentState = CustomerState.Paying;
            satisfactionRatio = 0f;
            if (!TryBeginPayment()) return false;
            int payAmount = orderedDish != null ? orderedDish.sellPrice : 15;
            int tip = 0;

            satisfactionRatio = maxPatience > 0f ? Mathf.Clamp01(currentPatience / maxPatience) : 0f;
            if (satisfactionRatio > 0.6f && Random.value < (customerData != null ? customerData.tipProbability : 0.5f))
            {
                tip = Mathf.RoundToInt(payAmount * ChileEconomyPrices.SuggestedTipPercent / 100f
                    * (customerData != null ? customerData.tipMultiplier : 1f));
            }

            if (isParty && tip > 0)
            {
                tip += Mathf.RoundToInt(payAmount * 0.02f); // Bonus social opcional, no 25% de cargo obligatorio.
            }

            // G10: Bono por comanda tomada a mano por el jugador (+10% de propina)
            if (manualOrderBonus && satisfactionRatio > 0.5f)
            {
                int manualTip = Mathf.RoundToInt(payAmount * 0.10f);
                tip += manualTip;
                var manualTipFloatingText = FloatingTextManager.Instance;
                if (manualTipFloatingText != null)
                {
                    manualTipFloatingText.ShowSuccess($"+{ChileanCurrency.Format(manualTip)} por tu atención", transform.position + Vector3.up * 0.4f);
                }
            }

            // Bono de satisfacción por Aderezo Artesanal / Mayonesa Casera
            DishInstance dishForBonus = personalDish != null ? personalDish : (assignedTable != null ? assignedTable.GetDishForCustomer(this) : null);
            if (dishForBonus != null && dishForBonus.appliedDressing != null)
            {
                if (satisfactionRatio > 0.5f)
                {
                    int dressingTip = Mathf.RoundToInt(payAmount * dishForBonus.dressingTipBonus);
                    tip += dressingTip;
                    var dressingFloatingText = FloatingTextManager.Instance;
                    if (dressingFloatingText != null)
                    {
                        dressingFloatingText.Show($"+{ChileanCurrency.Format(dressingTip)} ¡{dishForBonus.appliedDressing.ingredientName}!", transform.position + Vector3.up * 1.0f, Color.yellow);
                    }
                }
            }
            else if (orderedDish != null && orderedDish.requiredIngredients != null)
            {
                bool hasAderezo = false;
                foreach (var req in orderedDish.requiredIngredients)
                {
                    if (req.ingredient != null && req.ingredient.category == IngredientCategory.Aderezo)
                    {
                        hasAderezo = true;
                        break;
                    }
                }
                if (hasAderezo && satisfactionRatio > 0.5f)
                {
                    int aderezoBonus = Mathf.RoundToInt(payAmount * 0.15f);
                    tip += aderezoBonus;
                }
            }

            // Bono de repostería leudada tradicional (Roscas con harina con polvos de hornear)
            if (orderedDish != null && !string.IsNullOrEmpty(orderedDish.recipeID) && orderedDish.recipeID.Contains("roscas") && satisfactionRatio > 0.5f)
            {
                int roscasBonus = Mathf.RoundToInt(payAmount * 0.20f);
                tip += roscasBonus;
                var roscasFloatingText = FloatingTextManager.Instance;
                if (roscasFloatingText != null)
                {
                    roscasFloatingText.Show($"+{ChileanCurrency.Format(roscasBonus)} ¡Roscas Esponjosas!", transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.4f));
                }
            }

            if (satisfactionRatio > 0.6f && animator != null && animator.enabled)
            {
                TriggerCelebrateSafe();
            }

            // Propina de ambiente: +5% con maximo de $1.500 por visitante.
            // Se paga solo con el plato real y tras escuchar 8 s una pista
            // compatible durante esta visita; no al saltar o pausar canciones.
            int musicTip = MusicTasteTipPolicy.CalculateBonus(payAmount, satisfactionRatio,
                musicListeningSeconds);
            if (musicTip > 0)
            {
                tip += musicTip;
                TriggerCelebrateSafe();
                var musicTipFloatingText = FloatingTextManager.Instance;
                if (musicTipFloatingText != null)
                {
                    musicTipFloatingText.ShowSuccess(
                        "♫ ¡Le gustó la música! +" + ChileanCurrency.Format(musicTip),
                        transform.position + Vector3.up * 1.8f);
                }
            }

            // Bonificaciones de Maestría Culinaria (5 Estrellas)
            int masteryCoinBonus = 0;
            int masteryXPBonus = 0;
            int masteryTipBonus = 0;
            int masteryRepBonus = 0;

            if (RecipeMasteryManager.Instance != null && orderedDish != null)
            {
                // ★☆☆☆☆ (+5% Monedas y +5% XP)
                masteryCoinBonus = Mathf.RoundToInt(payAmount * RecipeMasteryManager.Instance.GetCoinBonusMultiplier(orderedDish.recipeID));
                masteryXPBonus = Mathf.RoundToInt(orderedDish.experienceReward * RecipeMasteryManager.Instance.GetXPBonusMultiplier(orderedDish.recipeID));

                // ★★★★☆ (+10% Propina y +1 Reputación)
                if (satisfactionRatio > 0.5f)
                {
                    masteryTipBonus = Mathf.RoundToInt(payAmount * RecipeMasteryManager.Instance.GetTipBonusMultiplier(orderedDish.recipeID));
                }
                masteryRepBonus = RecipeMasteryManager.Instance.GetBonusReputation(orderedDish.recipeID);
            }

            payAmount += masteryCoinBonus;
            tip += masteryTipBonus;

            int totalGold = payAmount + tip;
            if (VillaDelChef.Managers.FrenzyManager.IsFrenzyActive)
            {
                totalGold *= VillaDelChef.Managers.FrenzyManager.GoldMultiplier;
            }
            if (VillaDelChef.Managers.MiracleManager.Instance != null)
            {
                float miracleGold = VillaDelChef.Managers.MiracleManager.Instance.GetActiveMultiplier("gold");
                if (miracleGold > 1f)
                {
                    totalGold = Mathf.RoundToInt(totalGold * miracleGold);
                }
            }

            // Con la mitad de paciencia el servicio cuenta como satisfactorio, sin propina.
            bool satisfied = satisfactionRatio >= 0.5f;
            int repReward = (customerData != null) ? customerData.reputationReward : 1;
            repReward += masteryRepBonus;
            if (VillaDelChef.Managers.MiracleManager.Instance != null)
            {
                float miracleRep = VillaDelChef.Managers.MiracleManager.Instance.GetActiveMultiplier("reputation");
                if (miracleRep > 1f)
                {
                    repReward = Mathf.RoundToInt(repReward * miracleRep);
                }
            }

            // El cobro puede guardar antes de que termine la despedida.
            if (assignedTable != null && personalDish != null)
            {
                assignedTable.MarkSlotEaten(this);
                personalDish = null;
            }

            bool paidAtRegister = false;
            if (EconomyManager.Instance != null)
            {
                // Desglose contable para balance y auditoría
                int baseDish = payAmount;
                int regularTip = tip - musicTip;
                int musTip = musicTip;
                int otherBonus = totalGold - (baseDish + regularTip + musTip);
                string sourceId = characterAppearance != null ? characterAppearance.characterID : (customerData != null ? customerData.customerID : "");

                string payerName = characterAppearance != null ? characterAppearance.displayName : "";
                paidAtRegister = RestaurantPayments.TryReceive(baseDish, regularTip, musTip, otherBonus, payerName,
                    orderedDish != null ? orderedDish.recipeName : "",
                    isParty && partyController != null ? partyController.PartySessionId : "", transform.position,
                    billByCard, billByPlayer);
                if (!paidAtRegister)
                    EconomyManager.Instance.RecordServiceIncome(baseDish, regularTip, musTip, otherBonus, sourceId);
                SaveManager.Instance?.RequestSaveSoon("cobro_cliente");
                if (orderedDish != null)
                {
                    EconomyManager.Instance.AddExperience(orderedDish.experienceReward + masteryXPBonus);
                }

                if (satisfied || repReward < 0) EconomyManager.Instance.ModifyReputation(repReward);

                if (customerData != null && customerData.bonusXP > 0)
                {
                    EconomyManager.Instance.AddExperience(customerData.bonusXP);
                }
            }

            // Acreditación Canónica de Maestría Culinaria: Solo ante servicio efectivamente pagado
            if (RecipeMasteryManager.Instance != null && orderedDish != null)
            {
                RecipeMasteryManager.Instance.RecordSuccessfulServing(orderedDish.recipeID, CustomerSessionId);
            }

            var paymentFloatingText = FloatingTextManager.Instance;
            if (paymentFloatingText != null)
            {
                if (!paidAtRegister) paymentFloatingText.ShowGold(totalGold, transform.position + Vector3.up * 0.4f);
                if (satisfied || repReward < 0) paymentFloatingText.ShowReputation(repReward, transform.position + Vector3.up * 0.7f);
            }

            EnsureCustomerSessionId();
            GameEvents.TriggerCustomerServed(this, satisfied);
            string servedRecipeID = orderedDish != null ? orderedDish.recipeID : "";
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, servedRecipeID, 1, $"customer:{CustomerSessionId}");

            return true;
        }

        private static readonly int CelebrateParamHash = Animator.StringToHash("Celebrate");
        private RuntimeAnimatorController _checkedCelebrateCtrl;
        private bool _hasCelebrateParam;

        private void TriggerCelebrateSafe()
        {
            if (animator == null || !animator.enabled || animator.runtimeAnimatorController == null) return;
            if (_checkedCelebrateCtrl != animator.runtimeAnimatorController)
            {
                _checkedCelebrateCtrl = animator.runtimeAnimatorController;
                _hasCelebrateParam = false;
                int count = animator.parameterCount;
                for (int i = 0; i < count; i++)
                {
                    if (animator.GetParameter(i).nameHash == CelebrateParamHash)
                    {
                        _hasCelebrateParam = true;
                        break;
                    }
                }
            }
            if (_hasCelebrateParam)
            {
                animator.SetTrigger(CelebrateParamHash);
            }
        }

        private bool IsOrderInProgress()
        {
            if (orderedDish == null) return false;
            bool Matches(RecipeSO recipe) => recipe != null && (recipe == orderedDish ||
                (!string.IsNullOrEmpty(orderedDish.recipeID) && recipe.recipeID == orderedDish.recipeID));

            // Tanto KitchenActor como la IA de servicio reservan la comanda antes de recoger el plato.
            if (assignedTable != null && assignedTable.pendingDinerOrders != null)
                foreach (var order in assignedTable.pendingDinerOrders)
                    if (order != null && order.customer == this && order.isDeliveryReserved &&
                        !order.isServed && Matches(order.recipe)) return true;

            foreach (var station in CookingStation.activeStations)
                if (station != null && station.isActiveAndEnabled &&
                    (station.State == StationState.Cooking || station.State == StationState.Preparing) &&
                    station.currentRecipe != null && (Matches(station.currentRecipe) ||
                        RecipePreparationTime.UsesIngredient(orderedDish, station.currentRecipe.outputIngredient))) return true;

            // CraftingStation se registra mediante ApplianceWorkstation.Ensure en Awake.
            foreach (var appliance in ApplianceWorkstation.Active)
            {
                if (appliance == null || !appliance.isActiveAndEnabled ||
                    (appliance.State != StationState.Cooking && appliance.State != StationState.Preparing))
                    continue;
                var operation = appliance.CurrentOperation;
                if (operation == null) continue;
                if (operation.IsDish && Matches(operation.dishRecipe)) return true;
                // Lavar, picar o amasar un insumo de este plato también es trabajar el pedido.
                if (operation.kind == ApplianceOperationKind.Craft || operation.kind == ApplianceOperationKind.Wash ||
                    operation.kind == ApplianceOperationKind.Defrost)
                {
                    var prepared = operation.output != null ? operation.output
                        : operation.craft != null ? operation.craft.resultIngredient : null;
                    if (RecipePreparationTime.UsesIngredient(orderedDish, prepared)) return true;
                }
            }

            foreach (var actor in KitchenActor.ActiveActors)
                if (actor != null && actor.isActiveAndEnabled && actor.CarriedDish != null &&
                    Matches(actor.CarriedDish.recipeData)) return true;

            var workers = WorkerManager.Instance;
            if (workers != null && workers.activeWorkers != null)
                foreach (var worker in workers.activeWorkers)
                    if (worker != null && worker.isActiveAndEnabled && worker.carryingDish != null &&
                        Matches(worker.carryingDish.recipeData)) return true;
            return false;
        }

        public bool AdvancePatience(float scaledDeltaTime)
        {
            if (currentState != CustomerState.WaitingForFood || patienceTimeoutHandled) return false;
            if (scaledDeltaTime > 0f)
            {
                // L3-07: el milagro Tiempo Lento ralentiza el desgaste de paciencia (1 = normal).
                float miracleMult = VillaDelChef.Managers.MiracleManager.Instance != null
                    ? VillaDelChef.Managers.MiracleManager.Instance.GetActiveMultiplier("patiencedecay")
                    : 1f;
                float phaseMult = VillaDelChef.Environment.DayPhaseSchedule.GetPatienceDecayMultiplier(
                    VillaDelChef.Environment.DayPhaseSchedule.GetCurrentHour());
                kitchenCheckRemaining -= scaledDeltaTime;
                if (kitchenCheckRemaining <= 0f)
                {
                    kitchenDecayMultiplier = IsOrderInProgress() ? 0.6f : 1f;
                    kitchenCheckRemaining = 0.25f;
                }
                currentPatience = Mathf.Max(0f, currentPatience - scaledDeltaTime * miracleMult * phaseMult * kitchenDecayMultiplier
                    * (enjoyingMusic ? MusicTasteTipPolicy.PatienceDecayMultiplier : 1f) * recuerdoPatienceMultiplier);
            }
            if (currentPatience > 0f) return false;
            recuerdoPatienceMultiplier = 1f;
            patienceTimeoutHandled = true;
            return true;
        }

        private bool TryBeginPayment()
        {
            if (paymentCommitted) return false;
            paymentCommitted = true;
            return true;
        }

        private void PublishOrderEventOnce()
        {
            if (orderEventPublished) return;
            orderEventPublished = true;
            GameEvents.TriggerCustomerOrdered(this);
        }

        internal void EnsureCustomerSessionId()
        {
            if (string.IsNullOrWhiteSpace(CustomerSessionId)) CustomerSessionId = System.Guid.NewGuid().ToString("N");
        }

        private bool TryPresentContextualDialogue(
            CustomerDialogueEvent dialogueEvent,
            string authoredStoryText,
            out string dialogue)
        {
            EnsureCustomerSessionId();
            dialogue = string.Empty;

            // La historia/misión conserva prioridad absoluta. Si hay texto
            // autoral, V8 no interviene y el presentador existente decide.
            CustomerArchetype archetype = customerData != null
                ? customerData.archetype
                : CustomerArchetype.Normal;
            if (!string.IsNullOrWhiteSpace(authoredStoryText))
            {
                // La historia tiene prioridad: retirar una burbuja V8 del mismo
                // cliente antes de mostrar el texto autoral.
                V8ConversationCoordinator existingCoordinator = V8ConversationCoordinator.GetExistingInstance();
                if (existingCoordinator != null) existingCoordinator.CancelForOwner(this);
                return CustomerOrderDialoguePresenter.Shared.TryPresent(
                    CustomerSessionId,
                    dialogueEvent,
                    archetype,
                    orderedDish != null ? orderedDish.recipeName : string.Empty,
                    orderedDish != null ? orderedDish.recipeID : string.Empty,
                    currentEpisodeStoryId,
                    authoredStoryText,
                    Time.time,
                    GetStableDialogueSeed(),
                    out dialogue);
            }

            // V8 sólo habla de eventos reales del cliente solo. Si no hay
            // perfil/línea/UI, devuelve false y cae al sistema anterior.
            // La ventana grande solo se abre con el cliente que el jugador está atendiendo.
            bool v8Supported = !isParty && !attendedByWorker && HasPlayerFocus &&
                               !V8CustomerSoloBridge.IsSmallBubbleOnly(dialogueEvent) &&
                               V8CustomerSoloBridge.TryMap(dialogueEvent, out _, out _, out _);
            if (v8Supported)
            {
                V8ConversationCoordinator coordinator = V8ConversationCoordinator.EnsureInstance();
                if (coordinator != null && coordinator.IsOwnerBusy(this))
                {
                    // Ya hay una conversación de este cliente: no duplicar con
                    // una burbuja del presentador anterior.
                    return false;
                }
                if (V8CustomerSoloBridge.TryRequest(this, dialogueEvent, out _))
                {
                    dialogue = string.Empty;
                    return true;
                }
            }

            bool shown = CustomerOrderDialoguePresenter.Shared.TryPresent(
                CustomerSessionId,
                dialogueEvent,
                archetype,
                orderedDish != null ? orderedDish.recipeName : string.Empty,
                orderedDish != null ? orderedDish.recipeID : string.Empty,
                currentEpisodeStoryId,
                authoredStoryText,
                Time.time,
                GetStableDialogueSeed(),
                characterAppearance != null ? characterAppearance.characterID : string.Empty,
                out dialogue);
            // Mismo globito y mismo ritmo de siempre, pero con la frase propia del personaje si la tiene.
            if (shown && !isParty && V8CustomerSoloBridge.TryResolveBubbleText(this, dialogueEvent, out string ownLine))
                dialogue = ownLine;
            return shown;
        }

        /// <summary>
        /// Mantiene el ritmo anterior cuando el presentador antiguo devuelve
        /// texto, y espera el turno de la cola V8 cuando ésta tomó el control.
        /// </summary>
        private IEnumerator ShowNarrativeOrWaitForV8(string dialogueText, float duration)
        {
            if (!string.IsNullOrWhiteSpace(dialogueText))
            {
                yield return StartCoroutine(ShowNarrativeDialogue(dialogueText, duration));
                yield break;
            }
            V8ConversationCoordinator coordinator = V8ConversationCoordinator.GetExistingInstance();
            if (coordinator != null) yield return coordinator.WaitForOwner(this);
        }

        private string GetStoryDialogue(CustomerDialogueEvent dialogueEvent)
        {
            if (string.IsNullOrEmpty(currentEpisodeStoryId) || StoryEpisodeService.Instance == null)
            {
                return string.Empty;
            }

            DialogueMoment moment = dialogueEvent switch
            {
                CustomerDialogueEvent.WaitingSoft => DialogueMoment.Preparation60,
                CustomerDialogueEvent.WaitingSoft30 => DialogueMoment.Preparation30,
                CustomerDialogueEvent.WaitingUrgent => DialogueMoment.Preparation10,
                CustomerDialogueEvent.Served => DialogueMoment.Success,
                CustomerDialogueEvent.LeavingAngry => DialogueMoment.Failure,
                _ => DialogueMoment.Introduction
            };
            return StoryEpisodeService.Instance.GetDialogueForMoment(currentEpisodeStoryId, moment);
        }

        private int GetStableDialogueSeed()
        {
            unchecked
            {
                int hash = 17;
                string value = CustomerSessionId ?? string.Empty;
                for (int index = 0; index < value.Length; index++) hash = hash * 31 + value[index];
                return hash;
            }
        }

        #region Table Cohesion & Order Synchronization
        public RecipeSO GetTableCompanionDish()
        {
            if (partyController != null)
            {
                if (partyController.partyCoordinatedDish != null)
                {
                    return partyController.partyCoordinatedDish;
                }
                if (partyController.members != null)
                {
                    foreach (var member in partyController.members)
                    {
                        if (member != this && partyController.IsOriginalMember(member) && member.orderedDish != null)
                        {
                            return member.orderedDish;
                        }
                    }
                }
            }

            if (assignedTable != null)
            {
                if (assignedTable.tableCoordinatedDish != null)
                {
                    return assignedTable.tableCoordinatedDish;
                }
                if (assignedTable.pendingDinerOrders != null)
                {
                    foreach (var order in assignedTable.pendingDinerOrders)
                    {
                        if (order != null && order.customer != this && order.recipe != null)
                        {
                            return order.recipe;
                        }
                    }
                }
                if (CustomerManager.Instance != null && CustomerManager.Instance.activeCustomers != null)
                {
                    foreach (var c in CustomerManager.Instance.activeCustomers)
                    {
                        if (c != null && c != this && c.assignedTable == assignedTable && c.orderedDish != null)
                        {
                            return c.orderedDish;
                        }
                    }
                }
                if (assignedTable.currentCustomer != null && assignedTable.currentCustomer != this && assignedTable.currentCustomer.orderedDish != null)
                {
                    return assignedTable.currentCustomer.orderedDish;
                }
            }

            return null;
        }

        public void RegisterTableLeadDish(RecipeSO dish)
        {
            if (dish == null) return;
            if (partyController != null && partyController.partyCoordinatedDish == null)
            {
                partyController.partyCoordinatedDish = dish;
            }
            if (assignedTable != null && assignedTable.tableCoordinatedDish == null)
            {
                assignedTable.tableCoordinatedDish = dish;
            }
            var leadDishRecipeManager = RecipeManager.Instance;
            if (leadDishRecipeManager != null) leadDishRecipeManager.RecordTableOrder(dish.recipeID);
        }
        #endregion

        private RecipeSO SelectDishFromMenu(RecipeSO companionDish = null)
        {
            var recipes = RecipeManager.Instance;
            if (recipes == null) return null;

            bool isLead = (companionDish == null);

            // 1. PRIORIDAD MÁXIMA: Platos ya preparados que esperan en el Mostrador de Entrega (90% probabilidad)
            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes != null && DeliveryCounter.Instance.readyDishes.Count > 0)
            {
                List<RecipeSO> counterRecipes = new List<RecipeSO>();
                foreach (var dish in DeliveryCounter.Instance.readyDishes)
                {
                    if (RecipeManager.IsReadyForOrder(dish) && recipes.IsRecipeOrderable(dish.recipeData))
                    {
                        if (!counterRecipes.Contains(dish.recipeData))
                        {
                            counterRecipes.Add(dish.recipeData);
                        }
                    }
                }

                if (counterRecipes.Count > 0)
                {
                    // Si hay comensal acompañante con plato fuerte, verificar si el mostrador tiene plato fuerte armonioso
                    bool hasHarmoniousCounterDish = true;
                    if (companionDish != null && companionDish.category == RecipeCategory.PlatoPrincipal)
                    {
                        hasHarmoniousCounterDish = counterRecipes.Exists(r => r != null && r.category == RecipeCategory.PlatoPrincipal);
                    }

                    if (hasHarmoniousCounterDish && Random.value < 0.90f)
                    {
                        var chosen = recipes.ChooseOrderRecipe(counterRecipes, companionDish, isLead);
                        if (chosen != null) return chosen;
                    }
                }
            }

            // 2. PRIORIDAD DISPONIBILIDAD: Recetas cuyos ingredientes el jugador TIENE actualmente en el inventario
            var inv = Inventory.InventoryManager.Instance;
            if (inv != null)
            {
                List<RecipeSO> availableToCookRecipes = new List<RecipeSO>();
                var menuRecipes = recipes.GetAvailableMenuRecipes();
                foreach (var r in menuRecipes)
                {
                    if (r != null && inv.HasIngredients(r.requiredIngredients))
                    {
                        availableToCookRecipes.Add(r);
                    }
                }

                if (availableToCookRecipes.Count > 0)
                {
                    var chosen = recipes.ChooseOrderRecipe(availableToCookRecipes, companionDish, isLead);
                    if (chosen != null) return chosen;
                }
            }

            // 3. PREFERENCIAS DEL CLIENTE
            if (customerData != null && customerData.preferredFoods != null && customerData.preferredFoods.Count > 0)
            {
                List<RecipeSO> validPreferences = new List<RecipeSO>();
                foreach (var pref in customerData.preferredFoods)
                {
                    if (recipes.IsRecipeOrderable(pref))
                    {
                        validPreferences.Add(pref);
                    }
                }
                if (validPreferences.Count > 0)
                {
                    var chosen = recipes.ChooseOrderRecipe(validPreferences, companionDish, isLead);
                    if (chosen != null) return chosen;
                }
            }

            // 4. FALLBACK: Cualquier receta desbloqueada del menú
            return recipes.GetRandomUnlockedRecipe(companionDish, isLead);
        }

        /// <summary>
        /// Obtiene la lista de recetas candidatas en el mismo orden de prioridad que SelectDishFromMenu,
        /// pero devuelve TODAS las opciones válidas en lugar de elegir solo una.
        /// Prioridad: 1) Platos listos en mostrador, 2) Recetas con ingredientes en inventario,
        /// 3) Preferencias del cliente, 4) Cualquier receta desbloqueada.
        /// Si hay companionDish, prioriza categorías compatibles.
        /// </summary>
        private List<RecipeSO> GetCandidateRecipesOrdered(RecipeSO companionDish = null)
        {
            var recipes = RecipeManager.Instance;
            if (recipes == null) return new List<RecipeSO>();

            var result = new List<RecipeSO>();
            var seenIds = new HashSet<string>();

            // 1. PRIORIDAD MÁXIMA: Platos ya preparados que esperan en el Mostrador de Entrega
            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes != null && DeliveryCounter.Instance.readyDishes.Count > 0)
            {
                foreach (var dish in DeliveryCounter.Instance.readyDishes)
                {
                    if (RecipeManager.IsReadyForOrder(dish) && recipes.IsRecipeOrderable(dish.recipeData))
                    {
                        if (seenIds.Add(dish.recipeData.recipeID))
                        {
                            result.Add(dish.recipeData);
                        }
                    }
                }
            }

            // 2. PRIORIDAD DISPONIBILIDAD: Recetas cuyos ingredientes el jugador TIENE actualmente en el inventario
            var inv = Inventory.InventoryManager.Instance;
            if (inv != null)
            {
                var menuRecipes = recipes.GetAvailableMenuRecipes();
                foreach (var r in menuRecipes)
                {
                    if (r != null && inv.HasIngredients(r.requiredIngredients))
                    {
                        if (seenIds.Add(r.recipeID))
                        {
                            result.Add(r);
                        }
                    }
                }
            }

            // 3. PREFERENCIAS DEL CLIENTE
            if (customerData != null && customerData.preferredFoods != null && customerData.preferredFoods.Count > 0)
            {
                foreach (var pref in customerData.preferredFoods)
                {
                    if (recipes.IsRecipeOrderable(pref))
                    {
                        if (seenIds.Add(pref.recipeID))
                        {
                            result.Add(pref);
                        }
                    }
                }
            }

            // 4. FALLBACK: Cualquier receta desbloqueada del menú
            var allUnlocked = recipes.GetAvailableMenuRecipes();
            foreach (var r in allUnlocked)
            {
                if (r != null && seenIds.Add(r.recipeID))
                {
                    result.Add(r);
                }
            }

            // Si hay un compañero de mesa con plato principal, priorizar platos principales al frente de la lista
            if (companionDish != null && companionDish.category == RecipeCategory.PlatoPrincipal)
            {
                result.Sort((a, b) =>
                {
                    int aScore = (a.category == RecipeCategory.PlatoPrincipal) ? 1 : (a.category == RecipeCategory.Postre ? -1 : 0);
                    int bScore = (b.category == RecipeCategory.PlatoPrincipal) ? 1 : (b.category == RecipeCategory.Postre ? -1 : 0);
                    return bScore.CompareTo(aScore);
                });
            }

            return result;
        }

        /// <summary>
        /// Muestra un diálogo narrativo en la burbuja del cliente por un tiempo determinado.
        /// </summary>
        private IEnumerator ShowNarrativeDialogue(string dialogueText, float duration)
        {
            // V8 devuelve true con texto vacío cuando su UI ya tomó el control.
            // Nunca abrir una burbuja en blanco ni duplicar la conversación.
            if (string.IsNullOrWhiteSpace(dialogueText)) yield break;
            if (orderBubble == null) yield break;

            isDialogueActive = true;

            int turn = ++dialogueTurn;
            EnsureBubbleChildCache();
            CustomerSpeechPanel speech = CustomerSpeechPanel.For(orderBubble);
            SpriteRenderer body = ResolveCharacterRenderer();
            speech.Show(dialogueText, body != null ? body.sortingLayerID : 0, GetBubbleBaseSortingOrder() + SpeechSortingStep);

            // Ocultar icono de pedido y mostrar solo el texto narrativo
            if (orderIconRenderer != null) orderIconRenderer.enabled = false;
            if (patienceBar != null) patienceBar.SetActive(false);
            if (customerNameText != null) customerNameText.gameObject.SetActive(false);
            if (recipeNameText != null) recipeNameText.gameObject.SetActive(false);
            SetThoughtCloudVisible(false);

            orderBubble.SetActive(true);
            speech.Place(GetSpeechAnchor());

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                yield return null;
                if (turn != dialogueTurn) yield break; // otra frase tomó el globo y lo cerrará ella
                speech.Place(GetSpeechAnchor());
            }

            // Restaurar UI normal
            isDialogueActive = false;
            speech.gameObject.SetActive(false);
            SetThoughtCloudVisible(true);
            if (customerNameText != null) customerNameText.gameObject.SetActive(true);
            if (orderIconRenderer != null)
            {
                Sprite dishSprite = GetOrderDisplaySprite();
                orderIconRenderer.sprite = dishSprite;
                orderIconRenderer.enabled = dishSprite != null;
            }
            UpdateBubbleContentVisibility();
            // El diálogo ocultó la barra de paciencia: si el comensal sigue
            // esperando el plato, el temporizador visual debe reaparecer.
            if (patienceBar != null && currentState == CustomerState.WaitingForFood)
            {
                patienceBar.SetActive(true);
            }
            // Mientras come no queda la nube del pedido ya servido.
            if (currentState == CustomerState.Eating && !BillRequested && Bill != BillStage.Writing) orderBubble.SetActive(false);
        }

        /// <summary>
        /// La nube del pedido se vuelve transparente en vez de apagarse: el resto del globo
        /// se ancla a la cabeza midiendo su borde inferior.
        /// </summary>
        private void SetThoughtCloudVisible(bool visible)
        {
            if (_cachedBubbleBgRenderer != null) _cachedBubbleBgRenderer.color = visible ? Color.white : Color.clear;
        }

        private Vector3 GetSpeechAnchor()
        {
            return _cachedBubbleBgRenderer != null && _cachedBubbleBgRenderer.sprite != null
                ? new Vector3(_cachedBubbleBgRenderer.bounds.center.x, _cachedBubbleBgRenderer.bounds.min.y, transform.position.z)
                : orderBubble.transform.position;
        }

        public bool ReceiveDish(DishInstance dish) => ReceiveDishFrom(dish, null);

        public bool ReceiveDishFrom(DishInstance dish, Workers.WorkerController server)
        {
            if (currentState != CustomerState.WaitingForFood)
            {
                Debug.LogWarning($"[CustomerController] Cliente no está esperando comida (Estado actual: {currentState}).");
                return false;
            }

            if (dish == null || dish.recipeData == null || orderedDish == null)
            {
                Debug.LogWarning("[CustomerController] Intento de entrega con plato o receta nula.");
                return false;
            }

            if (!dish.isCooked) return false;

            if (!dish.IsSafeToServe())
            {
                Debug.LogWarning("[CustomerController] Se rechazó un plato frío, vencido o recalentado más de una vez.");
                return false;
            }

            if (dish.recipeData.recipeID != orderedDish.recipeID)
            {
                Debug.LogWarning($"[CustomerController] Pedido no coincide. Esperado: {orderedDish.recipeID}, Recibido: {dish.recipeData.recipeID}");
                return false;
            }

            if (assignedTable != null)
            {
                if (!assignedTable.PlaceDish(dish, this))
                {
                    return false;
                }
            }
            else
            {
                dish.transform.SetParent(transform);
                dish.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                var receivedDishMotion = dish.motionAnimator;
                if (receivedDishMotion != null)
                {
                    receivedDishMotion.RecalibrateOrigin(dish.transform.localPosition);
                }
                dish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.OnTable);
                dish.TriggerServeBounce(0.12f, 0.32f);
            }
            personalDish = dish;
            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            currentState = CustomerState.Eating;
            GameEvents.TriggerDishAccepted(customerData, server);

            string storySuccessDialogue = GetStoryDialogue(CustomerDialogueEvent.Served);
            if (!string.IsNullOrEmpty(currentEpisodeOrderId) && StoryEpisodeService.Instance != null)
            {
                StoryEpisodeService.Instance.CompleteByOrderId(currentEpisodeOrderId, true);
            }

            if (!isParty && !attendedByWorker && !VillaDelChef.Managers.TutorialManager.IsTutorialInProgress && HasPlayerFocus && TryPresentContextualDialogue(CustomerDialogueEvent.Served, storySuccessDialogue, out string successDialogue))
            {
                StartCoroutine(ShowNarrativeDialogue(successDialogue, 3.0f));
            }

            currentEpisodeOrderId = null;
            currentEpisodeStoryId = null;

            return true;
        }

        public void LeaveRestaurant()
        {
            if (departureStarted) return;
            StopAllCoroutines();
            StartCoroutine(LeaveRestaurantRoutine());
        }

        private bool orderTaken = false;
        private bool manualOrderBonus = false;
        private float musicArrivalPatienceMultiplier = 1f;

        public bool ConfirmOrderTaken(VillaDelChef.Workers.WorkerController worker = null, bool isAutoTimeout = false)
        {
            if (currentState != CustomerState.WaitingForOrderTaking && currentState != CustomerState.DecidingOrder)
                return false;

            // Directiva expresa del usuario: Si el cliente está siendo atendido o visto por el usuario, el ayudante NO debe intervenir.
            if (worker != null && HasPlayerFocus)
            {
                return false;
            }

            orderTaken = true;
            if (assignedTable != null) assignedTable.RegisterDinerOrder(this, orderedDish);
            var work = RecipePreparationTime.EstimateService(orderedDish);
            ExpectedServiceSeconds = ComputeExpectedServiceSeconds(work.seconds, work.stages, serviceBufferSeconds);
            maxPatience = ComputeServicePatience(
                customerData != null ? customerData.basePatienceSeconds : 60f,
                work.seconds, work.stages, PendingWorkSeconds(this), serviceBufferSeconds);
            if (musicArrivalPatienceMultiplier > 1f)
                maxPatience = Mathf.Max(1f, maxPatience * musicArrivalPatienceMultiplier);
            currentPatience = Mathf.Max(0f, maxPatience);
            patienceTimeoutHandled = false;
            currentState = CustomerState.WaitingForFood;

            string orderedDishName = orderedDish != null ? orderedDish.recipeName : string.Empty;
            // Aviso en la mesa (no sobre la cabeza) para no tapar el globo ni la frase del cliente.
            Vector3 orderNoticePos = GetOrderNoticePosition(transform.position,
                assignedTable != null ? (Vector3?)assignedTable.transform.position : null);

            if (isAutoTimeout)
            {
                manualOrderBonus = false;
                var autoConfirmFloatingText = FloatingTextManager.Instance;
                if (autoConfirmFloatingText != null)
                {
                    autoConfirmFloatingText.Show($"📝 Comanda auto-confirmada: {orderedDishName}", orderNoticePos, Color.white);
                }
            }
            else if (worker != null)
            {
                manualOrderBonus = false;
                attendedByWorker = true;
                string wName = (worker.workerData != null && !string.IsNullOrEmpty(worker.workerData.workerName)) ? worker.workerData.workerName : "Ayudante";
                var workerOrderFloatingText = FloatingTextManager.Instance;
                if (workerOrderFloatingText != null)
                {
                    workerOrderFloatingText.ShowSuccess($"📝 Comanda tomada por {wName}: {orderedDishName}", orderNoticePos);
                }
            }
            else
            {
                // G10: Jugador tomó la comanda a mano -> Bono de propina
                manualOrderBonus = true;
                attendedByWorker = false;
                SetPlayerFocus(20f);
                var manualOrderFloatingText = FloatingTextManager.Instance;
                if (manualOrderFloatingText != null)
                {
                    // Bajo la mesa: arriba la frase del cliente lo tapaba.
                    manualOrderFloatingText.ShowSuccess("+10 % de propina", orderNoticePos + Vector3.down * 1.4f);
                }
            }

            var orderAudioManager = VillaDelChef.Managers.AudioManager.Instance;
            if (orderAudioManager != null) orderAudioManager.PlayCoin();
            GameEvents.TriggerOrderTaken(this, assignedTable, orderedDish);
            // El tablero ignora pedidos ya servidos. Publicar antes de esperar el diálogo.
            if (orderedDish != null) PublishOrderEventOnce();
            return true;
        }

        private IEnumerator LeaveRestaurantRoutine()
        {
            if (departureStarted) yield break;
            bool abandonedOrder = currentState == CustomerState.WaitingForFood && orderedDish != null;
            string storyFailureDialogue = abandonedOrder
                ? GetStoryDialogue(CustomerDialogueEvent.LeavingAngry)
                : string.Empty;
            bool hadEaten = BeginDeparture();
            if (abandonedOrder && !string.IsNullOrEmpty(currentEpisodeOrderId) && StoryEpisodeService.Instance != null)
            {
                StoryEpisodeService.Instance.CompleteByOrderId(currentEpisodeOrderId, false);
            }

            if (abandonedOrder && !isParty && TryPresentContextualDialogue(
                    CustomerDialogueEvent.LeavingAngry,
                    storyFailureDialogue,
                    out string failureDialogue))
            {
                yield return StartCoroutine(ShowNarrativeDialogue(failureDialogue, 3.0f));
            }

            ReleaseSeatAndMeal(hadEaten);
            yield return WalkOut();
        }

        internal void RequestClosingExit()
        {
            bool walkingOut = departureStarted && assignedTable == null && assignedChair == null;
            var party = partyController;
            if (!walkingOut) StopAllCoroutines();
            // Cierre forzado: impedir que el ciclo del grupo reserve/asigne asientos después.
            if (party != null && !walkingOut) party.StopAllCoroutines();
            if (currentState == CustomerState.Eating || currentState == CustomerState.Paying)
                TryPayForMeal(isParty, out _);

            OrderBoardService.Instance?.CancelForClosing(this);
            if (walkingOut) return;
            // El cierre no es un abandono por impaciencia. Liberar antes de caminar.
            bool hadEaten = BeginDeparture();
            ReleaseSeatAndMeal(hadEaten);
            if (isActiveAndEnabled) StartCoroutine(WalkOut());
        }

        private bool BeginDeparture()
        {
            departureStarted = true;
            bool hadEaten = currentState == CustomerState.Paying || currentState == CustomerState.Eating;
            if (hadEaten) HadEatenMeal = true;
            currentState = CustomerState.Leaving;
            if (raiseHandAnimation != null) raiseHandAnimation.ForceRestore();
            if (extendedAnimationPlayer != null) extendedAnimationPlayer.StopAndRestoreAnimator();
            ExitSeatedPose();
            CircleCollider2D leavingCol = GetComponent<CircleCollider2D>();
            if (leavingCol != null) leavingCol.isTrigger = false;
            // Hallazgo 2: físico contra muros, pero sin bloquear al jugador ni al ayudante.
            IgnoreStaffCollisions(leavingCol);
            if (characterRenderer != null)
            {
                int depthOrder = Mathf.RoundToInt(-transform.position.y * 10f) + 10;
                characterRenderer.sortingOrder = Mathf.Max(6, depthOrder);
            }

            return hadEaten;
        }

        private void ReleaseSeatAndMeal(bool hadEaten)
        {
            // QC-05: el id del episodio se conserva hasta emitir OnCustomerLeft para que
            // StoryEpisodeService pueda cerrar el episodio si la salida no pasó por
            // servicio exitoso ni por abandono de pedido. OnReturnToPool lo limpia.
            ResetBill();

            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);

            if (personalDish != null)
            {
                if (hadEaten && assignedTable != null)
                {
                    // Flujo Sims: al terminar de comer la comida desaparece y queda el plato vacío/sucio en la mesa hasta limpieza.
                    assignedTable.MarkSlotEaten(this);
                }
                else if (assignedTable == null || (!assignedTable.needsCleaning && assignedTable.tableState != TableState.Dirty))
                {
                    Destroy(personalDish.gameObject);
                }
                personalDish = null;
            }

            if (assignedTable != null)
            {
                if (isParty || isPartyMember)
                {
                    assignedTable.RemoveDinerOrder(this);
                    if (assignedChair != null)
                    {
                        assignedChair.SetOccupied(false);
                    }
                }
                else
                {
                    if (hadEaten)
                    {
                        assignedTable.MarkDirty();
                    }
                    else
                    {
                        assignedTable.CancelCustomerReservation(this);
                    }
                }
            }
            ReleaseTableReference();

            // La recuperación de servicio puede haber liberado la referencia a la mesa.
            if (partyController != null)
                partyController.NotifyMemberFinishedEating(this, hadEaten);
        }

        private IEnumerator WalkOut()
        {
            bool reachedExit = false;
            bool exitStuckGaveUp = false;
            yield return WalkToRoutineCore(exitGridPos, success => reachedExit = success, null, () => exitStuckGaveUp = true);
            if (!reachedExit && !exitStuckGaveUp)
            {
                yield return WalkToExitAdjacentRoutine(ok => reachedExit = ok);
            }
            if (!reachedExit)
            {
                Debug.LogWarning("[CustomerController] No se pudo alcanzar la salida ni celdas adyacentes. Despawn en sitio sin teletransporte.");
            }

            FinishDeparture();
        }

        internal void FinishDeparture()
        {
            GameEvents.TriggerCustomerLeft(this);
            currentEpisodeOrderId = null;
            currentEpisodeStoryId = null;
            DespawnCustomer();
        }

        public void DespawnCustomer()
        {
            if (extendedAnimationPlayer != null) extendedAnimationPlayer.StopAndRestoreAnimator();
            StopAllCoroutines();
            lifecycleRoutine = null;
            partySeatRoutine = null;
            waitEatPayRoutine = null;
            if (ObjectPoolManager.Instance != null)
            {
                ObjectPoolManager.Instance.Despawn("Customers", gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private IEnumerator PlaySitAnimationForAssignedChair()
        {
            seatedDirection = Characters.CharacterExtendedAnimationPlayer.DirectionFromChairRotation(
                assignedChair != null ? assignedChair.rotationDegrees : 0);
            UpdateSeatedSortingOrder();
            EnterSeatedPose();
            if (extendedAnimationPlayer == null || !extendedAnimationPlayer.IsAvailable)
                yield break;
            yield return extendedAnimationPlayer.PlayOneShot(
                CharacterExtendedAction.Sit, seatedDirection, holdLastFrame: true);
            // Se conserva el último frame sentado; Talk/Eat de las hojas Extended
            // son animaciones de pie y devolvían al comensal parado sobre la silla.
            extendedAnimationPlayer.ShowFinalFrame(CharacterExtendedAction.Sit, seatedDirection);
        }

        /// <summary>
        /// Entra en la pose sentada: congela la calibración de escala para que los
        /// frames Extended (celda 128x128) no encojan al personaje a la mitad, y
        /// mantiene el Animator de locomoción desactivado por el reproductor Extended.
        /// </summary>
        private void EnterSeatedPose()
        {
            seatedPoseActive = true;
            // Medir la silueta normal ANTES de aplicar los frames Extended: la
            // celda 128x128 no debe usarse para anclar la burbuja ni dimensionarla.
            if (characterRenderer != null && characterRenderer.sprite != null)
            {
                seatedVisualHeadOffset = Mathf.Max(0.4f, characterRenderer.bounds.max.y - transform.position.y);
                seatedVisualWidth = Mathf.Max(0.05f, characterRenderer.bounds.size.x);
            }
            if (appearanceController != null) appearanceController.enabled = false;
        }

        private void ExitSeatedPose()
        {
            if (!seatedPoseActive) return;
            seatedPoseActive = false;
            seatedVisualHeadOffset = -1f;
            seatedVisualWidth = -1f;
            if (appearanceController != null)
            {
                appearanceController.enabled = true;
                // LateUpdate recalibra con el siguiente frame de locomoción;
                // no forzar aquí con el frame Sit todavía visible.
            }
        }

        /// <summary>
        /// Repone el frame fijo de sentado sin animar caminata ni oscilación.
        /// </summary>
        private void EnsureSeatedIdlePose()
        {
            if (!seatedPoseActive) return;
            if (extendedAnimationPlayer != null)
            {
                extendedAnimationPlayer.ShowFinalFrame(CharacterExtendedAction.Sit, seatedDirection);
            }
        }

        public void UpdateSeatedSortingOrder()
        {
            _lastSortingState = (CustomerState)(-1);
            _lastSortingPosY = float.NaN;
            // El orden sentado lo fija este método: invalidar la caché de
            // profundidad para que LateUpdate lo reponga al levantarse.
            _cachedDepthSortingOrder = int.MinValue;
            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (characterRenderer == null) return;

            if (assignedTable != null)
            {
                SpriteRenderer tableSR = assignedTable.GetComponent<SpriteRenderer>();
                int tableOrder = tableSR != null ? tableSR.sortingOrder : 2;

                if (assignedChair != null)
                {
                    Vector3 diff = assignedChair.transform.position - assignedTable.transform.position;
                    if (diff.y > 0.3f && Mathf.Abs(diff.x) < 0.8f)
                    {
                        // Silla Norte (detras de la mesa): comensal sentado por detras de la mesa y comida
                        characterRenderer.sortingOrder = tableOrder - 1;
                        return;
                    }
                    else if (diff.y < -0.3f && Mathf.Abs(diff.x) < 0.8f)
                    {
                        // Silla Sur (frente de la mesa): comensal sentado en primer plano
                        characterRenderer.sortingOrder = tableOrder + 4;
                        return;
                    }
                }
                // Silla Oeste / Este o default: ligeramente delante de la mesa
                characterRenderer.sortingOrder = tableOrder + 1;
            }
        }

        private void EnsureNavigationPhysics()
        {
            Rigidbody2D rigidbody = GetComponent<Rigidbody2D>();
            if (rigidbody == null) rigidbody = gameObject.AddComponent<Rigidbody2D>();
            rigidbody.bodyType = RigidbodyType2D.Dynamic;
            rigidbody.gravityScale = 0f;
            rigidbody.freezeRotation = true;
            rigidbody.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rigidbody.interpolation = RigidbodyInterpolation2D.Interpolate;
            CircleCollider2D feet = GetComponent<CircleCollider2D>();
            if (feet == null) feet = gameObject.AddComponent<CircleCollider2D>();
            float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            feet.radius = 0.16f / scale;
            feet.offset = new Vector2(0f, -0.14f / scale);
            // Físico solo mientras camina (contrato existente); al sentarse se
            // vuelve trigger para no bloquear al jugador.
            // Hallazgo 2: sigue físico (respeta muros) pero ignora al jugador y
            // al ayudante para no bloquearlos.
            feet.isTrigger = false;
            IgnoreStaffCollisions(feet);
        }

        private void OnEnable()
        {
            WorkerManager.OnWorkersChanged += RefreshStaffCollisions;
            if (!_activeBubbleCustomers.Contains(this)) _activeBubbleCustomers.Add(this);
        }

        private void OnDisable()
        {
            recuerdoPatienceMultiplier = 1f;
            WorkerManager.OnWorkersChanged -= RefreshStaffCollisions;
            _activeBubbleCustomers.Remove(this);
            isDialogueActive = false;
            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
        }

        private void RefreshStaffCollisions()
        {
            var feet = GetComponent<CircleCollider2D>();
            if (feet != null && feet.isActiveAndEnabled) IgnoreStaffCollisions(feet);
        }

        internal bool IsAssignedSeatValid()
        {
            if (assignedTable == null || !assignedTable.isActiveAndEnabled ||
                assignedTable.IsBeingDestroyed || assignedTable.RemovalPending)
                return false;

            if (assignedChair != null && (!assignedChair.isActiveAndEnabled ||
                assignedChair.IsBeingDestroyed || assignedChair.RemovalPending))
                return false;

            return true;
        }

        internal void NotifySeatRemoved()
        {
            if (!isActiveAndEnabled || departureStarted || currentState == CustomerState.Leaving) return;
            OrderBoardService.Instance?.CancelForClosing(this);
            ExitSeatedPose();
            if (isParty && partyController != null)
            {
                partyController.DisbandPartyAndLeave();
            }
            else
            {
                StopTrackedRoutines();
                StartCoroutine(LeaveRestaurantRoutine());
            }
        }

        private IEnumerator HandleSeatRemovedRoutine(bool isParty)
        {
            OrderBoardService.Instance?.CancelForClosing(this);
            ExitSeatedPose();
            if (isParty && partyController != null)
            {
                partyController.DisbandPartyAndLeave();
                yield break;
            }
            yield return StartCoroutine(LeaveRestaurantRoutine());
        }

        private static void IgnoreStaffCollisions(Collider2D own)
        {
            if (own == null || !own.isActiveAndEnabled) return;

            var player = PlayerController.Instance;
            if (player != null) IgnoreAgainst(own, player);

            var workerManager = WorkerManager.Instance;
            if (workerManager != null && workerManager.activeWorkers != null)
            {
                var workers = workerManager.activeWorkers;
                for (int i = 0; i < workers.Count; i++)
                    IgnoreAgainst(own, workers[i]);
            }

            // Los comensales tampoco deben empujarse ni bloquearse entre sí en pasillos o umbral.
            for (int i = 0; i < _activeBubbleCustomers.Count; i++)
            {
                var other = _activeBubbleCustomers[i];
                if (other != null && other.gameObject != own.gameObject)
                    IgnoreAgainst(own, other);
            }
        }

        private static void IgnoreAgainst(Collider2D own, Component other)
        {
            if (other == null) return;
            foreach (var col in other.GetComponentsInChildren<Collider2D>())
                if (col != null && col.isActiveAndEnabled && col != own) Physics2D.IgnoreCollision(own, col, true);
        }

        private IEnumerator WalkToRoutine(
            Vector2Int targetGrid,
            System.Action<bool> onComplete)
        {
            return WalkToRoutineCore(targetGrid, onComplete, null, null);
        }

        private IEnumerator WalkToRoutineCore(
            Vector2Int targetGrid,
            System.Action<bool> onComplete = null,
            System.Func<bool> keepWalkingCondition = null,
            System.Action onStuckGiveUp = null)
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) { onComplete?.Invoke(false); yield break; }
            EnsureNavigationPhysics();
            Rigidbody2D rigidbody = GetComponent<Rigidbody2D>();
            rigidbody.simulated = true;
            StandUpFromChair(rigidbody);
            _stuckTracker.Reset();
            int replans = 0;
            bool succeeded = false;
            while (replans <= 3)
            {
                if (keepWalkingCondition != null && !keepWalkingCondition())
                {
                    succeeded = false;
                    break;
                }
                Vector2Int start = grid.WorldToGrid(rigidbody.position);
                currentPath = GridPathfinding.FindPath(start, targetGrid, 1, 1, (x, y) => IsCustomerNavigableCell(grid, x, y));
                if (currentPath == null) break;
                if (currentPath.Count == 0) { succeeded = true; break; }

                bool blocked = false;
                bool abortedByCondition = false;
                bool watchdogRecalculate = false;
                bool gaveUp = false;
                currentPathIndex = 0;
                while (currentPathIndex < currentPath.Count)
                {
                    Vector2Int cell = currentPath[currentPathIndex];
                    if (!grid.IsWalkable(cell.x, cell.y) || !IsCustomerNavigableCell(grid, cell.x, cell.y)) { blocked = true; break; }
                    Vector2 destination = grid.GridToWorld(cell);
                    float stalledFor = 0f;
                    float bestDistance = Vector2.Distance(rigidbody.position, destination);
                    float timeLeft = 1.5f + 2f * bestDistance / Mathf.Max(0.1f, moveSpeed);
                    while (Vector2.Distance(rigidbody.position, destination) > 0.10f)
                    {
                        if (keepWalkingCondition != null && !keepWalkingCondition())
                        {
                            abortedByCondition = true;
                            blocked = true;
                            break;
                        }
                        if (!grid.IsWalkable(cell.x, cell.y) || !IsCustomerNavigableCell(grid, cell.x, cell.y)) { blocked = true; break; }
                        Vector2 direction = (destination - rigidbody.position).normalized;
                        if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
                        {
                            float ax = Mathf.Abs(direction.x), ay = Mathf.Abs(direction.y);
                            animator.SetFloat("MoveX", ax >= ay ? Mathf.Sign(direction.x) : 0f);
                            animator.SetFloat("MoveY", ax < ay ? Mathf.Sign(direction.y) : 0f);
                            animator.SetFloat("Speed", 1f);
                        }
                        else if (characterRenderer != null && Mathf.Abs(direction.x) > 0.01f)
                            characterRenderer.flipX = direction.x < 0f;
                        Vector2 next = Vector2.MoveTowards(rigidbody.position, destination,
                            Mathf.Max(0.1f, moveSpeed) * Time.fixedDeltaTime);
                        rigidbody.MovePosition(next);
                        yield return _waitForFixedUpdate;
                        float gameDeltaTime = Time.timeScale > 0f ? Time.fixedDeltaTime : 0f;
                        StuckDecision stuckDecision = _stuckTracker.Step(rigidbody.position, gameDeltaTime);
                        if (stuckDecision == StuckDecision.Recalculate)
                        {
                            Debug.LogWarning($"[CustomerController] Sin avance >0.2u en 6s hacia {targetGrid}; recalculando ruta una vez.");
                            blocked = true;
                            watchdogRecalculate = true;
                            break;
                        }
                        if (stuckDecision == StuckDecision.GiveUp)
                        {
                            Debug.LogWarning($"[CustomerController] Atasco persistente hacia {targetGrid} tras recálculo; retirando cliente de forma ordenada.");
                            gaveUp = true;
                            blocked = true;
                            onStuckGiveUp?.Invoke();
                            break;
                        }
                        float distance = Vector2.Distance(rigidbody.position, destination);
                        if (distance <= 0.10f) break;
                        timeLeft -= Time.fixedDeltaTime;
                        stalledFor += Time.fixedDeltaTime;
                        // Los empujones laterales y las oscilaciones no renuevan el plazo.
                        if (bestDistance - distance >= 0.003f)
                        {
                            bestDistance = distance;
                            stalledFor = 0f;
                        }
                        if (stalledFor >= 1.5f || timeLeft <= 0f)
                        {
                            int hitCount = Physics2D.OverlapCircle(rigidbody.position, 0.4f, ContactFilter2D.noFilter, _stallOverlapBuffer);
                            string hitNames = "";
                            for (int h = 0; h < hitCount; h++)
                            {
                                if (_stallOverlapBuffer[h] == null) continue;
                                hitNames = h == 0 ? _stallOverlapBuffer[h].gameObject.name : hitNames + ", " + _stallOverlapBuffer[h].gameObject.name;
                            }
                            Debug.LogWarning($"[CustomerController] STALLED at cell {cell} destination {destination} current pos {rigidbody.position} overlap: [{hitNames}]");
                            blocked = true;
                            break;
                        }
                    }
                    if (blocked) break;
                    currentPathIndex++;
                }
                if (abortedByCondition || gaveUp) { succeeded = false; break; }
                if (!blocked) { succeeded = true; break; }
                if (!watchdogRecalculate) replans++;
                // Let transient characters move away; never pass through a collider.
                yield return Wait300ms;
            }
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetFloat("Speed", 0f);
            if (succeeded && currentState == CustomerState.Leaving)
            {
                // El perímetro de un obstáculo puede extenderse mucho más allá del umbral.
                Vector2Int end = grid.WorldToGrid(rigidbody.position);
                Vector2Int delta = end - exitGridPos;
                succeeded = grid.IsWalkable(end.x, end.y) && Mathf.Abs(delta.x) + Mathf.Abs(delta.y) <= 1;
            }
            if (!succeeded)
                Debug.LogWarning($"[CustomerController] Ruta física bloqueada hasta {targetGrid}; reservas serán liberadas sin teletransporte.");
            onComplete?.Invoke(succeeded);
        }

        private static readonly Vector2Int[] ExitOffsets =
            { Vector2Int.down, Vector2Int.up, Vector2Int.left, Vector2Int.right };

        private static bool IsCustomerNavigableCell(GridManager grid, int x, int y)
        {
            if (grid == null) return false;
            return !grid.IsInsideKitchen(x, y) && grid.GetZoneAt(x, y) != ZoneType.Kitchen;
        }

        private IEnumerator WalkToExitAdjacentRoutine(System.Action<bool> onDone)
        {
            GridManager grid = GridManager.Instance;
            bool reached = false;
            foreach (var offset in ExitOffsets)
            {
                if (grid == null) break;
                var cell = exitGridPos + offset;
                if (!grid.IsWalkable(cell.x, cell.y) || !IsCustomerNavigableCell(grid, cell.x, cell.y)) continue;
                yield return WalkToRoutine(cell, success => reached = success);
                if (reached) break;
            }
            onDone?.Invoke(reached);
        }

        private Table FindAvailableTable()
        {
            return CustomerPartyController.FindBestTableForParty(1);
        }

        private static readonly Collider2D[] _stallOverlapBuffer = new Collider2D[16];
        // Instrucción de espera reutilizable: `new WaitForFixedUpdate()` por paso físico generaba
        // basura en cada frame de cada cliente caminando (QA_RENDIMIENTO_FRAME).
        private static readonly WaitForFixedUpdate _waitForFixedUpdate = new WaitForFixedUpdate();
        private readonly MovementStuckTracker _stuckTracker = new MovementStuckTracker();
        private Sprite _lastCalibratedSprite;
        private CustomerState _lastSortingState = (CustomerState)(-1);
        private float _lastSortingPosY = float.NaN;
        private int _cachedDepthSortingOrder = int.MinValue;

        private void LateUpdate()
        {
            if (characterRenderer != null && characterRenderer.sprite != null)
            {
                if (!seatedPoseActive && characterRenderer.sprite != _lastCalibratedSprite)
                {
                    _lastCalibratedSprite = characterRenderer.sprite;
                    CalibrateScale();
                }
                if (currentState == CustomerState.Entering ||
                    currentState == CustomerState.WalkingToTable ||
                    currentState == CustomerState.Leaving)
                {
                    float posY = transform.position.y;
                    if (currentState != _lastSortingState ||
                        float.IsNaN(_lastSortingPosY) ||
                        Mathf.Abs(posY - _lastSortingPosY) > 0.005f)
                    {
                        _lastSortingState = currentState;
                        _lastSortingPosY = posY;
                        int depthOrder = Mathf.Max(6, Mathf.RoundToInt(-posY * 10f) + 10);
                        if (depthOrder != _cachedDepthSortingOrder)
                        {
                            _cachedDepthSortingOrder = depthOrder;
                            characterRenderer.sortingOrder = depthOrder;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Calibra dinámicamente la escala del cliente para garantizar que su altura en unidades de mundo coincida
        /// con la escala humana canónica (~1.20 unidades, idéntica a PlayerAvatar_Chef, Worker_Tomas y NPCs).
        /// </summary>
        public void CalibrateScale()
        {
            if (appearanceController != null)
            {
                appearanceController.CalibrateWorldScale();
            }
            else
            {
                if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
                if (characterRenderer != null && characterRenderer.sprite != null)
                {
                    float currentHeight = characterRenderer.sprite.rect.height / characterRenderer.sprite.pixelsPerUnit;
                    if (currentHeight > 0.05f)
                    {
                        float targetHeight = Characters.CharacterAppearanceController.TargetWorldHeight;
                        float desiredScale = targetHeight / currentHeight;
                        if (Mathf.Abs(transform.localScale.y - desiredScale) > desiredScale * 0.04f)
                        {
                            transform.localScale = new Vector3(desiredScale, desiredScale, 1f);
                        }
                    }
                }
            }
        }
    }
}
