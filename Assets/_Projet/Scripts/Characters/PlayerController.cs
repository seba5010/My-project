using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Interaction;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Control del protagonista en PC (WASD/Flechas) y móvil.
    /// Maneja físicas 2D (Rigidbody2D + Collider en los pies), límites del restaurante,
    /// sincronización con BlendTrees del Animator (MoveX, MoveY, Speed) y cámara de seguimiento.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerController : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool warnedLegacyAxes;
#endif

        public static PlayerController Instance { get; private set; }

        [Header("Movement Settings")]
        public float moveSpeed = 4.2f;
        [SerializeField, Min(0.1f)] private float velocidadExterior = 7f;
        [SerializeField, Min(0.1f)] private float aceleracionExterior = 42f;
        private bool enVicuna;
        private float velocidadActual;

        public float VelocidadParaEscena(string escena) =>
            escena == NPC.ShopTransitionManager.CitySceneName ? velocidadExterior : moveSpeed;

        /// <summary>
        /// L3-07: velocidad de movimiento con el multiplicador del Milagro activo
        /// (incluye la fatiga breve ×0,85). Sin gestor devuelve la velocidad base.
        /// </summary>
        public static float ApplyMiracleMoveMultiplier(float baseSpeed, VillaDelChef.Managers.MiracleManager miracleManager)
        {
            if (miracleManager == null) return baseSpeed;
            return baseSpeed * miracleManager.GetActiveMultiplier("movespeed");
        }
        public Vector2 walkBoundsMin = new Vector2(-13.5f, -21.5f);
        public Vector2 walkBoundsMax = new Vector2(73.5f, 41.5f);
        private bool limitesPropios;

        /// <summary>
        /// Fija límites de caminata propios (p. ej. interiores) para que Start() no los sobrescriba.
        /// </summary>
        public void FijarLimitesCaminata(Vector2 min, Vector2 max)
        {
            walkBoundsMin = min;
            walkBoundsMax = max;
            limitesPropios = true;
        }

        [Header("Components")]
        [SerializeField] private Rigidbody2D rb;
        [SerializeField] private CircleCollider2D feetCollider;
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Animator animator;
        [SerializeField] private CharacterAppearanceController appearanceController;

        private Vector2 moveInput;
        public Vector2 touchMoveInput = Vector2.zero;
        private Vector2 lastFacingDir = Vector2.down;
        private bool isMoving;
        [Header("Narrative Attitude")]
        [Tooltip("La atitud narrativa actual del jugador que afecta todo el diálogo")]
        public NarrativeAttitude playerAttitude = NarrativeAttitude.Pragmatico;

        public bool IsMoving => isMoving;
        public Vector2 MoveInput => moveInput;
        public Vector2 FacingDirection => lastFacingDir;
        public CharacterMiracleAura MiracleAura => GetComponent<CharacterMiracleAura>();

        public void SetTouchInput(Vector2 dir)
        {
            touchMoveInput = Vector2.ClampMagnitude(dir, 1f);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance == null || Instance.gameObject == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(this);
                return;
            }

            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();
            if (appearanceController == null) appearanceController = GetComponent<CharacterAppearanceController>();
            CharacterContactShadow.Ensure(gameObject, spriteRenderer);
            CharacterMiracleAura.Ensure(gameObject, spriteRenderer);

            if (GetComponent<VillaDelChef.Cooking.KitchenActor>() == null) gameObject.AddComponent<VillaDelChef.Cooking.KitchenActor>();

            // Configurar Rigidbody2D para movimiento top-down suave sin rotación física
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            // Collider elíptico en los pies para deslizarse contra muebles y paredes
            if (feetCollider == null) feetCollider = GetComponent<CircleCollider2D>();
            if (feetCollider == null) feetCollider = gameObject.AddComponent<CircleCollider2D>();
            feetCollider.radius = 0.28f;
            feetCollider.offset = new Vector2(0f, -0.20f);
            IgnoreWorkerCollisions();
        }

        private void IgnoreWorkerCollisions()
        {
            if (feetCollider == null || !feetCollider.isActiveAndEnabled) return;
            var workerManager = Managers.WorkerManager.Instance;
            if (workerManager == null || workerManager.activeWorkers == null) return;
            for (int i = 0; i < workerManager.activeWorkers.Count; i++)
            {
                var worker = workerManager.activeWorkers[i];
                if (worker == null) continue;
                foreach (var col in worker.GetComponentsInChildren<Collider2D>())
                {
                    if (col != null && col.isActiveAndEnabled && col != feetCollider && !col.isTrigger)
                        Physics2D.IgnoreCollision(feetCollider, col, true);
                }
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) touchMoveInput = Vector2.zero;
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) touchMoveInput = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void Start()
        {
            // 1. Cargar y proyectar dinámicamente la identidad del protagonista elegido por el jugador
            ApplySelectedCharacterFromSave();

            // Garantizar que los límites de movimiento cubran toda la Plaza y el mundo de Vicuña
            enVicuna = gameObject.scene.name == NPC.ShopTransitionManager.CitySceneName;
            if (!limitesPropios)
            {
                if (enVicuna && CameraController2D.TryGetCityBounds(out Rect zona))
                {
                    // Reservar espacio para el radio y el desplazamiento de los pies.
                    walkBoundsMin = zona.min + Vector2.one * 0.5f;
                    walkBoundsMax = zona.max - Vector2.one * 0.5f;
                }
                else if (walkBoundsMax.x < 70f)
                {
                    walkBoundsMin = new Vector2(-13.5f, -21.5f);
                    walkBoundsMax = new Vector2(73.5f, 41.5f);
                }
            }

            // 2. Registrar como objetivo primario para la cámara y centrar de inmediato
            if (CameraController2D.Instance != null)
            {
                CameraController2D.Instance.SetTarget(transform, snapImmediately: true);
            }

            // 3. Inicializar animación en reposo mirando hacia el sur (Idle_Down)
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetFloat("MoveX", 0f);
                animator.SetFloat("MoveY", -1f);
            }

            if (appearanceController != null)
            {
                appearanceController.CalibrateWorldScale();
            }
            RecalibrateFeetCollider();
            IgnoreWorkerCollisions();
        }

        public void RecalibrateFeetCollider()
        {
            if (feetCollider == null) feetCollider = GetComponent<CircleCollider2D>();
            if (feetCollider != null)
            {
                float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
                feetCollider.radius = 0.28f / scale;
                feetCollider.offset = new Vector2(0f, -0.20f / scale);
            }
        }

        /// <summary>
        /// Resuelve el atuendo persistido del personaje elegido desde SaveData.
        /// El protagonista NUNCA es fijo: se resuelve dinámicamente según la elección del usuario (Fase 7).
        /// </summary>
        public static CharacterOutfit ResolveSavedOutfit(SaveData save)
        {
            return save != null ? save.selectedChefOutfit : CharacterOutfit.ChefBlack;
        }

        /// <summary>Aplica al avatar la identidad, el sprite y el Animator guardados.</summary>
        public void ApplySelectedCharacterFromSave()
        {
            if (appearanceController == null)
            {
                appearanceController = GetComponent<CharacterAppearanceController>();
            }

            string playerCharID = "";
            CharacterOutfit outfit = CharacterOutfit.ChefBlack;

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                var save = SaveManager.Instance.SaveData;
                if (!string.IsNullOrEmpty(save.selectedPlayerCharacterID))
                {
                    playerCharID = save.selectedPlayerCharacterID;
                }
                // CharacterOutfit.Normal es un valor guardado valido, especialmente para los
                // Friends que solo tienen vestuario de calle. No sustituirlo por ChefBlack.
                outfit = ResolveSavedOutfit(save);
            }

            CharacterSO characterSO = null;
            if (!string.IsNullOrEmpty(playerCharID))
            {
                characterSO = CharacterCatalog.Load(playerCharID);
            }

            // Fallback dinámico si no hay guardado previo: seleccionar el primer personaje elegible sin fijar uno forzado
            if (characterSO == null)
            {
                var playerIds = CharacterCatalog.GetIds(CharacterFilter.Player);
                string fallbackId = playerIds.Count > 0 ? playerIds[0] : null;
                if (string.IsNullOrEmpty(fallbackId))
                {
                    var allIds = CharacterCatalog.GetIds(CharacterFilter.All);
                    if (allIds.Count > 0) fallbackId = allIds[0];
                }

                if (!string.IsNullOrEmpty(fallbackId))
                {
                    characterSO = CharacterCatalog.Load(fallbackId);
                    if (characterSO != null && SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
                    {
                        SaveManager.Instance.SaveData.selectedPlayerCharacterID = characterSO.characterID;
                    }
                }
            }

            if (characterSO != null && appearanceController != null)
            {
                appearanceController.ApplyCharacter(characterSO, outfit);
                Debug.Log($"[PlayerController] Protagonista dinámico aplicado: '{characterSO.displayName}' ({characterSO.characterID}) con atuendo {outfit}.");
            }

            if (animator == null) animator = GetComponent<Animator>();
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetFloat("MoveX", 0f);
                animator.SetFloat("MoveY", -1f);
                try
                {
                    animator.Rebind();
                    animator.Update(0f);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[PlayerController] Fallo al reiniciar y evaluar el Animator del jugador: {ex.Message}");
                }
            }
        }

        public const float StickDeadzone = 0.2f;

        /// <summary>
        /// Aplica zona muerta radial al stick analógico y reescala el rango útil para evitar deriva.
        /// </summary>
        public static Vector2 ApplyStickDeadzone(Vector2 stick, float deadzone = StickDeadzone)
        {
            float mag = stick.magnitude;
            if (mag <= deadzone) return Vector2.zero;
            float scaled = Mathf.Clamp01((mag - deadzone) / Mathf.Max(0.0001f, 1f - deadzone));
            return (stick / mag) * scaled;
        }

        private void OnEnable()
        {
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.InputSystem.onDeviceChange -= HandleInputDeviceChange;
            UnityEngine.InputSystem.InputSystem.onDeviceChange += HandleInputDeviceChange;
#endif
        }

        private void OnDisable()
        {
#if ENABLE_INPUT_SYSTEM
            UnityEngine.InputSystem.InputSystem.onDeviceChange -= HandleInputDeviceChange;
#endif
            ResetMovementInputState();
        }

        private void ResetMovementInputState()
        {
            moveInput = Vector2.zero;
            touchMoveInput = Vector2.zero;
            velocidadActual = 0f;
            isMoving = false;
        }

