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

        [Header("Animación de Fuego / Llama")]
        [Tooltip("Secuencia de frames para animar la llama o fuego vivo en pixel art")]
        public Sprite[] litAnimationFrames;
        [Range(1f, 20f)] public float animationFps = 6.5f;
        [Tooltip("Modula la escala del halo suavemente en sincronía con la respiración del fuego")]
        public bool enableFlameBreathe = true;

        [Header("Efectos Luminosos")]
        public GameObject haloChild;
        public SpriteRenderer haloRenderer;
        public Color lightColor = new Color(1f, 0.86f, 0.52f, 0.50f);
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
        private bool _hasAppliedLitState;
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
            if (_isLit)
            {
                // Animación de frames de fuego en el prop (llama viva de pixel art)
                if (litAnimationFrames != null && litAnimationFrames.Length > 1 && _propRenderer != null)
                {
                    float animTime = Time.time * animationFps + _seedOffset;
                    int frameIdx = Mathf.FloorToInt(animTime) % litAnimationFrames.Length;
                    if (frameIdx < 0) frameIdx += litAnimationFrames.Length;
                    if (litAnimationFrames[frameIdx] != null && _propRenderer.sprite != litAnimationFrames[frameIdx])
                    {
                        _propRenderer.sprite = litAnimationFrames[frameIdx];
                    }
                }

                if (enableFlicker && haloRenderer != null && haloRenderer.gameObject.activeSelf)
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

                    // Respiración orgánica coordinada del halo luminoso
                    if (enableFlameBreathe && haloChild != null)
                    {
                        float breatheScale = haloScale * (1.0f + wave * flickerAmount * 0.4f);
                        haloChild.transform.localScale = Vector3.one * breatheScale;
                    }
                }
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
            if (_hasAppliedLitState && _isLit == lit)
            {
                if (haloChild == null) EnsureHalo();
                if (haloChild != null && haloChild.activeSelf != lit)
                {
                    haloChild.SetActive(lit);
                }
                // AddComponent en runtime ejecuta OnEnable ANTES de que
                // DayNightVisualController asigne litAnimationFrames/unlitSprite/lightColor.
                // Completar esa configuración pendiente sin reiniciar la animación de llama.
                if (_propRenderer == null) _propRenderer = GetComponent<SpriteRenderer>();
                if (_propRenderer != null && _propRenderer.sprite == null)
                {
                    if (lit)
                    {
                        if (litAnimationFrames != null && litAnimationFrames.Length > 0 && litAnimationFrames[0] != null)
                            _propRenderer.sprite = litAnimationFrames[0];
                        else if (litSprite != null)
                            _propRenderer.sprite = litSprite;
                    }
                    else if (unlitSprite != null)
                    {
                        _propRenderer.sprite = unlitSprite;
                    }
                }
                // El tinte base puede asignarse después de la primera evaluación;
                // sincronizarlo una sola vez sin pisar el micro-parpadeo de Update.
                if (haloRenderer != null && _baseHaloColor != lightColor)
                {
                    _baseHaloColor = lightColor;
                    haloRenderer.color = lightColor;
                }
                return;
            }

            _hasAppliedLitState = true;
            _isLit = lit;
            if (_propRenderer == null) _propRenderer = GetComponent<SpriteRenderer>();
            if (_propRenderer != null)
            {
                if (lit)
                {
                    if (litAnimationFrames != null && litAnimationFrames.Length > 0 && litAnimationFrames[0] != null)
                        _propRenderer.sprite = litAnimationFrames[0];
                    else if (litSprite != null)
                        _propRenderer.sprite = litSprite;
                }
                else if (!lit && unlitSprite != null)
                {
                    _propRenderer.sprite = unlitSprite;
                }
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
                    haloRenderer.sprite = (Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial") is var spriteRef && spriteRef != null ? spriteRef
                                       : Resources.Load<Sprite>("Decorations/light_halo_warm"));
                }

                Shader unlit = (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") is var shaderRef && shaderRef != null ? shaderRef : Shader.Find("Sprites/Default"));
                if (unlit != null)
                {
                    haloRenderer.sharedMaterial = new Material(unlit) { hideFlags = HideFlags.HideAndDontSave };
                }
                _haloVisualConfigured = true;
            }

            // El tinte base se sincroniza siempre; DiscoverRestaurantNightProps asigna
            // lightColor después de AddComponent y el halo debe respetar ese alpha.
            // Halo POR DELANTE del prop emisor (velas, faroles, ampolletas, puestos de feria).
            // R10 solo prohíbe halos frontales en estaciones de cocina, cuyo FX se gestiona
            // aparte en CookingStation.EnsureCookingFX con sortingOrder = estación - 1.
            haloRenderer.sortingOrder = (_propRenderer != null) ? _propRenderer.sortingOrder + 1 : 10;
            haloRenderer.color = lightColor;
            _baseHaloColor = lightColor;
        }
    }
}
