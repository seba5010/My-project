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

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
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
            GameEvents.OnClockTick += HandleClockTick;
            GameEvents.OnMealIntervalChanged += HandleIntervalChanged;
            UpdateDisplay();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            GameEvents.OnMealIntervalChanged -= HandleIntervalChanged;
        }

        private void Update()
        {
            // Actualización suave en cada fotograma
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
            if (WorldClockManager.Instance == null) return;

            int hour = WorldClockManager.Instance.CurrentHour;
            int minute = WorldClockManager.Instance.CurrentMinute;
            int day = WorldClockManager.Instance.DayOfPlaythrough;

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
                dayText.text = $"Día {day}";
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
                string rawName = WorldClockManager.Instance.CurrentIntervalName;
                // Extraer nombre corto antes del paréntesis si lo tiene
                int parenIdx = rawName.IndexOf('(');
                string shortName = parenIdx > 0 ? rawName.Substring(0, parenIdx).Trim() : rawName;
                phaseText.text = shortName;
            }
        }

        public void EnsureLayoutIntegrity()
        {
            RectTransform rt = GetComponent<RectTransform>();
            if (rt == null) rt = gameObject.AddComponent<RectTransform>();

            // Posicionar en esquina superior derecha
            rt.anchorMin = new Vector2(1f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 1f);
            rt.anchoredPosition = new Vector2(-16f, -10f);
            rt.sizeDelta = new Vector2(175f, 65f);

            clockBadgeBg = GetComponent<Image>();
            if (clockBadgeBg == null) clockBadgeBg = gameObject.AddComponent<Image>();

            Sprite badgeSprite = Resources.Load<Sprite>("UI/HUD/hud_badge_parchment") 
                              ?? Resources.Load<Sprite>("Art/UI/HUD/hud_badge_parchment");
            if (badgeSprite != null)
            {
                clockBadgeBg.sprite = badgeSprite;
                clockBadgeBg.type = Image.Type.Sliced;
            }
            else
            {
                clockBadgeBg.color = new Color(0.18f, 0.12f, 0.08f, 0.92f);
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");

            // 1. Ícono Sol / Luna
            if (iconText == null)
            {
                Transform iconT = transform.Find("IconText");
                if (iconT != null) iconText = iconT.GetComponent<Text>();
                else
                {
                    GameObject iGO = new GameObject("IconText", typeof(RectTransform), typeof(Text));
                    iGO.transform.SetParent(transform, false);
                    RectTransform iRT = iGO.GetComponent<RectTransform>();
                    iRT.anchorMin = new Vector2(0f, 0.5f);
                    iRT.anchorMax = new Vector2(0f, 0.5f);
                    iRT.pivot = new Vector2(0f, 0.5f);
                    iRT.anchoredPosition = new Vector2(10f, 0f);
                    iRT.sizeDelta = new Vector2(32f, 32f);

                    iconText = iGO.GetComponent<Text>();
                    iconText.font = font;
                    iconText.fontSize = 22;
                    iconText.alignment = TextAnchor.MiddleCenter;
                    iconText.color = Color.white;
                }
            }

            // 2. Texto de Hora (e.g. 08:30 AM)
            if (timeText == null)
            {
                Transform timeT = transform.Find("TimeText");
                if (timeT != null) timeText = timeT.GetComponent<Text>();
                else
                {
                    GameObject tGO = new GameObject("TimeText", typeof(RectTransform), typeof(Text));
                    tGO.transform.SetParent(transform, false);
                    RectTransform tRT = tGO.GetComponent<RectTransform>();
                    tRT.anchorMin = new Vector2(0f, 0.5f);
                    tRT.anchorMax = new Vector2(1f, 1f);
                    tRT.pivot = new Vector2(0f, 1f);
                    tRT.anchoredPosition = new Vector2(46f, -6f);
                    tRT.sizeDelta = new Vector2(-54f, 26f);

                    timeText = tGO.GetComponent<Text>();
                    timeText.font = font;
                    timeText.fontSize = 17;
                    timeText.fontStyle = FontStyle.Bold;
                    timeText.alignment = TextAnchor.MiddleLeft;
                    timeText.color = new Color(1f, 0.95f, 0.70f); // Tono marfil dorado
                }
            }

            // 3. Texto de Día e Intervalo (e.g. "Día 1 • Almuerzo")
            if (dayText == null)
            {
                Transform dayT = transform.Find("DayText");
                if (dayT != null) dayText = dayT.GetComponent<Text>();
                else
                {
                    GameObject dGO = new GameObject("DayText", typeof(RectTransform), typeof(Text));
                    dGO.transform.SetParent(transform, false);
                    RectTransform dRT = dGO.GetComponent<RectTransform>();
                    dRT.anchorMin = new Vector2(0f, 0f);
                    dRT.anchorMax = new Vector2(1f, 0.5f);
                    dRT.pivot = new Vector2(0f, 0f);
                    dRT.anchoredPosition = new Vector2(46f, 6f);
                    dRT.sizeDelta = new Vector2(-54f, 22f);

                    dayText = dGO.GetComponent<Text>();
                    dayText.font = font;
                    dayText.fontSize = 13;
                    dayText.alignment = TextAnchor.MiddleLeft;
                    dayText.color = new Color(0.85f, 0.85f, 0.90f);
                }
            }
        }
    }
}
