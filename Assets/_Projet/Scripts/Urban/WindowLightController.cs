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
        private DayPhase _lastEvaluatedPhase;
        private bool _hasEvaluated;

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
                    dawnFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_dawn") is var spriteRef && spriteRef != null ? spriteRef
                              : (Resources.Load<Sprite>($"Exterior/{baseName}_dawn") is var spriteRef5 && spriteRef5 != null ? spriteRef5
                              : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_dawn") is var spriteRef9 && spriteRef9 != null ? spriteRef9
                              : (Resources.Load<Sprite>($"Construction/{baseName}_dawn") is var spriteRef13 && spriteRef13 != null ? spriteRef13
                              : Resources.Load<Sprite>($"Decorations/{baseName}_dawn")))));
                }
                if (sunsetFacade == null)
                {
                    sunsetFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_sunset") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                : (Resources.Load<Sprite>($"Exterior/{baseName}_sunset") is var spriteRef6 && spriteRef6 != null ? spriteRef6
                                : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_sunset") is var spriteRef10 && spriteRef10 != null ? spriteRef10
                                : (Resources.Load<Sprite>($"Construction/{baseName}_sunset") is var spriteRef14 && spriteRef14 != null ? spriteRef14
                                : Resources.Load<Sprite>($"Decorations/{baseName}_sunset")))));
                }
                if (nightLitFacade == null)
                {
                    nightLitFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_lit") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                                  : (Resources.Load<Sprite>($"Exterior/{baseName}_night_lit") is var spriteRef7 && spriteRef7 != null ? spriteRef7
                                  : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_lit") is var spriteRef11 && spriteRef11 != null ? spriteRef11
                                  : (Resources.Load<Sprite>($"Construction/{baseName}_night_lit") is var spriteRef15 && spriteRef15 != null ? spriteRef15
                                  : Resources.Load<Sprite>($"Decorations/{baseName}_night_lit")))));
                }
                if (nightUnlitFacade == null)
                {
                    nightUnlitFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_unlit") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                                    : (Resources.Load<Sprite>($"Exterior/{baseName}_night_unlit") is var spriteRef8 && spriteRef8 != null ? spriteRef8
                                    : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_unlit") is var spriteRef12 && spriteRef12 != null ? spriteRef12
                                    : (Resources.Load<Sprite>($"Construction/{baseName}_night_unlit") is var spriteRef16 && spriteRef16 != null ? spriteRef16
                                    : nightLitFacade != null ? nightLitFacade : dayFacade))));
                }
            }

        }

        private void OnEnable()
        {
            // Al reactivar, forzar reevaluación aunque la fase/hora no cambien.
            _hasEvaluated = false;
            _lastEvaluatedHour = -999f;
            _lastEvaluatedPhase = default;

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

        /// <summary>Cambia el dibujo base (por ejemplo, al crecer el restaurante) y lo muestra según la hora actual.</summary>
        public void CambiarFachada(Sprite dia, Sprite manana, Sprite tarde, Sprite nocheConLuz, Sprite nocheApagada)
        {
            dayFacade = dia;
            dawnFacade = manana;
            sunsetFacade = tarde;
            nightLitFacade = nocheConLuz;
            nightUnlitFacade = nocheApagada;
            _hasEvaluated = false;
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
            DayPhase phase = DayPhaseSchedule.GetPhase(hour);
            if (_hasEvaluated && phase == _lastEvaluatedPhase && Mathf.Abs(hour - _lastEvaluatedHour) < 0.01f) return;
            _hasEvaluated = true;
            _lastEvaluatedHour = hour;
            _lastEvaluatedPhase = phase;

            Sprite target;
            switch (phase)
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
