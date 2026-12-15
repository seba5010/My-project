using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.URBAN;

namespace VillaDelChef.Environment
{
    public enum DayNightVisualState
    {
        Day,
        Sunset,
        Night,
        Midnight,
        Dawn
    }

    /// <summary>
    /// Cambia la atmósfera del fondo sin oscurecer el plano jugable ni el Canvas.
    /// Pisos, estructuras, muebles y personajes se mantienen legibles mediante
    /// Sprite-Unlit; los faroles y efectos conservan su iluminación decorativa.
    /// </summary>
    public class DayNightVisualController : MonoBehaviour
    {
        public static DayNightVisualController Instance { get; private set; }
        public static event System.Action<DayNightVisualState, float> OnVisualStateChanged;

        [Header("Referencias visuales")]
        [Tooltip("Referencia de compatibilidad. Cualquier overlay heredado se desactiva siempre.")]
        public Image ambientOverlayImage;
        public Camera targetCamera;
        public List<SpriteRenderer> backgroundRenderers = new List<SpriteRenderer>();

        [Header("Cielo de Vicuña")]
        public Color daySkyColor = new Color(0.48f, 0.73f, 0.94f, 1f);
        public Color sunsetSkyColor = new Color(0.88f, 0.52f, 0.32f, 1f);
        public Color nightSkyColor = new Color(0.12f, 0.16f, 0.34f, 1f);
        public Color midnightSkyColor = new Color(0.055f, 0.075f, 0.18f, 1f);
        public Color dawnSkyColor = new Color(0.70f, 0.65f, 0.82f, 1f);

        [Header("Tinte exclusivo del fondo")]
        public Color dayBackgroundTint = Color.white;
        public Color sunsetBackgroundTint = new Color(1f, 0.82f, 0.66f, 1f);
        public Color nightBackgroundTint = new Color(0.72f, 0.78f, 0.94f, 1f);
        public Color midnightBackgroundTint = new Color(0.58f, 0.66f, 0.86f, 1f);
        public Color dawnBackgroundTint = new Color(0.90f, 0.82f, 0.96f, 1f);

        [Header("Faroles y luces nocturnas")]
        public List<GameObject> nightLights = new List<GameObject>();

        private readonly Dictionary<SpriteRenderer, Color> backgroundBaseColors = new Dictionary<SpriteRenderer, Color>();
        private float cachedTime = -1f;
        private bool hasCompletedInitialDiscovery;
        private bool visibilityDirty = false;
        private static Material gameplayUnlitMaterial;
        public Material unlitSpriteMaterial
        {
            get
            {
                if (gameplayUnlitMaterial == null)
                {
                    Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                    if (shader != null)
                    {
                        gameplayUnlitMaterial = new Material(shader)
                        {
                            name = "VillaDelChef_GameplaySpriteUnlit_Runtime",
                            hideFlags = HideFlags.HideAndDontSave
                        };
                    }
                }
                return gameplayUnlitMaterial;
            }
        }

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            if (targetCamera == null) targetCamera = VillaDelChef.Core.MainCameraCache.Get();
            EnsureAmbientOverlay();
            DiscoverBackgroundRenderers();
            DiscoverStreetLamps();
            DiscoverStalls();
            DiscoverFacades();
            DiscoverWallsAndDoors();
            DiscoverRestaurantNightProps();
            EnsureRestaurantAmbientLighting();
            ApplyGameplayVisibilityPolicy();
            hasCompletedInitialDiscovery = true;
            visibilityDirty = false;
            UpdateDayNightVisuals(true);
        }

        private void OnEnable()
        {
            GameEvents.OnClockTick += HandleClockTick;
            GameEvents.OnFurniturePlaced += HandleFurniturePlaced;
            GameEvents.OnCustomerArrived += HandleCustomerArrived;
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= HandleClockTick;
            GameEvents.OnFurniturePlaced -= HandleFurniturePlaced;
            GameEvents.OnCustomerArrived -= HandleCustomerArrived;
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            UpdateDayNightVisuals(false, hour + minute / 60f);
        }

