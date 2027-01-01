using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Botón compacto de Milagro, esquina inferior izquierda del HUD (L3-07 / BORDES_230).
    /// Estilo madera y dorado igual a PERSONAL / MAESTRÍA, ícono a la izquierda, "MILAGRO" arriba
    /// y nombre/estado abajo. Solo visible con el restaurante abierto o mientras hay un ciclo activo/fatiga/recarga.
    /// R14: sin modal central. R10: no tapa la cocina. R28: en móvil se ubica sobre el joystick (MobileAnchoredY).
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MiracleHUDButton : MonoBehaviour
    {
        private const float RefreshInterval = 0.25f;
        public const float DefaultAnchoredX = 16f;
        public const float MobileAnchoredY = 230f;
        public const float DesktopAnchoredY = 16f;
        public const int MinFontSize = 14;
        private const string WoodButtonResource = "UI/Buttons/ui_button_secondary_9slice";
        private static readonly Color GoldCaptionColor = new Color(1.00f, 0.84f, 0.36f, 1f);

        [Header("Referencias")]
        public Image buttonImage;
        public Image iconImage;
        public Text captionText;
        public Text buttonText;
        public Button button;

        [Header("Colores por estado")]
        public Color colorAvailable = Color.white;
        public Color colorActive = new Color(1f, 0.88f, 0.45f, 1f);
        public Color colorFatigue = new Color(0.85f, 0.58f, 0.42f, 1f);
        public Color colorCooldown = new Color(0.55f, 0.55f, 0.58f, 0.95f);

        private CanvasGroup canvasGroup;
        private float nextRefresh;
        private string _lastDisplayMode;
        private string _lastSelectedId;
        private int _lastDisplaySecond = int.MinValue;
        private Sprite _lastIconSprite;
        private bool _lastIconVisible;
        private RestaurantOperatingManager _boundOperatingManager;
        private bool _styleApplied;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (buttonImage == null) buttonImage = GetComponent<Image>();
            if (button == null) button = GetComponent<Button>();
            if (buttonText == null) buttonText = GetComponentInChildren<Text>(true);
            EnsureWoodAndGoldStyle();
            if (button != null)
            {
                button.onClick.RemoveListener(TryActivate);
                button.onClick.AddListener(TryActivate);
            }
            ApplyPlatformAnchorPosition(MobileTouchControlsUI.IsMobilePlatform());
        }

        /// <summary>
        /// Aplica el estilo madera y dorado de PERSONAL/MAESTRÍA, garantiza letra >= 14 y crea la etiqueta superior "MILAGRO".
        /// </summary>
        public void EnsureWoodAndGoldStyle()
        {
            if (buttonImage == null) buttonImage = GetComponent<Image>();
            if (buttonImage != null)
            {
                Sprite woodSprite = Resources.Load<Sprite>(WoodButtonResource);
                if (woodSprite != null && buttonImage.sprite != woodSprite)
                {
                    buttonImage.sprite = woodSprite;
                    buttonImage.type = Image.Type.Sliced;
                }
                Shadow shadow = buttonImage.GetComponent<Shadow>();
                if (shadow == null) shadow = buttonImage.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0.08f, 0.04f, 0.02f, 0.32f);
                shadow.effectDistance = new Vector2(0f, -2f);
                shadow.useGraphicAlpha = true;
            }

            if (iconImage != null)
            {
                iconImage.raycastTarget = false;
                iconImage.preserveAspect = true;
            }

            if (captionText == null)
            {
                Transform existingCaption = transform.Find("Caption");
                if (existingCaption != null)
                {
                    captionText = existingCaption.GetComponent<Text>();
                }
                else
                {
                    var capGO = new GameObject("Caption", typeof(RectTransform), typeof(Text));
                    capGO.transform.SetParent(transform, false);
                    var capRT = capGO.GetComponent<RectTransform>();
                    capRT.anchorMin = new Vector2(0f, 1f);
                    capRT.anchorMax = new Vector2(1f, 1f);
                    capRT.pivot = new Vector2(0f, 1f);
                    capRT.offsetMin = new Vector2(56f, -22f);
                    capRT.offsetMax = new Vector2(-8f, -4f);
                    captionText = capGO.GetComponent<Text>();
                }
            }

            if (captionText != null)
            {
                captionText.text = "MILAGRO";
                UIFontHelper.ApplyCozyStyle(captionText, MinFontSize, GoldCaptionColor, false);
                captionText.fontSize = Mathf.Max(MinFontSize, captionText.fontSize);
                captionText.alignment = TextAnchor.MiddleLeft;
                captionText.horizontalOverflow = HorizontalWrapMode.Overflow;
                captionText.verticalOverflow = VerticalWrapMode.Overflow;
                captionText.raycastTarget = false;
            }

            if (buttonText != null)
            {
                if (!_styleApplied)
                {
                    UIFontHelper.ApplyCozyStyle(buttonText, 15, UIDesignTheme.ColorTextLight, false);
                    _styleApplied = true;
                }
                buttonText.fontSize = Mathf.Max(MinFontSize, buttonText.fontSize);
                buttonText.color = UIDesignTheme.ColorTextLight;
                buttonText.alignment = TextAnchor.MiddleLeft;
                buttonText.verticalOverflow = VerticalWrapMode.Overflow;
                buttonText.raycastTarget = false;
            }
        }

        /// <summary>
        /// Posiciona el botón en la esquina inferior izquierda; en móvil sube a y=230 para no tapar el joystick (R28).
        /// </summary>
        public void ApplyPlatformAnchorPosition(bool isMobile)
        {
            var rt = transform as RectTransform;
            if (rt == null) return;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            float y = isMobile ? MobileAnchoredY : DesktopAnchoredY;
            var controles = isMobile ? MobileTouchControlsUI.Instance : null;
            if (controles != null)
            {
                // El joystick y el botón de acción se pueden mover y agrandar: el milagro queda por encima.
                Rect[] ocupados = controles.Ocupados();
                for (int vuelta = 0; vuelta < ocupados.Length; vuelta++)
                    foreach (Rect r in ocupados)
                        if (new Rect(DefaultAnchoredX, y, rt.sizeDelta.x, rt.sizeDelta.y).Overlaps(r)) y = r.yMax + 12f;
            }
            rt.anchoredPosition = new Vector2(DefaultAnchoredX, y);
        }

        private void OnEnable()
        {
            MiracleManager.OnMiracleActivated += HandleMiracleChanged;
            MiracleManager.OnMiracleDeactivated += HandleMiracleChanged;
            MiracleManager.OnMiracleUnlocked += HandleMiracleChanged;
            MiracleManager.OnMiracleEquipped += HandleMiracleChanged;
            BindOperatingManager();
            RefreshStateFromManager();
        }

        private void OnDisable()
        {
            MiracleManager.OnMiracleActivated -= HandleMiracleChanged;
            MiracleManager.OnMiracleDeactivated -= HandleMiracleChanged;
            MiracleManager.OnMiracleUnlocked -= HandleMiracleChanged;
            MiracleManager.OnMiracleEquipped -= HandleMiracleChanged;
            UnbindOperatingManager();
        }

        private void BindOperatingManager()
        {
            RestaurantOperatingManager op = RestaurantOperatingManager.Instance;
            if (_boundOperatingManager == op) return;
            UnbindOperatingManager();
            _boundOperatingManager = op;
            if (_boundOperatingManager != null)
            {
                _boundOperatingManager.OnOperatingStateChanged += HandleOperatingStateChanged;
            }
        }

        private void UnbindOperatingManager()
        {
            if (_boundOperatingManager != null)
            {
                _boundOperatingManager.OnOperatingStateChanged -= HandleOperatingStateChanged;
                _boundOperatingManager = null;
            }
        }

        private void HandleOperatingStateChanged(bool _) => RefreshStateFromManager();

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
            BindOperatingManager();
            RefreshStateFromManager();
        }

        private void HandleMiracleChanged(MiracleSO miracle) => RefreshStateFromManager();

        /// <summary>Milagro que este botón activa: el equipado o el primero desbloqueado.</summary>
        public static MiracleSO ResolveSelectedMiracle(MiracleManager mgr)
        {
            if (mgr == null) return null;
            MiracleSO equipped = mgr.GetEquippedMiracle();
            if (equipped != null) return equipped;

            var unlocked = mgr.GetUnlockedMiracles();
            var all = mgr.GetAllMiracles();
            for (int i = 0; i < unlocked.Count; i++)
            {
                string id = unlocked[i];
                for (int j = 0; j < all.Count; j++)
                {
                    MiracleSO m = all[j];
                    if (m != null && m.miracleID == id) return m;
                }
            }
            return null;
        }

        public void RefreshStateFromManager()
        {
            EnsureWoodAndGoldStyle();

            MiracleManager mgr = MiracleManager.Instance;
            MiracleSO selected = ResolveSelectedMiracle(mgr);
            // En modo construir la esquina es de los controles de colocar y rotar.
            bool building = VillaDelChef.Building.BuildManager.Instance != null && VillaDelChef.Building.BuildManager.Instance.isBuildMode;
            RestaurantOperatingManager op = RestaurantOperatingManager.Instance;
            bool isRestaurantOpen = op == null || op.IsOpen;
            bool hasCycleInProgress = mgr != null && (mgr.IsMiracleActive || mgr.IsInFatigue || (selected != null && mgr.IsOnCooldown(selected.miracleID)));

            bool visible = selected != null
                && !building
                && !TutorialManager.IsTutorialInProgress
                && (isRestaurantOpen || hasCycleInProgress);

            SetVisible(visible);
            if (!visible)
            {
                _lastDisplayMode = "hidden";
                _lastSelectedId = null;
                _lastDisplaySecond = int.MinValue;
                _lastIconSprite = null;
                _lastIconVisible = false;
                return;
            }

            if (ContextualTutorialManager.Instance is var ctx && ctx != null)
            {
                ctx.TriggerMiracleButtonTutorial();
            }

            string selectedId = selected.miracleID;
            Sprite icon = selected.icon;
            bool iconVisible = icon != null;

            string mode;
            int second = int.MinValue;
            if (mgr.IsMiracleActive)
            {
                mode = "active";
                second = Mathf.CeilToInt(mgr.GetActiveMiracleTimeRemaining());
            }
            else if (mgr.IsInFatigue)
            {
                mode = "fatigue";
                second = Mathf.CeilToInt(mgr.GetFatigueRemaining());
            }
            else if (mgr.IsOnCooldown(selectedId))
            {
                mode = "cooldown";
                second = Mathf.CeilToInt(mgr.GetCooldownRemaining(selectedId));
            }
            else
            {
                mode = "available";
            }

            bool same = mode == _lastDisplayMode
                && selectedId == _lastSelectedId
                && second == _lastDisplaySecond
                && icon == _lastIconSprite
                && iconVisible == _lastIconVisible;
            if (same) return;

            _lastDisplayMode = mode;
            _lastSelectedId = selectedId;
            _lastDisplaySecond = second;
            _lastIconSprite = icon;
            _lastIconVisible = iconVisible;

            if (iconImage != null)
            {
                iconImage.sprite = icon;
                iconImage.enabled = iconVisible; // R27: nunca cuadros blancos
            }

            switch (mode)
            {
                case "active":
                {
                    MiracleSO active = mgr.GetActiveMiracle();
                    Apply(colorActive, $"{active.miracleName} ({second}s)", GoldCaptionColor, false);
                    break;
                }
                case "fatigue":
                    Apply(colorFatigue, $"Fatiga ({second}s)", new Color(1f, 0.78f, 0.62f, 1f), false);
                    break;
                case "cooldown":
                    Apply(colorCooldown, $"Recarga ({second}s)", new Color(0.82f, 0.80f, 0.76f, 1f), false);
                    break;
                default:
                    Apply(colorAvailable, selected.miracleName, GoldCaptionColor, true);
                    break;
            }
        }

        private void Apply(Color bgColor, string text, Color captionColor, bool interactable)
        {
            if (buttonImage != null) buttonImage.color = bgColor;
            if (captionText != null) captionText.color = captionColor;
            if (buttonText != null)
            {
                buttonText.text = text;
                buttonText.fontSize = Mathf.Max(MinFontSize, buttonText.fontSize);
            }
            if (button != null) button.interactable = interactable;
        }

        private void SetVisible(bool visible)
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            canvasGroup.alpha = visible ? 1f : 0f;
            canvasGroup.interactable = visible;
            canvasGroup.blocksRaycasts = visible;
        }

        public void TryActivate()
        {
            MiracleManager mgr = MiracleManager.Instance;
            MiracleSO selected = ResolveSelectedMiracle(mgr);
            if (selected == null) return;
            if (mgr.TryActivateMiracle(selected.miracleID))
            {
                if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayLevelUp();
            }
            RefreshStateFromManager();
        }
    }
}
