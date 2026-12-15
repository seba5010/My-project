using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controlador de la interfaz del tutorial interactivo de Villa del Chef.
    /// Diseñado con estética de novela visual / RPG cozy: marco de madera tallada de 9 slices,
    /// pergamino interior, retrato del Chef Mentor, indicador de paso y flecha direccional en el mundo.
    /// </summary>
    public class TutorialUI : MonoBehaviour
    {
        public static TutorialUI Instance { get; private set; }

        [Header("UI Root & Elements")]
        public GameObject panelRoot;
        public Image panelBackground;
        public Image innerParchment;
        public Image avatarImage;
        public Image avatarFrame;
        public Text speakerNameText;
        public Text stepBadgeText;
        public Text instructionText;
        public Button nextButton;
        public Button skipButton;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                if (panelRoot != null) panelRoot.SetActive(false);
                gameObject.SetActive(false);
                return;
            }

            EnsureVisualHierarchy();
        }

        private void Start()
        {
            if (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)
            {
                if (panelRoot != null) panelRoot.SetActive(false);
                if (TutorialTargetIndicator.Instance != null) TutorialTargetIndicator.Instance.Hide();
                gameObject.SetActive(false);
                return;
            }

            EnsureTargetIndicator();

            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.OnTutorialStepChanged += HandleStepChanged;
                TutorialManager.Instance.OnTutorialFinished += HandleTutorialFinished;

                if (!TutorialManager.Instance.isTutorialActive || TutorialManager.Instance.currentStep >= TutorialStep.Completed)
                {
                    if (panelRoot != null) panelRoot.SetActive(false);
                    if (TutorialTargetIndicator.Instance != null) TutorialTargetIndicator.Instance.Hide();
                    gameObject.SetActive(false);
                }
                else
                {
                    TutorialManager.Instance.TriggerCurrentStepMessage();
                }
            }
        }

        private void OnDestroy()
        {
            if (TutorialManager.Instance != null)
            {
                TutorialManager.Instance.OnTutorialStepChanged -= HandleStepChanged;
                TutorialManager.Instance.OnTutorialFinished -= HandleTutorialFinished;
            }
        }

        private void OnDisable()
        {
            if (TutorialManager.Instance != null && !TutorialManager.Instance.isTutorialActive)
            {
                if (TutorialTargetIndicator.Instance != null)
                {
                    TutorialTargetIndicator.Instance.Hide();
                }
            }
        }

        private void EnsureTargetIndicator()
        {
            if (TutorialTargetIndicator.Instance == null)
            {
                GameObject indGO = new GameObject("TutorialTargetIndicator");
                indGO.AddComponent<TutorialTargetIndicator>();
            }
        }

        public void EnsureVisualHierarchy()
        {
            if (panelRoot == null) panelRoot = gameObject;

            RectTransform rootRT = panelRoot.GetComponent<RectTransform>();
            if (rootRT != null)
            {
                rootRT.anchorMin = new Vector2(0.5f, 1f);
                rootRT.anchorMax = new Vector2(0.5f, 1f);
                rootRT.pivot = new Vector2(0.5f, 1f);
                rootRT.sizeDelta = new Vector2(880f, 136f);
                rootRT.anchoredPosition = new Vector2(0f, -145f);
            }

            // 1. Marco exterior de madera 9-slice
            Sprite woodSprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") ?? Resources.Load<Sprite>("UI/ui_wood_panel_9slice");
#if UNITY_EDITOR
            if (woodSprite == null) woodSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_wood_panel_9slice.png");
#endif
            panelBackground = panelRoot.GetComponent<Image>();
            if (panelBackground == null) panelBackground = panelRoot.AddComponent<Image>();
            panelBackground.raycastTarget = false;

            if (woodSprite != null)
            {
                panelBackground.sprite = woodSprite;
                panelBackground.type = Image.Type.Sliced;
                panelBackground.color = Color.white;
            }
            else
            {
                panelBackground.color = new Color(0.18f, 0.12f, 0.08f, 0.95f);
            }

            // 2. Pergamino interior 9-slice
            Transform parchTr = panelRoot.transform.Find("InnerParchment");
            if (parchTr == null)
            {
                GameObject parchGO = new GameObject("InnerParchment", typeof(RectTransform), typeof(Image));
                parchGO.transform.SetParent(panelRoot.transform, false);
                parchTr = parchGO.transform;
            }
            RectTransform parchRT = parchTr.GetComponent<RectTransform>();
            parchRT.anchorMin = Vector2.zero;
            parchRT.anchorMax = Vector2.one;
            parchRT.offsetMin = new Vector2(10f, 10f);
            parchRT.offsetMax = new Vector2(-10f, -10f);

            innerParchment = parchTr.GetComponent<Image>();
            innerParchment.raycastTarget = false;
            Sprite parchSprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") ?? Resources.Load<Sprite>("UI/ui_parchment_9slice");
#if UNITY_EDITOR
            if (parchSprite == null) parchSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_parchment_9slice.png");
#endif
            if (parchSprite != null)
            {
                innerParchment.sprite = parchSprite;
                innerParchment.type = Image.Type.Sliced;
                innerParchment.color = new Color(1f, 0.98f, 0.93f, 1f);
            }
            else
            {
                innerParchment.color = new Color(0.96f, 0.92f, 0.84f, 0.95f);
            }
            // El pergamino es el fondo
            parchTr.SetAsFirstSibling();

            // 3. Avatar del Chef Mentor con marco
            Transform avTr = panelRoot.transform.Find("Avatar");
            if (avTr == null)
            {
                GameObject avGO = new GameObject("Avatar", typeof(RectTransform), typeof(Image));
                avGO.transform.SetParent(panelRoot.transform, false);
                avTr = avGO.transform;
            }
            RectTransform avRT = avTr.GetComponent<RectTransform>();
            avRT.anchorMin = new Vector2(0f, 0.5f);
            avRT.anchorMax = new Vector2(0f, 0.5f);
            avRT.pivot = new Vector2(0.5f, 0.5f);
            avRT.sizeDelta = new Vector2(88f, 88f);
            avRT.anchoredPosition = new Vector2(64f, 0f);

            avatarImage = avTr.GetComponent<Image>();
            avatarImage.raycastTarget = false;
            avatarImage.preserveAspect = true;
            if (avatarFrame != null) avatarFrame.raycastTarget = false;
            Sprite chefSprite = Resources.Load<Sprite>("UI/chef_mentor_portrait") ?? Resources.Load<Sprite>("Characters/Player/chef_mentor_portrait");
#if UNITY_EDITOR
            if (chefSprite == null) chefSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Characters/Player/chef_mentor_portrait.png");
            if (chefSprite == null) chefSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Characters/Player/chef_player.png");
#endif
            if (chefSprite != null) avatarImage.sprite = chefSprite;

            // 4. Etiqueta de Nombre del Orador (Speaker Name)
            Transform spkTr = panelRoot.transform.Find("SpeakerName");
            if (spkTr == null)
            {
                GameObject spkGO = new GameObject("SpeakerName", typeof(RectTransform), typeof(Text));
                spkGO.transform.SetParent(panelRoot.transform, false);
                spkTr = spkGO.transform;
            }
            speakerNameText = spkTr.GetComponent<Text>();
            speakerNameText.raycastTarget = false;
            RectTransform spkRT = spkTr.GetComponent<RectTransform>();
            spkRT.anchorMin = new Vector2(0f, 1f);
            spkRT.anchorMax = new Vector2(0f, 1f);
            spkRT.pivot = new Vector2(0f, 1f);
            spkRT.anchoredPosition = new Vector2(124f, -16f);
            spkRT.sizeDelta = new Vector2(340f, 26f);
            speakerNameText.text = "Chef Don Mateo (Mentor)";
            UIFontHelper.ApplyCozyStyle(speakerNameText, 20, new Color(0.24f, 0.10f, 0.04f), true); speakerNameText.fontStyle = FontStyle.Bold;
            spkTr.SetAsLastSibling();

            // 5. Etiqueta del Paso Actual (Step Badge)
            Transform stepTr = panelRoot.transform.Find("StepBadge");
            if (stepTr == null)
            {
                GameObject stepGO = new GameObject("StepBadge", typeof(RectTransform), typeof(Text));
                stepGO.transform.SetParent(panelRoot.transform, false);
                stepTr = stepGO.transform;
            }
            stepBadgeText = stepTr.GetComponent<Text>();
            stepBadgeText.raycastTarget = false;
            RectTransform stepRT = stepTr.GetComponent<RectTransform>();
            stepRT.anchorMin = new Vector2(0f, 1f);
            stepRT.anchorMax = new Vector2(0f, 1f);
            stepRT.pivot = new Vector2(0f, 1f);
            stepRT.anchoredPosition = new Vector2(480f, -16f);
            stepRT.sizeDelta = new Vector2(250f, 24f);
            stepBadgeText.alignment = TextAnchor.MiddleRight;
            UIFontHelper.ApplyCozyStyle(stepBadgeText, 15, new Color(0.55f, 0.20f, 0.05f), true); stepBadgeText.fontStyle = FontStyle.Bold;
            stepTr.SetAsLastSibling();

            // 6. Texto de Instrucción / Diálogo Principal
            Transform insTr = panelRoot.transform.Find("Instruction");
            if (insTr == null)
            {
                GameObject insGO = new GameObject("Instruction", typeof(RectTransform), typeof(Text));
                insGO.transform.SetParent(panelRoot.transform, false);
                insTr = insGO.transform;
            }
            instructionText = insTr.GetComponent<Text>();
            instructionText.raycastTarget = false;
            RectTransform insRT = insTr.GetComponent<RectTransform>();
            insRT.anchorMin = new Vector2(0f, 0f);
            insRT.anchorMax = new Vector2(1f, 1f);
            insRT.pivot = new Vector2(0f, 0.5f);
            insRT.offsetMin = new Vector2(124f, 16f);
            insRT.offsetMax = new Vector2(-170f, -44f);
            instructionText.lineSpacing = 1.15f;
            UIFontHelper.ApplyCozyStyle(instructionText, 18, new Color(0.12f, 0.07f, 0.03f), false); instructionText.fontStyle = FontStyle.Bold;
            insTr.SetAsLastSibling();

            // 7. Botón Siguiente (Next Button)
            Sprite btnPrimarySprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice") ?? Resources.Load<Sprite>("UI/ui_button_primary_9slice");
#if UNITY_EDITOR
            if (btnPrimarySprite == null) btnPrimarySprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_primary_9slice.png");
#endif
            Transform nextTr = panelRoot.transform.Find("NextBtn");
            if (nextTr == null)
            {
                GameObject btnGO = new GameObject("NextBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                btnGO.transform.SetParent(panelRoot.transform, false);
                nextTr = btnGO.transform;
            }
            nextButton = nextTr.GetComponent<Button>();
            Image btnImg = nextTr.GetComponent<Image>();
            btnImg.raycastTarget = true;
            if (btnPrimarySprite != null)
            {
                btnImg.sprite = btnPrimarySprite;
                btnImg.type = Image.Type.Sliced;
                btnImg.color = Color.white;
            }
            else
            {
                btnImg.color = new Color(0.2f, 0.65f, 0.35f, 1f);
            }

            RectTransform nextRT = nextTr.GetComponent<RectTransform>();
            nextRT.anchorMin = new Vector2(1f, 0.5f);
            nextRT.anchorMax = new Vector2(1f, 0.5f);
            nextRT.pivot = new Vector2(1f, 0.5f);
            nextRT.sizeDelta = new Vector2(148f, 46f);
            nextRT.anchoredPosition = new Vector2(-20f, -12f);

            Transform nextTxtTr = nextTr.Find("Text");
            if (nextTxtTr == null)
            {
                GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGO.transform.SetParent(nextTr, false);
                nextTxtTr = txtGO.transform;
                RectTransform tRT = txtGO.GetComponent<RectTransform>();
                tRT.anchorMin = Vector2.zero;
                tRT.anchorMax = Vector2.one;
                tRT.offsetMin = Vector2.zero;
                tRT.offsetMax = Vector2.zero;
            }
            Text nextBtnTxt = nextTxtTr.GetComponent<Text>();
            nextBtnTxt.raycastTarget = false;
            nextBtnTxt.alignment = TextAnchor.MiddleCenter;
            nextBtnTxt.text = "Siguiente ➜";
            UIFontHelper.ApplyCozyStyle(nextBtnTxt, 15, Color.white, true);

            UIFontHelper.SetupButton(nextButton);
            nextTr.SetAsLastSibling();
            nextButton.onClick.RemoveAllListeners();
            nextButton.onClick.AddListener(() =>
            {
                Debug.Log("[TutorialUI] Botón Siguiente presionado.");
                var tm = TutorialManager.Instance ?? FindAnyObjectByType<TutorialManager>();
                if (tm != null)
                {
                    tm.NextStepFromButton();
                    if (tm.currentStep >= TutorialStep.Completed || !tm.isTutorialActive)
                    {
                        if (panelRoot != null) panelRoot.SetActive(false);
                        if (TutorialTargetIndicator.Instance != null) TutorialTargetIndicator.Instance.Hide();
                        gameObject.SetActive(false);
                    }
                }
                else
                {
                    if (panelRoot != null) panelRoot.SetActive(false);
                    gameObject.SetActive(false);
                }
            });

            // 8. Botón Saltar (Skip Button)
            Transform skipTr = panelRoot.transform.Find("SkipBtn");
            if (skipTr == null)
            {
                GameObject skipGO = new GameObject("SkipBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                skipGO.transform.SetParent(panelRoot.transform, false);
                skipTr = skipGO.transform;
            }
            skipButton = skipTr.GetComponent<Button>();
            Image skipImg = skipTr.GetComponent<Image>();
            skipImg.raycastTarget = true;
            Sprite btnSecSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice") ?? Resources.Load<Sprite>("UI/ui_button_secondary_9slice");
#if UNITY_EDITOR
            if (btnSecSprite == null) btnSecSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_secondary_9slice.png");
#endif
            if (btnSecSprite != null)
            {
                skipImg.sprite = btnSecSprite;
                skipImg.type = Image.Type.Sliced;
                skipImg.color = Color.white;
            }
            else
            {
                skipImg.color = new Color(0.4f, 0.35f, 0.3f, 0.8f);
            }

            RectTransform skipRT = skipTr.GetComponent<RectTransform>();
            skipRT.anchorMin = new Vector2(1f, 1f);
            skipRT.anchorMax = new Vector2(1f, 1f);
            skipRT.pivot = new Vector2(1f, 1f);
            skipRT.sizeDelta = new Vector2(90f, 26f);
            skipRT.anchoredPosition = new Vector2(-20f, -14f);

            Transform skipTxtTr = skipTr.Find("Text");
            if (skipTxtTr == null)
            {
                GameObject txtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
                txtGO.transform.SetParent(skipTr, false);
                skipTxtTr = txtGO.transform;
                RectTransform tRT = txtGO.GetComponent<RectTransform>();
                tRT.anchorMin = Vector2.zero;
                tRT.anchorMax = Vector2.one;
                tRT.offsetMin = Vector2.zero;
                tRT.offsetMax = Vector2.zero;
            }
            Text skipBtnTxt = skipTxtTr.GetComponent<Text>();
            skipBtnTxt.raycastTarget = false;
            skipBtnTxt.alignment = TextAnchor.MiddleCenter;
            skipBtnTxt.text = "Saltar ✕";
            UIFontHelper.ApplyCozyStyle(skipBtnTxt, 12, new Color(0.92f, 0.9f, 0.85f), true);

            UIFontHelper.SetupButton(skipButton);
            skipTr.SetAsLastSibling();
            skipButton.onClick.RemoveAllListeners();
            skipButton.onClick.AddListener(() =>
            {
                Debug.Log("[TutorialUI] Botón Saltar presionado.");
                var tm = TutorialManager.Instance ?? FindAnyObjectByType<TutorialManager>();
                if (tm != null)
                {
                    tm.SkipTutorial();
                }
                else
                {
                    PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
                    PlayerPrefs.Save();
                }
                if (panelRoot != null) panelRoot.SetActive(false);
                if (TutorialTargetIndicator.Instance != null) TutorialTargetIndicator.Instance.Hide();
                gameObject.SetActive(false);
            });
        }

        private void HandleStepChanged(TutorialStep step, string message)
        {
            if (panelRoot != null) panelRoot.SetActive(true);

            if (stepBadgeText != null)
            {
                int stepNum = ((int)step) + 1;
                string stepTitle = GetStepTitle(step);
                stepBadgeText.text = $"Paso {stepNum} de 5: {stepTitle}";
            }

            if (instructionText != null)
            {
                instructionText.text = message;
            }

            if (nextButton != null)
            {
                nextButton.gameObject.SetActive(true);
                Text btnText = nextButton.GetComponentInChildren<Text>();
                if (btnText != null)
                {
                    btnText.text = (step == TutorialStep.ExplainQuestsAndFinish) ? "¡A Cocinar! ➜" : "Siguiente ➜";
                }
            }

            if (skipButton != null)
            {
                skipButton.gameObject.SetActive(step != TutorialStep.Completed);
            }

            // Actualizar flecha guía en el mundo
            if (TutorialTargetIndicator.Instance != null)
            {
                TutorialTargetIndicator.Instance.UpdateTargetForStep(step);
            }
        }

        private string GetStepTitle(TutorialStep step)
        {
            switch (step)
            {
                case TutorialStep.HarvestFirstCrop: return "Cosecha Fresca";
                case TutorialStep.CookFirstDish: return "Cocina el Plato";
                case TutorialStep.ServeCustomer: return "Servicio al Comensal";
                case TutorialStep.ExplainMarketAndFarming: return "Mercado & Huerto";
                case TutorialStep.ExplainQuestsAndFinish: return "Misiones & Villa";
                default: return "";
            }
        }

        private void HandleTutorialFinished()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            if (TutorialTargetIndicator.Instance != null)
            {
                TutorialTargetIndicator.Instance.Hide();
            }
        }
    }
}
