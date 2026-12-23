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
        [Tooltip("Variante de mañana/amanecer (05:00 - 08:30) con puesto abierto y luz matutina")]
        public Sprite spriteDawn;
        [Tooltip("Variante de tarde/atardecer (17:00 - 20:30) con puesto abierto y luz crepuscular")]
        public Sprite spriteSunset;
        [Tooltip("Variante nocturna con luz cálida en vitrina (20:30 - 23:30) con local cerrado")]
        public Sprite spriteNight;
        public Sprite spriteClosing;
        public Sprite spriteClosed;
        public Sprite spriteClosedLit;

        [Header("Luz y Vendedor")]
        public TimedLightProp stallLight;
        public GameObject vendorNPC;

        [Header("Horarios Comerciales de Vicuña")]
        // L6-06-DEV-B: el horario comercial ya lo decide DayPhaseSchedule (06:00 - 20:30).
        // Los campos se conservan porque las escenas serializadas los referencian; no se borran.
        [HideInInspector]
        [System.Obsolete("Usar DayPhaseSchedule")]
        [Range(0f, 24f)] public float openHour = 6.0f;
        [HideInInspector]
        [System.Obsolete("Usar DayPhaseSchedule")]
        [Range(0f, 24f)] public float closingHour = 20.5f;
        [Range(0f, 24f)] public float closedWithLightHour = 20.5f;
        [Range(0f, 24f)] public float closedDarkHour = 23.5f;

        public StallVisualState CurrentState { get; private set; } = StallVisualState.Open;

        private SpriteRenderer _renderer;
        private float _lastEvaluatedHour = -999f;
        private DayPhase _lastEvaluatedPhase;
        private bool _lastEvaluatedShopOpen;
        private bool _hasEvaluated;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            if (spriteOpen == null && _renderer != null)
            {
                spriteOpen = _renderer.sprite;
            }

            if (_renderer != null && _renderer.sprite != null)
            {
                string baseName = _renderer.sprite.name.ToLowerInvariant()
                    .Replace("_closed_lit", "")
                    .Replace("_closed", "")
                    .Replace("_dawn", "")
                    .Replace("_sunset", "")
                    .Replace("_night", "");

                if (spriteDawn == null)
                {
                    spriteDawn = (Resources.Load<Sprite>($"Exterior/Storefronts/{baseName}_dawn") is var spriteRef && spriteRef != null ? spriteRef
                              : (Resources.Load<Sprite>($"Exterior/{baseName}_dawn") is var spriteRef6 && spriteRef6 != null ? spriteRef6
                              : Resources.Load<Sprite>($"Decorations/{baseName}_dawn")));
                }
                if (spriteSunset == null)
                {
                    spriteSunset = (Resources.Load<Sprite>($"Exterior/Storefronts/{baseName}_sunset") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                : (Resources.Load<Sprite>($"Exterior/{baseName}_sunset") is var spriteRef7 && spriteRef7 != null ? spriteRef7
                                : Resources.Load<Sprite>($"Decorations/{baseName}_sunset")));
                }
                if (spriteNight == null)
                {
                    spriteNight = (Resources.Load<Sprite>($"Exterior/Storefronts/{baseName}_night") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                               : (Resources.Load<Sprite>($"Exterior/{baseName}_night") is var spriteRef8 && spriteRef8 != null ? spriteRef8
                               : Resources.Load<Sprite>($"Decorations/{baseName}_night")));
                }
                if (spriteClosed == null)
                {
                    spriteClosed = (Resources.Load<Sprite>($"Exterior/Storefronts/{baseName}_closed") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                                : (Resources.Load<Sprite>($"Exterior/{baseName}_closed") is var spriteRef9 && spriteRef9 != null ? spriteRef9
                                : Resources.Load<Sprite>($"Decorations/{baseName}_closed")));
                }
                if (spriteClosedLit == null)
                {
                    spriteClosedLit = (Resources.Load<Sprite>($"Exterior/Storefronts/{baseName}_closed_lit") is var spriteRef5 && spriteRef5 != null ? spriteRef5
                                   : (spriteNight != null ? spriteNight
                                   : spriteClosed));
                }
            }
        }

        private void OnEnable()
        {
            // Al reactivar, forzar reevaluación aunque la fase/hora/estado comercial no cambien.
            _hasEvaluated = false;
            _lastEvaluatedHour = -999f;
            _lastEvaluatedPhase = default;
            _lastEvaluatedShopOpen = false;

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
            DayPhase phase = DayPhaseSchedule.GetPhase(hour);
            bool shopOpen = DayPhaseSchedule.IsShopOpen(hour);
            if (_hasEvaluated && phase == _lastEvaluatedPhase && shopOpen == _lastEvaluatedShopOpen &&
                Mathf.Abs(hour - _lastEvaluatedHour) < 0.01f) return;
            _hasEvaluated = true;
            _lastEvaluatedHour = hour;
            _lastEvaluatedPhase = phase;
            _lastEvaluatedShopOpen = shopOpen;

            StallVisualState targetState;
            if (shopOpen)
            {
                targetState = StallVisualState.Open;
            }
            else if (phase == DayPhase.Night)
            {
                targetState = StallVisualState.ClosedWithLight;
            }
            else
            {
                targetState = StallVisualState.ClosedDark;
            }

            SetVisualState(targetState, hour);
        }

        public void SetVisualState(StallVisualState state)
        {
            float h = _lastEvaluatedHour >= 0f ? _lastEvaluatedHour : 12f;
            SetVisualState(state, h);
        }

        public void SetVisualState(StallVisualState state, float hour)
        {
            CurrentState = state;
            if (_renderer == null) _renderer = GetComponent<SpriteRenderer>();
            if (_renderer == null) return;

            switch (state)
            {
                case StallVisualState.Open:
                    Sprite activeOpenSprite = spriteOpen;
                    DayPhase openPhase = DayPhaseSchedule.GetPhase(hour);
                    if (openPhase == DayPhase.Dawn && spriteDawn != null)
                    {
                        activeOpenSprite = spriteDawn;
                    }
                    else if (openPhase == DayPhase.Sunset && spriteSunset != null)
                    {
                        activeOpenSprite = spriteSunset;
                    }

                    if (activeOpenSprite != null && _renderer.sprite != activeOpenSprite)
                    {
                        _renderer.sprite = activeOpenSprite;
                    }
                    if (vendorNPC != null && !vendorNPC.activeSelf) vendorNPC.SetActive(true);
                    if (stallLight != null) stallLight.SetLit(false);
                    break;

                case StallVisualState.ClosingTransition:
                    Sprite closingSp = (spriteClosing != null) ? spriteClosing : (spriteSunset != null ? spriteSunset : (spriteClosed != null ? spriteClosed : spriteOpen));
                    if (closingSp != null && _renderer.sprite != closingSp) _renderer.sprite = closingSp;
                    // Vendedor aún presente terminando de recoger
                    if (vendorNPC != null && !vendorNPC.activeSelf) vendorNPC.SetActive(true);
                    if (stallLight != null) stallLight.SetLit(true);
                    break;

                case StallVisualState.ClosedWithLight:
                    Sprite closedLitSp = (spriteClosedLit != null) ? spriteClosedLit : ((spriteNight != null) ? spriteNight : (spriteClosed != null ? spriteClosed : spriteOpen));
                    if (closedLitSp != null && _renderer.sprite != closedLitSp) _renderer.sprite = closedLitSp;
                    // Vendedor ya se retiró del puesto
                    if (vendorNPC != null && vendorNPC.activeSelf) vendorNPC.SetActive(false);
                    if (stallLight != null) stallLight.SetLit(true);
                    break;

                case StallVisualState.ClosedDark:
                    Sprite closedDarkSp = (spriteClosed != null) ? spriteClosed : spriteOpen;
                    if (closedDarkSp != null && _renderer.sprite != closedDarkSp) _renderer.sprite = closedDarkSp;
                    if (vendorNPC != null && vendorNPC.activeSelf) vendorNPC.SetActive(false);
                    if (stallLight != null) stallLight.SetLit(false);
                    break;
            }
        }
    }
}
