using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Customers;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.URBAN.Interiores;
using VillaDelChef.Workers;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Controlador integral de la escena interior de las tiendas fijas de la villa (04_ShopInterior).
    /// Implementa el Estándar Canónico de Edificios Comerciales (Regla R22):
    /// - Pisos temáticos por rubro (terracota, checker de carnicería, parquet, damero marino, roble, etc.).
    /// - Muros visuales con molduras superiores, zócalos, cuadros coloniales y faroles elquinos.
    /// - Mostrador principal de madera equipado con Caja Registradora clásica y Balanza de mostrador.
    /// - Vendedor especializado ubicado detrás del mostrador (Elena, Bruno, Tomás, Lucas, Sofía, Amelia, etc.).
    /// - Recorrido central despejado, exhibidores bajos con productos del catalogo y muestras acordes al rubro del vendedor.
    /// - Puerta y tapete de salida hacia la villa exterior.
    /// </summary>
    public class ShopInteriorController : MonoBehaviour
    {
        private sealed class SuspendedCanvasState
        {
            public Canvas canvas;
            public bool canvasEnabled;
            public readonly List<RaycasterState> raycasters = new List<RaycasterState>();
        }

        private sealed class RaycasterState
        {
            public GraphicRaycaster raycaster;
            public bool enabled;
        }

        private enum StoreMerchandisingType
        {
            Produce,
            Meat,
            Bakery,
            Seafood,
            Furniture,
            Spices,
            KitchenEquipment,
            Decor,
            General
        }

        private static readonly List<SuspendedCanvasState> SuspendedCanvases = new List<SuspendedCanvasState>();

        [Header("Runtime Info")]
        public string shopID;
        public string shopName;
        public string npcID;

        [Header("Baked Authoring")]
        [Tooltip("Si existe una habitación horneada para esta tienda, se usa en lugar de reconstruirla en runtime.")]
        public bool preferBakedRooms = true;

        private GameObject playerObj;
        private Camera mainCamera;
        private NPCController merchantNpc;
        private InteriorLocalDatos interiorDatosActivos;
        private GameObject interiorLocalRoot;
        private string interiorActualId;
        private Text titleBannerText;
        private bool transicionPasoEnCurso;
        private Canvas pasoFadeCanvas;
        private Image pasoFadeImage;

        public static bool TransicionPasoEnCurso { get; private set; }
        public string InteriorActualId => interiorActualId;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetPasoStatics()
        {
            TransicionPasoEnCurso = false;
        }

        public static void RestoreSuspendedCanvases()
        {
            foreach (SuspendedCanvasState state in SuspendedCanvases)
            {
                if (state == null) continue;
                if (state.canvas != null) state.canvas.enabled = state.canvasEnabled;
                foreach (RaycasterState raycasterState in state.raycasters)
                {
                    if (raycasterState != null && raycasterState.raycaster != null)
                        raycasterState.raycaster.enabled = raycasterState.enabled;
                }
            }
            SuspendedCanvases.Clear();
        }

        private static void SuspendOtherCanvases(Canvas shopCanvas)
        {
            Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Include);
            foreach (Canvas canvas in canvases)
            {
                if (canvas == null || canvas == shopCanvas) continue;

                bool alreadySaved = false;
                foreach (SuspendedCanvasState existing in SuspendedCanvases)
                {
                    if (existing != null && existing.canvas == canvas)
                    {
                        alreadySaved = true;
                        break;
                    }
                }
                if (alreadySaved) continue;

                SuspendedCanvasState state = new SuspendedCanvasState
                {
                    canvas = canvas,
                    canvasEnabled = canvas.enabled
                };
                GraphicRaycaster[] raycasters = canvas.GetComponents<GraphicRaycaster>();
                foreach (GraphicRaycaster raycaster in raycasters)
                {
                    if (raycaster == null) continue;
                    state.raycasters.Add(new RaycasterState
                    {
                        raycaster = raycaster,
                        enabled = raycaster.enabled
                    });
                    raycaster.enabled = false;
                }
                canvas.enabled = false;
                SuspendedCanvases.Add(state);
            }
        }

        private void Awake()
        {
            shopID = ShopTransitionManager.CurrentShopID;
            shopName = ShopTransitionManager.CurrentShopName;
            bool usaInteriorConDatos = InteriorLocalCatalogo.Existe(shopID);
            npcID = usaInteriorConDatos ? string.Empty : NormalizeNpcID(ShopTransitionManager.CurrentNPCID);

            if (string.IsNullOrEmpty(shopID)) shopID = "shop_elena";
            if (string.IsNullOrEmpty(shopName)) shopName = "Verdulería de Elena";

            SuspendRestaurantCustomers();
            EnsureRequiredSystems();
        }

        private void Start()
        {
            SuspendRestaurantCustomers();
            InteriorLocalInteraccion.AccionPedida -= HandleInteriorAccionPedida;
            InteriorLocalInteraccion.AccionPedida += HandleInteriorAccionPedida;
            InteriorLocalInteraccion.PasoPedido -= HandleInteriorPasoPedido;
            InteriorLocalInteraccion.PasoPedido += HandleInteriorPasoPedido;

            interiorDatosActivos = null;
            interiorActualId = null;
            if (InteriorLocalCatalogo.Existe(shopID))
            {
                DeactivateAllBakedRooms();
                InteriorLocalDatos cargado = InteriorLocalCatalogo.Cargar(shopID);
                if (cargado != null)
                {
                    ConstruirInteriorActual(cargado);
                }
                else if (!TryActivateBakedRoom())
                {
                    BuildShopEnvironment();
                }
            }
            else if (!TryActivateBakedRoom())
            {
                BuildShopEnvironment();
            }

            SpawnPlayerAndCamera();
            EnsureUIAndBanner();
        }

        private void OnDestroy()
        {
            InteriorLocalInteraccion.AccionPedida -= HandleInteriorAccionPedida;
            InteriorLocalInteraccion.PasoPedido -= HandleInteriorPasoPedido;
            if (transicionPasoEnCurso)
            {
                transicionPasoEnCurso = false;
                TransicionPasoEnCurso = false;
            }
        }

        private void HandleInteriorAccionPedida(string accion, string idLocal)
        {
            if (!string.Equals(accion, "salir", System.StringComparison.OrdinalIgnoreCase)) return;
            if (!string.IsNullOrEmpty(idLocal) &&
                !string.Equals(idLocal, interiorActualId, System.StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(idLocal, shopID, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            ShopTransitionManager.ExitShop();
        }

        private void HandleInteriorPasoPedido(string idLocal, string idPaso)
        {
            if (transicionPasoEnCurso || TransicionPasoEnCurso) return;
            if (interiorDatosActivos == null) return;
            if (!string.IsNullOrEmpty(idLocal) &&
                !string.Equals(idLocal, interiorDatosActivos.id, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            ResultadoPasoInterior resultado = RecorridoInterior.Actual.ResolverYAvanzar(
                interiorDatosActivos,
                idPaso,
                InteriorLocalCatalogo.Cargar);

            if (!resultado.Valido)
            {
                Debug.LogWarning($"[ShopInteriorController] No se pudo usar el paso '{idPaso}' en '{interiorDatosActivos.id}': {resultado.MensajeError}");
                InteriorLocalInteraccion.MostrarGloboExterno("Por ahora no se puede pasar por ahí.", 3f);
                return;
            }

            if (resultado.SalirALaCiudad)
            {
                ShopTransitionManager.ExitShop();
                return;
            }

            StartCoroutine(TransicionPasoCoroutine(resultado.DatosDestino, resultado.LlegadaPx));
        }

        private void ConstruirInteriorActual(InteriorLocalDatos datos)
        {
            if (interiorLocalRoot != null)
            {
                Destroy(interiorLocalRoot);
                interiorLocalRoot = null;
            }

            interiorDatosActivos = datos;
            interiorActualId = datos != null ? datos.id : null;

            if (datos == null) return;

            if ((string.IsNullOrEmpty(shopName) || shopName == "Tienda Comercial") &&
                !string.IsNullOrEmpty(datos.nombre))
            {
                shopName = datos.nombre;
            }

            interiorLocalRoot = new GameObject("InteriorLocal");
            interiorLocalRoot.transform.position = InteriorLocalConstructor.OrigenMundo(datos);
            InteriorLocalConstructor.Construir(datos, interiorLocalRoot.transform);
            ActualizarBannerNombre();
        }

        private string ObtenerNombreBannerActual()
        {
            if (interiorDatosActivos != null && !string.IsNullOrWhiteSpace(interiorDatosActivos.nombre))
            {
                return interiorDatosActivos.nombre;
            }
            return shopName;
        }

        private void ActualizarBannerNombre()
        {
            if (titleBannerText != null)
            {
                titleBannerText.text = $"🏪 {ObtenerNombreBannerActual().ToUpper()}";
            }
        }

        private IEnumerator TransicionPasoCoroutine(InteriorLocalDatos destino, Vector2 llegadaPx)
        {
            transicionPasoEnCurso = true;
            TransicionPasoEnCurso = true;
            try
            {
                if (playerObj != null)
                {
                    Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
                    if (rb != null) rb.linearVelocity = Vector2.zero;
                }

                EnsurePasoFadeOverlay();
                yield return FadePasoOverlayCoroutine(0f, 1f, 0.25f);

                InteriorLocalInteraccion.OcultarGlobo();
                ConstruirInteriorActual(destino);
                PosicionarJugadorEnInterior(llegadaPx);
                ConfigurarCamaraActual();

                yield return FadePasoOverlayCoroutine(1f, 0f, 0.25f);
            }
            finally
            {
                if (pasoFadeCanvas != null)
                {
                    pasoFadeCanvas.gameObject.SetActive(false);
                }
                transicionPasoEnCurso = false;
                TransicionPasoEnCurso = false;
            }
        }

        private void EnsurePasoFadeOverlay()
        {
            if (pasoFadeCanvas != null && pasoFadeImage != null)
            {
                if (!pasoFadeCanvas.gameObject.activeSelf)
                {
                    pasoFadeCanvas.gameObject.SetActive(true);
                }
                return;
            }

            var fadeGo = new GameObject("InteriorPasoFadeCanvas", typeof(Canvas), typeof(CanvasScaler));
            pasoFadeCanvas = fadeGo.GetComponent<Canvas>();
            pasoFadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            pasoFadeCanvas.sortingOrder = 32000;

            var scaler = fadeGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var imgGo = new GameObject("FadeOverlay", typeof(RectTransform), typeof(Image));
            imgGo.transform.SetParent(fadeGo.transform, false);
            var rt = imgGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            pasoFadeImage = imgGo.GetComponent<Image>();
            pasoFadeImage.color = new Color(0f, 0f, 0f, 0f);
            pasoFadeImage.raycastTarget = true;
        }

        private IEnumerator FadePasoOverlayCoroutine(float fromAlpha, float toAlpha, float duration)
        {
            if (pasoFadeImage == null) yield break;

            float elapsed = 0f;
            Color color = pasoFadeImage.color;
            color.a = fromAlpha;
            pasoFadeImage.color = color;

            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = duration > 0.0001f ? Mathf.Clamp01(elapsed / duration) : 1f;
                color.a = Mathf.Lerp(fromAlpha, toAlpha, t);
                pasoFadeImage.color = color;
                yield return null;
            }

            color.a = toAlpha;
            pasoFadeImage.color = color;
        }

        private static void DeactivateAllBakedRooms()
        {
            BakedShopRoom[] bakedRooms = FindObjectsByType<BakedShopRoom>(FindObjectsInactive.Include);
            if (bakedRooms == null) return;
            foreach (BakedShopRoom room in bakedRooms)
            {
                if (room != null) room.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Busca una habitación de tienda horneada en la escena. Las habitaciones
        /// horneadas se guardan lado a lado para editarlas en Unity y en runtime
        /// sólo se activa la que corresponde a la tienda actual.
        /// </summary>
        private bool TryActivateBakedRoom()
        {
            BakedShopRoom[] bakedRooms = FindObjectsByType<BakedShopRoom>(FindObjectsInactive.Include);
            if (bakedRooms == null || bakedRooms.Length == 0) return false;

            BakedShopRoom selectedRoom = null;
            if (preferBakedRooms)
            {
                foreach (BakedShopRoom room in bakedRooms)
                {
                    if (room != null && room.shopID == shopID)
                    {
                        selectedRoom = room;
                        break;
                    }
                }
            }

            foreach (BakedShopRoom room in bakedRooms)
            {
                if (room == null) continue;
                room.gameObject.SetActive(room == selectedRoom);
            }

            if (selectedRoom == null) return false;

            selectedRoom.transform.position = Vector3.zero;
            selectedRoom.gameObject.SetActive(true);
            merchantNpc = selectedRoom.GetComponentInChildren<NPCController>(true);
            if (merchantNpc != null)
            {
                if (merchantNpc.npcData == null) merchantNpc.npcData = ResolveNpcData(npcID);
                merchantNpc.UpdateVisuals();
            }
            SanitizeBakedAmbientShoppers(selectedRoom);
            return true;
        }

        private void EnsureRequiredSystems()
        {
            Debug.Log("[ShopInteriorController][Trace] EnsureRequiredSystems start");
            bool hasEventSystem = FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() != null;
            Debug.Log("[ShopInteriorController][Trace] EventSystem query complete: " + hasEventSystem);
            if (!hasEventSystem)
            {
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
                Debug.Log("[ShopInteriorController][Trace] EventSystem created");
            }

            Debug.Log("[ShopInteriorController][Trace] checking SaveManager");
            bool hasSaveManager = FindAnyObjectByType<SaveManager>() != null;
            Debug.Log("[ShopInteriorController][Trace] SaveManager query complete: " + hasSaveManager);
            if (!hasSaveManager)
            {
                var smGO = new GameObject("SaveManager");
                smGO.AddComponent<SaveManager>();
            }

            if (FindAnyObjectByType<EconomyManager>() == null)
            {
                var ecoGO = new GameObject("EconomyManager");
                ecoGO.AddComponent<EconomyManager>();
            }

            if (FindAnyObjectByType<InventoryManager>() == null)
            {
                var invGO = new GameObject("InventoryManager");
                invGO.AddComponent<InventoryManager>();
            }

            if (FindAnyObjectByType<ProgressionManager>() == null)
            {
                var progGO = new GameObject("ProgressionManager");
                progGO.AddComponent<ProgressionManager>();
            }

            if (FindAnyObjectByType<TouchInputManager>() == null)
            {
                var timGO = new GameObject("TouchInputManager");
                timGO.AddComponent<TouchInputManager>();
            }
        }

        private GameObject BuildShopEnvironment()
        {
            GameObject roomRoot = new GameObject("--- SHOP ROOM STRUCTURE ---");

            // 1. Piso temático según el rubro del establecimiento
            BuildThemedFloor(roomRoot);

            // 2. Muros visuales perimetrales (norte, sur, laterales) con molduras y zócalos
            BuildVisualWalls(roomRoot);

            // 3. Mostrador principal de atención con Caja Registradora y Balanza
            BuildCounterWithCashRegisterAndScale(roomRoot);

            // 4. Mobiliario e insumos temáticos convenientes del comercio
            BuildThemedFurnitureAndSupplies(roomRoot);

            // 5. Clientes simulados de la villa (en fila de caja y vitrineando)
            SpawnAmbientShoppers(roomRoot);

            // 6. Puerta y tapete de salida hacia la villa
            BuildExitDoor(roomRoot);

            return roomRoot;
        }

#if UNITY_EDITOR
        /// <summary>
        /// Construye una habitación completa para hornearla desde el editor.
        /// El mostrador queda enlazado a este mismo controlador de escena para
        /// que la interacción siga funcionando al ejecutar el juego.
        /// </summary>
        public GameObject BuildShopEnvironmentForEditor(string id, string displayName, string vendorID)
        {
            shopID = id;
            shopName = displayName;
            npcID = NormalizeNpcID(vendorID);
            return BuildShopEnvironment();
        }
#endif

        private void BuildThemedFloor(GameObject parent)
        {
            string s = shopID.ToLower();
            string floorSpritePath;

            if (s.Contains("elena") || s.Contains("agricola") || s.Contains("verduleria"))
            {
                floorSpritePath = "Construction/Floors/floor_clay_terracotta"; // Terracota campesina
            }
            else if (s.Contains("bruno") || s.Contains("carniceria"))
            {
                floorSpritePath = "Environment/Tiles/floor_kitchen_checker"; // Damero higiénico blanco/gris
            }
            else if (s.Contains("tomas") || s.Contains("panaderia") || s.Contains("molino"))
            {
                floorSpritePath = "Environment/Tiles/floor_planks_pine"; // Entablado rústico cálido de pino para panadería
            }
            else if (s.Contains("marina") || s.Contains("pescaderia"))
            {
                floorSpritePath = "Construction/Floors/floor_checker_blue"; // Damero azul marino
            }
            else if (s.Contains("lucas") || s.Contains("carpinteria") || s.Contains("muebles"))
            {
                floorSpritePath = "Environment/Tiles/floor_wood_oak"; // Roble macizo de taller
            }
            else if (s.Contains("sofia") || s.Contains("decor") || s.Contains("paisaj"))
            {
                floorSpritePath = "Environment/Tiles/floor_wood_walnut";
            }
            else if (s.Contains("amelia") || s.Contains("equipo") || s.Contains("maquinaria"))
            {
                floorSpritePath = "Environment/Tiles/floor_kitchen_checker";
            }
            else if (s.Contains("condimentos") || s.Contains("especias"))
            {
                floorSpritePath = "Environment/Tiles/floor_terracotta"; // Greda cálida de especias
            }
            else
            {
                floorSpritePath = "Environment/Tiles/floor_terracotta"; // Greda cocida tradicional
            }

            Sprite floorSprite = LoadSprite(floorSpritePath);

            if (floorSprite != null)
            {
                GameObject floorGO = new GameObject("Shop_Themed_Floor");
                floorGO.transform.SetParent(parent.transform, false);
                floorGO.transform.position = new Vector3(0f, 0.5f, 0f);
                SpriteRenderer fsr = floorGO.AddComponent<SpriteRenderer>();
                fsr.sprite = floorSprite;
                fsr.drawMode = SpriteDrawMode.Tiled;
                fsr.size = new Vector2(16f, 12f);
                fsr.sortingOrder = -50;
            }
        }

        private void BuildVisualWalls(GameObject parent)
        {
            string s = shopID.ToLower();
            string wallPath;

            if (s.Contains("elena") || s.Contains("verduleria"))
            {
                wallPath = "Construction/wall_plaster_white";
            }
            else if (s.Contains("bruno") || s.Contains("carniceria"))
            {
                wallPath = "Construction/wall_plaster_white"; // Blanco pulcro carnicero
            }
            else if (s.Contains("tomas") || s.Contains("panaderia"))
            {
                wallPath = "Construction/wall_warm_terracotta"; // Terracota cálida de horno
            }
            else if (s.Contains("marina") || s.Contains("pescaderia"))
            {
                wallPath = "Construction/wall_navy_blue"; // Azul ultramar marino
            }
            else if (s.Contains("lucas") || s.Contains("carpinteria") || s.Contains("muebles"))
            {
                wallPath = "Construction/wall_wood_rustic"; // Tablas de madera de taller
            }
            else if (s.Contains("sofia") || s.Contains("decor") || s.Contains("paisaj"))
            {
                wallPath = "Construction/wall_sage_green";
            }
            else if (s.Contains("amelia") || s.Contains("equipo") || s.Contains("maquinaria"))
            {
                wallPath = "Construction/wall_plaster_white";
            }
            else if (s.Contains("condimentos") || s.Contains("especias"))
            {
                wallPath = "Construction/wall_warm_terracotta"; // Arcilla especiada
            }
            else
            {
                wallPath = "Construction/wall_warm_terracotta"; // Arcilla especiada
            }

            Sprite wallSprite = LoadSprite(wallPath);
            Sprite borderSprite = LoadSprite("Construction/border_restaurant_wall");

            // 1. Muro norte visual de fondo (X: -8..8, Y: 4.8..6.8)
            if (wallSprite != null)
            {
                GameObject northWallVisual = new GameObject("North_Wall_Visual");
                northWallVisual.transform.SetParent(parent.transform, false);
                northWallVisual.transform.position = new Vector3(0f, 5.8f, 0f);
                SpriteRenderer nsr = northWallVisual.AddComponent<SpriteRenderer>();
                nsr.sprite = wallSprite;
                nsr.drawMode = SpriteDrawMode.Tiled;
                nsr.size = new Vector2(16.5f, 2.5f);
                nsr.sortingOrder = -20;
            }

            // Moldura superior de remate colonial norte
            if (borderSprite != null)
            {
                GameObject borderGO = new GameObject("North_Wall_Border");
                borderGO.transform.SetParent(parent.transform, false);
                borderGO.transform.position = new Vector3(0f, 6.9f, 0f);
                SpriteRenderer bsr = borderGO.AddComponent<SpriteRenderer>();
                bsr.sprite = borderSprite;
                bsr.drawMode = SpriteDrawMode.Tiled;
                bsr.size = new Vector2(16.5f, 0.6f);
                bsr.sortingOrder = -15;
            }

            // Muros visuales laterales y frontales para evitar huecos en la escena
            if (wallSprite != null)
            {
                GameObject westWallVisual = new GameObject("West_Wall_Visual");
                westWallVisual.transform.SetParent(parent.transform, false);
                westWallVisual.transform.position = new Vector3(-8.1f, 0.5f, 0f);
                SpriteRenderer wsr = westWallVisual.AddComponent<SpriteRenderer>();
                wsr.sprite = wallSprite;
                wsr.drawMode = SpriteDrawMode.Tiled;
                wsr.size = new Vector2(0.8f, 13f);
                wsr.sortingOrder = -20;

                GameObject eastWallVisual = new GameObject("East_Wall_Visual");
                eastWallVisual.transform.SetParent(parent.transform, false);
                eastWallVisual.transform.position = new Vector3(8.1f, 0.5f, 0f);
                SpriteRenderer esr = eastWallVisual.AddComponent<SpriteRenderer>();
                esr.sprite = wallSprite;
                esr.drawMode = SpriteDrawMode.Tiled;
                esr.size = new Vector2(0.8f, 13f);
                esr.sortingOrder = -20;

                GameObject southWallLeft = new GameObject("South_Wall_Left_Visual");
                southWallLeft.transform.SetParent(parent.transform, false);
                southWallLeft.transform.position = new Vector3(-4.8f, -5.7f, 0f);
                SpriteRenderer swl = southWallLeft.AddComponent<SpriteRenderer>();
                swl.sprite = wallSprite;
                swl.drawMode = SpriteDrawMode.Tiled;
                swl.size = new Vector2(6.8f, 1.2f);
                swl.sortingOrder = -20;

                GameObject southWallRight = new GameObject("South_Wall_Right_Visual");
                southWallRight.transform.SetParent(parent.transform, false);
                southWallRight.transform.position = new Vector3(4.8f, -5.7f, 0f);
                SpriteRenderer swr = southWallRight.AddComponent<SpriteRenderer>();
                swr.sprite = wallSprite;
                swr.drawMode = SpriteDrawMode.Tiled;
                swr.size = new Vector2(6.8f, 1.2f);
                swr.sortingOrder = -20;
            }

            // Decoraciones de pared (Cuadro de campo y faroles de iluminación indirecta)
            Sprite paintingSprite = LoadSprite("Furniture/Decorations/deco_wall_painting_country");
            if (paintingSprite != null)
            {
                GameObject paintingGO = new GameObject("Deco_Wall_Painting");
                paintingGO.transform.SetParent(parent.transform, false);
                paintingGO.transform.position = new Vector3(-3.2f, 5.8f, 0f);
                paintingGO.transform.localScale = FitSpriteScale(paintingSprite, 1.2f, 1.0f);
                SpriteRenderer psr = paintingGO.AddComponent<SpriteRenderer>();
                psr.sprite = paintingSprite;
                psr.sortingOrder = -10;
            }

            Sprite lanternSprite = (LoadSprite("Furniture/Decorations/Lote05/wall_lantern_elqui") is var spriteRef && spriteRef != null ? spriteRef
                                : LoadSprite("Furniture/Decorations/prop_wall_sconce_lit"));
            if (lanternSprite != null)
            {
                for (int lx = -6; lx <= 6; lx += 12)
                {
                    GameObject lanternGO = new GameObject($"Wall_Lantern_{lx}");
                    lanternGO.transform.SetParent(parent.transform, false);
                    lanternGO.transform.position = new Vector3(lx, 5.9f, 0f);
                    lanternGO.transform.localScale = FitSpriteScale(lanternSprite, 0.65f, 0.85f);
                    SpriteRenderer lsr = lanternGO.AddComponent<SpriteRenderer>();
                    lsr.sprite = lanternSprite;
                    lsr.sortingOrder = -5; // Detrás de cualquier mueble según Regla 10
                }
            }

            // 2. Colisionadores físicos perimetrales
            // Muro norte sólido
            GameObject topWall = new GameObject("Wall_Top_Collider");
            topWall.transform.SetParent(parent.transform, false);
            topWall.transform.position = new Vector3(0f, 6.2f, 0f);
            var colTop = topWall.AddComponent<BoxCollider2D>();
            colTop.size = new Vector2(18f, 1f);

            // Muro sur (lado inferior) con apertura para la puerta central en X = 0
            GameObject botWallLeft = new GameObject("Wall_Bottom_Left");
            botWallLeft.transform.SetParent(parent.transform, false);
            botWallLeft.transform.position = new Vector3(-5f, -5.7f, 0f);
            var colBotL = botWallLeft.AddComponent<BoxCollider2D>();
            colBotL.size = new Vector2(8f, 1f);

            GameObject botWallRight = new GameObject("Wall_Bottom_Right");
            botWallRight.transform.SetParent(parent.transform, false);
            botWallRight.transform.position = new Vector3(5f, -5.7f, 0f);
            var colBotR = botWallRight.AddComponent<BoxCollider2D>();
            colBotR.size = new Vector2(8f, 1f);

            // Muros laterales este y oeste
            GameObject leftWall = new GameObject("Wall_Left");
            leftWall.transform.SetParent(parent.transform, false);
            leftWall.transform.position = new Vector3(-8.2f, 0.5f, 0f);
            var colLeft = leftWall.AddComponent<BoxCollider2D>();
            colLeft.size = new Vector2(1f, 14f);

            GameObject rightWall = new GameObject("Wall_Right");
            rightWall.transform.SetParent(parent.transform, false);
            rightWall.transform.position = new Vector3(8.2f, 0.5f, 0f);
            var colRight = rightWall.AddComponent<BoxCollider2D>();
            colRight.size = new Vector2(1f, 14f);
        }

        private void BuildCounterWithCashRegisterAndScale(GameObject parent)
        {
            // Mostrador al fondo: mantiene despejado el acceso y la vista desde la puerta.
            Sprite counterSprite = (LoadSprite("Furniture/Counters/counter_delivery") is var spriteRef && spriteRef != null ? spriteRef
                                : (LoadSprite("Furniture/Kitchen/Stations/Lote03/counter_service_steel_v2_front") is var spriteRef4 && spriteRef4 != null ? spriteRef4
                                : LoadSprite("Furniture/Kitchen/Stations/counter_service_steel")));

            GameObject counterGO = new GameObject("Mostrador_Principal");
            counterGO.transform.SetParent(parent.transform, false);
            counterGO.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            counterGO.transform.localScale = Vector3.one;

            if (counterSprite != null)
            {
                GameObject visualGO = new GameObject("Visual");
                visualGO.transform.SetParent(counterGO.transform, false);
                visualGO.transform.localPosition = Vector3.zero;
                visualGO.transform.localScale = FitSpriteScale(counterSprite, 4.5f, 1.5f);

                SpriteRenderer csr = visualGO.AddComponent<SpriteRenderer>();
                csr.sprite = counterSprite;
                csr.sortingOrder = 5;
            }

            var col = counterGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(4.5f, 1.2f);
            col.offset = new Vector2(0f, 0f);

            var counterTrigger = counterGO.AddComponent<ShopCounterInteraction>();
            counterTrigger.controller = this;

            // 2. Caja Registradora Oficial (Cash Register)
            Sprite registerSprite = (LoadSprite("Furniture/prop_caja_registradora") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                                 : LoadSprite("Furniture/Decorations/prop_caja_registradora"));
            if (registerSprite != null)
            {
                GameObject registerGO = new GameObject("Caja_Registradora_Comercial");
                registerGO.transform.SetParent(counterGO.transform, false);
                registerGO.transform.localPosition = new Vector3(1.3f, 0.45f, -0.05f);
                registerGO.transform.localScale = FitSpriteScale(registerSprite, 0.85f, 0.75f, 1.05f);

                SpriteRenderer rsr = registerGO.AddComponent<SpriteRenderer>();
                rsr.sprite = registerSprite;
                rsr.sortingOrder = 8; // Sobre el mostrador
            }

            // 3. Balanza de Mostrador (Merchant Scale)
            Sprite scaleSprite = (LoadSprite("Furniture/prop_balanza_mostrador") is var spriteRef3 && spriteRef3 != null ? spriteRef3
                              : LoadSprite("Furniture/Decorations/prop_balanza_mostrador"));
            if (scaleSprite != null)
            {
                GameObject scaleGO = new GameObject("Balanza_Mostrador");
                scaleGO.transform.SetParent(counterGO.transform, false);
                scaleGO.transform.localPosition = new Vector3(-1.3f, 0.42f, -0.05f);
                scaleGO.transform.localScale = FitSpriteScale(scaleSprite, 0.85f, 0.75f, 1.05f);

                SpriteRenderer ssr = scaleGO.AddComponent<SpriteRenderer>();
                ssr.sprite = scaleSprite;
                ssr.sortingOrder = 8; // Sobre el mostrador
            }

            // 4. Comerciante especializado detrás del mostrador
            SpawnMerchantBehindCounter(parent);
        }

        private void SpawnMerchantBehindCounter(GameObject parent)
        {
            npcID = NormalizeNpcID(npcID);
            NPCSO npcData = ResolveNpcData(npcID);

            if (npcData == null)
            {
                Debug.LogError($"[ShopInterior] No existe NPCSO para '{npcID}'. " +
                               "No se colocará un comerciante equivocado.");
                return;
            }

            string shortID = npcID.StartsWith("npc_", System.StringComparison.OrdinalIgnoreCase)
                ? npcID.Substring(4)
                : npcID;
            GameObject npcGO = new GameObject($"Merchant_{shortID}");
            npcGO.transform.SetParent(parent.transform, false);
            npcGO.transform.localPosition = new Vector3(0f, 3.25f, 0f);

            SpriteRenderer nsr = npcGO.AddComponent<SpriteRenderer>();
            nsr.sortingOrder = 4; // Detrás del mostrador (order 5)
            Sprite merchantWorldSprite = npcData.GetWorldSprite();
            nsr.sprite = merchantWorldSprite;
            nsr.enabled = merchantWorldSprite != null;

            var npcCtrl = npcGO.AddComponent<NPCController>();
            npcCtrl.npcData = npcData;
            npcCtrl.characterRenderer = nsr;
            merchantNpc = npcCtrl;
            npcCtrl.UpdateVisuals();
            npcCtrl.CalibrateScale();

            // Collider de interacción táctil, sin bloquear al jugador (compensado por escala local).
            BoxCollider2D npcCol = npcGO.AddComponent<BoxCollider2D>();
            npcCol.isTrigger = true;
            float npcScaleX = Mathf.Max(0.005f, Mathf.Abs(npcGO.transform.localScale.x));
            float npcScaleY = Mathf.Max(0.005f, Mathf.Abs(npcGO.transform.localScale.y));
            npcCol.size = new Vector2(0.7f / npcScaleX, 1.1f / npcScaleY);
            npcCol.offset = new Vector2(0f, 0.55f / npcScaleY);

            // Letrero indicador flotante, fuera de la escala del personaje.
            GameObject labelGO = new GameObject("Merchant_Sign");
            labelGO.transform.SetParent(parent.transform, false);
            labelGO.transform.localPosition = new Vector3(0f, 4.45f, 0f);
            TextMesh tm = labelGO.AddComponent<TextMesh>();
            tm.font = UIFontHelper.GetCozyFont();
            tm.text = $"{npcData.npcName}\n[Tocar para Comprar]";
            tm.characterSize = 0.016f;
            tm.fontSize = 24;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.98f, 0.92f, 0.75f, 1f);
            MeshRenderer mr = labelGO.GetComponent<MeshRenderer>();
            if (tm.font != null && tm.font.material != null) mr.material = tm.font.material;
            mr.sortingOrder = 20;
        }

        private void BuildThemedFurnitureAndSupplies(GameObject parent)
        {
            GameObject furnitureRoot = new GameObject("Themed_Furniture_And_Supplies");
            furnitureRoot.transform.SetParent(parent.transform, false);

            List<Sprite> catalogItems = GetThemedCatalogSprites();
            BuildMerchandiseDisplays(furnitureRoot, catalogItems);
            BuildSpecificStoreProps(furnitureRoot);
        }

        private StoreMerchandisingType GetMerchandisingType()
        {
            string identity = $"{shopID} {shopName} {npcID}".ToLowerInvariant();
            if (identity.Contains("marina") || identity.Contains("pescad")) return StoreMerchandisingType.Seafood;
            if (identity.Contains("bruno") || identity.Contains("carnicer")) return StoreMerchandisingType.Meat;
            if (identity.Contains("elena") || identity.Contains("verduler") || identity.Contains("agricola")) return StoreMerchandisingType.Produce;
            if (identity.Contains("tomas") || identity.Contains("panader") || identity.Contains("molino")) return StoreMerchandisingType.Bakery;
            if (identity.Contains("lucas") || identity.Contains("carpinter") || identity.Contains("mueble")) return StoreMerchandisingType.Furniture;
            if (identity.Contains("condimento") || identity.Contains("especia")) return StoreMerchandisingType.Spices;
            if (identity.Contains("amelia") || identity.Contains("equipo") || identity.Contains("maquinaria")) return StoreMerchandisingType.KitchenEquipment;
            if (identity.Contains("sofia") || identity.Contains("decor") || identity.Contains("paisaj") || identity.Contains("queseria")) return StoreMerchandisingType.Decor;
            return StoreMerchandisingType.General;
        }

        private void BuildMerchandiseDisplays(GameObject parent, List<Sprite> catalogItems)
        {
            if (catalogItems == null || catalogItems.Count == 0) return;

            Vector3[] fourDisplayPositions =
            {
                new Vector3(-5.15f, -1.55f, 0f),
                new Vector3( 5.15f, -1.55f, 0f),
                new Vector3(-5.15f,  1.05f, 0f),
                new Vector3( 5.15f,  1.05f, 0f)
            };

            int displayCount = catalogItems.Count >= 7 ? 4 : catalogItems.Count >= 4 ? 2 : 1;
            int itemsPerDisplay = catalogItems.Count / displayCount;
            int remainingItems = catalogItems.Count % displayCount;
            int startIndex = 0;
            for (int displayIndex = 0; displayIndex < displayCount; displayIndex++)
            {
                int itemCount = itemsPerDisplay + (displayIndex < remainingItems ? 1 : 0);
                if (itemCount <= 0) break;

                Vector3 position = displayCount == 1
                    ? new Vector3(-5.15f, -0.2f, 0f)
                    : displayCount == 2
                        ? new Vector3(displayIndex == 0 ? -5.15f : 5.15f, 0.65f, 0f)
                        : fourDisplayPositions[displayIndex];

                CreateMerchandiseDisplay(parent, position, displayIndex, catalogItems, startIndex, itemCount);
                startIndex += itemCount;
            }
        }

        private void CreateMerchandiseDisplay(GameObject parent, Vector3 position, int displayIndex,
            List<Sprite> catalogItems, int startIndex, int itemCount)
        {
            GameObject display = new GameObject($"Exhibidor_Catalogo_{displayIndex + 1}");
            display.transform.SetParent(parent.transform, false);
            display.transform.localPosition = position;

            // Escaparate de estantería de despensa rústica (shelf_pantry_wood_front) en lugar de mesa de comedor
            Sprite shelfSprite = (LoadSprite("Furniture/Kitchen/Lote04/shelf_pantry_wood_front") is var spriteRef && spriteRef != null ? spriteRef
                              : LoadSprite("Furniture/Kitchen/Stations/shelf_kitchen_spices"));
            if (shelfSprite != null)
            {
                GameObject visual = new GameObject("Escaparate_Estanteria");
                visual.transform.SetParent(display.transform, false);
                visual.transform.localScale = FitSpriteScale(shelfSprite, 2.4f, 2.2f);
                SpriteRenderer shelfRenderer = visual.AddComponent<SpriteRenderer>();
                shelfRenderer.sprite = shelfSprite;
                shelfRenderer.sortingOrder = 4;
            }

            BoxCollider2D collider = display.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(2.0f, 1.0f);
            collider.offset = new Vector2(0f, -0.3f);

            // Distribución tridimensional en las baldas del escaparate
            for (int i = 0; i < itemCount; i++)
            {
                Sprite product = catalogItems[startIndex + i];
                if (product == null) continue;

                Vector3 itemLocalPos;
                if (itemCount == 1)
                {
                    itemLocalPos = new Vector3(0f, 0.25f, -0.05f);
                }
                else if (itemCount == 2)
                {
                    itemLocalPos = new Vector3(i == 0 ? -0.45f : 0.45f, 0.25f, -0.05f);
                }
                else if (itemCount == 3)
                {
                    if (i == 0) itemLocalPos = new Vector3(0f, 0.50f, -0.05f);
                    else if (i == 1) itemLocalPos = new Vector3(-0.45f, 0.05f, -0.05f);
                    else itemLocalPos = new Vector3(0.45f, 0.05f, -0.05f);
                }
                else
                {
                    float x = (i % 2 == 0) ? -0.45f : 0.45f;
                    float y = (i < 2) ? 0.50f : 0.05f;
                    itemLocalPos = new Vector3(x, y, -0.05f);
                }

                GameObject productObject = new GameObject($"Producto_{product.name}");
                productObject.transform.SetParent(display.transform, false);
                productObject.transform.localPosition = itemLocalPos;
                productObject.transform.localScale = FitSpriteScale(product, 0.52f, 0.52f);

                SpriteRenderer productRenderer = productObject.AddComponent<SpriteRenderer>();
                productRenderer.sprite = product;
                productRenderer.sortingOrder = 7;
            }
        }

        private List<Sprite> GetThemedCatalogSprites()
        {
            return GetVendorDisplaySprites();
        }

        private List<Sprite> GetVendorDisplaySprites()
        {
            List<Sprite> sprites = new List<Sprite>();
            string normalizedNpcID = NormalizeNpcID(npcID);
            NPCSO vendorNpc = Resources.Load<NPCSO>($"NPC/{normalizedNpcID}");
            if (vendorNpc == null)
            {
                NPCSO[] allNpcs = Resources.LoadAll<NPCSO>("NPC");
                foreach (NPCSO candidate in allNpcs)
                {
                    if (candidate != null && string.Equals(
                        NormalizeNpcID(candidate.npcID), normalizedNpcID,
                        System.StringComparison.OrdinalIgnoreCase))
                    {
                        vendorNpc = candidate;
                        break;
                    }
                }
            }

            VendorSO vendor = vendorNpc != null ? vendorNpc.vendorData : null;
            if ((vendor == null || vendor.catalog == null || vendor.catalog.Count == 0) &&
                normalizedNpcID.StartsWith("npc_", System.StringComparison.OrdinalIgnoreCase))
            {
                vendor = Resources.Load<VendorSO>($"Vendors/vendor_{normalizedNpcID.Substring(4)}");
                if (vendor == null || vendor.catalog == null || vendor.catalog.Count == 0)
                {
                    string expectedVendorID = $"vendor_{normalizedNpcID.Substring(4)}";
                    VendorSO[] allVendors = Resources.LoadAll<VendorSO>("Vendors");
                    foreach (VendorSO candidate in allVendors)
                    {
                        if (candidate != null && string.Equals(candidate.vendorID, expectedVendorID,
                            System.StringComparison.OrdinalIgnoreCase))
                        {
                            vendor = candidate;
                            break;
                        }
                    }
                }
            }
            if (vendor == null || vendor.catalog == null) return sprites;

            foreach (VendorItemEntry item in vendor.catalog)
            {
                if (item == null) continue;
                Sprite icon = (ResolveCatalogDisplaySprite(item.itemID) is var spriteRef && spriteRef != null ? spriteRef : item.icon);
                if (icon != null) sprites.Add(icon);
            }
            Debug.Log($"[ShopInterior] Display catalog shop='{shopID}' npc='{normalizedNpcID}' vendor='{(vendor != null ? vendor.vendorID : "<null>")}' catalog={(vendor != null && vendor.catalog != null ? vendor.catalog.Count : 0)} displayed={sprites.Count}");
            return sprites;
        }

        private Sprite ResolveCatalogDisplaySprite(string itemID)
        {
            if (string.IsNullOrWhiteSpace(itemID)) return null;
            if (string.Equals(itemID, "crop_plot", System.StringComparison.OrdinalIgnoreCase))
                return LoadSprite("Exterior/Crops/crop_plot");

            string displayPath = null;
            switch (itemID.ToLowerInvariant())
            {
                case "ing_strawberry": displayPath = "Food/InUse/Ingredients/Fruits/strawberry"; break;
                case "ing_lemon": displayPath = "Food/InUse/Ingredients/Fruits/lemon"; break;
                case "ing_watermelon": displayPath = "Food/InUse/Ingredients/Fruits/watermelon"; break;
                case "ing_apple": displayPath = "Food/InUse/Ingredients/Fruits/apple_red"; break;
                case "ing_potato": displayPath = "Food/InUse/Ingredients/Stages/ing_papa_entera"; break;
                case "ing_banana": displayPath = "Food/InUse/Ingredients/Fruits/banana"; break;
                case "ing_blueberry": displayPath = "Food/InUse/Ingredients/Fruits/blueberry"; break;
                case "ing_lettuce": displayPath = "Food/InUse/Ingredients/ing_lettuce"; break;
                case "ing_cheese": displayPath = "Food/InUse/Ingredients/ing_cheese"; break;
            }
            if (!string.IsNullOrEmpty(displayPath))
            {
                Sprite catalogSprite = LoadSprite(displayPath);
                if (catalogSprite != null) return catalogSprite;
            }

            IngredientSO ingredient = Resources.Load<IngredientSO>($"Ingredients/{itemID}");
            if (ingredient != null && ingredient.icon != null) return ingredient.icon;

            FurnitureSO furniture = Resources.Load<FurnitureSO>($"Furniture/{itemID}");
            if (furniture != null)
            {
                Sprite furnitureIcon = (furniture.shopIcon != null ? furniture.shopIcon : furniture.spriteFront);
                if (furnitureIcon != null) return furnitureIcon;
            }

            string[] paths =
            {
                $"Furniture/{itemID}",
                $"Food/InUse/Ingredients/{itemID}",
                $"Food/InUse/PreparedDishes/{itemID}",
                $"Food/Ingredients/{itemID}"
            };
            foreach (string path in paths)
            {
                Sprite sprite = (Resources.Load<Sprite>(path) is var spriteRef2 && spriteRef2 != null ? spriteRef2 : LoadSprite(path));
                if (sprite != null) return sprite;
            }
            return null;
        }

        private void BuildSpecificStoreProps(GameObject parent)
        {
            switch (GetMerchandisingType())
            {
                case StoreMerchandisingType.Seafood:
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_freezer", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_sink_double", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Decorations/deco_barrel_cask", new Vector3(-6.65f, -2.8f, 0f), 0.75f);
                    break;
                case StoreMerchandisingType.Meat:
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_freezer", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_prep_table_steel", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Decorations/deco_barrel_cask", new Vector3(-6.65f, -2.8f, 0f), 0.75f);
                    break;
                case StoreMerchandisingType.Produce:
                    PlaceDecoration(parent, "Furniture/Kitchen/Lote04/shelf_pantry_wood_front", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Plants/plant_potted", new Vector3(6.65f, 3.15f, 0f), 0.75f);
                    PlaceDecoration(parent, "Furniture/Decorations/deco_wooden_chest", new Vector3(-6.65f, -2.8f, 0f), 0.75f);
                    PlaceDecoration(parent, "Furniture/Plants/plant_monstera", new Vector3(6.65f, -2.8f, 0f), 0.75f);
                    break;
                case StoreMerchandisingType.Bakery:
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_oven_stone", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_mesaamasado", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Decorations/deco_barrel_cask", new Vector3(-6.65f, -2.8f, 0f), 0.75f);
                    PlaceDecoration(parent, "Furniture/Plants/plant_potted", new Vector3(6.65f, -2.8f, 0f), 0.75f);
                    break;
                case StoreMerchandisingType.Furniture:
                    PlaceDecoration(parent, "Furniture/Kitchen/Lote04/shelf_pantry_wood_front", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Decorations/deco_wooden_chest", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Decorations/deco_barrel_cask", new Vector3(-6.65f, -2.8f, 0f), 0.75f);
                    break;
                case StoreMerchandisingType.Spices:
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_molino", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/shelf_kitchen_spices", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Decorations/deco_barrel_cask", new Vector3(-6.65f, -2.8f, 0f), 0.75f);
                    break;
                case StoreMerchandisingType.KitchenEquipment:
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_stove_pro", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_refrigerator_tall", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    break;
                case StoreMerchandisingType.Decor:
                    PlaceDecoration(parent, "Furniture/Plants/plant_rosas_rosadas", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Plants/plant_vinedo_trellis", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Decorations/lamp_floor", new Vector3(6.55f, -0.55f, 0f), 0.75f);
                    break;
                default:
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_molino", new Vector3(-6.65f, 3.15f, 0f), 0.78f);
                    PlaceDecoration(parent, "Furniture/Kitchen/Stations/shelf_kitchen_spices", new Vector3(6.65f, 3.15f, 0f), 0.78f);
                    break;
            }
        }

        /// <summary>
        /// Genera clientes simulados que merodean vitrinas y esperan turno en el mostrador.
        /// No realizan pedidos de restaurante ni generan burbujas de comida.
        /// Excluye al protagonista, al ayudante y al comerciante de la sala; si el pool
        /// elegible queda vacío no instancia compradores.
        /// </summary>
        private void SpawnAmbientShoppers(GameObject parent)
        {
            HashSet<string> reservedIds = BuildReservedAmbientShopperIds(merchantNpc != null ? merchantNpc.npcData : null);
            List<CharacterSO> pool = GetEligibleAmbientShopperPool(reservedIds);
            if (pool.Count == 0)
            {
                Debug.Log("[ShopInterior] Pool de compradores ambientales vacío tras excluir protagonista, ayudante y comerciante; no se instancia Shopper_Browsing ni Shopper_InQueue.");
                return;
            }

            HashSet<string> usedIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            GameObject shoppersRoot = new GameObject("Ambient_Shoppers");
            shoppersRoot.transform.SetParent(parent.transform, false);

            // Comprador 1: En la caja registradora, esperando atención / haciendo cola frente al mostrador
            CharacterSO queuedShopper = TakeAmbientShopper(pool, usedIds, "conny");
            if (queuedShopper != null)
            {
                SpawnShopper(shoppersRoot, "Shopper_InQueue", new Vector3(1.15f, 0.85f, 0f), queuedShopper, Vector2.up);
            }

            // Comprador 2: Vitrineando y observando el escaparate de la izquierda
            CharacterSO browsingShopper = TakeAmbientShopper(pool, usedIds, "amaro");
            if (browsingShopper != null)
            {
                SpawnShopper(shoppersRoot, "Shopper_Browsing", new Vector3(-3.5f, -1.55f, 0f), browsingShopper, Vector2.left);
            }
        }

        private HashSet<string> BuildReservedAmbientShopperIds(NPCSO explicitMerchantData)
        {
            HashSet<string> reserved = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

            SaveData saveData = SaveManager.Instance != null ? SaveManager.Instance.SaveData : null;
            AddReservedIdentity(reserved, saveData != null ? saveData.selectedPlayerCharacterID : null);
            AddReservedIdentity(reserved, saveData != null ? saveData.selectedHelperCharacterID : null);

            GameObject taggedPlayer = null;
            try { taggedPlayer = GameObject.FindWithTag("Player"); }
            catch (System.Exception ex)
            {
                Debug.LogWarning($"[ShopInteriorController] Fallo al buscar la etiqueta Player para reservar identidades: {ex.Message}");
            }
            if (taggedPlayer != null)
            {
                CharacterAppearanceController playerAppearance = taggedPlayer.GetComponent<CharacterAppearanceController>();
                if (playerAppearance != null && playerAppearance.CurrentCharacter != null)
                    AddReservedIdentity(reserved, playerAppearance.CurrentCharacter.characterID);
            }

            WorkerController[] workers = FindObjectsByType<WorkerController>(FindObjectsInactive.Exclude);
            foreach (WorkerController worker in workers)
            {
                if (worker == null) continue;
                CharacterAppearanceController workerAppearance = worker.GetComponent<CharacterAppearanceController>();
                if (workerAppearance != null && workerAppearance.CurrentCharacter != null)
                    AddReservedIdentity(reserved, workerAppearance.CurrentCharacter.characterID);
            }

            NPCSO merchantData = (explicitMerchantData != null ? explicitMerchantData
                                 : ((merchantNpc != null ? merchantNpc.npcData : null) is var nPCSORef2 && nPCSORef2 != null ? nPCSORef2
                                 : ResolveNpcData(npcID)));
            AddReservedIdentity(reserved, npcID);
            if (merchantData != null)
            {
                AddReservedIdentity(reserved, merchantData.npcID);
                if (merchantData.characterReference != null)
                    AddReservedIdentity(reserved, merchantData.characterReference.characterID);
                if (merchantData.vendorData != null)
                    AddReservedIdentity(reserved, merchantData.vendorData.vendorID);
            }
            return reserved;
        }

        private static void AddReservedIdentity(HashSet<string> reserved, string id)
        {
            if (reserved == null || string.IsNullOrWhiteSpace(id)) return;
            id = id.Trim();
            reserved.Add(id);
            if (id.StartsWith("npc_", System.StringComparison.OrdinalIgnoreCase))
                reserved.Add(id.Substring(4));
            else
                reserved.Add("npc_" + id);
        }

        private static bool IsEligibleAmbientShopper(CharacterSO candidate, HashSet<string> reservedIds)
        {
            if (candidate == null || string.IsNullOrWhiteSpace(candidate.characterID)) return false;
            if (reservedIds != null && reservedIds.Contains(candidate.characterID)) return false;
            if (!candidate.canAppearAsCustomer) return false;
            if (!candidate.HasValidWalkAndIdle()) return false;
            return candidate.GetAnimator(CharacterOutfit.Normal, false) != null;
        }

        private static List<CharacterSO> GetEligibleAmbientShopperPool(HashSet<string> reservedIds)
        {
            List<CharacterSO> pool = new List<CharacterSO>();
            CharacterSO[] allCharacters = Resources.LoadAll<CharacterSO>("Characters");
            if (allCharacters == null) return pool;

            HashSet<string> seenIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (CharacterSO candidate in allCharacters)
            {
                if (!IsEligibleAmbientShopper(candidate, reservedIds)) continue;
                if (!seenIds.Add(candidate.characterID)) continue;
                pool.Add(candidate);
            }
            pool.Sort((a, b) => string.Compare(a.characterID, b.characterID, System.StringComparison.OrdinalIgnoreCase));
            return pool;
        }

        private static CharacterSO TakeAmbientShopper(List<CharacterSO> pool, HashSet<string> usedIds, string preferredId)
        {
            if (pool == null || pool.Count == 0) return null;
            if (usedIds == null) usedIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

            CharacterSO chosen = null;
            if (!string.IsNullOrEmpty(preferredId))
            {
                foreach (CharacterSO candidate in pool)
                {
                    if (candidate == null || usedIds.Contains(candidate.characterID)) continue;
                    if (string.Equals(candidate.characterID, preferredId, System.StringComparison.OrdinalIgnoreCase))
                    {
                        chosen = candidate;
                        break;
                    }
                }
            }
            if (chosen == null)
            {
                foreach (CharacterSO candidate in pool)
                {
                    if (candidate == null || usedIds.Contains(candidate.characterID)) continue;
                    chosen = candidate;
                    break;
                }
            }
            if (chosen != null) usedIds.Add(chosen.characterID);
            return chosen;
        }

        /// <summary>
        /// Sanea en runtime las salas horneadas sin modificar la escena: los compradores
        /// ambientales no pueden lucir al protagonista, ayudante ni comerciante de la sala.
        /// Si no hay reemplazo elegible, el comprador horneado se desactiva.
        /// </summary>
        private void SanitizeBakedAmbientShoppers(BakedShopRoom room)
        {
            if (room == null) return;

            NPCSO merchantData = merchantNpc != null ? merchantNpc.npcData : ResolveNpcData(npcID);
            HashSet<string> reservedIds = BuildReservedAmbientShopperIds(merchantData);
            List<CharacterSO> pool = GetEligibleAmbientShopperPool(reservedIds);
            HashSet<string> usedIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

            List<GameObject> bakedShoppers = new List<GameObject>();
            foreach (Transform child in room.GetComponentsInChildren<Transform>(true))
            {
                if (child == null || child == room.transform) continue;
                if (!child.name.StartsWith("Shopper_", System.StringComparison.OrdinalIgnoreCase)) continue;
                bakedShoppers.Add(child.gameObject);
            }
            bakedShoppers.Sort((a, b) => string.Compare(
                a != null ? a.name : string.Empty,
                b != null ? b.name : string.Empty,
                System.StringComparison.Ordinal));

            foreach (GameObject shopperGO in bakedShoppers)
            {
                if (shopperGO == null) continue;
                bool isBrowsing = shopperGO.name.IndexOf("Browsing", System.StringComparison.OrdinalIgnoreCase) >= 0;
                Vector2 facingDir = isBrowsing ? Vector2.left : Vector2.up;

                CharacterAppearanceController appearance = shopperGO.GetComponent<CharacterAppearanceController>();
                CharacterSO currentCharacter = appearance != null ? appearance.CurrentCharacter : null;
                string currentId = currentCharacter != null ? currentCharacter.characterID : null;
                bool keepCurrent = IsEligibleAmbientShopper(currentCharacter, reservedIds) &&
                                   (string.IsNullOrEmpty(currentId) || !usedIds.Contains(currentId));

                if (keepCurrent)
                {
                    usedIds.Add(currentId);
                    SpriteRenderer existingRenderer = shopperGO.GetComponent<SpriteRenderer>();
                    if (existingRenderer != null) existingRenderer.enabled = existingRenderer.sprite != null;
                    shopperGO.SetActive(true);
                    continue;
                }

                CharacterSO replacement = TakeAmbientShopper(pool, usedIds, isBrowsing ? "amaro" : "conny");
                if (replacement == null)
                {
                    shopperGO.SetActive(false);
                    continue;
                }

                ApplyShopperAppearance(shopperGO, replacement, facingDir);
                shopperGO.SetActive(true);
            }
        }

        private static void ApplyShopperAppearance(GameObject shopperGO, CharacterSO charSO, Vector2 facingDir)
        {
            if (shopperGO == null || charSO == null) return;

            CharacterAppearanceController appearance = shopperGO.GetComponent<CharacterAppearanceController>();
            if (appearance == null) appearance = shopperGO.AddComponent<CharacterAppearanceController>();
            appearance.ApplyCharacter(charSO, CharacterOutfit.Normal, false);
            appearance.CalibrateWorldScale();

            SpriteRenderer sr = shopperGO.GetComponent<SpriteRenderer>();
            if (sr != null) sr.enabled = sr.sprite != null;
            ConfigureShopperFacing(shopperGO, sr, facingDir);
        }

        private static void ConfigureShopperFacing(GameObject shopperGO, SpriteRenderer sr, Vector2 facingDir)
        {
            Animator anim = shopperGO != null ? shopperGO.GetComponent<Animator>() : null;
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.SetFloat("MoveX", facingDir.x);
                anim.SetFloat("MoveY", facingDir.y);
                anim.SetFloat("Speed", 0f);
                try { anim.Update(0f); }
                catch (System.Exception ex)
                {
                    Debug.LogWarning($"[ShopInteriorController] Fallo al evaluar la orientacion del cliente de la tienda: {ex.Message}");
                }
            }
            else if (sr != null)
            {
                sr.flipX = facingDir.x < 0f;
            }
        }

        private void SpawnShopper(GameObject parent, string shopperName, Vector3 position, CharacterSO charSO, Vector2 facingDir)
        {
            if (parent == null || charSO == null) return;

            GameObject shopperGO = new GameObject(shopperName);
            shopperGO.transform.SetParent(parent.transform, false);
            shopperGO.transform.localPosition = position;

            SpriteRenderer sr = shopperGO.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;

            BoxCollider2D col = shopperGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.6f, 0.5f);
            col.offset = new Vector2(0f, 0.25f);

            ApplyShopperAppearance(shopperGO, charSO, facingDir);

            // Sombra de contacto en los pies
            GameObject shadowGO = new GameObject("Shadow");
            shadowGO.transform.SetParent(shopperGO.transform, false);
            shadowGO.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            SpriteRenderer shadowSR = shadowGO.AddComponent<SpriteRenderer>();
            Sprite shadowSprite = (LoadSprite("UI/HUD/shadow_bubble") is var spriteRef && spriteRef != null ? spriteRef : LoadSprite("Environment/shadow_contact_medium"));
            if (shadowSprite != null)
            {
                shadowSR.sprite = shadowSprite;
                shadowSR.sortingOrder = 5;
                shadowGO.transform.localScale = new Vector3(0.7f, 0.35f, 1f);
                shadowSR.color = new Color(0f, 0f, 0f, 0.35f);
            }
        }

        /// <summary>
        /// Suspende y retorna al pool cualquier cliente de restaurante que persista de 02_Restaurant.
        /// </summary>
        private void SuspendRestaurantCustomers()
        {
            CustomerController[] activeCustomers = FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude);
            foreach (CustomerController customer in activeCustomers)
            {
                if (customer == null) continue;
                if (ObjectPoolManager.Instance != null)
                {
                    ObjectPoolManager.Instance.Despawn(customer.gameObject);
                }
                else
                {
                    customer.gameObject.SetActive(false);
                }
            }
        }


        private void PlaceDecoration(GameObject parent, string spritePath, Vector3 pos, float scale)
        {
            Sprite sp = LoadSprite(spritePath);
            if (sp != null)
            {
                GameObject go = new GameObject($"Deco_{sp.name}");
                go.transform.SetParent(parent.transform, false);
                go.transform.localPosition = pos;
                go.transform.localScale = Vector3.one;

                GameObject visual = new GameObject("Visual");
                visual.transform.SetParent(go.transform, false);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localScale = FitSpriteScale(sp, 2.0f, 1.9f, scale);

                SpriteRenderer sr = visual.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = 3;

                var col = go.AddComponent<BoxCollider2D>();
                Vector2 worldSpriteSize = Vector2.Scale(sp.bounds.size, visual.transform.localScale);
                col.size = new Vector2(Mathf.Max(0.65f, worldSpriteSize.x * 0.78f), Mathf.Max(0.45f, worldSpriteSize.y * 0.34f));
                col.offset = new Vector2(0f, -worldSpriteSize.y * 0.22f);
            }
        }

        private static Vector3 FitSpriteScale(Sprite sprite, float maxWidth, float maxHeight, float multiplier = 1f)
        {
            if (sprite == null) return Vector3.one;
            Vector2 size = sprite.bounds.size;
            if (size.x <= 0.001f || size.y <= 0.001f) return Vector3.one * multiplier;
            float fit = Mathf.Min(maxWidth / size.x, maxHeight / size.y) * multiplier;
            return new Vector3(fit, fit, 1f);
        }

        private void BuildExitDoor(GameObject parent)
        {
            GameObject exitGO = new GameObject("Salida_Hacia_Villa");
            exitGO.transform.SetParent(parent.transform, false);
            exitGO.transform.position = new Vector3(0f, -5.2f, 0f);

            Sprite doorSprite = LoadSprite("Environment/Decorations/door_restaurant_double");
            if (doorSprite != null)
            {
                SpriteRenderer dsr = exitGO.AddComponent<SpriteRenderer>();
                dsr.sprite = doorSprite;
                exitGO.transform.localScale = FitSpriteScale(doorSprite, 2.4f, 3.0f);
                dsr.sortingOrder = 1;
            }

            var col = exitGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.5f, 1.2f);
            col.isTrigger = true;

            exitGO.AddComponent<ShopExitDoorTrigger>();

            // Letrero indicador de salida
            GameObject labelGO = new GameObject("Exit_Sign");
            labelGO.transform.SetParent(exitGO.transform, false);
            labelGO.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            TextMesh tm = labelGO.AddComponent<TextMesh>();
            tm.font = UIFontHelper.GetCozyFont();
            tm.text = "SALIDA\n[Volver a la Villa]";
            tm.characterSize = 0.016f;
            tm.fontSize = 22;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.95f, 0.85f, 0.65f, 1f);
            MeshRenderer mr = labelGO.GetComponent<MeshRenderer>();
            if (tm.font != null && tm.font.material != null) mr.material = tm.font.material;
            mr.sortingOrder = 20;
        }

        private void SpawnPlayerAndCamera()
        {
            EnsurePlayerObject();
            PosicionarJugadorEnInterior();
            ConfigurarCamaraActual();
        }

        private void EnsurePlayerObject()
        {
            playerObj = GameObject.FindWithTag("Player");
            if (playerObj == null)
            {
                playerObj = new GameObject("Player");
                playerObj.tag = "Player";
                playerObj.AddComponent<Rigidbody2D>();
                CapsuleCollider2D playerCollider = playerObj.AddComponent<CapsuleCollider2D>();
                playerCollider.size = new Vector2(0.6f, 0.8f);
                playerCollider.offset = new Vector2(0f, 0.4f);
                CharacterAppearanceController appearance = playerObj.AddComponent<CharacterAppearanceController>();

                string charId = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.SaveData?.selectedPlayerCharacterID : null);
                CharacterSO charSO = !string.IsNullOrEmpty(charId)
                    ? Resources.Load<CharacterSO>($"Characters/{charId}")
                    : null;
                if (charSO == null)
                {
                    CharacterSO[] allChars = Resources.LoadAll<CharacterSO>("Characters");
                    if (allChars != null && allChars.Length > 0) charSO = allChars[0];
                }
                if (charSO != null) appearance.ApplyCharacter(charSO, CharacterOutfit.ChefWhite);
                if (playerObj.GetComponent<PlayerController>() == null)
                    playerObj.AddComponent<PlayerController>();
            }

            Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.gravityScale = 0f;
                rb.freezeRotation = true;
                rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            }
            SpriteRenderer playerRenderer = playerObj.GetComponent<SpriteRenderer>();
            if (playerRenderer == null) playerRenderer = playerObj.AddComponent<SpriteRenderer>();
            playerRenderer.sortingOrder = 10;
            CharacterAppearanceController currentAppearance = playerObj.GetComponent<CharacterAppearanceController>();
            if (currentAppearance != null) currentAppearance.CalibrateWorldScale();
        }

        private void PosicionarJugadorEnInterior(Vector2? llegadaPxOverride = null)
        {
            if (playerObj == null) return;

            Vector3 posMundo;
            if (interiorDatosActivos != null)
            {
                Vector2 llegadaPx = llegadaPxOverride ?? new Vector2(interiorDatosActivos.entradaX, interiorDatosActivos.entradaY);
                posMundo = InteriorLocalConstructor.OrigenMundo(interiorDatosActivos) + new Vector3(
                    llegadaPx.x / InteriorLocalCatalogo.PxPorCasilla,
                    llegadaPx.y / InteriorLocalCatalogo.PxPorCasilla,
                    0f);

                if (playerObj.TryGetComponent<PlayerController>(out PlayerController pc))
                {
                    float anchoMundo = interiorDatosActivos.anchoPx / InteriorLocalCatalogo.PxPorCasilla;
                    float altoMundo = interiorDatosActivos.altoPx / InteriorLocalCatalogo.PxPorCasilla;
                    pc.FijarLimitesCaminata(new Vector2(-1f, -altoMundo - 1f), new Vector2(anchoMundo + 1f, 1f));
                }
            }
            else
            {
                posMundo = new Vector3(0f, -3.2f, 0f);
            }

            playerObj.transform.position = posMundo;
            Rigidbody2D rb = playerObj.GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = posMundo;
            }
        }

        private void ConfigurarCamaraActual()
        {
            if (playerObj == null) return;

            CameraController2D camCtrl = CameraController2D.Instance;
            mainCamera = camCtrl != null
                ? (camCtrl.targetCamera != null ? camCtrl.targetCamera : camCtrl.GetComponent<Camera>())
                : null;
            if (mainCamera == null) mainCamera = VillaDelChef.Core.MainCameraCache.Get();
            if (mainCamera == null)
            {
                GameObject cameraObject = new GameObject("Main Camera");
                cameraObject.tag = "MainCamera";
                mainCamera = cameraObject.AddComponent<Camera>();
                cameraObject.transform.position = new Vector3(0f, 0f, -10f);
            }

            CameraController2D shopCameraController = mainCamera.GetComponent<CameraController2D>();
            if (shopCameraController == null) shopCameraController = CameraController2D.Instance;
            if (shopCameraController == null) shopCameraController = mainCamera.gameObject.AddComponent<CameraController2D>();
            shopCameraController.targetCamera = mainCamera;

            if (interiorDatosActivos != null)
            {
                float anchoMundo = interiorDatosActivos.anchoPx / InteriorLocalCatalogo.PxPorCasilla;
                float altoMundo = interiorDatosActivos.altoPx / InteriorLocalCatalogo.PxPorCasilla;
                float zoom = Mathf.Min(altoMundo * 0.5f, 7.2f); // los salones grandes se recorren con la camara siguiendo al jugador
                mainCamera.orthographic = true;
                mainCamera.orthographicSize = zoom;
                shopCameraController.SetupInteriorCamera(new Vector2(0f, -altoMundo), new Vector2(anchoMundo, 0f), zoom);
                shopCameraController.followOffset = Vector2.zero;
            }
            else
            {
                mainCamera.orthographic = true;
                mainCamera.orthographicSize = 7.2f;
                shopCameraController.SetupInteriorCamera(new Vector2(-8.5f, -7.5f), new Vector2(8.5f, 7.5f), 7.2f);
                shopCameraController.followOffset = new Vector2(0f, 3.5f);
            }
            shopCameraController.SetTarget(playerObj.transform, true);
        }

        private void EnsureUIAndBanner()
        {
            GameObject canvasGO = new GameObject("ShopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.pixelPerfect = true;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600f, 900f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.matchWidthOrHeight = 0.5f;
            scaler.referencePixelsPerUnit = 100f;
            SuspendOtherCanvases(canvas);

            // Banner superior de nombre de tienda
            GameObject bannerGO = new GameObject("ShopTitleBanner", typeof(RectTransform), typeof(Image));
            bannerGO.transform.SetParent(canvas.transform, false);
            RectTransform brt = bannerGO.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 1f);
            brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.sizeDelta = new Vector2(560f, 62f);
            brt.anchoredPosition = new Vector2(0f, -20f);

            Image bImg = bannerGO.GetComponent<Image>();
            Sprite woodSprite = LoadSprite("UI/Panels/ui_wood_panel_9slice");
            if (woodSprite != null)
            {
                bImg.sprite = woodSprite;
                bImg.type = Image.Type.Sliced;
            }
            else
            {
                bImg.color = new Color(0.2f, 0.12f, 0.08f, 0.95f);
            }

            GameObject titleTextGO = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleTextGO.transform.SetParent(bannerGO.transform, false);
            RectTransform trt = titleTextGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Text titleTxt = titleTextGO.GetComponent<Text>();
            titleBannerText = titleTxt;
            titleTxt.text = $"🏪 {ObtenerNombreBannerActual().ToUpper()}";
            titleTxt.alignment = TextAnchor.MiddleCenter;
            UIFontHelper.ApplyCozyStyle(titleTxt, 22, new Color(0.98f, 0.94f, 0.85f), true);

            // Botón Salir en esquina superior izquierda
            GameObject exitBtnGO = new GameObject("ExitBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            exitBtnGO.transform.SetParent(canvas.transform, false);
            RectTransform ebrt = exitBtnGO.GetComponent<RectTransform>();
            ebrt.anchorMin = new Vector2(0f, 1f);
            ebrt.anchorMax = new Vector2(0f, 1f);
            ebrt.pivot = new Vector2(0f, 1f);
            ebrt.sizeDelta = new Vector2(170f, 52f);
            ebrt.anchoredPosition = new Vector2(25f, -25f);

            Button exitBtn = exitBtnGO.GetComponent<Button>();
            Image ebImg = exitBtnGO.GetComponent<Image>();
            Sprite btnSprite = LoadSprite("UI/Buttons/ui_button_secondary_9slice");
            if (btnSprite != null)
            {
                ebImg.sprite = btnSprite;
                ebImg.type = Image.Type.Sliced;
            }
            else
            {
                ebImg.color = new Color(0.45f, 0.25f, 0.15f, 0.95f);
            }

            GameObject exitTxtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            exitTxtGO.transform.SetParent(exitBtnGO.transform, false);
            RectTransform etrt = exitTxtGO.GetComponent<RectTransform>();
            etrt.anchorMin = Vector2.zero;
            etrt.anchorMax = Vector2.one;
            etrt.offsetMin = Vector2.zero;
            etrt.offsetMax = Vector2.zero;
            Text exitTxt = exitTxtGO.GetComponent<Text>();
            exitTxt.text = "⬅ Salir a Villa";
            exitTxt.alignment = TextAnchor.MiddleCenter;
            exitTxt.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(exitTxt, 16, Color.white, true);

            UIFontHelper.SetupButton(exitBtn);
            exitBtn.onClick.AddListener(() =>
            {
                if (VendorUI.Instance is var vendorUIRef && vendorUIRef != null) vendorUIRef.Close();
                if (MarketUI.Instance is var marketUIRef && marketUIRef != null) marketUIRef.Close();
                ShopTransitionManager.ExitShop();
            });

            // Monedas del jugador en esquina superior derecha
            GameObject coinsBadge = new GameObject("CoinsBadge", typeof(RectTransform), typeof(Image));
            coinsBadge.transform.SetParent(canvas.transform, false);
            RectTransform cbrt = coinsBadge.GetComponent<RectTransform>();
            cbrt.anchorMin = new Vector2(1f, 1f);
            cbrt.anchorMax = new Vector2(1f, 1f);
            cbrt.pivot = new Vector2(1f, 1f);
            cbrt.sizeDelta = new Vector2(180f, 52f);
            cbrt.anchoredPosition = new Vector2(-25f, -25f);

            Image cbImg = coinsBadge.GetComponent<Image>();
            if (woodSprite != null)
            {
                cbImg.sprite = woodSprite;
                cbImg.type = Image.Type.Sliced;
            }
            cbImg.color = new Color(0.18f, 0.12f, 0.08f, 0.95f);

            GameObject coinsTxtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            coinsTxtGO.transform.SetParent(coinsBadge.transform, false);
            RectTransform ctr = coinsTxtGO.GetComponent<RectTransform>();
            ctr.anchorMin = Vector2.zero;
            ctr.anchorMax = Vector2.one;
            ctr.offsetMin = new Vector2(10f, 0f);
            ctr.offsetMax = new Vector2(-10f, 0f);

            Text coinsTxt = coinsTxtGO.GetComponent<Text>();
            int currentCoins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            coinsTxt.text = $"🪙 {ChileanCurrency.Format(currentCoins)}";
            coinsTxt.alignment = TextAnchor.MiddleCenter;
            UIFontHelper.ApplyCozyStyle(coinsTxt, 18, new Color(1f, 0.88f, 0.4f), true);

            if (interiorDatosActivos == null)
            {
                EnsureVendorUI(canvas);
            }
        }

        private void EnsureVendorUI(Canvas canvas)
        {
            if (VendorUI.Instance != null)
            {
                VendorUI existing = VendorUI.Instance;
                existing.transform.SetParent(canvas.transform, false);
                RectTransform existingRect = existing.GetComponent<RectTransform>();
                if (existingRect != null)
                {
                    existingRect.anchorMin = new Vector2(0.5f, 0.5f);
                    existingRect.anchorMax = new Vector2(0.5f, 0.5f);
                    existingRect.anchoredPosition = Vector2.zero;
                    existingRect.sizeDelta = new Vector2(680f, 500f);
                }
                existing.panelRoot = existing.panelRoot != null ? existing.panelRoot : existing.gameObject;
                existing.EnsureLayoutIntegrity();
                existing.gameObject.SetActive(false);
                return;
            }

            if (VendorUI.Instance == null)
            {
                GameObject vModal = new GameObject("VendorModal_Runtime", typeof(RectTransform), typeof(Image), typeof(VendorUI));
                vModal.transform.SetParent(canvas.transform, false);
                RectTransform vRT = vModal.GetComponent<RectTransform>();
                vRT.anchorMin = new Vector2(0.5f, 0.5f);
                vRT.anchorMax = new Vector2(0.5f, 0.5f);
                vRT.sizeDelta = new Vector2(680f, 500f);

                Image img = vModal.GetComponent<Image>();
                Sprite woodPanel = LoadSprite("UI/Panels/ui_wood_panel_9slice");
                if (woodPanel != null)
                {
                    img.sprite = woodPanel;
                    img.type = Image.Type.Sliced;
                }
                img.color = new Color(0.18f, 0.14f, 0.12f, 0.98f);

                VendorUI vendorUI = vModal.GetComponent<VendorUI>();
                vendorUI.panelRoot = vModal;
                vendorUI.EnsureLayoutIntegrity();

                vModal.SetActive(false);
            }
        }

        public void OpenTrade()
        {
            npcID = NormalizeNpcID(npcID);
            NPCSO npcData = ResolveNpcData(npcID);

            if (VendorUI.Instance == null || npcData == null)
            {
                if (npcData == null)
                {
                    Debug.LogError($"[ShopInterior] No existe NPCSO para '{npcID}' al abrir la tienda.");
                }
                return;
            }

            if (merchantNpc == null || merchantNpc.npcData != npcData)
            {
                NPCController[] npcs = FindObjectsByType<NPCController>(FindObjectsInactive.Exclude);
                merchantNpc = System.Array.Find(npcs, n => n != null && n.npcData == npcData);
            }

            if (merchantNpc != null)
            {
                VendorUI.Instance.OpenForNPC(merchantNpc);
            }
        }

        private static NPCSO ResolveNpcData(string rawNpcId)
        {
            string normalizedNpcId = NormalizeNpcID(rawNpcId);
            NPCSO npcData = Resources.Load<NPCSO>($"NPC/{normalizedNpcId}");
            if (npcData != null) return npcData;

            NPCSO[] allNpcs = Resources.LoadAll<NPCSO>("NPC");
            if (allNpcs == null) return null;
            return System.Array.Find(allNpcs,
                n => n != null && string.Equals(NormalizeNpcID(n.npcID), normalizedNpcId,
                    System.StringComparison.OrdinalIgnoreCase));
        }

        private static string NormalizeNpcID(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return "npc_elena";
            id = id.Trim();
            return id.StartsWith("npc_", System.StringComparison.OrdinalIgnoreCase)
                ? id
                : "npc_" + id;
        }

        private static Sprite LoadSprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            string cleanNoExt = path.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase)
                ? path.Substring(0, path.Length - 4)
                : path;
            Sprite sp = Resources.Load<Sprite>(cleanNoExt);
