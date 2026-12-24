using System;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Narrative;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel de detalle de historia individual — muestra diálogo, objetivo, progreso, recompensa.
    /// Puede usarse de forma independiente o integrada en StoryCampaignUI.
    /// </summary>
    public class StoryDetailUI : MonoBehaviour
    {
        public static StoryDetailUI Instance { get; private set; }

        [Header("UI Root")]
        public GameObject panelRoot;
        public CanvasGroup panelCanvasGroup;
        public RectTransform panelRect;

        [Header("Content")]
        public Text titleText;
        public Text actText;
        public Text recipeText;
        public Text introDialogueText;
        public Text objectiveText;
        public Text progressText;
        public Text rewardText;
        public Text unlockConditionText;
        public Image dishArtImage;
        public Button closeButton;
        public ScrollRect scrollRect;

        [Header("Visual Config")]
        public Color lockedColor = new Color(0.5f, 0.5f, 0.5f, 1f);
        public Color availableColor = new Color(0.95f, 0.6f, 0.15f, 1f);
        public Color activeColor = new Color(0.2f, 0.6f, 0.9f, 1f);
        public Color completedColor = new Color(0.2f, 0.8f, 0.35f, 1f);

        [Header("Animation")]
        public float fadeInDuration = 0.15f;
        public float fadeOutDuration = 0.1f;

        private string _currentStoryId;
        private bool _isOpen = false;
        private float _targetAlpha = 0f;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }

            if (panelRoot != null) panelRoot.SetActive(false);
            if (panelCanvasGroup == null) panelCanvasGroup = (panelRoot != null ? panelRoot.GetComponent<CanvasGroup>() : null);
            if (panelCanvasGroup == null && panelRoot != null) panelCanvasGroup = panelRoot.AddComponent<CanvasGroup>();

            SetupCloseButton();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            // Animación de fade
            if (panelCanvasGroup != null && !Mathf.Approximately(panelCanvasGroup.alpha, _targetAlpha))
            {
                float speed = _targetAlpha > panelCanvasGroup.alpha ? (1f / fadeInDuration) : (1f / fadeOutDuration);
                panelCanvasGroup.alpha = Mathf.MoveTowards(panelCanvasGroup.alpha, _targetAlpha, speed * Time.unscaledDeltaTime);

                if (panelCanvasGroup.alpha <= 0f && !_isOpen)
                {
                    panelRoot.SetActive(false);
                    panelCanvasGroup.blocksRaycasts = false;
                    panelCanvasGroup.interactable = false;
                }
            }

            // Cerrar con ESC
            if (_isOpen && EscapeRouter.TryConsume(EscapePriority.Dialog))
            {
                Close();
            }
        }

        private void SetupCloseButton()
        {
            if (closeButton != null)
            {
                closeButton.onClick.RemoveAllListeners();
                closeButton.onClick.AddListener(Close);
                UIFontHelper.SetupButton(closeButton);
                var btnText = closeButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    UIFontHelper.ApplyCozyStyle(btnText, 16, Color.white, true);
                    btnText.text = "✕";
                }
            }
        }

        private void ApplySafeArea()
        {
            Canvas canvas = GetComponentInParent<Canvas>();
            GameObject safeAreaRoot = canvas != null ? canvas.gameObject : transform.root.gameObject;
            if (safeAreaRoot.GetComponent<SafeAreaFitter>() == null)
            {
                safeAreaRoot.AddComponent<SafeAreaFitter>();
            }
        }

        /// <summary>
        /// Abre el panel de detalle para una historia específica.
        /// </summary>
        public void Open(string storyId)
        {
            _currentStoryId = storyId;
            _isOpen = true;
            _targetAlpha = 1f;

            if (panelRoot != null)
            {
                panelRoot.SetActive(true);
                panelCanvasGroup.alpha = 0f;
                panelCanvasGroup.blocksRaycasts = true;
                panelCanvasGroup.interactable = true;
            }

            if (panelRoot != null)
            {
                panelRoot.transform.SetAsLastSibling();
            }

            RefreshDisplay();
        }

        /// <summary>
        /// Cierra el panel de detalle.
        /// </summary>
        public void Close()
        {
            if (!_isOpen) return;

            _isOpen = false;
            _targetAlpha = 0f;

            if (panelCanvasGroup != null)
            {
                panelCanvasGroup.blocksRaycasts = false;
                panelCanvasGroup.interactable = false;
            }
        }

        /// <summary>
        /// Alterna apertura/cierre para la historia actual.
        /// </summary>
        public void Toggle()
        {
            if (_isOpen) Close();
            else if (!string.IsNullOrEmpty(_currentStoryId)) Open(_currentStoryId);
        }

        /// <summary>
        /// Actualiza el contenido del panel con los datos de la historia actual.
        /// </summary>
        public void RefreshDisplay()
        {
            if (string.IsNullOrEmpty(_currentStoryId)) return;

            var service = StoryEpisodeService.Instance;
            var tracker = StoryProgressTracker.Instance;

            if (service == null || tracker == null) return;

            if (!service.TryGetEpisode(_currentStoryId, out var def)) return;

            service.GetState(_currentStoryId, out var epState);
            float progress = tracker.GetStoryProgress(_currentStoryId);
            bool unlocked = tracker.IsStoryUnlocked(_currentStoryId, out string unlockReason);

            // Título
            if (titleText != null)
            {
                titleText.text = def.title;
                UIFontHelper.ApplyCozyStyle(titleText, 24, UIDesignTheme.ColorTextDark, true);
            }

            // Acto
            if (actText != null)
            {
                actText.text = $"Acto {def.act} • Capítulo {def.chapter_index}";
                UIFontHelper.ApplyCozyStyle(actText, 14, UIDesignTheme.ColorAccentWarm, true);
            }

            // Receta
            if (recipeText != null && def.recipe != null)
            {
                var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(def.recipe.recipe_id) : null);
                string recipeName = recipeSO != null ? recipeSO.recipeName : def.recipe.recipe_name;
                recipeText.text = $"🍽 {recipeName} (Nivel {def.recipe.unlock_level}+)";
                UIFontHelper.ApplyCozyStyle(recipeText, 16, UIDesignTheme.ColorTextDark, false);
            }

            // Diálogo de introducción
            if (introDialogueText != null && def.narrative != null)
            {
                introDialogueText.text = $"«{def.narrative.dialogue_order}»";
                UIFontHelper.ApplyCozyStyle(introDialogueText, 15, new Color(0.2f, 0.15f, 0.1f), false);
                introDialogueText.supportRichText = true;
            }

            // Objetivo
            if (objectiveText != null && def.gameplay != null)
            {
                string objectives = def.gameplay.goals != null && def.gameplay.goals.Count > 0
                    ? string.Join("\n• ", def.gameplay.goals)
                    : "Sin objetivos definidos";
                objectiveText.text = $"Objetivos:\n• {objectives}";
                UIFontHelper.ApplyCozyStyle(objectiveText, 14, UIDesignTheme.ColorTextDark, false);
            }

            // Progreso
            if (progressText != null)
            {
                string statusText = epState.status switch
                {
                    EpisodeStatus.NotStarted => unlocked ? "Disponible" : "Bloqueada",
                    EpisodeStatus.Active => "En curso",
                    EpisodeStatus.Completed => epState.rewardClaimed ? "Completada" : "Completada (recompensa pendiente)",
                    EpisodeStatus.Failed => "Fallida",
                    _ => "Desconocido"
                };
                progressText.text = $"Estado: {statusText}\nProgreso: {progress:F0}%";
                UIFontHelper.ApplyCozyStyle(progressText, 14, GetStatusColor(epState.status), true);
            }

            // Recompensa narrativa
            if (rewardText != null && def.gameplay != null)
            {
                string rewards = def.gameplay.reward_plan != null && def.gameplay.reward_plan.Count > 0
                    ? string.Join("\n• ", def.gameplay.reward_plan)
                    : "Recompensa narrativa (diálogo, flag, página de cuaderno)";
                rewardText.text = $"Recompensas:\n• {rewards}";
                UIFontHelper.ApplyCozyStyle(rewardText, 14, UIDesignTheme.ColorWarning, false);
            }

            // Condición de desbloqueo
            if (unlockConditionText != null)
            {
                unlockConditionText.text = unlocked
                    ? "✅ Historia disponible"
                    : $"🔒 {unlockReason}";
                UIFontHelper.ApplyCozyStyle(unlockConditionText, 14, unlocked ? Color.green : Color.gray, false);
            }

            // Arte del plato
            if (dishArtImage != null && def.recipe != null)
            {
                var recipeSO = (RecipeManager.Instance is var recipeManagerRef2 && recipeManagerRef2 != null ? recipeManagerRef2.GetRecipeByID(def.recipe.recipe_id) : null);
                Sprite sprite = ((recipeSO != null ? recipeSO.finishedDishSprite : null) is var spriteRef && spriteRef != null ? spriteRef : (recipeSO != null ? recipeSO.icon : null));
                if (sprite != null)
                {
                    dishArtImage.sprite = sprite;
                    dishArtImage.preserveAspect = true;
                    dishArtImage.enabled = true;
                }
                else
                {
                    dishArtImage.enabled = false;
                }
            }

            // Scroll al inicio
            if (scrollRect != null)
            {
                scrollRect.verticalNormalizedPosition = 1f;
            }
        }

        private Color GetStatusColor(EpisodeStatus status)
        {
            switch (status)
            {
                case EpisodeStatus.NotStarted: return lockedColor;
                case EpisodeStatus.Active: return activeColor;
                case EpisodeStatus.Completed: return completedColor;
                case EpisodeStatus.Failed: return new Color(0.85f, 0.25f, 0.2f, 1f);
                default: return Color.white;
            }
        }

        /// <summary>
        /// Obtiene el story_id que se está mostrando actualmente.
        /// </summary>
        public string GetCurrentStoryId() => _currentStoryId;

        /// <summary>
        /// Verifica si el panel está abierto.
        /// </summary>
        public bool IsOpen() => _isOpen && panelRoot != null && panelRoot.activeSelf;
    }
}
