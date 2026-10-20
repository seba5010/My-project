using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.Environment
{
    /// <summary>
    /// Controla la iluminación ambiental, el color del cielo y la transición visual Día/Noche
    /// sincronizado con WorldClockManager (1 día = 15 minutos reales).
    /// </summary>
    public class DayNightVisualController : MonoBehaviour
    {
        public static DayNightVisualController Instance { get; private set; }

        [Header("Referencias Visuales")]
        public Image ambientOverlayImage;
        public Camera targetCamera;

        [Header("Colores de Cielo de Vicuña (Background)")]
        public Color daySkyColor = new Color(0.48f, 0.73f, 0.94f, 1f); // Cielo azul radiante de Vicuña (Elqui)
        public Color sunsetSkyColor = new Color(0.88f, 0.52f, 0.32f, 1f); // Atardecer dorado elquino
        public Color nightSkyColor = new Color(0.08f, 0.10f, 0.22f, 1f); // Noche estrellada de Vicuña
        public Color dawnSkyColor = new Color(0.70f, 0.65f, 0.82f, 1f); // Alba suave del valle

        [Header("Colores de Tinte Ambiental (Overlay)")]
        public Color dayAmbientTint = new Color(1f, 1f, 1f, 0f); // 100% transparente en el día (cero oscurecimiento)
        public Color sunsetAmbientTint = new Color(0.95f, 0.55f, 0.20f, 0.15f); // Tinte cálido dorado sutil
        public Color nightAmbientTint = new Color(0.08f, 0.10f, 0.26f, 0.32f); // Noche acogedora y completamente visible (NUNCA negra)
        public Color dawnAmbientTint = new Color(1.0f, 0.75f, 0.45f, 0.10f); // Alba suave dorada

        [Header("Faroles y Luces Nocturnas")]
        public List<GameObject> nightLights = new List<GameObject>();

        private float cachedTime = -1f;
        private bool isCurrentlyNight = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (targetCamera == null)
            {
                targetCamera = Camera.main;
            }

            EnsureAmbientOverlay();
            DiscoverStreetLamps();
            // Aplicar inmediatamente luz de día para evitar cualquier flash oscuro en el arranque
            UpdateDayNightVisuals(force: true);
        }

        private void Start()
        {
            UpdateDayNightVisuals(force: true);
        }

        private void Update()
        {
            UpdateDayNightVisuals(force: false);
        }

        public void EnsureAmbientOverlay()
        {
            if (ambientOverlayImage != null) return;

            // Buscar en escena si ya existe un DayNightOverlay
            var existingOverlay = GameObject.Find("DayNight_AmbientOverlay");
            if (existingOverlay != null)
            {
                ambientOverlayImage = existingOverlay.GetComponent<Image>();
                if (ambientOverlayImage != null) return;
            }

            // Buscar Canvas principal para albergar el overlay ambiental a pantalla completa
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null) return;

            GameObject overlayGO = new GameObject("DayNight_AmbientOverlay", typeof(RectTransform), typeof(Image));
            overlayGO.transform.SetParent(canvas.transform, false);
            overlayGO.transform.SetAsFirstSibling(); // Detrás de la UI pero delante del juego

            RectTransform rt = overlayGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            ambientOverlayImage = overlayGO.GetComponent<Image>();
            ambientOverlayImage.color = new Color(0, 0, 0, 0);
            ambientOverlayImage.raycastTarget = false; // Jamás bloquear toques o clics
        }

        public void DiscoverStreetLamps()
        {
            nightLights.Clear();
            var allRenderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (var sr in allRenderers)
            {
                if (sr == null || sr.gameObject == null) continue;
                string name = sr.gameObject.name.ToLower();
                if (name.Contains("streetlamp") || name.Contains("street_lamp") || name.Contains("farol") || name.Contains("lamp"))
                {
                    // Crear o registrar halo de luz cálida nocturna
                    Transform glowChild = sr.transform.Find("NightGlow");
                    if (glowChild == null)
                    {
                        GameObject glowGO = new GameObject("NightGlow");
                        glowGO.transform.SetParent(sr.transform, false);
                        glowGO.transform.localPosition = new Vector3(0f, 0.65f, 0f);
                        SpriteRenderer glowSR = glowGO.AddComponent<SpriteRenderer>();
                        glowSR.sprite = sr.sprite;
                        glowSR.color = new Color(1f, 0.92f, 0.45f, 0.75f);
                        glowSR.sortingOrder = sr.sortingOrder + 1;
                        glowGO.transform.localScale = Vector3.one * 1.35f;
                        glowGO.SetActive(false);
                        nightLights.Add(glowGO);
                    }
                    else
                    {
                        nightLights.Add(glowChild.gameObject);
                    }
                }
            }
        }

        public void UpdateDayNightVisuals(bool force)
        {
            float hour = 9.0f; // 09:00 AM (Pleno Día Soleado) por defecto para que jamás inicie oscuro
            if (WorldClockManager.Instance != null)
            {
                hour = WorldClockManager.Instance.CurrentHour + (WorldClockManager.Instance.CurrentMinute / 60f);
            }

            if (!force && Mathf.Abs(hour - cachedTime) < 0.01f) return;
            cachedTime = hour;

            Color currentSky;
            Color currentAmbient;

            // 05:00 - 07:30 : Amanecer (Dawn)
            if (hour >= 5.0f && hour < 7.5f)
            {
                float t = Mathf.InverseLerp(5.0f, 7.5f, hour);
                currentSky = Color.Lerp(nightSkyColor, dawnSkyColor, t);
                currentAmbient = Color.Lerp(nightAmbientTint, dawnAmbientTint, t);
            }
            // 07:30 - 08:30 : Transición a Día Pleno
            else if (hour >= 7.5f && hour < 8.5f)
            {
                float t = Mathf.InverseLerp(7.5f, 8.5f, hour);
                currentSky = Color.Lerp(dawnSkyColor, daySkyColor, t);
                currentAmbient = Color.Lerp(dawnAmbientTint, dayAmbientTint, t);
            }
            // 08:30 - 18:00 : Día Soleado
            else if (hour >= 8.5f && hour < 18.0f)
            {
                currentSky = daySkyColor;
                currentAmbient = dayAmbientTint;
            }
            // 18:00 - 20:30 : Atardecer Dorado del Elqui (Sunset)
            else if (hour >= 18.0f && hour < 20.5f)
            {
                float t = Mathf.InverseLerp(18.0f, 20.5f, hour);
                currentSky = Color.Lerp(daySkyColor, sunsetSkyColor, t);
                currentAmbient = Color.Lerp(dayAmbientTint, sunsetAmbientTint, t);
            }
            // 20:30 - 22:00 : Transición a Noche
            else if (hour >= 20.5f && hour < 22.0f)
            {
                float t = Mathf.InverseLerp(20.5f, 22.0f, hour);
                currentSky = Color.Lerp(sunsetSkyColor, nightSkyColor, t);
                currentAmbient = Color.Lerp(sunsetAmbientTint, nightAmbientTint, t);
            }
            // 22:00 - 05:00 : Noche Estrellada de Vicuña
            else
            {
                currentSky = nightSkyColor;
                currentAmbient = nightAmbientTint;
            }

            if (targetCamera != null)
            {
                targetCamera.backgroundColor = currentSky;
            }

            if (ambientOverlayImage != null)
            {
                ambientOverlayImage.color = currentAmbient;
            }

            // Activar/desactivar faroles y farolas
            bool nightActive = hour >= 20.0f || hour < 6.0f;
            if (nightActive != isCurrentlyNight || force)
            {
                isCurrentlyNight = nightActive;
                foreach (var light in nightLights)
                {
                    if (light != null)
                    {
                        light.SetActive(isCurrentlyNight);
                    }
                }
            }

            // Disparar eventos de audio ambiental
            TriggerAmbientAudioEvents(hour, force);

            // Actualizar partículas ambientales
            if (AmbientParticleManager.Instance != null)
            {
                AmbientParticleManager.Instance.UpdateParticleState();
            }
        }

        private float _lastAudioEventHour = -1f;

        private void TriggerAmbientAudioEvents(float hour, bool force)
        {
            if (!force && Mathf.Abs(hour - _lastAudioEventHour) < 0.5f) return;

            // Eventos de transición horaria
            if (Mathf.Abs(hour - 6.0f) < 0.25f) // Amanecer
            {
                AudioManager.Instance?.PlayAmbientEvent("DawnChorus");
                _lastAudioEventHour = hour;
            }
            else if (Mathf.Abs(hour - 8.0f) < 0.25f) // Día pleno
            {
                AudioManager.Instance?.PlayAmbientEvent("DayStart");
                _lastAudioEventHour = hour;
            }
            else if (Mathf.Abs(hour - 12.0f) < 0.25f) // Mediodía
            {
                AudioManager.Instance?.PlayAmbientEvent("NoonBells");
                _lastAudioEventHour = hour;
            }
            else if (Mathf.Abs(hour - 18.0f) < 0.25f) // Atardecer
            {
                AudioManager.Instance?.PlayAmbientEvent("SunsetCall");
                _lastAudioEventHour = hour;
            }
            else if (Mathf.Abs(hour - 20.0f) < 0.25f) // Noche
            {
                AudioManager.Instance?.PlayAmbientEvent("NightFall");
                _lastAudioEventHour = hour;
            }
            else if (Mathf.Abs(hour - 22.0f) < 0.25f) // Noche profunda
            {
                AudioManager.Instance?.PlayAmbientEvent("NightDeep");
                _lastAudioEventHour = hour;
            }
        }
    }
}
