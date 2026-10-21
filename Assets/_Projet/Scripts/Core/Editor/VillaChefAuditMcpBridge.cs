#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Puente local para auditorias dirigidas por un cliente MCP.
    /// Intercambia JSON exclusivamente dentro de Library/VillaChefAuditMcp.
    /// </summary>
    [InitializeOnLoad]
    public static class VillaChefAuditMcpBridge
    {
        [Serializable]
        private sealed class AuditRequest
        {
            public string id = string.Empty;
            public string action = string.Empty;
            public string scene = string.Empty;
            public string target = string.Empty;
            public float value = 0f;
            public int width = 0;
            public int height = 0;
            public string filename = string.Empty;
        }

        [Serializable]
        private sealed class AuditResponse
        {
            public string id;
            public bool ok;
            public string message;
            public string action;
            public string scene;
            public bool isPlaying;
            public bool isPaused;
            public int screenWidth;
            public int screenHeight;
            public string capturePath;
            public string captureSource;
            public string projectPath;
            public List<string> details = new List<string>();
        }

        [Serializable]
        private sealed class AuditHeartbeat
        {
            public string timestampUtc;
            public string projectPath;
            public bool isPlaying;
            public string scene;
        }

        private const string PendingSessionIdKey = "VDC.AuditMcp.PendingSessionId";
        private const string PendingSessionSceneKey = "VDC.AuditMcp.PendingSessionScene";
        private const string PendingSessionStartedKey = "VDC.AuditMcp.PendingSessionStarted";
        private const string PendingSessionWidthKey = "VDC.AuditMcp.PendingSessionWidth";
        private const string PendingSessionHeightKey = "VDC.AuditMcp.PendingSessionHeight";
        private const string PendingSessionResolutionAppliedKey = "VDC.AuditMcp.PendingSessionResolutionApplied";
        private const string PreviousPlayModeStartSceneKey = "VDC.AuditMcp.PreviousPlayModeStartScene";
        private static readonly string Root = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "VillaChefAuditMcp");
        private static readonly string Requests = Path.Combine(Root, "requests");
        private static readonly string Responses = Path.Combine(Root, "responses");
        private static readonly string Captures = Path.Combine(Root, "captures");
        private static double nextPoll;
        private static string pendingCaptureId;
        private static string pendingCapturePath;
        private static double pendingCaptureDeadline;
        private static string pendingDelayId;
        private static double pendingDelayDeadline;

        static VillaChefAuditMcpBridge()
        {
            Directory.CreateDirectory(Requests);
            Directory.CreateDirectory(Responses);
            Directory.CreateDirectory(Captures);
            EditorApplication.update += Update;
            WriteHeartbeat();
        }

        [MenuItem("Tools/Villa del Chef/QA/MCP/Open Bridge Folder")]
        private static void OpenBridgeFolder()
        {
            EditorUtility.RevealInFinder(Root);
        }

        private static void Update()
        {
            if (EditorApplication.timeSinceStartup < nextPoll) return;
            nextPoll = EditorApplication.timeSinceStartup + 0.1d;
            WriteHeartbeat();
            CompletePendingSession();
            CompletePendingCapture();
            CompletePendingDelay();
            if (!string.IsNullOrEmpty(pendingCaptureId) || !string.IsNullOrEmpty(pendingDelayId)) return;

            string requestPath = Directory.GetFiles(Requests, "*.json")
                .OrderBy(File.GetCreationTimeUtc)
                .FirstOrDefault();
            if (string.IsNullOrEmpty(requestPath)) return;

            try
            {
                AuditRequest request = JsonUtility.FromJson<AuditRequest>(File.ReadAllText(requestPath));
                File.Delete(requestPath);
                if (request == null || string.IsNullOrWhiteSpace(request.id) || string.IsNullOrWhiteSpace(request.action)) return;
                Execute(request);
            }
            catch (Exception exception)
            {
                string fallbackId = Path.GetFileNameWithoutExtension(requestPath);
                TryDelete(requestPath);
                WriteResponse(CreateResponse(fallbackId, "invalid_request", false, exception.Message));
            }
        }

        private static void Execute(AuditRequest request)
        {
            string action = request.action.Trim().ToLowerInvariant();
            if (action == "status")
            {
                WriteResponse(CreateResponse(request.id, action, true, "Estado de Unity obtenido."));
                return;
            }

            if (action == "start_session")
            {
                StartSession(request);
                return;
            }

            if (action == "stop_session")
            {
                // La respuesta debe escribirse antes de solicitar el cambio de dominio.
                // Si ExitPlaymode se llama primero, Unity puede recargar scripts y perder
                // la respuesta, dejando al cliente MCP esperando hasta el timeout.
                WriteResponse(CreateResponse(request.id, action, true, "Solicitud de salida de Play Mode enviada."));
                EditorApplication.delayCall += () =>
                {
                    RestorePlayModeStartScene();
                    if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
                };
                return;
            }

            if (!EditorApplication.isPlaying)
            {
                WriteResponse(CreateResponse(request.id, action, false, "La accion requiere una sesion en Play Mode. Ejecute start_game_session primero."));
                return;
            }

            switch (action)
            {
                case "capture":
                    BeginCapture(request);
                    break;
                case "wait":
                    pendingDelayId = request.id;
                    pendingDelayDeadline = EditorApplication.timeSinceStartup + Math.Max(0.05f, request.value);
                    break;
                case "load_scene":
                    if (string.IsNullOrWhiteSpace(request.scene)) throw new InvalidOperationException("scene es obligatorio.");
                    SceneManager.LoadScene(request.scene);
                    WriteResponse(CreateResponse(request.id, action, true, $"Escena {request.scene} solicitada."));
                    break;
                case "toggle_pause":
                    Require<PauseMenuUI>().SendMessage("TogglePause", SendMessageOptions.RequireReceiver);
                    WriteResponse(CreateResponse(request.id, action, true, "Pausa alternada."));
                    break;
                case "toggle_phone":
                    Require<PhoneUIController>().TogglePhone();
                    WriteResponse(CreateResponse(request.id, action, true, "Telefono alternado."));
                    break;
                case "open_inventory":
                    Require<InventoryUI>().Open();
                    WriteResponse(CreateResponse(request.id, action, true, "Inventario abierto."));
                    break;
                case "open_market":
                    Require<MarketUI>().Open();
                    WriteResponse(CreateResponse(request.id, action, true, "Mercado abierto."));
                    break;
                case "open_story_book":
                    Require<StoryCampaignUI>().Open();
                    WriteResponse(CreateResponse(request.id, action, true, "Libro de historias abierto."));
                    break;
                case "open_album":
                    Require<AlbumUI>().Show();
                    WriteResponse(CreateResponse(request.id, action, true, "Album abierto."));
                    break;
                case "open_staff":
                    StaffMenuUI.CreateFallbackModal();
                    WriteResponse(CreateResponse(request.id, action, true, "Panel de ayudantes abierto."));
                    break;
                case "toggle_build_mode":
                    Require<BuildManager>().ToggleBuildMode();
                    WriteResponse(CreateResponse(request.id, action, true, "Modo construccion alternado."));
                    break;
                case "trigger_frenzy":
                    Require<FrenzyManager>().TriggerFrenzy(request.value > 0f ? request.value : 30f);
                    WriteResponse(CreateResponse(request.id, action, true, "Frenesi activado."));
                    break;
                case "end_frenzy":
                    Require<FrenzyManager>().EndFrenzy();
                    WriteResponse(CreateResponse(request.id, action, true, "Frenesi finalizado."));
                    break;
                case "show_tutorial":
                    ShowTutorial();
                    WriteResponse(CreateResponse(request.id, action, true, "Tutorial mostrado en el primer paso."));
                    break;
                case "hide_tutorial":
                    HideTutorial();
                    WriteResponse(CreateResponse(request.id, action, true, "Tutorial ocultado."));
                    break;
                case "open_cooking_station":
                    OpenCookingStation(request.target);
                    WriteResponse(CreateResponse(request.id, action, true, "Panel de cocina abierto."));
                    break;
                case "close_cooking_station":
                    Require<CookStationUI>().Close();
                    WriteResponse(CreateResponse(request.id, action, true, "Panel de cocina cerrado."));
                    break;
                case "audit_phone_scroll":
                    WriteResponse(AuditPhoneScroll(request.id, action));
                    break;
                case "prepare_build_ghost":
                    PrepareBuildGhost(request.target);
                    WriteResponse(CreateResponse(request.id, action, true, "Fantasma de construccion preparado."));
                    break;
                case "rotate_build_selection":
                    Require<BuildManager>().RotateSelection();
                    WriteResponse(CreateResponse(request.id, action, true, "Seleccion de construccion rotada 90 grados."));
                    break;
                case "close_overlays":
                    CloseOverlays();
                    WriteResponse(CreateResponse(request.id, action, true, "Interfaces superpuestas cerradas."));
                    break;
                case "open_restaurant":
                    Require<RestaurantOperatingManager>().OpenRestaurant();
                    WriteResponse(CreateResponse(request.id, action, true, "Restaurante abierto."));
                    break;
                case "close_restaurant":
                    Require<RestaurantOperatingManager>().CloseRestaurant();
                    WriteResponse(CreateResponse(request.id, action, true, "Restaurante cerrado."));
                    break;
                case "spawn_customer":
                    GameObject customer = Require<CustomerManager>().CreateSingleCustomerInstance(false)?.gameObject;
                    WriteResponse(CreateResponse(request.id, action, customer != null, customer != null ? $"Cliente creado: {customer.name}." : "No fue posible crear un cliente."));
                    break;
                case "stage_customer_at_door":
                    StageCustomerAtDoor();
                    WriteResponse(CreateResponse(request.id, action, true, "Cliente situado junto a la puerta para validar apertura por proximidad."));
                    break;
                case "set_world_time":
                    SetWorldTime(request.value);
                    WriteResponse(CreateResponse(request.id, action, true, $"Hora del mundo ajustada a {WorldClockManager.Instance.GetFormattedTimeString()}."));
                    break;
                case "focus_object":
                    FocusObject(request.target, request.value <= 0f ? 2f : request.value);
                    WriteResponse(CreateResponse(request.id, action, true, $"Camara enfocada en {request.target}."));
                    break;
                case "click_ui":
                    ClickUi(request.target);
                    WriteResponse(CreateResponse(request.id, action, true, $"Boton UI pulsado: {request.target}."));
                    break;
                case "click_screen":
                    ClickScreen(request.width, request.height);
                    WriteResponse(CreateResponse(request.id, action, true, $"Clic UI enviado en ({request.width}, {request.height})."));
                    break;
                default:
                    WriteResponse(CreateResponse(request.id, action, false, $"Accion no soportada: {action}."));
                    break;
            }
        }

        private static void StartSession(AuditRequest request)
        {
            string scene = string.IsNullOrWhiteSpace(request.scene) ? "02_Restaurant" : request.scene;
            int width = request.width > 0 ? request.width : 1920;
            int height = request.height > 0 ? request.height : 1080;
            string scenePath = scene.EndsWith(".unity", StringComparison.OrdinalIgnoreCase)
                ? scene
                : $"Assets/_Projet/Scenes/{scene}.unity";
            if (!File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, scenePath)))
                throw new FileNotFoundException($"No existe la escena {scenePath}.");

            ConfigureGameView(width, height);
            OverridePlayModeStartScene();
            SessionState.SetString(PendingSessionIdKey, request.id);
            SessionState.SetString(PendingSessionSceneKey, Path.GetFileNameWithoutExtension(scene));
            SessionState.SetFloat(PendingSessionStartedKey, (float)EditorApplication.timeSinceStartup);
            SessionState.SetInt(PendingSessionWidthKey, width);
            SessionState.SetInt(PendingSessionHeightKey, height);
            SessionState.SetBool(PendingSessionResolutionAppliedKey, false);
            if (EditorApplication.isPlaying)
            {
                if (SceneManager.GetActiveScene().name != scene) SceneManager.LoadScene(scene);
                return;
            }

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        private static void OverridePlayModeStartScene()
        {
            SceneAsset previous = EditorSceneManager.playModeStartScene;
            if (previous != null && !SessionState.GetBool(PreviousPlayModeStartSceneKey + ".Stored", false))
            {
                SessionState.SetString(PreviousPlayModeStartSceneKey, AssetDatabase.GetAssetPath(previous));
                SessionState.SetBool(PreviousPlayModeStartSceneKey + ".Stored", true);
            }
            EditorSceneManager.playModeStartScene = null;
        }

        private static void RestorePlayModeStartScene()
        {
            if (!SessionState.GetBool(PreviousPlayModeStartSceneKey + ".Stored", false)) return;
            string path = SessionState.GetString(PreviousPlayModeStartSceneKey, string.Empty);
            EditorSceneManager.playModeStartScene = string.IsNullOrEmpty(path)
                ? null
                : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
            SessionState.EraseString(PreviousPlayModeStartSceneKey);
            SessionState.EraseBool(PreviousPlayModeStartSceneKey + ".Stored");
        }

        private static void CompletePendingSession()
        {
            string id = SessionState.GetString(PendingSessionIdKey, string.Empty);
            if (string.IsNullOrEmpty(id) || !EditorApplication.isPlaying) return;
            string expected = SessionState.GetString(PendingSessionSceneKey, "02_Restaurant");
            int width = SessionState.GetInt(PendingSessionWidthKey, 1920);
            int height = SessionState.GetInt(PendingSessionHeightKey, 1080);
            if (!SessionState.GetBool(PendingSessionResolutionAppliedKey, false))
            {
                Screen.SetResolution(width, height, false);
                SessionState.SetBool(PendingSessionResolutionAppliedKey, true);
                return;
            }
            if (SceneManager.GetActiveScene().name != expected) return;
            bool resolutionReady = Screen.width == width && Screen.height == height;
            float started = SessionState.GetFloat(PendingSessionStartedKey, (float)EditorApplication.timeSinceStartup);
            if (!resolutionReady && EditorApplication.timeSinceStartup - started < 20d) return;

            bool passed = resolutionReady;
            SessionState.EraseString(PendingSessionIdKey);
            SessionState.EraseString(PendingSessionSceneKey);
            SessionState.EraseFloat(PendingSessionStartedKey);
            SessionState.EraseInt(PendingSessionWidthKey);
            SessionState.EraseInt(PendingSessionHeightKey);
            SessionState.EraseBool(PendingSessionResolutionAppliedKey);
            WriteResponse(CreateResponse(id, "start_session", passed,
                passed
                    ? $"Play Mode activo en {expected} a {width}x{height}."
                    : $"Play Mode activo, pero Game View quedo en {Screen.width}x{Screen.height}; se esperaba {width}x{height}."));
        }

        private static void BeginCapture(AuditRequest request)
        {
            string filename = Path.GetFileName(string.IsNullOrWhiteSpace(request.filename)
                ? $"audit_{DateTime.Now:yyyyMMdd_HHmmss}.png"
                : request.filename);
            if (!filename.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) filename += ".png";
            pendingCapturePath = Path.Combine(Captures, filename);
            TryDelete(pendingCapturePath);
            ScreenCapture.CaptureScreenshot(pendingCapturePath);
            pendingCaptureId = request.id;
            pendingCaptureDeadline = EditorApplication.timeSinceStartup + 12d;
        }

        private static void CompletePendingCapture()
        {
            if (string.IsNullOrEmpty(pendingCaptureId)) return;
            bool ready = File.Exists(pendingCapturePath) && new FileInfo(pendingCapturePath).Length > 128;
            bool timedOut = EditorApplication.timeSinceStartup >= pendingCaptureDeadline;
            if (!ready && !timedOut) return;
            AuditResponse response = CreateResponse(pendingCaptureId, "capture", ready,
                ready ? "Captura del Game View creada." : "La captura no se completo antes del timeout.");
            if (ready)
            {
                response.capturePath = pendingCapturePath;
                response.captureSource = "UnityEngine.ScreenCapture";
            }
            WriteResponse(response);
            pendingCaptureId = null;
            pendingCapturePath = null;
        }

        private static void CompletePendingDelay()
        {
            if (string.IsNullOrEmpty(pendingDelayId) || EditorApplication.timeSinceStartup < pendingDelayDeadline) return;
            WriteResponse(CreateResponse(pendingDelayId, "wait", true, "Espera completada."));
            pendingDelayId = null;
        }

        private static T Require<T>() where T : UnityEngine.Object
        {
            T instance = UnityEngine.Object.FindAnyObjectByType<T>(FindObjectsInactive.Include);
            if (instance == null) throw new InvalidOperationException($"No se encontro {typeof(T).Name} en la escena activa.");
            return instance;
        }

        private static void SetWorldTime(float decimalHour)
        {
            WorldClockManager clock = Require<WorldClockManager>();
            int minutes = Mathf.RoundToInt(Mathf.Repeat(decimalHour, 24f) * 60f) % 1440;
            FieldInfo minutesField = typeof(WorldClockManager).GetField("currentMinutesOfDay", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo evaluate = typeof(WorldClockManager).GetMethod("EvaluateInterval", BindingFlags.Instance | BindingFlags.NonPublic);
            if (minutesField == null || evaluate == null) throw new MissingMemberException("WorldClockManager no expone el estado temporal esperado.");
            minutesField.SetValue(clock, minutes);
            evaluate.Invoke(clock, new object[] { false });
        }

        private static void ShowTutorial()
        {
            TutorialManager manager = Require<TutorialManager>();
            TutorialUI ui = Require<TutorialUI>();
            manager.isTutorialActive = true;
            manager.currentStep = TutorialStep.HarvestFirstCrop;
            ui.gameObject.SetActive(true);
            if (ui.panelRoot != null) ui.panelRoot.SetActive(true);
            ui.EnsureVisualHierarchy();
            MethodInfo handleStep = typeof(TutorialUI).GetMethod("HandleStepChanged", BindingFlags.Instance | BindingFlags.NonPublic);
            handleStep?.Invoke(ui, new object[] { TutorialStep.HarvestFirstCrop,
                "¡Bienvenido a Villa del Chef! Comencemos cosechando tu primer ingrediente fresco." });
            manager.TriggerCurrentStepMessage();
        }

        private static void HideTutorial()
        {
            TutorialUI ui = UnityEngine.Object.FindAnyObjectByType<TutorialUI>(FindObjectsInactive.Include);
            if (ui != null && ui.panelRoot != null) ui.panelRoot.SetActive(false);
        }

        private static void OpenCookingStation(string target)
        {
            CookingStation station = Resources.FindObjectsOfTypeAll<CookingStation>()
                .Where(item => item.gameObject.scene.IsValid() && item.gameObject.activeInHierarchy)
                .FirstOrDefault(item => string.IsNullOrWhiteSpace(target) || item.name.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0);
            if (station == null) throw new InvalidOperationException("No se encontro una estacion de cocina activa.");
            Require<CookStationUI>().OpenForStation(station);
        }

        private static AuditResponse AuditPhoneScroll(string id, string action)
        {
            PhoneUIController phone = Require<PhoneUIController>();
            FieldInfo openedField = typeof(PhoneUIController).GetField("opened", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo scrollField = typeof(PhoneUIController).GetField("contentScroll", BindingFlags.Instance | BindingFlags.NonPublic);
            if (openedField == null || scrollField == null) throw new MissingMemberException("PhoneUIController no expone el estado de scroll esperado.");
            if (!(bool)openedField.GetValue(phone)) phone.TogglePhone();
            ScrollRect scroll = scrollField.GetValue(phone) as ScrollRect;
            if (scroll == null) throw new InvalidOperationException("El telefono no creo su ScrollRect de contenido.");
            Camera camera = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            float before = camera != null && camera.orthographic ? camera.orthographicSize : float.NaN;
            scroll.verticalNormalizedPosition = 0f;
            Canvas.ForceUpdateCanvases();
            float after = camera != null && camera.orthographic ? camera.orthographicSize : float.NaN;
            bool unchanged = float.IsNaN(before) || Mathf.Approximately(before, after);
            AuditResponse response = CreateResponse(id, action, unchanged,
                unchanged ? "Scroll del telefono ejecutado sin alterar el zoom del mundo." : "El scroll del telefono altero el zoom de la camara.");
            response.details.Add($"phoneScroll={scroll.verticalNormalizedPosition:0.###}");
            response.details.Add($"cameraOrthographicSizeBefore={before:0.###}");
            response.details.Add($"cameraOrthographicSizeAfter={after:0.###}");
            return response;
        }

        private static void PrepareBuildGhost(string target)
        {
            FurnitureSO[] furniture = Resources.LoadAll<FurnitureSO>("Furniture");
            FurnitureSO selected = furniture.FirstOrDefault(item => !string.IsNullOrWhiteSpace(target) &&
                    ((item.furnitureID ?? string.Empty).IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0 ||
                     (item.furnitureName ?? string.Empty).IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0))
                ?? furniture.FirstOrDefault(item => item.category == FurnitureCategory.Mesa)
                ?? furniture.FirstOrDefault();
            if (selected == null) throw new InvalidOperationException("No existen FurnitureSO cargables en Resources/Furniture.");
            BuildManager build = Require<BuildManager>();
            build.SelectFurnitureToBuild(selected);
            Camera camera = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            build.UpdateHoverPosition(camera != null ? new Vector3(camera.transform.position.x, camera.transform.position.y, 0f) : Vector3.zero);
        }

        private static void CloseOverlays()
        {
            CookStationUI cook = UnityEngine.Object.FindAnyObjectByType<CookStationUI>(FindObjectsInactive.Include);
            if (cook != null) cook.Close();
            MarketUI market = UnityEngine.Object.FindAnyObjectByType<MarketUI>(FindObjectsInactive.Include);
            if (market != null) market.Close();
            InventoryUI inventory = UnityEngine.Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            if (inventory != null) inventory.Close();
            StoryCampaignUI story = UnityEngine.Object.FindAnyObjectByType<StoryCampaignUI>(FindObjectsInactive.Include);
            if (story != null) story.Close();
            AlbumUI album = UnityEngine.Object.FindAnyObjectByType<AlbumUI>(FindObjectsInactive.Include);
            if (album != null) album.Hide();
            StaffMenuUI staff = UnityEngine.Object.FindAnyObjectByType<StaffMenuUI>(FindObjectsInactive.Include);
            if (staff != null) staff.Close();
            HideTutorial();
            PhoneUIController phone = UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            FieldInfo openedField = typeof(PhoneUIController).GetField("opened", BindingFlags.Instance | BindingFlags.NonPublic);
            if (phone != null && openedField != null && (bool)openedField.GetValue(phone)) phone.TogglePhone();
            BuildManager build = UnityEngine.Object.FindAnyObjectByType<BuildManager>(FindObjectsInactive.Include);
            if (build != null) build.SetBuildMode(false);
        }

        private static void FocusObject(string target, float padding)
        {
            if (string.IsNullOrWhiteSpace(target)) throw new InvalidOperationException("target es obligatorio.");
            GameObject match = ResolveSemanticTarget(target) ?? Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(item => item.scene.IsValid() && item.activeInHierarchy)
                .FirstOrDefault(item => string.Equals(item.name, target, StringComparison.OrdinalIgnoreCase))
                ?? Resources.FindObjectsOfTypeAll<GameObject>()
                    .Where(item => item.scene.IsValid() && item.activeInHierarchy)
                    .FirstOrDefault(item => item.name.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0);
            if (match == null) throw new InvalidOperationException($"No se encontro el objeto {target}.");
            Camera camera = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (camera == null) throw new InvalidOperationException("No existe una camara activa.");
            CameraController2D controller = camera.GetComponent<CameraController2D>() ?? UnityEngine.Object.FindAnyObjectByType<CameraController2D>();
            if (controller != null) controller.enabled = false;
            Renderer[] renderers = match.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers.Length > 0 ? renderers[0].bounds : new Bounds(match.transform.position, Vector3.one);
            foreach (Renderer renderer in renderers.Skip(1)) bounds.Encapsulate(renderer.bounds);
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, camera.transform.position.z);
            if (camera.orthographic)
            {
                float horizontal = (bounds.extents.x + padding) / Mathf.Max(0.1f, camera.aspect);
                camera.orthographicSize = Mathf.Max(2f, bounds.extents.y + padding, horizontal);
            }
        }

        private static GameObject ResolveSemanticTarget(string target)
        {
            if (string.Equals(target, "Table", StringComparison.OrdinalIgnoreCase))
            {
                VillaDelChef.Restaurant.Table table = UnityEngine.Object.FindObjectsByType<VillaDelChef.Restaurant.Table>()
                    .OrderByDescending(item => item.chairs != null ? item.chairs.Count : 0)
                    .FirstOrDefault();
                if (table != null) return table.gameObject;
            }

            if (target.IndexOf("Delivery", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                VillaDelChef.Restaurant.DeliveryCounter counter =
                    UnityEngine.Object.FindAnyObjectByType<VillaDelChef.Restaurant.DeliveryCounter>();
                if (counter != null) return counter.gameObject;
            }

            if (target.IndexOf("Horno", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                CookingStation station = UnityEngine.Object.FindObjectsByType<CookingStation>()
                    .FirstOrDefault(item => (item.stationData != null &&
                        (item.stationData.stationName ?? string.Empty).IndexOf("Horno", StringComparison.OrdinalIgnoreCase) >= 0) ||
                        item.name.IndexOf("Horno", StringComparison.OrdinalIgnoreCase) >= 0);
                if (station != null) return station.gameObject;
            }

            return null;
        }

        private static void StageCustomerAtDoor()
        {
            VillaDelChef.Customers.CustomerController customer =
                UnityEngine.Object.FindAnyObjectByType<VillaDelChef.Customers.CustomerController>();
            VillaDelChef.Restaurant.DoorController door = GameObject.Find("Entrance_DoubleDoors")
                ?.GetComponent<VillaDelChef.Restaurant.DoorController>();
            if (customer == null) throw new InvalidOperationException("No existe un cliente activo para acercar a la puerta.");
            if (door == null) throw new InvalidOperationException("No existe DoorController activo.");
            // Congelar el controlador durante la toma: su rutina de navegación puede
            // alejarlo del umbral antes del siguiente escaneo de proximidad (0,12 s).
            customer.enabled = false;
            customer.transform.position = door.transform.position;
            Physics2D.SyncTransforms();
            MethodInfo scan = typeof(VillaDelChef.Restaurant.DoorController)
                .GetMethod("CheckProximityCharacters", BindingFlags.Instance | BindingFlags.NonPublic);
            scan?.Invoke(door, null);
            if (!door.IsOpen) throw new InvalidOperationException("La puerta no se abrio tras detectar al cliente en el umbral.");
        }

        private static void ClickUi(string target)
        {
            if (string.IsNullOrWhiteSpace(target)) throw new InvalidOperationException("target es obligatorio.");
            Button button = Resources.FindObjectsOfTypeAll<Button>()
                .Where(item => item.gameObject.scene.IsValid() && item.gameObject.activeInHierarchy && item.interactable)
                .FirstOrDefault(item => string.Equals(item.name, target, StringComparison.OrdinalIgnoreCase))
                ?? Resources.FindObjectsOfTypeAll<Button>()
                    .Where(item => item.gameObject.scene.IsValid() && item.gameObject.activeInHierarchy && item.interactable)
                    .FirstOrDefault(item => item.name.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0);
            if (button == null) throw new InvalidOperationException($"No se encontro un boton activo llamado {target}.");
            button.onClick.Invoke();
        }

        private static void ClickScreen(int x, int y)
        {
            EventSystem events = EventSystem.current;
            if (events == null) throw new InvalidOperationException("No existe EventSystem activo.");
            PointerEventData pointer = new PointerEventData(events) { position = new Vector2(x, y), button = PointerEventData.InputButton.Left };
            List<RaycastResult> hits = new List<RaycastResult>();
            events.RaycastAll(pointer, hits);
            GameObject target = hits.Select(hit => hit.gameObject).FirstOrDefault(item => item != null);
            if (target == null) throw new InvalidOperationException($"No hay UI interactiva en ({x}, {y}).");
            ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.pointerClickHandler);
        }

        private static void ConfigureGameView(int width, int height)
        {
            Assembly editorAssembly = typeof(UnityEditor.Editor).Assembly;
            Type gameViewType = editorAssembly.GetType("UnityEditor.GameView");
            Type sizesType = editorAssembly.GetType("UnityEditor.GameViewSizes");
            Type sizeType = editorAssembly.GetType("UnityEditor.GameViewSize");
            Type sizeEnumType = editorAssembly.GetType("UnityEditor.GameViewSizeType");
            if (gameViewType == null || sizesType == null || sizeType == null || sizeEnumType == null) return;

            Type singletonType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            object sizes = singletonType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            object group = sizesType.GetMethod("GetGroup", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(sizes, new object[] { (int)GameViewSizeGroupType.Standalone });
            if (group == null) return;

            string label = $"VDC MCP {width}x{height}";
            string[] labels = group.GetType().GetMethod("GetDisplayTexts")?.Invoke(group, null) as string[] ?? Array.Empty<string>();
            int index = Array.FindIndex(labels, item => item != null && item.Contains(label));
            if (index < 0)
            {
                object fixedResolution = Enum.Parse(sizeEnumType, "FixedResolution");
                ConstructorInfo constructor = sizeType.GetConstructor(new[] { sizeEnumType, typeof(int), typeof(int), typeof(string) });
                object customSize = constructor?.Invoke(new[] { fixedResolution, (object)width, height, label });
                group.GetType().GetMethod("AddCustomSize")?.Invoke(group, new[] { customSize });
                labels = group.GetType().GetMethod("GetDisplayTexts")?.Invoke(group, null) as string[] ?? Array.Empty<string>();
                index = Array.FindIndex(labels, item => item != null && item.Contains(label));
            }

            EditorWindow gameView = EditorWindow.GetWindow(gameViewType);
            gameView.Show();
            gameView.Focus();
            MethodInfo select = gameViewType.GetMethod("SizeSelectionCallback", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            select?.Invoke(gameView, new object[] { index, null });
        }

        private static AuditResponse CreateResponse(string id, string action, bool ok, string message)
        {
            return new AuditResponse
            {
                id = id,
                action = action,
                ok = ok,
                message = message,
                scene = SceneManager.GetActiveScene().name,
                isPlaying = EditorApplication.isPlaying,
                isPaused = EditorApplication.isPlaying && Mathf.Approximately(Time.timeScale, 0f),
                screenWidth = Screen.width,
                screenHeight = Screen.height,
                projectPath = Directory.GetParent(Application.dataPath).FullName,
                details = new List<string>
                {
                    $"unity={Application.unityVersion}",
                    $"platform={Application.platform}",
                    $"timestamp={DateTime.Now:O}"
                }
            };
        }

        private static void WriteResponse(AuditResponse response)
        {
            Directory.CreateDirectory(Responses);
            string path = Path.Combine(Responses, response.id + ".json");
            string temp = path + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(response, true));
            if (File.Exists(path)) File.Delete(path);
            File.Move(temp, path);
        }

        private static void WriteHeartbeat()
        {
            string path = Path.Combine(Root, "heartbeat.json");
            AuditHeartbeat heartbeat = new AuditHeartbeat
            {
                timestampUtc = DateTime.UtcNow.ToString("O"),
                projectPath = Directory.GetParent(Application.dataPath).FullName,
                isPlaying = EditorApplication.isPlaying,
                scene = SceneManager.GetActiveScene().name
            };
            string json = JsonUtility.ToJson(heartbeat);
            try { File.WriteAllText(path, json); }
            catch (IOException) { }
        }

        private static void TryDelete(string path)
        {
            try { if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path); }
            catch (IOException) { }
        }
    }
}
#endif
