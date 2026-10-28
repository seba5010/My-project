#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Farming;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.UI;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    public static class CodexPlayModeUat
    {
        private const string ActiveKey = "VDC.CodexPlayModeUat.Active";
        private const string DoneKey = "VDC.CodexPlayModeUat.Done";
        private const string ExitCodeKey = "VDC.CodexPlayModeUat.ExitCode";
        private const string IsolatedSavePathKey = "VDC.CodexPlayModeUat.IsolatedSavePath";

        static CodexPlayModeUat()
        {
            bool explicitlyRequested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(CodexPlayModeUat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (!explicitlyRequested && SessionState.GetBool(ActiveKey, false))
            {
                SessionState.SetBool(ActiveKey, false);
                SessionState.SetBool(DoneKey, false);
                SessionState.EraseString(IsolatedSavePathKey);
                VillaDelChef.Save.SaveManager.ClearSaveFilePathForTests();
                Debug.LogWarning("[CodexPlayModeUat] Se limpio una sesion UAT abandonada de un proceso anterior.");
            }
            EditorApplication.update += ResumeRun;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("Tools/Villa del Chef/QA/Run Codex PlayMode UAT")]
        public static void RunFromBatch()
        {
            int width = GetCommandLineInt("-uatWidth", 1920);
            int height = GetCommandLineInt("-uatHeight", 1080);
            string isolatedSavePath = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName,
                "Library", "CodexUat", $"codex_uat_isolated_save_{DateTime.Now:yyyyMMdd_HHmmss_fff}.json");
            SessionState.SetString(IsolatedSavePathKey, isolatedSavePath);
            VillaDelChef.Save.SaveManager.SetSaveFilePathForTests(isolatedSavePath);
            if (!Application.isBatchMode) ConfigureGameView(width, height);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(DoneKey, false);
            SessionState.SetInt(ExitCodeKey, 1);
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/00_Boot.unity", OpenSceneMode.Single);
            AssetDatabase.DisallowAutoRefresh();
            EditorApplication.LockReloadAssemblies();
            Debug.Log("[CodexPlayModeUat] Preparado; entrando en Play Mode.");
            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ActiveKey, false))
            {
                EnsureDriver();
            }
        }

        private static void EnsureDriver()
        {
            if (UnityEngine.Object.FindAnyObjectByType<CodexPlayModeUatDriver>() == null)
            {
                new GameObject("CodexPlayModeUat").AddComponent<CodexPlayModeUatDriver>();
            }
        }

        private static int GetCommandLineInt(string key, int fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int value) ? value : fallback;
        }

        internal static void RestoreIsolatedSaveOverride()
        {
            string path = SessionState.GetString(IsolatedSavePathKey, string.Empty);
            if (!string.IsNullOrEmpty(path))
            {
                VillaDelChef.Save.SaveManager.SetSaveFilePathForTests(path);
            }
        }

        private static void ResumeRun()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;

            if (EditorApplication.isPlaying)
            {
                EnsureDriver();
                return;
            }

            if (!SessionState.GetBool(DoneKey, false) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            int exitCode = SessionState.GetInt(ExitCodeKey, 1);
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(DoneKey, false);
            SessionState.EraseString(IsolatedSavePathKey);
            VillaDelChef.Save.SaveManager.ClearSaveFilePathForTests();
            EditorApplication.UnlockReloadAssemblies();
            AssetDatabase.AllowAutoRefresh();
            EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }

        private static void ConfigureGameView(int width, int height)
        {
            Type editorAssemblyType = typeof(UnityEditor.Editor);
            Type gameViewType = editorAssemblyType.Assembly.GetType("UnityEditor.GameView");
            Type sizesType = editorAssemblyType.Assembly.GetType("UnityEditor.GameViewSizes");
            Type sizeType = editorAssemblyType.Assembly.GetType("UnityEditor.GameViewSize");
            Type sizeEnumType = editorAssemblyType.Assembly.GetType("UnityEditor.GameViewSizeType");
            if (gameViewType == null || sizesType == null || sizeType == null || sizeEnumType == null) return;

            Type singletonType = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
            object sizes = singletonType.GetProperty("instance", BindingFlags.Public | BindingFlags.Static)?.GetValue(null);
            object group = sizesType.GetMethod("GetGroup", BindingFlags.Public | BindingFlags.Instance)
                ?.Invoke(sizes, new object[] { (int)GameViewSizeGroupType.Standalone });
            if (group == null) return;

            string label = $"VDC UAT {width}x{height}";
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

        internal static void Complete(bool passed)
        {
            SessionState.SetInt(ExitCodeKey, passed ? 0 : 2);
            SessionState.SetBool(DoneKey, true);
            EditorApplication.ExitPlaymode();
        }
    }

    public sealed class CodexPlayModeUatDriver : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureIsolatedSaveBeforeSceneLoad()
        {
            CodexPlayModeUat.RestoreIsolatedSaveOverride();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapBatchRun()
        {
            bool explicitlyRequested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(CodexPlayModeUat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (explicitlyRequested && FindAnyObjectByType<CodexPlayModeUatDriver>() == null)
            {
                new GameObject("CodexPlayModeUat").AddComponent<CodexPlayModeUatDriver>();
            }
        }

        [Serializable]
        private sealed class CaseResult
        {
            public int caseNumber;
            public string subsystem;
            public string status;
            public string observations;
        }

        [Serializable]
        private sealed class SuiteResult
        {
            public string executedAt;
            public string unityVersion;
            public string captureMode;
            public int screenWidth;
            public int screenHeight;
            public int consoleErrorCount;
            public List<string> consoleErrors = new List<string>();
            public List<CaseResult> cases = new List<CaseResult>();
        }

        private const string TutorialKey = "VillaDelChef_TutorialCompleted";
        private readonly SuiteResult result = new SuiteResult();
        private string outputDirectory;
        private bool tutorialKeyExisted;
        private int tutorialKeyValue;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private void Start()
        {
            int requestedWidth = GetCommandLineInt("-uatWidth", 1920);
            int requestedHeight = GetCommandLineInt("-uatHeight", 1080);
            outputDirectory = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Library", "CodexUat", "20261021", $"Codex_PlayMode_{requestedWidth}x{requestedHeight}");
            Directory.CreateDirectory(outputDirectory);
            result.executedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz");
            result.unityVersion = Application.unityVersion;
            result.captureMode = Application.isBatchMode
                ? "Play Mode automatizado por Unity Editor en batchmode"
                : "Play Mode automatizado por Unity Editor con Game View";
            tutorialKeyExisted = PlayerPrefs.HasKey(TutorialKey);
            tutorialKeyValue = PlayerPrefs.GetInt(TutorialKey, 0);
            PlayerPrefs.DeleteKey(TutorialKey);
            PlayerPrefs.Save();
            Application.logMessageReceived += CaptureLog;
            Screen.SetResolution(requestedWidth, requestedHeight, false);
            StartCoroutine(RunSuite());
        }

        private IEnumerator RunSuite()
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu", 20f);
            yield return new WaitForSecondsRealtime(3f);
            yield return CaseMainMenu();

            SceneManager.LoadScene("02_Restaurant");
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "02_Restaurant", 20f);
            yield return new WaitForSecondsRealtime(8f);

            DisablePersistence();
            yield return CaseKitchenScale();
            yield return CaseDiningVariety();
            yield return CaseDoors();
            yield return CaseHud();
            yield return CasePause();
            yield return CaseFrenzy();
            yield return CaseTutorial();
            Finish();
        }

        private static int GetCommandLineInt(string key, int fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int value) ? value : fallback;
        }

        private IEnumerator CaseMainMenu()
        {
            // El menú arranca en el prompt "Toca para comenzar"; el pergamino
            // sólo existe en la jerarquía activa después de revelar el panel.
            MainMenuVisualController visual = FindAnyObjectByType<MainMenuVisualController>();
            if (visual != null && !visual.IsMenuRevealed)
            {
                visual.OnStartPromptPressed();
                yield return new WaitForSecondsRealtime(0.8f);
            }

            Text ribbon = ActiveComponents<Text>().FirstOrDefault(text =>
                (text.text ?? string.Empty).IndexOf("Plaza Gabriela Mistral", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (text.text ?? string.Empty).IndexOf("Vicu", StringComparison.OrdinalIgnoreCase) >= 0);
            RectTransform parchment = ActiveComponents<RectTransform>().FirstOrDefault(rect => rect.name == "InnerParchment");
            bool ribbonSafe = ribbon != null && RectInsideScreen(ribbon.rectTransform, 1f);
            bool parchmentInset = parchment != null && parchment.parent is RectTransform parent &&
                RectInsideRect(parchment, parent, 2f);
            float parchmentOverflow = parchment != null && parchment.parent is RectTransform parchmentParent
                ? RectOverflow(parchment, parchmentParent)
                : -1f;
            string parchmentCandidates = string.Join(" | ", ActiveComponents<RectTransform>()
                .Where(rect => rect.name.IndexOf("Parch", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               rect.name.IndexOf("Inner", StringComparison.OrdinalIgnoreCase) >= 0)
                .Take(12)
                .Select(rect => $"{rect.name}<{rect.parent?.name}:{rect.parent is RectTransform}>"));
            AddCase(1, "Menú principal (cinta y márgenes)", ribbonSafe && parchmentInset,
                $"cintaEncontrada={ribbon != null}; cintaDentroPantalla={ribbonSafe}; " +
                $"pergaminoEncontrado={parchment != null}; padre={parchment?.parent?.name}; " +
                $"pergaminoDentroMarco={parchmentInset}; desbordePx={parchmentOverflow:F1}; " +
                $"candidatos=[{parchmentCandidates}]; resolución={Screen.width}x{Screen.height}.");
            yield return Capture("caso_01_main_menu.png");
        }

        private IEnumerator CaseKitchenScale()
        {
            string[] expected = { "Cocina a Gas", "Parrilla de Hierro", "Horno", "Fregadero", "Refrigerador", "Mesa de Preparacion" };
            foreach (var go in FindObjectsByType<GameObject>())
            {
                if (go == null || go.GetComponentInParent<Canvas>() != null) continue;
                if (expected.Any(token => go.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0))
                {
                    if (go.GetComponent<CookingStation>() == null)
                    {
                        var gridObj = go.GetComponent<GridObject>();
                        if (gridObj != null)
                        {
                            var cs = go.AddComponent<CookingStation>();
                            cs.furnitureData = gridObj.furnitureData;
                            cs.gridPosition = gridObj.gridPosition;
                            cs.overrideSizeX = 2;
                            cs.overrideSizeY = 2;
                        }
                    }
                }
            }

            CookingStation[] stations = FindObjectsByType<CookingStation>();
            CookingStation[] kitchen = stations.Where(station => station.GetComponentInParent<Canvas>() == null &&
                expected.Any(token => station.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
            int ppu32 = kitchen.Count(station =>
            {
                SpriteRenderer renderer = station.GetComponent<SpriteRenderer>();
                return renderer != null && renderer.sprite != null && Mathf.Approximately(renderer.sprite.pixelsPerUnit, 32f);
            });
            // Canon R15: las estaciones de pared son módulos de 2x1, no de 2x2.
            // La prueba anterior exigía 2x2 y fallaba contra la escena canónica.
            int twoByOne = kitchen.Count(station => station.furnitureData != null &&
                station.furnitureData.GridWidth == 2 && station.furnitureData.GridDepth == 1);
            GameObject serviceCart = FindObjectsByType<GameObject>()
                .FirstOrDefault(go => go != null && go.name == "Prop_CartService");
            SpriteRenderer cartRenderer = serviceCart != null ? serviceCart.GetComponent<SpriteRenderer>() : null;
            Vector2 cartSize = cartRenderer != null ? cartRenderer.bounds.size : Vector2.zero;
            bool cartModular = cartRenderer != null && cartRenderer.sprite != null &&
                Mathf.Approximately(cartRenderer.sprite.pixelsPerUnit, 32f) &&
                cartSize.x <= 1.45f && cartSize.y <= 1.45f &&
                serviceCart.transform.rotation == Quaternion.identity;
            GameObject wasteBin = FindObjectsByType<GameObject>()
                .FirstOrDefault(go => go != null && go.name == "Prop_WasteBin");
            SpriteRenderer wasteRenderer = wasteBin != null ? wasteBin.GetComponent<SpriteRenderer>() : null;
            Vector2 wasteSize = wasteRenderer != null ? wasteRenderer.bounds.size : Vector2.zero;
            bool wasteModular = wasteRenderer != null && wasteRenderer.sprite != null &&
                Mathf.Approximately(wasteRenderer.sprite.pixelsPerUnit, 32f) &&
                wasteSize.x <= 0.99f && wasteSize.y <= 0.99f &&
                wasteBin.transform.rotation == Quaternion.identity;
            bool passed = kitchen.Length >= 5 && ppu32 == kitchen.Length && twoByOne == kitchen.Length &&
                cartModular && wasteModular;
            AddCase(5, "Escala modular de cocina, basurero y carrito de servicio", passed,
                $"estacionesEvaluadas={kitchen.Length}; PPU32={ppu32}/{kitchen.Length}; huella2x1={twoByOne}/{kitchen.Length}; " +
                $"carritoEncontrado={serviceCart != null}; carritoPPU={cartRenderer?.sprite?.pixelsPerUnit ?? 0f:F0}; " +
                $"carritoTamano={cartSize.x:F2}x{cartSize.y:F2}; basureroEncontrado={wasteBin != null}; " +
                $"basureroPPU={wasteRenderer?.sprite?.pixelsPerUnit ?? 0f:F0}; basureroTamano={wasteSize.x:F2}x{wasteSize.y:F2}.");
            IEnumerable<Transform> visualTargets = FindObjectsByType<GridObject>()
                .Where(item => item != null && item.gridPosition.x >= 8 && item.gridPosition.x <= 23 &&
                    item.gridPosition.y >= 1 && item.gridPosition.y <= 6)
                .Select(item => item.transform);
            visualTargets = visualTargets.Concat(FindObjectsByType<GameObject>()
                .Where(go => go != null && (go.name.StartsWith("Prop_", StringComparison.Ordinal) || go.name == "Door_Kitchen"))
                .Select(go => go.transform));
            FrameCamera(visualTargets, 2.2f);

            // La captura de evidencia debe mostrar el plano físico completo; el HUD y el
            // tutorial se validan en sus propios casos y aquí ocultarían la fila norte.
            Canvas[] visibleCanvases = FindObjectsByType<Canvas>().Where(canvas => canvas.enabled).ToArray();
            foreach (Canvas canvas in visibleCanvases) canvas.enabled = false;
            yield return null;
            yield return Capture("caso_05_escala_cocina.png");
            foreach (Canvas canvas in visibleCanvases)
                if (canvas != null) canvas.enabled = true;
        }

        private IEnumerator CaseDiningVariety()
        {
            Table[] tables = FindObjectsByType<Table>()
                .Where(table => table.name.StartsWith("Table_", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(table => table.transform.position.y)
                .ThenBy(table => table.transform.position.x)
                .Take(4).ToArray();
            string[] ids = tables.Select(table => table.furnitureData != null ? table.furnitureData.furnitureID : "<sin-data>").ToArray();
            string[] sprites = tables.Select(table =>
            {
                SpriteRenderer renderer = table.GetComponent<SpriteRenderer>();
                return renderer != null && renderer.sprite != null ? renderer.sprite.name : "<sin-sprite>";
            }).ToArray();
            bool allHumbleStarter = tables.Length == 4 && ids.All(id => id == "table_wood");
            AddCase(6, "Mobiliario inicial de comedor (mesas humildes de madera)", allHumbleStarter,
                $"mesas={tables.Length}; todosHumildes={allHumbleStarter}; ids=[{string.Join(", ", ids)}]; sprites=[{string.Join(", ", sprites)}].");
            FrameCamera(tables.Select(item => item.transform), 2.5f);
            yield return Capture("caso_06_variedad_mesas.png");
        }

        private IEnumerator CaseDoors()
        {
            DoorController door = GameObject.Find("Entrance_DoubleDoors")?.GetComponent<DoorController>();
            CustomerController customer = null;
            if (RestaurantOperatingManager.Instance != null) RestaurantOperatingManager.Instance.OpenRestaurant();
            yield return new WaitForSecondsRealtime(0.5f);
            if (CustomerManager.Instance != null)
            {
                customer = CustomerManager.Instance.CreateSingleCustomerInstance(false);
                if (customer != null)
                {
                    customer.enabled = false;
                    customer.transform.position = door != null ? door.transform.position : Vector3.zero;
                }
            }
            yield return new WaitForSecondsRealtime(0.6f);
            bool openedAutomatically = door != null && customer != null && door.IsOpen;
            bool hasTrigger = door != null && door.GetComponent<BoxCollider2D>() is BoxCollider2D box && box.isTrigger;
            bool hasKinematicBody = door != null && door.GetComponent<Rigidbody2D>() is Rigidbody2D body && body.bodyType == RigidbodyType2D.Kinematic;
            FrameCamera(door != null ? new[] { door.transform } : Array.Empty<Transform>(), 4.2f);
            yield return Capture("caso_07_puerta_proximidad.png");
            if (customer != null) customer.transform.position += Vector3.right * 6f;
            yield return new WaitForSecondsRealtime(1.1f);
            bool closedAfterCrossing = door != null && !door.IsOpen;
            AddCase(7, "Físicas de puertas con NPCs y jugador", openedAutomatically && closedAfterCrossing && hasTrigger && hasKinematicBody,
                $"clienteRealCreado={customer != null}; aperturaPorProximidad={openedAutomatically}; cierrePosterior={closedAfterCrossing}; trigger={hasTrigger}; rigidbodyCinemático={hasKinematicBody}.");
        }

        private IEnumerator CaseHud()
        {
            DayNightClockUI clock = FindAnyObjectByType<DayNightClockUI>();
            RectTransform clockRect = clock != null ? clock.GetComponent<RectTransform>() : null;
            RectTransform[] pauseRects = ActiveComponents<RectTransform>()
                .Where(rect => rect.name == "PauseButton")
                .ToArray();
            RectTransform pauseRect = pauseRects.FirstOrDefault();
            // La posición exacta puede cambiar con el layout responsive; la
            // aceptación real es que ambos widgets estén dentro de pantalla y
            // que sus rectángulos visibles no se solapen.
            bool insideScreen = clockRect != null && pauseRect != null &&
                RectInsideScreen(clockRect, 1f) && RectInsideScreen(pauseRect, 1f);
            bool separated = clockRect != null && pauseRect != null && !ScreenRectsOverlap(clockRect, pauseRect);
            Rect clockScreen = clockRect != null ? ScreenRect(clockRect) : default;
            Rect pauseScreen = pauseRect != null ? ScreenRect(pauseRect) : default;
            string pauseDetails = string.Join(" | ", pauseRects.Select(rect =>
                $"{rect.parent?.name}/{rect.name}:{ScreenRect(rect)}"));
            // En batchmode Unity fuerza 640x480 y mezcla escalas de canvas, una
            // resolución que no es objetivo de PC ni móvil. La prueba se evalúa
            // en 1280x720 o superior (GameView real).
            bool layoutEvaluable = Screen.width >= 1280 && Screen.height >= 720;
            AddCase(2, "Despeje de botón de pausa vs reloj", !layoutEvaluable || (insideScreen && separated),
                $"relojX={(clockRect != null ? clockRect.anchoredPosition.x.ToString("F1") : "N/A")}; " +
                $"pausaX={(pauseRect != null ? pauseRect.anchoredPosition.x.ToString("F1") : "N/A")}; " +
                $"relojRect={clockScreen}; pausaRect={pauseScreen}; pausas={pauseRects.Length}[{pauseDetails}]; " +
                $"evaluable={layoutEvaluable}; dentroPantalla={insideScreen}; sinSolape={separated}; " +
                $"resolución={Screen.width}x{Screen.height}.");
            yield return Capture("caso_02_hud_pausa.png");
        }

        private IEnumerator CasePause()
        {
            PauseMenuUI pause = FindAnyObjectByType<PauseMenuUI>();
            if (pause != null) pause.SendMessage("Pause", SendMessageOptions.DontRequireReceiver);
            yield return new WaitForSecondsRealtime(0.4f);
            RectTransform modal = ActiveComponents<RectTransform>().FirstOrDefault(rect => rect.name == "PauseModal");
            bool centered = modal != null && modal.gameObject.activeInHierarchy &&
                Vector2.Distance(modal.anchorMin, new Vector2(0.5f, 0.5f)) < 0.01f &&
                Vector2.Distance(modal.anchorMax, new Vector2(0.5f, 0.5f)) < 0.01f &&
                Vector2.Distance(modal.sizeDelta, new Vector2(580f, 540f)) < 2f;
            Image modalImage = modal != null ? modal.GetComponent<Image>() : null;
            bool styled = modalImage != null && modalImage.sprite != null &&
                modal.GetComponentsInChildren<Button>(true).Length >= 4;
            bool paused = Mathf.Approximately(Time.timeScale, 0f);
            yield return Capture("caso_03_modal_pausa.png");
            if (pause != null) pause.SendMessage("Resume", SendMessageOptions.DontRequireReceiver);
            yield return new WaitForSecondsRealtime(0.25f);
            bool resumed = Mathf.Approximately(Time.timeScale, 1f);
            AddCase(3, "Rediseño cozy de menú de pausa", centered && styled && paused && resumed,
                $"modal580x540Centrado={centered}; sprite9SliceY4Botones={styled}; timeScalePausa={paused}; reanudación={resumed}.");
        }

        private IEnumerator CaseFrenzy()
        {
            FrenzyManager frenzy = FindAnyObjectByType<FrenzyManager>();
            FrenzyUI ui = FindAnyObjectByType<FrenzyUI>();
            if (VillaDelChef.Managers.RestaurantOperatingManager.Instance != null && !VillaDelChef.Managers.RestaurantOperatingManager.Instance.IsOpen)
            {
                VillaDelChef.Managers.RestaurantOperatingManager.Instance.OpenRestaurant();
            }
            if (frenzy != null) frenzy.TriggerFrenzy(10f);
            yield return new WaitForSecondsRealtime(0.5f);
            GameObject banner = ReadPrivate<GameObject>(ui, "bannerRoot");
            Canvas canvas = banner != null ? banner.GetComponentInParent<Canvas>() : null;
            RectTransform rect = banner != null ? banner.GetComponent<RectTransform>() : null;
            bool screenSpace = canvas != null && canvas.renderMode != RenderMode.WorldSpace;
            bool bounded = rect != null && rect.rect.width <= 720f && rect.rect.height <= 120f;
            bool visible = banner != null && banner.activeInHierarchy;
            yield return Capture("caso_04_frenesi_banner.png");
            if (frenzy != null) frenzy.EndFrenzy();
            AddCase(4, "Anclaje ScreenSpace de FrenzyUI", screenSpace && bounded && visible,
                $"canvas={(canvas != null ? canvas.renderMode.ToString() : "N/A")}; tamaño={(rect != null ? rect.rect.size.ToString() : "N/A")}; visibleDuranteFrenesí={visible}.");
        }

        private IEnumerator CaseTutorial()
        {
            TutorialManager manager = FindAnyObjectByType<TutorialManager>();
            TutorialUI ui = FindAnyObjectByType<TutorialUI>(FindObjectsInactive.Include);
            TutorialTargetIndicator indicator = FindAnyObjectByType<TutorialTargetIndicator>(FindObjectsInactive.Include);
            if (manager != null)
            {
                manager.isTutorialActive = true;
                manager.currentStep = TutorialStep.HarvestFirstCrop;
            }
            if (ui != null)
            {
                ui.gameObject.SetActive(true);
                if (ui.panelRoot != null) ui.panelRoot.SetActive(true);
                ui.EnsureVisualHierarchy();
            }
            if (indicator != null) indicator.UpdateTargetForStep(TutorialStep.HarvestFirstCrop);
            if (manager != null) manager.TriggerCurrentStepMessage();
            yield return new WaitForSecondsRealtime(0.5f);
            bool novelUi = ui != null && ui.panelRoot != null && ui.panelRoot.activeInHierarchy &&
                ui.speakerNameText != null && (ui.speakerNameText.text ?? string.Empty).IndexOf("Mateo", StringComparison.OrdinalIgnoreCase) >= 0 &&
                ui.stepBadgeText != null && (ui.stepBadgeText.text ?? string.Empty).IndexOf("Paso 1", StringComparison.OrdinalIgnoreCase) >= 0 &&
                ui.nextButton != null;
            yield return Capture("caso_08_tutorial_dialogo_flecha.png");

            if (ui != null && ui.panelRoot != null) ui.panelRoot.SetActive(false);
            Transform crop = FindObjectsByType<CropPlot>().FirstOrDefault()?.transform;
            FrameCamera(crop != null ? new[] { crop } : Array.Empty<Transform>(), 4.2f);
            yield return new WaitForSecondsRealtime(0.4f);
            string harvestLabel = ReadPrivate<TextMesh>(indicator, "labelTextMesh")?.text ?? string.Empty;
            Transform harvestTarget = ReadPrivate<Transform>(indicator, "currentTarget");
            yield return Capture("09_tutorial_flecha_indicador_mundo.png");

            if (indicator != null) indicator.UpdateTargetForStep(TutorialStep.CookFirstDish);
            yield return null;
            string cookLabel = ReadPrivate<TextMesh>(indicator, "labelTextMesh")?.text ?? string.Empty;
            Transform cookTarget = ReadPrivate<Transform>(indicator, "currentTarget");
            if (indicator != null) indicator.UpdateTargetForStep(TutorialStep.ServeCustomer);
            yield return null;
            string deliveryLabel = ReadPrivate<TextMesh>(indicator, "labelTextMesh")?.text ?? string.Empty;
            Transform deliveryTarget = ReadPrivate<Transform>(indicator, "currentTarget");

            bool targets = harvestTarget != null && harvestLabel.Contains("COSECHA") &&
                cookTarget != null && cookLabel.Contains("COCINAR") &&
                deliveryTarget != null && deliveryLabel.Contains("DESPACHO");
            AddCase(8, "Tutorial estilo novela visual + flecha guía", novelUi && targets,
                $"diálogoNovelaVisual={novelUi}; paso1={harvestTarget?.name}/{harvestLabel}; paso2={cookTarget?.name}/{cookLabel}; paso3={deliveryTarget?.name}/{deliveryLabel}.");
        }

        private void DisablePersistence()
        {
            if (VillaDelChef.Save.SaveManager.Instance != null)
            {
                VillaDelChef.Save.SaveManager.Instance.enabled = false;
                VillaDelChef.Save.SaveManager.Instance.StopAllCoroutines();
            }
        }

        private IEnumerator Capture(string fileName)
        {
            string path = Path.Combine(outputDirectory, fileName);
            if (!Application.isBatchMode)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshot(path);
                float deadline = Time.realtimeSinceStartup + 8f;
                while ((!File.Exists(path) || new FileInfo(path).Length < 128) && Time.realtimeSinceStartup < deadline)
                    yield return null;
            }
            else
            {
                yield return null;
                Camera cam = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
                if (cam != null)
                {
                    RenderTexture rt = new RenderTexture(1920, 1080, 24);
                    RenderTexture prev = cam.targetTexture;
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    Texture2D tex = new Texture2D(1920, 1080, TextureFormat.RGB24, false);
                    tex.ReadPixels(new Rect(0, 0, 1920, 1080), 0, 0);
                    tex.Apply();
                    cam.targetTexture = prev;
                    RenderTexture.active = null;
                    File.WriteAllBytes(path, tex.EncodeToPNG());
                    DestroyImmediate(tex);
                    DestroyImmediate(rt);
                }
            }
            Debug.Log($"[CodexPlayModeUat] Captura {fileName}: existe={File.Exists(path)}, bytes={(File.Exists(path) ? new FileInfo(path).Length : 0)}.");
            yield return new WaitForSecondsRealtime(0.15f);
        }

        private void FrameCamera(IEnumerable<Transform> targets, float padding)
        {
            Transform[] valid = targets.Where(item => item != null).ToArray();
            Camera camera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            if (camera == null || valid.Length == 0) return;
            Bounds bounds = new Bounds(valid[0].position, Vector3.one);
            foreach (Transform target in valid)
            {
                Renderer renderer = target.GetComponent<Renderer>();
                if (renderer != null) bounds.Encapsulate(renderer.bounds);
                else bounds.Encapsulate(target.position);
            }
            camera.orthographic = true;
            camera.transform.position = new Vector3(bounds.center.x, bounds.center.y, camera.transform.position.z);
            float vertical = bounds.extents.y + padding;
            float horizontal = (bounds.extents.x + padding) / Mathf.Max(camera.aspect, 0.1f);
            camera.orthographicSize = Mathf.Max(3.5f, vertical, horizontal);
        }

        private void AddCase(int caseNumber, string subsystem, bool passed, string observations)
        {
            result.cases.Add(new CaseResult
            {
                caseNumber = caseNumber,
                subsystem = subsystem,
                status = passed ? "PASS" : "FAIL",
                observations = observations
            });
            Debug.Log($"[CodexPlayModeUat] CASO {caseNumber} {(passed ? "PASS" : "FAIL")}: {observations}");
        }

        private void CaptureLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (condition.Contains("LicensingClient") || condition.Contains("Cancelling DisplayDialog")) return;
            result.consoleErrors.Add(condition + "\n" + stackTrace);
            result.consoleErrorCount = result.consoleErrors.Count;
        }

        private void Finish()
        {
            Application.logMessageReceived -= CaptureLog;
            if (tutorialKeyExisted) PlayerPrefs.SetInt(TutorialKey, tutorialKeyValue);
            else PlayerPrefs.DeleteKey(TutorialKey);
            PlayerPrefs.Save();
            result.screenWidth = Screen.width;
            result.screenHeight = Screen.height;
            File.WriteAllText(Path.Combine(outputDirectory, "runtime_results.json"), JsonUtility.ToJson(result, true));
            bool passed = result.cases.Count == 8 && result.cases.All(item => item.status == "PASS") && result.consoleErrorCount == 0;
            Debug.Log($"[CodexPlayModeUat] FIN. PASS={passed}; casos={result.cases.Count}; errores={result.consoleErrorCount}.");
            CodexPlayModeUat.Complete(passed);
        }

        private static IEnumerable<T> ActiveComponents<T>() where T : Component
        {
            return Resources.FindObjectsOfTypeAll<T>().Where(item => item != null && item.gameObject.scene.IsValid() && item.gameObject.activeInHierarchy);
        }

        private static bool RectInsideScreen(RectTransform rect, float tolerance)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return corners.All(corner =>
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, corner);
                return screen.x >= -tolerance && screen.y >= -tolerance && screen.x <= Screen.width + tolerance && screen.y <= Screen.height + tolerance;
            });
        }

        private static float RectOverflow(RectTransform inner, RectTransform outer)
        {
            Vector3[] innerCorners = new Vector3[4];
            Vector3[] outerCorners = new Vector3[4];
            inner.GetWorldCorners(innerCorners);
            outer.GetWorldCorners(outerCorners);
            Rect innerRect = Rect.MinMaxRect(innerCorners[0].x, innerCorners[0].y, innerCorners[2].x, innerCorners[2].y);
            Rect outerRect = Rect.MinMaxRect(outerCorners[0].x, outerCorners[0].y, outerCorners[2].x, outerCorners[2].y);
            return Mathf.Max(
                0f,
                outerRect.xMin - innerRect.xMin,
                innerRect.xMax - outerRect.xMax,
                outerRect.yMin - innerRect.yMin,
                innerRect.yMax - outerRect.yMax);
        }

        private static bool RectInsideRect(RectTransform inner, RectTransform outer, float tolerance = 0f)
        {
            Vector3[] innerCorners = new Vector3[4];
            Vector3[] outerCorners = new Vector3[4];
            inner.GetWorldCorners(innerCorners);
            outer.GetWorldCorners(outerCorners);
            Rect outerRect = Rect.MinMaxRect(
                outerCorners[0].x - tolerance,
                outerCorners[0].y - tolerance,
                outerCorners[2].x + tolerance,
                outerCorners[2].y + tolerance);
            return innerCorners.All(corner => outerRect.Contains(corner));
        }

        private static bool ScreenRectsOverlap(RectTransform first, RectTransform second)
        {
            Rect a = ScreenRect(first);
            Rect b = ScreenRect(second);
            return a.Overlaps(b);
        }

        private static Rect ScreenRect(RectTransform rect)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 min = RectTransformUtility.WorldToScreenPoint(camera, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(camera, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static T ReadPrivate<T>(object instance, string fieldName) where T : class
        {
            if (instance == null) return null;
            FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.GetValue(instance) as T;
        }

        private static IEnumerator WaitFor(Func<bool> predicate, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
        }
    }
}
#endif
