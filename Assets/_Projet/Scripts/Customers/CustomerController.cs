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

        /// <summary>
        /// La paciencia efectiva nunca debe ser menor que el tiempo de cocción más el
        /// desplazamiento/entrega. Evita que un cliente impaciente pida una receta de 22 s
        /// con 30 s de paciencia y quede matemáticamente condenado (UAT-018).
        /// </summary>
        public static float ComputePatienceForRecipe(float basePatienceSeconds, float cookTimeSeconds, float bufferSeconds)
        {
            float basePatience = Mathf.Max(1f, basePatienceSeconds);
            float required = Mathf.Max(0f, cookTimeSeconds) + Mathf.Max(0f, bufferSeconds);
            return Mathf.Max(basePatience, required);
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
        private bool orderEventPublished;
        private bool paymentCommitted;
        private bool idleDialogueConsidered;
        private float idleDialogueTimer;
        private const float IdleDialogueDelaySeconds = 8f;

        private const float OrderBubbleWorldScale = 0.48f;
        private const float OrderIconWorldSize = 0.46f;
        private const float OrderBubbleHeadPadding = 0.12f;

        private float playerFocusUntilTime = 0f;
        private bool isDialogueActive = false;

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
                    ? "😋 Comiendo rico..."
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
                FloatingTextManager.Instance?.Show("💭 Decidiendo qué pedir...", transform.position + Vector3.up * 1.5f, new Color(1f, 0.9f, 0.4f));
                return;
            }

            if (currentState == CustomerState.WaitingForOrderTaking)
            {
                ConfirmOrderTaken(null);
                return;
            }

            if (currentState == CustomerState.Eating)
            {
                OpenDirectConversationDialogue();
                return;
            }

            if (currentState != CustomerState.WaitingForFood) return;

            var actor = KitchenActor.DefaultActor;
            // 1. Si el chef o el ayudante lleva el plato en sus manos, entregarlo directamente
            if (actor != null && actor.CarriedDish != null && actor.CarriedDish.recipeData != null && orderedDish != null)
            {
                if (actor.CarriedDish.recipeData.recipeID == orderedDish.recipeID)
                {
                    DishInstance dish = actor.CarriedDish;
                    if (ReceiveDish(dish))
                    {
                        if (assignedTable != null)
                        {
                            var matchingOrder = assignedTable.FindUnreservedOrderForRecipe(dish.recipeData) 
                                             ?? assignedTable.FindPendingOrderForRecipe(dish.recipeData);
                            if (matchingOrder != null) assignedTable.FulfillDinerOrder(matchingOrder, dish);
                        }
                        FloatingTextManager.Instance?.ShowSuccess($"¡Servido: {orderedDish.recipeName}!", transform.position + Vector3.up * 1.2f);
                        return;
                    }
                }
            }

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

            // 3. Recordatorio flotante si el plato aún no está cocinado e interacción directa de conversación
            OpenDirectConversationDialogue();
            FloatingTextManager.Instance?.Show($"💭 ¡Quiere: {orderedDish?.recipeName}!", transform.position + Vector3.up * 1.5f, new Color(1f, 0.9f, 0.4f));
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
                HelperCharacterId = V8IdentityResolver.HelperCharacterId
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

        private void Update()
        {
            // Segundos reales; el juego pausado no genera escucha ni propinas.
            TrackMusicEnjoyment(Time.timeScale > 0f ? Time.unscaledDeltaTime : 0f);
            if (orderBubble != null && orderBubble.activeSelf)
            {
                // Suave balanceo vertical (bobbing)
                float bob = Mathf.Sin(Time.time * 2.8f) * 0.04f;
                UpdateOrderBubbleLayout(bob);

                // Actualizar barra de paciencia
                if (currentState == CustomerState.WaitingForFood && maxPatience > 0f)
                {
                    float ratio = Mathf.Clamp01(currentPatience / maxPatience);
                    if (patienceBarFillTransform != null)
                    {
                        patienceBarFillTransform.localScale = new Vector3(ratio, 1f, 1f);
                    }
                    if (patienceBarFillRenderer != null)
                    {
                        Color c = (ratio > 0.5f)
                            ? Color.Lerp(Color.yellow, new Color(0.2f, 0.85f, 0.35f), (ratio - 0.5f) * 2f)
                            : Color.Lerp(new Color(0.95f, 0.25f, 0.2f), Color.yellow, ratio * 2f);
                        patienceBarFillRenderer.color = c;
                    }
                    patienceCountdownUI?.Refresh();
                }
            }
        }

        // El jugador puede poner musica mientras llegan los clientes. Se cuenta
        // solo una escucha real de un genero compatible estando en una mesa.
        private string[] preferredMusicGenres = new string[0];
        private float musicListeningSeconds;

        private void TrackMusicEnjoyment(float elapsedSeconds)
        {
            if (musicListeningSeconds >= MusicTasteTipPolicy.RequiredListeningSeconds) return;
            bool atTable = assignedTable != null && (currentState == CustomerState.WaitingForOrderTaking ||
                currentState == CustomerState.WaitingForFood || currentState == CustomerState.Eating);
            bool isEffective = MusicTasteTipPolicy.IsRadioPlaybackEffective(out string currentGenre);
            musicListeningSeconds = MusicTasteTipPolicy.CountListeningSeconds(
                musicListeningSeconds, elapsedSeconds, atTable, isEffective,
                currentGenre, preferredMusicGenres);
        }

        /// <summary>
        /// Reacción inmediata ante un cambio de canción desde el reproductor in-game (GDD Sección 19 y 20).
        /// Si la canción coincide con su preferencia musical, emite feedback visual y eleva su satisfacción.
        /// </summary>
        public void ReactToMusicTrack(string title, string artist, string genre)
        {
            if (string.IsNullOrEmpty(genre) || preferredMusicGenres == null || preferredMusicGenres.Length == 0) return;

            bool matches = false;
            for (int i = 0; i < preferredMusicGenres.Length; i++)
            {
                if (string.Equals(preferredMusicGenres[i], genre, System.StringComparison.OrdinalIgnoreCase))
                {
                    matches = true;
                    break;
                }
            }

            if (matches)
            {
                if (maxPatience > 0f)
                {
                    currentPatience = Mathf.Min(maxPatience, currentPatience + (maxPatience * 0.15f));
                }
                if (gameObject.activeInHierarchy)
                {
                    string fallback = $"♪ ¡Le encanta {genre}!";
                    string characterId = characterAppearance != null ? characterAppearance.characterID : string.Empty;
                    string reaction = PersonalityDatabase.GetLine(characterId, PersonalityDatabase.MusicaGusta, fallback);
                    UI.FloatingTextManager.Instance?.Show(reaction, transform.position + Vector3.up * 1.5f, new Color(0.95f, 0.45f, 0.95f));
                }
            }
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
                CircleCollider2D bubbleCol = orderBubble.GetComponent<CircleCollider2D>();
                if (bubbleCol == null) bubbleCol = orderBubble.AddComponent<CircleCollider2D>();
                bubbleCol.isTrigger = true;
                bubbleCol.radius = 1.4f;
                bubbleCol.offset = new Vector2(0f, 1.6f);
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
                bgSR.sprite = Resources.Load<Sprite>("UI/HUD/bubble_thought_customer")
                           ?? Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_in_9slice");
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
                patienceBgRenderer.sprite = Resources.Load<Sprite>("UI/HUD/bubble_patience_bg");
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
                patienceBarFillRenderer.sprite = Resources.Load<Sprite>("UI/HUD/bubble_patience_fill");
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

            UpdateOrderBubbleText();
            UpdateOrderBubbleLayout(0f);
        }

        private void NormalizeIconScale(SpriteRenderer iconRenderer, Sprite iconSprite)
        {
            if (iconRenderer == null || iconSprite == null) return;
            float maxDim = Mathf.Max(iconSprite.bounds.size.x, iconSprite.bounds.size.y);
            float parentScale = orderBubble != null
                ? Mathf.Max(Mathf.Abs(orderBubble.transform.lossyScale.x), Mathf.Abs(orderBubble.transform.lossyScale.y))
                : 1f;
            float factor = (maxDim > 0.001f && parentScale > 0.001f)
                ? OrderIconWorldSize / (maxDim * parentScale)
                : 1f;
            iconRenderer.transform.localScale = new Vector3(factor, factor, 1f);
        }

        public void RefreshOrderBubblePresentation()
        {
            EnsureOrderBubbleVisual();
            UpdateOrderBubbleLayout(0f);
            UpdateOrderBubbleText();

            if (orderIconRenderer == null) return;

            Sprite dishSprite = GetOrderDisplaySprite();
            orderIconRenderer.sprite = dishSprite;
            orderIconRenderer.enabled = dishSprite != null;
            if (dishSprite != null)
            {
                NormalizeIconScale(orderIconRenderer, dishSprite);
            }
        }

        private void UpdateOrderBubbleLayout(float bobOffset)
        {
            if (orderBubble == null) return;

            float parentScaleX = Mathf.Abs(transform.lossyScale.x) > 0.0001f ? transform.lossyScale.x : 1f;
            float parentScaleY = Mathf.Abs(transform.lossyScale.y) > 0.0001f ? transform.lossyScale.y : 1f;
            orderBubble.transform.localScale = new Vector3(
                OrderBubbleWorldScale / parentScaleX,
                OrderBubbleWorldScale / parentScaleY,
                1f);
            orderBubble.transform.rotation = Quaternion.identity;

            SpriteRenderer visualRenderer = ResolveCharacterRenderer();
            Vector3 worldAnchor = transform.position + Vector3.up * (Characters.CharacterAppearanceController.TargetWorldHeight + OrderBubbleHeadPadding + bobOffset);
            if (visualRenderer != null && visualRenderer.enabled && visualRenderer.sprite != null)
            {
                worldAnchor.x = visualRenderer.bounds.center.x;
                worldAnchor.y = visualRenderer.bounds.max.y + OrderBubbleHeadPadding + GetBubbleBottomOffset() + bobOffset;
            }
            worldAnchor.z = transform.position.z;
            orderBubble.transform.localPosition = transform.InverseTransformPoint(worldAnchor);
        }

        private float GetBubbleBottomOffset()
        {
            float bottomOffset = 0f;
            SpriteRenderer[] bubbleRenderers = orderBubble.GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer renderer in bubbleRenderers)
            {
                if (renderer == null || renderer.sprite == null) continue;
                bottomOffset = Mathf.Max(bottomOffset, orderBubble.transform.position.y - renderer.bounds.min.y);
            }
            return bottomOffset;
        }

        private SpriteRenderer ResolveCharacterRenderer()
        {
            if (characterRenderer != null &&
                (orderBubble == null || !characterRenderer.transform.IsChildOf(orderBubble.transform)))
            {
                return characterRenderer;
            }

            SpriteRenderer rootRenderer = GetComponent<SpriteRenderer>();
            if (rootRenderer != null)
            {
                characterRenderer = rootRenderer;
                return characterRenderer;
            }

            SpriteRenderer[] renderers = GetComponentsInChildren<SpriteRenderer>(true);
            foreach (SpriteRenderer candidate in renderers)
            {
                if (candidate != null &&
                    (orderBubble == null || !candidate.transform.IsChildOf(orderBubble.transform)))
                {
                    characterRenderer = candidate;
                    return characterRenderer;
                }
            }

            characterRenderer = null;
            return null;
        }

        private Sprite GetOrderDisplaySprite()
        {
            if (orderedDish == null) return null;
            return orderedDish.finishedDishSprite != null ? orderedDish.finishedDishSprite : orderedDish.icon;
        }

        private void UpdateOrderBubbleText()
        {
            if (customerNameText != null)
            {
                customerNameText.text = GetCustomerDisplayName();
            }
            if (recipeNameText != null)
            {
                recipeNameText.text = (currentState == CustomerState.WaitingForOrderTaking)
                    ? "¡Tomar Pedido!"
                    : (orderedDish != null ? orderedDish.recipeName : string.Empty);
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

        public void OnSpawnFromPool()
        {
            CustomerOrderDialoguePresenter.Shared.EndOrder(CustomerSessionId);
            CustomerSessionId = System.Guid.NewGuid().ToString("N");
            currentState = CustomerState.Entering;
            assignedTable = null;
            assignedChair = null;
            orderedDish = null;
            personalDish = null;
            currentPath = null;
            currentPatience = Mathf.Max(0f, maxPatience);
            patienceTimeoutHandled = false;
            orderEventPublished = false;
            paymentCommitted = false;
            orderTaken = false;
            manualOrderBonus = false;
            musicListeningSeconds = 0f;
            preferredMusicGenres = new string[0];
            attendedByWorker = false;
            playerFocusUntilTime = 0f;
            // F23: Limpiar estado de grupo al salir del pool
            isPartyMember = false;
            partyController = null;
            transform.SetParent(null);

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
            if (animator != null && animator.enabled)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("IsThinking", false);
            }
            CalibrateScale();
        }

        public void OnReturnToPool()
        {
            StopAllCoroutines();
            CustomerOrderDialoguePresenter.Shared.EndOrder(CustomerSessionId);
            if (assignedTable != null)
            {
                assignedTable.CancelCustomerReservation(this);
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
            musicListeningSeconds = 0f;
            preferredMusicGenres = new string[0];
            currentEpisodeOrderId = null;
            currentEpisodeStoryId = null;

            // F23: Resetear pertenencia grupal y desvincular del transform de grupo
            isPartyMember = false;
            partyController = null;
            transform.SetParent(null);

            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            if (orderIconRenderer != null)
            {
                orderIconRenderer.sprite = null;
                orderIconRenderer.enabled = false;
            }
            UpdateOrderBubbleText();
            if (animator != null && animator.enabled)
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

        public void Setup(CustomerSO behaviorData, CharacterSO friendAppearance, Vector2Int spawnGrid, Vector2Int exitGrid, bool asParty = false)
        {
            EnsureCustomerSessionId();
            customerData = behaviorData;
            characterAppearance = friendAppearance;
            preferredMusicGenres = MusicTasteTipPolicy.ResolveGenres(friendAppearance, behaviorData);
            musicListeningSeconds = 0f;
            exitGridPos = exitGrid;
            isPartyMember = asParty;

            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();

            // Configuración visual: Si existe Friend real, usar vestuario Normal (rnormal + movimientos_rnormal)
            if (characterAppearance != null)
            {
                if (appearanceController == null)
                {
                    appearanceController = GetComponent<Characters.CharacterAppearanceController>() 
                        ?? gameObject.AddComponent<Characters.CharacterAppearanceController>();
                }
                appearanceController.ApplyCharacter(characterAppearance, ScriptableObjects.CharacterOutfit.Normal, allowCrossOutfitFallback: false);
                if (animator == null) animator = GetComponent<Animator>();
                extendedAnimationPlayer = GetComponent<Characters.CharacterExtendedAnimationPlayer>()
                    ?? gameObject.AddComponent<Characters.CharacterExtendedAnimationPlayer>();
                extendedAnimationPlayer.Bind(characterAppearance.characterID, characterRenderer, animator);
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
            patienceTimeoutHandled = false;
            orderEventPublished = false;
            paymentCommitted = false;
            idleDialogueConsidered = false;
            idleDialogueTimer = 0f;
            eatingDuration = 6f;

            transform.position = GridManager.Instance != null ? GridManager.Instance.GridToWorld(spawnGrid) : (Vector3)(Vector2)spawnGrid;
            currentState = CustomerState.Entering;

            // F07: Si es miembro de un grupo, el CustomerPartyController gestiona la mesa y sillas; no arranca el ciclo solitario
            if (!isPartyMember)
            {
                StartCoroutine(CustomerLifecycleRoutine());
            }
        }

        public void Setup(CustomerSO data, Vector2Int spawnGrid, Vector2Int exitGrid)
        {
            Setup(data, null, spawnGrid, exitGrid, false);
        }

        private IEnumerator CustomerLifecycleRoutine()
        {
            yield return new WaitForSeconds(0.2f);

            // 1. Find Table
            currentState = CustomerState.FindingTable;
            Table foundTable = FindAvailableTable();
            if (foundTable == null)
            {
                // No tables available -> Leave
                yield return StartCoroutine(WalkToRoutine(exitGridPos, null));
                GameEvents.TriggerCustomerLeft(this);
                DespawnCustomer();
                yield break;
            }

            assignedTable = foundTable;
            assignedChair = foundTable.GetFirstAvailableChair();
            if (assignedChair != null) assignedChair.SetOccupied(true);
            assignedTable.ReserveForCustomer(this);

            // 2. Walk to Table
            currentState = CustomerState.WalkingToTable;
            Vector2Int chairGrid = assignedChair != null ? assignedChair.gridPosition : assignedTable.gridPosition;
            bool reachedChair = false;
            yield return StartCoroutine(WalkToRoutine(chairGrid, success => reachedChair = success));

            if (!reachedChair)
            {
                // REGLA CRÍTICA FASE 7.0.2: Si no hay camino a la mesa, NUNCA teletransportar.
                // Liberación atómica de la reserva antes de anular referencias locales.
                Debug.LogWarning($"[CustomerController] No se pudo alcanzar la mesa en {chairGrid}. Cancelando reserva de mesa de forma segura.");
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

                yield return StartCoroutine(WalkToRoutine(exitGridPos, null));
                GameEvents.TriggerCustomerLeft(this);
                DespawnCustomer();
                yield break;
            }

            // The seated state is non-simulated so a chair collider does not eject the diner.
            Rigidbody2D seatedBody = GetComponent<Rigidbody2D>();
            if (seatedBody != null)
            {
                seatedBody.bodyType = RigidbodyType2D.Kinematic;
                seatedBody.simulated = true;
                seatedBody.linearVelocity = Vector2.zero;
            }
            CircleCollider2D seatedCol = GetComponent<CircleCollider2D>();
            if (seatedCol != null) seatedCol.isTrigger = true;
            if (assignedChair != null) transform.position = assignedChair.GetSitPosition();
            yield return StartCoroutine(PlaySitAnimationForAssignedChair());
            assignedTable.CustomerSeated(this);

            yield return StartCoroutine(OrderAndEatRoutine(isParty: false));
        }

        public void AssignPartySeat(Table table, Chair chair)
        {
            isPartyMember = true;
            assignedTable = table;
            assignedChair = chair;
            currentState = CustomerState.WalkingToTable;
            StartCoroutine(PartySeatRoutine(chair));
        }

        private IEnumerator PartySeatRoutine(Chair chair)
        {
            Vector2Int chairGrid = chair != null ? chair.gridPosition : assignedTable.gridPosition;
            bool reached = false;
            yield return StartCoroutine(WalkToRoutine(chairGrid, success => reached = success));

            if (!reached)
            {
                if (partyController != null) partyController.DisbandPartyAndLeave();
                yield break;
            }

            Rigidbody2D partyBody = GetComponent<Rigidbody2D>();
            if (partyBody != null) partyBody.simulated = false;
            if (assignedChair != null) transform.position = assignedChair.GetSitPosition();
            yield return StartCoroutine(PlaySitAnimationForAssignedChair());
            if (partyController != null) partyController.NotifyMemberSeated(this);

            yield return StartCoroutine(OrderAndEatRoutine(isParty: true));
        }

        private IEnumerator OrderAndEatRoutine(bool isParty)
        {
            // 3. Deciding Order
            currentState = CustomerState.DecidingOrder;
            // El cliente ya está sentado: Talk mantiene la pose de espera viva
            // durante la decisión, la toma de comanda y la espera del plato.
            extendedAnimationPlayer?.PlayLoop(CharacterExtendedAction.Talk, seatedDirection);
            EnsureOrderBubbleVisual();
            if (orderBubble != null)
            {
                orderBubble.SetActive(true);
                if (orderIconRenderer != null) orderIconRenderer.enabled = false;
                if (patienceBar != null) patienceBar.SetActive(false);
            }
            yield return new WaitForSeconds(2.0f);

            if (!isParty && TryPresentContextualDialogue(CustomerDialogueEvent.Arrival, null, out string arrivalDialogue))
            {
                // V8 devuelve texto vacío cuando su cola tomó el control. Hay que
                // esperar ese turno antes de cambiar a WaitingForOrderTaking; de
                // lo contrario la validación de estado cancelaría la llegada.
                yield return StartCoroutine(ShowNarrativeOrWaitForV8(arrivalDialogue, 3.0f));
            }

            string pendingStoryOrderDialogue = null;

            // --- INTEGRACIÓN STORY EPISODE SERVICE ---
            // Obtener lista de recetas candidatas ordenadas por prioridad (igual que SelectDishFromMenu)
            // y buscar episodios activables para cada una. El primer episodio encontrado (mayor prioridad)
            // determina la receta forzada.
            if (StoryEpisodeService.Instance != null && !isParty && customerData != null)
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
                            var episodeRecipe = RecipeManager.Instance?.GetRecipeByID(bestEpisode.recipe.recipe_id);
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
                Debug.LogWarning($"[CustomerController] Plato '{orderedDish.recipeName}' no es ordenable (sin estación activa). Buscando alternativa...");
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
                orderTakingTimer += Time.deltaTime;
                yield return null;
            }

            // Si expiró el tiempo sin tomarse la comanda, auto-confirmar como respaldo de accesibilidad (G10)
            if (!orderTaken && currentState == CustomerState.WaitingForOrderTaking)
            {
                ConfirmOrderTaken(null, isAutoTimeout: true);
            }

            if (assignedTable != null)
            {
                assignedTable.RegisterDinerOrder(this, orderedDish);
            }

            // 4. Waiting for Food
            maxPatience = ComputePatienceForRecipe(
                customerData != null ? customerData.basePatienceSeconds : 60f,
                orderedDish != null ? orderedDish.cookTimeSeconds : 0f,
                serviceBufferSeconds);
            currentPatience = Mathf.Max(0f, maxPatience);
            patienceTimeoutHandled = false;
            currentState = CustomerState.WaitingForFood;
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", true);
            RefreshOrderBubblePresentation();
            if (orderBubble != null) orderBubble.SetActive(true);
            if (patienceBar != null) patienceBar.SetActive(true);
            if (!isParty && !attendedByWorker && HasPlayerFocus && TryPresentContextualDialogue(CustomerDialogueEvent.Order, pendingStoryOrderDialogue, out string orderDialogue))
            {
                yield return StartCoroutine(ShowNarrativeOrWaitForV8(orderDialogue, 3.5f));
            }
            PublishOrderEventOnce();
            idleDialogueTimer = 0f;
            idleDialogueConsidered = false;

            float previousPatienceRatio = 1f;
            
            while (currentState == CustomerState.WaitingForFood)
            {
                if (AdvancePatience(Time.deltaTime))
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
                    if (animator != null && animator.enabled) animator.SetBool("IsThinking", false);
                    int repPenalty = (customerData != null) ? customerData.reputationPenalty : 2;
                    if (EconomyManager.Instance != null)
                    {
                        EconomyManager.Instance.ModifyReputation(-repPenalty);
                    }
                    FloatingTextManager.Instance?.ShowReputation(-repPenalty, transform.position + Vector3.up * 0.4f);
                    FloatingTextManager.Instance?.ShowWarning("¡Paciencia agotada!", transform.position + Vector3.up * 0.7f);

                    GameEvents.TriggerCustomerServed(this, false);
                    if (isParty && partyController != null) partyController.DisbandPartyAndLeave();
                    else yield return StartCoroutine(LeaveRestaurantRoutine());
                    yield break;
                }

                float patienceRatio = maxPatience > 0f ? currentPatience / maxPatience : 0f;
                if (!isParty && CustomerOrderDialoguePresenter.Shared.TryReservePatienceEvent(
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

                if (!isParty && !idleDialogueConsidered)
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

                previousPatienceRatio = patienceRatio;

                yield return null;
            }

            // 5. Eating
            currentState = CustomerState.Eating;
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", false);
            extendedAnimationPlayer?.PlayLoop(CharacterExtendedAction.Eat, seatedDirection);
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

            // Tras comer vuelve a la pose sentada conversacional mientras paga
            // y se despide; Eat dejó de estar activo.
            extendedAnimationPlayer?.PlayLoop(CharacterExtendedAction.Talk, seatedDirection);

            // 6. Paying
            currentState = CustomerState.Paying;
            if (!TryBeginPayment()) yield break;
            int payAmount = orderedDish != null ? orderedDish.sellPrice : 15;
            int tip = 0;

            float satisfactionRatio = currentPatience / maxPatience;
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
            if (manualOrderBonus)
            {
                int manualTip = Mathf.RoundToInt(payAmount * 0.10f);
                tip += manualTip;
                FloatingTextManager.Instance?.ShowSuccess($"+{ChileanCurrency.Format(manualTip)} Bono atención personalizada", transform.position + Vector3.up * 1.4f);
            }

            // Bono de satisfacción por Aderezo Artesanal / Mayonesa Casera
            DishInstance dishForBonus = personalDish != null ? personalDish : (assignedTable != null ? assignedTable.GetDishForCustomer(this) : null);
            if (dishForBonus != null && dishForBonus.appliedDressing != null)
            {
                int dressingTip = Mathf.RoundToInt(payAmount * dishForBonus.dressingTipBonus);
                tip += dressingTip;
                FloatingTextManager.Instance?.Show($"+{ChileanCurrency.Format(dressingTip)} ¡{dishForBonus.appliedDressing.ingredientName}!", transform.position + Vector3.up * 1.0f, Color.yellow);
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
            if (orderedDish != null && orderedDish.recipeID.Contains("roscas") && satisfactionRatio > 0.5f)
            {
                int roscasBonus = Mathf.RoundToInt(payAmount * 0.20f);
                tip += roscasBonus;
                FloatingTextManager.Instance?.Show($"+{ChileanCurrency.Format(roscasBonus)} ¡Roscas Esponjosas!", transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.4f));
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
                FloatingTextManager.Instance?.ShowSuccess(
                    "♫ ¡Le gustó la música! +" + ChileanCurrency.Format(musicTip),
                    transform.position + Vector3.up * 1.8f);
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

            if (EconomyManager.Instance != null)
            {
                // Desglose contable para balance y auditoría
                int baseDish = payAmount;
                int regularTip = tip - musicTip;
                int musTip = musicTip;
                int otherBonus = totalGold - (baseDish + regularTip + musTip);
                string sourceId = characterAppearance != null ? characterAppearance.characterID : (customerData != null ? customerData.customerID : "");

                EconomyManager.Instance.RecordServiceIncome(baseDish, regularTip, musTip, otherBonus, sourceId);
                if (orderedDish != null)
                {
                    EconomyManager.Instance.AddExperience(orderedDish.experienceReward + masteryXPBonus);
                }

                EconomyManager.Instance.ModifyReputation(repReward);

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

            FloatingTextManager.Instance?.ShowGold(totalGold, transform.position + Vector3.up * 0.4f);
            FloatingTextManager.Instance?.ShowReputation(repReward, transform.position + Vector3.up * 0.7f);

            GameEvents.TriggerCustomerServed(this, true);
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);

            // 7. Leaving
            // Despedida V8 sólo para cliente solo y sólo después del pago real.
            // Si la burbuja ya tomó el control, esperar a que termine antes de
            // iniciar la salida; si no hay perfil, cae al presentador anterior.
            if (!isParty && TryPresentContextualDialogue(CustomerDialogueEvent.Farewell, null,
                    out string farewellDialogue))
            {
                yield return StartCoroutine(ShowNarrativeOrWaitForV8(farewellDialogue, 2.5f));
            }

            // Celebración de pie antes de salir: Jump usa los frames de cuerpo
            // completo y solo se reproduce si el servicio fue satisfactorio.
            if (satisfactionRatio > 0.6f &&
                extendedAnimationPlayer != null && extendedAnimationPlayer.IsAvailable)
            {
                yield return extendedAnimationPlayer.PlayOneShot(
                    CharacterExtendedAction.Jump, seatedDirection, holdLastFrame: false);
            }

            // LeaveRestaurantRoutine must observe Paying before changing state to mark the table dirty.
            if (isParty && partyController != null)
            {
                partyController.NotifyMemberFinishedEating(this);
            }
            yield return StartCoroutine(LeaveRestaurantRoutine());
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
                currentPatience = Mathf.Max(0f, currentPatience - scaledDeltaTime * miracleMult * phaseMult);
            }
            if (currentPatience > 0f) return false;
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

        private void EnsureCustomerSessionId()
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
                V8ConversationCoordinator.GetExistingInstance()?.CancelForOwner(this);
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
            bool v8Supported = !isParty && !attendedByWorker && HasPlayerFocus &&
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
                characterAppearance != null ? characterAppearance.characterID : string.Empty,
                out dialogue);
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
                        if (member != null && member != this && member.orderedDish != null)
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
            RecipeManager.Instance?.RecordTableOrder(dish.recipeID);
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
                    if (dish != null && dish.isCooked && !dish.isReserved && recipes.IsRecipeOrderable(dish.recipeData))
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
                    if (dish != null && dish.isCooked && !dish.isReserved && recipes.IsRecipeOrderable(dish.recipeData))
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

            // Usar el TextMesh de nombre del cliente o crear uno temporal para el diálogo narrativo
            TextMesh narrativeText = null;
            Transform narrativeTransform = orderBubble.transform.Find("NarrativeDialogueText");
            if (narrativeTransform == null)
            {
                GameObject textGO = new GameObject("NarrativeDialogueText");
                textGO.transform.SetParent(orderBubble.transform, false);
                narrativeTransform = textGO.transform;
            }
            narrativeText = narrativeTransform.GetComponent<TextMesh>();
            if (narrativeText == null)
            {
                narrativeText = narrativeTransform.gameObject.AddComponent<TextMesh>();
            }
            narrativeText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            narrativeText.fontSize = 32;
            narrativeText.characterSize = 0.06f;
            narrativeText.fontStyle = FontStyle.Normal;
            narrativeText.alignment = TextAlignment.Center;
            narrativeText.anchor = TextAnchor.MiddleCenter;
            narrativeText.color = new Color(0.15f, 0.1f, 0.05f);
            narrativeText.richText = true;
            narrativeText.text = dialogueText;

            MeshRenderer meshRenderer = narrativeTransform.GetComponent<MeshRenderer>();
            if (meshRenderer != null)
            {
                ConfigureBubbleRenderer(meshRenderer, 26);
            }
            narrativeTransform.localPosition = new Vector3(0f, 1.80f, 0f);

            // Ocultar icono de pedido y mostrar solo el texto narrativo
            if (orderIconRenderer != null) orderIconRenderer.enabled = false;
            if (patienceBar != null) patienceBar.SetActive(false);
            if (customerNameText != null) customerNameText.gameObject.SetActive(false);
            if (recipeNameText != null) recipeNameText.gameObject.SetActive(false);

            orderBubble.SetActive(true);

            float timer = 0f;
            while (timer < duration)
            {
                timer += Time.deltaTime;
                yield return null;
            }

            // Restaurar UI normal
            isDialogueActive = false;
            if (narrativeTransform != null) narrativeTransform.gameObject.SetActive(false);
            if (customerNameText != null) customerNameText.gameObject.SetActive(true);
            if (recipeNameText != null) recipeNameText.gameObject.SetActive(true);
        }

        public bool ReceiveDish(DishInstance dish)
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

            personalDish = dish;

            if (assignedTable != null)
            {
                assignedTable.PlaceDish(dish, this);
            }
            else
            {
                dish.transform.SetParent(transform);
                dish.transform.localPosition = new Vector3(0f, 0.2f, 0f);
                dish.motionAnimator?.RecalibrateOrigin(dish.transform.localPosition);
                dish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.OnTable);
                dish.TriggerServeBounce(0.12f, 0.32f);
            }
            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            currentState = CustomerState.Eating;

            string storySuccessDialogue = GetStoryDialogue(CustomerDialogueEvent.Served);
            if (!string.IsNullOrEmpty(currentEpisodeOrderId) && StoryEpisodeService.Instance != null)
            {
                StoryEpisodeService.Instance.CompleteByOrderId(currentEpisodeOrderId, true);
            }

            if (!isParty && !attendedByWorker && HasPlayerFocus && TryPresentContextualDialogue(CustomerDialogueEvent.Served, storySuccessDialogue, out string successDialogue))
            {
                StartCoroutine(ShowNarrativeDialogue(successDialogue, 3.0f));
            }

            currentEpisodeOrderId = null;
            currentEpisodeStoryId = null;

            return true;
        }

        public void LeaveRestaurant()
        {
            StopAllCoroutines();
            StartCoroutine(LeaveRestaurantRoutine());
        }

        private bool orderTaken = false;
        private bool manualOrderBonus = false;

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
            currentState = CustomerState.WaitingForFood;

            if (isAutoTimeout)
            {
                manualOrderBonus = false;
                FloatingTextManager.Instance?.Show($"📝 Comanda auto-confirmada: {orderedDish?.recipeName}", transform.position + Vector3.up * 1.0f, Color.white);
            }
            else if (worker != null)
            {
                manualOrderBonus = false;
                attendedByWorker = true;
                string wName = (worker.workerData != null && !string.IsNullOrEmpty(worker.workerData.workerName)) ? worker.workerData.workerName : "Ayudante";
                FloatingTextManager.Instance?.ShowSuccess($"📝 Comanda tomada por {wName}: {orderedDish?.recipeName}", transform.position + Vector3.up * 1.0f);
            }
            else
            {
                // G10: Jugador tomó la comanda a mano -> Bono de propina
                manualOrderBonus = true;
                attendedByWorker = false;
                SetPlayerFocus(20f);
                FloatingTextManager.Instance?.ShowSuccess($"📝 ¡Comanda tomada a mano!: {orderedDish?.recipeName} (+10% propina bonus)", transform.position + Vector3.up * 1.0f);
            }

            VillaDelChef.Managers.AudioManager.Instance?.PlayCoin();
            GameEvents.TriggerOrderTaken(this, assignedTable, orderedDish);
            return true;
        }

        private IEnumerator LeaveRestaurantRoutine()
        {
            bool hadEaten = (currentState == CustomerState.Paying || currentState == CustomerState.Eating);
            bool abandonedOrder = !hadEaten && currentState == CustomerState.WaitingForFood && orderedDish != null;
            string storyFailureDialogue = abandonedOrder
                ? GetStoryDialogue(CustomerDialogueEvent.LeavingAngry)
                : string.Empty;
            currentState = CustomerState.Leaving;
            CircleCollider2D leavingCol = GetComponent<CircleCollider2D>();
            if (leavingCol != null) leavingCol.isTrigger = false;
            extendedAnimationPlayer?.StopAndRestoreAnimator();
            if (characterRenderer != null)
            {
                int depthOrder = Mathf.RoundToInt(-transform.position.y * 10f) + 10;
                characterRenderer.sortingOrder = Mathf.Max(6, depthOrder);
            }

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

            currentEpisodeOrderId = null;
            currentEpisodeStoryId = null;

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
                    if (partyController != null)
                    {
                        partyController.NotifyMemberFinishedEating(this);
                    }
                    // CustomerPartyController gestiona el estado Dirty cuando todos los miembros terminen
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
                ReleaseTableReference();
            }

            bool reachedExit = false;
            yield return StartCoroutine(WalkToRoutine(exitGridPos, success => reachedExit = success));
            if (!reachedExit)
            {
                Debug.LogWarning("[CustomerController] No se pudo alcanzar la salida transitando. Despawn seguro sin teletransporte visual.");
            }

            GameEvents.TriggerCustomerLeft(this);
            DespawnCustomer();
        }

        public void DespawnCustomer()
        {
            extendedAnimationPlayer?.StopAndRestoreAnimator();
            StopAllCoroutines();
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
            if (extendedAnimationPlayer == null || !extendedAnimationPlayer.IsAvailable)
                yield break;
            yield return extendedAnimationPlayer.PlayOneShot(
                CharacterExtendedAction.Sit, seatedDirection, holdLastFrame: true);
        }

        public void UpdateSeatedSortingOrder()
        {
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
            feet.isTrigger = false;
        }

        private IEnumerator WalkToRoutine(Vector2Int targetGrid, System.Action<bool> onComplete = null)
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) { onComplete?.Invoke(false); yield break; }
            EnsureNavigationPhysics();
            Rigidbody2D rigidbody = GetComponent<Rigidbody2D>();
            rigidbody.simulated = true;
            int replans = 0;
            bool succeeded = false;
            while (replans <= 3)
            {
                Vector2Int start = grid.WorldToGrid(transform.position);
                currentPath = GridPathfinding.FindPath(start, targetGrid);
                if (currentPath == null) break;
                if (currentPath.Count == 0) { succeeded = true; break; }

                bool blocked = false;
                currentPathIndex = 0;
                while (currentPathIndex < currentPath.Count)
                {
                    Vector2Int cell = currentPath[currentPathIndex];
                    if (!grid.IsWalkable(cell.x, cell.y)) { blocked = true; break; }
                    Vector2 destination = grid.GridToWorld(cell);
                    float stalledFor = 0f;
                    Vector2 previousPosition = rigidbody.position;
                    while (Vector2.Distance(rigidbody.position, destination) > 0.10f)
                    {
                        if (!grid.IsWalkable(cell.x, cell.y)) { blocked = true; break; }
                        Vector2 direction = (destination - rigidbody.position).normalized;
                        if (animator != null && animator.enabled)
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
                        yield return new WaitForFixedUpdate();
                        if (Vector2.Distance(previousPosition, rigidbody.position) < 0.003f)
                            stalledFor += Time.fixedDeltaTime;
                        else stalledFor = 0f;
                        previousPosition = rigidbody.position;
                        if (stalledFor >= 1.5f)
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
                if (!blocked) { succeeded = true; break; }
                replans++;
                // Let transient characters move away; never pass through a collider.
                yield return new WaitForSeconds(0.3f);
            }
            if (animator != null && animator.enabled) animator.SetFloat("Speed", 0f);
            if (!succeeded)
                Debug.LogWarning($"[CustomerController] Ruta física bloqueada hasta {targetGrid}; reservas serán liberadas sin teletransporte.");
            onComplete?.Invoke(succeeded);
        }

        private Table FindAvailableTable()
        {
            return CustomerPartyController.FindBestTableForParty(1);
        }

        private static readonly Collider2D[] _stallOverlapBuffer = new Collider2D[16];
        private Sprite _lastCalibratedSprite;

        private void LateUpdate()
        {
            if (characterRenderer != null && characterRenderer.sprite != null)
            {
                if (characterRenderer.sprite != _lastCalibratedSprite)
                {
                    _lastCalibratedSprite = characterRenderer.sprite;
                    CalibrateScale();
                }
                if (currentState == CustomerState.Entering ||
                    currentState == CustomerState.WalkingToTable ||
                    currentState == CustomerState.Leaving)
                {
                    int depthOrder = Mathf.RoundToInt(-transform.position.y * 10f) + 10;
                    characterRenderer.sortingOrder = Mathf.Max(6, depthOrder);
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
