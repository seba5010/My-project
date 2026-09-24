using System;
using System.Collections;
using System.Collections.Generic;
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
        public bool IsMoving => isMoving;
        public int CurrentWaypointIndex => currentWaypointIndex;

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
        }

        public void Initialize(CharacterSO character, AmbientPath path, Action<AmbientCharacterActor> onFinished, int startWaypointIndex = 0)
        {
            characterSO = character;
            currentPath = path;
            onRouteFinishedCallback = onFinished;
            currentWaypointIndex = Mathf.Clamp(startWaypointIndex, 0, Mathf.Max(0, path != null ? path.Count - 1 : 0));

            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

            // Configurar sprite inicial con ropa casual normal (rnormal)
            if (characterImage != null && characterSO != null)
            {
                var spr = characterSO.GetPreviewSprite(CharacterOutfit.Normal, false);
                if (spr != null)
                {
                    characterImage.sprite = spr;
                }
                characterImage.preserveAspect = true;
            }

            // Asignar animator si está configurado para normal
            if (animator != null && characterSO != null && characterSO.normalAnimator != null)
            {
                animator.runtimeAnimatorController = characterSO.normalAnimator;
                animator.enabled = true;
                CacheAnimatorParameters();
            }
            else if (animator != null)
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

                // Sección 23: Determinar orientación según vector de movimiento
                float dx = endPos.x - startPos.x;
                float dy = endPos.y - startPos.y;
                float moveX = 0f;
                float moveY = 0f;

                if (Mathf.Abs(dx) > Mathf.Abs(dy))
                {
                    moveX = Mathf.Sign(dx);
                    moveY = 0f;
                }
                else
                {
                    moveX = 0f;
                    moveY = Mathf.Sign(dy);
                }

                if (characterImage != null && Mathf.Abs(dx) > 1f)
                {
                    Vector3 scale = characterImage.rectTransform.localScale;
                    scale.x = (dx < 0) ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
                    characterImage.rectTransform.localScale = scale;
                }

                SafeSetFloat("MoveX", moveX);
                SafeSetFloat("MoveY", moveY);
                SafeSetFloat("Speed", 1.0f);

                // Desplazamiento suave entre waypoints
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
                    SafeSetFloat("Speed", 0f);
                    if (targetWp.actionOnArrival == AmbientAction.Think)
                    {
                        SafeSetBool("IsThinking", true);
                    }
                    else if (targetWp.actionOnArrival == AmbientAction.Celebrate)
                    {
                        SafeSetTrigger("Celebrate");
                    }

                    yield return new WaitForSeconds(targetWp.pauseDuration);

                    SafeSetBool("IsThinking", false);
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
            availableParams.Clear();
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
