using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;

namespace VillaDelChef.Environment
{
    /// <summary>
    /// Componente para props emisores de luz (velas de mesa, faroles de pared, ampolletas colgantes, hornos).
    /// Alterna el sprite entre encendido y apagado, activa/desactiva el halo cálido y aplica micro-parpadeo orgánico.
    /// </summary>
    public class TimedLightProp : MonoBehaviour
    {
        [Header("Sprites")]
        public Sprite litSprite;
        public Sprite unlitSprite;

        [Header("Efectos Luminosos")]
        public GameObject haloChild;
        public SpriteRenderer haloRenderer;
        public Color lightColor = new Color(1f, 0.88f, 0.55f, 0.85f);
        public float haloScale = 1.0f;

        [Header("Micro-Parpadeo Orgánico")]
        public bool enableFlicker = true;
        [Range(0.5f, 10f)] public float flickerSpeed = 3.2f;
        [Range(0.01f, 0.2f)] public float flickerAmount = 0.05f;

        [Header("Ventana Horaria de Encendido")]
        [Range(0f, 24f)] public float turnOnHour = 19.5f;
        [Range(0f, 24f)] public float turnOffHour = 7.0f;

        private SpriteRenderer _propRenderer;
        private bool _isLit;
        private float _seedOffset;
        private Color _baseHaloColor;
        private bool _haloVisualConfigured;

        private void Awake()
        {
            _propRenderer = GetComponent<SpriteRenderer>();
            _seedOffset = (transform.position.x * 7.13f + transform.position.y * 3.71f) % 100f;
            EnsureHalo();
        }

        private void OnEnable()
        {
            GameEvents.OnClockTick += HandleClockTick;
            DayNightVisualController.OnVisualStateChanged += HandleVisualStateChanged;
            UpdateLightState();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
        }

        private void Start()
        {
            UpdateLightState();
        }

        private void Update()
        {
            if (_isLit && enableFlicker && haloRenderer != null && haloRenderer.gameObject.activeSelf)
            {
                // Micro-variación suave combinando dos ondas sinusoidales desfasadas
                float t = Time.time * flickerSpeed + _seedOffset;
                float wave = Mathf.Sin(t) * 0.6f + Mathf.Sin(t * 1.73f) * 0.4f;
                float intensity = 1.0f + wave * flickerAmount;
                haloRenderer.color = new Color(
                    _baseHaloColor.r,
                    _baseHaloColor.g,
                    _baseHaloColor.b,
                    Mathf.Clamp01(_baseHaloColor.a * intensity)
                );
            }
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            UpdateLightState(hour + minute / 60f);
        }

        private void HandleVisualStateChanged(DayNightVisualState state, float hour)
        {
            UpdateLightState(hour);
        }

        public void UpdateLightState()
        {
            float hour = 12f;
            if (WorldClockManager.Instance != null)
            {
                hour = WorldClockManager.Instance.CurrentHour + WorldClockManager.Instance.CurrentMinute / 60f;
            }
            UpdateLightState(hour);
        }

        public void UpdateLightState(float hour)
        {
            bool shouldBeLit = NightVariantController.IsHourInRange(hour, turnOnHour, turnOffHour);
            SetLit(shouldBeLit);
        }

        public void SetLit(bool lit)
        {
            _isLit = lit;
            if (_propRenderer == null) _propRenderer = GetComponent<SpriteRenderer>();
            if (_propRenderer != null)
            {
                if (lit && litSprite != null) _propRenderer.sprite = litSprite;
                else if (!lit && unlitSprite != null) _propRenderer.sprite = unlitSprite;
            }

            EnsureHalo();
            if (haloChild != null && haloChild.activeSelf != lit)
            {
                haloChild.SetActive(lit);
            }
        }

        public void EnsureHalo()
        {
            // Si el renderer fue asignado en Inspector, el objeto hijo debe ser el mismo
            // para que SetLit no active un halo vacío distinto al visible.
            if (haloChild == null && haloRenderer != null)
            {
                haloChild = haloRenderer.gameObject;
            }

            if (haloChild == null)
            {
                Transform existing = transform.Find("LightHalo");
                if (existing != null) haloChild = existing.gameObject;
                else
                {
                    haloChild = new GameObject("LightHalo");
                    haloChild.transform.SetParent(transform, false);
                    haloChild.transform.localPosition = Vector3.zero;
                    haloChild.transform.localScale = Vector3.one * haloScale;
                }
            }

            if (haloRenderer == null && haloChild != null)
            {
                haloRenderer = haloChild.GetComponent<SpriteRenderer>();
                if (haloRenderer == null) haloRenderer = haloChild.AddComponent<SpriteRenderer>();
            }

            if (haloRenderer == null) return;

            // Configuración pesada (sprite/material) una sola vez por prop.
            if (!_haloVisualConfigured)
            {
                if (haloRenderer.sprite == null)
                {
                    haloRenderer.sprite = Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial")
                                       ?? Resources.Load<Sprite>("Decorations/light_halo_warm");
                }

                Shader unlit = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                if (unlit != null)
                {
                    haloRenderer.sharedMaterial = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave };
                }
                _haloVisualConfigured = true;
            }

            // El tinte base se sincroniza siempre; DiscoverRestaurantNightProps asigna
            // lightColor después de AddComponent y el halo debe respetar ese alpha.
            haloRenderer.sortingOrder = (_propRenderer != null) ? _propRenderer.sortingOrder + 1 : 10;
            haloRenderer.color = lightColor;
            _baseHaloColor = lightColor;
        }
    }
}
