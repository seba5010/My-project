using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Crafting;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Farming;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;
using VillaDelChef.Environment;

namespace VillaDelChef.Core
{
    public class RestaurantBootstrap : MonoBehaviour
    {
        [Header("Auto-Setup Configuration")]
        public bool buildMVPLayoutOnStart = true;

        [Header("Development & Fallback Settings")]
        [Tooltip("If TRUE, will override loaded Resources with procedural MVP test data (DEVELOPMENT ONLY). Keep FALSE in production builds.")]
        public bool useDevelopmentFallbackData = false;

        [Header("Scene Authorship")]
        [Tooltip("Mantiene en Play Mode las posiciones y la visibilidad guardadas en la escena. Desactivar solo para migrar escenas legacy.")]
        public bool respectAuthoredWorldLayout = true;

        private void Start()
        {
            if (buildMVPLayoutOnStart)
            {
                SetupMVP();
            }
        }

        public static bool IsCityScene()
        {
            string active = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            return VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(active);
        }

        /// <summary>
        /// Si el jugador quedo guardado o posicionado dentro de un muro/fachada solida en la ciudad,
        /// lo reubica en la posicion libre mas cercana sin colisionadores solidos.
        /// Si se indica, tambien evita dejar al jugador sobre la calzada.
        /// </summary>
        public static bool RelocatePlayerIfInsideSolidWall(GameObject playerObj, float playerRadius = 0.35f, bool evitarCalzada = false)
        {
            if (playerObj == null) return false;
            Vector2 origin = playerObj.transform.position;
            bool enCiudad = VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(
                UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            bool dentroDeMuro = IsBlockedBySolidCollider(origin, playerRadius);
            bool sobreCalzada = evitarCalzada && enCiudad && VillaDelChef.URBAN.RedVialCiudad.EstaEnCalzada(origin);
            if (!dentroDeMuro && !sobreCalzada) return false;

            const float step = 0.5f;
            const int maxSteps = 24;
            for (int r = 1; r <= maxSteps; r++)
            {
                float dist = r * step;
                // Primero probar en cruz cardinal (N/S/E/O) y luego en anillo
                for (int angleIdx = 0; angleIdx < 16; angleIdx++)
                {
                    float rad = angleIdx * (Mathf.PI * 2f / 16f);
                    Vector2 candidate = origin + new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * dist;
                    if (enCiudad)
                    {
                        RectInt lim = VillaDelChef.URBAN.CiudadSecciones.LimitesCentro;
                        if (candidate.x < lim.xMin + 0.5f || candidate.x >= lim.xMax - 0.5f ||
                            candidate.y < lim.yMin + 0.5f || candidate.y >= lim.yMax - 0.5f)
                            continue;
                        if (VillaDelChef.URBAN.RedVialCiudad.EstaEnCalzada(candidate))
                            continue;
                    }

                    if (!IsBlockedBySolidCollider(candidate, playerRadius))
                    {
                        Vector3 newPos = new Vector3(candidate.x, candidate.y, playerObj.transform.position.z);
                        playerObj.transform.position = newPos;
                        var rb2d = playerObj.GetComponent<Rigidbody2D>();
                        if (rb2d != null)
                        {
                            rb2d.position = candidate;
                            rb2d.linearVelocity = Vector2.zero;
                        }
                        Debug.Log($"[RestaurantBootstrap] Jugador reubicado desde punto invalido ({origin.x:F2}, {origin.y:F2}) a vereda libre ({candidate.x:F2}, {candidate.y:F2}).");
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool IsBlockedBySolidCollider(Vector2 point, float radius)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll(point, radius);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i];
                if (col == null || !col.enabled || col.isTrigger) continue;
                if (col.gameObject.CompareTag("Player")) continue;
                return true;
            }
            return false;
        }

        /// <summary>
        /// Restaura la posición exterior del jugador al entrar o volver a 05_Vicuna (o al regresar de una tienda).
        /// </summary>
        public static bool RestorePlayerExteriorPosition(GameObject playerObj)
        {
            if (playerObj == null) return false;
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (!VillaDelChef.NPC.ShopTransitionManager.ConsumePendingSpawnPosition(activeScene, out Vector3 targetPos))
            {
                return false;
            }

            playerObj.transform.position = targetPos;
            var rb2d = playerObj.GetComponent<Rigidbody2D>();
            if (rb2d != null)
            {
                rb2d.position = targetPos;
                rb2d.linearVelocity = Vector2.zero;
            }
            RelocatePlayerIfInsideSolidWall(playerObj, evitarCalzada: true);
            if (CameraController2D.Instance != null)
            {
                CameraController2D.Instance.SetTarget(playerObj.transform, snapImmediately: true);
            }
            return true;
        }

        public void SetupMVP()
        {
            bool inCity = IsCityScene();
            if (inCity)
            {
                SuspendResidualRestaurantCustomers();
            }
            EnsureCoreManagers();
            EnsureCampaignSystem();
            if (!inCity)
            {
                CreateDefaultDataAndObjects();
                // COCINA_FUNCIONES: instala por código las mini funciones de los props
                // decorativos de cocina (especiero, plantas, papelera y carrito).
                KitchenPropFunctionsInstaller.InstallAll();
            }
            EnsurePlayerAvatarAndHelper();
            if (!inCity)
            {
                EnsureRestaurantCashRegister();
            }
            SanitizeAllButtons();
            if (!inCity)
            {
                EnsureMiracleHUDButton();
                DayStatsTracker.Initialize();
                EnsureDaySummaryUI();
                ReputationMilestones.Initialize();
            }
        }

        /// <summary>
        /// D20: Garantiza que ningún CustomerController que sobrevivió vía ObjectPoolManager (DontDestroyOnLoad)
        /// quede activo ni visible al cargar 05_Vicuna.
        /// </summary>
        public static void SuspendResidualRestaurantCustomers()
        {
            CustomerController[] residual = Object.FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude);
            if (residual == null || residual.Length == 0) return;

            for (int i = 0; i < residual.Length; i++)
            {
                CustomerController customer = residual[i];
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

        /// <summary>Centro de la caja respecto del centro de la casilla del mesón (32 px por unidad).</summary>
        public static readonly Vector3 CashRegisterOnDesk = new Vector3(-0.40625f, 1.0f, 0f);

        /// <summary>
        /// Asegura la presencia física de la Caja Registradora oficial en su mesón del comedor
        /// (Regla R22), garantizando el equipamiento completo de cobranza en el servicio gastronómico.
        /// </summary>
        public static void EnsureRestaurantCashRegister()
        {
            DeliveryCounter counter = Object.FindAnyObjectByType<DeliveryCounter>();
            if (counter == null)
            {
                GameObject counterGO = GameObject.Find("DeliveryCounter");
                if (counterGO != null) counter = counterGO.GetComponent<DeliveryCounter>();
            }

            // La caja vive en su mesón del comedor. Mientras no exista, se apoya en el despacho.
            var build = VillaDelChef.Building.BuildManager.Instance;
            var desk = build != null ? build.activeFurniture.Find(o =>
                VillaDelChef.Building.BuildManager.IsCashDesk(o) && !o.IsBeingDestroyed) : null;
            Transform owner = desk != null ? desk.transform : counter != null ? counter.transform : null;

            if (owner != null)
            {
                const string registerName = "Caja_Registradora_Restaurante";
                Transform existingReg = owner.Find(registerName);
                if (existingReg == null && desk != null && counter != null)
                {
                    existingReg = counter.transform.Find(registerName);
                    if (existingReg != null) existingReg.SetParent(owner, false);
                }
                // Centro del sprite: sobre la cubierta del mesón, o en el borde frontal del acero.
                Vector3 place = desk != null ? CashRegisterOnDesk : new Vector3(-2.4f, 1.0f, 0f);
                if (existingReg != null) existingReg.localPosition = place;
                else
                {
                    GameObject regGO = new GameObject(registerName);
                    regGO.transform.SetParent(owner, false);
                    regGO.transform.localPosition = place;
                    // Imagen de 32 px a 16 por unidad: a la mitad queda a la misma escala que los muebles.
                    regGO.transform.localScale = new Vector3(0.5f, 0.5f, 1f);

                    SpriteRenderer sr = regGO.AddComponent<SpriteRenderer>();
                    Sprite regSprite = Resources.Load<Sprite>("Furniture/prop_caja_registradora");
#if UNITY_EDITOR
                    if (regSprite == null)
                    {
                        regSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Decorations/prop_caja_registradora.png");
                    }
#endif
                    sr.sprite = regSprite;
                    sr.sortingOrder = 12; // sobre el mesón (10) y bajo los personajes que pasan delante
                    regGO.AddComponent<VillaDelChef.Economy.RestaurantPayments>();
                }
            }
        }


        /// <summary>
        /// Sanea y asegura la interactividad y listeners de todos los botones de la interfaz del restaurante.
        /// Garantiza que targetGraphic esté asignado con raycastTarget = true, que los textos hijos
        /// tengan raycastTarget = false, y que los botones de cierre tengan sus listeners funcionales.
        /// </summary>
        public static void SanitizeAllButtons()
        {
            Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include);
            foreach (Button b in buttons)
            {
                if (b == null) continue;

                // 1. Asegurar targetGraphic y raycastTarget
                if (b.targetGraphic == null)
                {
                    b.targetGraphic = (b.GetComponent<Graphic>() is var graphicRef && graphicRef != null ? graphicRef : b.GetComponentInChildren<Graphic>(true));
                }
                if (b.targetGraphic != null)
                {
                    b.targetGraphic.raycastTarget = true;
                }
                b.interactable = true;

                // 2. Apagar raycasts en textos e iconos hijos que interceptan clics
                Graphic mainGraphic = b.targetGraphic;
                foreach (Graphic g in b.GetComponentsInChildren<Graphic>(true))
                {
                    if (g != mainGraphic)
                    {
                        g.raycastTarget = false;
                    }
                }

                // 3. Si es un botón de cerrar (CloseBtn) sin listeners, asegurar listener de cierre en su panel contenedor
                if (b.name == "CloseBtn")
                {
                    Transform modalParent = b.transform.parent;
                    while (modalParent != null && !modalParent.name.EndsWith("Modal") && !modalParent.name.EndsWith("Panel") && !modalParent.name.EndsWith("Root"))
                    {
                        modalParent = modalParent.parent;
                    }
                    if (modalParent != null && modalParent.gameObject != null)
                    {
                        GameObject targetToClose = modalParent.gameObject;
                        b.onClick.AddListener(() => targetToClose.SetActive(false));
                    }
                }
            }

            // Desactivar raycastTarget en el fondo TopBar para no bloquear botones
            GameObject topBar = GameObject.Find("TopBar");
            if (topBar != null)
            {
                Image tbImg = topBar.GetComponent<Image>();
                if (tbImg != null) tbImg.raycastTarget = false;
            }
        }

        /// <summary>
        /// Inicializa el sistema de campaña y los 24 capítulos narrativos (CH01-CH24).
        /// - CampaignContractManager: carga Resources/CampaignContracts/Default y gestiona el estado.
        /// - ChaptersInitializer: instancia y arranca cada capítulo con su Initialize().
        /// Ambos sobreviven entre escenas (DontDestroyOnLoad) y son idempotentes.
        /// </summary>
        private void EnsureCampaignSystem()
        {
            // Contrato de campaña (CH01-CH12 canónicos)
            if (FindAnyObjectByType<VillaDelChef.Narrative.CampaignContractManager>() == null)
            {
                GameObject contractGO = new GameObject("CampaignContractManager");
                contractGO.AddComponent<VillaDelChef.Narrative.CampaignContractManager>();
                DontDestroyOnLoad(contractGO);
            }

            // Puente de eventos reales del juego -> bus narrativo (debe existir antes de los capítulos)
            if (FindAnyObjectByType<VillaDelChef.Narrative.ChapterEventBridge>() == null)
            {
                GameObject bridgeGO = new GameObject("ChapterEventBridge");
                bridgeGO.AddComponent<VillaDelChef.Narrative.ChapterEventBridge>();
                DontDestroyOnLoad(bridgeGO);
            }

            // Los capítulos narrativos (CH01-CH24). El prototipo se integró al proyecto principal:
            // compilan sin flags, se inicializan aquí y persisten su estado en SaveData v14.
            if (FindAnyObjectByType<VillaDelChef.Narrative.Chapters.ChaptersInitializer>() == null)
            {
                GameObject chaptersGO = new GameObject("ChaptersInitializer");
                chaptersGO.AddComponent<VillaDelChef.Narrative.Chapters.ChaptersInitializer>();
                DontDestroyOnLoad(chaptersGO);
            }

            // Servicios Narrativos y Memoria (VDC-ATR-011, VDC-ATR-012, VDC-ATR-013)
            if (FindAnyObjectByType<VillaDelChef.StoryEpisodes.StoryEpisodeService>(FindObjectsInactive.Include) == null)
            {
                var episodesGO = new GameObject("StoryEpisodeService");
                episodesGO.AddComponent<VillaDelChef.StoryEpisodes.StoryEpisodeService>();
                DontDestroyOnLoad(episodesGO);
            }
            if (FindAnyObjectByType<VillaDelChef.StoryEpisodes.RecuerdosService>(FindObjectsInactive.Include) == null)
            {
                var recuerdosGO = new GameObject("RecuerdosService");
                recuerdosGO.AddComponent<VillaDelChef.StoryEpisodes.RecuerdosService>();
                DontDestroyOnLoad(recuerdosGO);
            }
            if (FindAnyObjectByType<VillaDelChef.Narrative.NotebookService>() == null)
            {
                var nbGO = new GameObject("NotebookService");
                nbGO.AddComponent<VillaDelChef.Narrative.NotebookService>();
                DontDestroyOnLoad(nbGO);
            }
            if (FindAnyObjectByType<VillaDelChef.Narrative.CustomerMomentService>() == null)
            {
                var cmGO = new GameObject("CustomerMomentService");
                cmGO.AddComponent<VillaDelChef.Narrative.CustomerMomentService>();
                DontDestroyOnLoad(cmGO);
            }
            if (FindAnyObjectByType<VillaDelChef.Narrative.AlbumService>() == null)
            {
                var alGO = new GameObject("AlbumService");
                alGO.AddComponent<VillaDelChef.Narrative.AlbumService>();
                DontDestroyOnLoad(alGO);
            }
            if (FindAnyObjectByType<VillaDelChef.Narrative.VillageMessageService>() == null)
            {
                var vmGO = new GameObject("VillageMessageService");
                vmGO.AddComponent<VillaDelChef.Narrative.VillageMessageService>();
                DontDestroyOnLoad(vmGO);
            }
            if (FindAnyObjectByType<VillaDelChef.Narrative.V8.V8HelperComments>() == null)
            {
                var hcGO = new GameObject("V8HelperComments");
                hcGO.AddComponent<VillaDelChef.Narrative.V8.V8HelperComments>();
                DontDestroyOnLoad(hcGO);
            }

            // Servicios Culinarios, Operacionales y Temporadas (VDC-ATR-019, VDC-ATR-021, VDC-ATR-028)
            if (FindAnyObjectByType<VillaDelChef.Restaurant.ChefSpecialService>() == null)
            {
                var csGO = new GameObject("ChefSpecialService");
                csGO.AddComponent<VillaDelChef.Restaurant.ChefSpecialService>();
                DontDestroyOnLoad(csGO);
            }
            if (FindAnyObjectByType<VillaDelChef.Cooking.MiseEnPlacePlanner>() == null)
            {
                var mepGO = new GameObject("MiseEnPlacePlanner");
                mepGO.AddComponent<VillaDelChef.Cooking.MiseEnPlacePlanner>();
                DontDestroyOnLoad(mepGO);
            }
            if (FindAnyObjectByType<VillaDelChef.Managers.SeasonManager>() == null)
            {
                var smGO = new GameObject("SeasonManager");
                smGO.AddComponent<VillaDelChef.Managers.SeasonManager>();
                DontDestroyOnLoad(smGO);
            }
        }

        private void EnsureCoreManagers()
        {
            if (SaveManager.ExistingInstance == null && FindAnyObjectByType<SaveManager>() == null)
            {
                new GameObject("SaveManager").AddComponent<SaveManager>();
            }
            // AFINIDAD_ROMANCE: asegurar el servicio de afinidad de personajes (singleton persistente).
            if (FindAnyObjectByType<CharacterAffinityService>() == null)
            {
                var afObj = new GameObject("CharacterAffinityService");
                afObj.AddComponent<CharacterAffinityService>();
                DontDestroyOnLoad(afObj);
            }
            if (ObjectPoolManager.Instance == null && FindAnyObjectByType<ObjectPoolManager>() == null)
            {
                new GameObject("ObjectPoolManager").AddComponent<ObjectPoolManager>();
            }
            if (VillaDelChef.UI.FloatingTextManager.Instance == null && FindAnyObjectByType<VillaDelChef.UI.FloatingTextManager>() == null)
            {
                new GameObject("FloatingTextManager").AddComponent<VillaDelChef.UI.FloatingTextManager>();
            }
            bool inCity = IsCityScene();
            if (!inCity && GridManager.Instance == null && FindAnyObjectByType<GridManager>() == null)
            {
                var gmObj = new GameObject("GridManager");
                gmObj.AddComponent<GridManager>();
            }
            if (!inCity && BuildManager.Instance == null && FindAnyObjectByType<BuildManager>() == null)
            {
                var bmObj = new GameObject("BuildManager");
                bmObj.AddComponent<BuildManager>();
            }
            if (EconomyManager.Instance == null && FindAnyObjectByType<EconomyManager>() == null)
            {
                var emObj = new GameObject("EconomyManager");
                emObj.AddComponent<EconomyManager>();
            }
            if (ProgressionManager.Instance == null && FindAnyObjectByType<ProgressionManager>() == null)
            {
                var pmObj = new GameObject("ProgressionManager");
                pmObj.AddComponent<ProgressionManager>();
            }
            if (InventoryManager.Instance == null && FindAnyObjectByType<InventoryManager>() == null)
            {
                var imObj = new GameObject("InventoryManager");
                imObj.AddComponent<InventoryManager>();
            }
            if (RecipeManager.Instance == null && FindAnyObjectByType<RecipeManager>() == null)
            {
                var rmObj = new GameObject("RecipeManager");
                rmObj.AddComponent<RecipeManager>();
            }
            if (RecipeMasteryManager.Instance == null && FindAnyObjectByType<RecipeMasteryManager>() == null)
            {
                var rmmObj = new GameObject("RecipeMasteryManager");
                rmmObj.AddComponent<RecipeMasteryManager>();
            }
            if (!inCity && FarmingManager.Instance == null && FindAnyObjectByType<FarmingManager>() == null)
            {
                var fmObj = new GameObject("FarmingManager");
                fmObj.AddComponent<FarmingManager>();
            }
            if (!inCity && CustomerManager.Instance == null && FindAnyObjectByType<CustomerManager>() == null)
            {
                var cmObj = new GameObject("CustomerManager");
                cmObj.AddComponent<CustomerManager>();
            }
            if (!inCity && WorkerManager.Instance == null && FindAnyObjectByType<WorkerManager>() == null)
            {
                var wmObj = new GameObject("WorkerManager");
                wmObj.AddComponent<WorkerManager>();
            }
            if (QuestManager.Instance == null && FindAnyObjectByType<QuestManager>() == null)
            {
                var qmObj = new GameObject("QuestManager");
                qmObj.AddComponent<QuestManager>();
            }
            if (UnityEngine.EventSystems.EventSystem.current == null && FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            }
            if (TouchInputManager.Instance == null && FindAnyObjectByType<TouchInputManager>() == null)
            {
                var timObj = new GameObject("TouchInputManager");
                timObj.AddComponent<TouchInputManager>();
            }
            if (TutorialManager.Instance == null && FindAnyObjectByType<TutorialManager>() == null)
            {
                var tmObj = new GameObject("TutorialManager");
                tmObj.AddComponent<TutorialManager>();
            }
            if (FindAnyObjectByType<VillaDelChef.Managers.MiracleManager>() == null)
            {
                // L3-07: el gestor de Milagros nunca se instanciaba; sin él no había efectos ni desbloqueos.
                new GameObject("MiracleManager").AddComponent<VillaDelChef.Managers.MiracleManager>();
            }
            if (FindAnyObjectByType<VillaDelChef.Managers.FrenzyManager>() == null)
            {
                var fzObj = new GameObject("FrenzyManager");
                fzObj.AddComponent<VillaDelChef.Managers.FrenzyManager>();
            }
            if (FindAnyObjectByType<VillaDelChef.UI.FrenzyUI>() == null)
            {
                var fzUIObj = new GameObject("FrenzyUI");
                fzUIObj.AddComponent<VillaDelChef.UI.FrenzyUI>();
            }
            if (FindAnyObjectByType<VillaDelChef.Managers.PreservationManager>() == null)
            {
                var pmObj = new GameObject("PreservationManager");
                pmObj.AddComponent<VillaDelChef.Managers.PreservationManager>();
            }
            if (FindAnyObjectByType<VillaDelChef.UI.PreservationUI>() == null)
            {
                var pUIObj = new GameObject("PreservationUI");
                pUIObj.AddComponent<VillaDelChef.UI.PreservationUI>();
            }
            if (FindAnyObjectByType<VillaDelChef.UI.MicrowaveUI>() == null)
            {
                var mUIObj = new GameObject("MicrowaveUI");
                mUIObj.AddComponent<VillaDelChef.UI.MicrowaveUI>();
            }
            if (FindAnyObjectByType<VillaDelChef.Managers.WorldClockManager>() == null)
            {
                var wcObj = new GameObject("WorldClockManager");
                wcObj.AddComponent<VillaDelChef.Managers.WorldClockManager>();
            }

            // Ensure DialogueManager for merchant narrative system (Phase 1-2)
            if (FindAnyObjectByType<VillaDelChef.Characters.DialogueManager>() == null)
            {
                var dlgObj = new GameObject("DialogueManager");
                dlgObj.AddComponent<VillaDelChef.Characters.DialogueManager>();
            }

            // Ensure camera has CameraController2D
            Camera mainCam = MainCameraCache.Get();
            if (mainCam != null && mainCam.GetComponent<CameraController2D>() == null)
            {
                mainCam.gameObject.AddComponent<CameraController2D>();
            }

            if (!inCity && CraftingManager.Instance == null && FindAnyObjectByType<CraftingManager>() == null)
            {
                var cmObj = new GameObject("CraftingManager");
                cmObj.AddComponent<CraftingManager>();
            }

            if (inCity && FindAnyObjectByType<VillaDelChef.URBAN.VicunaCityWorldManager>() == null)
            {
                var cityObj = new GameObject("[City_Vicuna_World]");
                var cityManager = cityObj.AddComponent<VillaDelChef.URBAN.VicunaCityWorldManager>();
                cityManager.plazaOnly = true;
                cityManager.build45POIMap = false;
            }

            if (ExpansionManager.Instance == null && FindAnyObjectByType<ExpansionManager>() == null)
            {
                var expObj = new GameObject("ExpansionManager");
                expObj.AddComponent<ExpansionManager>();
            }

            if (RestaurantOperatingManager.Instance == null && FindAnyObjectByType<RestaurantOperatingManager>() == null)
            {
                var romObj = new GameObject("RestaurantOperatingManager");
                romObj.AddComponent<RestaurantOperatingManager>();
            }

            // El gestor puede crearse en Start, después de sceneLoaded.
            var summaryService = ShiftSummaryService.Instance;
            if (summaryService == null)
            {
                var summaryObj = new GameObject("ShiftSummaryService");
                summaryObj.AddComponent<ShiftSummaryService>();
            }
            else summaryService.AttachOperatingManager();

            if (FindAnyObjectByType<VillaDelChef.Environment.DayNightVisualController>() == null)
            {
                var dnObj = new GameObject("DayNightVisualController");
                dnObj.AddComponent<VillaDelChef.Environment.DayNightVisualController>();
            }

            if (!inCity && FindAnyObjectByType<VillaDelChef.Restaurant.TableNumberingService>() == null)
            {
                var tnsObj = new GameObject("TableNumberingService");
                tnsObj.AddComponent<VillaDelChef.Restaurant.TableNumberingService>();
            }

            EnsureHUDIfMissing();
            EnsureVendorUI();
            EnsureCraftingUI();
            EnsureExpansionUI();
            EnsureCropSelectionUI();
            EnsureDayNightClockUI();
            EnsureCookStationUI();
            EnsurePhoneUI();
            EnsureTutorialUI();
            EnsureStoryCampaignUI();
            EnsureQuestHUDTrackerAndDialogue();
        }

        private void EnsureQuestHUDTrackerAndDialogue()
        {
            Canvas canvas = GetScreenCanvas();
            if (canvas == null) return;
            if (VillaDelChef.UI.QuestHUDTrackerUI.Instance == null)
            {
                var qGO = new GameObject("QuestHUDTrackerUI_Runtime", typeof(RectTransform), typeof(VillaDelChef.UI.QuestHUDTrackerUI));
                qGO.transform.SetParent(canvas.transform, false);
            }
            if (VillaDelChef.UI.NPCConversationDialogueUI.Instance == null)
            {
                var dGO = new GameObject("NPCConversationDialogueUI_Runtime", typeof(RectTransform), typeof(VillaDelChef.UI.NPCConversationDialogueUI));
                dGO.transform.SetParent(canvas.transform, false);
            }
        }

        private void EnsureStoryCampaignUI()
        {
            if (VillaDelChef.UI.StoryCampaignUI.Instance != null) return;
            Canvas canvas = GetScreenCanvas();
            if (canvas == null) return;
            GameObject storyGO = new GameObject("StoryCampaignUI_Runtime", typeof(RectTransform), typeof(VillaDelChef.UI.StoryCampaignUI));
            storyGO.transform.SetParent(canvas.transform, false);
            RectTransform storyRect = storyGO.GetComponent<RectTransform>();
            storyRect.anchorMin = Vector2.zero;
            storyRect.anchorMax = Vector2.one;
            storyRect.offsetMin = Vector2.zero;
            storyRect.offsetMax = Vector2.zero;
        }

        private void EnsurePhoneUI()
        {
            VillaDelChef.UI.PhoneUIController.EnsureInstalled();
        }

        /// <summary>
        /// L3-07: botón compacto de Milagro abajo a la izquierda del Canvas de pantalla.
        /// En móvil sube por encima del joystick virtual (R28). Se oculta solo si no hay milagros desbloqueados.
        /// </summary>
        private void EnsureMiracleHUDButton()
        {
            if (FindAnyObjectByType<MiracleHUDButton>(FindObjectsInactive.Include) != null) return;

            Canvas canvas = GetScreenCanvas();
            if (canvas == null)
            {
                Debug.LogWarning("[RestaurantBootstrap] Sin Canvas de pantalla; no se crea el botón de Milagro.");
                return;
            }

            bool mobile = MobileTouchControlsUI.IsMobilePlatform();
            var btnGO = new GameObject("MiracleHUDButton", typeof(RectTransform), typeof(CanvasGroup), typeof(Image), typeof(Button));
            btnGO.transform.SetParent(canvas.transform, false);

            var rt = btnGO.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.zero;
            rt.pivot = Vector2.zero;
            rt.anchoredPosition = mobile
                ? new Vector2(MiracleHUDButton.DefaultAnchoredX, MiracleHUDButton.MobileAnchoredY)
                : new Vector2(MiracleHUDButton.DefaultAnchoredX, MiracleHUDButton.DesktopAnchoredY);
            rt.sizeDelta = new Vector2(190f, 64f);

            var bg = btnGO.GetComponent<Image>();
            Sprite woodSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
            if (woodSprite != null)
            {
                bg.sprite = woodSprite;
                bg.type = Image.Type.Sliced;
            }
            bg.color = Color.white;
            bg.raycastTarget = true;

            var iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
            iconGO.transform.SetParent(btnGO.transform, false);
            var iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0f, 0.5f);
            iconRT.anchorMax = new Vector2(0f, 0.5f);
            iconRT.pivot = new Vector2(0f, 0.5f);
            iconRT.anchoredPosition = new Vector2(8f, 0f);
            iconRT.sizeDelta = new Vector2(44f, 44f);
            var icon = iconGO.GetComponent<Image>();
            icon.raycastTarget = false;
            icon.preserveAspect = true;
            icon.enabled = false;

            var captionGO = new GameObject("Caption", typeof(RectTransform), typeof(Text));
            captionGO.transform.SetParent(btnGO.transform, false);
            var captionRT = captionGO.GetComponent<RectTransform>();
            captionRT.anchorMin = new Vector2(0f, 1f);
            captionRT.anchorMax = new Vector2(1f, 1f);
            captionRT.pivot = new Vector2(0f, 1f);
            captionRT.offsetMin = new Vector2(58f, -22f);
            captionRT.offsetMax = new Vector2(-8f, -4f);
            var caption = captionGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(caption, MiracleHUDButton.MinFontSize, new Color(1.00f, 0.84f, 0.36f, 1f), false);
            caption.text = "MILAGRO";
            caption.alignment = TextAnchor.MiddleLeft;
            caption.raycastTarget = false;

            var textGO = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textGO.transform.SetParent(btnGO.transform, false);
            var textRT = textGO.GetComponent<RectTransform>();
            textRT.anchorMin = Vector2.zero;
            textRT.anchorMax = Vector2.one;
            textRT.offsetMin = new Vector2(58f, 6f);
            textRT.offsetMax = new Vector2(-8f, -22f);
            var label = textGO.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(label, 15, UIDesignTheme.ColorTextLight, false);
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;

            var hudButton = btnGO.AddComponent<MiracleHUDButton>();
            hudButton.buttonImage = bg;
            hudButton.iconImage = icon;
            hudButton.captionText = caption;
            hudButton.buttonText = label;
            hudButton.button = btnGO.GetComponent<Button>();
            hudButton.EnsureWoodAndGoldStyle();
            hudButton.button.onClick.RemoveListener(hudButton.TryActivate);
            hudButton.button.onClick.AddListener(hudButton.TryActivate);
            hudButton.RefreshStateFromManager();
        }

        /// <summary>
        /// VDC-L3-03: Asegura la presencia del panel inferior de resumen del día al cerrar el restaurante.
        /// </summary>
        private void EnsureDaySummaryUI()
        {
            if (FindAnyObjectByType<DaySummaryUI>(FindObjectsInactive.Include) != null) return;

            Canvas canvas = GetScreenCanvas();
            if (canvas == null)
            {
                canvas = UICanvasHelper.GetModalOverlayCanvas();
            }
            if (canvas == null) return;

            GameObject summaryGO = new GameObject("DaySummaryUI", typeof(RectTransform));
            summaryGO.transform.SetParent(canvas.transform, false);
            DaySummaryUI summaryUI = summaryGO.AddComponent<DaySummaryUI>();
            summaryUI.EnsureUI();
            if (RestaurantOperatingManager.Instance != null)
            {
                summaryUI.AttachOperatingManager(RestaurantOperatingManager.Instance);
            }
        }

        public static Canvas GetScreenCanvas()
        {
            Canvas result = null;
            if (VillaDelChef.UI.HUDController.Instance != null)
            {
                Canvas c = VillaDelChef.UI.HUDController.Instance.GetComponentInParent<Canvas>();
                if (c != null && c.renderMode != RenderMode.WorldSpace) result = c;
            }

            if (result == null)
            {
                Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude);
                foreach (var c in canvases)
                {
                    if (c != null && c.renderMode != RenderMode.WorldSpace && !c.name.Contains("World"))
                    {
                        result = c;
                        break;
                    }
                }

                if (result == null)
                {
                    foreach (var c in canvases)
                    {
                        if (c != null && !c.name.Contains("World"))
                        {
                            result = c;
                            break;
                        }
                    }
                }

                if (result == null && canvases.Length > 0) result = canvases[0];
            }

            if (result != null && result.renderMode == RenderMode.ScreenSpaceCamera && result.worldCamera == null)
            {
                Camera fallbackCam = MainCameraCache.Get();
                result.worldCamera = fallbackCam != null ? fallbackCam : Object.FindAnyObjectByType<Camera>();
                result.planeDistance = 10f;
                result.sortingOrder = VillaDelChef.UI.KitchenStationView.HudSortingOrder;
            }

            return result;
        }