#if UNITY_EDITOR
            if (sp == null)
            {
                string fullPath = path;
                if (!fullPath.StartsWith("Assets/"))
                {
                    fullPath = "Assets/_Projet/Art/" + fullPath;
                }
                if (!fullPath.EndsWith(".png", System.StringComparison.OrdinalIgnoreCase))
                {
                    fullPath += ".png";
                }
                sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
                if (sp == null && fullPath.Contains("/Art/"))
                {
                    // Fallback directo sin prefijo Art/ si ya venía incluido
                    string altPath = fullPath.Replace("Assets/_Projet/Art/Art/", "Assets/_Projet/Art/");
                    sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(altPath);
                }
            }
#endif
            return sp;
        }
    }

    /// <summary>
    /// Interacción al tocar el mostrador principal
    /// </summary>
    public class ShopCounterInteraction : MonoBehaviour, IInteractable
    {
        public ShopInteriorController controller;
        public string InteractionPrompt => "🏪 Atender en Mostrador\n[Tocar para Comprar]";
        public bool CanInteract => true;

        public void Interact()
        {
            if (controller != null) controller.OpenTrade();
        }
    }

    /// <summary>
    /// Disparador en la puerta de salida para regresar a la villa exterior
    /// </summary>
    public class ShopExitDoorTrigger : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "🚪 Salir a la Villa\n[Tocar]";
        public bool CanInteract => true;

        public void Interact()
        {
            if (VendorUI.Instance is var vendorUIRef && vendorUIRef != null) vendorUIRef.Close();
            if (MarketUI.Instance is var marketUIRef && marketUIRef != null) marketUIRef.Close();
            ShopTransitionManager.ExitShop();
        }

        private void OnTriggerEnter2D(Collider2D col)
        {
            if (col != null && col.CompareTag("Player"))
            {
                Interact();
            }
        }
    }
}
