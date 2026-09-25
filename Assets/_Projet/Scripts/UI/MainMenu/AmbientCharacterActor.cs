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
        public Image characterImage;
        public Animator animator;
        public AmbientSpriteAnimator spriteAnimator;

        [Header("Visual Height & Depth Settings")]
        public float nearY = -450f;
        public float farY = -120f;
        public float nearVisualHeight = 125f; // Altura objetivo en primer plano (~110–140 px)
        public float farVisualHeight = 85f;   // Altura objetivo al fondo (~75–95 px)
        public float minVisualHeight = 75f;   // Límite inferior duro de legibilidad
        public float maxVisualHeight = 140f;  // Límite superior duro

        private RectTransform rectTransform;
        private CharacterSO characterSO;
        private AmbientPath currentPath;
        private int currentWaypointIndex = 0;
        private float moveSpeed = 65f;
        private bool isMoving = false;
        private FacingDirection lastFacingDirection = FacingDirection.Down;
        private Action<AmbientCharacterActor> onRouteFinishedCallback;
        private Coroutine moveCoroutine;

        public CharacterSO AssignedCharacter => characterSO;
        public bool IsActive => gameObject.activeSelf;
        public bool IsMoving => isMoving;
        public int CurrentWaypointIndex => currentWaypointIndex;
        public FacingDirection LastFacingDirection => lastFacingDirection;

        // Propiedades de depuración y telemetría visual (Tarea I)
        public AmbientAnimationState CurrentAnimationState => spriteAnimator != null ? spriteAnimator.CurrentState : AmbientAnimationState.IdleDown;
        public float CurrentDepthScale => rectTransform != null ? rectTransform.localScale.y : 1f;
        public float CalculatedVisualHeight => (rectTransform != null ? rectTransform.sizeDelta.y : nearVisualHeight) * CurrentDepthScale;
        public Vector2 AnchoredPosition => rectTransform != null ? rectTransform.anchoredPosition : Vector2.zero;

        private readonly HashSet<string> availableParams = new HashSet<string>();

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (characterImage == null) characterImage = GetComponentInChildren<Image>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
            EnsureSpriteAnimator();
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
            // Tarea B: Regla estricta: si un personaje no cuenta con los 64 frames canónicos, no puede spawnearse en el Main Menu
            if (character == null || !character.HasCanonicalMovementSprites)
            {
                Debug.LogWarning($"[AmbientCharacterActor] '{character?.characterID ?? "null"}' no posee los 64 frames canónicos de movimientos_rnormal. Rehusando spawn ambiental.");
                DeactivateAndReset();
                return;
            }

            characterSO = character;
            currentPath = path;
            onRouteFinishedCallback = onFinished;
            currentWaypointIndex = Mathf.Clamp(startWaypointIndex, 0, Mathf.Max(0, path != null ? path.Count - 1 : 0));
            lastFacingDirection = FacingDirection.Down;

            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            EnsureSpriteAnimator();

            // Tarea C y D: Bounding box estable basado en proporción real de la celda canónica y altura visual controlada
            Sprite initialSprite = characterSO.normalMovementSprites[0];
            float cellW = initialSprite != null ? initialSprite.rect.width : 180f;
            float cellH = initialSprite != null ? initialSprite.rect.height : 135f;
            float aspect = cellW / Mathf.Max(1f, cellH);

            float baseHeight = nearVisualHeight;
            float baseWidth = baseHeight * aspect;

            rectTransform.pivot = new Vector2(0.5f, 0f); // Pivot inferior centrado (los pies no saltan)
            rectTransform.sizeDelta = new Vector2(baseWidth, baseHeight);

            if (characterImage != null)
            {
                var imgRt = characterImage.rectTransform;
                imgRt.pivot = new Vector2(0.5f, 0f);
                imgRt.anchorMin = new Vector2(0.5f, 0f);
                imgRt.anchorMax = new Vector2(0.5f, 0f);
                imgRt.anchoredPosition = Vector2.zero;
                imgRt.sizeDelta = new Vector2(baseWidth, baseHeight);
                imgRt.localScale = Vector3.one; // Preservar orientación nativa (las filas ya contienen left y right)
                characterImage.preserveAspect = false; // sizeDelta ya respeta el aspect ratio exacto
            }

            // Iniciar animación canónica con Idle inicial correspondiente
            spriteAnimator.SetCharacter(characterSO);
            spriteAnimator.Play(CharacterAnimationUtility.GetIdleStateForDirection(lastFacingDirection), loop: true);

            // Deshabilitar Animator nativo si se renderiza por Image.sprite para evitar conflictos
            if (animator != null)
            {
                animator.enabled = false;
                availableParams.Clear();
            }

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
            moveSpeed = currentPath.defaultSpeed;

            for (int i = startIndex; i < currentPath.Count - 1; i++)
            {
                currentWaypointIndex = i;
                var targetWp = currentPath.GetWaypoint(i + 1);
                if (targetWp == null) break;

                Vector2 startPos = rectTransform.anchoredPosition;
                Vector2 endPos = targetWp.position;
                float distance = Vector2.Distance(startPos, endPos);
                float duration = distance / Mathf.Max(moveSpeed, 10f);

                // Determinar orientación canónica según vector de desplazamiento
                Vector2 delta = endPos - startPos;
                lastFacingDirection = CharacterAnimationUtility.GetDirectionFromDelta(delta);

                if (characterSO != null && characterSO.HasCanonicalMovementSprites && spriteAnimator != null)
                {
                    AmbientAnimationState walkState = CharacterAnimationUtility.GetWalkStateForDirection(lastFacingDirection);
                    spriteAnimator.Play(walkState, loop: true);
                }

                // Desplazamiento simultáneo: RectTransform y animación de frames en paralelo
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

                // Pausa y microhistoria en el waypoint
                if (targetWp.pauseDuration > 0f)
                {
                    if (characterSO != null && characterSO.HasCanonicalMovementSprites && spriteAnimator != null)
                    {
                        if (targetWp.actionOnArrival == AmbientAction.Think)
                        {
                            spriteAnimator.Play(AmbientAnimationState.Think, loop: true);
                        }
                        else if (targetWp.actionOnArrival == AmbientAction.Celebrate)
                        {
                            spriteAnimator.Play(AmbientAnimationState.Celebrate, loop: false, onComplete: () =>
                            {
                                if (spriteAnimator != null)
                                {
                                    spriteAnimator.Play(CharacterAnimationUtility.GetIdleStateForDirection(lastFacingDirection), loop: true);
                                }
                            });
                        }
                        else
                        {
                            spriteAnimator.Play(CharacterAnimationUtility.GetIdleStateForDirection(lastFacingDirection), loop: true);
                        }
                    }

                    yield return new WaitForSeconds(targetWp.pauseDuration);

                    // Retornar a Idle de última orientación al concluir la microacción
                    if (characterSO != null && characterSO.HasCanonicalMovementSprites && spriteAnimator != null)
                    {
                        spriteAnimator.Play(CharacterAnimationUtility.GetIdleStateForDirection(lastFacingDirection), loop: true);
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
            float depthScale = targetHeight / Mathf.Max(1f, nearVisualHeight);
            rectTransform.localScale = new Vector3(depthScale, depthScale, 1f);

            // Sorting: personajes con menor Y (más adelante) se sitúan al final de la jerarquía de hermanos
            int siblingCount = transform.parent != null ? transform.parent.childCount : 1;
            int targetSibling = Mathf.Clamp(Mathf.RoundToInt((1f - tY) * (siblingCount - 1)), 0, siblingCount - 1);
            transform.SetSiblingIndex(targetSibling);
        }

        private void FinishRoute()
        {
            isMoving = false;
            if (characterSO != null && characterSO.HasCanonicalMovementSprites && spriteAnimator != null)
            {
                spriteAnimator.Play(CharacterAnimationUtility.GetIdleStateForDirection(lastFacingDirection), loop: true);
            }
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
            characterSO = null;
            currentPath = null;
            currentWaypointIndex = 0;
            lastFacingDirection = FacingDirection.Down;
            onRouteFinishedCallback = null;
            availableParams.Clear();

            if (spriteAnimator != null)
            {
                spriteAnimator.ResetAnimator();
            }
            if (characterImage != null)
            {
                characterImage.sprite = null;
                characterImage.rectTransform.localScale = Vector3.one;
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