        private void EnsureCookStationUI()
        {
            if (VillaDelChef.UI.CookStationUI.Instance == null)
            {
                Canvas canvas = GetScreenCanvas();
                if (canvas != null)
                {
                    GameObject cookGO = new GameObject("CookStationUI_Runtime", typeof(RectTransform), typeof(VillaDelChef.UI.CookStationUI));
                    cookGO.transform.SetParent(canvas.transform, false);
                }
            }
            if (VillaDelChef.UI.CookStationUI.Instance is var cookStationUIRef && cookStationUIRef != null) cookStationUIRef.EnsureLayoutIntegrity();
            if (VillaDelChef.UI.CookStationUI.Instance is var cookStationUIRef2 && cookStationUIRef2 != null) cookStationUIRef2.Close();
        }

        private void EnsureDayNightClockUI()
        {
            if (VillaDelChef.UI.DayNightClockUI.Instance == null)
            {
                Transform targetParent = VillaDelChef.UI.DayNightClockUI.FindBestParent();

                if (targetParent != null)
                {
                    GameObject clockGO = new GameObject("ClockWidget_TopRight", typeof(RectTransform), typeof(VillaDelChef.UI.DayNightClockUI));
                    clockGO.transform.SetParent(targetParent, false);
                    var clockUI = clockGO.GetComponent<VillaDelChef.UI.DayNightClockUI>();
                    clockUI.EnsureLayoutIntegrity();
                }
            }
            else
            {
                VillaDelChef.UI.DayNightClockUI.Instance.EnsureCorrectParent();
                VillaDelChef.UI.DayNightClockUI.Instance.EnsureLayoutIntegrity();
            }
        }