#if ENABLE_INPUT_SYSTEM
        private void HandleInputDeviceChange(UnityEngine.InputSystem.InputDevice device, UnityEngine.InputSystem.InputDeviceChange change)
        {
            if (this == null) return;
            if (device is UnityEngine.InputSystem.Gamepad &&
                (change == UnityEngine.InputSystem.InputDeviceChange.Disconnected ||
                 change == UnityEngine.InputSystem.InputDeviceChange.Removed))
            {
                ResetMovementInputState();
                UpdateAnimation(Vector2.zero);
            }
        }
#endif

        private void Update()
        {
            // Botón Y del gamepad: abre y cierra el teléfono incluso cuando el teléfono ya bloquea el mundo.
            if (UIInputFocusGuard.IsGamepadNorthPressed() &&
                !UIInputFocusGuard.IsTextInputFocused &&
                !UIInputFocusGuard.KitchenBlocksInput &&
                !UIInputFocusGuard.IsModalBlockingWorld &&
                Time.timeScale > 0f &&
                VillaDelChef.UI.PhoneUIController.Instance != null)
            {
                VillaDelChef.UI.PhoneUIController.Instance.TogglePhone();
            }

            if (UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                ResetMovementInputState();
                UpdateAnimation(moveInput);
                return;
            }

            ReadMovementInput();
            UpdateAnimation(moveInput);

            var build = Building.BuildManager.Instance;
            if (build != null && build.isBuildMode && build.HasSelection && !TutorialUI.ConsumesWorldSubmit)
            {
                bool place = Input.GetKeyDown(KeyCode.JoystickButton0);
#if ENABLE_INPUT_SYSTEM
                place |= UnityEngine.InputSystem.Gamepad.current?.buttonSouth.wasPressedThisFrame == true;
#endif
                if (place)
                {
                    build.SubmitPlacement();
                    return;
                }
            }

            // Teclas de atajo de interacción rápida en PC (E o Enter) y Gamepad (Botón A / Botón 0),
            // combinadas en una sola comprobación para evitar doble interacción en el mismo frame.
            bool submitAllowed = !VillaDelChef.UI.TutorialUI.ConsumesWorldSubmit;
            bool interactPressed = Input.GetKeyDown(KeyCode.E) ||
                ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0)) && submitAllowed);
