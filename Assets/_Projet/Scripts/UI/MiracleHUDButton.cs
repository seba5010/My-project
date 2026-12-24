using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Botón compacto de Milagro, esquina inferior izquierda del HUD (L3-07).
    /// R14: sin modal central. R10: no tapa la cocina. R28: en móvil se ubica sobre el joystick.
    /// Estados: Disponible, Activo (cuenta regresiva), Fatiga, Recarga. Oculto si no hay milagros desbloqueados.
    /// </summary>
    [RequireComponent(typeof(CanvasGroup))]
    public class MiracleHUDButton : MonoBehaviour
    {
        private const float RefreshInterval = 0.25f;
        public const float DefaultAnchoredX = 16f;
        public const float MobileAnchoredY = 230f;
        public const float DesktopAnchoredY = 16f;

        [Header("Referencias")]
        public Image buttonImage;
        public Image iconImage;
        public Text buttonText;
        public Button button;

        [Header("Colores por estado")]
        public Color colorAvailable = new Color(0.98f, 0.86f, 0.45f, 1f);
        public Color colorActive = new Color(1f, 0.75f, 0.15f, 1f);
        public Color colorFatigue = new Color(0.85f, 0.55f, 0.35f, 1f);
        public Color colorCooldown = new Color(0.45f, 0.42f, 0.40f, 0.9f);

        private CanvasGroup canvasGroup;
        private float nextRefresh;
        private string _lastDisplayMode;
        private string _lastSelectedId;
        private int _lastDisplaySecond = int.MinValue;
        private Sprite _lastIconSprite;
        private bool _lastIconVisible;

        private void Awake()
        {
            canvasGroup = GetComponent<CanvasGroup>();
            if (buttonImage == null) buttonImage = GetComponent<Image>();
            if (button == null) button = GetComponent<Button>();
            if (buttonText == null) buttonText = GetComponentInChildren<Text>(true);
            if (buttonText != null) buttonText.raycastTarget = false;
            if (iconImage != null) iconImage.raycastTarget = false;
            if (button != null)
            {
                button.onClick.RemoveListener(TryActivate);
                button.onClick.AddListener(TryActivate);
            }
            ApplyPlatformAnchorPosition(MobileTouchControlsUI.IsMobilePlatform());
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
            rt.anchoredPosition = new Vector2(DefaultAnchoredX, isMobile ? MobileAnchoredY : DesktopAnchoredY);
        }

        private void OnEnable()
        {
            MiracleManager.OnMiracleActivated += HandleMiracleChanged;
            MiracleManager.OnMiracleDeactivated += HandleMiracleChanged;
            MiracleManager.OnMiracleUnlocked += HandleMiracleChanged;
            MiracleManager.OnMiracleEquipped += HandleMiracleChanged;
            RefreshStateFromManager();
        }

        private void OnDisable()
        {
            MiracleManager.OnMiracleActivated -= HandleMiracleChanged;
            MiracleManager.OnMiracleDeactivated -= HandleMiracleChanged;
            MiracleManager.OnMiracleUnlocked -= HandleMiracleChanged;
            MiracleManager.OnMiracleEquipped -= HandleMiracleChanged;
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + RefreshInterval;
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
            MiracleManager mgr = MiracleManager.Instance;
            MiracleSO selected = ResolveSelectedMiracle(mgr);
            // En modo construir la esquina es de los controles de colocar y rotar.
            bool building = VillaDelChef.Building.BuildManager.Instance != null && VillaDelChef.Building.BuildManager.Instance.isBuildMode;
            bool visible = selected != null && !building;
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
                    Apply(colorActive, $"{active.miracleName}\n{second}s", false);
                    break;
                }
                case "fatigue":
                    Apply(colorFatigue, $"Fatiga\n{second}s", false);
                    break;
                case "cooldown":
                    Apply(colorCooldown, $"Recarga\n{second}s", false);
                    break;
                default:
                    Apply(colorAvailable, selected.miracleName, true);
                    break;
            }
        }

        private void Apply(Color color, string text, bool interactable)
        {
            if (buttonImage != null) buttonImage.color = color;
            if (buttonText != null) buttonText.text = text;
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
