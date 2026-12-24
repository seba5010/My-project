using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using TMPro;
using VillaDelChef.Narrative;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using Postal = VillaDelChef.Narrative.AlbumPostal;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Panel de Álbum en el teléfono (pestaña "Álbum").
    /// Grid de postales (miniatura + caption + día).
    /// Botón "Capturar postal" (si CanCaptureToday()).
    /// Responsive grid 16:9/20:9.
    /// </summary>
    public class AlbumUI : MonoBehaviour
    {
        [Header("UI References")]
        [SerializeField] private GameObject panelRoot;
        [SerializeField] private ScrollRect scrollRect;
        [SerializeField] private GridLayoutGroup gridLayout;
        [SerializeField] private GameObject postalItemPrefab;
        [SerializeField] private GameObject captureButtonPrefab;
        [SerializeField] private TextMeshProUGUI emptyStateText;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private TextMeshProUGUI countText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Button captureButton;

        [Header("Visual Settings")]
        [SerializeField] private int columns16x9 = 2;
        [SerializeField] private int columns20x9 = 3;
        [SerializeField] private float cellSize = 280f;
        [SerializeField] private float cellSpacing = 12f;
        [SerializeField] private Color captureAvailableColor = new Color(0.2f, 0.7f, 0.3f);
        [SerializeField] private Color captureUnavailableColor = new Color(0.5f, 0.5f, 0.5f);

        private List<GameObject> _spawnedItems = new List<GameObject>();
        private GameObject _captureButtonInstance;
        private bool _isInitialized = false;
        private float _lastAspectRatio = 0f;

        private void Awake()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            ValidateReferences();
        }

        private void Start()
        {
            if (_isInitialized) return;
            Initialize();
            if (panelRoot != null && panelRoot.activeInHierarchy) RefreshUI();
        }

        private static AlbumUI visibleAlbum;
        private GameObject activeModal;
        private sealed class TrackedTmpEntry
        {
            public WeakReference<TextMeshProUGUI> Target;
            public int BaseSize;
        }
        private readonly List<TrackedTmpEntry> _trackedTmpTexts = new List<TrackedTmpEntry>();

        internal static bool IsVisible => visibleAlbum != null && visibleAlbum.panelRoot != null &&
                                          visibleAlbum.panelRoot.activeInHierarchy;

        private void HandleBack(bool? pressed = null)
        {
            if (visibleAlbum != this || !IsVisible || !EscapeRouter.TryConsume(EscapePriority.Dialog, pressed)) return;
            if (activeModal != null) CloseModal();
            else Hide();
        }

        private void CloseModal()
        {
            fullImage.Clear();
            if (activeModal == null) return;
            activeModal.SetActive(false);
            if (Application.isPlaying) Destroy(activeModal);
            else DestroyImmediate(activeModal);
            activeModal = null;
        }

        private void Update()
        {
            HandleBack(EscapeRouter.IsBackOrEscapePressedThisFrame());
            // Detectar cambio de aspect ratio (rotación, resize)
            float currentAspect = (float)Screen.width / Screen.height;
            if (Mathf.Abs(currentAspect - _lastAspectRatio) > 0.01f)
            {
                _lastAspectRatio = currentAspect;
                UpdateGridColumns();
            }
        }

        private void OnEnable()
        {
            UIFontHelper.OnTextScaleChanged -= HandleTextScaleChanged;
            UIFontHelper.OnTextScaleChanged += HandleTextScaleChanged;
            RefreshTmpTextScales();
            if (_isInitialized && panelRoot != null && panelRoot.activeInHierarchy) RefreshUI();
        }

        private void OnDisable()
        {
            UIFontHelper.OnTextScaleChanged -= HandleTextScaleChanged;
            thumbnails.Clear();
        }

        private void HandleTextScaleChanged(float _)
        {
            RefreshTmpTextScales();
        }

        private void RegisterAndScaleTmp(TextMeshProUGUI tmp, int baseSize)
        {
            if (tmp == null || baseSize <= 0) return;
            int clampedBase = Mathf.Max(14, baseSize);
            tmp.fontSize = UIFontHelper.ScaleFontSize(clampedBase, 14);

            for (int i = _trackedTmpTexts.Count - 1; i >= 0; i--)
            {
                if (!_trackedTmpTexts[i].Target.TryGetTarget(out TextMeshProUGUI existing) || existing == null)
                {
                    _trackedTmpTexts.RemoveAt(i);
                    continue;
                }
                if (ReferenceEquals(existing, tmp))
                {
                    _trackedTmpTexts[i].BaseSize = clampedBase;
                    return;
                }
            }

            _trackedTmpTexts.Add(new TrackedTmpEntry
            {
                Target = new WeakReference<TextMeshProUGUI>(tmp),
                BaseSize = clampedBase
            });
        }

        private void RefreshTmpTextScales()
        {
            for (int i = _trackedTmpTexts.Count - 1; i >= 0; i--)
            {
                if (!_trackedTmpTexts[i].Target.TryGetTarget(out TextMeshProUGUI tmp) || tmp == null)
                {
                    _trackedTmpTexts.RemoveAt(i);
                    continue;
                }
                tmp.fontSize = UIFontHelper.ScaleFontSize(_trackedTmpTexts[i].BaseSize, 14);
            }
        }

        private void OnRectTransformDimensionsChange()
        {
            if (_isInitialized && panelRoot != null && panelRoot.activeSelf)
            {
                UpdateGridColumns();
                Canvas.ForceUpdateCanvases();
            }
        }

        private void ValidateReferences()
        {
            if (postalItemPrefab == null)
            {
                Debug.LogError("[AlbumUI] postalItemPrefab no asignado. Crea un prefab con: Image (miniatura), Text (caption), Text (day), Button (ver).");
            }
            if (scrollRect == null) scrollRect = GetComponentInChildren<ScrollRect>();
            if (gridLayout == null && scrollRect != null) gridLayout = scrollRect.content.GetComponent<GridLayoutGroup>();
        }

        private void Initialize()
        {
            if (_isInitialized) return;

            if (closeButton != null)
                closeButton.onClick.AddListener(Hide);

            if (captureButton != null)
                captureButton.onClick.AddListener(OnCaptureClicked);

            // Configurar GridLayoutGroup si no existe
            if (gridLayout == null && scrollRect != null && scrollRect.content != null)
            {
                gridLayout = scrollRect.content.gameObject.AddComponent<GridLayoutGroup>();
                gridLayout.cellSize = new Vector2(cellSize, cellSize);
                gridLayout.spacing = new Vector2(cellSpacing, cellSpacing);
                gridLayout.startCorner = GridLayoutGroup.Corner.UpperLeft;
                gridLayout.startAxis = GridLayoutGroup.Axis.Horizontal;
                gridLayout.childAlignment = TextAnchor.UpperCenter;
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            }

            UpdateGridColumns();
            _lastAspectRatio = (float)Screen.width / Screen.height;
            _isInitialized = true;
        }

        private void UpdateGridColumns()
        {
            if (gridLayout == null) return;

            float aspect = (float)Screen.width / Screen.height;
            int columns = aspect > 1.8f ? columns20x9 : columns16x9; // 20:9 ≈ 2.22, 16:9 ≈ 1.78
            gridLayout.constraintCount = columns;

            // Ajustar cellSize para llenar ancho disponible
            RectTransform contentRect = scrollRect.content;
            if (contentRect != null)
            {
                float contentWidth = contentRect.rect.width;
                float totalSpacing = (columns - 1) * cellSpacing;
                float availableWidth = contentWidth - totalSpacing - gridLayout.padding.horizontal;
                float newCellSize = Mathf.Floor(availableWidth / columns);
                gridLayout.cellSize = new Vector2(newCellSize, newCellSize);
            }
        }

        public void Show()
        {
            if (!_isInitialized) Initialize();
            if (panelRoot != null) panelRoot.SetActive(true);
            visibleAlbum = this;
            RefreshUI();
            UpdateGridColumns();

            if (scrollRect != null)
                scrollRect.verticalNormalizedPosition = 1f;

            if (closeButton != null)
                closeButton.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            CloseModal();
            ClearItems();
            if (visibleAlbum == this) visibleAlbum = null;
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
        /// Refresca la grid de postales desde AlbumService.
        /// </summary>
        public void RefreshUI()
        {
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            if (AlbumService.Instance == null)
            {
                Debug.LogWarning("[AlbumUI] AlbumService.Instance es null");
                SetEmptyState(true, "Álbum no disponible");
                UpdateCaptureButtonState();
                return;
            }

            var postals = AlbumService.Instance.GetPostalsReverse(); // Más recientes primero
            ClearItems();

            if (postals.Count == 0)
            {
                SetEmptyState(true, "Álbum vacío.\nCaptura tu primera postal al lograr un hito.");
                UpdateCaptureButtonState();
                return;
            }

            SetEmptyState(false, "");
            UpdateCountText(postals.Count);

            foreach (var postal in postals)
            {
                CreatePostalItem(postal);
            }

            // Añadir botón de captura al final si hay espacio o siempre visible
            CreateCaptureButton();

            Canvas.ForceUpdateCanvases();
        }

        private void ClearItems()
        {
            thumbnails.Clear();
            foreach (var item in _spawnedItems)
            {
                if (item != null)
                {
                    if (Application.isPlaying) Destroy(item);
                    else DestroyImmediate(item);
                }
            }
            _spawnedItems.Clear();

            if (_captureButtonInstance != null)
            {
                if (Application.isPlaying) Destroy(_captureButtonInstance);
                else DestroyImmediate(_captureButtonInstance);
                _captureButtonInstance = null;
            }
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

        private void UpdateCountText(int count)
        {
            if (countText != null)
                countText.text = $"{count} / 50 postales";
        }

        private void CreatePostalItem(AlbumPostal postal)
        {
            if (postalItemPrefab == null || gridLayout == null) return;

            GameObject item = Instantiate(postalItemPrefab, gridLayout.transform);
            _spawnedItems.Add(item);

            // Buscar componentes
            var imgThumbnail = (item.transform.Find("Image_Thumbnail") is var transformRef && transformRef != null ? transformRef.GetComponent<Image>() : null);
            var txtCaption = (item.transform.Find("Text_Caption") is var transformRef2 && transformRef2 != null ? transformRef2.GetComponent<TextMeshProUGUI>() : null);
            var txtDay = (item.transform.Find("Text_Day") is var transformRef3 && transformRef3 != null ? transformRef3.GetComponent<TextMeshProUGUI>() : null);
            var txtStyle = (item.transform.Find("Text_Style") is var transformRef4 && transformRef4 != null ? transformRef4.GetComponent<TextMeshProUGUI>() : null);
            var btnView = (item.transform.Find("Button_View") is var transformRef5 && transformRef5 != null ? transformRef5.GetComponent<Button>() : null);
            var bgImage = item.GetComponent<Image>();

            // Configurar miniatura (screenshot si existe, sino placeholder por identityStyle)
            if (imgThumbnail != null)
            {
                if (!string.IsNullOrEmpty(postal.screenshotPath) && FileExists(postal.screenshotPath))
                {
                    imgThumbnail.enabled = imgThumbnail.sprite != null;
                    // Cargar texture desde archivo (async en producción, sync aquí para simplicidad)
                    thumbnails.Load(imgThumbnail, postal.screenshotPath, this, true);
                }
                else
                {
                    // Placeholder basado en identityStyle
                    imgThumbnail.sprite = GetPlaceholderSprite(postal.identityStyle);
                    imgThumbnail.color = GetStyleColor(postal.identityStyle);
                    imgThumbnail.enabled = imgThumbnail.sprite != null;
                }
            }

            // Configurar textos
            if (txtCaption != null)
            {
                txtCaption.text = TruncateCaption(postal.caption, 2);
                RegisterAndScaleTmp(txtCaption, 14);
            }

            if (txtDay != null)
            {
                txtDay.text = $"Día {postal.dayCaptured}";
                RegisterAndScaleTmp(txtDay, 14);
            }

            if (txtStyle != null)
            {
                txtStyle.text = postal.identityStyle;
                txtStyle.color = GetStyleColor(postal.identityStyle);
                RegisterAndScaleTmp(txtStyle, 14);
            }

            // Botón ver (expandir)
            if (btnView != null)
            {
                btnView.onClick.RemoveAllListeners();
                string capturedId = postal.postalId;
                btnView.onClick.AddListener(() => OnPostalViewClicked(capturedId));
            }

            // Fondo
            if (bgImage != null)
            {
                bgImage.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
            }
        }

        // La vista ampliada puede seguir abierta durante una actualizacion de la grilla.
        private sealed class PostalImages
        {
            private readonly HashSet<UnityWebRequest> pending = new HashSet<UnityWebRequest>();
            private readonly List<Sprite> owned = new List<Sprite>();

            public void Load(Image target, string path, AlbumUI album, bool thumbnail)
            {
                var request = UnityWebRequestTexture.GetTexture("file://" + path.Replace('\\', '/'), true);
                pending.Add(request);
                request.SendWebRequest().completed += _ =>
                {
                    if (!pending.Remove(request)) return; // Cancelada al cerrar.
                    using (request)
                    {
                        if (request.result == UnityWebRequest.Result.Success)
                        {
                            var texture = DownloadHandlerTexture.GetContent(request);
                            if (target == null)
                            {
                                if (texture != null) Destroy(texture);
                                return;
                            }
                            if (texture != null)
                            {
                                var sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height),
                                    new Vector2(0.5f, 0.5f), 100f);
                                owned.Add(sprite);
                                target.sprite = sprite;
                                if (thumbnail) target.color = Color.white;
                                target.enabled = true;
                            }
                        }
                        else if (target != null)
                        {
                            if (thumbnail)
                            {
                                Debug.LogWarning($"[AlbumUI] Error cargando thumbnail: {request.error}");
                                target.sprite = album.GetPlaceholderSprite("default");
                            }
                            target.enabled = thumbnail && target.sprite != null;
                        }
                    }
                };
            }

            public void Clear()
            {
                if (pending.Count > 0)
                {
                    var cancelled = new List<UnityWebRequest>(pending);
                    pending.Clear();
                    foreach (var request in cancelled)
                    {
                        request.Abort();
                        request.Dispose();
                    }
                }
                foreach (var sprite in owned) ReleaseImage(sprite);
                owned.Clear();
            }
        }

        private readonly PostalImages thumbnails = new PostalImages();
        private readonly PostalImages fullImage = new PostalImages();
        private Sprite defaultPlaceholder;

        private static void ReleaseImage(Sprite sprite)
        {
            if (sprite == null) return;
            var texture = sprite.texture;
            if (Application.isPlaying) { Destroy(sprite); Destroy(texture); }
            else { DestroyImmediate(sprite); DestroyImmediate(texture); }
        }

        private void OnDestroy()
        {
            thumbnails.Clear();
            fullImage.Clear();
            ReleaseImage(defaultPlaceholder);
            if (visibleAlbum == this) visibleAlbum = null;
        }

        private bool FileExists(string path)
        {
            try
            {
                return System.IO.File.Exists(path);
            }
            catch
            {
                return false;
            }
        }

        private Sprite GetPlaceholderSprite(string identityStyle)
        {
            // Intentar cargar desde Resources
            string resourcePath = $"UI/Album/placeholder_{identityStyle.ToLower()}";
            var sprite = Resources.Load<Sprite>(resourcePath);
            if (sprite != null) return sprite;

            // Fallback genérico
            return (Resources.Load<Sprite>("UI/Album/placeholder_default") is var spriteRef && spriteRef != null ? spriteRef : CreateDefaultPlaceholder());
        }

        private Sprite CreateDefaultPlaceholder()
        {
            if (defaultPlaceholder != null) return defaultPlaceholder;
            // Crear texture procedural simple
            var tex = new Texture2D(64, 64, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Color baseColor = GetStyleColor("default");
            for (int x = 0; x < 64; x++)
                for (int y = 0; y < 64; y++)
                    tex.SetPixel(x, y, baseColor);
            tex.Apply();
            return defaultPlaceholder = Sprite.Create(tex, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 16f);
        }

        private Color GetStyleColor(string identityStyle)
        {
            return identityStyle switch
            {
                "Familiar" => new Color(0.9f, 0.7f, 0.3f),      // Dorado cálido
                "Tradicional" => new Color(0.6f, 0.4f, 0.2f),   // Marrón tierra
                "Agil" => new Color(0.3f, 0.7f, 0.9f),          // Azul rápido
                "HuertoRegional" => new Color(0.3f, 0.8f, 0.4f), // Verde huerta
                "Mixto" => new Color(0.7f, 0.7f, 0.7f),         // Gris neutro
                _ => new Color(0.5f, 0.5f, 0.5f)
            };
        }

        private string TruncateCaption(string caption, int maxLines)
        {
            if (string.IsNullOrEmpty(caption)) return "";
            // Simple truncación por caracteres (aprox 2 líneas ~ 80 chars)
            int maxChars = maxLines * 40;
            if (caption.Length <= maxChars) return caption;
            return caption.Substring(0, maxChars - 3) + "...";
        }

        private void CreateCaptureButton()
        {
            bool canCapture = AlbumService.Instance.CanCaptureToday(out string reason);

            if (captureButtonPrefab != null && gridLayout != null)
            {
                _captureButtonInstance = Instantiate(captureButtonPrefab, gridLayout.transform);
                _spawnedItems.Add(_captureButtonInstance);

                var btn = _captureButtonInstance.GetComponent<Button>();
                var txt = _captureButtonInstance.GetComponentInChildren<TextMeshProUGUI>();
                var img = _captureButtonInstance.GetComponent<Image>();

                if (btn != null)
                {
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(OnCaptureClicked);
                    btn.interactable = canCapture;
                }

                if (txt != null)
                {
                    txt.text = canCapture ? "📸 Capturar Postal" : "⏳ Mañana podrás capturar";
                }

                if (img != null)
                {
                    img.color = canCapture ? captureAvailableColor : captureUnavailableColor;
                }
            }
            else if (captureButton != null)
            {
                // Usar botón fijo fuera del grid
                captureButton.gameObject.SetActive(true);
                captureButton.interactable = canCapture;
                var txt = captureButton.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                    txt.text = canCapture ? "📸 Capturar Postal" : "⏳ Mañana podrás capturar";
                var img = captureButton.GetComponent<Image>();
                if (img != null)
                    img.color = canCapture ? captureAvailableColor : captureUnavailableColor;
            }

            UpdateCaptureButtonState();
        }

        private void UpdateCaptureButtonState()
        {
            if (AlbumService.Instance == null) return;

            bool canCapture = AlbumService.Instance.CanCaptureToday(out string reason);

            if (captureButton != null && captureButton.gameObject.activeSelf)
            {
                captureButton.interactable = canCapture;
                var txt = captureButton.GetComponentInChildren<TextMeshProUGUI>();
                if (txt != null)
                    txt.text = canCapture ? "📸 Capturar Postal" : $"⏳ {reason}";
            }

            if (_captureButtonInstance != null)
            {
                var btn = _captureButtonInstance.GetComponent<Button>();
                var txt = _captureButtonInstance.GetComponentInChildren<TextMeshProUGUI>();
                var img = _captureButtonInstance.GetComponent<Image>();

                if (btn != null) btn.interactable = canCapture;
                if (txt != null) txt.text = canCapture ? "📸 Capturar Postal" : "⏳ Mañana podrás capturar";
                if (img != null) img.color = canCapture ? captureAvailableColor : captureUnavailableColor;
            }
        }

        private void OnCaptureClicked()
        {
            if (AlbumService.Instance == null) return;

            bool canCapture = AlbumService.Instance.CanCaptureToday(out string reason);
            if (!canCapture)
            {
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(
                    reason,
                    Vector3.up * 1.5f,
                    new Color(0.9f, 0.4f, 0.2f)
                );
                return;
            }

            // Mostrar confirmación con opción de screenshot
            ShowCaptureConfirmation();
        }

        private void ShowCaptureConfirmation()
        {
            // Crear modal simple de confirmación
            var modal = new GameObject("CaptureConfirmModal");
            activeModal = modal;
            modal.transform.SetParent(panelRoot.transform, false);
            var modalRect = modal.AddComponent<RectTransform>();
            modalRect.anchorMin = Vector2.zero;
            modalRect.anchorMax = Vector2.one;
            modalRect.sizeDelta = Vector2.zero;
            modalRect.anchoredPosition = Vector2.zero;

            var bg = modal.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.7f);
            bg.raycastTarget = true;
            AddModalBackdropClose(modal, bg);

            var panel = new GameObject("Panel");
            panel.transform.SetParent(modal.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.1f, 0.3f);
            panelRect.anchorMax = new Vector2(0.9f, 0.7f);
            panelRect.sizeDelta = Vector2.zero;

            var panelImg = panel.AddComponent<Image>();
            panelImg.color = new Color(0.15f, 0.15f, 0.15f, 0.95f);
            panelImg.sprite = Resources.Load<Sprite>("UI/Sprites/panel_bg_9slice");
            panelImg.raycastTarget = true;

            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(24, 24, 24, 24);
            layout.spacing = 16;
            layout.childAlignment = TextAnchor.MiddleCenter;

            // Título
            CreateModalText(panel.transform, "📸 Capturar Postal", 20, FontStyles.Bold);

            // Pregunta
            CreateModalText(panel.transform, "¿Incluir captura de la casona actual?\n(Se guarda localmente en tu dispositivo)", 16);

            // Toggle captura
            var toggleGo = CreateToggle(panel.transform, "Incluir captura", true, out Toggle toggle);

            // Botones
            var buttonRow = new GameObject("ButtonRow");
            buttonRow.transform.SetParent(panel.transform, false);
            var rowLayout = buttonRow.AddComponent<HorizontalLayoutGroup>();
            rowLayout.spacing = 12;
            rowLayout.childAlignment = TextAnchor.MiddleCenter;
            rowLayout.childControlWidth = true;

            CreateModalButton(buttonRow.transform, "Cancelar", CloseModal, new Color(0.6f, 0.3f, 0.3f));
            CreateModalButton(buttonRow.transform, "Capturar", () =>
            {
                bool includeScreenshot = toggle.isOn;
                var postal = AlbumService.Instance.CapturePostal(includeScreenshot);
                CloseModal();

                if (postal.HasValue)
                {
                    if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(
                        $"📸 Postal capturada: Día {postal.Value.dayCaptured}",
                        Vector3.up * 1.5f,
                        new Color(0.3f, 0.9f, 0.4f)
                    );
                    RefreshUI();
                }
            }, new Color(0.2f, 0.7f, 0.3f));

            AddModalCloseButton(panel.transform);
        }

        private void AddModalBackdropClose(GameObject modal, Image bg)
        {
            if (modal == null || bg == null) return;
            var bgBtn = modal.AddComponent<Button>();
            bgBtn.transition = Selectable.Transition.None;
            bgBtn.targetGraphic = bg;
            bgBtn.onClick.AddListener(CloseModal);
        }

        private Button AddModalCloseButton(Transform panel)
        {
            var closeGo = new GameObject("Btn_CloseX", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            closeGo.transform.SetParent(panel, false);

            var layoutElem = closeGo.GetComponent<LayoutElement>();
            layoutElem.ignoreLayout = true;

            var rt = closeGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.sizeDelta = new Vector2(48f, 48f);
            rt.anchoredPosition = new Vector2(-8f, -8f);

            var img = closeGo.GetComponent<Image>();
            img.color = new Color(0.75f, 0.25f, 0.20f, 1f);
            img.raycastTarget = true;

            var btn = closeGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(CloseModal);

            var tmp = CreateModalText(closeGo.transform, "✕", 20, FontStyles.Bold);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.sizeDelta = Vector2.zero;

            closeGo.transform.SetAsLastSibling();
            return btn;
        }

        private TextMeshProUGUI CreateModalText(Transform parent, string text, int fontSize, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject("Text");
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            RegisterAndScaleTmp(tmp, fontSize);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = style;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        private GameObject CreateToggle(Transform parent, string label, bool isOn, out Toggle toggle)
        {
            var go = new GameObject("Toggle_Screenshot");
            go.transform.SetParent(parent, false);

            var toggleComp = go.AddComponent<Toggle>();
            var bg = go.AddComponent<Image>();
            bg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/toggle_bg");

            var checkmark = new GameObject("Checkmark");
            checkmark.transform.SetParent(go.transform, false);
            var checkImg = checkmark.AddComponent<Image>();
            checkImg.color = Color.white;
            checkImg.sprite = Resources.Load<Sprite>("UI/Sprites/toggle_check");
            if (checkImg.sprite == null) checkImg.enabled = false;
            toggleComp.graphic = checkImg;

            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(go.transform, false);
            var labelTmp = labelGo.AddComponent<TextMeshProUGUI>();
            labelTmp.text = label;
            RegisterAndScaleTmp(labelTmp, 16);
            labelTmp.color = Color.white;
            labelTmp.alignment = TextAlignmentOptions.MidlineLeft;
            labelTmp.raycastTarget = false;

            var hLayout = go.AddComponent<HorizontalLayoutGroup>();
            hLayout.padding = new RectOffset(12, 12, 8, 8);
            hLayout.spacing = 12;
            hLayout.childAlignment = TextAnchor.MiddleLeft;

            var labelLayout = labelGo.AddComponent<LayoutElement>();
            labelLayout.flexibleWidth = 1;

            toggle = toggleComp;
            toggle.isOn = isOn;
            return go;
        }

        private void CreateModalButton(Transform parent, string text, System.Action onClick, Color color)
        {
            var go = new GameObject($"Btn_{text}");
            go.transform.SetParent(parent, false);

            var btn = go.AddComponent<Button>();
            var img = go.AddComponent<Image>();
            img.color = color;
            img.sprite = Resources.Load<Sprite>("UI/Sprites/button_9slice");

            var tmp = CreateModalText(go.transform, text, 16, FontStyles.Bold);
            tmp.rectTransform.anchorMin = Vector2.zero;
            tmp.rectTransform.anchorMax = Vector2.one;
            tmp.rectTransform.sizeDelta = Vector2.zero;

            var layout = go.AddComponent<LayoutElement>();
            layout.minWidth = 120;
            layout.minHeight = 44;

            btn.onClick.AddListener(() => onClick?.Invoke());
        }

        private void OnPostalViewClicked(string postalId)
        {
            var postal = (AlbumService.Instance is var albumServiceRef && albumServiceRef != null ? albumServiceRef.GetPostal(postalId) : (Postal?)null);
            if (!postal.HasValue) return;

            // Mostrar modal con postal completa
            ShowPostalDetailModal(postal.Value);
        }

        private void ShowPostalDetailModal(AlbumPostal postal)
        {
            var modal = new GameObject("PostalDetailModal");
            activeModal = modal;
            modal.transform.SetParent(panelRoot.transform, false);
            var modalRect = modal.AddComponent<RectTransform>();
            modalRect.anchorMin = Vector2.zero;
            modalRect.anchorMax = Vector2.one;
            modalRect.sizeDelta = Vector2.zero;
            modalRect.anchoredPosition = Vector2.zero;

            var bg = modal.AddComponent<Image>();
            bg.color = new Color(0, 0, 0, 0.8f);
            bg.raycastTarget = true;
            AddModalBackdropClose(modal, bg);

            var panel = new GameObject("Panel");
            panel.transform.SetParent(modal.transform, false);
            var panelRect = panel.AddComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(0.1f, 0.15f);
            panelRect.anchorMax = new Vector2(0.9f, 0.85f);
            panelRect.sizeDelta = Vector2.zero;

            var panelImg = panel.AddComponent<Image>();
            panelImg.color = new Color(0.1f, 0.1f, 0.1f, 0.95f);
            panelImg.sprite = Resources.Load<Sprite>("UI/Sprites/panel_bg_9slice");
            panelImg.raycastTarget = true;

            var layout = panel.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.spacing = 12;
            layout.childAlignment = TextAnchor.UpperCenter;

            // Imagen grande
            if (!string.IsNullOrEmpty(postal.screenshotPath) && FileExists(postal.screenshotPath))
            {
                var imgGo = new GameObject("Image_Full");
                imgGo.transform.SetParent(panel.transform, false);
                var img = imgGo.AddComponent<Image>();
                img.color = Color.white;
                img.enabled = false;
                var imgLayout = imgGo.AddComponent<LayoutElement>();
                imgLayout.minHeight = 300;
                imgLayout.preferredHeight = 300;
                fullImage.Load(img, postal.screenshotPath, this, false);
            }
            else
            {
                // Placeholder grande
                var imgGo = new GameObject("Image_Placeholder");
                imgGo.transform.SetParent(panel.transform, false);
                var img = imgGo.AddComponent<Image>();
                img.sprite = GetPlaceholderSprite(postal.identityStyle);
                img.color = GetStyleColor(postal.identityStyle);
                img.enabled = img.sprite != null;
                var imgLayout = imgGo.AddComponent<LayoutElement>();
                imgLayout.minHeight = 200;
                imgLayout.preferredHeight = 200;
            }

            // Caption completo
            var captionText = CreateModalText(panel.transform, postal.caption, 18);
            captionText.textWrappingMode = TextWrappingModes.Normal;

            // Metadatos
            var metaRow = new GameObject("MetaRow");
            metaRow.transform.SetParent(panel.transform, false);
            var metaLayout = metaRow.AddComponent<HorizontalLayoutGroup>();
            metaLayout.spacing = 24;
            metaLayout.childAlignment = TextAnchor.MiddleCenter;
            metaLayout.childControlWidth = true;

            CreateModalText(metaRow.transform, $"📅 Día {postal.dayCaptured}", 14, FontStyles.Italic);
            CreateModalText(metaRow.transform, $"🏷️ {postal.identityStyle}", 14, FontStyles.Italic);
            CreateModalText(metaRow.transform, $"🔖 {postal.layoutHash}", 14, FontStyles.Italic);

            // Botón cerrar
            CreateModalButton(panel.transform, "Cerrar", CloseModal, new Color(0.4f, 0.4f, 0.6f));

            // Botón eliminar (opcional)
            CreateModalButton(panel.transform, "Eliminar", () =>
            {
                if (AlbumService.Instance is var albumServiceRef && albumServiceRef != null) albumServiceRef.DeletePostal(postal.postalId);
                CloseModal();
                RefreshUI();
            }, new Color(0.7f, 0.3f, 0.3f));

            AddModalCloseButton(panel.transform);
        }


        // ==================== STATIC PREFAB CREATOR (Editor Helper) ====================

        /// <summary>
        /// Crea el prefab del item de postal para el editor.
        /// </summary>
        public static GameObject CreatePostalItemPrefab(Transform parent = null)
        {
            var item = new GameObject("AlbumPostalItem");
            if (parent != null) item.transform.SetParent(parent, false);

            var rect = item.AddComponent<RectTransform>();
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(280, 280);

            var bg = item.AddComponent<Image>();
            bg.color = new Color(0.15f, 0.15f, 0.15f, 0.8f);
            bg.sprite = Resources.Load<Sprite>("UI/Sprites/panel_bg_9slice");

            var layout = item.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(8, 8, 8, 8);
            layout.spacing = 8;
            layout.childAlignment = TextAnchor.UpperCenter;
            layout.childControlWidth = true;
            layout.childControlHeight = true;

            // Imagen miniatura
            var imgGo = new GameObject("Image_Thumbnail");
            imgGo.transform.SetParent(item.transform, false);
            var img = imgGo.AddComponent<Image>();
            img.color = new Color(0.3f, 0.3f, 0.3f, 0.5f);
            img.sprite = Resources.Load<Sprite>("UI/Sprites/placeholder_default");
            var imgLayout = imgGo.AddComponent<LayoutElement>();
            imgLayout.minHeight = 160;
            imgLayout.preferredHeight = 160;
            imgLayout.flexibleWidth = 1;

            // Descripción
            var txtCaption = CreateStaticText(imgGo.transform, "Text_Caption", "Descripción de la postal...", 14);
            txtCaption.rectTransform.SetParent(item.transform, false);
            txtCaption.textWrappingMode = TextWrappingModes.Normal;

            // Día
            var txtDay = CreateStaticText(item.transform, "Text_Day", "Día 1", 14, FontStyles.Italic);
            txtDay.color = new Color(0.7f, 0.7f, 0.7f);

            // Estilo
            var txtStyle = CreateStaticText(item.transform, "Text_Style", "Mixto", 14, FontStyles.Bold);
            txtStyle.color = new Color(0.5f, 0.8f, 0.9f);

            // Botón ver
            var btnGo = new GameObject("Button_View");
            btnGo.transform.SetParent(item.transform, false);
            var btn = btnGo.AddComponent<Button>();
            var btnImg = btnGo.AddComponent<Image>();
            btnImg.color = new Color(0.2f, 0.5f, 0.8f, 0.7f);
            btnImg.sprite = Resources.Load<Sprite>("UI/Sprites/button_9slice");
            var btnLayout = btnGo.AddComponent<LayoutElement>();
            btnLayout.minHeight = 44;
            btnLayout.minWidth = 100;

            var btnTxt = CreateStaticText(btnGo.transform, "Text", "Ver", 14, FontStyles.Bold);
            btnTxt.rectTransform.anchorMin = Vector2.zero;
            btnTxt.rectTransform.anchorMax = Vector2.one;
            btnTxt.rectTransform.sizeDelta = Vector2.zero;

            return item;
        }

        private static TextMeshProUGUI CreateStaticText(Transform parent, string name, string text, int fontSize, FontStyles style = FontStyles.Normal)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = UIFontHelper.ScaleFontSize(Mathf.Max(14, fontSize), 14);
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontStyle = style;
            tmp.color = Color.white;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.raycastTarget = false;
            return tmp;
        }

        /// <summary>
        /// Crea el prefab del botón de captura para el editor.
        /// </summary>
        public static GameObject CreateCaptureButtonPrefab(Transform parent = null)
        {
            var go = new GameObject("AlbumCaptureButton");
            if (parent != null) go.transform.SetParent(parent, false);

            var rect = go.AddComponent<RectTransform>();
            rect.sizeDelta = new Vector2(280, 116);

            var btn = go.AddComponent<Button>();
            var img = go.AddComponent<Image>();
            img.color = new Color(0.2f, 0.7f, 0.3f, 0.8f);
            img.sprite = Resources.Load<Sprite>("UI/Sprites/button_9slice");

            var layout = go.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(16, 16, 16, 16);
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.spacing = 8;

            var iconTxt = CreateStaticText(go.transform, "Icon", "📸", 32);
            var labelTxt = CreateStaticText(go.transform, "Label", "Capturar Postal", 16, FontStyles.Bold);
            var hintTxt = CreateStaticText(go.transform, "Hint", "Disponible tras lograr un hito", 14, FontStyles.Italic);
            hintTxt.color = new Color(0.8f, 0.8f, 0.8f);

            return go;
        }

        /// <summary>
        /// Devuelve una instancia existente de <see cref="AlbumUI"/> o construye de forma segura
        /// una jerarquía funcional bajo el Canvas modal (VDC-PH-04).
        /// </summary>
        public static AlbumUI EnsureInstance()
        {
            AlbumUI existing = UnityEngine.Object.FindAnyObjectByType<AlbumUI>(FindObjectsInactive.Include);
            if (existing != null)
            {
                existing.EnsureFallbackHierarchyIfMissing();
                return existing;
            }

            Canvas canvas = UICanvasHelper.FindInterfaceCanvas();
            if (canvas == null) return null;

            GameObject host = new GameObject("AlbumUI_Auto", typeof(RectTransform));
            host.transform.SetParent(canvas.transform, false);
            RectTransform hostRt = host.GetComponent<RectTransform>();
            hostRt.anchorMin = Vector2.zero;
            hostRt.anchorMax = Vector2.one;
            hostRt.offsetMin = Vector2.zero;
            hostRt.offsetMax = Vector2.zero;

            // Desactivamos el host antes de AddComponent para que Awake no loguee error por prefabs aún no cableados.
            host.SetActive(false);
            AlbumUI ui = host.AddComponent<AlbumUI>();
            ui.EnsureFallbackHierarchyIfMissing();
            host.SetActive(true);
            return ui;
        }

        private void EnsureFallbackHierarchyIfMissing()
        {
            if (panelRoot == null)
            {
                panelRoot = new GameObject("AlbumPanelRoot", typeof(RectTransform), typeof(Image), typeof(CanvasGroup));
                panelRoot.transform.SetParent(transform, false);
                RectTransform rootRt = panelRoot.GetComponent<RectTransform>();
                rootRt.anchorMin = Vector2.zero;
                rootRt.anchorMax = Vector2.one;
                rootRt.offsetMin = Vector2.zero;
                rootRt.offsetMax = Vector2.zero;
                Image dimmer = panelRoot.GetComponent<Image>();
                dimmer.color = new Color(0.05f, 0.04f, 0.03f, 0.72f);
                dimmer.raycastTarget = true;
                Button dimmerBtn = panelRoot.AddComponent<Button>();
                dimmerBtn.transition = Selectable.Transition.None;
                dimmerBtn.targetGraphic = dimmer;
                dimmerBtn.onClick.AddListener(Hide);

                // Tarjeta central del álbum
                GameObject card = new GameObject("AlbumCard", typeof(RectTransform), typeof(Image));
                card.transform.SetParent(panelRoot.transform, false);
                RectTransform cardRt = card.GetComponent<RectTransform>();
                cardRt.anchorMin = new Vector2(0.5f, 0.5f);
                cardRt.anchorMax = new Vector2(0.5f, 0.5f);
                cardRt.pivot = new Vector2(0.5f, 0.5f);
                cardRt.sizeDelta = new Vector2(780f, 620f);
                Image cardImg = card.GetComponent<Image>();
                cardImg.color = new Color(0.97f, 0.94f, 0.88f, 0.98f);
                cardImg.raycastTarget = true;

                // Cabecera
                titleText = CreateStaticText(card.transform, "Title", "ÁLBUM DEL VALLE", 28, FontStyles.Bold);
                RegisterAndScaleTmp(titleText, 28);
                titleText.color = new Color(0.24f, 0.14f, 0.08f, 1f);
                RectTransform titleRt = titleText.rectTransform;
                titleRt.anchorMin = new Vector2(0f, 1f);
                titleRt.anchorMax = new Vector2(1f, 1f);
                titleRt.pivot = new Vector2(0.5f, 1f);
                titleRt.sizeDelta = new Vector2(-120f, 44f);
                titleRt.anchoredPosition = new Vector2(0f, -14f);

                countText = CreateStaticText(card.transform, "Count", "0 / 50 postales", 16, FontStyles.Normal);
                RegisterAndScaleTmp(countText, 16);
                countText.color = new Color(0.38f, 0.28f, 0.20f, 1f);
                RectTransform countRt = countText.rectTransform;
                countRt.anchorMin = new Vector2(0f, 1f);
                countRt.anchorMax = new Vector2(1f, 1f);
                countRt.pivot = new Vector2(0.5f, 1f);
                countRt.sizeDelta = new Vector2(-40f, 26f);
                countRt.anchoredPosition = new Vector2(0f, -56f);

                // Viewport + ScrollRect con RectMask2D (R27)
                GameObject scrollObj = new GameObject("AlbumScroll", typeof(RectTransform), typeof(ScrollRect), typeof(RectMask2D));
                scrollObj.transform.SetParent(card.transform, false);
                RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
                scrollRt.anchorMin = Vector2.zero;
                scrollRt.anchorMax = Vector2.one;
                scrollRt.offsetMin = new Vector2(20f, 74f);
                scrollRt.offsetMax = new Vector2(-20f, -90f);

                GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
                contentObj.transform.SetParent(scrollObj.transform, false);
                RectTransform contentRt = contentObj.GetComponent<RectTransform>();
                contentRt.anchorMin = new Vector2(0f, 1f);
                contentRt.anchorMax = new Vector2(1f, 1f);
                contentRt.pivot = new Vector2(0.5f, 1f);
                contentRt.sizeDelta = new Vector2(0f, 0f);

                ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
                fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                gridLayout = contentObj.GetComponent<GridLayoutGroup>();
                gridLayout.cellSize = new Vector2(cellSize, cellSize);
                gridLayout.spacing = new Vector2(cellSpacing, cellSpacing);
                gridLayout.childAlignment = TextAnchor.UpperCenter;
                gridLayout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                gridLayout.constraintCount = columns16x9;

                scrollRect = scrollObj.GetComponent<ScrollRect>();
                scrollRect.content = contentRt;
                scrollRect.viewport = scrollRt;
                scrollRect.horizontal = false;
                scrollRect.vertical = true;

                // Estado vacío
                emptyStateText = CreateStaticText(card.transform, "EmptyState", "Álbum vacío.\nCaptura tu primera postal al lograr un hito.", 18, FontStyles.Normal);
                RegisterAndScaleTmp(emptyStateText, 18);
                emptyStateText.color = new Color(0.30f, 0.22f, 0.16f, 1f);
                RectTransform emptyRt = emptyStateText.rectTransform;
                emptyRt.anchorMin = Vector2.zero;
                emptyRt.anchorMax = Vector2.one;
                emptyRt.offsetMin = new Vector2(36f, 90f);
                emptyRt.offsetMax = new Vector2(-36f, -100f);

                // Botón Capturar Postal
                GameObject capObj = new GameObject("CaptureButton", typeof(RectTransform), typeof(Image), typeof(Button));
                capObj.transform.SetParent(card.transform, false);
                RectTransform capRt = capObj.GetComponent<RectTransform>();
                capRt.anchorMin = new Vector2(0.5f, 0f);
                capRt.anchorMax = new Vector2(0.5f, 0f);
                capRt.pivot = new Vector2(0.5f, 0f);
                capRt.sizeDelta = new Vector2(260f, 46f);
                capRt.anchoredPosition = new Vector2(0f, 16f);
                Image capImg = capObj.GetComponent<Image>();
                capImg.color = captureAvailableColor;
                captureButton = capObj.GetComponent<Button>();
                captureButton.targetGraphic = capImg;
                TextMeshProUGUI capTxt = CreateStaticText(capObj.transform, "Label", "Capturar Postal", 16, FontStyles.Bold);
                RegisterAndScaleTmp(capTxt, 16);
                capTxt.rectTransform.anchorMin = Vector2.zero;
                capTxt.rectTransform.anchorMax = Vector2.one;
                capTxt.rectTransform.sizeDelta = Vector2.zero;

                // Botón Cerrar ('✕') en la cúspide de la jerarquía (4.6.1)
                GameObject closeObj = new GameObject("CloseButton", typeof(RectTransform), typeof(Image), typeof(Button));
                closeObj.transform.SetParent(card.transform, false);
                RectTransform closeRt = closeObj.GetComponent<RectTransform>();
                closeRt.anchorMin = new Vector2(1f, 1f);
                closeRt.anchorMax = new Vector2(1f, 1f);
                closeRt.pivot = new Vector2(1f, 1f);
                closeRt.sizeDelta = new Vector2(48f, 48f);
                closeRt.anchoredPosition = new Vector2(-12f, -12f);
                Image closeImg = closeObj.GetComponent<Image>();
                closeImg.color = new Color(0.75f, 0.25f, 0.20f, 1f);
                closeButton = closeObj.GetComponent<Button>();
                closeButton.targetGraphic = closeImg;
                TextMeshProUGUI closeTxt = CreateStaticText(closeObj.transform, "Label", "✕", 20, FontStyles.Bold);
                RegisterAndScaleTmp(closeTxt, 20);
                closeTxt.rectTransform.anchorMin = Vector2.zero;
                closeTxt.rectTransform.anchorMax = Vector2.one;
                closeTxt.rectTransform.sizeDelta = Vector2.zero;
                closeObj.transform.SetAsLastSibling();

                // Oculto por defecto (4.6.1)
                panelRoot.SetActive(false);
            }

            if (postalItemPrefab == null || captureButtonPrefab == null)
            {
                Transform templates = transform.Find("RuntimeTemplates");
                if (templates == null)
                {
                    GameObject tplObj = new GameObject("RuntimeTemplates", typeof(RectTransform));
                    tplObj.transform.SetParent(transform, false);
                    tplObj.SetActive(false);
                    templates = tplObj.transform;
                }

                if (postalItemPrefab == null)
                {
                    postalItemPrefab = CreatePostalItemPrefab(templates);
                }
                if (captureButtonPrefab == null)
                {
                    captureButtonPrefab = CreateCaptureButtonPrefab(templates);
                }
            }
        }
    }
}
