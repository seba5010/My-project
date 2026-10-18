using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Widget de Reloj de Ciclo de Vida y Día/Noche en la esquina superior derecha del HUD.
    /// Muestra la hora formateada (AM/PM), el ícono del sol/luna, el día de juego y la franja gastronómica.
    /// Sincronizado exactamente con un ciclo de 15 minutos reales por día.
    /// </summary>
    public class DayNightClockUI : MonoBehaviour
    {
        public static DayNightClockUI Instance { get; private set; }

        [Header("Elementos de UI")]
        public Text timeText;
        public Text dayText;
        public Text phaseText;
        public Text iconText;
        public Image clockBadgeBg;
        public bool IsResponsiveLayoutManaged { get; private set; }

        public void SetResponsiveLayoutManaged(bool managed)
        {
            IsResponsiveLayoutManaged = managed;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                EnsureCorrectParent();
                EnsureLayoutIntegrity();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnEnable()
        {
            EnsureCorrectParent();
            EnsureLayoutIntegrity();
            GameEvents.OnClockTick += HandleClockTick;
            GameEvents.OnMealIntervalChanged += HandleIntervalChanged;
            UpdateDisplay();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            GameEvents.OnMealIntervalChanged -= HandleIntervalChanged;
        }

        private void Start()
        {
            UpdateDisplay();
        }

        private void HandleClockTick(int hour, int minute, string intervalName)
        {
            UpdateDisplay();
        }

        private void HandleIntervalChanged(string newIntervalName)
        {
            UpdateDisplay();
        }

        public void UpdateDisplay()
        {
            int hour = 12;
            int minute = 0;
            int day = 1;
            string intervalShort = "Almuerzo";

            if (WorldClockManager.Instance != null)
            {
                hour = WorldClockManager.Instance.CurrentHour;
                minute = WorldClockManager.Instance.CurrentMinute;
                day = WorldClockManager.Instance.DayOfPlaythrough;

                string rawName = WorldClockManager.Instance.CurrentIntervalName;
                if (!string.IsNullOrEmpty(rawName))
                {
                    int parenIdx = rawName.IndexOf('(');
                    intervalShort = parenIdx > 0 ? rawName.Substring(0, parenIdx).Trim() : rawName;
                }
            }

            // Formato 12 horas con AM / PM
            string period = hour >= 12 ? "PM" : "AM";
            int displayHour = hour % 12;
            if (displayHour == 0) displayHour = 12;

            if (timeText != null)
            {
                timeText.text = $"{displayHour:D2}:{minute:D2} {period}";
            }

            if (dayText != null)
            {
                dayText.text = string.IsNullOrEmpty(intervalShort) ? $"Día {day}" : $"Día {day} • {intervalShort}";
            }

            // Ícono dinámico según la fase solar
            if (iconText != null)
            {
                if (hour >= 6 && hour < 8)
                {
                    iconText.text = "🌅"; // Amanecer
                }
                else if (hour >= 8 && hour < 18)
                {
                    iconText.text = "☀️"; // Día soleado
                }
                else if (hour >= 18 && hour < 20)
                {
                    iconText.text = "🌇"; // Atardecer elquino
                }
                else
                {
                    iconText.text = "🌙"; // Noche estrellada
                }
            }

            if (phaseText != null)
            {
                phaseText.text = intervalShort;
            }
        }

        /// <summary>
        /// Asegura que el widget nunca quede huérfano ni en un Canvas WorldSpace.
        /// Se ancla preferentemente dentro del TopBar del HUD.
        /// </summary>
        public void EnsureCorrectParent()
        {
            Canvas currentCanvas = GetComponentInParent<Canvas>();
            bool isWorldSpace = currentCanvas != null && currentCanvas.renderMode == RenderMode.WorldSpace;
            bool isInTopBar = transform.parent != null && transform.parent.name == "TopBar";

            if (transform.parent == null || isWorldSpace || !isInTopBar)
            {
                Transform bestParent = FindBestParent();
                if (bestParent != null && bestParent != transform.parent)
                {
                    transform.SetParent(bestParent, false);
                }
            }
        }

        public static Transform FindBestParent()
        {
            // 1. Buscar TopBar dentro de HUDController
            if (HUDController.Instance != null)
            {
                Transform tb = HUDController.Instance.transform.Find("TopBar");
                if (tb != null) return tb;
            }

            // 2. Buscar objeto TopBar en la jerarquía
            GameObject topBarGO = GameObject.Find("TopBar");
            if (topBarGO != null) return topBarGO.transform;

            // 3. Buscar HUD
            GameObject hudGO = GameObject.Find("HUD");
            if (hudGO != null) return hudGO.transform;

            // 4. Buscar Canvas principal en pantalla (ScreenSpace, NUNCA WorldSpace)
            Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in canvases)
            {
                if (c != null && c.renderMode != RenderMode.WorldSpace && !c.name.Contains("World"))
                {
                    return c.transform;
                }
            }

            return null;
        }

        public void EnsureLayoutIntegrity()
        {
            EnsureCorrectParent();
            if (IsResponsiveLayoutManaged) return;

            RectTransform rt = GetComponent<RectTransform>();
            if (rt == null) rt = gameObject.AddComponent<RectTransform>();

            bool inTopBar = transform.parent != null && transform.parent.name == "TopBar";

            if (inTopBar)
            {
                // Anclado a la derecha de la barra superior (TopBar), centrado verticalmente
                rt.anchorMin = new Vector2(1f, 0.5f);
                rt.anchorMax = new Vector2(1f, 0.5f);
                rt.pivot = new Vector2(1f, 0.5f);
                rt.anchoredPosition = new Vector2(-16f, 0f);
                rt.sizeDelta = new Vector2(165f, 44f);
            }
            else
            {
                // Fallback: Esquina superior derecha de pantalla con margen de seguridad
                rt.anchorMin = new Vector2(1f, 1f);
                rt.anchorMax = new Vector2(1f, 1f);
                rt.pivot = new Vector2(1f, 1f);
                rt.anchoredPosition = new Vector2(-16f, -16f);
                rt.sizeDelta = new Vector2(165f, 44f);
            }

            clockBadgeBg = GetComponent<Image>();
            if (clockBadgeBg == null) clockBadgeBg = gameObject.AddComponent<Image>();

            Sprite badgeSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice")
                              ?? Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            if (badgeSprite != null)
            {
                clockBadgeBg.sprite = badgeSprite;
                clockBadgeBg.type = Image.Type.Sliced;
                clockBadgeBg.color = Color.white;
            }
            else
            {
                clockBadgeBg.color = new Color(0.18f, 0.12f, 0.08f, 0.92f);
            }

            Font font = UIFontHelper.GetCozyFont();

            // 1. Ícono Sol / Luna
            if (iconText == null)
            {
                Transform iconT = transform.Find("IconText");
                if (iconT != null) iconText = iconT.GetComponent<Text>();
                else
                {
                    GameObject iGO = new GameObject("IconText", typeof(RectTransform), typeof(Text));
                    iGO.transform.SetParent(transform, false);
                    iconText = iGO.GetComponent<Text>();
                }
            }

            RectTransform iRT = iconText.GetComponent<RectTransform>();
            iRT.anchorMin = new Vector2(0f, 0.5f);
            iRT.anchorMax = new Vector2(0f, 0.5f);
            iRT.pivot = new Vector2(0f, 0.5f);
            iRT.anchoredPosition = new Vector2(8f, 0f);
            iRT.sizeDelta = new Vector2(28f, 28f);

            iconText.font = font;
            iconText.fontSize = 18;
            iconText.alignment = TextAnchor.MiddleCenter;
            iconText.color = Color.white;
            iconText.raycastTarget = false;

            // 2. Texto de Hora (e.g. 12:00 PM)
            if (timeText == null)
            {
                Transform timeT = transform.Find("TimeText");
                if (timeT != null) timeText = timeT.GetComponent<Text>();
                else
                {
                    GameObject tGO = new GameObject("TimeText", typeof(RectTransform), typeof(Text));
                    tGO.transform.SetParent(transform, false);
                    timeText = tGO.GetComponent<Text>();
                }
            }

            RectTransform tRT = timeText.GetComponent<RectTransform>();
            tRT.anchorMin = new Vector2(0f, 0.5f);
            tRT.anchorMax = new Vector2(0f, 0.5f);
            tRT.pivot = new Vector2(0f, 0.5f);
            tRT.anchoredPosition = new Vector2(38f, 7f);
            tRT.sizeDelta = new Vector2(120f, 18f);

            timeText.text = "12:00 PM";
            UIFontHelper.ApplyCozyStyle(timeText, 14, new Color(1f, 0.95f, 0.70f), true);
            timeText.alignment = TextAnchor.MiddleLeft;
            timeText.horizontalOverflow = HorizontalWrapMode.Overflow;
            timeText.verticalOverflow = VerticalWrapMode.Overflow;
            timeText.raycastTarget = false;

            // 3. Texto de Día e Intervalo (e.g. "Día 1 • Almuerzo")
            if (dayText == null)
            {
                Transform dayT = transform.Find("DayText");
                if (dayT != null) dayText = dayT.GetComponent<Text>();
                else
                {
                    GameObject dGO = new GameObject("DayText", typeof(RectTransform), typeof(Text));
                    dGO.transform.SetParent(transform, false);
                    dayText = dGO.GetComponent<Text>();
                }
            }

            RectTransform dRT = dayText.GetComponent<RectTransform>();
            dRT.anchorMin = new Vector2(0f, 0.5f);
            dRT.anchorMax = new Vector2(0f, 0.5f);
            dRT.pivot = new Vector2(0f, 0.5f);
            dRT.anchoredPosition = new Vector2(38f, -9f);
            dRT.sizeDelta = new Vector2(120f, 16f);

            dayText.text = "Día 1";
            UIFontHelper.ApplyCozyStyle(dayText, 11, new Color(0.88f, 0.85f, 0.80f), true);
            dayText.alignment = TextAnchor.MiddleLeft;
            dayText.horizontalOverflow = HorizontalWrapMode.Overflow;
            dayText.verticalOverflow = VerticalWrapMode.Overflow;
            dayText.raycastTarget = false;

            UpdateDisplay();
        }
    }
}
