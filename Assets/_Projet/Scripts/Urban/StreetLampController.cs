using System;
using System.Reflection;
using UnityEngine;
using VillaDelChef.Core;

namespace VillaDelChef.Environment
{
    /// <summary>
    /// Controlador de iluminación para los faroles coloniales de Vicuña (Town_StreetLamp_*).
    /// Enciende el halo cálido y Light2D con el mismo criterio horario del controlador ambiental.
    /// </summary>
    public class StreetLampController : MonoBehaviour
    {
        [Header("Sprites de Farol")]
        public Sprite lampOff;
        public Sprite lampLit;

        [Header("Configuración de Iluminación")]
        public GameObject nightGlow;
        public Color warmLightColor = new Color(1f, 0.82f, 0.38f, 0.85f);
        public float lightRadius = 3.5f;

        [Header("Charco de Luz de Suelo")]
        public GameObject groundPuddle;
        public Color groundPuddleColor = new Color(1f, 0.88f, 0.55f, 0.40f);

        private SpriteRenderer lampRenderer;
        private SpriteRenderer glowRenderer;
        private Component light2DComponent;
        private bool _glowVisualConfigured;
        private bool _groundPuddleVisualConfigured;

        private void Awake()
        {
            lampRenderer = GetComponent<SpriteRenderer>();
            if (lampOff == null && lampRenderer != null)
            {
                lampOff = lampRenderer.sprite;
            }
            if (lampLit == null)
            {
                lampLit = Resources.Load<Sprite>("Decorations/street_lamp_vicuna_lit");
            }
            EnsureNightGlow();
            EnsureGroundPuddle();
        }

        public static readonly System.Collections.Generic.HashSet<StreetLampController> ActiveLamps = new System.Collections.Generic.HashSet<StreetLampController>();

        private void OnEnable()
        {
            ActiveLamps.Add(this);
            GameEvents.OnClockTick += HandleClockTick;
            DayNightVisualController.OnVisualStateChanged += HandleVisualStateChanged;
            UpdateLampLighting();
        }

        private void OnDisable()
        {
            ActiveLamps.Remove(this);
            GameEvents.OnClockTick -= HandleClockTick;
            DayNightVisualController.OnVisualStateChanged -= HandleVisualStateChanged;
        }

        private void Start()
        {
            UpdateLampLighting();
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            UpdateLampLighting(hour + minute / 60f);
        }

        private void HandleVisualStateChanged(DayNightVisualState state, float hour)
        {
            UpdateLampLighting(hour);
        }

        public void UpdateLampLighting(float hourOverride = -1f)
        {
            float hour = hourOverride >= 0f ? hourOverride : DayPhaseSchedule.GetCurrentHour();
            SetNightGlow(DayPhaseSchedule.AreLightsOn(hour));
        }

        public void SetNightGlow(bool active)
        {
            EnsureNightGlow();
            EnsureGroundPuddle();

            if (lampRenderer == null) lampRenderer = GetComponent<SpriteRenderer>();
            if (lampRenderer != null && GetComponent<VillaDelChef.URBAN.WindowLightController>() == null)
            {
                Sprite targetSprite = active ? (lampLit != null ? lampLit : lampOff) : lampOff;
                if (targetSprite != null && lampRenderer.sprite != targetSprite)
                {
                    lampRenderer.sprite = targetSprite;
                }
            }

            if (nightGlow != null && nightGlow.activeSelf != active)
            {
                nightGlow.SetActive(active);
            }

            if (groundPuddle != null && groundPuddle.activeSelf != active)
            {
                groundPuddle.SetActive(active);
            }
        }

