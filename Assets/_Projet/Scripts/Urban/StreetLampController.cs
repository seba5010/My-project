using System;
using System.Reflection;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;

namespace VillaDelChef.Environment
{
    /// <summary>
    /// Controlador de iluminación para los faroles coloniales de Vicuña (Town_StreetLamp_*).
    /// Enciende automáticamente el halo cálido y Light2D durante el ciclo nocturno (19:00 a 06:00).
    /// </summary>
    public class StreetLampController : MonoBehaviour
    {
        [Header("Configuración de Iluminación")]
        public GameObject nightGlow;
        public Color warmLightColor = new Color(1f, 0.82f, 0.38f, 0.85f);
        public float lightRadius = 3.5f;

        private SpriteRenderer glowRenderer;
        private Component light2DComponent;

        private void Awake()
        {
            EnsureNightGlow();
        }

        private void OnEnable()
        {
            GameEvents.OnClockTick += HandleClockTick;
            UpdateLampLighting();
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
        }

        private void Start()
        {
            UpdateLampLighting();
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            UpdateLampLighting();
        }

        public void UpdateLampLighting()
        {
            int hour = 12;
            if (WorldClockManager.Instance != null)
            {
                hour = WorldClockManager.Instance.CurrentHour;
            }

            bool isNight = hour >= 19 || hour < 6;
            SetNightGlow(isNight);
        }

        public void SetNightGlow(bool active)
        {
            EnsureNightGlow();
            if (nightGlow != null && nightGlow.activeSelf != active)
            {
                nightGlow.SetActive(active);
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
                // No reutilizar el sprite del farol: un duplicado tintado produce una
                // silueta amarilla, no un halo de luz. Esto también corrige objetos
                // NightGlow creados por versiones anteriores del bootstrap.
                glowRenderer.sprite = CreateSoftRadialHaloSprite(64);
                glowRenderer.sortingOrder = 6;
                glowRenderer.color = warmLightColor;
            }

            if (nightGlow != null)
            {
                // El sprite radial mide 4 unidades de diámetro a 16 PPU; se escala
                // para que lightRadius represente el radio visual configurado.
                float haloScale = Mathf.Max(0.1f, lightRadius * 0.5f);
                nightGlow.transform.localScale = new Vector3(haloScale, haloScale, 1f);
            }

            // Integración reflexiva con Light2D si URP 2D está activo
            if (light2DComponent == null && nightGlow != null)
            {
                Type light2DType = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.2D.Runtime")
                    ?? Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
                if (light2DType != null)
                {
                    light2DComponent = nightGlow.GetComponent(light2DType);
                    if (light2DComponent == null)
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
}
