using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Estados de alto nivel del ciclo de vida de movimiento ambiental (Fase 7.UI.C.1E).
    /// </summary>
    public enum AmbientMovementState
    {
        Walking,
        Waiting,
        Exiting
    }

    /// <summary>
    /// Actor ambiental individual para el Living Main Menu (Fase 7.UI.C.1 - Calibración Visual).
    /// Camina a través de un AmbientPath, ejecuta microhistorias y anima en tiempo real
    /// mediante el pipeline canónico 4x16 sobre UnityEngine.UI.Image.
    /// Utiliza un bounding box estable con pivot inferior centrado y altura visual controlada (~85-125 px),
    /// eliminando miniaturas, vibración, y dependencias en preview estático.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class AmbientCharacterActor : MonoBehaviour
    {
        [Header("Components")]
        public RectTransform visualRoot;
        public Image characterImage;
        private CanvasGroup visibilityGroup;
        internal CanvasGroup VisibilityGroup
        {
            get
            {
                if (visibilityGroup == null && !TryGetComponent(out visibilityGroup))
                    visibilityGroup = gameObject.AddComponent<CanvasGroup>();
                return visibilityGroup;
            }
        }
        public Animator animator;
        public AmbientSpriteAnimator spriteAnimator;

        [Header("Visual Height & Depth Settings")]
        public float nearY = -320f;
        public float farY = -130f;
        public float nearVisualHeight = 135f; // Altura objetivo corporal en primer plano (~125–140 px)
        public float farVisualHeight = 85f;   // Altura objetivo corporal al fondo (~75–95 px)
        public float minVisualHeight = 75f;   // Límite inferior duro de legibilidad
        public float maxVisualHeight = 140f;  // Límite superior duro

        [Header("Animation Policy & Timing (Fase 7.UI.C.1E)")]
        public AmbientAnimationPolicy animationPolicy = AmbientAnimationPolicy.WalkIdleOnly;
        public float idlePauseMin = 0.5f;
        public float idlePauseMax = 1.5f;

        private RectTransform rectTransform;
        private CharacterSO characterSO;
        private AmbientPath currentPath;
        private int currentWaypointIndex = 0;
        private float moveSpeed = 65f;
        private bool isMoving = false;
        private FacingDirection lastFacingDirection = FacingDirection.Down;
        private CharacterAction currentAction = CharacterAction.Idle;
        private AmbientMovementState movementState = AmbientMovementState.Waiting;
        private Action<AmbientCharacterActor> onRouteFinishedCallback;
        private Coroutine moveCoroutine;

        public CharacterSO AssignedCharacter => characterSO;
        public bool IsActive => gameObject.activeSelf;
        public bool IsMoving => isMoving;
        public int CurrentWaypointIndex => currentWaypointIndex;
        public FacingDirection LastFacingDirection => lastFacingDirection;
        public CharacterAction CurrentAction => currentAction;
        public CharacterDirection CurrentDirection => (CharacterDirection)lastFacingDirection;
        public AmbientMovementState MovementState => movementState;

        // Propiedades de arquitectura separada (Fase 7.UI.C.1D: ActorRoot vs VisualRoot)
        public RectTransform ActorRoot => rectTransform != null ? rectTransform : (rectTransform = GetComponent<RectTransform>());
        public RectTransform VisualRoot => visualRoot;
        public Vector2 LogicalPosition => ActorRoot != null ? ActorRoot.anchoredPosition : Vector2.zero;

        // Propiedades de depuración y telemetría visual
        public AmbientAnimationState CurrentAnimationState => spriteAnimator != null ? spriteAnimator.CurrentState : AmbientAnimationState.IdleDown;
        public float CurrentDepthScale => rectTransform != null ? rectTransform.localScale.y : 1f;
        public float CalculatedVisualHeight => (rectTransform != null ? rectTransform.sizeDelta.y : nearVisualHeight) * CurrentDepthScale;
        public Vector2 AnchoredPosition => rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;
        public AmbientPath AssignedPath => currentPath;

        private readonly HashSet<string> availableParams = new HashSet<string>();

        /// <summary>
        /// Aplica una acción semántica y orientación al actor respetando la política de animación (Fase 7.UI.C.1E).
        /// En WalkIdleOnly (Main Menu), cualquier solicitud que no sea Walk o Idle es bloqueada y sustituida por Idle.
        /// </summary>
        public void SetAction(CharacterAction action, CharacterDirection direction)
        {
#if UNITY_EDITOR
            if (animationPolicy == AmbientAnimationPolicy.WalkIdleOnly && !CharacterAnimationResolver.IsActionAllowed(action, animationPolicy))
            {
                Debug.LogError($"[AmbientCharacterActor] '{(characterSO != null ? characterSO.characterID : null) ?? "unknown"}' intentó ejecutar acción prohibida '{action}' bajo política WalkIdleOnly en Main Menu. Forzando Idle defensivamente.");
            }
#endif
            if (!CharacterAnimationResolver.IsActionAllowed(action, animationPolicy))
            {
                action = CharacterAction.Idle;
            }

            currentAction = action;
            lastFacingDirection = (FacingDirection)direction;

            if (spriteAnimator == null) EnsureSpriteAnimator();
            if (characterSO != null && characterSO.HasValidMovementSprites && spriteAnimator != null)
            {
                bool shouldLoop = AmbientSpriteAnimator.GetDefaultLoopForAction(action);
                spriteAnimator.PlayAction(action, direction, shouldLoop);
            }
        }

        public void SetAction(CharacterAction action, FacingDirection direction)
        {
            SetAction(action, (CharacterDirection)direction);
        }

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.anchorMin = rectTransform.anchorMax = Vector2.one * 0.5f;
            EnsureVisualHierarchy();
            EnsureSpriteAnimator();
        }

        private void EnsureVisualHierarchy()
        {
            if (visualRoot == null)
            {
                Transform existingVr = transform.Find("VisualRoot");
                if (existingVr != null)
                {
                    visualRoot = existingVr.GetComponent<RectTransform>();
                }
                else
                {
                    GameObject vrGo = new GameObject("VisualRoot", typeof(RectTransform));
                    vrGo.transform.SetParent(transform, false);
                    visualRoot = vrGo.GetComponent<RectTransform>();
                }
            }

            if (characterImage == null)
            {
                characterImage = visualRoot.GetComponentInChildren<Image>();
                if (characterImage == null)
                {
                    characterImage = GetComponentInChildren<Image>();
                    if (characterImage != null && characterImage.transform != visualRoot)
                    {
                        characterImage.transform.SetParent(visualRoot, false);
                    }
                    else if (characterImage == null)
                    {
                        GameObject imgGo = new GameObject("CharacterImage", typeof(RectTransform), typeof(Image));
                        imgGo.transform.SetParent(visualRoot, false);
                        characterImage = imgGo.GetComponent<Image>();
                    }
                }
            }

            if (characterImage != null)
            {
                characterImage.raycastTarget = false;
                // Prevenir cuadro blanco si el sprite aún no ha sido asignado por el animador
                characterImage.enabled = (characterImage.sprite != null);
            }

            // Destruir cualquier Image huérfano secundario para que jamás exista un cuadro blanco de fondo
            Image[] allImages = GetComponentsInChildren<Image>(true);
            for (int i = 0; i < allImages.Length; i++)
            {
                if (allImages[i] != characterImage)
                {
                    if (Application.isPlaying)
                        Destroy(allImages[i].gameObject);
                    else
                        DestroyImmediate(allImages[i].gameObject);
                }
            }

            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void EnsureSpriteAnimator()
        {
            if (spriteAnimator == null)
            {
                spriteAnimator = GetComponent<AmbientSpriteAnimator>();
                if (spriteAnimator == null)
                {
                    spriteAnimator = gameObject.AddComponent<AmbientSpriteAnimator>();
                }
            }
            if (characterImage != null && spriteAnimator != null)
            {
                spriteAnimator.SetTargetImage(characterImage);
            }
        }

        public static bool HasMenuFrames(CharacterSO character)
        {
            if (character == null || !character.IsAmbientEligible) return false;
            // Solo las secuencias usadas por el paseo horizontal, sin exigir 64 celdas.
            // El paseo usa un anclaje fijo, incluso al pasar de Walk a Idle.
            if (character.menuIdleSolePixels != new Vector2Int(6, 6)) return false;
            var frames = character.normalMovementSprites;
            if (frames == null || frames.Length < 32 || frames[0] == null) return false;
            for (int i = 16; i < 32; i++)
            {
                var frame = frames[i];
                if (frame == null || frame.rect.size != new Vector2(128, 128) ||
                    frame.texture != frames[0].texture) return false;
            }
            return true;
        }

        public void Initialize(CharacterSO character, AmbientPath path, Action<AmbientCharacterActor> onFinished, int startWaypointIndex = 0)
        {
            // Tarea B: Regla estricta: solo personajes válidos para ambientación (canónicos de 64 o personalizados verificados)
            if (!HasMenuFrames(character))
            {
                Debug.LogWarning($"[AmbientCharacterActor] '{(character != null ? character.characterID : null) ?? "null"}' no es elegible para ambientación. Rehusando spawn ambiental.");
                DeactivateAndReset();
                return;
            }

            characterSO = character;
            currentPath = path;
            onRouteFinishedCallback = onFinished;
            currentWaypointIndex = Mathf.Clamp(startWaypointIndex, 0, Mathf.Max(0, path != null ? path.Count - 1 : 0));
            lastFacingDirection = FacingDirection.Down;

            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            EnsureVisualHierarchy();
            EnsureSpriteAnimator();

            // Las hojas rnormal verificadas comparten escala y seis filas bajo las suelas.
            // El origen de la ruta es el centro del fondo, el pivote del actor son los pies.
            rectTransform.anchorMin = rectTransform.anchorMax = Vector2.one * 0.5f;
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.localScale = Vector3.one;
            rectTransform.sizeDelta = characterSO.normalMovementSprites[16].rect.size;
            visualRoot.anchorMin = visualRoot.anchorMax = visualRoot.pivot = rectTransform.pivot;
            visualRoot.anchoredPosition = Vector2.down * 6f;
            visualRoot.sizeDelta = rectTransform.sizeDelta;
            visualRoot.localScale = Vector3.one;

            var imageRect = characterImage.rectTransform;
            imageRect.pivot = rectTransform.pivot;
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = imageRect.offsetMax = Vector2.zero;
            imageRect.localScale = Vector3.one;
            characterImage.type = Image.Type.Simple;
            characterImage.useSpriteMesh = false;
            characterImage.preserveAspect = true;

            spriteAnimator.SetCharacter(characterSO);

            // Deshabilitar Animator nativo si se renderiza por Image.sprite para evitar conflictos
            if (animator != null)
            {
                animator.enabled = false;
                availableParams.Clear();
            }

            // Asignar velocidad humana constante para este actor a lo largo de toda la ruta (0.95x - 1.05x)
            float baseSpeed = (currentPath != null && currentPath.defaultSpeed > 0f) ? currentPath.defaultSpeed : 50f;
            moveSpeed = baseSpeed * UnityEngine.Random.Range(0.95f, 1.05f);

            if (currentPath != null && currentPath.Count > 0)
            {
                var startWp = currentPath.GetWaypoint(currentWaypointIndex);
                if (startWp != null)
                {
                    rectTransform.anchoredPosition = startWp.position;
                }

                if (moveCoroutine != null) StopCoroutine(moveCoroutine);
                if (Application.isPlaying)
                    moveCoroutine = StartCoroutine(FollowPathRoutine(currentWaypointIndex));
                else if (currentWaypointIndex + 1 < currentPath.Count)
                    BeginWalk(currentPath.GetWaypoint(currentWaypointIndex + 1).position - LogicalPosition);
            }
            else
            {
                FinishRoute();
            }
        }

        private CharacterDirection BeginWalk(Vector2 delta)
        {
            var direction = (CharacterDirection)CharacterAnimationUtility.GetDirectionFromDelta(delta);
            movementState = AmbientMovementState.Walking;
            SetAction(CharacterAction.Walk, direction);
            return direction;
        }

        private IEnumerator FollowPathRoutine(int startIndex)
        {
            isMoving = true;

            for (int i = startIndex; i < currentPath.Count - 1; i++)
            {
                currentWaypointIndex = i;
                var targetWp = currentPath.GetWaypoint(i + 1);
                if (targetWp == null) break;

                Vector2 startPos = rectTransform.anchoredPosition;
                Vector2 endPos = targetWp.position;
                float distance = Vector2.Distance(startPos, endPos);
                float duration = distance / Mathf.Max(moveSpeed, 10f);

                CharacterDirection moveDir = BeginWalk(endPos - startPos);

                // Desplazamiento simultáneo: RectTransform y animación de frames en paralelo continuo
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                    yield return null;
                }

                rectTransform.anchoredPosition = endPos;

                // LÓGICA DE WAYPOINT: Transit vs Stop (Fase 7.UI.C.1F / Sección 6-10)
                // - Transit Waypoint: NO cambia a Idle, NO pausa, NO reinicia ciclo de marcha, continúa de inmediato.
                // - Stop Waypoint: detiene movimiento, cambia a Idle en la dirección actual, espera pauseDuration, luego reanuda marcha.
                if (targetWp.shouldPause)
                {
                    movementState = AmbientMovementState.Waiting;
                    SetAction(CharacterAction.Idle, moveDir);

                    float pause = targetWp.pauseDuration > 0f
                        ? (animationPolicy == AmbientAnimationPolicy.WalkIdleOnly ? Mathf.Clamp(targetWp.pauseDuration, idlePauseMin, idlePauseMax) : targetWp.pauseDuration)
                        : UnityEngine.Random.Range(idlePauseMin, idlePauseMax);

                    if (pause > 0f)
                    {
                        yield return new WaitForSeconds(pause);
                    }
                }
            }

            FinishRoute();
        }

        private void FinishRoute()
        {
            isMoving = false;
            movementState = AmbientMovementState.Exiting;
            SetAction(CharacterAction.Idle, CurrentDirection);
            onRouteFinishedCallback?.Invoke(this);
        }

        /// <summary>
        /// Limpieza rigurosa al reciclar el actor en el Object Pool.
        /// Garantiza 0 retención de sprites, estados previos o referencias cruzadas.
        /// </summary>
        public void DeactivateAndReset()
        {
            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
                moveCoroutine = null;
            }
            isMoving = false;
            movementState = AmbientMovementState.Waiting;
            currentAction = CharacterAction.Idle;
            characterSO = null;
            currentPath = null;
            currentWaypointIndex = 0;
            lastFacingDirection = FacingDirection.Down;
            onRouteFinishedCallback = null;
            availableParams.Clear();

            EnsureSpriteAnimator();
            if (spriteAnimator != null)
            {
                spriteAnimator.ResetAnimator();
            }
            if (characterImage != null)
            {
                characterImage.sprite = null;
                characterImage.enabled = false;
                characterImage.rectTransform.localScale = Vector3.one;
            }
            if (visualRoot != null)
            {
                visualRoot.anchoredPosition = Vector2.zero;
            }
            if (rectTransform != null)
            {
                rectTransform.localScale = Vector3.one;
            }

            gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            if (moveCoroutine != null)
            {
                StopCoroutine(moveCoroutine);
                moveCoroutine = null;
            }
        }
    }
}