        public void EnsureNightGlow()
        {
            if (nightGlow == null)
            {
                Transform existing = transform.Find("NightGlow");
                if (existing != null)
                {
                    nightGlow = existing.gameObject;
                }
                else
                {
                    nightGlow = new GameObject("NightGlow");
                    nightGlow.transform.SetParent(transform, false);
                    nightGlow.transform.localPosition = new Vector3(0f, 0.8f, 0f); // Altura de la linterna del farol
                }
            }

            if (glowRenderer == null && nightGlow != null)
            {
                glowRenderer = nightGlow.GetComponent<SpriteRenderer>();
                if (glowRenderer == null)
                {
                    glowRenderer = nightGlow.AddComponent<SpriteRenderer>();
                }
            }

            if (glowRenderer != null)
            {
                if (!_glowVisualConfigured)
                {
                    glowRenderer.sprite = (Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial") is var spriteRef && spriteRef != null ? spriteRef
                                       : (Resources.Load<Sprite>("Decorations/light_halo_warm") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                       : CreateSoftRadialHaloSprite(64)));
                    Material luz = MaterialDeLuz();
                    if (luz != null) glowRenderer.sharedMaterial = luz;
                    _glowVisualConfigured = true;
                }
                glowRenderer.sortingOrder = lampRenderer != null ? Mathf.Min(5, lampRenderer.sortingOrder - 1) : 5;
                glowRenderer.color = new Color(warmLightColor.r, warmLightColor.g, warmLightColor.b, warmLightColor.a * 0.55f); // halo suave: se ve la calle detrás
            }

            if (nightGlow != null)
            {
                float haloScale = Mathf.Max(0.1f, lightRadius * 0.5f);
                nightGlow.transform.localScale = new Vector3(haloScale, haloScale, 1f);
            }

            // Integración reflexiva con Light2D si URP 2D está activo y existe luz global en escena
            if (light2DComponent == null && nightGlow != null)
            {
                Type light2DType = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.2D.Runtime")
                    ?? Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
                if (light2DType != null)
                {
                    light2DComponent = nightGlow.GetComponent(light2DType);
                    if (light2DComponent == null && ExisteLuzGlobalEnEscena(light2DType))
                    {
                        light2DComponent = nightGlow.AddComponent(light2DType);
                    }
                    if (light2DComponent != null)
                    {
                        var colorProp = light2DType.GetProperty("color");
                        colorProp?.SetValue(light2DComponent, warmLightColor);
                        var intensityProp = light2DType.GetProperty("intensity");
                        intensityProp?.SetValue(light2DComponent, 1.25f);
                    }
                }
            }
        }

        private static bool ExisteLuzGlobalEnEscena(Type light2DType)
        {
            if (light2DType == null) return false;
            UnityEngine.Object[] luces = FindObjectsByType(light2DType, FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            PropertyInfo lightTypeProp = light2DType.GetProperty("lightType");
            if (lightTypeProp == null) return false;

            for (int i = 0; i < luces.Length; i++)
            {
                object val = lightTypeProp.GetValue(luces[i]);
                if (val != null && string.Equals(val.ToString(), "Global", StringComparison.Ordinal))
                    return true;
            }
            return false;
        }

        public void EnsureGroundPuddle()
        {
            if (groundPuddle == null)
            {
                Transform existing = transform.Find("GroundPuddle");
                if (existing != null)
                {
                    groundPuddle = existing.gameObject;
                }
                else
                {
                    groundPuddle = new GameObject("GroundPuddle");
                    groundPuddle.transform.SetParent(transform, false);
                    groundPuddle.transform.localPosition = new Vector3(0f, -1.2f, 0f); // Base del farol sobre el suelo
                    groundPuddle.transform.localScale = new Vector3(1.4f, 0.8f, 1f);
                }
            }

            if (groundPuddle != null)
            {
                SpriteRenderer puddleSR = groundPuddle.GetComponent<SpriteRenderer>();
                if (puddleSR == null) puddleSR = groundPuddle.AddComponent<SpriteRenderer>();

                if (!_groundPuddleVisualConfigured)
                {
                    puddleSR.sprite = (Resources.Load<Sprite>("Decorations/fx_light_halo_soft_ellipse") is var spriteRef && spriteRef != null ? spriteRef
                                   : Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial"));
                    Material luz = MaterialDeLuz();
                    if (luz != null) puddleSR.sharedMaterial = luz;
                    _groundPuddleVisualConfigured = true;
                }
                puddleSR.sortingOrder = 3;
                puddleSR.color = groundPuddleColor;
            }
        }

        private static Material _materialDeLuz;

        /// <summary>Un solo material para todos los faroles: se dibujan juntos y no se acumulan al cambiar de sección.</summary>
        private static Material MaterialDeLuz()
        {
            if (_materialDeLuz != null) return _materialDeLuz;
            Shader sinLuz = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
            if (sinLuz == null) sinLuz = Shader.Find("Sprites/Default");
            if (sinLuz != null) _materialDeLuz = new Material(sinLuz) { hideFlags = HideFlags.HideAndDontSave };
            return _materialDeLuz;
        }

        private static Sprite cachedHalo;
        private static Sprite CreateSoftRadialHaloSprite(int size)
        {
            if (cachedHalo != null) return cachedHalo;

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;

            Vector2 center = new Vector2(size * 0.5f, size * 0.5f);
            float radius = size * 0.48f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    float t = Mathf.Clamp01(dist / radius);
                    float alpha = Mathf.Pow(1f - t, 2f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            cachedHalo = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return cachedHalo;
        }
    }

    /// <summary>
    /// Alias modular para StreetLampController para estandarización de nomenclatura.
    /// </summary>
    public class StreetLampVisualController : StreetLampController
    {
    }
}