#if ENABLE_INPUT_SYSTEM
            if (submitAllowed && UnityEngine.InputSystem.Gamepad.current?.buttonSouth.wasPressedThisFrame == true)
            {
                interactPressed = true;
            }
#endif
            if (interactPressed)
            {
                TryInteractWithNearby();
            }
        }

        private void FixedUpdate()
        {
            MoveCharacter();
        }

        /// <summary>
        /// Orden de dibujo por profundidad según la posición Y de los pies.
        /// Debe usarse en todos los personajes que caminan entre muebles.
        /// </summary>
        public static int GetDepthSortingOrder(float worldY)
        {
            return Mathf.Max(6, Mathf.RoundToInt(-worldY * 10f) + 10);
        }

        private void LateUpdate()
        {
            // Sorting dinámico basado en la posición vertical para respetar profundidad frente a mesas y estaciones
            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = GetDepthSortingOrder(transform.position.y);
            }
        }

        private void ReadMovementInput()
        {
            float h = 0f;
            float v = 0f;

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current != null)
            {
                var kb = UnityEngine.InputSystem.Keyboard.current;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) v += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) v -= 1f;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) h -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) h += 1f;
            }

            if (UnityEngine.InputSystem.Gamepad.current != null)
            {
                var pad = UnityEngine.InputSystem.Gamepad.current;
                Vector2 stick = ApplyStickDeadzone(pad.leftStick.ReadValue());
                h += stick.x;
                v += stick.y;

                Vector2 dpad = pad.dpad.ReadValue();
                if (dpad.sqrMagnitude > 0.04f)
                {
                    h += dpad.x;
                    v += dpad.y;
                }
            }
