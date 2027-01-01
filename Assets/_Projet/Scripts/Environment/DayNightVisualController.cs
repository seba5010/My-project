using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;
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
        public Color nightBackgroundTint = new Color(0.52f, 0.60f, 0.88f, 1f);
        public Color midnightBackgroundTint = new Color(0.44f, 0.52f, 0.82f, 1f);
        public Color dawnBackgroundTint = new Color(0.90f, 0.82f, 0.96f, 1f);

        [Header("Faroles y luces nocturnas")]
        public List<GameObject> nightLights = new List<GameObject>();

        private readonly Dictionary<SpriteRenderer, Color> backgroundBaseColors = new Dictionary<SpriteRenderer, Color>();
        private readonly List<Tilemap> tintableTilemaps = new List<Tilemap>();
        private readonly Dictionary<Tilemap, Color> tilemapBaseColors = new Dictionary<Tilemap, Color>();
        private readonly List<SpriteRenderer> tintableStaticRenderers = new List<SpriteRenderer>();
        private readonly Dictionary<SpriteRenderer, Color> staticRendererBaseColors = new Dictionary<SpriteRenderer, Color>();
        private readonly List<SectionTilemapVariantGroup> sectionTilemapVariantGroups = new List<SectionTilemapVariantGroup>();

        private sealed class SectionTilemapVariantGroup
        {
            public GameObject Day;
            public GameObject Dawn;
            public GameObject Sunset;
            public GameObject NightLit;
            public GameObject NightUnlit;
        }
        private float cachedTime = -1f;
        private bool hasCompletedInitialDiscovery;
        private bool visibilityDirty = false;
        private bool ambientOverlayLookupDone;
        // Hallazgo 8: el fallback de Update solo se evalúa cada 0.5 s y recalcula
        // los visuales únicamente cuando cambió la franja horaria.
        private DayNightVisualState lastAppliedState;
        private bool hasAppliedState;
        private float fallbackVisualsElapsed;
        private const float FallbackVisualsInterval = 0.5f;
        private static Material gameplayUnlitMaterial;
        public Material unlitSpriteMaterial => SharedUnlitSpriteMaterial;
        internal static Material SharedUnlitSpriteMaterial
        {
            get
            {
                if (gameplayUnlitMaterial == null)
                {
                    Shader shader = (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") is var shaderRef && shaderRef != null ? shaderRef : Shader.Find("Sprites/Default"));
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
            DiscoverTintableTilemaps();
            DiscoverSectionTilemapVariants();
            DiscoverStreetLamps();
            DiscoverStalls();
            DiscoverFacades();
            DiscoverWallsAndDoors();
            DiscoverTintableStaticRenderers();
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
            RefreshLoadedObjects();
        }

        /// <summary>
        /// Re-descubre faroles, fachadas, puestos y fondos al cargar o descargar secciones aditivas.
        /// </summary>
        public void RefreshLoadedObjects()
        {
            DiscoverBackgroundRenderers();
            DiscoverTintableTilemaps();
            DiscoverSectionTilemapVariants();
            DiscoverStreetLamps();
            DiscoverStalls();
            DiscoverFacades();
            DiscoverWallsAndDoors();
            DiscoverTintableStaticRenderers();
            DiscoverRestaurantNightProps();
            EnsureRestaurantAmbientLighting();
            ApplyGameplayVisibilityPolicy();
            hasCompletedInitialDiscovery = true;
            visibilityDirty = false;
            UpdateDayNightVisuals(true);
        }

        private void Update()
        {
            // Hallazgo 8: reevaluar la franja como máximo cada 0.5 s y recalcular
            // los visuales solo si la franja horaria cambió. El detalle fino dentro
            // de una franja (interpolación de cielo/tinte) lo sigue aportando
            // HandleClockTick en cada tic del reloj.
            fallbackVisualsElapsed += Time.unscaledDeltaTime;
            if (fallbackVisualsElapsed >= FallbackVisualsInterval)
            {
                fallbackVisualsElapsed = 0f;
                float hour = GetCurrentHour();
                if (!hasAppliedState || GetVisualState(hour) != lastAppliedState)
                {
                    UpdateDayNightVisuals(false, hour);
                }
            }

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

        private static float GetCurrentHour()
        {
            if (WorldClockManager.Instance != null)
                return WorldClockManager.Instance.CurrentHour + WorldClockManager.Instance.CurrentMinute / 60f;
            return 9f;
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
            if (ambientOverlayImage == null && !ambientOverlayLookupDone)
            {
                ambientOverlayLookupDone = true;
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
                string sceneName = renderer.gameObject.scene.name;
                if (sceneName == "02_Restaurant" || sceneName == "04_ShopInterior") continue;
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
                    controller.spriteOpen = (Resources.Load<Sprite>($"Exterior/Storefronts/{openName}") is var spriteRef && spriteRef != null ? spriteRef
                                          : (Resources.Load<Sprite>($"Exterior/{openName}") is var spriteRef7 && spriteRef7 != null ? spriteRef7
                                          : (Resources.Load<Sprite>($"Decorations/{openName}") is var spriteRef13 && spriteRef13 != null ? spriteRef13
                                          : sr.sprite)));
                }

                string baseName = (controller.spriteOpen != null ? controller.spriteOpen.name : spName).ToLowerInvariant();
                baseName = baseName.Replace("_closed_lit", "").Replace("_closed", "").Replace("_dawn", "").Replace("_sunset", "").Replace("_night", "");
                string closedName = baseName + "_closed";
                string closedLitName = baseName + "_closed_lit";
                string dawnName = baseName + "_dawn";
                string sunsetName = baseName + "_sunset";
                string nightName = baseName + "_night";

                if (controller.spriteDawn == null)
                {
                    controller.spriteDawn = (Resources.Load<Sprite>($"Exterior/Storefronts/{dawnName}") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                         : (Resources.Load<Sprite>($"Exterior/{dawnName}") is var spriteRef8 && spriteRef8 != null ? spriteRef8
                                         : Resources.Load<Sprite>($"Decorations/{dawnName}")));
                }

                if (controller.spriteSunset == null)
                {
                    controller.spriteSunset = (Resources.Load<Sprite>($"Exterior/Storefronts/{sunsetName}") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                                           : (Resources.Load<Sprite>($"Exterior/{sunsetName}") is var spriteRef9 && spriteRef9 != null ? spriteRef9
                                           : Resources.Load<Sprite>($"Decorations/{sunsetName}")));
                }

                if (controller.spriteNight == null)
                {
                    controller.spriteNight = (Resources.Load<Sprite>($"Exterior/Storefronts/{nightName}") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                                          : (Resources.Load<Sprite>($"Exterior/{nightName}") is var spriteRef10 && spriteRef10 != null ? spriteRef10
                                          : Resources.Load<Sprite>($"Decorations/{nightName}")));
                }

                if (controller.spriteClosed == null)
                {
                    controller.spriteClosed = (Resources.Load<Sprite>($"Exterior/Storefronts/{closedName}") is var spriteRef5 && spriteRef5 != null ? spriteRef5
                                           : (Resources.Load<Sprite>($"Exterior/{closedName}") is var spriteRef11 && spriteRef11 != null ? spriteRef11
                                           : Resources.Load<Sprite>($"Decorations/{closedName}")));
                }
                if (controller.spriteClosedLit == null)
                {
                    controller.spriteClosedLit = (Resources.Load<Sprite>($"Exterior/Storefronts/{closedLitName}") is var spriteRef6 && spriteRef6 != null ? spriteRef6
                                              : (controller.spriteNight != null ? controller.spriteNight
                                              : controller.spriteClosed));
                }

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
                WindowLightController existingController = sr.GetComponent<WindowLightController>();
                string spName = sr.sprite.name.ToLowerInvariant();
                string objName = sr.gameObject.name.ToLowerInvariant();
                if (existingController == null &&
                    !spName.StartsWith("facade_") && !spName.StartsWith("decor_torre_bauer") && !spName.StartsWith("window_") &&
                    !objName.Contains("facade") && !objName.Contains("casona") && !objName.Contains("torrebauer") && !objName.Contains("window")) continue;

                WindowLightController controller = existingController != null ? existingController : sr.gameObject.AddComponent<WindowLightController>();

                if (controller.dayFacade == null)
                    controller.dayFacade = sr.sprite;
                string baseName = (controller.dayFacade != null ? controller.dayFacade.name : spName).ToLowerInvariant()
                    .Replace("_night_lit", "").Replace("_night_unlit", "").Replace("_sunset", "").Replace("_dawn", "");

                if (controller.dawnFacade == null)
                {
                    controller.dawnFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_dawn") is var spriteRef && spriteRef != null ? spriteRef
                                         : (Resources.Load<Sprite>($"Exterior/{baseName}_dawn") is var spriteRef5 && spriteRef5 != null ? spriteRef5
                                         : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_dawn") is var spriteRef9 && spriteRef9 != null ? spriteRef9
                                         : (Resources.Load<Sprite>($"Construction/{baseName}_dawn") is var spriteRef13 && spriteRef13 != null ? spriteRef13
                                         : Resources.Load<Sprite>($"Decorations/{baseName}_dawn")))));
                }
                if (controller.sunsetFacade == null)
                {
                    controller.sunsetFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_sunset") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                           : (Resources.Load<Sprite>($"Exterior/{baseName}_sunset") is var spriteRef6 && spriteRef6 != null ? spriteRef6
                                           : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_sunset") is var spriteRef10 && spriteRef10 != null ? spriteRef10
                                           : (Resources.Load<Sprite>($"Construction/{baseName}_sunset") is var spriteRef14 && spriteRef14 != null ? spriteRef14
                                           : Resources.Load<Sprite>($"Decorations/{baseName}_sunset")))));
                }
                if (controller.nightLitFacade == null)
                {
                    controller.nightLitFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_lit") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                                             : (Resources.Load<Sprite>($"Exterior/{baseName}_night_lit") is var spriteRef7 && spriteRef7 != null ? spriteRef7
                                             : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_lit") is var spriteRef11 && spriteRef11 != null ? spriteRef11
                                             : (Resources.Load<Sprite>($"Construction/{baseName}_night_lit") is var spriteRef15 && spriteRef15 != null ? spriteRef15
                                             : Resources.Load<Sprite>($"Decorations/{baseName}_night_lit")))));
                }
                if (controller.nightUnlitFacade == null)
                {
                    controller.nightUnlitFacade = (Resources.Load<Sprite>($"Exterior/Facades/{baseName}_night_unlit") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                                               : (Resources.Load<Sprite>($"Exterior/{baseName}_night_unlit") is var spriteRef8 && spriteRef8 != null ? spriteRef8
                                               : (Resources.Load<Sprite>($"Construction/Windows/{baseName}_night_unlit") is var spriteRef12 && spriteRef12 != null ? spriteRef12
                                               : (Resources.Load<Sprite>($"Construction/{baseName}_night_unlit") is var spriteRef16 && spriteRef16 != null ? spriteRef16
                                               : controller.nightLitFacade != null ? controller.nightLitFacade : controller.dayFacade))));
                }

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

                // Evitar sobrescribir sprite abierto/cerrado de puertas animadas con DoorController
                if (sr.GetComponent<VillaDelChef.Restaurant.DoorController>() != null)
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
                    prop.litSprite = (Resources.Load<Sprite>("Decorations/prop_candle_table_lit") is var spriteRef && spriteRef != null ? spriteRef
                                  : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit"));
                    prop.unlitSprite = (Resources.Load<Sprite>("Decorations/prop_candle_table_unlit") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                    : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_unlit"));

                    // Secuencia de 4 frames de animación de fuego en pixel art para las velas
                    prop.litAnimationFrames = new Sprite[]
                    {
                        (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_0") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                            : (Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_0") is var spriteRef11 && spriteRef11 != null ? spriteRef11 : prop.litSprite)),
                        (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_1") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                            : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_1")),
                        (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_2") is var spriteRef5 && spriteRef5 != null ? spriteRef5
                            : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_2")),
                        (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_3") is var spriteRef6 && spriteRef6 != null ? spriteRef6
                            : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_3"))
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
                                (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_0") is var spriteRef7 && spriteRef7 != null ? spriteRef7
                                    : (Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_0") is var spriteRef12 && spriteRef12 != null ? spriteRef12 : existingProp.litSprite)),
                                (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_1") is var spriteRef8 && spriteRef8 != null ? spriteRef8
                                    : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_1")),
                                (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_2") is var spriteRef9 && spriteRef9 != null ? spriteRef9
                                    : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_2")),
                                (Resources.Load<Sprite>("Decorations/prop_candle_table_lit_3") is var spriteRef10 && spriteRef10 != null ? spriteRef10
                                    : Resources.Load<Sprite>("Furniture/Decorations/prop_candle_table_lit_3"))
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

            // DIRECTIVA EXPRESA DE ARTE (R10): Los objetos dentro de la cocina NUNCA deben ser opacados
            // por luces o halos frontales (en cocción ni de noche).
            // Limpiar cualquier Station_NightEmber o LightHalo residual en estaciones, electrodomésticos y mesones
            // para que los muebles de cocina queden 100% nítidos, legibles y sin manchas opacas.
            foreach (var station in FindObjectsByType<VillaDelChef.Cooking.CookingStation>(FindObjectsInactive.Include))
                CleanupKitchenStationResidualHalos(station);
            foreach (var appliance in FindObjectsByType<VillaDelChef.Cooking.ApplianceWorkstation>(FindObjectsInactive.Include))
                CleanupKitchenStationResidualHalos(appliance);
            foreach (var crafting in FindObjectsByType<VillaDelChef.Crafting.CraftingStation>(FindObjectsInactive.Include))
                CleanupKitchenStationResidualHalos(crafting);
            foreach (var workSurface in FindObjectsByType<KitchenWorkSurface>(FindObjectsInactive.Include))
                CleanupKitchenStationResidualHalos(workSurface);
        }

        private static void CleanupKitchenStationResidualHalos(Component station)
        {
            if (station == null) return;
            CleanupResidualChild(station.transform, "Station_NightEmber");
            CleanupResidualChild(station.transform, "LightHalo");
        }

        private static void CleanupResidualChild(Transform parent, string childName)
        {
            Transform child = parent.Find(childName);
            if (child == null) return;
            if (Application.isPlaying) Destroy(child.gameObject);
            else DestroyImmediate(child.gameObject);
        }

        public void EnsureRestaurantAmbientLighting()
        {
            // Luz cálida decorativa en la entrada del restaurante
            GameObject entrance = (GameObject.Find("Entrance_DoubleDoors") is var gameObjectRef && gameObjectRef != null ? gameObjectRef : GameObject.Find("Entrance_Archway"));
            if (entrance != null)
            {
                Transform existing = entrance.transform.Find("Entrance_WarmLight");
                GameObject lightGO;
                if (existing == null)
                {
                    lightGO = new GameObject("Entrance_WarmLight");
                    lightGO.transform.SetParent(entrance.transform, false);
                    lightGO.transform.localPosition = new Vector3(0f, 0.5f, 0f);
                    SpriteRenderer sr = lightGO.AddComponent<SpriteRenderer>();
                    sr.sprite = (Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial") is var spriteRef && spriteRef != null ? spriteRef
                             : Resources.Load<Sprite>("Decorations/light_halo_warm"));
                    sr.color = new Color(1f, 0.88f, 0.55f, 0.40f);
                    sr.sortingOrder = -35;
                    lightGO.transform.localScale = Vector3.one * 2.2f;
                    ApplyUnlit(sr);
                }
                else
                {
                    lightGO = existing.gameObject;
                }
                if (!nightLights.Contains(lightGO)) nightLights.Add(lightGO);
                bool glowActive = IsDecorativeLightActive(GetCurrentHour());
                if (lightGO.activeSelf != glowActive) lightGO.SetActive(glowActive);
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

        /// <summary>
        /// R37: el restaurante es un interior y fuera de sus muros todo es negro; el cielo solo se pinta al aire libre.
        /// </summary>
        public static void PaintSky(Camera camera, Color sky)
        {
            if (camera == null) return;
            camera.backgroundColor = camera.gameObject.scene.name == "02_Restaurant" ? Color.black : sky;
        }

        public void UpdateDayNightVisuals(bool force, float hourOverride = -1f)
        {
            float hour = hourOverride >= 0f ? hourOverride : GetCurrentHour();

            if (!force && Mathf.Abs(hour - cachedTime) < 0.01f) return;
            cachedTime = hour;

            EvaluatePalette(hour, out Color sky, out Color backgroundTint);
            PaintSky(targetCamera, sky);
            ApplyBackgroundTint(backgroundTint);
            ApplyTilemapTint(backgroundTint);
            ApplyStaticSpriteTint(backgroundTint);
            ApplySectionTilemapVariants(DayPhaseSchedule.GetPhase(hour));
            EnsureAmbientOverlay();

            bool glowActive = IsDecorativeLightActive(hour);
            foreach (StreetLampController lamp in StreetLampController.ActiveLamps)
            {
                if (lamp != null) lamp.SetNightGlow(glowActive);
            }
            for (int i = nightLights.Count - 1; i >= 0; i--)
            {
                GameObject lightGO = nightLights[i];
                if (lightGO == null)
                {
                    nightLights.RemoveAt(i);
                    continue;
                }
                if (lightGO.activeSelf != glowActive) lightGO.SetActive(glowActive);
            }

            DayNightVisualState currentState = GetVisualState(hour);
            lastAppliedState = currentState;
            hasAppliedState = true;
            NotifyVisualStateChanged(currentState, hour);

            TriggerAmbientAudioEvents(hour, force);
            if (AmbientParticleManager.Instance != null) AmbientParticleManager.Instance.UpdateParticleState();
        }

        /// <summary>
        /// R34: recorrer la lista de invocación para omitir suscriptores destruidos
        /// (p. ej. un NightVariantController destruido al cambiar de escena) y aislar
        /// excepciones por suscriptor, de modo que una referencia muerta no interrumpa
        /// la notificación del resto.
        /// </summary>
        private static void NotifyVisualStateChanged(DayNightVisualState state, float hour)
        {
            System.Action<DayNightVisualState, float> evt = OnVisualStateChanged;
            if (evt == null) return;
            System.Delegate[] listeners = evt.GetInvocationList();
            for (int i = 0; i < listeners.Length; i++)
            {
                if (!(listeners[i] is System.Action<DayNightVisualState, float> listener)) continue;
                try
                {
                    if (listener.Target is UnityEngine.Object unityTarget && unityTarget == null) continue;
                    listener(state, hour);
                }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[DayNightVisualController] Excepcion aislada en suscriptor de OnVisualStateChanged: {ex.Message}");
                }
            }
        }

        public void EvaluatePalette(float hour, out Color sky, out Color backgroundTint)
        {
            hour = Mathf.Repeat(hour, 24f);
            switch (DayPhaseSchedule.GetPhase(hour))
            {
                case DayPhase.Dawn:
                    if (hour < 7.5f)
                    {
                        float tSky = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.DawnStart, 7.5f, hour));
                        sky = Color.Lerp(midnightSkyColor, dawnSkyColor, tSky);
                    }
                    else
                    {
                        float tSky = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7.5f, DayPhaseSchedule.DayStart, hour));
                        sky = Color.Lerp(dawnSkyColor, daySkyColor, tSky);
                    }

                    if (hour < DayPhaseSchedule.DawnStart + 0.5f)
                    {
                        float tTint = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.DawnStart, DayPhaseSchedule.DawnStart + 0.5f, hour));
                        backgroundTint = Color.Lerp(midnightBackgroundTint, dawnBackgroundTint, tTint);
                    }
                    else if (hour < 7.5f)
                    {
                        backgroundTint = dawnBackgroundTint;
                    }
                    else
                    {
                        float tTint = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(7.5f, DayPhaseSchedule.DayStart, hour));
                        backgroundTint = Color.Lerp(dawnBackgroundTint, dayBackgroundTint, tTint);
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
                        float tSky = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.NightStart, DayPhaseSchedule.DeepNightStart, hour));
                        sky = Color.Lerp(sunsetSkyColor, nightSkyColor, tSky);

                        float tTint = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(DayPhaseSchedule.NightStart, DayPhaseSchedule.NightStart + 0.5f, hour));
                        backgroundTint = Color.Lerp(sunsetBackgroundTint, nightBackgroundTint, tTint);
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

        private static readonly string[] VariantSuffixes = { "_dawn", "_sunset", "_night", "_night_lit", "_night_unlit" };

        public void DiscoverTintableTilemaps()
        {
            tintableTilemaps.RemoveAll(tm => tm == null);
            Tilemap[] tilemaps = FindObjectsByType<Tilemap>(FindObjectsInactive.Include);

            var allNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < tilemaps.Length; i++)
            {
                if (tilemaps[i] != null && tilemaps[i].gameObject.scene.name != "02_Restaurant")
                    allNames.Add(tilemaps[i].name);
            }

            for (int i = 0; i < tilemaps.Length; i++)
            {
                Tilemap tm = tilemaps[i];
                if (tm == null || tm.gameObject.scene.name == "02_Restaurant") continue;
                if (HasTimeVariant(tm.name, allNames)) continue;

                if (!tintableTilemaps.Contains(tm)) tintableTilemaps.Add(tm);
                if (!tilemapBaseColors.ContainsKey(tm)) tilemapBaseColors.Add(tm, tm.color);
            }
        }

        private static bool HasTimeVariant(string tilemapName, HashSet<string> allNames)
        {
            if (string.IsNullOrEmpty(tilemapName)) return false;
            for (int i = 0; i < VariantSuffixes.Length; i++)
            {
                string suffix = VariantSuffixes[i];
                if (tilemapName.EndsWith(suffix, System.StringComparison.OrdinalIgnoreCase))
                    return true;
                if (allNames.Contains(tilemapName + suffix))
                    return true;
            }
            return false;
        }

        private void ApplyTilemapTint(Color tint)
        {
            for (int i = 0; i < tintableTilemaps.Count; i++)
            {
                Tilemap tm = tintableTilemaps[i];
                if (tm == null) continue;
                if (!tilemapBaseColors.TryGetValue(tm, out Color baseColor)) baseColor = Color.white;
                tm.color = new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a);
            }
        }

        public void DiscoverSectionTilemapVariants()
        {
            sectionTilemapVariantGroups.Clear();
            Tilemap[] tilemaps = FindObjectsByType<Tilemap>(FindObjectsInactive.Include);
            var byParent = new Dictionary<Transform, Dictionary<string, GameObject>>();

            for (int i = 0; i < tilemaps.Length; i++)
            {
                Tilemap tm = tilemaps[i];
                if (tm == null || tm.gameObject.scene.name == "02_Restaurant") continue;
                string n = tm.name;
                if (!n.StartsWith("Tilemap_Manzanas", System.StringComparison.OrdinalIgnoreCase) &&
                    !n.StartsWith("Tilemap_Patios", System.StringComparison.OrdinalIgnoreCase))
                    continue;

                Transform parent = tm.transform.parent;
                if (parent == null) continue;
                if (!byParent.TryGetValue(parent, out var map))
                {
                    map = new Dictionary<string, GameObject>(System.StringComparer.OrdinalIgnoreCase);
                    byParent[parent] = map;
                }
                map[n] = tm.gameObject;
            }

            foreach (var map in byParent.Values)
            {
                if (map.TryGetValue("Tilemap_Manzanas", out GameObject mDay))
                {
                    map.TryGetValue("Tilemap_Manzanas_dawn", out GameObject mDawn);
                    map.TryGetValue("Tilemap_Manzanas_sunset", out GameObject mSunset);
                    map.TryGetValue("Tilemap_Manzanas_night", out GameObject mNight);
                    sectionTilemapVariantGroups.Add(new SectionTilemapVariantGroup
                    {
                        Day = mDay,
                        Dawn = mDawn,
                        Sunset = mSunset,
                        NightLit = mNight,
                        NightUnlit = mNight
                    });
                }

                if (map.TryGetValue("Tilemap_Patios", out GameObject pDay))
                {
                    map.TryGetValue("Tilemap_Patios_dawn", out GameObject pDawn);
                    map.TryGetValue("Tilemap_Patios_sunset", out GameObject pSunset);
                    map.TryGetValue("Tilemap_Patios_night_lit", out GameObject pNightLit);
                    map.TryGetValue("Tilemap_Patios_night_unlit", out GameObject pNightUnlit);
                    sectionTilemapVariantGroups.Add(new SectionTilemapVariantGroup
                    {
                        Day = pDay,
                        Dawn = pDawn,
                        Sunset = pSunset,
                        NightLit = pNightLit,
                        NightUnlit = pNightUnlit
                    });
                }
            }
        }

        private void ApplySectionTilemapVariants(DayPhase phase)
        {
            for (int i = sectionTilemapVariantGroups.Count - 1; i >= 0; i--)
            {
                SectionTilemapVariantGroup g = sectionTilemapVariantGroups[i];
                if (g == null || g.Day == null)
                {
                    sectionTilemapVariantGroups.RemoveAt(i);
                    continue;
                }

                GameObject active = g.Day;
                switch (phase)
                {
                    case DayPhase.Dawn:
                        if (g.Dawn != null) active = g.Dawn;
                        break;
                    case DayPhase.Sunset:
                        if (g.Sunset != null) active = g.Sunset;
                        break;
                    case DayPhase.Night:
                        if (g.NightLit != null) active = g.NightLit;
                        break;
                    case DayPhase.DeepNight:
                        if (g.NightUnlit != null) active = g.NightUnlit;
                        else if (g.NightLit != null) active = g.NightLit;
                        break;
                }

                SetVariantLayerActive(g.Day, g.Day == active);
                SetVariantLayerActive(g.Dawn, g.Dawn == active);
                SetVariantLayerActive(g.Sunset, g.Sunset == active);
                SetVariantLayerActive(g.NightLit, g.NightLit == active);
                if (g.NightUnlit != g.NightLit)
                    SetVariantLayerActive(g.NightUnlit, g.NightUnlit == active);
            }
        }

        private static void SetVariantLayerActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
                go.SetActive(active);
        }

        public void DiscoverTintableStaticRenderers()
        {
            tintableStaticRenderers.RemoveAll(sr => sr == null);
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (!IsTintableStaticCityRenderer(sr)) continue;
                if (!tintableStaticRenderers.Contains(sr)) tintableStaticRenderers.Add(sr);
                if (!staticRendererBaseColors.ContainsKey(sr)) staticRendererBaseColors.Add(sr, sr.color);
            }
        }

        public static bool IsTintableStaticCityRenderer(SpriteRenderer sr)
        {
            if (sr == null || sr.gameObject == null) return false;
            // Los interiores tienen su propia luz: de noche no se oscurecen.
            string escena = sr.gameObject.scene.name;
            if (escena == "02_Restaurant" || escena == "04_ShopInterior" || escena == "03_Prologue" || escena == "01_MainMenu") return false;
            if (IsBackgroundRenderer(sr)) return false;

            if (sr.GetComponentInParent<Canvas>() != null) return false;
            if (sr.GetComponentInParent<WindowLightController>() != null) return false;
            if (sr.GetComponentInParent<NightVariantController>() != null) return false;
            if (sr.GetComponentInParent<StallVisualStateController>() != null) return false;
            if (sr.GetComponentInParent<StreetLampController>() != null) return false;
            if (sr.GetComponentInParent<TimedLightProp>() != null) return false;
            if (sr.GetComponentInParent<TerminalVehiculoTinteNocturno>() != null) return false;
            if (sr.GetComponentInParent<VehiculoCiudad>() != null) return false;

            // Excluir jugador y personas
            if (sr.GetComponentInParent<VillaDelChef.Characters.PlayerController>() != null) return false;
            if (sr.GetComponentInParent<NPCController>() != null) return false;
            if (sr.GetComponentInParent<PedestrianWalker>() != null) return false;
            if (sr.GetComponentInParent<VillaDelChef.Customers.CustomerController>() != null) return false;
            if (sr.GetComponentInParent<VillaDelChef.Workers.WorkerController>() != null) return false;
            if (sr.GetComponentInParent<VillaDelChef.URBAN.Interiores.InteriorPersonal>() != null) return false;

            Transform cur = sr.transform;
            while (cur != null)
            {
                if (cur.CompareTag("Player")) return false;
                string n = cur.name.ToLowerInvariant();
                if (n.Contains("glow") || n.Contains("halo") || n.Contains("fire") || n.Contains("flame") ||
                    n.Contains("particle") || n.Contains("light") || n.Contains("puddle") || n.Contains("lamp") ||
                    n.Contains("globo") || n.Contains("bubble") || n.Contains("tooltip") || n.Contains("prompt") ||
                    n.Contains("memorial") || n.Contains("torre_bauer") || n.Contains("torrebauer"))
                    return false;
                cur = cur.parent;
            }

            if (sr.sprite != null)
            {
                string spName = sr.sprite.name.ToLowerInvariant();
                if (spName.Contains("monumento_mistral") || spName.Contains("memorial_rostro_mistral") ||
                    spName.Contains("torre_bauer"))
                    return false;
            }

            return true;
        }

        private void ApplyStaticSpriteTint(Color tint)
        {
            for (int i = tintableStaticRenderers.Count - 1; i >= 0; i--)
            {
                SpriteRenderer sr = tintableStaticRenderers[i];
                if (sr == null)
                {
                    tintableStaticRenderers.RemoveAt(i);
                    continue;
                }
                if (!staticRendererBaseColors.TryGetValue(sr, out Color baseColor)) baseColor = Color.white;
                sr.color = new Color(baseColor.r * tint.r, baseColor.g * tint.g, baseColor.b * tint.b, baseColor.a);
            }
        }

        public void ApplyGameplayVisibilityPolicy()
        {
            SpriteRenderer[] renderers = FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Include);
            foreach (SpriteRenderer renderer in renderers)
                if (IsProtectedGameplayRenderer(renderer)) ApplyUnlit(renderer);

            Material unlitMat = SharedUnlitSpriteMaterial;
            if (unlitMat != null)
            {
                TilemapRenderer[] tilemapRenderers = FindObjectsByType<TilemapRenderer>(FindObjectsInactive.Include);
                for (int i = 0; i < tilemapRenderers.Length; i++)
                {
                    TilemapRenderer tr = tilemapRenderers[i];
                    if (tr == null || tr.gameObject.scene.name == "02_Restaurant") continue;
                    tr.sharedMaterial = unlitMat;
                }
            }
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
                Shader shader = (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") is var shaderRef && shaderRef != null ? shaderRef : Shader.Find("Sprites/Default"));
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
            if (Mathf.Abs(hour - 6f) < 0.25f) { if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayAmbientEvent("DawnChorus"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 8f) < 0.25f) { if (AudioManager.Instance is var audioManagerRef2 && audioManagerRef2 != null) audioManagerRef2.PlayAmbientEvent("DayStart"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 12f) < 0.25f) { if (AudioManager.Instance is var audioManagerRef3 && audioManagerRef3 != null) audioManagerRef3.PlayAmbientEvent("NoonBells"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 18f) < 0.25f) { if (AudioManager.Instance is var audioManagerRef4 && audioManagerRef4 != null) audioManagerRef4.PlayAmbientEvent("SunsetCall"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 20.5f) < 0.25f) { if (AudioManager.Instance is var audioManagerRef5 && audioManagerRef5 != null) audioManagerRef5.PlayAmbientEvent("NightFall"); lastAudioEventHour = hour; }
            else if (Mathf.Abs(hour - 23.5f) < 0.25f) { if (AudioManager.Instance is var audioManagerRef6 && audioManagerRef6 != null) audioManagerRef6.PlayAmbientEvent("NightDeep"); lastAudioEventHour = hour; }
        }
    }
}
