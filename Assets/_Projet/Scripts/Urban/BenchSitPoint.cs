using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Punto de asiento autónomo para bancas de la Plaza Gabriela Mistral (VDC-L6-04B).
    /// Al sentarse desactiva el control del jugador y congela su cuerpo; al moverse,
    /// interactuar de nuevo o desactivarse la banca, el jugador recupera el movimiento.
    /// Reproduce la animación Extended de sentarse si el personaje la tiene disponible.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Collider2D))]
    public sealed class BenchSitPoint : MonoBehaviour, IInteractable
    {
        [Header("Identidad de la Banca")]
        [SerializeField] private string displayName = "Banca de la Plaza";

        [Header("Asiento")]
        [Tooltip("Transform opcional que marca el punto exacto donde se sienta el personaje. Si está vacío se usa este transform más seatOffset.")]
        [SerializeField] private Transform seatAnchor;
        [SerializeField] private Vector2 seatOffset = Vector2.zero;
        [SerializeField] private CharacterDirection sitDirection = CharacterDirection.Down;
        [Tooltip("Devuelve al jugador a la posición donde estaba de pie al levantarse.")]
        [SerializeField] private bool restorePositionOnStand = true;
        [Tooltip("Umbral mínimo de entrada de movimiento para levantarse.")]
        [SerializeField, Range(0.05f, 0.95f)] private float standInputThreshold = 0.25f;

        private PlayerController seatedPlayer;
        private bool isSeated;
        private int seatedFrame = -1;
        private Vector3 preSitPosition;
        private Coroutine sitAnimationRoutine;
        private CharacterExtendedAnimationPlayer extendedAnimationPlayer;

        public bool IsPlayerSeated => isSeated;
        public PlayerController SeatedPlayer => seatedPlayer;
        public CharacterDirection SitDirection => sitDirection;

        public string InteractionPrompt
        {
            get
            {
                if (isSeated)
                    return "Levantarse de " + displayName + "\n[Tocar]";

                return "Sentarse en " + displayName + "\n[Tocar]";
            }
        }

        public bool CanInteract => true;

        public void Interact()
        {
            if (isSeated)
            {
                StandUp();
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();
            if (player == null)
                return;

            Sit(player);
        }

        /// <summary>
        /// Sienta al jugador indicado, bloqueando su componente de movimiento y
        /// desplazándolo al punto de asiento de la banca.
        /// </summary>
        public void Sit(PlayerController player)
        {
            if (isSeated || player == null || !player.enabled || !isActiveAndEnabled)
                return;

            seatedPlayer = player;
            isSeated = true;
            seatedFrame = Time.frameCount;
            preSitPosition = player.transform.position;

            player.SetTouchInput(Vector2.zero);
            Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
            Vector3 target = ResolveSeatPosition();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = new Vector2(target.x, target.y);
            }
            player.transform.position = new Vector3(target.x, target.y, player.transform.position.z);

            // Desactivar el controlador detiene su Update de entrada y su FixedUpdate de movimiento.
            player.enabled = false;
            if (Application.isPlaying) StartSitAnimation(player);
        }

        /// <summary>
        /// Levanta al jugador sentado y le devuelve el control de movimiento.
        /// </summary>
        public void StandUp()
        {
            ReleaseSeatedPlayer(restorePositionOnStand);
        }

        private Vector3 ResolveSeatPosition()
        {
            if (seatAnchor != null)
            {
                Vector3 anchor = seatAnchor.position;
                return new Vector3(anchor.x + seatOffset.x, anchor.y + seatOffset.y, anchor.z);
            }

            Vector3 origin = transform.position;
            return new Vector3(origin.x + seatOffset.x, origin.y + seatOffset.y, origin.z);
        }

        private void Update()
        {
            if (!isSeated)
                return;

            if (seatedPlayer == null)
            {
                isSeated = false;
                seatedFrame = -1;
                return;
            }

            // Evita que la misma pulsación de interacción que sentó al jugador lo levante en el mismo frame.
            if (Time.frameCount == seatedFrame)
            {
                FreezeSeatedPlayer();
                return;
            }

            if (IsStandInputPressed())
            {
                StandUp();
                return;
            }

            FreezeSeatedPlayer();
        }

        private void FreezeSeatedPlayer()
        {
            if (seatedPlayer == null)
                return;

            if (seatedPlayer.touchMoveInput.sqrMagnitude > 0.0001f)
                seatedPlayer.SetTouchInput(Vector2.zero);

            Rigidbody2D rb = seatedPlayer.GetComponent<Rigidbody2D>();
            if (rb != null && rb.linearVelocity.sqrMagnitude > 0.0001f)
                rb.linearVelocity = Vector2.zero;
        }

        private bool IsStandInputPressed()
        {
            if (UIInputFocusGuard.IsTextInputFocused)
                return false;
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput)
                return false;

            if (seatedPlayer != null && seatedPlayer.touchMoveInput.magnitude > standInputThreshold)
                return true;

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
                Vector2 stick = pad.leftStick.ReadValue();
                if (stick.sqrMagnitude > 0.04f)
                {
                    h += stick.x;
                    v += stick.y;
                }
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
                h += Input.GetAxisRaw("Horizontal");
                v += Input.GetAxisRaw("Vertical");
            }
            catch
            {
            }

            Vector2 movement = new Vector2(Mathf.Clamp(h, -1f, 1f), Mathf.Clamp(v, -1f, 1f));
            if (movement.magnitude > standInputThreshold)
                return true;

            try
            {
                if (Input.GetKeyDown(KeyCode.E) ||
                    Input.GetKeyDown(KeyCode.Return) ||
                    Input.GetKeyDown(KeyCode.JoystickButton0))
                {
                    return true;
                }
            }
            catch
            {
            }

