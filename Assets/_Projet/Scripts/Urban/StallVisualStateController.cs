using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Environment;
using VillaDelChef.Managers;

namespace VillaDelChef.URBAN
{
    public enum StallVisualState
    {
        Open,
        ClosingTransition,
        ClosedWithLight,
        ClosedDark
    }

    /// <summary>
    /// Controlador de ciclo de vida visual para puestos de feria y tiendas exteriores.
    /// Gestiona los estados diurnos y nocturnos (abierto, en cierre, cerrado con luz, cerrado a oscuras)
    /// y provee ganchos para ocultar/mostrar al vendedor NPC según el horario comercial de Vicuña.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class StallVisualStateController : MonoBehaviour
    {
        [Header("Sprites de Estado")]
        public Sprite spriteOpen;
        public Sprite spriteClosing;
        public Sprite spriteClosed;
        public Sprite spriteClosedLit;

        [Header("Luz y Vendedor")]
        public TimedLightProp stallLight;
        public GameObject vendorNPC;

        [Header("Horarios Comerciales de Vicuña")]
        [Range(0f, 24f)] public float openHour = 8.0f;
        [Range(0f, 24f)] public float closingHour = 19.5f;
        [Range(0f, 24f)] public float closedWithLightHour = 20.5f;
        [Range(0f, 24f)] public float closedDarkHour = 23.5f;

        public StallVisualState CurrentState { get; private set; } = StallVisualState.Open;

        private SpriteRenderer _renderer;
        private float _lastEvaluatedHour = -999f;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (spriteOpen == null && _renderer != null)
            {
                spriteOpen = _renderer.sprite;
            }
        }

        private void OnEnable()
        {
            GameEvents.OnClockTick += HandleClockTick;
            DayNightVisualController.OnVisualStateChanged += HandleVisualStateChanged;
            UpdateStallState();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
        }

        private void Start()
        {
            UpdateStallState();
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            UpdateStallState(hour + minute / 60f);
        }

        private void HandleVisualStateChanged(DayNightVisualState state, float hour)
        {
            UpdateStallState(hour);
        }

        public void UpdateStallState()
        {
            float hour = 12f;
            if (WorldClockManager.Instance != null)
            {
                hour = WorldClockManager.Instance.CurrentHour + WorldClockManager.Instance.CurrentMinute / 60f;
            }
            UpdateStallState(hour);
        }

        public void UpdateStallState(float hour)
        {
            hour = Mathf.Repeat(hour, 24f);
            if (Mathf.Abs(hour - _lastEvaluatedHour) < 0.02f) return;
            _lastEvaluatedHour = hour;

            StallVisualState targetState;
            if (hour >= openHour && hour < closingHour)
            {
                targetState = StallVisualState.Open;
            }
            else if (hour >= closingHour && hour < closedWithLightHour)
            {
                targetState = StallVisualState.ClosingTransition;
            }
            else if (hour >= closedWithLightHour && hour < closedDarkHour)
            {
                targetState = StallVisualState.ClosedWithLight;
            }
            else
            {
                targetState = StallVisualState.ClosedDark;
            }

            SetVisualState(targetState);
        }

        public void SetVisualState(StallVisualState state)
        {
            CurrentState = state;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null) return;

            switch (state)
            {
                case StallVisualState.Open:
                    if (spriteOpen != null) _renderer.sprite = spriteOpen;
                    if (vendorNPC != null && !vendorNPC.activeSelf) vendorNPC.SetActive(true);
                    if (stallLight != null) stallLight.SetLit(false);
                    break;

                case StallVisualState.ClosingTransition:
                    Sprite closingSp = (spriteClosing != null) ? spriteClosing : (spriteClosed != null ? spriteClosed : spriteOpen);
                    if (closingSp != null) _renderer.sprite = closingSp;
                    // Vendedor aún presente terminando de recoger
                    if (vendorNPC != null && !vendorNPC.activeSelf) vendorNPC.SetActive(true);
                    if (stallLight != null) stallLight.SetLit(true);
                    break;

                case StallVisualState.ClosedWithLight:
                    Sprite closedLitSp = (spriteClosedLit != null) ? spriteClosedLit : (spriteClosed != null ? spriteClosed : spriteOpen);
                    if (closedLitSp != null) _renderer.sprite = closedLitSp;
                    // Vendedor ya se retiró del puesto
                    if (vendorNPC != null && vendorNPC.activeSelf) vendorNPC.SetActive(false);
                    if (stallLight != null) stallLight.SetLit(true);
                    break;

                case StallVisualState.ClosedDark:
                    Sprite closedDarkSp = (spriteClosed != null) ? spriteClosed : spriteOpen;
                    if (closedDarkSp != null) _renderer.sprite = closedDarkSp;
                    if (vendorNPC != null && vendorNPC.activeSelf) vendorNPC.SetActive(false);
                    if (stallLight != null) stallLight.SetLit(false);
                    break;
            }
        }
    }
}