#endif

            try
            {
                Vector2 legacyAxis = ApplyStickDeadzone(new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")));
                h += legacyAxis.x;
                v += legacyAxis.y;
            }
            catch (System.Exception)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                if (!warnedLegacyAxes)
                {
                    warnedLegacyAxes = true;
                    Debug.LogWarning("[PlayerController] No se pudieron leer los ejes legacy Horizontal y Vertical.");
                }
#endif
            }

            if (touchMoveInput.sqrMagnitude > 0.01f)
            {
                h = touchMoveInput.x;
                v = touchMoveInput.y;
            }

            h = Mathf.Clamp(h, -1f, 1f);
            v = Mathf.Clamp(v, -1f, 1f);

            moveInput = new Vector2(h, v);
            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            isMoving = moveInput.sqrMagnitude > 0.01f;
            if (!isMoving)
            {
                moveInput = Vector2.zero;
            }

            // Si el jugador pulsa teclas para moverse, la cámara reanuda el seguimiento suave automáticamente
            if (isMoving && CameraController2D.Instance != null && !CameraController2D.Instance.isFollowing)
            {
                CameraController2D.Instance.ResumeFollowing();
            }
        }

        private void MoveCharacter()
        {
            float velocidad = moveSpeed;
            if (enVicuna)
            {
                // Acelerar al caminar y detenerse sin derrape al soltar el control.
                velocidadActual = moveInput == Vector2.zero ? 0f :
                    Mathf.MoveTowards(velocidadActual, VelocidadParaEscena(gameObject.scene.name),
                        aceleracionExterior * Time.fixedDeltaTime);
                velocidad = velocidadActual;
            }
            // L3-07: el Milagro activo acelera (o la fatiga breve frena) al chef.
            velocidad = ApplyMiracleMoveMultiplier(velocidad, VillaDelChef.Managers.MiracleManager.Instance);
            if (rb != null)
            {
                Vector2 targetPos = rb.position + moveInput * (velocidad * Time.fixedDeltaTime);
                targetPos.x = Mathf.Clamp(targetPos.x, walkBoundsMin.x, walkBoundsMax.x);
                targetPos.y = Mathf.Clamp(targetPos.y, walkBoundsMin.y, walkBoundsMax.y);
                rb.MovePosition(targetPos);
            }
            else
            {
                Vector3 targetPos = transform.position + (Vector3)(moveInput * (velocidad * Time.fixedDeltaTime));
                targetPos.x = Mathf.Clamp(targetPos.x, walkBoundsMin.x, walkBoundsMax.x);
                targetPos.y = Mathf.Clamp(targetPos.y, walkBoundsMin.y, walkBoundsMax.y);
                transform.position = targetPos;
            }
        }

        private void UpdateAnimation(Vector2 dir)
        {
            if (animator == null) animator = GetComponent<Animator>();

            if (isMoving)
            {
                // Determinar eje cardinal preponderante (Up, Down, Left, Right)
                float ax = Mathf.Abs(dir.x);
                float ay = Mathf.Abs(dir.y);
                float dirX = (ax >= ay) ? (dir.x > 0 ? 1f : -1f) : 0f;
                float dirY = (ax < ay) ? (dir.y > 0 ? 1f : -1f) : 0f;
                lastFacingDir = new Vector2(dirX, dirY);

                if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                {
                    if (spriteRenderer != null && spriteRenderer.flipX) spriteRenderer.flipX = false;
                    animator.SetFloat("MoveX", dirX);
                    animator.SetFloat("MoveY", dirY);
                    animator.SetFloat("Speed", 1f);
                }
                else if (spriteRenderer != null && Mathf.Abs(dir.x) > 0.05f)
                {
                    spriteRenderer.flipX = dir.x < 0;
                }
            }
            else
            {
                if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
                {
                    if (spriteRenderer != null && spriteRenderer.flipX) spriteRenderer.flipX = false;
                    animator.SetFloat("Speed", 0f);
                    animator.SetFloat("MoveX", lastFacingDir.x);
                    animator.SetFloat("MoveY", lastFacingDir.y);
                }
            }
        }

        private static readonly Collider2D[] _interactOverlapBuffer = new Collider2D[16];

        public void TryInteractWithNearby()
        {
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera) return;
            if (Building.BuildManager.Instance != null && Building.BuildManager.Instance.isBuildMode) return;
            // Radio de interacción de 1.2 unidades alrededor de los pies del personaje
            Vector2 checkPos = (Vector2)transform.position + new Vector2(0f, -0.2f);
            int hitCount = Physics2D.OverlapCircle(checkPos, 1.2f, ContactFilter2D.noFilter, _interactOverlapBuffer);

            IInteractable bestInteractable = null;
            float closestDist = float.MaxValue;

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D hit = _interactOverlapBuffer[i];
                if (hit == null || hit.gameObject == gameObject) continue;
                if (hit.GetComponentInParent<VillaDelChef.NPC.StorefrontCollisionSegment>() != null) continue;

                var interactable = hit.GetComponentInParent<IInteractable>();
                if (interactable != null && interactable.CanInteract)
                {
                    float dist = Vector2.Distance(checkPos, hit.transform.position);
                    if (dist < closestDist)
                    {
                        closestDist = dist;
                        bestInteractable = interactable;
                    }
                }
            }

            if (bestInteractable != null)
            {
                // H-16: reabrir el panel de una estación en preparación (OnInteract solo lo abre en Idle).
                if (!CookStationUI.TryReopenPreparation(bestInteractable as CookingStation)) bestInteractable.Interact();
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position + new Vector3(0f, -0.2f, 0f), 1.2f);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(
                (walkBoundsMin + walkBoundsMax) * 0.5f,
                new Vector3(walkBoundsMax.x - walkBoundsMin.x, walkBoundsMax.y - walkBoundsMin.y, 0f)
            );
        }

        /// <summary>
        /// Aplica el filtro de actitud narrativa al diálogo base.
        /// Fase 5 (localización): si el personaje tiene una línea autoral para la actitud
        /// actual del jugador (CharacterDialogueModifiers.GetAttitudeLine), esa línea
        /// reemplaza el diálogo base en español chileno. Sin línea autoral se conserva el
        /// texto original (los antiguos marcadores de depuración [P]/[C]/[A] se eliminaron).
        /// </summary>
        /// <param name="baseDialogue">El diálogo base sin modificar.</param>
        /// <param name="character">CharacterSO del interlocutor (opcional).</param>
        /// <returns>El diálogo filtrado según la atitud del jugador.</returns>
        public string GetAttitudeAffectedDialogue(string baseDialogue, CharacterSO character = null)
        {
            if (string.IsNullOrEmpty(baseDialogue)) return baseDialogue;

            if (character != null && character.dialogueModifiers != null)
            {
                string attitudeLine = character.dialogueModifiers.GetAttitudeLine(playerAttitude);
                if (!string.IsNullOrEmpty(attitudeLine)) return attitudeLine;
            }

            return baseDialogue;
        }

        /// <summary>
        /// Obtiene el diálogo para un personaje específico, aplicando la línea autoral de la
        /// actitud actual (si existe) y los saludos/despedidas por nivel de relación vivo
        /// (desde QuestManager cuando está disponible; si no, el campo del CharacterSO).
        /// </summary>
        /// <param name="character">El CharacterSO del personaje.</param>
        /// <param name="baseDialogue">El diálogo base sin modificar.</param>
        /// <returns>El diálogo aplicado con atitudes y modificadores del personaje.</returns>
        public string GetCharacterDialogue(CharacterSO character, string baseDialogue)
        {
            if (character == null) return baseDialogue;
            if (string.IsNullOrEmpty(baseDialogue)) return baseDialogue;

            // Línea autoral de la actitud actual (o el texto base si no hay variante)
            string dialogue = GetAttitudeAffectedDialogue(baseDialogue, character);

            // Saludos/despedidas por relación 3/5/8 con el nivel vivo de QuestManager
            if (character.dialogueModifiers != null)
            {
                dialogue = ApplyRelationshipFlavor(dialogue, character.dialogueModifiers, GetLiveRelationshipLevel(character));
            }

            return dialogue;
        }

        /// <summary>
        /// Nivel de relación vivo del personaje: prefiere QuestManager (narrativa de
        /// comerciantes) y cae al campo estático del CharacterSO si no hay gestor.
        /// </summary>
        private static int GetLiveRelationshipLevel(CharacterSO character)
        {
            if (character == null) return 0;

            var questManager = VillaDelChef.Managers.QuestManager.Instance;
            if (questManager != null && !string.IsNullOrEmpty(character.characterID))
            {
                return questManager.GetMerchantRelationship(character.characterID);
            }

            return character.relationshipLevel;
        }

        /// <summary>
        /// Aplica modificadores de relación al diálogo.
        /// </summary>
        /// <param name="dialogue">El diálogo actual.</param>
        /// <param name="relationshipLevel">Nivel de relación (0-10).</param>
        /// <returns>El diálogo con modificadores de relación.</returns>
        private string ApplyRelationshipFlavor(string dialogue, CharacterDialogueModifiers modifiers, int relationshipLevel)
        {
            if (modifiers == null) return dialogue;
            if (relationshipLevel >= 8 && !string.IsNullOrEmpty(modifiers.farewellAtLevel8))
            {
                dialogue = dialogue + " " + modifiers.farewellAtLevel8;
            }
            else if (relationshipLevel >= 5 && !string.IsNullOrEmpty(modifiers.greetingAtLevel5))
            {
                dialogue = modifiers.greetingAtLevel5 + " " + dialogue;
            }
            else if (relationshipLevel >= 3 && !string.IsNullOrEmpty(modifiers.greetingAtLevel3))
            {
                dialogue = dialogue + " " + modifiers.greetingAtLevel3;
            }

            return dialogue;
        }
    }

    /// <summary>
    /// Sombra de contacto compartida por jugador, clientes y ayudantes. Se genera en
    /// runtime para que todos los personajes mantengan el mismo anclaje visual al suelo.
    /// </summary>
    public sealed class CharacterContactShadow : MonoBehaviour
    {
        private const string ShadowName = "ContactShadow";
        private static Sprite cachedShadowSprite;

        public SpriteRenderer ShadowRenderer { get; private set; }

        public static CharacterContactShadow Ensure(GameObject owner, SpriteRenderer characterRenderer)
        {
            if (owner == null) return null;
            CharacterContactShadow component = owner.GetComponent<CharacterContactShadow>();
            if (component == null) component = owner.AddComponent<CharacterContactShadow>();
            component.Build(characterRenderer);
            return component;
        }

        private void Awake()
        {
            Build(GetComponentInChildren<SpriteRenderer>());
        }

        private void Build(SpriteRenderer characterRenderer)
        {
            Transform child = transform.Find(ShadowName);
            if (child == null)
            {
                GameObject shadow = new GameObject(ShadowName);
                shadow.transform.SetParent(transform, false);
                child = shadow.transform;
            }

            child.localPosition = new Vector3(0f, -0.31f, 0f);
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;

            ShadowRenderer = child.GetComponent<SpriteRenderer>();
            if (ShadowRenderer == null) ShadowRenderer = child.gameObject.AddComponent<SpriteRenderer>();
            ShadowRenderer.sprite = GetOrCreateShadowSprite();
            ShadowRenderer.color = new Color(0.10f, 0.07f, 0.05f, 0.42f);
            ShadowRenderer.sortingLayerID = characterRenderer != null ? characterRenderer.sortingLayerID : 0;
            ShadowRenderer.sortingOrder = characterRenderer != null ? characterRenderer.sortingOrder - 1 : -1;
        }

        private static Sprite GetOrCreateShadowSprite()
        {
            if (cachedShadowSprite != null) return cachedShadowSprite;

            const int width = 32;
            const int height = 16;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "character_contact_shadow_runtime",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - center.x) / (width * 0.48f);
                    float ny = (y - center.y) / (height * 0.42f);
                    float distance = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(distance));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply(false, true);
            cachedShadowSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 32f);
            cachedShadowSprite.name = "character_contact_shadow_runtime";
            return cachedShadowSprite;
        }
    }
}