        private void Start()
        {
            StartCoroutine(RefreshAfterSceneBootstrap());
            UpdateDayNightVisuals(true);
        }

        private IEnumerator RefreshAfterSceneBootstrap()
        {
            yield return null;
            DiscoverBackgroundRenderers();
            DiscoverStreetLamps();
            DiscoverStalls();
            DiscoverFacades();
            DiscoverWallsAndDoors();
            DiscoverRestaurantNightProps();
            EnsureRestaurantAmbientLighting();
            ApplyGameplayVisibilityPolicy();
            hasCompletedInitialDiscovery = true;
            visibilityDirty = false;
            UpdateDayNightVisuals(true);
        }

        private void Update()
        {
            UpdateDayNightVisuals(false);

            // Recupera personajes u objetos creados por pooling sin escanear la escena cada frame.
            if (visibilityDirty)
            {
                visibilityDirty = false;
                if (!hasCompletedInitialDiscovery)
                {
                    hasCompletedInitialDiscovery = true;
                    DiscoverStreetLamps();
                    DiscoverWallsAndDoors();
                    DiscoverRestaurantNightProps();
                }
                ApplyGameplayVisibilityPolicy();
            }
        }

        private void HandleFurniturePlaced(VillaDelChef.ScriptableObjects.FurnitureSO furniture, Vector2Int position)
        {
            visibilityDirty = true;
            hasCompletedInitialDiscovery = false;
        }

        private void HandleCustomerArrived(object customer)
        {
            if (customer is Component component) ApplyUnlitToHierarchy(component.gameObject);
        }

        /// <summary>
        /// El overlay antiguo era la causa del oscurecimiento de gameplay y UI. Se conserva
        /// solamente para migrar escenas antiguas: queda transparente, sin raycast y deshabilitado.
        /// </summary>
        public void EnsureAmbientOverlay()
        {
            if (ambientOverlayImage == null)
            {
                GameObject existing = GameObject.Find("DayNight_AmbientOverlay");
                if (existing != null) ambientOverlayImage = existing.GetComponent<Image>();
            }

            if (ambientOverlayImage == null) return;
            ambientOverlayImage.color = Color.clear;
            ambientOverlayImage.raycastTarget = false;
            ambientOverlayImage.enabled = false;
        }

        public void DiscoverBackgroundRenderers()
        {
            backgroundRenderers.RemoveAll(renderer => renderer == null);
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (SpriteRenderer renderer in renderers)
            {
                if (renderer == null || !IsBackgroundRenderer(renderer)) continue;
                if (!backgroundRenderers.Contains(renderer)) backgroundRenderers.Add(renderer);
                if (!backgroundBaseColors.ContainsKey(renderer)) backgroundBaseColors.Add(renderer, renderer.color);
            }
        }

        private static bool IsBackgroundRenderer(SpriteRenderer renderer)
        {
            Transform current = renderer.transform;
            while (current != null)
            {
                string objectName = current.name.ToLowerInvariant();
                if (objectName == "scenery_background" || objectName == "environment_background" || objectName == "sky_background")
                    return true;
                current = current.parent;
            }
            return false;
        }

        public void DiscoverStreetLamps()
        {
            nightLights.RemoveAll(light => light == null);
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (SpriteRenderer renderer in renderers)
            {
                if (renderer == null || renderer.gameObject == null) continue;
                string objectName = renderer.gameObject.name.ToLowerInvariant();
                if (!objectName.Contains("streetlamp") && !objectName.Contains("street_lamp") &&
                    !objectName.Contains("farol") && !objectName.Contains("lamp")) continue;

                StreetLampController controller = renderer.GetComponent<StreetLampController>();
                if (controller == null) controller = renderer.gameObject.AddComponent<StreetLampController>();
                controller.EnsureNightGlow();
                controller.UpdateLampLighting();
                if (controller.nightGlow != null && !nightLights.Contains(controller.nightGlow))
                    nightLights.Add(controller.nightGlow);
            }
        }

