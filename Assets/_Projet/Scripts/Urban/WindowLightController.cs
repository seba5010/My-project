using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Environment;
using VillaDelChef.Managers;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Controla las ventanas de casonas y fachadas de fondo.
    /// Alterna entre el frontis diurno, la versión con ventanas iluminadas y la versión en penumbra nocturna.
    /// Permite variación determinística por posición para crear un vecindario orgánico.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class WindowLightController : MonoBehaviour
    {
        [Header("Variantes de Fachada")]
        public Sprite dayFacade;
        [Tooltip("Variante matutina/amanecer (05:00 - 08:30). Opcional.")]
        public Sprite dawnFacade;
        [Tooltip("Variante crepuscular/atardecer (18:00 - 19:30). Opcional.")]
        public Sprite sunsetFacade;
        public Sprite nightLitFacade;
        public Sprite nightUnlitFacade;

        [Header("Comportamiento")]
        public bool forceLit = false;
        [Tooltip("Si es true, algunas ventanas se apagan más temprano según la posición para variación orgánica.")]
        public bool organicNeighborhoodVariation = true;

        [Header("Horarios")]
        [Range(0f, 24f)] public float litHourStart = 19.5f;
        [Range(0f, 24f)] public float litHourEnd = 23.5f;

        private SpriteRenderer _renderer;
        private float _lastEvaluatedHour = -999f;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (dayFacade == null && _renderer != null)
            {
                dayFacade = _renderer.sprite;
            }

            if (_renderer != null && _renderer.sprite != null)
            {
                string baseName = _renderer.sprite.name.Replace("_night_lit", "").Replace("_night_unlit", "").Replace("_sunset", "").Replace("_dawn", "");
                if (dawnFacade == null)
                {
                    dawnFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_dawn")
                              ?? Resources.Load<Sprite>($"Exterior/{baseName}_dawn")
                              ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_dawn")
                              ?? Resources.Load<Sprite>($"Construction/{baseName}_dawn")
                              ?? Resources.Load<Sprite>($"Decorations/{baseName}_dawn");
                }
                if (sunsetFacade == null)
                {
                    sunsetFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_sunset")
                                ?? Resources.Load<Sprite>($"Exterior/{baseName}_sunset")
                                ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_sunset")
                                ?? Resources.Load<Sprite>($"Construction/{baseName}_sunset")
                                ?? Resources.Load<Sprite>($"Decorations/{baseName}_sunset");
                }
                if (nightLitFacade == null)
                {
                    nightLitFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_lit")
                                  ?? Resources.Load<Sprite>($"Exterior/{baseName}_night_lit")
                                  ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_lit")
                                  ?? Resources.Load<Sprite>($"Construction/{baseName}_night_lit")
                                  ?? Resources.Load<Sprite>($"Decorations/{baseName}_night_lit");
                }
                if (nightUnlitFacade == null)
                {
                    nightUnlitFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_unlit")
                                    ?? Resources.Load<Sprite>($"Exterior/{baseName}_night_unlit")
                                    ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_unlit")
                                    ?? Resources.Load<Sprite>($"Construction/{baseName}_night_unlit")
                                    ?? dayFacade;
                }
            }

        }

        private void OnEnable()
        {
            GameEvents.OnClockTick += HandleClockTick;
            DayNightVisualController.OnVisualStateChanged += HandleVisualStateChanged;
            UpdateFacadeState();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
        }

        private void Start()
        {
            UpdateFacadeState();
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            UpdateFacadeState(hour + minute / 60f);
        }

        private void HandleVisualStateChanged(DayNightVisualState state, float hour)
        {
            UpdateFacadeState(hour);
        }

        public void UpdateFacadeState()
        {
            float hour = 12f;
            if (WorldClockManager.Instance != null)
            {
                hour = WorldClockManager.Instance.CurrentHour + WorldClockManager.Instance.CurrentMinute / 60f;
            }
            UpdateFacadeState(hour);
        }

        public void UpdateFacadeState(float hour)
        {
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null) return;

            hour = Mathf.Repeat(hour, 24f);
            if (Mathf.Abs(hour - _lastEvaluatedHour) < 0.02f) return;
            _lastEvaluatedHour = hour;

            Sprite target;
            switch (DayPhaseSchedule.GetPhase(hour))
            {
                case DayPhase.Dawn:
                    target = dawnFacade != null ? dawnFacade : dayFacade;
                    break;
                case DayPhase.Sunset:
                    target = sunsetFacade != null ? sunsetFacade : dayFacade;
                    break;
                case DayPhase.Night:
                    target = nightLitFacade != null ? nightLitFacade : dayFacade;
                    break;
                case DayPhase.DeepNight:
                    if (forceLit)
                    {
                        target = nightLitFacade != null ? nightLitFacade : dayFacade;
                    }
                    else
                    {
                        target = nightUnlitFacade != null
                            ? nightUnlitFacade
                            : (nightLitFacade != null ? nightLitFacade : dayFacade);
                    }
                    break;
                default:
                    target = dayFacade;
                    break;
            }

            if (target != null && _renderer.sprite != target)
            {
                _renderer.sprite = target;
            }
        }
    }
}
