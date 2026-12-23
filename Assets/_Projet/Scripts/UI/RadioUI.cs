using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using VillaDelChef.Narrative;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using Headline = VillaDelChef.Narrative.RadioHeadline;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel de Radio Local en el teléfono (pestaña "Radio Local").
    /// Lista titulares con texto, día, estado escuchado/no.
    /// Botón "Escuchar" marca heard y reproduce SFX opcional.
    /// Responsive 16:9/20:9 con ScrollRect.
    /// </summary>
    public class RadioUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private RectTransform contentRect;
        [SerializeField] private GameObject headlineItemPrefab;
        [SerializeField] private TextMeshProUGUI emptyStateText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Button closeButton;

        [Header("Visual Settings")]
        [SerializeField] private Color unheardColor = new Color(0.95f, 0.85f, 0.3f); // Dorado suave
        [SerializeField] private Color heardColor = new Color(0.7f, 0.7f, 0.7f);     // Gris
        [SerializeField] private float itemHeight = 120f;
        [SerializeField] private float itemSpacing = 8f;

        private List<GameObject> _spawnedItems = new List<GameObject>();
        private bool _isInitialized = false;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            ValidateReferences();
        }

        private void Start()
        {
            Initialize();
        }

        private void OnEnable()
        {
            if (_isInitialized) RefreshUI();
        }

        private void ValidateReferences()
        {
            if (headlineItemPrefab == null)
            {
                Debug.LogError("[RadioUI] headlineItemPrefab no asignado. Crea un prefab con: Text (headline), Text (day), Text (status), Button (Escuchar).");
            }
            if (scrollRect == null) scrollRect = GetComponentInChildren<ScrollRect>();
            if (contentRect == null && scrollRect != null) contentRect = scrollRect.content;
        }

        private void Initialize()
        {
            if (_isInitialized) return;

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);

            // Suscribirse a eventos de radio para auto-refrescar
            // Nota: CustomRadioManager no tiene eventos públicos, refrescamos al abrir

            _isInitialized = true;
            RefreshUI();
        }

        public void Show()
        {
            if (panelRoot != null) panelRoot.SetActive(true);
            RefreshUI();

            // Asegurar que el scroll está arriba
            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 1f;
        }

        public void Hide()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
        }

        public void Toggle()
        {
            if (panelRoot != null && panelRoot.activeSelf)
                Hide();
            else
                Show();
        }

        /// <summary>
        /// Refresca la lista de titulares desde CustomRadioManager.
        /// </summary>
        public void RefreshUI()
        {
            if (CustomRadioManager.Instance == null)
            {
                Debug.LogWarning("[RadioUI] CustomRadioManager.Instance es null");
                SetEmptyState(true, "Radio no disponible");
                return;
            }

            var headlines = CustomRadioManager.Instance.GetAllHeadlines();
            ClearItems();

            if (headlines.Count == 0)
            {
                SetEmptyState(true, "Sin titulares aún.\nLa radio se actualiza al cerrar turno.");
                return;
            }

            SetEmptyState(false, "");

            foreach (var headline in headlines)
            {
                CreateHeadlineItem(headline);
            }

            // Forzar layout rebuild
            Canvas.ForceUpdateCanvases();
            if (contentRect != null)
                LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
        }

        private void ClearItems()
        {
            foreach (var item in _spawnedItems)
            {
                if (item != null) Destroy(item);
            }
            _spawnedItems.Clear();
        }

        private void SetEmptyState(bool show, string message)
        {
            if (emptyStateText != null)
            {
                emptyStateText.gameObject.SetActive(show);
                if (show) emptyStateText.text = message;
            }
            if (scrollRect != null) scrollRect.gameObject.SetActive(!show);
        }

        private void CreateHeadlineItem(RadioHeadline headline)
        {
            if (headlineItemPrefab == null || contentRect == null) return;

            GameObject item = Instantiate(headlineItemPrefab, contentRect);
            _spawnedItems.Add(item);

            // Buscar componentes en el prefab
            var textHeadline = (item.transform.Find("Text_Headline") is var transformRef && transformRef != null ? transformRef.GetComponent<TextMeshProUGUI>() : null);
            var textDay = (item.transform.Find("Text_Day") is var transformRef2 && transformRef2 != null ? transformRef2.GetComponent<TextMeshProUGUI>() : null);
            var textStatus = (item.transform.Find("Text_Status") is var transformRef3 && transformRef3 != null ? transformRef3.GetComponent<TextMeshProUGUI>() : null);
            var btnListen = (item.transform.Find("Button_Listen") is var transformRef4 && transformRef4 != null ? transformRef4.GetComponent<Button>() : null);
            var bgImage = item.GetComponent<Image>();

            // Configurar textos
            if (textHeadline != null)
                textHeadline.text = headline.text;

            if (textDay != null)
            {
                string dayStr = $"Día {headline.dayGenerated}";
                textDay.text = dayStr;
            }

            if (textStatus != null)
            {
                textStatus.text = headline.isHeard ? "✓ Escuchado" : "● Nuevo";
                textStatus.color = headline.isHeard ? heardColor : unheardColor;
            }

            // Configurar botón escuchar
            if (btnListen != null)
            {
                btnListen.gameObject.SetActive(!headline.isHeard);
                btnListen.onClick.RemoveAllListeners();
                string capturedId = headline.headlineId;
                btnListen.onClick.AddListener(() => OnListenClicked(capturedId));
            }

            // Color de fondo según estado
            if (bgImage != null)
            {
                bgImage.color = headline.isHeard
                    ? new Color(0.2f, 0.2f, 0.2f, 0.5f)
                    : new Color(0.3f, 0.25f, 0.1f, 0.6f);
            }

            // Ajustar altura del content
            if (contentRect != null)
            {
                float totalHeight = _spawnedItems.Count * (itemHeight + itemSpacing) + itemSpacing;
                contentRect.sizeDelta = new Vector2(contentRect.sizeDelta.x, totalHeight);
            }
        }

        private void OnListenClicked(string headlineId)
        {
            if (CustomRadioManager.Instance != null)
            {
                CustomRadioManager.Instance.MarkAsHeard(headlineId);

                // Reproducir SFX de estática de radio (opcional)
                if (AudioManager.Instance != null)
                {
                    AudioManager.Instance.PlaySFX(GetRadioStaticClip(), 0.4f);
                }

                // Feedback visual flotante
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(
                    "📻 Titular escuchado",
                    Vector3.up * 1.5f,
                    new Color(0.9f, 0.8f, 0.2f)
                );

                RefreshUI();
            }
        }

        private AudioClip GetRadioStaticClip()
        {
            // Intentar obtener clip de estática desde Resources o AudioManager
            // Fallback: usar buttonClickSFX si no hay clip dedicado
            return (Resources.Load<AudioClip>("Audio/SFX/radio_static") is var audioClipRef && audioClipRef != null ? audioClipRef : 
                   (AudioManager.Instance != null ? AudioManager.Instance.buttonClickSFX : null));
        }

        // ==================== RESPONSIVE HANDLING ====================

        private void OnRectTransformDimensionsChange()
        {
            // Rebuild layout cuando cambia el tamaño de pantalla (rotación, safe area)
            if (_isInitialized && panelRoot != null && panelRoot.activeSelf)
            {
                Canvas.ForceUpdateCanvases();
                if (contentRect != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(contentRect);
            }
        }

        /// <summary>
        /// Método estático para crear el prefab del item de titular (helper para editor).
        /// </summary>
        public static GameObject CreateHeadlineItemPrefab(Transform parent = null)
        {
            var item = new GameObject("RadioHeadlineItem");
            if (parent != null) item.transform.SetParent(parent, false);

            var rect = item.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0, 1);
            rect.anchorMax = new Vector2(1, 1);
            rect.pivot = new Vector2(0.5f, 1);
            rect.sizeDelta = new Vector2(0, 120);

            var bg = item.AddComponent<Image>();
            bg.color = new Color(0.2f, 0.2f, 0.2f, 0.5f);
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/panel_bg_9slice");

            // Layout vertical
            var layout = item.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 12, 12);
            layout.spacing = 8;
            layout.childControlHeight = true;
            layout.childControlWidth = true;

            // Texto titular
            var txtHeadline = CreateText(item.transform, "Text_Headline", "Titular de radio...", 16, TextAlignmentOptions.TopLeft, FontStyles.Bold);
            txtHeadline.rectTransform.anchorMin = new Vector2(0, 1);
            txtHeadline.rectTransform.anchorMax = new Vector2(1, 1);
            txtHeadline.rectTransform.pivot = new Vector2(0, 1);

            // Row inferior: día + estado + botón
            var row = new GameObject("Row_Bottom");
            row.transform.SetParent(item.transform, false);
            var rowRect = row.AddComponent<RectTransform>();
            rowRect.anchorMin = new Vector2(0, 0);
            rowRect.anchorMax = new Vector2(1, 0);
            rowRect.pivot = new Vector2(0.5f, 0);
            rowRect.sizeDelta = new Vector2(0, 30);

            var hLayout = row.AddComponent<HorizontalLayoutGroup>();
            hLayout.childAlignment = TextAnchor.MiddleLeft;
            hLayout.spacing = 12;
            hLayout.childControlWidth = true;

            CreateText(row.transform, "Text_Day", "Día 1", 14, TextAlignmentOptions.Left);
            CreateText(row.transform, "Text_Status", "● Nuevo", 14, TextAlignmentOptions.Left, FontStyles.Italic);

            // Spacer
            var spacer = new GameObject("Spacer");
            spacer.transform.SetParent(row.transform, false);
            var spacerRect = spacer.AddComponent<RectTransform>();
            var spacerLayout = spacer.AddComponent<LayoutElement>();
            spacerLayout.flexibleWidth = 1;

            // Botón escuchar
            var btn = CreateButton(row.transform, "Button_Listen", "Escuchar", 14);
            var btnRect = btn.GetComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(100, 30);

            return item;
        }

        private static TextMeshProUGUI CreateText(Transform parent, string name, string text, int fontSize, TextAlignmentOptions alignment, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.alignment = alignment;
            tmp.fontStyle = style;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static GameObject CreateButton(Transform parent, string name, string text, int fontSize)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var btn = go.AddComponent<Button>();
            var img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.5f, 0.8f, 0.8f);
            img.sprite = Resources.Load<Sprite>("UI/Sprites/button_9slice");

            var txt = CreateText(go.transform, "Text", text, fontSize, TextAlignmentOptions.Center, FontStyles.Bold);
            txt.rectTransform.anchorMin = Vector2.zero;
            txt.rectTransform.anchorMax = Vector2.one;
            txt.rectTransform.sizeDelta = Vector2.zero;
            txt.rectTransform.anchoredPosition = Vector2.zero;

            return go;
        }
    }
}