        public void DiscoverStalls()
        {
            // Los puestos activos (con NPC) y las fachadas históricas Tienda_* comparten
            // shopID. Al cerrar la fachada también debe ocultarse el puesto que tiene
            // delante, para que no queden dos representaciones de la misma tienda.
            var activeVendorsByShop = new Dictionary<string, VendorBuilding>(System.StringComparer.OrdinalIgnoreCase);
            foreach (VendorBuilding building in FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include))
            {
                if (building == null || building.associatedNPC == null) continue;
                if (string.IsNullOrEmpty(building.shopID)) continue;
                // Preferir el puesto visible si otro duplicado quedó oculto.
                if (!activeVendorsByShop.TryGetValue(building.shopID, out VendorBuilding current) ||
                    (!current.gameObject.activeInHierarchy && building.gameObject.activeInHierarchy))
                {
                    activeVendorsByShop[building.shopID] = building;
                }
            }

            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (SpriteRenderer sr in renderers)
            {
                if (sr == null || sr.sprite == null) continue;
                string spName = sr.sprite.name.ToLowerInvariant();
                if (!spName.StartsWith("stall_") && !spName.StartsWith("store_") && !spName.Contains("carrito_feria")) continue;

                StallVisualStateController controller = sr.GetComponent<StallVisualStateController>();
                if (controller == null) controller = sr.gameObject.AddComponent<StallVisualStateController>();

                // No reemplazar el sprite abierto si el segundo descubrimiento ocurre
                // cuando el puesto ya está cerrado; de lo contrario nunca podría reabrir.
                if (controller.spriteOpen == null)
                {
                    string openName = spName.Replace("_closed_lit", "").Replace("_closed", "").Replace("_dawn", "").Replace("_sunset", "").Replace("_night", "");
                    controller.spriteOpen = Resources.Load<Sprite>($"Exterior/Storefronts/{openName}")
                                          ?? Resources.Load<Sprite>($"Exterior/{openName}")
                                          ?? Resources.Load<Sprite>($"Decorations/{openName}")
                                          ?? sr.sprite;
                }

                string baseName = (controller.spriteOpen != null ? controller.spriteOpen.name : spName).ToLowerInvariant();
                baseName = baseName.Replace("_closed_lit", "").Replace("_closed", "").Replace("_dawn", "").Replace("_sunset", "").Replace("_night", "");
                string closedName = baseName + "_closed";
                string closedLitName = baseName + "_closed_lit";
                string dawnName = baseName + "_dawn";
                string sunsetName = baseName + "_sunset";
                string nightName = baseName + "_night";

                controller.spriteDawn = Resources.Load<Sprite>($"Exterior/Storefronts/{dawnName}")
                                     ?? Resources.Load<Sprite>($"Exterior/{dawnName}")
                                     ?? Resources.Load<Sprite>($"Decorations/{dawnName}");

                controller.spriteSunset = Resources.Load<Sprite>($"Exterior/Storefronts/{sunsetName}")
                                       ?? Resources.Load<Sprite>($"Exterior/{sunsetName}")
                                       ?? Resources.Load<Sprite>($"Decorations/{sunsetName}");

                controller.spriteNight = Resources.Load<Sprite>($"Exterior/Storefronts/{nightName}")
                                      ?? Resources.Load<Sprite>($"Exterior/{nightName}")
                                      ?? Resources.Load<Sprite>($"Decorations/{nightName}");

                controller.spriteClosed = Resources.Load<Sprite>($"Exterior/Storefronts/{closedName}")
                                       ?? Resources.Load<Sprite>($"Exterior/{closedName}")
                                       ?? Resources.Load<Sprite>($"Decorations/{closedName}");
                controller.spriteClosedLit = Resources.Load<Sprite>($"Exterior/Storefronts/{closedLitName}")
                                          ?? controller.spriteNight
                                          ?? controller.spriteClosed;

                NPCController childNPC = sr.GetComponentInChildren<NPCController>();
                GameObject vendor = childNPC != null ? childNPC.gameObject : null;
                if (vendor == null)
                {
                    // Sólo buscar el NPC en el VendorBuilding que contiene este sprite.
                    // Buscar en todo el padre podía enlazar el NPC de otro puesto.
                    VendorBuilding owner = sr.GetComponentInParent<VendorBuilding>();
                    if (owner != null && owner.associatedNPC != null)
                    {
                        vendor = owner.associatedNPC.gameObject;
                    }
                }

                if (vendor == null)
                {
                    VendorBuilding facade = sr.GetComponent<VendorBuilding>();
                    if (facade == null) facade = sr.GetComponentInParent<VendorBuilding>();
                    if (facade != null && !string.IsNullOrEmpty(facade.shopID) &&
                        activeVendorsByShop.TryGetValue(facade.shopID, out VendorBuilding activeVendor) &&
                        activeVendor != null && activeVendor != facade)
                    {
                        // Ocultar el puesto completo (NPC, cartel y collider) al cerrar.
                        vendor = activeVendor.gameObject;
                    }
                }

                if (vendor != null) controller.vendorNPC = vendor;

                controller.UpdateStallState();
                // UpdateStallState puede salir por el guardia de la misma hora; forzar
                // la aplicación del estado actual después de asignar sprites y vendedor.
                controller.SetVisualState(controller.CurrentState);
            }
        }

        public void DiscoverFacades()
        {
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (SpriteRenderer sr in renderers)
            {
                if (sr == null || sr.sprite == null) continue;
                string spName = sr.sprite.name.ToLowerInvariant();
                string objName = sr.gameObject.name.ToLowerInvariant();
                if (!spName.StartsWith("facade_") && !spName.StartsWith("decor_torre_bauer") && !spName.StartsWith("window_") &&
                    !objName.Contains("facade") && !objName.Contains("casona") && !objName.Contains("torrebauer") && !objName.Contains("window")) continue;

                WindowLightController controller = sr.GetComponent<WindowLightController>();
                if (controller == null) controller = sr.gameObject.AddComponent<WindowLightController>();

                controller.dayFacade = sr.sprite;
                string baseName = spName.Replace("_night_lit", "").Replace("_night_unlit", "").Replace("_sunset", "").Replace("_dawn", "");

                controller.dawnFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_dawn")
                                     ?? Resources.Load<Sprite>($"Exterior/{baseName}_dawn")
                                     ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_dawn")
                                     ?? Resources.Load<Sprite>($"Construction/{baseName}_dawn")
                                     ?? Resources.Load<Sprite>($"Decorations/{baseName}_dawn");
                controller.sunsetFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_sunset")
                                       ?? Resources.Load<Sprite>($"Exterior/{baseName}_sunset")
                                       ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_sunset")
                                       ?? Resources.Load<Sprite>($"Construction/{baseName}_sunset")
                                       ?? Resources.Load<Sprite>($"Decorations/{baseName}_sunset");
                controller.nightLitFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_lit")
                                         ?? Resources.Load<Sprite>($"Exterior/{baseName}_night_lit")
                                         ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_lit")
                                         ?? Resources.Load<Sprite>($"Construction/{baseName}_night_lit")
                                         ?? Resources.Load<Sprite>($"Decorations/{baseName}_night_lit");
                controller.nightUnlitFacade = Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_unlit")
                                           ?? Resources.Load<Sprite>($"Exterior/{baseName}_night_unlit")
                                           ?? Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_unlit")
                                           ?? Resources.Load<Sprite>($"Construction/{baseName}_night_unlit")
                                           ?? controller.dayFacade;

                controller.UpdateFacadeState();
            }
        }

        public void DiscoverWallsAndDoors()
        {
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (SpriteRenderer sr in renderers)
            {
                if (sr == null || sr.sprite == null) continue;
                string spName = sr.sprite.name.ToLowerInvariant();
                string objName = sr.gameObject.name.ToLowerInvariant();
                if (!spName.StartsWith("wall_") && !spName.StartsWith("door_") && !spName.StartsWith("border_restaurant_wall") &&
                    !objName.Contains("wall") && !objName.Contains("door") && !objName.Contains("puerta") && !objName.Contains("muro"))
                    continue;

                // Evitar ventanas, puestos o fachadas completas que poseen sus propios controladores específicos
                if (spName.StartsWith("window_") || objName.Contains("window") || spName.StartsWith("stall_") || spName.StartsWith("store_") || spName.StartsWith("facade_"))
                    continue;

                NightVariantController controller = sr.GetComponent<NightVariantController>();
                if (controller == null) controller = sr.gameObject.AddComponent<NightVariantController>();
                controller.UpdateVisuals();
            }
        }

        public void DiscoverRestaurantNightProps()
        {
            // Velas en mesas de comedor
            var tables = FindObjectsByType<VillaDelChef.Restaurant.Table>(FindObjectsInactive.Include);
            foreach (var table in tables)
            {
                if (table == null) continue;
                Transform candleTransform = table.transform.Find("Table_Candle");
                if (candleTransform == null)
                {
                    GameObject candleGO = new GameObject("Table_Candle");
                    candleGO.transform.SetParent(table.transform, false);
                    candleGO.transform.localPosition = new Vector3(0f, 0.45f, 0f);

                    SpriteRenderer candleSR = candleGO.AddComponent<SpriteRenderer>();
                    SpriteRenderer tableSR = table.GetComponent<SpriteRenderer>();
                    candleSR.sortingOrder = (tableSR != null ? tableSR.sortingOrder : 4) + 2;

                    TimedLightProp prop = candleGO.AddComponent<TimedLightProp>();
                    prop.litSprite = Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit")
                                  ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit");
                    prop.unlitSprite = Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_unlit")
                                    ?? Resources.Load<Sprite>("Decorations/prop_candle_table_unlit");

                    // Secuencia de 4 frames de animación de fuego en pixel art para las velas
                    prop.litAnimationFrames = new Sprite[]
                    {
                        Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_0")
                            ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_0") ?? prop.litSprite,
                        Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_1")
                            ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_1"),
                        Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_2")
                            ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_2"),
                        Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_3")
                            ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_3")
                    };
                    prop.animationFps = 6.5f;

                    // Calibración óptica (solicitud del usuario: bajar un poco el brillo de las velas)
                    // Reducción de alpha 0.40f -> 0.26f y haloScale 0.70f -> 0.62f para atmósfera cozy e íntima
                    prop.lightColor = new Color(1f, 0.86f, 0.52f, 0.26f);
                    prop.haloScale = 0.62f;
                    prop.turnOnHour = 19.5f;
                    prop.turnOffHour = 6.5f;
                    prop.UpdateLightState();
                }
                else
                {
                    TimedLightProp existingProp = candleTransform.GetComponent<TimedLightProp>();
                    if (existingProp != null)
                    {
                        if (existingProp.litAnimationFrames == null || existingProp.litAnimationFrames.Length == 0)
                        {
                            existingProp.litAnimationFrames = new Sprite[]
                            {
                                Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_0")
                                    ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_0") ?? existingProp.litSprite,
                                Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_1")
                                    ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_1"),
                                Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_2")
                                    ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_2"),
                                Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_3")
                                    ?? Resources.Load<Sprite>("Decorations/prop_candle_table_lit_3")
                            };
                            existingProp.animationFps = 6.5f;
                        }
                        if (existingProp.lightColor.a > 0.30f)
                        {
                            existingProp.lightColor = new Color(1f, 0.86f, 0.52f, 0.26f);
                            existingProp.haloScale = 0.62f;
                            existingProp.EnsureHalo();
                        }
                    }
                }
            }

            // DIRECTIVA EXPRESA DE ARTE: Los objetos dentro de la cocina NUNCA deben ser opacados
            // por luces o halos frontales (en cocción ni de noche).
            // Limpiar cualquier Station_NightEmber residual para que los muebles de cocina queden
            // 100% nítidos, legibles y sin manchas opacas que dañen la interfaz de la vista.
            var stations = FindObjectsByType<VillaDelChef.Cooking.CookingStation>(FindObjectsInactive.Include);
            foreach (var station in stations)
            {
                if (station == null) continue;
                Transform emberTransform = station.transform.Find("Station_NightEmber");
                if (emberTransform != null)
                {
                    if (Application.isPlaying) Destroy(emberTransform.gameObject);
                    else DestroyImmediate(emberTransform.gameObject);
                }
            }
        }

        public void EnsureRestaurantAmbientLighting()
        {
            // Luz cálida decorativa en la entrada del restaurante
            GameObject entrance = GameObject.Find("Entrance_DoubleDoors") ?? GameObject.Find("Entrance_Archway");
            if (entrance != null && entrance.transform.Find("Entrance_WarmLight") == null)
            {
                GameObject lightGO = new GameObject("Entrance_WarmLight");
                lightGO.transform.SetParent(entrance.transform, false);
                lightGO.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                SpriteRenderer sr = lightGO.AddComponent<SpriteRenderer>();
                sr.sprite = Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial")
                         ?? Resources.Load<Sprite>("Decorations/light_halo_warm");
                sr.color = new Color(1f, 0.88f, 0.55f, 0.40f);
                sr.sortingOrder = -35;
                lightGO.transform.localScale = Vector3.one * 2.2f;
                ApplyUnlit(sr);
                if (!nightLights.Contains(lightGO)) nightLights.Add(lightGO);
            }
        }

        public static DayNightVisualState GetVisualState(float hour)
        {
            switch (DayPhaseSchedule.GetPhase(hour))
            {
                case DayPhase.Dawn: return DayNightVisualState.Dawn;
                case DayPhase.Sunset: return DayNightVisualState.Sunset;
                case DayPhase.Night: return DayNightVisualState.Night;
                case DayPhase.DeepNight: return DayNightVisualState.Midnight;
                default: return DayNightVisualState.Day;
            }
        }

        public static bool IsDecorativeLightActive(float hour)
        {
            return DayPhaseSchedule.AreLightsOn(hour);
        }

        public void UpdateDayNightVisuals(bool force, float hourOverride = -1f)
        {
            float hour = 9f;
            if (hourOverride >= 0f)
                hour = hourOverride;
            else if (WorldClockManager.Instance != null)
                hour = WorldClockManager.Instance.CurrentHour + WorldClockManager.Instance.CurrentMinute / 60f;

            if (!force && Mathf.Abs(hour - cachedTime) < 0.01f) return;
            cachedTime = hour;

            EvaluatePalette(hour, out Color sky, out Color backgroundTint);
            if (targetCamera != null) targetCamera.backgroundColor = sky;
            ApplyBackgroundTint(backgroundTint);
            EnsureAmbientOverlay();

            bool glowActive = IsDecorativeLightActive(hour);
            foreach (StreetLampController lamp in StreetLampController.ActiveLamps)
            {
                if (lamp != null) lamp.SetNightGlow(glowActive);
            }

            DayNightVisualState currentState = GetVisualState(hour);
            OnVisualStateChanged?.Invoke(currentState, hour);

            TriggerAmbientAudioEvents(hour, force);
            if (AmbientParticleManager.Instance != null) AmbientParticleManager.Instance.UpdateParticleState();
        }

        public void EvaluatePalette(float hour, out Color sky, out Color backgroundTint)
        {
            hour = Mathf.Repeat(hour, 24f);
            switch (DayPhaseSchedule.GetPhase(hour))
            {
                case DayPhase.Dawn:
                    if (hour < 7.5f)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.DawnStart, 7.5f, hour));
                        sky = Color.Lerp(midnightSkyColor, dawnSkyColor, t);
                        backgroundTint = Color.Lerp(midnightBackgroundTint, dawnBackgroundTint, t);
                    }
                    else
                    {
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7.5f, DayPhaseSchedule.DayStart, hour));
                        sky = Color.Lerp(dawnSkyColor, daySkyColor, t);
                        backgroundTint = Color.Lerp(dawnBackgroundTint, dayBackgroundTint, t);
                    }
                    break;
                case DayPhase.Day:
                    sky = daySkyColor;
                    backgroundTint = dayBackgroundTint;
                    break;
                case DayPhase.Sunset:
                    {
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.SunsetStart, DayPhaseSchedule.NightStart, hour));
                        sky = Color.Lerp(daySkyColor, sunsetSkyColor, t);
                        backgroundTint = Color.Lerp(dayBackgroundTint, sunsetBackgroundTint, t);
                    }
                    break;
                case DayPhase.Night:
                    {
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.NightStart, DayPhaseSchedule.DeepNightStart, hour));
                        sky = Color.Lerp(sunsetSkyColor, nightSkyColor, t);
                        backgroundTint = Color.Lerp(sunsetBackgroundTint, nightBackgroundTint, t);
                    }
                    break;
                default:
                    if (hour >= DayPhaseSchedule.DeepNightStart)
                    {
                        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.DeepNightStart, 24f, hour));
                        sky = Color.Lerp(nightSkyColor, midnightSkyColor, t);
                        backgroundTint = Color.Lerp(nightBackgroundTint, midnightBackgroundTint, t);
                    }
                    else
                    {
                        sky = midnightSkyColor;
                        backgroundTint = midnightBackgroundTint;
                    }
                    break;
            }
        }

        private void ApplyBackgroundTint(Color tint)
        {
            foreach (SpriteRenderer renderer in backgroundRenderers)
            {
                if (renderer == null) continue;
                if (!backgroundBaseColors.TryGetValue(renderer, out Color baseColor)) baseColor = Color.white;
                renderer.color = new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a);
            }
        }

        public void ApplyGameplayVisibilityPolicy()
        {
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (SpriteRenderer renderer in renderers)
                if (IsProtectedGameplayRenderer(renderer)) ApplyUnlit(renderer);
        }

        public static bool IsProtectedGameplayRenderer(SpriteRenderer renderer)
        {
            if (renderer == null) return false;
            if (IsBackgroundRenderer(renderer)) return false;

            string objectName = renderer.gameObject.name.ToLowerInvariant();
            if (objectName.Contains("glow") || objectName.Contains("halo") ||
                objectName.Contains("fire") || objectName.Contains("flame") ||
                objectName.Contains("particle") || objectName.Contains("light") ||
                objectName.Contains("puddle") || objectName.Contains("lamp")) return false;

            return true;
        }

        private static void ApplyUnlitToHierarchy(GameObject root)
        {
            if (root == null) return;
            foreach (SpriteRenderer renderer in root.GetComponentsInChildren<SpriteRenderer>(true)) ApplyUnlit(renderer);
        }

        private static void ApplyUnlit(SpriteRenderer renderer)
        {
            if (renderer == null) return;
            if (gameplayUnlitMaterial == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
                if (shader == null) return;
                gameplayUnlitMaterial = new Material(shader)
                {
                    name = "VillaDelChef_GameplaySpriteUnlit_Runtime",
                    hideFlags = HideFlags.HideAndDontSave
                };
            }
            renderer.sharedMaterial = gameplayUnlitMaterial;
        }

        private float lastAudioEventHour = -1f;

        private void TriggerAmbientAudioEvents(float hour, bool force)
        {
            if (!force && Mathf.Abs(hour - lastAudioEventHour) < 0.5f) return;
            if (Mathf.Abs(hour - 6f) < 0.25f) { AudioManager.Instance?.PlayAmbientEvent("DawnChorus"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 8f) < 0.25f) { AudioManager.Instance?.PlayAmbientEvent("DayStart"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 12f) < 0.25f) { AudioManager.Instance?.PlayAmbientEvent("NoonBells"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 18f) < 0.25f) { AudioManager.Instance?.PlayAmbientEvent("SunsetCall"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 20.5f) < 0.25f) { AudioManager.Instance?.PlayAmbientEvent("NightFall"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 23.5f) < 0.25f) { AudioManager.Instance?.PlayAmbientEvent("NightDeep"); lastAudioEventHour = hour; }
        }
    }
}
