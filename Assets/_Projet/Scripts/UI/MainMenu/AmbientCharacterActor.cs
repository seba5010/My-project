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
    /// Actor ambiental individual para el Living Main Menu (Fase 7.UI.C.1).
    /// Camina a través de un AmbientPath, ejecuta microhistorias y anima en tiempo real
    /// mediante el pipeline canónico 4x16 sobre UnityEngine.UI.Image.
    /// Completamente aislado de la lógica de gameplay y guardado (0 mutación de SaveData o CustomerManager).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class AmbientCharacterActor : MonoBehaviour
    {
        [Header("Components")]
        public Image characterImage;
        public Animator animator;
        public AmbientSpriteAnimator spriteAnimator;

        [Header("Depth & Scale Settings")]
        public float farY = 250f;
        public float nearY = -350f;
        public float farScale = 0.72f;
        public float nearScale = 1.0f;

        private RectTransform rectTransform;
        private CharacterSO characterSO;
        private AmbientPath currentPath;
        private int currentWaypointIndex = 0;
        private float moveSpeed = 65f;
        private bool isMoving = false;
        private FacingDirection lastFacingDirection = FacingDirection.Down;
        private Action<AmbientCharacterActor> onRouteFinishedCallback;
        private Coroutine moveCoroutine;

        private static readonly HashSet<string> loggedFallbackWarnings = new HashSet<string>();

        public CharacterSO AssignedCharacter => characterSO;
        public bool IsActive => gameObject.activeSelf;
        public bool IsMoving => isMoving;
        public int CurrentWaypointIndex => currentWaypointIndex;
        public FacingDirection LastFacingDirection => lastFacingDirection;

        private readonly HashSet<string> availableParams = new HashSet<string>();

        private void CacheAnimatorParameters()
        {
            availableParams.Clear();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            foreach (var p in animator.parameters)
            {
                availableParams.Add(p.name);
            }
        }

        private void SafeSetFloat(string paramName, float value)
        {
            if (animator != null && animator.enabled && availableParams.Contains(paramName))
            {
                animator.SetFloat(paramName, value);
            }
        }

        private void SafeSetBool(string paramName, bool value)
        {
            if (animator != null && animator.enabled && availableParams.Contains(paramName))
            {
                animator.SetBool(paramName, value);
            }
        }

        private void SafeSetTrigger(string paramName)
        {
            if (animator != null && animator.enabled && availableParams.Contains(paramName))
            {
                animator.SetTrigger(paramName);
            }
        }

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
            characterSO = character;
            currentPath = path;
            onRouteFinishedCallback = onFinished;
            currentWaypointIndex = Mathf.Clamp(startWaypointIndex, 0, Mathf.Max(0, path != null ? path.Count - 1 : 0));
            lastFacingDirection = FacingDirection.Down;

            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            EnsureSpriteAnimator();

            // Configurar sprite inicial con prioridad canónica 4x16
            if (characterImage != null)
            {
                characterImage.preserveAspect = true;
                characterImage.rectTransform.localScale = Vector3.one; // Preservar orientación nativa (evitar doble flip)
            }

            if (characterSO != null)
            {
                if (characterSO.HasCanonicalMovementSprites)
                {
                    spriteAnimator.SetCharacter(characterSO);
                    spriteAnimator.Play(CharacterAnimationUtility.GetIdleStateForDirection(lastFacingDirection), loop: true);
                }
                else
                {
                    // Fallback a preview estático con emisión única de advertencia por personaje
                    if (!loggedFallbackWarnings.Contains(characterSO.characterID))
                    {
                        loggedFallbackWarnings.Add(characterSO.characterID);
                        Debug.LogWarning($"[AmbientCharacter] {characterSO.characterID} no posee movimientos_rnormal canónico 4x16 completo; usando normalPreview estático.");
                    }
                    if (characterImage != null)
                    {
                        characterImage.sprite = characterSO.GetPreviewSprite(CharacterOutfit.Normal, false);
                    }
                    spriteAnimator.Stop();
                }
            }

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

            // Escala por profundidad Y (más arriba = más lejos = más pequeño)
            float tY = Mathf.InverseLerp(nearY, farY, rectTransform.anchoredPosition.y);
            float currentScale = Mathf.Lerp(nearScale, farScale, Mathf.Clamp01(tY));
            rectTransform.localScale = new Vector3(currentScale, currentScale, 1f);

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
