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
using VillaDelChef.Managers;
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
            public string id;
            public string action;
            public string scene;
            public string target;
            public string text;
            public float value;
            public int width;
            public int height;
            public string filename;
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
                if (EditorApplication.isPlaying) EditorApplication.ExitPlaymode();
                WriteResponse(CreateResponse(request.id, action, true, "Solicitud de salida de Play Mode enviada."));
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

        private static void FocusObject(string target, float padding)
        {
            if (string.IsNullOrWhiteSpace(target)) throw new InvalidOperationException("target es obligatorio.");
            GameObject match = Resources.FindObjectsOfTypeAll<GameObject>()
                .Where(item => item.scene.IsValid() && item.activeInHierarchy)
                .FirstOrDefault(item => string.Equals(item.name, target, StringComparison.OrdinalIgnoreCase))
                ?? Resources.FindObjectsOfTypeAll<GameObject>()
                    .Where(item => item.scene.IsValid() && item.activeInHierarchy)
                    .FirstOrDefault(item => item.name.IndexOf(target, StringComparison.OrdinalIgnoreCase) >= 0);
            if (match == null) throw new InvalidOperationException($"No se encontro el objeto {target}.");
            Camera camera = Camera.main ?? UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (camera == null) throw new InvalidOperationException("No existe una camara activa.");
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
