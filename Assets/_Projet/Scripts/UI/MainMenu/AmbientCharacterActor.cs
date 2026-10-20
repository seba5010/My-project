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
        public Animator animator;
        public AmbientSpriteAnimator spriteAnimator;

        [Header("Visual Height & Depth Settings")]
        public float nearY = -450f;
        public float farY = -120f;
        public float nearVisualHeight = 130f; // Altura objetivo corporal en primer plano (~110–140 px)
        public float farVisualHeight = 80f;   // Altura objetivo corporal al fondo (~75–95 px)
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
                Debug.LogError($"[AmbientCharacterActor] '{characterSO?.characterID ?? "unknown"}' intentó ejecutar acción prohibida '{action}' bajo política WalkIdleOnly en Main Menu. Forzando Idle defensivamente.");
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

        public void Initialize(CharacterSO character, AmbientPath path, Action<AmbientCharacterActor> onFinished, int startWaypointIndex = 0)
        {
            // Tarea B: Regla estricta: solo personajes válidos para ambientación (canónicos de 64 o personalizados verificados)
            if (character == null || !character.IsAmbientEligible)
            {
                Debug.LogWarning($"[AmbientCharacterActor] '{character?.characterID ?? "null"}' no es elegible para ambientación. Rehusando spawn ambiental.");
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

            // Calibración visual por personaje (Fase 7.UI.C.1D):
            // La escala visual utiliza la altura de referencia del cuerpo (referenceBodyPixelHeight)
            // de modo que todos los personajes tengan un tamaño corporal coherente en pantalla
            Sprite initialSprite = (characterSO.normalMovementSprites != null && characterSO.normalMovementSprites.Length > 0)
                ? characterSO.normalMovementSprites[0]
                : null;
            float cellW = initialSprite != null ? initialSprite.rect.width : 180f;
            float cellH = initialSprite != null ? initialSprite.rect.height : 135f;

            float refBodyH = characterSO.ReferenceBodyPixelHeight;
            float bodyScale = nearVisualHeight / Mathf.Max(1f, refBodyH);

            float baseWidth = cellW * bodyScale;
            float baseHeight = cellH * bodyScale;

            // ActorRoot: Posición lógica de los pies sobre el suelo (pivot inferior centrado)
            rectTransform.pivot = new Vector2(0.5f, 0f);
            rectTransform.sizeDelta = new Vector2(baseWidth, baseHeight);

            // VisualRoot: Ajuste visual local (offset específico sin alterar la ruta lógica)
            if (visualRoot != null)
            {
                visualRoot.pivot = new Vector2(0.5f, 0f);
                visualRoot.anchorMin = new Vector2(0.5f, 0f);
                visualRoot.anchorMax = new Vector2(0.5f, 0f);
                visualRoot.anchoredPosition = characterSO.VisualOffset;
                visualRoot.sizeDelta = new Vector2(baseWidth, baseHeight);
                visualRoot.localScale = Vector3.one;
            }

            if (characterImage != null)
            {
                var imgRt = characterImage.rectTransform;
                imgRt.pivot = new Vector2(0.5f, 0f);
                imgRt.anchorMin = new Vector2(0.5f, 0f);
                imgRt.anchorMax = new Vector2(0.5f, 0f);
                imgRt.anchoredPosition = Vector2.zero;
                imgRt.sizeDelta = new Vector2(baseWidth, baseHeight);
                imgRt.localScale = Vector3.one;
                characterImage.preserveAspect = false;
            }

            // Iniciar animación canónica con Idle inicial correspondiente
            spriteAnimator.SetCharacter(characterSO);
            SetAction(CharacterAction.Idle, (CharacterDirection)lastFacingDirection);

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
                UpdateDepthScaleAndSorting();

                if (moveCoroutine != null) StopCoroutine(moveCoroutine);
                moveCoroutine = StartCoroutine(FollowPathRoutine(currentWaypointIndex));
            }
            else
            {
                FinishRoute();
            }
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

                // Determinar orientación según vector de desplazamiento
                Vector2 delta = endPos - startPos;
                CharacterDirection moveDir = (CharacterDirection)CharacterAnimationUtility.GetDirectionFromDelta(delta);

                movementState = AmbientMovementState.Walking;
                // Transición a Walk: si continúa en la misma dirección o gira en Transit Waypoint,
                // no se inserta Idle intermedio ni se detiene la velocidad
                SetAction(CharacterAction.Walk, moveDir);

                // Desplazamiento simultáneo: RectTransform y animación de frames en paralelo continuo
                float elapsed = 0f;
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = Mathf.Clamp01(elapsed / duration);
                    rectTransform.anchoredPosition = Vector2.Lerp(startPos, endPos, t);
                    UpdateDepthScaleAndSorting();
                    yield return null;
                }

                rectTransform.anchoredPosition = endPos;
                UpdateDepthScaleAndSorting();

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

        private void UpdateDepthScaleAndSorting()
        {
            if (rectTransform == null) return;

            // Escala por profundidad Y (más abajo = más cerca = mayor escala)
            float tY = Mathf.InverseLerp(nearY, farY, rectTransform.anchoredPosition.y);
            tY = Mathf.Clamp01(tY);
            float targetHeight = Mathf.Lerp(nearVisualHeight, farVisualHeight, tY);
            targetHeight = Mathf.Clamp(targetHeight, minVisualHeight, maxVisualHeight);
            float baseVisualHeight = Mathf.Max(1f, rectTransform.sizeDelta.y);
            float depthScale = targetHeight / baseVisualHeight;
            rectTransform.localScale = new Vector3(depthScale, depthScale, 1f);

            // Sorting: personajes con menor Y (más adelante) se sitúan al final de la jerarquía de hermanos
            int siblingCount = transform.parent != null ? transform.parent.childCount : 1;
            int targetSibling = Mathf.Clamp(Mathf.RoundToInt((1f - tY) * (siblingCount - 1)), 0, siblingCount - 1);
            transform.SetSiblingIndex(targetSibling);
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
