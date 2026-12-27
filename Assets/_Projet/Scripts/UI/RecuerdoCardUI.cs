using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Narrative.V8;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Tarjeta flotante de Recuerdos en la esquina superior derecha (HISTORIAS_232).
    /// Marco de madera, retrato pequeño, texto >= 16, botones grandes (táctil/ratón/mando),
    /// fondo sin raycast, auto-cierre a los 45 s y frase final de 4 s al elegir.
    /// </summary>
    public class RecuerdoCardUI : MonoBehaviour
    {
        public static RecuerdoCardUI Instance { get; private set; }

        public const float TimeoutSeconds = 45f;
        public const float FinalPhraseSeconds = 4f;
        public const float GamepadAcceptGuardSeconds = 0.6f;
        public const float CardWidth = 420f;
        public const int MinTextSize = 16;

        private RectTransform cardRect;
        private CanvasGroup canvasGroup;
        private Image portraitImage;
        private Text titleText;
        private Text bodyText;
        private Button btnOptionA;
        private Button btnOptionB;
        private Text btnOptionAText;
        private Text btnOptionBText;
        private GameObject buttonsContainer;

        private RecuerdoDefinicion currentDef;
        private Action<string> onChooseCallback;
        private Action onTimeoutCallback;
        private float remainingTimeout;
        private float gamepadAcceptGuardRemaining;
        private bool awaitingChoice;
        private Coroutine finalPhraseRoutine;

        public bool IsVisible =>
            cardRect != null &&
            cardRect.gameObject.activeInHierarchy &&
            (canvasGroup == null || canvasGroup.alpha > 0.01f);

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            EnsureBuilt();
            HideImmediate();
        }

        private void OnDestroy()
        {
            ClearSelectionIfOwned();
            if (Instance == this) Instance = null;
        }

        public static RecuerdoCardUI EnsureInstalled()
        {
            if (Instance != null)
            {
                Instance.EnsureBuilt();
                return Instance;
            }

            RecuerdoCardUI existing = FindAnyObjectByType<RecuerdoCardUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                existing.EnsureBuilt();
                return existing;
            }

            Canvas canvas = UICanvasHelper.FindInterfaceCanvas();
            if (canvas == null)
            {
                canvas = UICanvasHelper.GetModalOverlayCanvas();
            }

            var go = new GameObject("RecuerdoCardUI_Runtime", typeof(RectTransform));
            if (canvas != null) go.transform.SetParent(canvas.transform, false);
            var ui = go.AddComponent<RecuerdoCardUI>();
            Instance = ui;
            return ui;
        }

        public void EnsureBuilt()
        {
            RectTransform rootRect = transform as RectTransform;
            if (rootRect != null)
            {
                rootRect.anchorMin = Vector2.zero;
                rootRect.anchorMax = Vector2.one;
                rootRect.offsetMin = Vector2.zero;
                rootRect.offsetMax = Vector2.zero;
            }

            if (cardRect != null)
            {
                UpdateTopRightPosition();
                return;
            }

            var cardGO = new GameObject("RecuerdoCard", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
            cardGO.transform.SetParent(transform, false);
            cardRect = (RectTransform)cardGO.transform;
            cardRect.anchorMin = Vector2.one;
            cardRect.anchorMax = Vector2.one;
            cardRect.pivot = Vector2.one;

            canvasGroup = cardGO.GetComponent<CanvasGroup>();

            Image bg = cardGO.GetComponent<Image>();
            Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            bg.sprite = parchment;
            if (parchment != null) bg.type = Image.Type.Sliced;
            bg.color = parchment != null ? new Color(1f, 0.98f, 0.93f, 0.98f) : new Color(0.96f, 0.92f, 0.84f, 0.97f);
            bg.raycastTarget = false;

            var borderGO = new GameObject("WoodBorder", typeof(RectTransform), typeof(Image));
            borderGO.transform.SetParent(cardRect, false);
            var borderRt = (RectTransform)borderGO.transform;
            borderRt.anchorMin = Vector2.zero;
            borderRt.anchorMax = Vector2.one;
            borderRt.offsetMin = new Vector2(-3f, -3f);
            borderRt.offsetMax = new Vector2(3f, 3f);
            Image borderImg = borderGO.GetComponent<Image>();
            Sprite wood = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            borderImg.sprite = wood;
            if (wood != null) borderImg.type = Image.Type.Sliced;
            borderImg.fillCenter = false;
            borderImg.pixelsPerUnitMultiplier = 3.5f;
            borderImg.color = new Color(0.55f, 0.34f, 0.16f, 1f);
            borderImg.raycastTarget = false;
            borderImg.enabled = wood != null;

            VerticalLayoutGroup vlg = cardGO.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 8f;
            vlg.padding = new RectOffset(16, 16, 14, 14);

            ContentSizeFitter fitter = cardGO.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;

            // Cabecera con retrato pequeño y título
            var headerGO = new GameObject("HeaderRow", typeof(RectTransform));
            headerGO.transform.SetParent(cardRect, false);
            var headerLe = headerGO.AddComponent<LayoutElement>();
            headerLe.minHeight = 52f;
            headerLe.preferredHeight = 52f;
            var hlg = headerGO.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 10f;

            var portraitGO = new GameObject("SpeakerPortrait", typeof(RectTransform), typeof(Image));
            portraitGO.transform.SetParent(headerGO.transform, false);
            var pLe = portraitGO.AddComponent<LayoutElement>();
            pLe.minWidth = 48f;
            pLe.preferredWidth = 48f;
            pLe.minHeight = 48f;
            pLe.preferredHeight = 48f;
            portraitImage = portraitGO.GetComponent<Image>();
            portraitImage.preserveAspect = true;
            portraitImage.raycastTarget = false;
            portraitImage.enabled = false;

            var titleGO = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGO.transform.SetParent(headerGO.transform, false);
            var tLe = titleGO.AddComponent<LayoutElement>();
            tLe.flexibleWidth = 1f;
            tLe.minHeight = 44f;
            titleText = titleGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(titleText, 18, new Color(0.32f, 0.16f, 0.06f), true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleText.verticalOverflow = VerticalWrapMode.Overflow;
            titleText.raycastTarget = false;

            // Cuerpo del diálogo
            var bodyGO = new GameObject("Body", typeof(RectTransform), typeof(Text));
            bodyGO.transform.SetParent(cardRect, false);
            bodyText = bodyGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(bodyText, MinTextSize, new Color(0.18f, 0.12f, 0.08f), false);
            bodyText.alignment = TextAnchor.UpperLeft;
            bodyText.horizontalOverflow = HorizontalWrapMode.Wrap;
            bodyText.verticalOverflow = VerticalWrapMode.Overflow;
            bodyText.raycastTarget = false;

            // Contenedor de dos botones grandes
            buttonsContainer = new GameObject("ButtonsRow", typeof(RectTransform));
            buttonsContainer.transform.SetParent(cardRect, false);
            var btnVlg = buttonsContainer.AddComponent<VerticalLayoutGroup>();
            btnVlg.childControlWidth = true;
            btnVlg.childControlHeight = true;
            btnVlg.childForceExpandWidth = true;
            btnVlg.childForceExpandHeight = false;
            btnVlg.spacing = 8f;

            btnOptionA = CreateChoiceButton(buttonsContainer.transform, "BtnOptionA", new Color(0.16f, 0.48f, 0.28f, 1f), out btnOptionAText);
            btnOptionB = CreateChoiceButton(buttonsContainer.transform, "BtnOptionB", new Color(0.54f, 0.34f, 0.16f, 1f), out btnOptionBText);

            btnOptionA.onClick.AddListener(() => SelectOption("A"));
            btnOptionB.onClick.AddListener(() => SelectOption("B"));

            // Navegación explícita arriba/abajo para mando y teclado
            var navA = new Navigation { mode = Navigation.Mode.Explicit, selectOnDown = btnOptionB };
            var navB = new Navigation { mode = Navigation.Mode.Explicit, selectOnUp = btnOptionA };
            btnOptionA.navigation = navA;
            btnOptionB.navigation = navB;

            UpdateTopRightPosition();
        }

        private static Button CreateChoiceButton(Transform parent, string name, Color fallbackColor, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 48f;
            le.preferredHeight = 52f;
            le.flexibleWidth = 1f;

            Image img = go.GetComponent<Image>();
            Sprite btnSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            img.sprite = btnSprite;
            if (btnSprite != null) img.type = Image.Type.Sliced;
            img.color = btnSprite != null ? Color.white : fallbackColor;
            img.raycastTarget = true;

            Button btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            UIFontHelper.SetupButton(btn, 1.02f, 0.97f);

            var lblGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
            lblGO.transform.SetParent(go.transform, false);
            var lblRt = (RectTransform)lblGO.transform;
            lblRt.anchorMin = Vector2.zero;
            lblRt.anchorMax = Vector2.one;
            lblRt.offsetMin = new Vector2(10f, 4f);
            lblRt.offsetMax = new Vector2(-10f, -4f);

            label = lblGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(label, MinTextSize, Color.white, true);
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Wrap;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.raycastTarget = false;

            return btn;
        }

        private void UpdateTopRightPosition()
        {
            if (cardRect == null) return;
            RectTransform rootRect = transform as RectTransform;
            float availWidth = rootRect != null && rootRect.rect.width > 0f ? rootRect.rect.width : 1280f;
            float width = Mathf.Min(CardWidth, Mathf.Max(280f, availWidth - 32f));

            float headerBottom = Mathf.Max(104f, RestaurantHUDPresentation.HeaderPixels + 12f);
            if (QuestHUDTrackerUI.Instance != null && QuestHUDTrackerUI.Instance.IsVisible)
            {
                headerBottom += QuestHUDTrackerUI.CardHeight + 10f;
            }

            cardRect.anchorMin = Vector2.one;
            cardRect.anchorMax = Vector2.one;
            cardRect.pivot = Vector2.one;
            cardRect.sizeDelta = new Vector2(width, 0f);
            cardRect.anchoredPosition = new Vector2(-16f, -headerBottom);
        }

        public void Mostrar(RecuerdoDefinicion def, Action<string> onChoose, Action onTimeout)
        {
            if (def == null) return;
            EnsureBuilt();
            if (finalPhraseRoutine != null)
            {
                StopCoroutine(finalPhraseRoutine);
                finalPhraseRoutine = null;
            }

            currentDef = def;
            onChooseCallback = onChoose;
            onTimeoutCallback = onTimeout;
            remainingTimeout = TimeoutSeconds;
            gamepadAcceptGuardRemaining = EntradaActual.Tipo == TipoEntrada.Mando ? GamepadAcceptGuardSeconds : 0f;
            awaitingChoice = true;

            titleText.text = def.titulo;
            bodyText.text = FormatearLineas(def);
            btnOptionAText.text = def.opcionATexto;
            btnOptionBText.text = def.opcionBTexto;

            Sprite portrait = ResolvePortrait(def.hablantePrincipal);
            portraitImage.sprite = portrait;
            portraitImage.enabled = portrait != null;

            buttonsContainer.SetActive(true);
            cardRect.gameObject.SetActive(true);
            if (canvasGroup != null) canvasGroup.alpha = 1f;
            UpdateTopRightPosition();

            if (EntradaActual.Tipo == TipoEntrada.Mando)
            {
                if (EventSystem.current != null && btnOptionA != null)
                {
                    EventSystem.current.SetSelectedGameObject(btnOptionA.gameObject);
                }
            }
            else
            {
                ClearSelectionIfOwned();
            }
        }

        public void SelectOption(string opcion)
        {
            if (!awaitingChoice || currentDef == null) return;
            if (EntradaActual.Tipo == TipoEntrada.Mando && gamepadAcceptGuardRemaining > 0f) return;
            awaitingChoice = false;

            string norm = string.Equals(opcion, "B", StringComparison.OrdinalIgnoreCase) ? "B" : "A";
            string finalLine = norm == "B" ? currentDef.fraseFinalB : currentDef.fraseFinalA;

            onChooseCallback?.Invoke(norm);
            onChooseCallback = null;
            onTimeoutCallback = null;

            buttonsContainer.SetActive(false);
            bodyText.text = finalLine;

            if (Application.isPlaying)
            {
                finalPhraseRoutine = StartCoroutine(HideAfterFinalPhrase());
            }
            else
            {
                HideImmediate();
            }
        }

        private IEnumerator HideAfterFinalPhrase()
        {
            yield return new WaitForSecondsRealtime(FinalPhraseSeconds);
            finalPhraseRoutine = null;
            HideImmediate();
        }

        private void Update()
        {
            TickTimers(Time.unscaledDeltaTime);
        }

        public void TickTimers(float unscaledDeltaTime)
        {
            if (!awaitingChoice || !IsVisible) return;
            if (PauseMenuUI.IsPaused) return;

            float dt = Mathf.Max(0f, unscaledDeltaTime);
            if (gamepadAcceptGuardRemaining > 0f)
            {
                gamepadAcceptGuardRemaining = Mathf.Max(0f, gamepadAcceptGuardRemaining - dt);
            }

            remainingTimeout -= dt;
            if (remainingTimeout <= 0f)
            {
                awaitingChoice = false;
                var cb = onTimeoutCallback;
                onChooseCallback = null;
                onTimeoutCallback = null;
                HideImmediate();
                cb?.Invoke();
            }
        }

        public void HideImmediate()
        {
            awaitingChoice = false;
            gamepadAcceptGuardRemaining = 0f;
            ClearSelectionIfOwned();
            if (cardRect != null) cardRect.gameObject.SetActive(false);
            if (canvasGroup != null) canvasGroup.alpha = 0f;
        }

        private void ClearSelectionIfOwned()
        {
            EventSystem es = EventSystem.current;
            if (es == null) return;
            GameObject selected = es.currentSelectedGameObject;
            if (selected == null) return;
            if ((btnOptionA != null && selected == btnOptionA.gameObject) ||
                (btnOptionB != null && selected == btnOptionB.gameObject))
            {
                es.SetSelectedGameObject(null);
            }
        }

        private static string FormatearLineas(RecuerdoDefinicion def)
        {
            if (def.lineas == null || def.lineas.Length == 0) return string.Empty;
            var sb = new StringBuilder();
            for (int i = 0; i < def.lineas.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                string nombre = RecuerdosDefiniciones.SpeakerDisplayName(def.lineas[i].hablante);
                sb.Append(nombre).Append(": ").Append(def.lineas[i].texto);
            }
            return sb.ToString();
        }

        private static Sprite ResolvePortrait(RecuerdoSpeaker speaker)
        {
            string charId = RecuerdosDefiniciones.SpeakerCharacterId(speaker);
            Sprite p = V8IdentityResolver.GetPortrait(charId);
            if (p != null) return p;

            p = Resources.Load<Sprite>("UI/Phone/Avatars/" + charId);
            if (p != null) return p;
            return Resources.Load<Sprite>("UI/Phone/avatar_" + charId);
        }
    }
}