#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Gamepad.current != null &&
                UnityEngine.InputSystem.Gamepad.current.buttonSouth.wasPressedThisFrame)
            {
                return true;
            }
#endif

            return false;
        }

        private void StartSitAnimation(PlayerController player)
        {
            StopSitAnimation();
            if (player == null)
                return;

            extendedAnimationPlayer = player.GetComponent<CharacterExtendedAnimationPlayer>();
            if (extendedAnimationPlayer == null)
                extendedAnimationPlayer = player.gameObject.AddComponent<CharacterExtendedAnimationPlayer>();

            extendedAnimationPlayer.Bind(
                ResolvePlayerCharacterId(player),
                player.GetComponentInChildren<SpriteRenderer>(true),
                player.GetComponent<Animator>());

            if (!extendedAnimationPlayer.IsAvailable)
                return;

            sitAnimationRoutine = StartCoroutine(
                extendedAnimationPlayer.PlayOneShot(CharacterExtendedAction.Sit, sitDirection, true));
        }

        private void StopSitAnimation()
        {
            if (sitAnimationRoutine != null)
            {
                StopCoroutine(sitAnimationRoutine);
                sitAnimationRoutine = null;
            }

            if (extendedAnimationPlayer != null)
            {
                extendedAnimationPlayer.StopAndRestoreAnimator();
                extendedAnimationPlayer = null;
            }
        }

        private static string ResolvePlayerCharacterId(PlayerController player)
        {
            if (player != null)
            {
                CharacterAppearanceController appearance = player.GetComponent<CharacterAppearanceController>();
                if (appearance != null && appearance.CurrentCharacter != null &&
                    !string.IsNullOrWhiteSpace(appearance.CurrentCharacter.characterID))
                {
                    return appearance.CurrentCharacter.characterID;
                }
            }

            SaveManager saveManager = SaveManager.ExistingInstance;
            if (saveManager != null && saveManager.CurrentSave != null &&
                !string.IsNullOrWhiteSpace(saveManager.CurrentSave.selectedPlayerCharacterID))
            {
                return saveManager.CurrentSave.selectedPlayerCharacterID;
            }

            return string.Empty;
        }

        private void ReleaseSeatedPlayer(bool restorePosition)
        {
            StopSitAnimation();

            PlayerController player = seatedPlayer;
            bool wasSeated = isSeated;
            seatedPlayer = null;
            isSeated = false;
            seatedFrame = -1;

            if (player == null)
                return;

            player.SetTouchInput(Vector2.zero);

            if (restorePosition && wasSeated)
            {
                Rigidbody2D rb = player.GetComponent<Rigidbody2D>();
                if (rb != null)
                {
                    rb.linearVelocity = Vector2.zero;
                    rb.position = new Vector2(preSitPosition.x, preSitPosition.y);
                }
                player.transform.position = preSitPosition;
            }

            player.enabled = true;
        }

        private void OnDisable()
        {
            // Si la banca se desactiva o destruye con alguien sentado, se libera al jugador
            // sin teletransportarlo para no perder su posición actual.
            if (isSeated || seatedPlayer != null)
                ReleaseSeatedPlayer(false);
        }
    }
}
