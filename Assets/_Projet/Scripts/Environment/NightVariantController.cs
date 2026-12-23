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
        [Tooltip("Sprite opcional para la mañana/amanecer (05:00 a 08:30).")]
        public Sprite dawnSprite;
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
        private DayPhase _lastEvaluatedPhase;
        private bool _hasEvaluated;

        private void Awake()
        {
            _spriteRenderer = GetComponent<SpriteRenderer>();

            if (_spriteRenderer != null && _spriteRenderer.sprite != null)
            {
                string spName = _spriteRenderer.sprite.name;
                string baseName = spName.Replace("_dawn", "").Replace("_sunset", "").Replace("_night_lit", "").Replace("_night_unlit", "").Replace("_night", "");
                if (daySprite == null)
                {
                    if (baseName != spName)
                    {
                        daySprite = (Resources.Load<Sprite>($"Construction/{baseName}") is var baseRef && baseRef != null ? baseRef
                                   : (Resources.Load<Sprite>($"Decorations/{baseName}") is var baseRef2 && baseRef2 != null ? baseRef2
                                   : Resources.Load<Sprite>($"Exterior/{baseName}")));
                    }
                    if (daySprite == null) daySprite = _spriteRenderer.sprite;
                }
                if (dawnSprite == null)
                {
                    dawnSprite = (Resources.Load<Sprite>($"Construction/{baseName}_dawn") is var spriteRef && spriteRef != null ? spriteRef
                              : (Resources.Load<Sprite>($"Decorations/{baseName}_dawn") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                              : Resources.Load<Sprite>($"Exterior/{baseName}_dawn")));
                }
                if (sunsetSprite == null)
                {
                    sunsetSprite = (Resources.Load<Sprite>($"Construction/{baseName}_sunset") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                : (Resources.Load<Sprite>($"Decorations/{baseName}_sunset") is var spriteRef5 && spriteRef5 != null ? spriteRef5
                                : Resources.Load<Sprite>($"Exterior/{baseName}_sunset")));
                }
                if (nightSprite == null)
                {
                    nightSprite = (Resources.Load<Sprite>($"Construction/{baseName}_night") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                               : (Resources.Load<Sprite>($"Decorations/{baseName}_night") is var spriteRef6 && spriteRef6 != null ? spriteRef6
                               : Resources.Load<Sprite>($"Exterior/{baseName}_night")));
                }
            }
        }

        private void OnEnable()
        {
            // Al reactivar (pool/enable-toggle), forzar reevaluación aunque la fase/hora no cambien.
            _hasEvaluated = false;
            _lastEvaluatedHour = -999f;
            _lastEvaluatedPhase = default;

            GameEvents.OnClockTick += HandleClockTick;
            DayNightVisualController.OnVisualStateChanged += HandleVisualStateChanged;
            UpdateVisuals();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
        }

        private void OnDestroy()
        {
            // Defensa adicional para cambios de escena: si OnDisable no llegara a
            // ejecutarse antes de la destrucción, el evento estático no debe retener
            // una referencia muerta a este controlador.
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
            // Un suscriptor estático puede invocar este método después de que el
            // GameObject fuera destruido (cambio de escena o teardown de pruebas).
            // La comparación usa el operador nulo de Unity, sin tocar la parte nativa.
            if (this == null) return;
            if (_spriteRenderer == null) _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer == null) return;

            hour = Mathf.Repeat(hour, 24f);
            DayPhase phase = DayPhaseSchedule.GetPhase(hour);
            if (_hasEvaluated && phase == _lastEvaluatedPhase && Mathf.Abs(hour - _lastEvaluatedHour) < 0.01f) return;
            _hasEvaluated = true;
            _lastEvaluatedHour = hour;
            _lastEvaluatedPhase = phase;

            // Selección de sprite según la tabla canónica de fases
            Sprite targetSprite = daySprite;
            switch (phase)
            {
                case DayPhase.Dawn:
                    if (dawnSprite != null) targetSprite = dawnSprite;
                    break;
                case DayPhase.Sunset:
                    if (sunsetSprite != null) targetSprite = sunsetSprite;
                    break;
                case DayPhase.Night:
                    if (nightSprite != null) targetSprite = nightSprite;
                    break;
                case DayPhase.DeepNight:
                    if (midnightSprite != null) targetSprite = midnightSprite;
                    else if (nightSprite != null) targetSprite = nightSprite;
                    break;
            }
            if (targetSprite == null) targetSprite = daySprite;

            if (targetSprite != null && _spriteRenderer.sprite != targetSprite)
            {
                _spriteRenderer.sprite = targetSprite;
            }

            // Activación del objeto glow si está asignado
            if (nightGlowChild != null)
            {
                bool shouldBeActive = DayPhaseSchedule.AreLightsOn(hour);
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