        private void EnsurePlayerAvatarAndHelper()
        {
            // 1. Protagonista (Player Avatar)
            // Se lee estrictamente la identidad elegida por el jugador desde SaveData.
            // NUNCA hardcodear un personaje fijo (Regla Oficial de Elenco Social Dinámico).
            string playerCharID = "";
            CharacterOutfit playerOutfit = CharacterOutfit.ChefBlack;

            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                var save = SaveManager.Instance.SaveData;
                if (!string.IsNullOrEmpty(save.selectedPlayerCharacterID))
                {
                    playerCharID = save.selectedPlayerCharacterID;
                }
                playerOutfit = save.selectedChefOutfit;
            }

            GameObject playerObj = (GameObject.Find("PlayerAvatar") is var gameObjectRef && gameObjectRef != null ? gameObjectRef : (GameObject.Find("PlayerAvatar_Chef") is var gameObjectRef3 && gameObjectRef3 != null ? gameObjectRef3 : GameObject.FindWithTag("Player")));
            if (playerObj == null)
            {
                playerObj = new GameObject("PlayerAvatar_Chef");
            }
            playerObj.name = "PlayerAvatar_Chef";
            playerObj.tag = "Player";

            bool inCity = IsCityScene();
            string activeSceneName = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            Vector3 designatedSpawn = Vector3.zero;
            bool hasDesignatedSpawn = false;

            // Restaurar posición de retorno/transición (desde tienda, desde Vicuña o desde el restaurante)
            if (VillaDelChef.NPC.ShopTransitionManager.ConsumePendingSpawnPosition(activeSceneName, out Vector3 pendingSpawn))
            {
                designatedSpawn = pendingSpawn;
                hasDesignatedSpawn = true;
                playerObj.transform.position = designatedSpawn;
            }
            else if (inCity)
            {
                // En 05_Vicuna sin posición previa, ubicar frente a la puerta del restaurante
                designatedSpawn = VillaDelChef.NPC.ShopTransitionManager.DefaultCityRestaurantSpawn;
                hasDesignatedSpawn = true;
                playerObj.transform.position = designatedSpawn;
            }
            // Posicionar en el pasillo central de cocina sólo si no hay posición de retorno y está fuera de límites
            else if (playerObj.transform.position.y < -11.0f || playerObj.transform.position.y > 28.0f || Mathf.Abs(playerObj.transform.position.y - (-6.2f)) < 0.2f)
            {
                designatedSpawn = new Vector3(-2.5f, -8.0f, 0f);
                hasDesignatedSpawn = true;
                playerObj.transform.position = designatedSpawn;
            }

            var sr = playerObj.GetComponent<SpriteRenderer>();
            if (sr == null) sr = playerObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 6;
            Material unlitMat = GetGameplayUnlitMaterial();
            if (unlitMat != null) sr.sharedMaterial = unlitMat;

            var appearance = playerObj.GetComponent<Characters.CharacterAppearanceController>();
            if (appearance == null)
            {
                appearance = playerObj.AddComponent<Characters.CharacterAppearanceController>();
            }

            CharacterSO charSO = null;
            if (!string.IsNullOrEmpty(playerCharID))
            {
                charSO = Characters.CharacterCatalog.Load(playerCharID);
            }

            // Fallback dinámico si no hay guardado previo: seleccionar el primer personaje elegible sin fijar uno forzado
            if (charSO == null)
            {
                var playerIds = Characters.CharacterCatalog.GetIds(Characters.CharacterFilter.Player);
                string fallbackId = playerIds.Count > 0 ? playerIds[0] : null;
                if (string.IsNullOrEmpty(fallbackId))
                {
                    var allIds = Characters.CharacterCatalog.GetIds(Characters.CharacterFilter.All);
                    if (allIds.Count > 0) fallbackId = allIds[0];
                }

                if (!string.IsNullOrEmpty(fallbackId))
                {
                    charSO = Characters.CharacterCatalog.Load(fallbackId);
                    if (charSO != null && SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
                    {
                        SaveManager.Instance.SaveData.selectedPlayerCharacterID = charSO.characterID;
                    }
                }
            }

            if (charSO != null)
            {
                appearance.ApplyCharacter(charSO, playerOutfit);
                Debug.Log($"[RestaurantBootstrap] Protagonista dinámico a elección del jugador: '{charSO.displayName}' ({charSO.characterID}) configurado con uniforme {playerOutfit} en {playerObj.transform.position}.");
            }

            // Calibrar escala humana chibi (~1.20 unidades) de inmediato
            appearance.CalibrateWorldScale();

            var anim = playerObj.GetComponent<Animator>();
            if (anim != null && anim.runtimeAnimatorController != null)
            {
                anim.Rebind();
                anim.Update(0f);
            }

            var playerController = playerObj.GetComponent<Characters.PlayerController>();
            if (playerController == null)
            {
                playerController = playerObj.AddComponent<Characters.PlayerController>();
            }

            if (hasDesignatedSpawn)
            {
                playerObj.transform.position = designatedSpawn;
                var rb2d = playerObj.GetComponent<Rigidbody2D>();
                if (rb2d != null)
                {
                    rb2d.position = designatedSpawn;
                    rb2d.linearVelocity = Vector2.zero;
                }
                if (inCity)
                {
                    RelocatePlayerIfInsideSolidWall(playerObj, evitarCalzada: true);
                }
            }

            if (!inCity && Building.GridManager.Instance != null)
            {
                Building.GridManager.Instance.EnsureActorOnFreeCell(playerObj.transform);
            }

            if (CameraController2D.Instance != null)
            {
                CameraController2D.Instance.SetTarget(playerObj.transform, snapImmediately: true);
            }

            // 2. Ayudante / Helper si ya fue desbloqueado (solo dentro del restaurante, nunca en la ciudad)
            if (inCity) return;

            if (WorkerManager.Instance != null && SaveManager.Instance != null)
                WorkerManager.Instance.ReconcileHelper(SaveManager.Instance.CurrentSave);

            // H10: El dummy Worker_Tomas (mono) no debe convivir con el ayudante real.
            // GameObject.Find no encuentra objetos inactivos, por eso se busca incluyendo inactivos.
            // Regla 4.5: nunca instanciar dummy dentro del restaurante; si no hay ayudante contratado
            // no debe quedar ningún NPC/dummy activo en cocina. No se tocan assets ni la escena.
            DisableRestaurantSceneDummyWorkers();
        }

        /// <summary>
        /// Desactiva dummies/legacy de escena (Worker_Tomas / Worker_Helper) en 02_Restaurant.
        /// Regla 4.5: nunca instanciar un dummy dentro del restaurante; si no hay ayudante contratado
        /// no debe quedar ningún NPC en cocina. El ayudante real lo gestiona WorkerManager/ApplyHelperToRestaurant.
        /// </summary>
        public static void DisableRestaurantSceneDummyWorkers()
        {
            DisableSceneWorkerByNameIfDummy("Worker_Tomas");
            DisableSceneWorkerByNameIfDummy("Worker_Helper");
        }

        internal static void DisableSceneWorkerByNameIfDummy(string objectName)
        {
            if (string.IsNullOrEmpty(objectName)) return;

            Transform[] allTransforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < allTransforms.Length; i++)
            {
                Transform t = allTransforms[i];
                if (t == null || t.name != objectName) continue;

                GameObject go = t.gameObject;
                if (go == null) continue;

                // No tocar el worker real gestionado por WorkerManager.
                WorkerController wc = go.GetComponent<WorkerController>();
                if (wc != null && WorkerManager.Instance != null && WorkerManager.Instance.activeWorkers != null
                    && WorkerManager.Instance.activeWorkers.Contains(wc))
                {
                    continue;
                }

                // Dummy/legacy de escena: desactivar para no convivir con el ayudante real (regla 4.5).
                if (go.activeSelf)
                {
                    go.SetActive(false);
                    Debug.Log($"[RestaurantBootstrap] Dummy de escena '{objectName}' desactivado en restaurante (regla 4.5).");
                }
            }
        }

