using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;

namespace VillaDelChef.Environment
{
    /// <summary>
    /// Controlador modular para objetos que alternan entre sprite diurno y nocturno,
    /// o que activan un objeto glow secundario según el horario de WorldClockManager.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class NightVariantController : MonoBehaviour
    {
        [Header("Variantes de Sprite")]
        [Tooltip("Sprite para horario diurno. Si está vacío, se toma el sprite inicial del SpriteRenderer.")]
        public Sprite daySprite;
        [Tooltip("Sprite opcional para el atardecer (18:00 a 20:30).")]
        public Sprite sunsetSprite;
        [Tooltip("Sprite para la noche (20:30 a 05:00).")]
        public Sprite nightSprite;
        [Tooltip("Sprite opcional para la madrugada/medianoche (23:00 a 05:00).")]
        public Sprite midnightSprite;

        [Header("Elementos Luminosos")]
        [Tooltip("Hijo opcional (halo o luz) que se activa únicamente en horario nocturno.")]
        public GameObject nightGlowChild;

        [Header("Horarios de Activación")]
        [Range(0f, 24f)] public float nightStartHour = 20.5f;
        [Range(0f, 24f)] public float nightEndHour = 6.5f;

        private SpriteRenderer _spriteRenderer;
        private float _lastEvaluatedHour = -999f;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (daySprite == null && _spriteRenderer != null)
            {
                daySprite = _spriteRenderer.sprite;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnClockTick += HandleClockTick;
            DayNightVisualController.OnVisualStateChanged += HandleVisualStateChanged;
            UpdateVisuals();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
        }

        private void Start()
        {
            UpdateVisuals();
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            UpdateVisuals(hour + minute / 60f);
        }

        private void HandleVisualStateChanged(DayNightVisualState state, float hour)
        {
            UpdateVisuals(hour);
        }

        public void UpdateVisuals()
        {
            float hour = 12f;
            if (WorldClockManager.Instance != null)
            {
                hour = WorldClockManager.Instance.CurrentHour + WorldClockManager.Instance.CurrentMinute / 60f;
            }
            UpdateVisuals(hour);
        }

        public void UpdateVisuals(float hour)
        {
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) return;

            hour = Mathf.Repeat(hour, 24f);
            if (Mathf.Abs(hour - _lastEvaluatedHour) < 0.02f) return;
            _lastEvaluatedHour = hour;

            bool isNight = IsHourInRange(hour, nightStartHour, nightEndHour);
            bool isMidnight = hour >= 23f || hour < 5f;
            bool isSunset = hour >= 18f && hour < nightStartHour;

            // Selección de sprite con cascada de fallbacks
            Sprite targetSprite = daySprite;
            if (isMidnight && midnightSprite != null)
            {
                targetSprite = midnightSprite;
            }
            else if (isNight && nightSprite != null)
            {
                targetSprite = nightSprite;
            }
            else if (isSunset && sunsetSprite != null)
            {
                targetSprite = sunsetSprite;
            }
            else if (daySprite != null)
            {
                targetSprite = daySprite;
            }

            if (targetSprite != null && _spriteRenderer.sprite != targetSprite)
            {
                _spriteRenderer.sprite = targetSprite;
            }

            // Activación del objeto glow si está asignado
            if (nightGlowChild != null)
            {
                bool shouldBeActive = isNight;
                if (nightGlowChild.activeSelf != shouldBeActive)
                {
                    nightGlowChild.SetActive(shouldBeActive);
                }
            }
        }

        public static bool IsHourInRange(float hour, float start, float end)
        {
            hour = Mathf.Repeat(hour, 24f);
            start = Mathf.Repeat(start, 24f);
            end = Mathf.Repeat(end, 24f);

            if (start > end)
            {
                // Cruza la medianoche (ej. 20.5 a 6.5)
                return hour >= start || hour < end;
            }
            return hour >= start && hour < end;
        }
    }
}
