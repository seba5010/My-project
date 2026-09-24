using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Actor ambiental individual para el Living Main Menu (Fase 7.UI).
    /// Camina a través de un AmbientPath, ejecuta microhistorias y ajusta su escala/sorting según la profundidad Y.
    /// Completamente aislado de la lógica de gameplay y guardado (0 mutación de SaveData o CustomerManager).
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class AmbientCharacterActor : MonoBehaviour
    {
        [Header("Components")]
        public Image characterImage;
        public Animator animator;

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
        private Action<AmbientCharacterActor> onRouteFinishedCallback;
        private Coroutine moveCoroutine;

        public CharacterSO AssignedCharacter => characterSO;
        public bool IsActive => gameObject.activeSelf;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (characterImage == null) characterImage = GetComponentInChildren<Image>();
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        public void Initialize(CharacterSO character, AmbientPath path, Action<AmbientCharacterActor> onFinished)
        {
            characterSO = character;
            currentPath = path;
            onRouteFinishedCallback = onFinished;
            currentWaypointIndex = 0;

            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

            // Configurar sprite inicial con ropa casual normal (rnormal)
            if (characterImage != null && characterSO != null)
            {
                if (characterSO.normalPreview != null)
                {
                    characterImage.sprite = characterSO.normalPreview;
                }
                else if (characterSO.normalWalkSprites != null && characterSO.normalWalkSprites.Length > 0)
                {
                    characterImage.sprite = characterSO.normalWalkSprites[0];
                }
                characterImage.preserveAspect = true;
            }

            // Asignar animator si está configurado para normal
            if (animator != null && characterSO != null && characterSO.normalAnimator != null)
            {
                animator.runtimeAnimatorController = characterSO.normalAnimator;
                animator.enabled = true;
            }
            else if (animator != null)
            {
                animator.enabled = false;
            }

            if (currentPath != null && currentPath.Count > 0)
            {
                var startWp = currentPath.GetWaypoint(0);
                rectTransform.anchoredPosition = startWp.position;
                UpdateDepthScaleAndSorting();

                if (moveCoroutine != null) StopCoroutine(moveCoroutine);
                moveCoroutine = StartCoroutine(FollowPathRoutine());
            }
            else
            {
                FinishRoute();
            }
        }

        private IEnumerator FollowPathRoutine()
        {
            isMoving = true;
            moveSpeed = currentPath.defaultSpeed;

            for (int i = 0; i < currentPath.Count - 1; i++)
            {
                var targetWp = currentPath.GetWaypoint(i + 1);
                if (targetWp == null) break;

                Vector2 startPos = rectTransform.anchoredPosition;
                Vector2 endPos = targetWp.position;
                float distance = Vector2.Distance(startPos, endPos);
                float duration = distance / Mathf.Max(moveSpeed, 10f);

                // Orientar sprite según dirección horizontal
                float dirX = endPos.x - startPos.x;
                float dirY = endPos.y - startPos.y;

                if (characterImage != null && Mathf.Abs(dirX) > 2f)
                {
                    Vector3 scale = characterImage.rectTransform.localScale;
                    scale.x = (dirX < 0) ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
                    characterImage.rectTransform.localScale = scale;
                }

                if (animator != null && animator.enabled)
                {
                    animator.SetFloat("MoveX", Mathf.Sign(dirX));
                    animator.SetFloat("MoveY", Mathf.Sign(dirY));
                    animator.SetFloat("Speed", 1.0f);
                }

                // Desplazamiento suave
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

                // Pausa y microhistoria en el waypoint si tiene pauseDuration
                if (targetWp.pauseDuration > 0f)
                {
                    if (animator != null && animator.enabled)
                    {
                        animator.SetFloat("Speed", 0f);
                        if (targetWp.actionOnArrival == AmbientAction.Think)
                        {
                            animator.SetTrigger("Think");
                        }
                        else if (targetWp.actionOnArrival == AmbientAction.Celebrate)
                        {
                            animator.SetTrigger("Celebrate");
                        }
                    }

                    yield return new WaitForSeconds(targetWp.pauseDuration);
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
            // para dibujarse encima de los que están más arriba
            int siblingCount = transform.parent != null ? transform.parent.childCount : 1;
            int targetSibling = Mathf.Clamp(Mathf.RoundToInt((1f - tY) * (siblingCount - 1)), 0, siblingCount - 1);
            transform.SetSiblingIndex(targetSibling);
        }

        private void FinishRoute()
        {
            isMoving = false;
            if (animator != null && animator.enabled)
            {
                animator.SetFloat("Speed", 0f);
            }
            onRouteFinishedCallback?.Invoke(this);
        }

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
            onRouteFinishedCallback = null;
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