        private void CreateDefaultDataAndObjects()
        {
            // 1. Generate or load crisp procedural pixel sprites for restaurant and market (Lazy fallback to prevent texture allocations)
            Sprite woodFloorSprite = GetOrCreateFallbackSprite("Environment/Tiles/floor_restaurant_wood.png", () => CreatePixelSprite(32, 32, new Color(0.75f, 0.50f, 0.30f), true));
            Sprite kitchenFloorSprite = GetOrCreateFallbackSprite("Environment/Tiles/floor_kitchen_checker.png", () => CreatePixelSprite(32, 32, new Color(0.85f, 0.85f, 0.85f), true));
            Sprite wallBorderSprite = GetOrCreateFallbackSprite("Construction/border_restaurant_wall.png", () => CreatePixelSprite(16, 16, new Color(0.40f, 0.25f, 0.15f), true));
            Sprite shopStallSprite = GetOrCreateFallbackSprite("Exterior/shop_market_stall.png", () => CreatePixelSprite(48, 48, new Color(0.85f, 0.25f, 0.25f), true));
            Sprite millSprite = GetOrCreateFallbackSprite("Kitchen/station_mill.png", () => CreatePixelSprite(32, 32, new Color(0.55f, 0.55f, 0.58f), true));
            Sprite processorSprite = GetOrCreateFallbackSprite("Furniture/Kitchen/Stations/station_prep_table_wood.png", "Furniture/Kitchen/Stations/station_stove_dual.png", () => CreatePixelSprite(32, 32, new Color(0.65f, 0.45f, 0.30f), true));
            Sprite doughTableSprite = GetOrCreateFallbackSprite("Furniture/Kitchen/Stations/station_prep_table_steel.png", "Furniture/Tables/table_wood.png", () => CreatePixelSprite(32, 32, new Color(0.75f, 0.75f, 0.78f), true));

            Sprite tableSprite = GetOrCreateFallbackSprite("Furniture/Tables/table_wood.png", () => CreatePixelSprite(32, 32, new Color(0.58f, 0.35f, 0.20f), true));
            Sprite chairSprite = GetOrCreateFallbackSprite("Furniture/Chairs/chair_wood.png", () => CreatePixelSprite(16, 16, new Color(0.70f, 0.45f, 0.25f), true));
            Sprite stoveSprite = GetOrCreateFallbackSprite("Furniture/Kitchen/Stations/station_stove_pro.png", "Furniture/Kitchen/stove_kitchen.png", () => CreatePixelSprite(32, 32, new Color(0.35f, 0.38f, 0.45f), true));
            Sprite grillSprite = GetOrCreateFallbackSprite("Furniture/Kitchen/Stations/station_grill_iron.png", "Furniture/Kitchen/grill_iron.png", () => CreatePixelSprite(32, 32, new Color(0.45f, 0.28f, 0.25f), true));
            Sprite counterSprite = GetOrCreateFallbackSprite("Furniture/Kitchen/Stations/station_prep_table_steel.png", "Furniture/Counters/counter_delivery.png", () => CreatePixelSprite(48, 16, new Color(0.82f, 0.62f, 0.42f), true));
            Sprite cropPlotSprite = GetOrCreateFallbackSprite("Exterior/Crops/crop_plot.png", () => CreatePixelSprite(32, 32, new Color(0.42f, 0.26f, 0.14f), true));

            Sprite tomatoSprite = GetOrCreateFallbackSprite("Food/InUse/Ingredients/Fruits/strawberry.png", () => CreatePixelSprite(16, 16, new Color(0.92f, 0.20f, 0.18f), false));
            Sprite lettuceSprite = GetOrCreateFallbackSprite("Food/InUse/Ingredients/Fruits/lemon.png", () => CreatePixelSprite(16, 16, new Color(0.25f, 0.82f, 0.30f), false));
            Sprite meatSprite = GetOrCreateFallbackSprite("Food/InUse/Ingredients/Purchasable/10_beef.png", () => CreatePixelSprite(16, 16, new Color(0.80f, 0.30f, 0.28f), false));
            Sprite breadSprite = GetOrCreateFallbackSprite("Food/InUse/Ingredients/Purchasable/65_loafbread.png", () => CreatePixelSprite(16, 16, new Color(0.90f, 0.75f, 0.45f), false));
            Sprite cheeseSprite = GetOrCreateFallbackSprite("Food/InUse/Ingredients/Purchasable/24_cheese.png", () => CreatePixelSprite(16, 16, new Color(1.0f, 0.88f, 0.30f), false));

            Sprite burgerSprite = GetOrCreateFallbackSprite("Food/InUse/PreparedDishes/15_burger.png", () => CreatePixelSprite(24, 24, new Color(0.88f, 0.60f, 0.25f), true));
            Sprite saladSprite = GetOrCreateFallbackSprite("Food/InUse/PreparedDishes/44_frenchfries.png", () => CreatePixelSprite(24, 24, new Color(0.30f, 0.80f, 0.35f), true));
            Sprite steakSprite = GetOrCreateFallbackSprite("Food/InUse/PreparedDishes/95_steak.png", () => CreatePixelSprite(24, 24, new Color(0.65f, 0.25f, 0.20f), true));

            Sprite customerSprite = GetOrCreateFallbackSprite("Characters/Customers/customer_normal.png", () => CreatePixelSprite(24, 32, new Color(0.20f, 0.60f, 0.90f), false));
            Sprite workerSprite = GetOrCreateFallbackSprite("Characters/Workers/worker_helper.png", () => CreatePixelSprite(24, 32, new Color(0.95f, 0.55f, 0.15f), false));

            // 2. Setup Ingredients
            var tomatoSO = ScriptableObject.CreateInstance<IngredientSO>();
            tomatoSO.ingredientID = "tomato";
            tomatoSO.ingredientName = "Tomate";
            tomatoSO.category = IngredientCategory.Cultivable;
            tomatoSO.icon = tomatoSprite;

            var lettuceSO = ScriptableObject.CreateInstance<IngredientSO>();
            lettuceSO.ingredientID = "lettuce";
            lettuceSO.ingredientName = "Lechuga";
            lettuceSO.category = IngredientCategory.Cultivable;
            lettuceSO.icon = lettuceSprite;

            var meatSO = ScriptableObject.CreateInstance<IngredientSO>();
            meatSO.ingredientID = "meat";
            meatSO.ingredientName = "Carne";
            meatSO.category = IngredientCategory.Comprable;
            meatSO.icon = meatSprite;

            var breadSO = ScriptableObject.CreateInstance<IngredientSO>();
            breadSO.ingredientID = "bread";
            breadSO.ingredientName = "Pan";
            breadSO.category = IngredientCategory.Comprable;
            breadSO.icon = breadSprite;

            var cheeseSO = ScriptableObject.CreateInstance<IngredientSO>();
            cheeseSO.ingredientID = "cheese";
            cheeseSO.ingredientName = "Queso";
            cheeseSO.category = IngredientCategory.Comprable;
            cheeseSO.icon = cheeseSprite;

            // 3. Setup Recipes
            var burgerRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            burgerRecipe.recipeID = "burger";
            burgerRecipe.recipeName = "Hamburguesa Clasica";
            burgerRecipe.requiredStation = StationType.Parrilla;
            burgerRecipe.cookTimeSeconds = 6f; // Snappy for mobile testing
            burgerRecipe.sellPrice = 120;
            burgerRecipe.experienceReward = 20;
            burgerRecipe.icon = burgerSprite;
            burgerRecipe.finishedDishSprite = burgerSprite;
            burgerRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = meatSO, amount = 1 },
                new IngredientRequirement { ingredient = breadSO, amount = 1 },
                new IngredientRequirement { ingredient = tomatoSO, amount = 1 }
            };

            var saladRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            saladRecipe.recipeID = "salad";
            saladRecipe.recipeName = "Ensalada Fresca";
            saladRecipe.requiredStation = StationType.Cocina;
            saladRecipe.cookTimeSeconds = 4f;
            saladRecipe.sellPrice = 80;
            saladRecipe.experienceReward = 15;
            saladRecipe.icon = saladSprite;
            saladRecipe.finishedDishSprite = saladSprite;
            saladRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = lettuceSO, amount = 2 },
                new IngredientRequirement { ingredient = tomatoSO, amount = 1 }
            };

            var steakRecipe = ScriptableObject.CreateInstance<RecipeSO>();
            steakRecipe.recipeID = "steak";
            steakRecipe.recipeName = "Carne Asada";
            steakRecipe.requiredStation = StationType.Parrilla;
            steakRecipe.cookTimeSeconds = 8f;
            steakRecipe.sellPrice = 150;
            steakRecipe.experienceReward = 25;
            steakRecipe.icon = steakSprite;
            steakRecipe.finishedDishSprite = steakSprite;
            steakRecipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = meatSO, amount = 2 }
            };

            CropSO initialPlotCrop1 = null;
            CropSO initialPlotCrop2 = null;

            if (useDevelopmentFallbackData)
            {
                // Register recipes fallback
                if (RecipeManager.Instance != null)
                {
                    RecipeManager.Instance.allRecipes = new List<RecipeSO> { burgerRecipe, saladRecipe, steakRecipe };
                }

                // 4. Initial Inventory fallback
                if (InventoryManager.Instance != null)
                {
                    InventoryManager.Instance.AddItem("meat", 10);
                    InventoryManager.Instance.AddItem("bread", 10);
                    InventoryManager.Instance.AddItem("cheese", 10);
                    InventoryManager.Instance.AddItem("tomato", 10);
                    InventoryManager.Instance.AddItem("lettuce", 10);
                }

                // 5. Setup Crops fallback
                var tomatoCrop = ScriptableObject.CreateInstance<CropSO>();
                tomatoCrop.cropID = "crop_tomato";
                tomatoCrop.cropName = "Planta de Tomate";
                tomatoCrop.totalGrowthTimeSeconds = 15f; // Fast for cozy mobile testing
                tomatoCrop.harvestIngredient = tomatoSO;
                tomatoCrop.harvestAmount = 3;
                tomatoCrop.seedStageSprite = CreatePixelSprite(16, 16, new Color(0.4f, 0.6f, 0.2f), false);
                tomatoCrop.stage01Sprite = CreatePixelSprite(20, 20, new Color(0.3f, 0.7f, 0.2f), false);
                tomatoCrop.stage02Sprite = CreatePixelSprite(24, 24, new Color(0.2f, 0.8f, 0.2f), false);
                tomatoCrop.readyStageSprite = CreatePixelSprite(28, 28, new Color(0.9f, 0.25f, 0.2f), false);

                var lettuceCrop = ScriptableObject.CreateInstance<CropSO>();
                lettuceCrop.cropID = "crop_lettuce";
                lettuceCrop.cropName = "Lechuga";
                lettuceCrop.totalGrowthTimeSeconds = 12f;
                lettuceCrop.harvestIngredient = lettuceSO;
                lettuceCrop.harvestAmount = 2;
                lettuceCrop.seedStageSprite = tomatoCrop.seedStageSprite;
                lettuceCrop.readyStageSprite = CreatePixelSprite(26, 26, new Color(0.2f, 0.85f, 0.25f), false);

                if (FarmingManager.Instance != null)
                {
                    FarmingManager.Instance.allCrops = new List<CropSO> { tomatoCrop, lettuceCrop };
                    FarmingManager.Instance.selectedCrop = tomatoCrop;
                }

                // 6. Setup Customer archetype & Worker archetype fallback
                var normalCustomer = ScriptableObject.CreateInstance<CustomerSO>();
                normalCustomer.customerID = "cust_normal";
                normalCustomer.customerTitle = "Comensal Alegre";
                normalCustomer.characterSprite = customerSprite;
                normalCustomer.movementSpeed = 2.8f;
                normalCustomer.basePatienceSeconds = 50f;
                normalCustomer.preferredFoods = new List<RecipeSO> { burgerRecipe, saladRecipe, steakRecipe };

                var impatientCustomer = ScriptableObject.CreateInstance<CustomerSO>();
                impatientCustomer.customerID = "cust_impatient";
                impatientCustomer.customerTitle = "Cliente Apurado";
                impatientCustomer.characterSprite = GetOrFallbackSprite("Characters/Customers/customer_impatient.png", customerSprite);
                impatientCustomer.movementSpeed = 3.5f;
                impatientCustomer.basePatienceSeconds = 30f;
                impatientCustomer.tipProbability = 0.3f;
                impatientCustomer.preferredFoods = new List<RecipeSO> { burgerRecipe, saladRecipe };

                var vipCustomer = ScriptableObject.CreateInstance<CustomerSO>();
                vipCustomer.customerID = "cust_vip";
                vipCustomer.customerTitle = "Crítico VIP";
                vipCustomer.characterSprite = GetOrFallbackSprite("Characters/Customers/customer_vip.png", customerSprite);
                vipCustomer.movementSpeed = 2.4f;
                vipCustomer.basePatienceSeconds = 70f;
                vipCustomer.tipProbability = 0.9f;
                vipCustomer.tipMultiplier = 2.5f;
                vipCustomer.preferredFoods = new List<RecipeSO> { steakRecipe, burgerRecipe };

                if (CustomerManager.Instance != null)
                {
                    CustomerManager.Instance.availableCustomerTypes = new List<CustomerSO> { normalCustomer, impatientCustomer, vipCustomer };
                }

                initialPlotCrop1 = tomatoCrop;
                initialPlotCrop2 = lettuceCrop;
            }
            else
            {
                // In Production / Data-Driven Mode:
                // Only provide starter ingredients if starter pack has NEVER been granted
                if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
                {
                    if (!SaveManager.Instance.CurrentSave.starterItemsGranted)
                    {
                        if (InventoryManager.Instance != null)
                        {
                            InventoryManager.Instance.AddItem("ing_meat", 5);
                            InventoryManager.Instance.AddItem("ing_bread", 5);
                            InventoryManager.Instance.AddItem("ing_cheese", 5);
                            InventoryManager.Instance.AddItem("ing_strawberry", 5);
                            InventoryManager.Instance.AddItem("ing_potato", 5);
                            // Ingredientes exactos para 2 platos de rec_ensalada_chilena (nivel 1, Cocina a Gas) en Paso 1 del tutorial.
                            InventoryManager.Instance.AddItem("ing_tomate_picado", 4);
                            InventoryManager.Instance.AddItem("ing_cebolla_picada", 2);
                        }
                        SaveManager.Instance.CurrentSave.starterItemsGranted = true;
                        SaveManager.Instance.SaveGame();
                        Debug.Log("[RestaurantBootstrap] Starter pack entregado al jugador por única vez.");
                    }
                }

                initialPlotCrop1 = (Resources.Load<CropSO>("Crops/crop_strawberry") is var cropSORef && cropSORef != null ? cropSORef : (FarmingManager.Instance != null && FarmingManager.Instance.allCrops.Count > 0 ? FarmingManager.Instance.allCrops[0] : null));
                initialPlotCrop2 = (Resources.Load<CropSO>("Crops/crop_tomate") is var cropSORef2 && cropSORef2 != null ? cropSORef2 : (FarmingManager.Instance != null && FarmingManager.Instance.allCrops.Count > 1 ? FarmingManager.Instance.allCrops[1] : initialPlotCrop1));
            }

            var workerSO = ScriptableObject.CreateInstance<WorkerSO>();
            workerSO.workerID = "worker_01";
            workerSO.workerName = "Tomás el Ayudante";
            workerSO.characterSprite = workerSprite;
            workerSO.movementSpeed = 3.5f;

            // 7. Load or Fallback Initial Furniture on Grid
            var stoveSO = Resources.Load<FurnitureSO>("Furniture/stove_01");
            if (stoveSO == null)
            {
                stoveSO = ScriptableObject.CreateInstance<FurnitureSO>();
                stoveSO.furnitureID = "stove_01";
                stoveSO.furnitureName = "Cocina a Gas";
                stoveSO.category = FurnitureCategory.Cocina;
                stoveSO.sizeX = 2;
                stoveSO.sizeY = 2;
                stoveSO.cost = 150;
                stoveSO.shopIcon = stoveSprite;
            }

            var grillSO = Resources.Load<FurnitureSO>("Furniture/grill_01");
            if (grillSO == null)
            {
                grillSO = ScriptableObject.CreateInstance<FurnitureSO>();
                grillSO.furnitureID = "grill_01";
                grillSO.furnitureName = "Parrilla de Hierro";
                grillSO.category = FurnitureCategory.Cocina;
                grillSO.sizeX = 2;
                grillSO.sizeY = 2;
                grillSO.cost = 200;
                grillSO.shopIcon = grillSprite;
            }

            var counterSO = Resources.Load<FurnitureSO>("Furniture/counter_delivery");
            if (counterSO == null)
            {
                counterSO = ScriptableObject.CreateInstance<FurnitureSO>();
                counterSO.furnitureID = "counter_delivery";
                counterSO.furnitureName = "Mesa de Entrega";
                counterSO.category = FurnitureCategory.MesaEntrega;
                counterSO.sizeX = 3;
                counterSO.sizeY = 1;
                counterSO.cost = 100;
                counterSO.shopIcon = counterSprite;
            }

            var tableSO = Resources.Load<FurnitureSO>("Furniture/table_wood");
            if (tableSO == null)
            {
                tableSO = ScriptableObject.CreateInstance<FurnitureSO>();
                tableSO.furnitureID = "table_wood";
                tableSO.furnitureName = "Mesa de Madera";
                tableSO.category = FurnitureCategory.Mesa;
                tableSO.sizeX = 2;
                tableSO.sizeY = 2;
                tableSO.cost = 80;
                tableSO.shopIcon = tableSprite;
                tableSO.allowedZones = new List<ZoneType> { ZoneType.Dining, ZoneType.Terrace };
            }

            var chairSO = Resources.Load<FurnitureSO>("Furniture/chair_wood");
            if (chairSO == null)
            {
                chairSO = ScriptableObject.CreateInstance<FurnitureSO>();
                chairSO.furnitureID = "chair_wood";
                chairSO.furnitureName = "Silla de Madera";
                chairSO.category = FurnitureCategory.Silla;
                chairSO.sizeX = 1;
                chairSO.sizeY = 1;
                chairSO.cost = 30;
                chairSO.shopIcon = chairSprite;
                chairSO.allowedZones = new List<ZoneType> { ZoneType.Dining, ZoneType.Terrace };
            }

            var plotSO = Resources.Load<FurnitureSO>("Furniture/crop_plot");
            if (plotSO == null)
            {
                plotSO = ScriptableObject.CreateInstance<FurnitureSO>();
                plotSO.furnitureID = "crop_plot";
                plotSO.furnitureName = "Sembradero";
                plotSO.category = FurnitureCategory.Sembradero;
                plotSO.sizeX = 2;
                plotSO.sizeY = 2;
                plotSO.cost = 50;
                plotSO.shopIcon = cropPlotSprite;
                plotSO.allowedZones = new List<ZoneType> { ZoneType.Exterior, ZoneType.Farming };
            }

            if (BuildUI.Instance != null)
            {
                var loadedCatalog = Resources.LoadAll<FurnitureSO>("Furniture");
                if (loadedCatalog != null && loadedCatalog.Length > 0)
                {
                    BuildUI.Instance.catalogItems = new List<FurnitureSO>(loadedCatalog);
                }
                else
                {
                    BuildUI.Instance.catalogItems = new List<FurnitureSO> { stoveSO, grillSO, counterSO, tableSO, chairSO, plotSO };
                }
                BuildUI.Instance.PopulateCatalog();
            }

            // 7. Check if physical scene entities already exist (Option B: Pre-baked scene in Editor)
            if (GameObject.Find("--- RESTAURANT STRUCTURE & FLOORS ---") != null || FindObjectsByType<CookingStation>().Length > 0)
            {
                RegisterExistingSceneObjects();
                // BuildManager owns the one-time starter/continue decision in a deferred pass,
                // after this registration has finished. Do not call EnsureStarterRestaurantSetup here.
                Debug.Log("[RestaurantBootstrap] Entidades físicas pre-horneadas en la escena registradas con éxito (Modo Visual Escena Activo).");
                return;
            }

            // 8. Create Restaurant Architectural Floors and Borders
            CreateRestaurantFloors(woodFloorSprite, kitchenFloorSprite, wallBorderSprite);

            // 9. Place Initial Furniture on Valid Grid Coordinates (x: 0..31, y: 0..23)
            // Cocina a Gas (size: 2x2) in kitchen area
            SpawnCookingStation(stoveSO, StationType.Cocina, new Vector2Int(10, 2), stoveSprite);

            // Parrilla de Hierro (size: 2x2) in kitchen area
            SpawnCookingStation(grillSO, StationType.Parrilla, new Vector2Int(13, 2), grillSprite);

            // Mesa de Entrega / Despacho (size: 3x1) dividing kitchen and dining
            SpawnDeliveryCounter(counterSO, new Vector2Int(17, 3), counterSprite);

            // 4 Tables with Chairs in Dining Area (x: 8..23, y: 7..15) - Mobiliario inicial humilde (table_wood + chair_wood)
            // Row 1 (y: 8): Mesas rústicas de madera con sillas de madera
            SpawnTableWithChairs(tableSO, chairSO, new Vector2Int(10, 8), tableSprite, chairSprite);
            SpawnTableWithChairs(tableSO, chairSO, new Vector2Int(18, 8), tableSprite, chairSprite);

            // Row 2 (y: 12): Mesas rústicas de madera con sillas de madera
            SpawnTableWithChairs(tableSO, chairSO, new Vector2Int(10, 12), tableSprite, chairSprite);
            SpawnTableWithChairs(tableSO, chairSO, new Vector2Int(18, 12), tableSprite, chairSprite);

            // Exterior Garden Area: 3 Crop Plots in West Garden (Huerto)
            SpawnCropPlot(plotSO, new Vector2Int(1, 10), cropPlotSprite, initialPlotCrop1);
            SpawnCropPlot(plotSO, new Vector2Int(3, 10), cropPlotSprite, initialPlotCrop2);
            SpawnCropPlot(plotSO, new Vector2Int(5, 10), cropPlotSprite, null);

            // Physical Specialist Vendor Buildings in garden exterior / market boulevard (y = 20)
            SpawnSpecialistVendorBuildings(shopStallSprite);

            // Crafting Stations: Molino, Procesador de Alimentos y Mesa de Amasado en la cocina interior
            SpawnCraftingStation(CraftingStationType.Molino, "Molino de Grano", new Vector2Int(20, 1), millSprite);
            SpawnCraftingStation(CraftingStationType.Procesador, "Procesador Culinario", new Vector2Int(22, 1), processorSprite);
            SpawnCraftingStation(CraftingStationType.MesaAmasado, "Mesa de Amasado", new Vector2Int(20, 4), doughTableSprite);

            // Helper Worker inside kitchen: Only managed by SaveData and Staff selection (Friends pool)

            // Spawn Villa Expansion Signs
            SpawnInitialExpansionSigns();

            Debug.Log("[RestaurantBootstrap] ¡Restaurante, pisos, tienda física y expansiones configurados con éxito!");
        }

        private static bool IsActiveVendor(VendorBuilding vb)
        {
            // El NPC asociado es la fuente de verdad de interacción; npcData puede
            // estar sólo en el NPC y no en el componente del puesto.
            return vb != null && vb.associatedNPC != null;
        }

        private static string GetVendorKey(VendorBuilding vb)
        {
            string key = (vb.shopID ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(key)) key = (vb.shopName ?? "").Trim().ToLowerInvariant();
            if (string.IsNullOrEmpty(key)) key = vb.gameObject.name.Trim().ToLowerInvariant();
            return key;
        }

        private static void DisableVendorInteraction(VendorBuilding vb)
        {
            if (vb == null) return;

            // La fachada puede seguir visible como decoración, pero no debe participar
            // en el raycast de interacción ni abrir una tienda adicional.
            foreach (Collider2D collider in vb.GetComponentsInChildren<Collider2D>(true))
            {
                if (collider != null) collider.enabled = false;
            }

            vb.enabled = false;
        }

        /// <summary>
        /// Normaliza objetos serializados por versiones antiguas antes de registrarlos.
        /// Es idempotente y evita que una escena ya creada conserve el trazado defectuoso.
        /// </summary>
        private void RepairCanonicalSceneLayoutAtRuntime(
            out VendorBuilding[] cachedVendors,
            out CropPlot[] cachedPlots,
            out ExpansionSign[] cachedSigns,
            out Transform[] cachedTransforms)
        {
            var marketLayout = new Dictionary<string, (Vector2Int grid, Vector3 world)>(System.StringComparer.OrdinalIgnoreCase)
            {
                { "shop_marina",      (new Vector2Int(1, 20),  new Vector3(-7.31f, 23.13f, 0f)) },
                { "shop_bruno",       (new Vector2Int(5, 20),  new Vector3(-1.31f, 23.13f, 0f)) },
                { "shop_elena",       (new Vector2Int(9, 20),  new Vector3(4.69f, 23.13f, 0f)) },
                { "shop_sofia",       (new Vector2Int(25, 20), new Vector3(10.28f, 23.14f, 0f)) },
                { "shop_tomas",       (new Vector2Int(13, 20), new Vector3(-7.41f, 15.87f, 0f)) },
                { "shop_condimentos", (new Vector2Int(17, 20), new Vector3(-1.41f, 15.87f, 0f)) },
                { "shop_amelia",      (new Vector2Int(21, 20), new Vector3(4.59f, 15.87f, 0f)) }
            };

            cachedVendors = FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include);
            foreach (VendorBuilding vendor in cachedVendors)
            {
                if (vendor == null || string.IsNullOrWhiteSpace(vendor.shopID) ||
                    !marketLayout.TryGetValue(vendor.shopID, out var target)) continue;

                vendor.gridPosition = target.grid;
                vendor.transform.position = target.world;
            }

            cachedPlots = FindObjectsByType<CropPlot>(FindObjectsInactive.Include);
            CropPlot[] plots = cachedPlots
                .Where(plot => plot != null)
                .OrderBy(plot => plot.transform.position.x)
                .Take(3)
                .ToArray();
            Vector2Int[] cropTargets =
            {
                new Vector2Int(8, 17),
                new Vector2Int(13, 17),
                new Vector2Int(18, 17)
            };
            for (int i = 0; i < plots.Length; i++)
            {
                plots[i].gridPosition = cropTargets[i];
                plots[i].name = $"CropPlot_{cropTargets[i].x}_{cropTargets[i].y}";
                plots[i].UpdateWorldPosition();
            }

            cachedSigns = FindObjectsByType<ExpansionSign>(FindObjectsInactive.Include);
            foreach (ExpansionSign sign in cachedSigns)
            {
                if (sign == null || sign.expansionData == null || sign.expansionData.expansionID != "exp_crops") continue;
                sign.transform.position = new Vector3(-13f, 7.5f, sign.transform.position.z);
            }

            cachedTransforms = FindObjectsByType<Transform>(FindObjectsInactive.Include);
            foreach (Transform roadTile in cachedTransforms)
            {
                if (roadTile == null) continue;
                bool horizontalRoad = roadTile.name == "GabrielaMistral_Road" ||
                    roadTile.name == "Chacabuco_Road" ||
                    roadTile.name.StartsWith("Infante_Road", System.StringComparison.Ordinal);
                if (horizontalRoad) roadTile.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            GameObject obsoletePantry = GameObject.Find("Prop_PantryShelf");
            if (obsoletePantry != null) obsoletePantry.SetActive(false);

            GameObject serviceCart = GameObject.Find("Prop_CartService");
            if (serviceCart != null)
            {
                serviceCart.transform.position = new Vector3(6.85f, -10.25f, serviceCart.transform.position.z);
                serviceCart.transform.localScale = new Vector3(0.1476f, 0.1476f, 0.1476f);
            }
        }

        private void RegisterExistingSceneObjects()
        {
            VendorBuilding[] cachedVendors = null;
            CropPlot[] cachedPlots = null;
            ExpansionSign[] cachedSigns = null;
            Transform[] cachedTransforms = null;
            if (!respectAuthoredWorldLayout)
            {
                RepairCanonicalSceneLayoutAtRuntime(out cachedVendors, out cachedPlots, out cachedSigns, out cachedTransforms);
            }
            // 1. Cooking Stations (incluye MicrowaveStation y Mesa de Preparación)
            var stations = FindObjectsByType<CookingStation>(FindObjectsInactive.Exclude);
            foreach (var st in stations)
            {
                if (st != null)
                {
                    if (st.furnitureData == null)
                    {
                        st.furnitureData = BuildManager.ResolveMissingFurnitureData(st);
                    }
                    if (st.name.Contains("Preparación") || st.name.Contains("Preparacion"))
                    {
                        st.name = "Mesa de Preparacion";
                    }
                    KitchenFurniturePresentation.Ensure(st);
                    st.RegisterWithGrid();
                    if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(st))
                    {
                        BuildManager.Instance.activeFurniture.Add(st);
                    }
                }
            }

            // 1b. Cold Storage Stations (Refrigeradores y Congeladores)
            var coldStations = FindObjectsByType<VillaDelChef.Preservation.ColdStorageStation>();
            foreach (var cs in coldStations)
            {
                if (cs != null)
                {
                    if (cs.furnitureData == null)
                    {
                        cs.furnitureData = BuildManager.ResolveMissingFurnitureData(cs);
                    }
                    KitchenFurniturePresentation.Ensure(cs);
                    cs.RegisterWithGrid();
                    if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(cs))
                    {
                        BuildManager.Instance.activeFurniture.Add(cs);
                    }
                }
            }

            // 1c. Wash Stations (Fregaderos / Estaciones de lavado)
            var washStations = FindObjectsByType<VillaDelChef.Preservation.WashStation>();
            foreach (var ws in washStations)
            {
                if (ws != null)
                {
                    if (ws.furnitureData == null)
                    {
                        ws.furnitureData = BuildManager.ResolveMissingFurnitureData(ws);
                    }
                    KitchenFurniturePresentation.Ensure(ws);
                    ws.RegisterWithGrid();
                    if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(ws))
                    {
                        BuildManager.Instance.activeFurniture.Add(ws);
                    }
                }
            }

            // 2. Delivery Counter
            var counter = FindAnyObjectByType<DeliveryCounter>();
            if (counter != null)
            {
                counter.RegisterWithGrid();
                if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(counter))
                {
                    BuildManager.Instance.activeFurniture.Add(counter);
                }
            }

            // 3. Dining Tables and Chairs (Garantizar mesas canónicas Table_ con mobiliario inicial humilde)
            var tables = FindObjectsByType<Table>()
                .Where(tbl => tbl != null)
                .OrderByDescending(tbl => tbl.transform.position.y)
                .ThenBy(tbl => tbl.transform.position.x)
                .ToArray();
            var tableSO = Resources.Load<FurnitureSO>("Furniture/table_wood");
            var chairSO = Resources.Load<FurnitureSO>("Furniture/chair_wood");

            for (int tIdx = 0; tIdx < tables.Length; tIdx++)
            {
                var t = tables[tIdx];
                if (t != null)
                {
                    if (!t.name.StartsWith("Table_", System.StringComparison.OrdinalIgnoreCase))
                    {
                        t.name = $"Table_{t.gridPosition.x}_{t.gridPosition.y}";
                    }

                    // Directiva del usuario: el jugador inicia con mobiliario humilde y básico (table_wood).
                    // Normalizar si la mesa tiene asignada una variante de nivel superior no inicial o nula.
                    if (tableSO != null && (t.furnitureData == null ||
                        t.furnitureData.furnitureID == "table_round_wood" ||
                        t.furnitureData.furnitureID == "table_bistro_small" ||
                        t.furnitureData.furnitureID == "table_dining_white"))
                    {
                        t.furnitureData = tableSO;
                        var sr = t.GetComponent<SpriteRenderer>();
                        if (sr != null)
                        {
                            sr.sprite = (tableSO.spriteFront != null ? tableSO.spriteFront : tableSO.shopIcon);
                        }
                    }

                    t.RegisterWithGrid();
                    if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(t))
                    {
                        BuildManager.Instance.activeFurniture.Add(t);
                    }

                    var childChairs = t.GetComponentsInChildren<Chair>();
                    foreach (var c in childChairs)
                    {
                        if (c != null)
                        {
                            if (chairSO != null && (c.furnitureData == null || c.furnitureData.furnitureID == "chair_cushion"))
                            {
                                c.furnitureData = chairSO;
                            }
                            c.attachedTable = t;
                            c.UpdateChairFacing(t);
                            c.RegisterWithGrid();
                            if (!t.chairs.Contains(c)) t.chairs.Add(c);
                            if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(c))
                            {
                                BuildManager.Instance.activeFurniture.Add(c);
                            }
                        }
                    }
                    t.RebindChairsToSlots();
                }
            }

            // Pizarra Especial del Día / Mise en place
            if (GameObject.Find("Blackboard_ChefSpecial") == null)
            {
                var bb = new GameObject("Blackboard_ChefSpecial");
                bb.transform.position = new Vector3(14f, 6.2f, 0f);
                var sr = bb.AddComponent<SpriteRenderer>();
                sr.sprite = (Resources.Load<Sprite>("Exterior/sign_stall_wood") is var spriteRef3 && spriteRef3 != null ? spriteRef3 : Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"));
                sr.sortingOrder = 5;
                var col = bb.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(2.2f, 1.8f);

                // Fondo pizarra oscura de tiza
                GameObject slate = new GameObject("ChalkboardSlate");
                slate.transform.SetParent(bb.transform, false);
                slate.transform.localPosition = new Vector3(0f, 0f, -0.02f);
                slate.transform.localScale = new Vector3(1.9f, 1.3f, 1f);
                var slateSr = slate.AddComponent<SpriteRenderer>();
                Texture2D slateTex = new Texture2D(32, 32, TextureFormat.RGBA32, false);
                slateTex.filterMode = FilterMode.Point;
                Color darkSlate = new Color(0.12f, 0.16f, 0.14f, 0.96f);
                for (int x = 0; x < 32; x++)
                    for (int y = 0; y < 32; y++)
                        slateTex.SetPixel(x, y, darkSlate);
                slateTex.Apply();
                slateSr.sprite = Sprite.Create(slateTex, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 16f);
                slateSr.sortingOrder = 6;

                // Plato miniatura especial del día
                GameObject iconObj = new GameObject("SpecialDishIcon");
                iconObj.transform.SetParent(bb.transform, false);
                iconObj.transform.localPosition = new Vector3(-0.50f, -0.05f, -0.05f);
                iconObj.transform.localScale = new Vector3(0.65f, 0.65f, 1f);
                var iconSr = iconObj.AddComponent<SpriteRenderer>();
                iconSr.sprite = (Resources.Load<Sprite>("Food/PreparedDishes/rec_pie_manzana") is var spriteRef4 && spriteRef4 != null ? spriteRef4 
                             : (Resources.Load<Sprite>("Food/InUse/PreparedDishes/rec_completo_italiano") is var spriteRef5 && spriteRef5 != null ? spriteRef5
                             : (Resources.Load<Sprite>("Food/PreparedDishes/rec_completo_italiano") is var spriteRef6 && spriteRef6 != null ? spriteRef6
                             : Resources.Load<Sprite>("Food/rec_pie_manzana"))));
                if (iconSr.sprite == null) iconSr.enabled = false;
                Sprite fallbackSpecialIcon = iconSr.sprite;
                iconSr.sortingOrder = 8;

                // Textos con tipografía nítida simulando tiza de colores
                GameObject headerObj = new GameObject("HeaderLabel");
                headerObj.transform.SetParent(bb.transform, false);
                headerObj.transform.localPosition = new Vector3(0.05f, 0.38f, -0.05f);
                TextMesh headerText = headerObj.AddComponent<TextMesh>();
                headerText.text = "★ ESPECIAL DEL DÍA ★";
                headerText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                headerText.fontSize = 28;
                headerText.characterSize = 0.038f;
                headerText.anchor = TextAnchor.MiddleCenter;
                headerText.alignment = TextAlignment.Center;
                headerText.color = new Color(1f, 0.88f, 0.35f);
                headerObj.GetComponent<MeshRenderer>().sortingOrder = 8;

                GameObject dishObj = new GameObject("DishNameLabel");
                dishObj.transform.SetParent(bb.transform, false);
                dishObj.transform.localPosition = new Vector3(0.20f, 0.04f, -0.05f);
                TextMesh dishText = dishObj.AddComponent<TextMesh>();
                dishText.text = "Sin especial";
                dishText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                dishText.fontSize = 30;
                dishText.characterSize = 0.040f;
                dishText.anchor = TextAnchor.MiddleCenter;
                dishText.alignment = TextAlignment.Center;
                dishText.color = Color.white;
                dishObj.GetComponent<MeshRenderer>().sortingOrder = 8;

                GameObject bonusObj = new GameObject("BonusLabel");
                bonusObj.transform.SetParent(bb.transform, false);
                bonusObj.transform.localPosition = new Vector3(0.20f, -0.28f, -0.05f);
                TextMesh bonusText = bonusObj.AddComponent<TextMesh>();
                bonusText.text = "+20% Oro & Propina";
                bonusText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                bonusText.fontSize = 24;
                bonusText.characterSize = 0.032f;
                bonusText.anchor = TextAnchor.MiddleCenter;
                bonusText.alignment = TextAlignment.Center;
                bonusText.color = new Color(0.55f, 0.95f, 0.45f);
                bonusObj.GetComponent<MeshRenderer>().sortingOrder = 8;

                // La pizarra debe reflejar el especial real del servicio, no un
                // texto fijo. El componente también actualiza el plato miniatura.
                var board = bb.AddComponent<ChefSpecialBlackboard>();
                board.Bind(dishText, iconSr, fallbackSpecialIcon);
            }

            // 4. Crop Plots
            if (cachedPlots != null)
            {
                foreach (var p in cachedPlots)
                {
                    if (p != null && p.gameObject.activeInHierarchy)
                    {
                        p.RegisterWithGrid();
                        if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(p))
                        {
                            BuildManager.Instance.activeFurniture.Add(p);
                        }
                        if (FarmingManager.Instance != null)
                        {
                            FarmingManager.Instance.RegisterPlot(p);
                        }
                    }
                }
            }
            else
            {
                var plots = FindObjectsByType<CropPlot>(FindObjectsInactive.Exclude);
                foreach (var p in plots)
                {
                    if (p != null)
                    {
                        p.RegisterWithGrid();
                        if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(p))
                        {
                            BuildManager.Instance.activeFurniture.Add(p);
                        }
                        if (FarmingManager.Instance != null)
                        {
                            FarmingManager.Instance.RegisterPlot(p);
                        }
                    }
                }
            }

            // 5. Crafting Stations
            var craftingStations = FindObjectsByType<CraftingStation>(FindObjectsInactive.Exclude);
            foreach (var cs in craftingStations)
            {
                if (cs != null)
                {
                    if (cs.furnitureData != null && (cs.furnitureData.furnitureID == "station_molino" ||
                        cs.furnitureData.furnitureID == "station_mesaamasado" || cs.furnitureData.furnitureID == "station_procesador"))
                        KitchenFurniturePresentation.Ensure(cs);
                    cs.RegisterWithGrid();
                    if (BuildManager.Instance != null && !BuildManager.Instance.activeFurniture.Contains(cs))
                    {
                        BuildManager.Instance.activeFurniture.Add(cs);
                    }
                    if (CraftingManager.Instance != null)
                    {
                        CraftingManager.Instance.RegisterStation(cs);
                    }
                }
            }

            // 6. Vendor Buildings (Puestos Comerciales del Boulevard Exterior)
            var vendorBuildings = cachedVendors ?? FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include);
            var activeVendorsByShop = new Dictionary<string, VendorBuilding>(System.StringComparer.OrdinalIgnoreCase);

            // Primera pasada: los puestos con NPC son la fuente de verdad funcional.
            // Los locales históricos Tienda_* quedan como fachada decorativa y no deben
            // abrir una segunda tienda al hacer clic sobre el mismo puesto.
            foreach (var vb in vendorBuildings)
            {
                if (vb == null || !IsActiveVendor(vb)) continue;
                string key = GetVendorKey(vb);
                // Preferir el objeto visible; un puesto puede estar oculto temporalmente
                // por el ciclo día/noche cuando corre este registro.
                if (!activeVendorsByShop.TryGetValue(key, out VendorBuilding current) ||
                    (!current.gameObject.activeInHierarchy && vb.gameObject.activeInHierarchy))
                {
                    activeVendorsByShop[key] = vb;
                }
            }

            // Segunda pasada: alinear los puestos activos a su celda canónica y registrar
            // una sola ocupación por shopID (evita el doble puesto de Elena y Sofía).
            foreach (var vb in vendorBuildings)
            {
                if (vb == null || GridManager.Instance == null || !IsActiveVendor(vb)) continue;

                string key = GetVendorKey(vb);
                if (!respectAuthoredWorldLayout && activeVendorsByShop.TryGetValue(key, out var canonical) && canonical != null && canonical != vb)
                {
                    Debug.LogWarning($"[RestaurantBootstrap] Puesto duplicado '{vb.shopName}' ({vb.shopID}) oculto; se conserva '{canonical.shopName}'.");
                    DisableVendorInteraction(vb);
                    vb.gameObject.SetActive(false);
                    continue;
                }

                if (respectAuthoredWorldLayout)
                {
                    vb.gridPosition = GridOriginFromAuthoredCenter(vb.transform.position, vb.sizeX, vb.sizeY);
                }
                else
                {
                    Vector3 expectedWorldPos = GridManager.Instance.GridToWorld(vb.gridPosition, vb.sizeX, vb.sizeY);
                    if (Vector2.Distance(new Vector2(vb.transform.position.x, vb.transform.position.y),
                                         new Vector2(expectedWorldPos.x, expectedWorldPos.y)) > 0.35f)
                    {
                        vb.transform.position = expectedWorldPos;
                        Debug.Log($"[RestaurantBootstrap] Puesto '{vb.shopName}' alineado a su celda canónica {vb.gridPosition}.");
                    }
                }

                if (GridManager.Instance.IsPlacementInsideGrid(vb.gridPosition, vb.sizeX, vb.sizeY))
                    GridManager.Instance.SetOccupancy(vb.gridPosition.x, vb.gridPosition.y, vb.sizeX, vb.sizeY, null, true);
            }

            // Tercera pasada: fachadas históricas. Si existe un puesto activo del mismo
            // shopID se alinean detrás para conservar el arte único; si no, permanecen en
            // su posición original. En ambos casos pierden collider e interacción para que
            // un solo clic no abra MarketUI + VendorUI a la vez.
            foreach (var vb in vendorBuildings)
            {
                if (vb == null || IsActiveVendor(vb)) continue;

                if (respectAuthoredWorldLayout)
                {
                    DisableVendorInteraction(vb);
                    continue;
                }

                string key = GetVendorKey(vb);
                if (activeVendorsByShop.TryGetValue(key, out var activeVendor) && activeVendor != null && activeVendor != vb)
                {
                    vb.gridPosition = activeVendor.gridPosition;
                    vb.transform.position = activeVendor.transform.position;
                }
                else
                {
                    // Sin puesto activo equivalente (p. ej. Especias Condimentos) no
                    // hay tienda que representar: se conserva el asset en escena pero
                    // se oculta para no añadir un local extra al mercado.
                    Debug.Log($"[RestaurantBootstrap] Fachada histórica sin puesto activo '{vb.shopName}' ({vb.shopID}) oculta.");
                    DisableVendorInteraction(vb);
                    vb.gameObject.SetActive(false);
                    continue;
                }

                DisableVendorInteraction(vb);
            }

            // Corrección de Farol Torre Bauer si quedó en la cocina
            var lampBauer = GameObject.Find("Town_StreetLamp_TorreBauer");
            if (!respectAuthoredWorldLayout && lampBauer != null && lampBauer.transform.position.y < 0f)
            {
                lampBauer.transform.position = new Vector3(15.5f, 10.5f, 0f);
            }

            // Inicialización de StreetLampController en todos los faroles coloniales
            var allLamps = cachedTransforms ?? FindObjectsByType<Transform>(FindObjectsInactive.Exclude);
            foreach (var lamp in allLamps)
            {
                if (lamp != null && lamp.gameObject.activeInHierarchy &&
                    lamp.name.StartsWith("Town_StreetLamp", System.StringComparison.OrdinalIgnoreCase))
                {
                    if (lamp.GetComponent<StreetLampController>() == null)
                    {
                        lamp.gameObject.AddComponent<StreetLampController>();
                    }
                }
            }

            // Asegurar hitos patrimoniales de Vicuña (Memorial Gabriela Mistral y Pueblito de Artesanos)
            var existingMemorial = (GameObject.Find("Town_Monument_MemorialMistral") is var gameObjectRef && gameObjectRef != null ? gameObjectRef
                : GameObject.Find("Memorial_Plaza_Reviewed_Override"));
            if (existingMemorial == null && !respectAuthoredWorldLayout)
            {
                var memorialGO = new GameObject("Town_Monument_MemorialMistral");
                var townRootObj = (GameObject.Find("[Town_Vicuna_World]") is var gameObjectRef2 && gameObjectRef2 != null ? gameObjectRef2 : (GameObject.Find("Town") is var gameObjectRef5 && gameObjectRef5 != null ? gameObjectRef5 : GameObject.Find("Town_Plaza_GabrielaMistral")));
                if (townRootObj != null) memorialGO.transform.SetParent(townRootObj.transform);
                memorialGO.transform.position = new Vector3(22.5f, 3.5f, 0f);
                var mSR = memorialGO.AddComponent<SpriteRenderer>();
                mSR.sprite = Resources.Load<Sprite>("Decorations/decor_monumento_mistral");
                mSR.sortingOrder = 5;
                var mCol = memorialGO.AddComponent<BoxCollider2D>();
                mCol.size = new Vector2(2.5f, 2f);
                mCol.offset = new Vector2(0f, -0.5f);
            }

            var existingPueblito = (GameObject.Find("Town_Building_PueblitoArtesanal") is var gameObjectRef3 && gameObjectRef3 != null ? gameObjectRef3
                : (GameObject.Find("Landmark_Pueblito_de_los_Artesanos") is var gameObjectRef6 && gameObjectRef6 != null ? gameObjectRef6
                : GameObject.Find("Facade_PueblitoArtesanos_Center")));
            if (existingPueblito == null && !respectAuthoredWorldLayout)
            {
                var pueblitoGO = new GameObject("Town_Building_PueblitoArtesanal");
                var townRootObj = (GameObject.Find("[Town_Vicuna_World]") is var gameObjectRef4 && gameObjectRef4 != null ? gameObjectRef4 : (GameObject.Find("Town") is var gameObjectRef7 && gameObjectRef7 != null ? gameObjectRef7 : GameObject.Find("Town_Plaza_GabrielaMistral")));
                if (townRootObj != null) pueblitoGO.transform.SetParent(townRootObj.transform);
                pueblitoGO.transform.position = new Vector3(18.5f, 18.0f, 0f);
                var pSR = pueblitoGO.AddComponent<SpriteRenderer>();
                pSR.sprite = Resources.Load<Sprite>("Exterior/facade_pueblito_artesanos_vicuna");
                pSR.sortingOrder = 7;
                var pCol = pueblitoGO.AddComponent<BoxCollider2D>();
                pCol.size = new Vector2(5.5f, 2.5f);
                pCol.offset = new Vector2(0f, -1.2f);
            }

            // Los hitos son de la ciudad: el restaurante es solo el interior del edificio.
            if (respectAuthoredWorldLayout && UnityEngine.SceneManagement.SceneManager.GetActiveScene().name != "02_Restaurant")
            {
                if (existingMemorial == null)
                    Debug.LogWarning("[RestaurantBootstrap] Falta el Memorial Mistral horneado en la escena; no se creara solo en Play Mode.");
                if (existingPueblito == null)
                    Debug.LogWarning("[RestaurantBootstrap] Falta el Pueblito de Artesanos horneado en la escena; no se creara solo en Play Mode.");
            }

            // Corrección de posición relativa de NPCs vendedores en puestos
            var vendorNPCs = FindObjectsByType<NPCController>(FindObjectsInactive.Include);
            foreach (var npc in vendorNPCs)
            {
                if (npc != null && npc.transform.parent != null && npc.transform.parent.GetComponent<VendorBuilding>() != null)
                {
                    if (npc.transform.localPosition.y < -1f || npc.transform.localPosition.y > 1f)
                    {
                        npc.transform.localPosition = new Vector3(-0.6f, -0.5f, 0f);
                    }
                }
            }

            // 7. Expansion Signs
            if (cachedSigns != null)
            {
                foreach (var es in cachedSigns)
                {
                    if (es != null && es.gameObject.activeInHierarchy && ExpansionManager.Instance != null)
                    {
                        ExpansionManager.Instance.RegisterSign(es);
                    }
                }
            }
            else
            {
                var expansionSigns = FindObjectsByType<ExpansionSign>(FindObjectsInactive.Exclude);
                foreach (var es in expansionSigns)
                {
                    if (es != null && ExpansionManager.Instance != null)
                    {
                        ExpansionManager.Instance.RegisterSign(es);
                    }
                }
            }

            // 8. Helper Worker: Managed strictly by SaveData/Staff selection from Friends pool.
            // Do not spawn procedural dummy helpers inside the restaurant.

            // 9. Ensure Entrance Double Doors has DoorController and RestaurantExitDoorTrigger (R1 / R37)
            var doorsObj = GameObject.Find("Entrance_DoubleDoors");
            if (doorsObj != null)
            {
                if (doorsObj.GetComponent<VillaDelChef.Restaurant.DoorController>() == null)
                {
                    doorsObj.AddComponent<VillaDelChef.Restaurant.DoorController>();
                }
                if (doorsObj.GetComponent<VillaDelChef.NPC.RestaurantExitDoorTrigger>() == null)
                {
                    doorsObj.AddComponent<VillaDelChef.NPC.RestaurantExitDoorTrigger>();
                }
                BoxCollider2D doorCol = doorsObj.GetComponent<BoxCollider2D>();
                if (doorCol == null)
                {
                    doorCol = doorsObj.AddComponent<BoxCollider2D>();
                    doorCol.size = new Vector2(2.4f, 1.4f);
                }
                doorCol.isTrigger = true;
            }
        }

        internal static Vector2Int GridOriginFromAuthoredCenter(Vector3 worldPosition, int sizeX, int sizeY)
        {
            GridManager grid = GridManager.Instance;
            if (grid == null) return Vector2Int.zero;

            float safeCellSize = Mathf.Max(0.0001f, grid.cellSize);
            int x = Mathf.RoundToInt((worldPosition.x - grid.gridOrigin.x) / safeCellSize - sizeX * 0.5f);
            int y = Mathf.RoundToInt((worldPosition.y - grid.gridOrigin.y) / safeCellSize - sizeY * 0.5f);
            return new Vector2Int(x, y);
        }

        private void SpawnCookingStation(FurnitureSO so, StationType type, Vector2Int gridPos, Sprite sprite)
        {
            GameObject go = new GameObject($"Station_{so.furnitureName}");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;
            go.AddComponent<BoxCollider2D>().size = new Vector2(so.sizeX, so.sizeY);

            CookingStation station = go.AddComponent<CookingStation>();
            station.stationType = type;
            station.Setup(so, gridPos);

            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.activeFurniture.Add(station);
        }

        private void SpawnDeliveryCounter(FurnitureSO so, Vector2Int gridPos, Sprite sprite)
        {
            GameObject go = new GameObject("DeliveryCounter");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 2;
            go.AddComponent<BoxCollider2D>().size = new Vector2(so.sizeX, so.sizeY);

            DeliveryCounter counter = go.AddComponent<DeliveryCounter>();
            counter.Setup(so, gridPos);

            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.activeFurniture.Add(counter);
        }

        private void SpawnTableWithChairs(FurnitureSO tableSO, FurnitureSO chairSO, Vector2Int gridPos, Sprite tableSprite, Sprite chairSprite)
        {
            GameObject tableGO = new GameObject($"Table_{gridPos.x}_{gridPos.y}");
            SpriteRenderer sr = tableGO.AddComponent<SpriteRenderer>();
            sr.sprite = tableSprite;
            sr.sortingOrder = 2;
            tableGO.AddComponent<BoxCollider2D>().size = new Vector2(tableSO.sizeX, tableSO.sizeY);

            Table table = tableGO.AddComponent<Table>();
            table.Setup(tableSO, gridPos);
            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.activeFurniture.Add(table);

            // Left chair
            Vector2Int leftChairPos = new Vector2Int(gridPos.x - 1, gridPos.y);
            GameObject cLeft = new GameObject("Chair_Left");
            cLeft.transform.SetParent(tableGO.transform);
            SpriteRenderer srL = cLeft.AddComponent<SpriteRenderer>();
            srL.sprite = chairSprite;
            srL.sortingOrder = 1;
            Chair chair1 = cLeft.AddComponent<Chair>();
            chair1.attachedTable = table;
            chair1.Setup(chairSO, leftChairPos);
            table.chairs.Add(chair1);
            if (BuildManager.Instance is var buildManagerRef2 && buildManagerRef2 != null) buildManagerRef2.activeFurniture.Add(chair1);

            // Right chair
            Vector2Int rightChairPos = new Vector2Int(gridPos.x + tableSO.sizeX, gridPos.y);
            GameObject cRight = new GameObject("Chair_Right");
            cRight.transform.SetParent(tableGO.transform);
            SpriteRenderer srR = cRight.AddComponent<SpriteRenderer>();
            srR.sprite = chairSprite;
            srR.sortingOrder = 1;
            Chair chair2 = cRight.AddComponent<Chair>();
            chair2.attachedTable = table;
            chair2.Setup(chairSO, rightChairPos);
            table.chairs.Add(chair2);
            if (BuildManager.Instance is var buildManagerRef3 && buildManagerRef3 != null) buildManagerRef3.activeFurniture.Add(chair2);
        }

        private void SpawnCropPlot(FurnitureSO so, Vector2Int gridPos, Sprite sprite, CropSO initialCrop)
        {
            GameObject go = new GameObject($"CropPlot_{gridPos.x}_{gridPos.y}");
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 1;
            go.AddComponent<BoxCollider2D>().size = new Vector2(so.sizeX, so.sizeY);

            // Plant visual layer
            GameObject plantLayer = new GameObject("PlantVisual");
            plantLayer.transform.SetParent(go.transform);
            plantLayer.transform.localPosition = new Vector3(0f, 0.2f, 0f);
            SpriteRenderer plantSR = plantLayer.AddComponent<SpriteRenderer>();
            plantSR.sortingOrder = 3;

            CropPlot plot = go.AddComponent<CropPlot>();
            plot.plotBaseRenderer = sr;
            plot.plantRenderer = plantSR;
            plot.Setup(so, gridPos);

            if (initialCrop != null)
            {
                // G09: Si el tutorial está pendiente o es una partida inicial, el cultivo se inicializa
                // ya maduro (ReadyToHarvest) para que el jugador pueda cosechar inmediatamente sin espera confusa.
                bool tutorialPending = ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) == null || !SaveManager.Instance.CurrentSave.tutorialCompleted);
                if (tutorialPending)
                {
                    plot.RestoreState(initialCrop, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() - (long)initialCrop.totalGrowthTimeSeconds - 10);
                }
                else
                {
                    plot.RestoreState(initialCrop, System.DateTimeOffset.UtcNow.ToUnixTimeSeconds());
                }
            }

            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.activeFurniture.Add(plot);
            if (FarmingManager.Instance is var farmingManagerRef && farmingManagerRef != null) farmingManagerRef.RegisterPlot(plot);
        }

        private Sprite GetOrFallbackSprite(string subpath, Sprite fallback)
        {
            if (!string.IsNullOrEmpty(subpath))
            {
                string resPath = subpath.Replace(".png", "").TrimStart('/');
                Sprite fromRes = Resources.Load<Sprite>(resPath);
                if (fromRes != null) return fromRes;
            }
#if UNITY_EDITOR
            string fullPath = "Assets/_Projet/Art/" + subpath;
            Sprite loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            if (loaded != null) return loaded;
#endif
            return fallback;
        }

        private Sprite GetOrCreateFallbackSprite(string subpath, System.Func<Sprite> fallbackFactory)
        {
            if (!string.IsNullOrEmpty(subpath))
            {
                string resPath = subpath.Replace(".png", "").TrimStart('/');
                Sprite fromRes = Resources.Load<Sprite>(resPath);
                if (fromRes != null) return fromRes;
            }
#if UNITY_EDITOR
            string fullPath = "Assets/_Projet/Art/" + subpath;
            Sprite loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            if (loaded != null) return loaded;
#endif
            return fallbackFactory != null ? fallbackFactory() : null;
        }

        private Sprite GetOrCreateFallbackSprite(string subpath, string secondarySubpath, System.Func<Sprite> fallbackFactory)
        {
#if UNITY_EDITOR
            string fullPath = "Assets/_Projet/Art/" + subpath;
            Sprite loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            if (loaded != null) return loaded;

            string fullPath2 = "Assets/_Projet/Art/" + secondarySubpath;
            Sprite loaded2 = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(fullPath2);
            if (loaded2 != null) return loaded2;
#endif
            return fallbackFactory != null ? fallbackFactory() : null;
        }

        private Sprite CreatePixelSprite(int width, int height, Color color, bool hasBorder)
        {
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.filterMode = FilterMode.Point;
            texture.wrapMode = TextureWrapMode.Clamp;

            Color borderColor = color * 0.7f;
            borderColor.a = 1f;

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    if (hasBorder && (x == 0 || x == width - 1 || y == 0 || y == height - 1))
                    {
                        texture.SetPixel(x, y, borderColor);
                    }
                    else
                    {
                        texture.SetPixel(x, y, color);
                    }
                }
            }
            texture.Apply();

            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 16f);
        }

        private static Material _sharedUnlitMat;
        public static Material GetGameplayUnlitMaterial()
        {
            if (_sharedUnlitMat == null)
            {
                Shader unlit = (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") is var shaderRef && shaderRef != null ? shaderRef : Shader.Find("Sprites/Default"));
                if (unlit != null)
                {
                    _sharedUnlitMat = new Material(unlit) { name = "VillaDelChef_GameplayUnlit_Bootstrap", hideFlags = HideFlags.HideAndDontSave };
                }
            }
            return _sharedUnlitMat;
        }

        private void CreateRestaurantFloors(Sprite woodSprite, Sprite checkerSprite, Sprite wallSprite)
        {
            GameObject floorRoot = new GameObject("--- RESTAURANT STRUCTURE & FLOORS ---");
            Material unlitMat = GetGameplayUnlitMaterial();

            // Kitchen Floor (grid x: 8..23, y: 1..6 -> width: 16, height: 6)
            Vector3 kitchenCenter = GridManager.Instance != null 
                ? GridManager.Instance.GridToWorld(new Vector2Int(8, 1), 16, 6) 
                : new Vector3(0f, -8.5f, 0f);
            GameObject kitchenFloorGO = new GameObject("Floor_Kitchen");
            kitchenFloorGO.transform.SetParent(floorRoot.transform);
            kitchenFloorGO.transform.position = kitchenCenter;
            SpriteRenderer kSR = kitchenFloorGO.AddComponent<SpriteRenderer>();
            kSR.sprite = checkerSprite;
            kSR.drawMode = SpriteDrawMode.Tiled;
            kSR.size = new Vector2(16f, 6f);
            kSR.sortingOrder = -30;
            if (unlitMat != null) kSR.sharedMaterial = unlitMat;

            // Dining Floor (grid x: 8..23, y: 7..15 -> width: 16, height: 9)
            Vector3 diningCenter = GridManager.Instance != null 
                ? GridManager.Instance.GridToWorld(new Vector2Int(8, 7), 16, 9) 
                : new Vector3(0f, -1f, 0f);
            GameObject diningFloorGO = new GameObject("Floor_Dining");
            diningFloorGO.transform.SetParent(floorRoot.transform);
            diningFloorGO.transform.position = diningCenter;
            SpriteRenderer dSR = diningFloorGO.AddComponent<SpriteRenderer>();
            dSR.sprite = woodSprite;
            dSR.drawMode = SpriteDrawMode.Tiled;
            dSR.size = new Vector2(16f, 9f);
            dSR.sortingOrder = -30;
            if (unlitMat != null) dSR.sharedMaterial = unlitMat;

            // Exterior Ground / Patio covering the playable area (Vicuña Elqui cobblestone)
            Sprite cobbleSprite = GetOrCreateFallbackSprite("Environment/Tiles/road_cobblestone_elqui.png", "Environment/Tiles/floor_cobblestone.png", () => CreatePixelSprite(16, 16, new Color(0.48f, 0.45f, 0.42f), false));
            if (cobbleSprite != null)
            {
                Vector3 exteriorCenter = GridManager.Instance != null ? GridManager.Instance.GridToWorld(new Vector2Int(0, 0), 32, 24) : Vector3.zero;
                GameObject exteriorFloorGO = new GameObject("Floor_Exterior_Ground");
                exteriorFloorGO.transform.SetParent(floorRoot.transform);
                exteriorFloorGO.transform.position = exteriorCenter;
                SpriteRenderer extSR = exteriorFloorGO.AddComponent<SpriteRenderer>();
                extSR.sprite = cobbleSprite;
                extSR.drawMode = SpriteDrawMode.Tiled;
                extSR.size = new Vector2(36f, 28f);
                extSR.sortingOrder = -60;
                if (unlitMat != null) extSR.sharedMaterial = unlitMat;
            }

            // Boundary walls / decorative wooden wainscoting with solid physical colliders
            if (wallSprite != null)
            {
                // Left Border Wall
                Vector3 leftWallPos = GridManager.Instance != null ? GridManager.Instance.GridToWorld(new Vector2Int(7, 1), 1, 15) : new Vector3(-8.5f, -4f, 0f);
                GameObject leftWall = new GameObject("Wall_Left");
                leftWall.transform.SetParent(floorRoot.transform);
                leftWall.transform.position = leftWallPos;
                SpriteRenderer lWSR = leftWall.AddComponent<SpriteRenderer>();
                lWSR.sprite = wallSprite;
                lWSR.drawMode = SpriteDrawMode.Tiled;
                lWSR.size = new Vector2(1f, 15f);
                lWSR.sortingOrder = -20;
                if (unlitMat != null) lWSR.sharedMaterial = unlitMat;
                var lCol = leftWall.AddComponent<BoxCollider2D>();
                lCol.size = new Vector2(0.92f, 14.92f);

                // Right Border Wall
                Vector3 rightWallPos = GridManager.Instance != null ? GridManager.Instance.GridToWorld(new Vector2Int(24, 1), 1, 15) : new Vector3(8.5f, -4f, 0f);
                GameObject rightWall = new GameObject("Wall_Right");
                rightWall.transform.SetParent(floorRoot.transform);
                rightWall.transform.position = rightWallPos;
                SpriteRenderer rWSR = rightWall.AddComponent<SpriteRenderer>();
                rWSR.sprite = wallSprite;
                rWSR.drawMode = SpriteDrawMode.Tiled;
                rWSR.size = new Vector2(1f, 15f);
                rWSR.sortingOrder = -20;
                if (unlitMat != null) rWSR.sharedMaterial = unlitMat;
                var rCol = rightWall.AddComponent<BoxCollider2D>();
                rCol.size = new Vector2(0.92f, 14.92f);

                // Bottom Border Wall
                Vector3 bottomWallPos = GridManager.Instance != null ? GridManager.Instance.GridToWorld(new Vector2Int(7, 0), 18, 1) : new Vector3(0f, -11.5f, 0f);
                GameObject bottomWall = new GameObject("Wall_Bottom");
                bottomWall.transform.SetParent(floorRoot.transform);
                bottomWall.transform.position = bottomWallPos;
                SpriteRenderer bWSR = bottomWall.AddComponent<SpriteRenderer>();
                bWSR.sprite = wallSprite;
                bWSR.drawMode = SpriteDrawMode.Tiled;
                bWSR.size = new Vector2(18f, 1f);
                bWSR.sortingOrder = -20;
                if (unlitMat != null) bWSR.sharedMaterial = unlitMat;
                var bCol = bottomWall.AddComponent<BoxCollider2D>();
                bCol.size = new Vector2(17.92f, 0.92f);

                // Top Partition Walls with doorway (Entrance between dining and garden)
                Vector3 topWallLeftPos = GridManager.Instance != null ? GridManager.Instance.GridToWorld(new Vector2Int(7, 16), 7, 1) : new Vector3(-5f, 4.5f, 0f);
                GameObject topWallL = new GameObject("Wall_Top_Left");
                topWallL.transform.SetParent(floorRoot.transform);
                topWallL.transform.position = topWallLeftPos;
                SpriteRenderer tWLSR = topWallL.AddComponent<SpriteRenderer>();
                tWLSR.sprite = wallSprite;
                tWLSR.drawMode = SpriteDrawMode.Tiled;
                tWLSR.size = new Vector2(7f, 1f);
                tWLSR.sortingOrder = -20;
                if (unlitMat != null) tWLSR.sharedMaterial = unlitMat;
                var tlCol = topWallL.AddComponent<BoxCollider2D>();
                tlCol.size = new Vector2(6.92f, 0.92f);

                Vector3 topWallRightPos = GridManager.Instance != null ? GridManager.Instance.GridToWorld(new Vector2Int(18, 16), 7, 1) : new Vector3(5f, 4.5f, 0f);
                GameObject topWallR = new GameObject("Wall_Top_Right");
                topWallR.transform.SetParent(floorRoot.transform);
                topWallR.transform.position = topWallRightPos;
                SpriteRenderer tWRSR = topWallR.AddComponent<SpriteRenderer>();
                tWRSR.sprite = wallSprite;
                tWRSR.drawMode = SpriteDrawMode.Tiled;
                tWRSR.size = new Vector2(7f, 1f);
                tWRSR.sortingOrder = -20;
                if (unlitMat != null) tWRSR.sharedMaterial = unlitMat;
                var trCol = topWallR.AddComponent<BoxCollider2D>();
                trCol.size = new Vector2(6.92f, 0.92f);
            }
        }

        private void SpawnSpecialistVendorBuildings(Sprite stallSprite)
        {
            if (respectAuthoredWorldLayout)
            {
                Debug.Log("[RestaurantBootstrap] respectAuthoredWorldLayout activo: Se respetan los puestos y tiendas colocados en la escena del Editor.");
                return;
            }

            var allNPCs = Resources.LoadAll<NPCSO>("NPC");
            var npcMap = new Dictionary<string, NPCSO>();
            if (allNPCs != null)
            {
                foreach (var npc in allNPCs)
                {
                    if (npc != null && !string.IsNullOrEmpty(npc.npcID))
                        npcMap[npc.npcID] = npc;
                }
            }

            var shops = new[]
            {
                new { objectName = "Tienda_Pescaderia_Marina",    id = "shop_marina",      name = "Pescadería de Marina",       npcId = "npc_marina",      x = -18f, y = 21f, pos = new Vector2Int(1, 20),  minLevel = 2 },
                new { objectName = "Tienda_Carniceria_Bruno",     id = "shop_bruno",       name = "Carnicería de Bruno",        npcId = "npc_bruno",       x = -12f, y = 21f, pos = new Vector2Int(5, 20),  minLevel = 1 },
                new { objectName = "Tienda_Verduleria_Elena",     id = "shop_elena",       name = "Verdulería de Elena",        npcId = "npc_elena",       x = -6f,  y = 21f, pos = new Vector2Int(9, 20),  minLevel = 1 },
                new { objectName = "Tienda_Panaderia_Tomas",      id = "shop_tomas",       name = "Panadería de Tomás",         npcId = "npc_tomas",       x = 0f,   y = 21f, pos = new Vector2Int(13, 20), minLevel = 1 },
                new { objectName = "Tienda_Especias_Condimentos", id = "shop_condimentos", name = "Especias del Valle",         npcId = "npc_condimentos", x = 6f,   y = 21f, pos = new Vector2Int(17, 20), minLevel = 1 },
                new { objectName = "Tienda_Bazar_Amelia",         id = "shop_amelia",      name = "Bazar de Amelia",            npcId = "npc_amelia",      x = 12f,  y = 21f, pos = new Vector2Int(21, 20), minLevel = 3 },
                new { objectName = "Tienda_Queseria_Sofia",       id = "shop_sofia",       name = "Quesería de Sofía",          npcId = "npc_sofia",       x = 18f,  y = 21f, pos = new Vector2Int(25, 20), minLevel = 2 }
            };

            foreach (var s in shops)
            {
                if (GridManager.Instance != null && !GridManager.Instance.IsPlacementInsideGrid(s.pos, 3, 2))
                {
                    Debug.LogError($"[RestaurantBootstrap] Posición inválida fuera del grid para {s.name} en {s.pos}. Omitiendo spawn.");
                    continue;
                }

                npcMap.TryGetValue(s.npcId, out NPCSO npc);
                GameObject shopGO = new GameObject(s.objectName);
                Vector3 worldPos = new Vector3(s.x, s.y, 0f);
                shopGO.transform.position = worldPos;

                VendorBuilding vb = shopGO.AddComponent<VendorBuilding>();
                vb.Setup(s.id, s.name, npc, s.pos, stallSprite, s.minLevel);
                shopGO.transform.position = worldPos;

                vb.ConfigureStorefrontColliders();
            }
        }

        private void SpawnMerchantStall(Vector2Int gridPos, Sprite stallSprite)
        {
            GameObject stallGO = new GameObject("MerchantStall_Physical");
            Vector3 worldPos = GridManager.Instance != null 
                ? GridManager.Instance.GridToWorld(gridPos, 3, 2) 
                : new Vector3(-6.5f, 6.5f, 0f);
            stallGO.transform.position = worldPos;

            SpriteRenderer sr = stallGO.AddComponent<SpriteRenderer>();
            sr.sprite = stallSprite;
            sr.sortingOrder = 5;

            BoxCollider2D col = stallGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3f, 2.5f);
            col.offset = new Vector2(0f, 0.2f);

            MerchantStall stall = stallGO.AddComponent<MerchantStall>();
            stall.stallRenderer = sr;

            // Floating sign above stall (Cartel casero de madera artesanal)
            GameObject signGO = new GameObject("Stall_Sign");
            signGO.transform.SetParent(stallGO.transform, false);
            signGO.transform.localPosition = new Vector3(0f, 1.65f, 0f);
            signGO.transform.localScale = Vector3.one;

            SpriteRenderer signSR = signGO.AddComponent<SpriteRenderer>();
            signSR.sprite = (Resources.Load<Sprite>("Exterior/sign_stall_wood") is var spriteRef && spriteRef != null ? spriteRef
                         : Resources.Load<Sprite>("Exterior/sign_wooden_rustic"));
            signSR.sortingOrder = 20;

            GameObject textGO = new GameObject("SignText");
            textGO.transform.SetParent(signGO.transform, false);
            textGO.transform.localPosition = new Vector3(0f, 0.16f, -0.02f);

            TextMesh tm = textGO.AddComponent<TextMesh>();
            Font cozyFont = UIFontHelper.GetCozyFont();
            if (cozyFont != null) tm.font = cozyFont;
            tm.text = "TIENDA\n[Tocar]";
            tm.characterSize = 0.016f;
            tm.fontSize = 26;
            tm.fontStyle = FontStyle.Bold;
            tm.lineSpacing = 0.92f;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.25f, 0.15f, 0.08f, 1f);
            MeshRenderer mr = textGO.GetComponent<MeshRenderer>();
            if (cozyFont != null && cozyFont.material != null) mr.material = cozyFont.material;
            mr.sortingOrder = 21;

            stall.floatingIndicator = signGO;

            // Spawn NPC Vendor next to the physical stall
            NPCSO elenaData = Resources.Load<NPCSO>("NPC/npc_elena");
            if (elenaData == null)
            {
                var allNPCs = Resources.LoadAll<NPCSO>("NPC");
                if (allNPCs != null && allNPCs.Length > 0) elenaData = allNPCs[0];
            }

            if (elenaData != null)
            {
                GameObject npcGO = new GameObject($"NPC_{elenaData.npcName}");
                npcGO.transform.position = worldPos + new Vector3(-0.6f, -0.6f, 0f);

                SpriteRenderer npcSR = npcGO.AddComponent<SpriteRenderer>();
                npcSR.sortingOrder = 7;
                npcSR.sprite = (elenaData.worldSprite != null ? elenaData.worldSprite : elenaData.portrait);

                BoxCollider2D npcCol = npcGO.AddComponent<BoxCollider2D>();
                npcCol.size = new Vector2(1f, 1.4f);

                NPCController npcCtrl = npcGO.AddComponent<NPCController>();
                npcCtrl.npcData = elenaData;
                npcCtrl.characterRenderer = npcSR;
                stall.associatedNPC = npcCtrl;
            }

            if (GridManager.Instance != null)
            {
                GridManager.Instance.SetOccupancy(gridPos.x, gridPos.y, 3, 2, null, true);
            }
        }

        private void EnsureVendorUI()
        {
            if (VendorUI.Instance == null)
            {
                Canvas canvas = GetScreenCanvas();
                if (canvas != null)
                {
                    GameObject vModal = new GameObject("VendorModal_Bootstrap", typeof(RectTransform), typeof(Image), typeof(VendorUI));
                    vModal.transform.SetParent(canvas.transform, false);
                    RectTransform vRT = vModal.GetComponent<RectTransform>();
                    vRT.anchorMin = new Vector2(0.5f, 0.5f);
                    vRT.anchorMax = new Vector2(0.5f, 0.5f);
                    vRT.sizeDelta = new Vector2(700, 520);

                    Image img = vModal.GetComponent<Image>();
                    img.color = new Color(0.12f, 0.14f, 0.18f, 0.98f);

                    VendorUI vUI = vModal.GetComponent<VendorUI>();
                    vUI.panelRoot = vModal;

                    // Title
                    GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
                    titleObj.transform.SetParent(vModal.transform, false);
                    Text titleT = titleObj.GetComponent<Text>();
                    titleT.font = UIFontHelper.GetCozyFont();
                    titleT.fontSize = 24;
                    titleT.fontStyle = FontStyle.Bold;
                    titleT.color = new Color(1f, 0.85f, 0.2f);
                    titleT.text = "Puesto del Proveedor";
                    RectTransform titleRt = titleObj.GetComponent<RectTransform>();
                    titleRt.anchorMin = new Vector2(0.5f, 1f);
                    titleRt.anchorMax = new Vector2(0.5f, 1f);
                    titleRt.anchoredPosition = new Vector2(0, -35);
                    titleRt.sizeDelta = new Vector2(400, 40);
                    vUI.npcNameText = titleT;

                    // Close Button
                    vUI.closeButton = CreateBootstrapCloseButton(vModal);

                    // Items Container
                    GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
                    contentObj.transform.SetParent(vModal.transform, false);
                    RectTransform contentRt = contentObj.GetComponent<RectTransform>();
                    contentRt.anchorMin = new Vector2(0.05f, 0.05f);
                    contentRt.anchorMax = new Vector2(0.95f, 0.82f);
                    contentRt.offsetMin = Vector2.zero;
                    contentRt.offsetMax = Vector2.zero;

                    var vlg = contentObj.GetComponent<VerticalLayoutGroup>();
                    vlg.spacing = 8;
                    vUI.itemsContainer = contentObj.transform;

                    vModal.SetActive(false);
                }
            }
        }

        private void SpawnCraftingStation(CraftingStationType type, string name, Vector2Int gridPos, Sprite sprite)
        {
            GameObject go = new GameObject($"CraftStation_{name}");
            GameObject stationsRoot = GameObject.Find("--- KITCHEN STATIONS & APPLIANCES ---");
            if (stationsRoot != null) go.transform.SetParent(stationsRoot.transform);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 3;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.5f, 0.8f);
            col.offset = new Vector2(0f, -0.3f);

            string stationID = $"station_{type.ToString().ToLower()}";
            var stationSO = Resources.Load<FurnitureSO>($"Furniture/{stationID}");
            if (stationSO == null)
            {
                stationSO = ScriptableObject.CreateInstance<FurnitureSO>();
                stationSO.furnitureID = stationID;
                stationSO.furnitureName = name;
                stationSO.category = FurnitureCategory.EstacionCrafting;
                stationSO.sizeX = 2;
                stationSO.sizeY = 2;
            }

            CraftingStation station = go.AddComponent<CraftingStation>();
            station.stationType = type;
            station.stationName = name;
            station.stationRenderer = sr;
            station.Setup(stationSO, gridPos);

            // Floating ready indicator
            GameObject indicatorGO = new GameObject("ReadyIndicator");
            indicatorGO.transform.SetParent(go.transform, false);
            indicatorGO.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            SpriteRenderer indSR = indicatorGO.AddComponent<SpriteRenderer>();
            indSR.sortingOrder = 20;
            indicatorGO.SetActive(false);
            station.readyIndicator = indSR;

            if (BuildManager.Instance is var buildManagerRef && buildManagerRef != null) buildManagerRef.activeFurniture.Add(station);
            if (CraftingManager.Instance is var craftingManagerRef && craftingManagerRef != null) craftingManagerRef.RegisterStation(station);
        }

        private void EnsureCraftingUI()
        {
            if (CraftingUI.Instance == null)
            {
                Canvas canvas = GetScreenCanvas();
                if (canvas != null)
                {
                    GameObject cModal = new GameObject("CraftingModal_Bootstrap", typeof(RectTransform), typeof(Image), typeof(CraftingUI));
                    cModal.transform.SetParent(canvas.transform, false);
                    RectTransform cRT = cModal.GetComponent<RectTransform>();
                    cRT.anchorMin = new Vector2(0.5f, 0.5f);
                    cRT.anchorMax = new Vector2(0.5f, 0.5f);
                    cRT.sizeDelta = new Vector2(700, 520);

                    Image img = cModal.GetComponent<Image>();
                    img.color = new Color(0.13f, 0.12f, 0.18f, 0.98f);

                    CraftingUI cUI = cModal.GetComponent<CraftingUI>();
                    cUI.panelRoot = cModal;

                    // Title
                    GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
                    titleObj.transform.SetParent(cModal.transform, false);
                    Text titleT = titleObj.GetComponent<Text>();
                    titleT.font = UIFontHelper.GetCozyFont();
                    titleT.fontSize = 24;
                    titleT.fontStyle = FontStyle.Bold;
                    titleT.color = new Color(1f, 0.85f, 0.2f);
                    titleT.text = "Estación de Elaboración";
                    RectTransform titleRt = titleObj.GetComponent<RectTransform>();
                    titleRt.anchorMin = new Vector2(0.5f, 1f);
                    titleRt.anchorMax = new Vector2(0.5f, 1f);
                    titleRt.anchoredPosition = new Vector2(0, -35);
                    titleRt.sizeDelta = new Vector2(400, 40);
                    cUI.titleText = titleT;

                    // Close Button
                    cUI.closeButton = CreateBootstrapCloseButton(cModal);

                    // Items Container
                    GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup));
                    contentObj.transform.SetParent(cModal.transform, false);
                    RectTransform contentRt = contentObj.GetComponent<RectTransform>();
                    contentRt.anchorMin = new Vector2(0.05f, 0.05f);
                    contentRt.anchorMax = new Vector2(0.95f, 0.82f);
                    contentRt.offsetMin = Vector2.zero;
                    contentRt.offsetMax = Vector2.zero;

                    var vlg = contentObj.GetComponent<VerticalLayoutGroup>();
                    vlg.spacing = 8;
                    cUI.recipesContainer = contentObj.transform;

                    cModal.SetActive(false);
                }
            }
        }

        private void EnsureCropSelectionUI()
        {
            if (CropSelectionUI.Instance == null)
            {
                Canvas canvas = GetScreenCanvas();
                if (canvas != null)
                {
                    GameObject cropModal = new GameObject("CropSelectionModal_Bootstrap", typeof(RectTransform), typeof(CropSelectionUI));
                    cropModal.transform.SetParent(canvas.transform, false);
                    var cropUI = cropModal.GetComponent<CropSelectionUI>();
                    cropUI.EnsureLayoutIntegrity();
                    cropModal.SetActive(false);
                }
            }
        }

        private void EnsureHUDIfMissing()
        {
            if (HUDController.Instance != null) return;
            if (FindAnyObjectByType<HUDController>(FindObjectsInactive.Include) != null) return;

            var canvasGO = new GameObject("HUD_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGO.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var hudGO = new GameObject("HUD", typeof(RectTransform));
            hudGO.transform.SetParent(canvasGO.transform, false);
            var hudRT = hudGO.GetComponent<RectTransform>();
            hudRT.anchorMin = Vector2.zero;
            hudRT.anchorMax = Vector2.one;
            hudRT.offsetMin = Vector2.zero;
            hudRT.offsetMax = Vector2.zero;

            var hud = hudGO.AddComponent<HUDController>();
            Font font = UIFontHelper.GetCozyFont();

            Text MakeText(string objName, string initialText)
            {
                var go = new GameObject(objName, typeof(RectTransform), typeof(Text));
                go.transform.SetParent(hudGO.transform, false);
                var txt = go.GetComponent<Text>();
                txt.font = font;
                txt.text = initialText;
                txt.raycastTarget = false;
                return txt;
            }

            hud.levelText = MakeText("LevelText", "Nivel 1");
            hud.coinsText = MakeText("CoinsText", "$0");
            hud.reputationText = MakeText("ReputationText", "0");
            hud.xpText = MakeText("XPText", "0 / 100 XP");

            var sliderGO = new GameObject("XPSlider", typeof(RectTransform), typeof(Slider));
            sliderGO.transform.SetParent(hudGO.transform, false);
            var bgGO = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bgGO.transform.SetParent(sliderGO.transform, false);
            var bgRT = bgGO.GetComponent<RectTransform>();
            bgRT.anchorMin = Vector2.zero;
            bgRT.anchorMax = Vector2.one;
            bgRT.offsetMin = Vector2.zero;
            bgRT.offsetMax = Vector2.zero;
            bgGO.GetComponent<Image>().raycastTarget = false;

            var fillAreaGO = new GameObject("Fill Area", typeof(RectTransform));
            fillAreaGO.transform.SetParent(sliderGO.transform, false);
            var fillAreaRT = fillAreaGO.GetComponent<RectTransform>();
            fillAreaRT.anchorMin = Vector2.zero;
            fillAreaRT.anchorMax = Vector2.one;
            fillAreaRT.offsetMin = Vector2.zero;
            fillAreaRT.offsetMax = Vector2.zero;

            var fillGO = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGO.transform.SetParent(fillAreaGO.transform, false);
            var fillRT = fillGO.GetComponent<RectTransform>();
            fillRT.anchorMin = Vector2.zero;
            fillRT.anchorMax = Vector2.one;
            fillRT.offsetMin = Vector2.zero;
            fillRT.offsetMax = Vector2.zero;
            fillGO.GetComponent<Image>().raycastTarget = false;

            var slider = sliderGO.GetComponent<Slider>();
            slider.fillRect = fillRT;
            slider.interactable = false;
            slider.transition = Selectable.Transition.None;
            hud.xpSlider = slider;
        }

        private void EnsureTutorialUI()
        {
            if (IsCityScene()) return;
            var save = (SaveManager.ExistingInstance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save?.tutorialCompleted ?? (PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1)) return;

            if (TutorialUI.Instance == null)
            {
                Canvas canvas = GetScreenCanvas();
                if (canvas != null)
                {
                    GameObject tutGO = new GameObject("TutorialBanner_Bootstrap", typeof(RectTransform));
                    tutGO.transform.SetParent(canvas.transform, false);
                    TutorialUI tutUI = tutGO.AddComponent<TutorialUI>();
                    tutUI.EnsureVisualHierarchy();
                }
            }
        }

        private void SpawnInitialExpansionSigns()
        {
            var expansions = Resources.LoadAll<ExpansionSO>("Expansions");

            foreach (var exp in expansions)
            {
                if (exp == null) continue;

                // EXP_KITCHEN2: exp_kitchen no se vende hasta que exista su sala interior:
                // hoy el jugador pagaría 47 630 de oro sin ver ningún beneficio. Se conserva
                // el asset y las partidas antiguas que ya la tienen comprada siguen cargando.
                // Reactivar la venta con ExpansionCatalogGate.KitchenExpansionSellable = true.
                if (!ExpansionCatalogGate.IsSellable(exp.expansionID)) continue;

                if (ExpansionManager.Instance != null && ExpansionManager.Instance.IsExpansionUnlocked(exp.expansionID))
                {
                    continue;
                }

                // Check if sign already exists in scene
                string signName = $"ExpansionSign_{exp.expansionID}";
                if (GameObject.Find(signName) == null)
                {
                    string signId = exp.expansionID.Replace("exp_", "");
                    Sprite signSprite = GetOrCreateFallbackSprite($"Construction/sign_expansion_{signId}.png", () =>
                                        GetOrCreateFallbackSprite($"Construction/sign_expansion_{exp.expansionID}.png", () =>
                                        GetOrCreateFallbackSprite("Environment/sign_cartel_casero_standing.png", () =>
                                        GetOrCreateFallbackSprite("Construction/sign_wood.png", () => CreatePixelSprite(56, 48, new Color(0.75f, 0.55f, 0.25f), false)))));
                    SpawnExpansionSign(exp, signSprite);
                }
            }
        }

        private void SpawnExpansionSign(ExpansionSO exp, Sprite signSprite)
        {
            GameObject signGO = new GameObject($"ExpansionSign_{exp.expansionID}");
            signGO.transform.position = new Vector3(exp.worldSignPosition.x, exp.worldSignPosition.y, 0f);

            SpriteRenderer sr = signGO.AddComponent<SpriteRenderer>();
            sr.sprite = signSprite;
            sr.sortingOrder = 5;

            BoxCollider2D col = signGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3.5f, 3.0f);
            col.isTrigger = true;

            ExpansionSign sign = signGO.AddComponent<ExpansionSign>();
            sign.expansionData = exp;
            sign.dedicatedSignSprite = signSprite;
            sign.signRenderer = sr;

            // Add subtle floating gold star
            GameObject starGO = new GameObject("FloatingIcon");
            starGO.transform.SetParent(signGO.transform, false);
            starGO.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            SpriteRenderer starSR = starGO.AddComponent<SpriteRenderer>();
            starSR.sprite = GetOrCreateFallbackSprite("UI/star.png", () => CreatePixelSprite(16, 16, new Color(1f, 0.85f, 0.2f), false));
            starSR.sortingOrder = 10;
            sign.floatingIcon = starSR;

            if (ExpansionManager.Instance != null)
            {
                ExpansionManager.Instance.RegisterSign(sign);
            }
        }

        private void EnsureExpansionUI()
        {
            if (Object.FindAnyObjectByType<ExpansionUI>(FindObjectsInactive.Include) == null)
            {
                Canvas canvas = GetScreenCanvas();
                if (canvas != null)
                {
                    GameObject expModal = new GameObject("ExpansionModal_Bootstrap", typeof(RectTransform), typeof(Image), typeof(ExpansionUI));
                    expModal.transform.SetParent(canvas.transform, false);
                    RectTransform expRT = expModal.GetComponent<RectTransform>();
                    expRT.anchorMin = new Vector2(0.5f, 0.5f);
                    expRT.anchorMax = new Vector2(0.5f, 0.5f);
                    expRT.sizeDelta = new Vector2(620, 460);

                    Image img = expModal.GetComponent<Image>();
                    img.color = new Color(0.12f, 0.14f, 0.20f, 0.98f);

                    ExpansionUI expUI = expModal.GetComponent<ExpansionUI>();
                    expUI.panelRoot = expModal;

                    Font defaultFont = UIFontHelper.GetCozyFont();

                    // Title
                    GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
                    titleObj.transform.SetParent(expModal.transform, false);
                    Text titleT = titleObj.GetComponent<Text>();
                    titleT.font = defaultFont;
                    titleT.fontSize = 24;
                    titleT.fontStyle = FontStyle.Bold;
                    titleT.color = new Color(1f, 0.85f, 0.25f);
                    titleT.alignment = TextAnchor.MiddleCenter;
                    titleT.text = "Expansión de la Villa";
                    RectTransform titleRt = titleObj.GetComponent<RectTransform>();
                    titleRt.anchorMin = new Vector2(0.5f, 1f);
                    titleRt.anchorMax = new Vector2(0.5f, 1f);
                    titleRt.anchoredPosition = new Vector2(0, -40);
                    titleRt.sizeDelta = new Vector2(480, 40);
                    expUI.titleText = titleT;

                    // Close Button
                    expUI.closeButton = CreateBootstrapCloseButton(expModal);

                    // Description
                    GameObject descObj = new GameObject("Desc", typeof(RectTransform), typeof(Text));
                    descObj.transform.SetParent(expModal.transform, false);
                    Text descT = descObj.GetComponent<Text>();
                    descT.font = defaultFont;
                    descT.fontSize = 17;
                    descT.color = new Color(0.9f, 0.92f, 0.95f);
                    descT.alignment = TextAnchor.MiddleCenter;
                    descT.text = "Desbloquea este nuevo terreno para expandir tu villa.";
                    RectTransform descRt = descObj.GetComponent<RectTransform>();
                    descRt.anchorMin = new Vector2(0.5f, 0.5f);
                    descRt.anchorMax = new Vector2(0.5f, 0.5f);
                    descRt.anchoredPosition = new Vector2(0, 30);
                    descRt.sizeDelta = new Vector2(500, 70);
                    expUI.descriptionText = descT;

                    // Requirements (Level & Cost)
                    GameObject levelObj = new GameObject("LevelReq", typeof(RectTransform), typeof(Text));
                    levelObj.transform.SetParent(expModal.transform, false);
                    Text levelT = levelObj.GetComponent<Text>();
                    levelT.font = defaultFont;
                    levelT.fontSize = 17;
                    levelT.alignment = TextAnchor.MiddleCenter;
                    RectTransform levelRt = levelObj.GetComponent<RectTransform>();
                    levelRt.anchorMin = new Vector2(0.5f, 0.5f);
                    levelRt.anchorMax = new Vector2(0.5f, 0.5f);
                    levelRt.anchoredPosition = new Vector2(0, -40);
                    levelRt.sizeDelta = new Vector2(450, 30);
                    expUI.levelRequirementText = levelT;

                    GameObject costObj = new GameObject("CostText", typeof(RectTransform), typeof(Text));
                    costObj.transform.SetParent(expModal.transform, false);
                    Text costT = costObj.GetComponent<Text>();
                    costT.font = defaultFont;
                    costT.fontSize = 18;
                    costT.fontStyle = FontStyle.Bold;
                    costT.alignment = TextAnchor.MiddleCenter;
                    RectTransform costRt = costObj.GetComponent<RectTransform>();
                    costRt.anchorMin = new Vector2(0.5f, 0.5f);
                    costRt.anchorMax = new Vector2(0.5f, 0.5f);
                    costRt.anchoredPosition = new Vector2(0, -80);
                    costRt.sizeDelta = new Vector2(450, 35);
                    expUI.costText = costT;

                    // Unlock Button
                    GameObject unlockBtnObj = new GameObject("UnlockBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                    unlockBtnObj.transform.SetParent(expModal.transform, false);
                    RectTransform unlockRt = unlockBtnObj.GetComponent<RectTransform>();
                    unlockRt.anchorMin = new Vector2(0.5f, 0f);
                    unlockRt.anchorMax = new Vector2(0.5f, 0f);
                    unlockRt.anchoredPosition = new Vector2(0, 50);
                    unlockRt.sizeDelta = new Vector2(240, 52);
                    unlockBtnObj.GetComponent<Image>().color = new Color(0.25f, 0.75f, 0.35f);
                    expUI.unlockButton = unlockBtnObj.GetComponent<Button>();

                    GameObject btnTxtObj = new GameObject("BtnText", typeof(RectTransform), typeof(Text));
                    btnTxtObj.transform.SetParent(unlockBtnObj.transform, false);
                    Text btnT = btnTxtObj.GetComponent<Text>();
                    btnT.font = defaultFont;
                    btnT.fontSize = 18;
                    btnT.fontStyle = FontStyle.Bold;
                    btnT.color = Color.white;
                    btnT.alignment = TextAnchor.MiddleCenter;
                    btnT.text = "¡Desbloquear Zona!";
                    RectTransform btnTxtRt = btnTxtObj.GetComponent<RectTransform>();
                    btnTxtRt.anchorMin = Vector2.zero;
                    btnTxtRt.anchorMax = Vector2.one;
                    btnTxtRt.offsetMin = Vector2.zero;
                    btnTxtRt.offsetMax = Vector2.zero;
                    expUI.unlockButtonText = btnT;

                    expModal.SetActive(false);
                }
            }
        }

        private Button CreateBootstrapCloseButton(GameObject parentModal)
        {
            GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            closeBtnObj.transform.SetParent(parentModal.transform, false);
            RectTransform closeRt = closeBtnObj.GetComponent<RectTransform>();
            closeRt.anchorMin = new Vector2(1f, 1f);
            closeRt.anchorMax = new Vector2(1f, 1f);
            closeRt.pivot = new Vector2(1f, 1f);
            closeRt.anchoredPosition = new Vector2(-14f, -14f);
            closeRt.sizeDelta = new Vector2(46f, 46f);
            closeBtnObj.GetComponent<Image>().color = new Color(0.90f, 0.22f, 0.22f, 1f);

            GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
            textObj.transform.SetParent(closeBtnObj.transform, false);
            RectTransform textRt = textObj.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = Vector2.zero;
            textRt.offsetMax = Vector2.zero;
            Text textT = textObj.GetComponent<Text>();
            textT.font = UIFontHelper.GetCozyFont();
            textT.fontSize = 22;
            textT.fontStyle = FontStyle.Bold;
            textT.color = Color.white;
            textT.alignment = TextAnchor.MiddleCenter;
            textT.text = "X";
            textT.raycastTarget = false;

            Shadow shadow = textObj.GetComponent<Shadow>();
            shadow.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            Button btn = closeBtnObj.GetComponent<Button>();
            UIFontHelper.SetupButton(btn);
            return btn;
        }
    }
}
