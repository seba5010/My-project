using System;
using UnityEngine;
using VillaDelChef.Environment;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Mantiene el sprite de día (ventanas/focos apagados) en vehículos estacionados del terminal
    /// y aplica únicamente el tinte horario de la ciudad.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TerminalVehiculoTinteNocturno : MonoBehaviour
    {
        private SpriteRenderer _sr;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr != null) _sr.spriteSortPoint = SpriteSortPoint.Pivot;
        }

        private void OnEnable()
        {
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
            DayNightVisualController.OnVisualStateChanged += HandleVisualStateChanged;
            AplicarTinte(DayPhaseSchedule.GetCurrentHour());
        }

        private void OnDisable()
        {
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
        }

        private void HandleVisualStateChanged(DayNightVisualState state, float hour)
        {
            AplicarTinte(hour);
        }

        public void AplicarTinte(float hora)
        {
            if (_sr == null) _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) return;

            if (_sr.sprite != null &&
                _sr.sprite.name.IndexOf("_night", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                _sr.color = Color.white;
                return;
            }

            DayNightVisualController dnv = DayNightVisualController.Instance;
            if (dnv != null)
            {
                dnv.EvaluatePalette(hora, out _, out Color tint);
                _sr.color = tint;
                return;
            }

            switch (DayPhaseSchedule.GetPhase(hora))
            {
                case DayPhase.Dawn:
                    _sr.color = new Color(0.90f, 0.82f, 0.96f, 1f);
                    break;
                case DayPhase.Sunset:
                    _sr.color = new Color(1f, 0.82f, 0.66f, 1f);
                    break;
                case DayPhase.Night:
                    _sr.color = new Color(0.52f, 0.60f, 0.88f, 1f);
                    break;
                case DayPhase.DeepNight:
                    _sr.color = new Color(0.44f, 0.52f, 0.82f, 1f);
                    break;
                default:
                    _sr.color = Color.white;
                    break;
            }
        }
    }
}
