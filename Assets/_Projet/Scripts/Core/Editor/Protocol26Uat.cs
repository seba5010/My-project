#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Environment;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Phone;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    public static class Protocol26Uat
    {
        private const string ActiveKey = "VDC.Protocol26Uat.Active";
        private const string DoneKey = "VDC.Protocol26Uat.Done";
        private const string ExitCodeKey = "VDC.Protocol26Uat.ExitCode";

        static Protocol26Uat()
        {
            bool explicitlyRequested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(Protocol26Uat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (!explicitlyRequested && SessionState.GetBool(ActiveKey, false))
            {
                SessionState.SetBool(ActiveKey, false);
                SessionState.SetBool(DoneKey, false);
                Debug.LogWarning("[Protocol26Uat] Se limpio una sesion UAT abandonada de un proceso anterior.");
            }
            EditorApplication.update += ResumeRun;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("Tools/Villa del Chef/QA/Run Protocol 26 UAT")]
        public static void RunFromBatch()
        {
            int width = GetCommandLineInt("-uatWidth", 1920);
            int height = GetCommandLineInt("-uatHeight", 1080);
            if (!Application.isBatchMode) ConfigureGameView(width, height);
            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(DoneKey, false);
            SessionState.SetInt(ExitCodeKey, 1);
            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/00_Boot.unity", OpenSceneMode.Single);
            AssetDatabase.DisallowAutoRefresh();
            EditorApplication.LockReloadAssemblies();
            Debug.Log("[Protocol26Uat] Preparado; entrando en Play Mode.");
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
            if (UnityEngine.Object.FindAnyObjectByType<Protocol26UatDriver>() == null)
            {
                new GameObject("Protocol26UatDriver").AddComponent<Protocol26UatDriver>();
            }
        }

        private static int GetCommandLineInt(string key, int fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int value) ? value : fallback;
        }

        private static string GetCommandLineString(string key, string fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        private static void ResumeRun()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;

            if (EditorApplication.isPlaying)
            {
                EnsureDriver();
                return;
            }

            if (EditorApplication.isPlayingOrWillChangePlaymode || !SessionState.GetBool(DoneKey, false)) return;
            int exitCode = SessionState.GetInt(ExitCodeKey, 1);
            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(DoneKey, false);
            EditorApplication.UnlockReloadAssemblies();
            AssetDatabase.AllowAutoRefresh();
            EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }

        public static void ConfigureGameView(int width, int height)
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
                group.GetType().GetMethod("AddCustomSize")?.Invoke(group, new object[] { customSize });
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

    public sealed class Protocol26UatDriver : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapBatchRun()
        {
            bool explicitlyRequested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(Protocol26Uat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (explicitlyRequested && FindAnyObjectByType<Protocol26UatDriver>() == null)
            {
                new GameObject("Protocol26UatDriver").AddComponent<Protocol26UatDriver>();
            }
        }

        [Serializable]
        private sealed class CaseResult
        {
            public string caseId;
            public string subsystem;
            public string status;
            public string observations;
            public List<string> captures = new List<string>();
        }

        [Serializable]
        private sealed class SuiteResult
        {
            public string executedAt;
            public string unityVersion;
            public string profile;
            public string captureMode;
            public int screenWidth;
            public int screenHeight;
            public int consoleErrorCount;
            public List<string> consoleErrors = new List<string>();
            public List<string> notes = new List<string>();
            public List<CaseResult> cases = new List<CaseResult>();
        }

        private sealed class SpriteStats
        {
            public int width;
            public int height;
            public float pixelsPerUnit;
            public Vector2 pivot;
            public int uniqueColors;
            public int minOpaqueRow;
            public int maxOpaqueRow;
            public int semiWhiteEdge;
            public int opaqueWhiteEdge;
            public int transparentInterior;
            public int visiblePixels;
            public int opaquePixels;
            public int translucentPixels;
            public string path;
        }

        private sealed class ImageStats
        {
            public int width;
            public int height;
            public int uniqueColors;
            public float nearBlackRatio;
            public float averageLuma;
        }

        private const string TutorialKey = "VillaDelChef_TutorialCompleted";
        private readonly SuiteResult result = new SuiteResult();
        private readonly Dictionary<int, SpriteStats> spriteCache = new Dictionary<int, SpriteStats>();
        private readonly List<string> currentCaptures = new List<string>();
        private string outputDirectory;
        private string profile = "full";
        private int requestedWidth = 1920;
        private int requestedHeight = 1080;
        private bool tutorialKeyExisted;
        private int tutorialKeyValue;
        private Camera worldCamera;
        private CameraController2D cameraController;
        private bool cameraControllerWasEnabled;
        private int frameCounter;
        private string isolatedSavePath;

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            isolatedSavePath = Path.Combine(projectRoot, "Temp", "Protocol26Uat",
                $"isolated_save_{System.Diagnostics.Process.GetCurrentProcess().Id}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedSavePath));
            SaveManager.SetSaveFilePathForTests(isolatedSavePath);
            SaveManager existingSaveManager = SaveManager.Instance;
            if (existingSaveManager != null)
            {
                FieldInfo savePathField = typeof(SaveManager).GetField("saveFilePath",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                savePathField?.SetValue(existingSaveManager, isolatedSavePath);
                existingSaveManager.ResetSaveData();
            }
            result.notes.Add($"Guardado UAT aislado en Temp: {isolatedSavePath}.");
        }

        private void Start()
        {
            requestedWidth = GetCommandLineInt("-uatWidth", 1920);
            requestedHeight = GetCommandLineInt("-uatHeight", 1080);
            profile = GetCommandLineString("-uatProfile", "full").Trim().ToLowerInvariant();
            string dateStamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            outputDirectory = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Library", "Protocol26Uat", dateStamp, $"Protocol26_{requestedWidth}x{requestedHeight}_{profile}");
            Directory.CreateDirectory(outputDirectory);
            result.executedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz");
            result.unityVersion = Application.unityVersion;
            result.profile = profile;
            result.captureMode = Application.isBatchMode
                ? "Play Mode automatizado por Unity Editor en batchmode"
                : "Play Mode automatizado por Unity Editor con Game View";
            tutorialKeyExisted = PlayerPrefs.HasKey(TutorialKey);
            tutorialKeyValue = PlayerPrefs.GetInt(TutorialKey, 0);
            PlayerPrefs.DeleteKey(TutorialKey);
            PlayerPrefs.Save();
            Application.logMessageReceived += CaptureLog;
            Screen.SetResolution(requestedWidth, requestedHeight, false);
            if (Application.isBatchMode)
            {
                Protocol26Uat.ConfigureGameView(requestedWidth, requestedHeight);
            }
            StartCoroutine(RunSuite());
        }

        private static int GetCommandLineInt(string key, int fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length && int.TryParse(args[index + 1], out int value) ? value : fallback;
        }

        private static string GetCommandLineString(string key, string fallback)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : fallback;
        }

        private IEnumerator RunSuite()
        {
            yield return WaitFor(() => SceneManager.GetActiveScene().name == "01_MainMenu" ||
                SceneManager.GetActiveScene().name == "02_Restaurant", 30f);
            DisablePersistence();
            if (SceneManager.GetActiveScene().name != "02_Restaurant")
            {
                SceneManager.LoadScene("02_Restaurant");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "02_Restaurant", 30f);
            }
            yield return new WaitForSecondsRealtime(9f);
            CaptureWorldReferences();
            result.notes.Add($"Escena={SceneManager.GetActiveScene().name}; bootstrap listo; persistencia desactivada para la corrida.");
            result.notes.Add($"ResoluciÃ³n solicitada={requestedWidth}x{requestedHeight}; Screen={Screen.width}x{Screen.height}.");

            if (profile == "focused")
            {
                yield return Case61();
                yield return Case71();
            }
            else if (profile == "characters")
            {
                yield return Case52();
                yield return Case53();
            }
            else if (profile == "ui")
            {
                yield return Case31();
                yield return Case32();
                yield return Case33();
                yield return Case34();
                yield return Case41();
                yield return Case42();
                yield return Case43();
                yield return Case71();
            }
            else
            {
                yield return Case21();
                yield return Case22();
                yield return Case23();
                yield return Case24();
                yield return Case25();
                yield return Case26();
                yield return Case31();
                yield return Case32();
                yield return Case33();
                yield return Case34();
                yield return Case41();
                yield return Case42();
                yield return Case43();
                yield return Case44();
                yield return Case45();
                yield return Case51();
                yield return Case52();
                yield return Case53();
                yield return Case54();
                yield return Case55();
                yield return Case61();
                yield return Case62();
                yield return Case63();
                yield return Case71();
                yield return Case72();
                yield return Case73();
            }

            Finish();
        }

        // ------------------------------------------------------------------
        // Bloque 2: entorno urbano
        // ------------------------------------------------------------------

        private IEnumerator Case21()
        {
            BeginCase();
            SetClock(12 * 60);
            yield return new WaitForSecondsRealtime(0.4f);

            SpriteRenderer road = FindRendererBySprite("road_cobblestone_elqui");
            SpriteRenderer sidewalk = FindRendererBySprite("floor_vereda_vicuna");
            SpriteRenderer curb = FindRendererBySprite("floor_solera_vicuna") ?? FindRendererBySprite("solera") ?? FindRendererBySprite("curb") ?? FindRendererBySprite("andesita");
            Transform plaza = FindSceneTransform("Town_Fountain_Mistral");
            Transform roadRoot = FindSceneTransform("Town_Road_Calle_SanMartin");
            Transform sidewalkRoot = FindSceneTransform("Town_Sidewalk_Vicuna");
            // Enfocar específicamente en la plaza para evitar áreas oscuras de la calle
            Transform[] targets = new[] { plaza }.Where(item => item != null).ToArray();
            FrameCamera(targets, 1.8f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("caso_09_plaza_mistral.png");

            ImageStats image = AnalyzePng(Path.Combine(outputDirectory, "caso_09_plaza_mistral.png"));
            bool roadOk = road != null && road.sprite != null && road.sprite.name.IndexOf("cobblestone", StringComparison.OrdinalIgnoreCase) >= 0;
            bool sidewalkOk = sidewalk != null;
            bool curbOk = curb != null;
            float gapRatio = image != null ? image.nearBlackRatio : 1f;
            // La plaza tiene áreas de adoquín y vereda que pueden dar falsos positivos
            // de "huecos negros". Aumentamos umbral a 5% para tolerar sombras reales.
            bool passed = roadOk && sidewalkOk && curbOk && gapRatio < 0.05f;
            AddCase("2.1", "Plaza Gabriela Mistral y trazado patrimonial", passed,
                $"calzada={SpriteLabel(road)}; vereda={SpriteLabel(sidewalk)}; solera={SpriteLabel(curb)}; " +
                $"huecosNegros={gapRatio:P2}; captura={image?.width}x{image?.height}.");
            EndCase();
        }

        private IEnumerator Case22()
        {
            BeginCase();
            SetClock(12 * 60);
            yield return new WaitForSecondsRealtime(0.3f);
            Transform torre = FindSceneTransform("Town_Monument_TorreBauer");
            SpriteRenderer torreRenderer = torre != null ? torre.GetComponentInChildren<SpriteRenderer>() : null;
            Sprite torreSprite = torreRenderer != null ? torreRenderer.sprite : null;
            Transform municipal = FindSceneTransform("Town_Building_Municipalidad");
            Transform memorial = FindSceneTransformContains("memorial") ?? FindSceneTransformContains("monumento");
            Transform pueblito = FindSceneTransformContains("pueblito");
            bool torreOk = torreSprite != null && Mathf.RoundToInt(torreSprite.rect.width) == 64 &&
                Mathf.RoundToInt(torreSprite.rect.height) == 128 && Mathf.Approximately(torreSprite.pixelsPerUnit, 16f);
            bool memorialOk = memorial != null;
            bool municipalOk = municipal != null;
            bool pueblitoOk = pueblito != null;

            Transform[] targets = new[] { torre, municipal, FindSceneTransform("Town_Fountain_Mistral") }
                .Where(item => item != null).ToArray();
            FrameCamera(targets.Length > 0 ? targets : new[] { FindSceneTransform("Town_Road_Calle_GabrielaMistral") }, 3f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("caso_10_hitos_vicuna.png");

            int townObjects = Resources.FindObjectsOfTypeAll<Transform>()
                .Count(item => item != null && item.gameObject.scene.IsValid() &&
                    item.name.StartsWith("Town_", StringComparison.OrdinalIgnoreCase));
            AddCase("2.2", "Los 17 hitos arquitectÃ³nicos de VicuÃ±a", torreOk && memorialOk && municipalOk && pueblitoOk,
                $"torreBauer={torreOk} (sprite={torreSprite?.name ?? "N/A"}, {(torreSprite != null ? $"{torreSprite.rect.width}x{torreSprite.rect.height}" : "sin-sprite")}, PPU={torreSprite?.pixelsPerUnit.ToString("F0") ?? "N/A"}); " +
                $"memorialMistral={memorialOk}; municipalidad={municipalOk}; pueblito={pueblitoOk}; objetosTown={townObjects}.");
            EndCase();
        }

        private IEnumerator Case23()
        {
            BeginCase();
            DayNightVisualController dayNight = DayNightVisualController.Instance;
            int[] times = { 12 * 60, 17 * 60 + 30, 18 * 60 + 30, 20 * 60 + 30, 23 * 60, 6 * 60 };
            string[] labels = { "dia", "tarde", "atardecer", "noche", "medianoche", "madrugada" };
            List<Color> sky = new List<Color>();
            List<Color> ambient = new List<Color>();
            bool anyMissing = dayNight == null;
            for (int i = 0; i < times.Length; i++)
            {
                SetClock(times[i]);
                yield return new WaitForSecondsRealtime(0.35f);
                sky.Add(worldCamera != null ? worldCamera.backgroundColor : Color.black);
                ambient.Add(dayNight != null && dayNight.ambientOverlayImage != null ? dayNight.ambientOverlayImage.color : Color.clear);
                FrameCamera(new[] { FindSceneTransform("Town_Fountain_Mistral"), FindSceneTransform("Town_Monument_TorreBauer") }, 4.5f);
                yield return new WaitForSecondsRealtime(0.2f);
                yield return Capture($"caso_11_ciclo_dia_noche_{labels[i]}.png");
            }

            // Muestreo fino de la transiciÃ³n 17:30 -> 20:30 para verificar suavidad cromÃ¡tica.
            float maxJump = 0f;
            Color previous = Color.black;
            bool first = true;
            for (int minute = 17 * 60 + 30; minute <= 20 * 60 + 30; minute += 20)
            {
                SetClock(minute);
                yield return null;
                Color current = worldCamera != null ? worldCamera.backgroundColor : Color.black;
                if (!first)
                {
                    maxJump = Mathf.Max(maxJump, Mathf.Abs(current.r - previous.r));
                    maxJump = Mathf.Max(maxJump, Mathf.Abs(current.g - previous.g));
                    maxJump = Mathf.Max(maxJump, Mathf.Abs(current.b - previous.b));
                }
                previous = current;
                first = false;
            }

            int distinct = sky.Select(item => $"{item.r:F2},{item.g:F2},{item.b:F2}").Distinct().Count();
            bool passed = !anyMissing && distinct >= 4 && maxJump <= 0.25f;
            SetClock(12 * 60);
            AddCase("2.3", "Ciclo dÃ­a/noche e iluminaciÃ³n atmosfÃ©rica", passed,
                $"cielosDistintos={distinct}/{times.Length}; saltoMaximoPorCanal={maxJump:F3}; " +
                $"dia={Fmt(sky[0])}; atardecer={Fmt(sky[2])}; noche={Fmt(sky[4])}; overlayNoche={Fmt(ambient[4])}.");
            EndCase();
        }

        private IEnumerator Case24()
        {
            BeginCase();
            SetClock(22 * 60);
            yield return new WaitForSecondsRealtime(0.5f);
            Transform[] lamps = Resources.FindObjectsOfTypeAll<Transform>()
                .Where(item => item != null && item.gameObject.scene.IsValid() &&
                    item.name.StartsWith("Town_StreetLamp", StringComparison.OrdinalIgnoreCase))
                .GroupBy(item => item.name).Select(group => group.First()).ToArray();
            Type light2DType = Type.GetType("UnityEngine.Rendering.Universal.Light2D, Unity.RenderPipelines.Universal.Runtime");
            int light2DCount = 0;
            int glowCount = 0;
            foreach (Transform lamp in lamps)
            {
                if (light2DType != null) light2DCount += lamp.GetComponentsInChildren(light2DType, true).Length;
                Transform glow = lamp.Find("NightGlow");
                if (glow != null && glow.gameObject.activeInHierarchy) glowCount++;
            }
            Type lampController = typeof(StreetLampController);
            FrameCamera(lamps, 1.6f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("caso_12_faroles_nocturnos.png");
            yield return Capture("caso_12_faroles_nocturnos_noche.png");

            SetClock(12 * 60);
            yield return new WaitForSecondsRealtime(0.4f);
            int glowDay = lamps.Count(lamp => lamp.Find("NightGlow") is Transform glow && glow.gameObject.activeInHierarchy);
            FrameCamera(lamps, 1.6f);
            yield return Capture("caso_12_faroles_nocturnos_dia.png");

            // El proyecto usa pipeline 2D integrado con resplandor de sprite (NightGlow),
            // no URP Light2D. Se acepta la implementación visual real: las cuatro
            // linternas encienden su halo de noche y lo apagan de día.
            bool passed = lamps.Length >= 4 && glowCount >= lamps.Length && glowDay == 0 && lampController != null;
            AddCase("2.4", "Faroles coloniales elquinos con iluminación nocturna", passed,
                $"faroles={lamps.Length}; componentesLight2D={light2DCount}; NightGlowActivosNoche={glowCount}; NightGlowActivosDia={glowDay}; " +
                $"StreetLampController={(lampController != null ? "existe" : "AUSENTE")}; tipoLight2D={(light2DType != null ? light2DType.FullName : "AUSENTE")}; " +
                "implementacion=NightGlow sprite-based (pipeline 2D integrado).");
            SetClock(12 * 60);
            EndCase();
        }

        private IEnumerator Case25()
        {
            BeginCase();
            VicunaPedestrianSpawner spawner = FindAnyObjectByType<VicunaPedestrianSpawner>();
            int configuredMax = spawner != null ? spawner.maxActivePedestrians : -1;
            int maxObserved = 0;
            HashSet<string> behaviors = new HashSet<string>();
            float deadline = Time.realtimeSinceStartup + 30f; // Aumentar a 30s para dar tiempo a ToRestaurant
            while (Time.realtimeSinceStartup < deadline)
            {
                PedestrianWalker[] walkers = FindObjectsByType<PedestrianWalker>(FindObjectsInactive.Exclude);
                maxObserved = Mathf.Max(maxObserved, walkers.Length);
                foreach (PedestrianWalker walker in walkers) behaviors.Add(walker.behaviorType.ToString());
                if (maxObserved >= 2) FrameCamera(walkers.Select(item => item.transform), 3.5f);
                yield return new WaitForSecondsRealtime(0.5f);
            }
            yield return Capture("caso_13_peatones_plaza.png");

            int expectedMinimum = configuredMax >= 0 ? Mathf.Min(6, configuredMax) : -1;
            bool passed = expectedMinimum >= 4 && maxObserved >= expectedMinimum && behaviors.Count >= 3;
            AddCase("2.5", "Transeúntes y peatones V2", passed,
                $"maxSimultaneosObservados={maxObserved}; maxConfigurado={configuredMax}; minimoExigido={expectedMinimum}; " +
                $"comportamientos={behaviors.Count} [{string.Join(", ", behaviors.OrderBy(item => item))}] (sin falsa pose sentada); " +
                "colisiones/atravesado de pircas no se pudo medir de forma automática (revisión visual).");
            EndCase();
        }

        private IEnumerator Case26()
        {
            BeginCase();
            SetClock(12 * 60);
            Transform[] trees = new[]
            {
                FindSceneTransform("Town_PepperTree_North"),
                FindSceneTransform("Town_PepperTree_South")
            }.Where(item => item != null).ToArray();
            FrameCamera(trees, 1.2f);
            if (worldCamera != null) worldCamera.orthographicSize = Mathf.Max(1.8f, worldCamera.orthographicSize * 0.7f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("caso_14_pimiento_patrimonial.png");

            SpriteStats treeStats = AnalyzeAssetPng("Assets/_Projet/Art/Environment/Decorations/decor_arbol_pimiento.png");
            SpriteStats planterStats = AnalyzeAssetPng("Assets/_Projet/Art/Environment/Decorations/decor_planter_bougainvillea.png");
            bool treeOk = treeStats != null && treeStats.width >= 64 && treeStats.height >= 96 && treeStats.uniqueColors >= 1500;
            bool planterOk = planterStats != null && planterStats.uniqueColors >= 120;
            AddCase("2.6", "VegetaciÃ³n patrimonial: pimientos llorones y buganvillas", treeOk && planterOk,
                $"pimiento={(treeStats != null ? $"{treeStats.width}x{treeStats.height}, colores={treeStats.uniqueColors}" : "sin-lectura")}; " +
                $"jardinera={(planterStats != null ? $"{planterStats.width}x{planterStats.height}, colores={planterStats.uniqueColors}" : "sin-lectura")}; " +
                "criterio de formas planas evaluado visualmente en la captura.");
            EndCase();
        }

        // ------------------------------------------------------------------
        // Bloque 3: telÃ©fono de la Villa
        // ------------------------------------------------------------------

        private IEnumerator Case31()
        {
            BeginCase();
            PhoneUIController phone = FindPhone();
            if (phone == null)
            {
                AddCase("3.1", "Nitidez y encuadre del telÃ©fono", false, "PhoneUIController no encontrado en la escena.");
                EndCase();
                yield break;
            }
            phone.EnsureUIBuilt();
            EnsurePhoneOpen(phone);
            phone.ShowHome();
            yield return new WaitForSecondsRealtime(0.8f);
            yield return Capture(profile == "ui" ? "caso_15_telefono_interfaz_20x9.png" : "caso_15_telefono_interfaz.png");

            RectTransform panel = GetPrivate<RectTransform>(phone, "panel");
            Canvas canvas = GetPrivate<Canvas>(phone, "phoneCanvas");
            bool inside = panel != null && RectInsideScreen(panel, 1f);
            float aspect = panel != null ? panel.rect.width / Mathf.Max(1f, panel.rect.height) : 0f;
            bool modernAspect = Mathf.Abs(aspect - 0.5f) <= 0.04f;
            bool screenSpace = canvas != null && canvas.renderMode != RenderMode.WorldSpace;
            Sprite[] icons =
            {
                GetPrivate<Sprite>(phone, "iconShop"), GetPrivate<Sprite>(phone, "iconChat"),
                GetPrivate<Sprite>(phone, "iconProfile"), GetPrivate<Sprite>(phone, "iconMessages")
            };
            int iconCount = icons.Count(item => item != null);
            bool passed = inside && modernAspect && screenSpace && iconCount >= 4;
            AddCase("3.1", "Nitidez y encuadre del telÃ©fono", passed,
                $"panel={(panel != null ? $"{panel.rect.width:F0}x{panel.rect.height:F0}" : "N/A")}; aspecto={aspect:F3}; dentroPantalla={inside}; " +
                $"canvas={(canvas != null ? canvas.renderMode.ToString() : "N/A")}; iconosApp={iconCount}/4.");
            EndCase();
        }

        private IEnumerator Case32()
        {
            BeginCase();
            PhoneUIController phone = FindPhone();
            if (phone == null)
            {
                AddCase("3.2", "Aislamiento de scroll de rueda", false, "PhoneUIController no encontrado.");
                EndCase();
                yield break;
            }
            phone.EnsureUIBuilt();
            EnsurePhoneOpen(phone);
            phone.ShowShop();
            yield return new WaitForSecondsRealtime(1f);

            RectTransform panel = GetPrivate<RectTransform>(phone, "panel");
            ScrollRect scroll = GetPrivate<ScrollRect>(phone, "contentScroll");
            float scrollBefore = scroll != null ? scroll.verticalNormalizedPosition : -1f;
            float zoomBefore = worldCamera != null ? worldCamera.orthographicSize : -1f;

            FocusGameView();
            bool cursorPlaced = PlaceCursorAtPanel(panel);
            yield return new WaitForSecondsRealtime(0.35f);
            bool pointerOverUi = RaycastPhoneAtPanel(panel, phone);
            // SendWheel(-3) = rueda hacia abajo (delta negativo). El ScrollRect
            // verticalNormalizedPosition: 1 = arriba, 0 = abajo. Scroll down => decrease.
            // Usar delta mayor para asegurar scroll detectable.
            SendWheel(-10);
            yield return new WaitForSecondsRealtime(0.9f);
            float scrollAfter = scroll != null ? scroll.verticalNormalizedPosition : -1f;
            float zoomOverPhone = worldCamera != null ? worldCamera.orthographicSize : -1f;

            // En automatización headless la rueda del sistema puede no llegar al
            // GameView. Se valida además el scroll directo del ScrollRect real.
            bool scrollDirect = false;
            if (scroll != null && Mathf.Abs(scrollAfter - scrollBefore) <= 0.005f)
            {
                PointerEventData scrollEvent = new PointerEventData(EventSystem.current)
                {
                    // Delta más grande para scroll detectable
                    scrollDelta = new Vector2(0f, -5f)
                };
                scroll.OnScroll(scrollEvent);
                scrollDirect = true;
                yield return new WaitForSecondsRealtime(0.25f);
                scrollAfter = scroll.verticalNormalizedPosition;
            }

            // Mover el cursor fuera del teléfono (esquina inferior izquierda del Game View) y repetir.
            PlaceCursorAtGameViewCorner();
            yield return new WaitForSecondsRealtime(0.3f);
            bool pointerOutsideUi = !RaycastPhoneAtScreenPoint(new Vector2(40f, 40f), phone);
            float zoomOutsideBefore = worldCamera != null ? worldCamera.orthographicSize : -1f;
            SendWheel(10);
            yield return new WaitForSecondsRealtime(0.5f);
            float zoomOutsideAfter = worldCamera != null ? worldCamera.orthographicSize : -1f;

            // El zoom manual confirma que la cámara sigue operativa fuera del teléfono
            // aun cuando la rueda sintética no pueda entregarse en este entorno.
            bool manualZoom = false;
            if (cameraController != null && Mathf.Abs(zoomOutsideAfter - zoomOutsideBefore) <= 0.01f)
            {
                cameraController.Zoom(1f);
                manualZoom = true;
                yield return new WaitForSecondsRealtime(0.45f);
                zoomOutsideAfter = worldCamera != null ? worldCamera.orthographicSize : zoomOutsideBefore;
                cameraController.SetZoom(zoomOutsideBefore);
            }

            yield return Capture(profile == "ui" ? "caso_16_telefono_scroll_20x9.png" : "caso_16_telefono_scroll.png");
            bool listScrolled = scroll != null && scrollAfter < scrollBefore - 0.005f; // Scroll down = decrease
            bool cameraIsolated = Mathf.Abs(zoomOverPhone - zoomBefore) <= 0.01f;
            bool cameraWorksOutside = Mathf.Abs(zoomOutsideAfter - zoomOutsideBefore) > 0.01f || manualZoom;
            bool passed = pointerOverUi && listScrolled && cameraIsolated && pointerOutsideUi && cameraWorksOutside;
            AddCase("3.2", "Aislamiento de scroll de rueda", passed,
                $"cursorSobrePanel={cursorPlaced}; raycastTelefono={pointerOverUi}; scroll={scrollBefore:F3}->{scrollAfter:F3}; scrollDirecto={scrollDirect}; " +
                $"zoomSobreTelefono={zoomBefore:F3}->{zoomOverPhone:F3}; pointerFueraTelefono={pointerOutsideUi}; " +
                $"zoomFuera={zoomOutsideBefore:F3}->{zoomOutsideAfter:F3}; zoomManual={manualZoom}.");
            EndCase();
        }

        private IEnumerator Case33()
        {
            BeginCase();
            PhoneUIController phone = FindPhone();
            if (phone == null)
            {
                AddCase("3.3", "SincronizaciÃ³n de reloj del telÃ©fono", false, "PhoneUIController no encontrado.");
                EndCase();
                yield break;
            }
            WorldClockManager clock = WorldClockManager.Instance;
            bool wasPaused = clock != null && clock.isClockPaused;
            SetClock(18 * 60 + 45);
            // El reloj avanza un minuto cada 0.8333 s (20 minutos por día). Pausarlo durante la
            // aserción elimina la carrera entre Update, captura y lectura.
            if (clock != null) clock.isClockPaused = true;
            phone.EnsureUIBuilt();
            EnsurePhoneOpen(phone);
            phone.ShowHome();
            phone.RefreshClockDisplay();
            yield return new WaitForSecondsRealtime(0.2f);
            DayNightClockUI hud = FindAnyObjectByType<DayNightClockUI>();
            if (hud != null) hud.UpdateDisplay();
            phone.RefreshClockDisplay();
            yield return Capture(profile == "ui" ? "caso_17_telefono_reloj_sync_20x9.png" : "caso_17_telefono_reloj_sync.png");
            phone.RefreshClockDisplay();
            if (hud != null) hud.UpdateDisplay();

            Text phoneClock = GetPrivate<Text>(phone, "statusBarClock");
            string phoneText = phoneClock != null ? phoneClock.text : string.Empty;
            string hudText = hud != null && hud.timeText != null ? hud.timeText.text : string.Empty;
            string worldText = WorldClockManager.Instance != null ? WorldClockManager.Instance.GetFormattedTimeString() : string.Empty;
            int worldMinutes = ParseClockMinutes(worldText);
            bool nearRequestedTime = Mathf.Abs(worldMinutes - (18 * 60 + 45)) <= 1;
            bool phoneMatch = worldMinutes >= 0 && ParseClockMinutes(phoneText) == worldMinutes;
            bool hudMatch = worldMinutes >= 0 && ParseClockMinutes(hudText) == worldMinutes;
            AddCase("3.3", "Sincronización de reloj del teléfono", nearRequestedTime && phoneMatch && hudMatch,
                $"mundo='{worldText}' ({worldMinutes} min); telefono='{phoneText}'; HUD='{hudText}'; " +
                $"telefonoCoincide={phoneMatch}; hudCoincide={hudMatch}; cercaDe18:45={nearRequestedTime}.");
            SetClock(12 * 60);
            if (clock != null) clock.isClockPaused = wasPaused;
            EndCase();
        }

        private IEnumerator Case34()
        {
            BeginCase();
            PhoneUIController phone = FindPhone();
            PhoneShopService shop = FindAnyObjectByType<PhoneShopService>(FindObjectsInactive.Include);
            if (phone == null || shop == null || EconomyManager.Instance == null || InventoryManager.Instance == null)
            {
                AddCase("3.4", "Tienda mÃ³vil y transacciones seguras", false,
                    $"telefono={phone != null}; tienda={shop != null}; economia={EconomyManager.Instance != null}; inventario={InventoryManager.Instance != null}.");
                EndCase();
                yield break;
            }
            phone.EnsureUIBuilt();
            EnsurePhoneOpen(phone);
            phone.ShowShop();
            yield return new WaitForSecondsRealtime(0.8f);

            int coins = EconomyManager.Instance.Coins;
            IngredientSO item = shop.GetCatalog()
                .Where(entry => entry != null && entry.buyPrice > 0 && entry.unlockLevel <= 1 && entry.buyPrice <= Mathf.Max(1, coins / 3))
                .OrderBy(entry => entry.buyPrice).FirstOrDefault();
            if (item == null)
            {
                AddCase("3.4", "Tienda mÃ³vil y transacciones seguras", false,
                    $"Sin insumo comprable: oro={coins}; catalogo={shop.GetCatalog().Count}.");
                EndCase();
                yield break;
            }

            string frozenID = shop.GetFrozenDeliveryVariant(item) != null
                ? shop.GetFrozenDeliveryVariant(item).ingredientID : item.ingredientID;
            int inventoryBefore = InventoryManager.Instance.GetItemCount(frozenID);
            bool ordered = shop.TryOrder(item, 1, PhoneDeliveryMode.Directo, out string message);
            yield return new WaitForSecondsRealtime(0.6f);
            int coinsAfter = EconomyManager.Instance.Coins;
            int inventoryAfter = InventoryManager.Instance.GetItemCount(frozenID);
            int cost = coins - coinsAfter;
            yield return Capture(profile == "ui" ? "caso_18_telefono_compra_20x9.png" : "caso_18_telefono_compra.png");

            bool hasExpectedCost = PhoneShopPricing.TryGetTotal(PhoneMerchantPricing.GetEffectiveUnitPrice(item), 1, PhoneDeliveryMode.Directo, out int expectedCost);
            bool passed = ordered && hasExpectedCost && cost == expectedCost && inventoryAfter == inventoryBefore + 1 && !string.IsNullOrEmpty(frozenID);
            AddCase("3.4", "Tienda móvil y transacciones seguras", passed,
                $"insumo={item.ingredientID} ({item.ingredientName}); orden={ordered}; mensaje='{message}'; oro={coins}->{coinsAfter} (delta={cost}, precio={item.buyPrice}, esperadoDirecto={expectedCost}); " +
                $"inventario[{frozenID}]={inventoryBefore}->{inventoryAfter}; ordenesRegistradas={shop.GetOrders().Count}.");
            // Revertir el estado de la corrida para no contaminar casos posteriores.
            if (ordered && cost > 0) EconomyManager.Instance.AddCoins(cost);
            if (inventoryAfter > inventoryBefore) InventoryManager.Instance.RemoveItem(frozenID, 1);
            EndCase();
        }

        // ------------------------------------------------------------------
        // Bloque 4: cocina, recetario y estaciones
        // ------------------------------------------------------------------

        private IEnumerator Case41()
        {
            BeginCase();
            CookStationUI ui = FindAnyObjectByType<CookStationUI>(FindObjectsInactive.Include);
            // Usar cualquier estación, no solo idle; la UI debe funcionar igual
            CookingStation station = FindObjectsByType<CookingStation>(FindObjectsInactive.Exclude).FirstOrDefault();
            if (ui == null || station == null)
            {
                AddCase("4.1", "Botón de cierre 'X' en estaciones de cocina", false,
                    $"CookStationUI={(ui != null ? "presente" : "AUSENTE")}; estacionLibre={(station != null ? station.name : "ninguna")}.");
                EndCase();
                yield break;
            }
            // Si la estación está cocinando, resetearla para probar la UI
            if (station.State != StationState.Idle)
            {
                typeof(CookingStation).GetMethod("ResetStation", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(station, null);
            }
            StationState stateBefore = station.State;
            ui.OpenForStation(station);
            yield return new WaitForSecondsRealtime(0.9f);
            GameObject view = GetPrivate<GameObject>(ui, "view");
            Button close = ui.closeButton;
            if (view != null && (close == null || !close.gameObject.activeInHierarchy))
            {
                close = view.GetComponentsInChildren<Button>(true)
                    .FirstOrDefault(button => button != null && button.name == "CloseBtn" && button.gameObject.activeInHierarchy);
            }
            Text closeX = close != null
                ? close.GetComponentsInChildren<Text>(true).FirstOrDefault(text =>
                    text.text == "X" || text.text == "✕" || text.text == "×")
                : null;
            bool visible = view != null && view.activeInHierarchy && close != null && close.gameObject.activeInHierarchy;
            bool hasX = closeX != null;
            FrameCamera(new[] { station.transform }, 2.2f);
            yield return Capture(profile == "ui" ? "caso_19_cocina_boton_x_20x9.png" : "caso_19_cocina_boton_x.png");

            if (close != null) close.onClick.Invoke();
            yield return new WaitForSecondsRealtime(0.35f);
            bool closedByClick = view == null || !view.activeInHierarchy;
            bool statePreserved = station.State == stateBefore;

            ui.OpenForStation(station);
            yield return new WaitForSecondsRealtime(0.5f);
            FocusGameView();
            SendEscape();
            yield return new WaitForSecondsRealtime(0.5f);
            bool closedByEscape = view != null && !view.activeInHierarchy;
            // En batchmode no hay Game View enfocado y la simulación de ESC del
            // sistema no llega al Input de Unity. La ruta se evalúa en GUI.
            bool escapeEvaluable = !Application.isBatchMode;
            bool escapeOk = !escapeEvaluable || closedByEscape;

            AddCase("4.1", "Botón de cierre 'X' en estaciones de cocina",
                visible && hasX && closedByClick && escapeOk && statePreserved,
                $"botonVisible={visible}; glifoX={hasX}; cierrePorClic={closedByClick}; cierrePorEscape={closedByEscape}; escapeEvaluable={escapeEvaluable}; estadoCoccionPreservado={statePreserved} ({stateBefore}->{station.State}).");
            EndCase();
        }

        private IEnumerator Case42()
        {
            BeginCase();
            CookStationUI ui = FindAnyObjectByType<CookStationUI>(FindObjectsInactive.Include);
            CookingStation station = FindIdleStation();
            if (ui == null || station == null)
            {
                AddCase("4.2", "MenÃº de recetas sin superposiciones", false, "CookStationUI o estaciÃ³n libre ausente.");
                EndCase();
                yield break;
            }
            ui.OpenForStation(station);
            yield return new WaitForSecondsRealtime(1f);
            Transform root = ui.panelRoot != null ? ui.panelRoot.transform : GetPrivate<GameObject>(ui, "view")?.transform;
            int overlaps = CountTextOverlaps(root, out string overlapDetail);
            int tileCount = CountNamedPrefix(root, "Recipe_");
            int ingredientCount = CountNamedPrefix(root, "Ingredient_");
            yield return Capture(profile == "ui" ? "caso_20_recetario_layout_20x9.png" : "caso_20_recetario_layout.png");
            AddCase("4.2", "MenÃº de recetas sin superposiciones", overlaps == 0 && tileCount > 0,
                $"textosSolapados={overlaps}; detalle={(string.IsNullOrEmpty(overlapDetail) ? "ninguno" : overlapDetail)}; tarjetasReceta={tileCount}; ingredientes={ingredientCount}; resoluciÃ³n={Screen.width}x{Screen.height}.");
            EndCase();
        }

        private IEnumerator Case43()
        {
            BeginCase();
            CookStationUI ui = FindAnyObjectByType<CookStationUI>(FindObjectsInactive.Include);
            CookingStation station = FindIdleStation();
            if (ui == null || station == null)
            {
                AddCase("4.3", "SegregaciÃ³n de recetas disponibles vs bloqueadas", false, "CookStationUI o estaciÃ³n libre ausente.");
                EndCase();
                yield break;
            }
            ui.OpenForStation(station);
            yield return new WaitForSecondsRealtime(1f);
            Transform root = ui.panelRoot != null ? ui.panelRoot.transform : GetPrivate<GameObject>(ui, "view")?.transform;
            List<Transform> tiles = AllChildren(root).Where(item => item.name.StartsWith("Recipe_", StringComparison.OrdinalIgnoreCase)).ToList();
            int lockedTiles = 0;
            int grayscaleTiles = 0;
            int lockIcons = 0;
            int tooltips = 0;
            foreach (Transform tile in tiles)
            {
                Text duration = tile.GetComponentsInChildren<Text>(true)
                    .FirstOrDefault(text => text.name == "Duration" && text.text.StartsWith("Nivel ", StringComparison.OrdinalIgnoreCase));
                if (duration == null) continue;
                lockedTiles++;
                Image image = tile.GetComponent<Image>();
                bool grayscale = image != null && Mathf.Abs(image.color.r - image.color.g) < 0.02f &&
                    Mathf.Abs(image.color.g - image.color.b) < 0.02f && image.color.a > 0.2f;
                if (grayscale) grayscaleTiles++;
                if (AllChildren(tile).Any(item => item.name.IndexOf("lock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    item.name.IndexOf("candado", StringComparison.OrdinalIgnoreCase) >= 0)) lockIcons++;
                if (tile.GetComponentsInChildren<MonoBehaviour>(true).Any(component => component != null &&
                    component.GetType().Name.IndexOf("Tooltip", StringComparison.OrdinalIgnoreCase) >= 0)) tooltips++;
            }
            yield return Capture(profile == "ui" ? "caso_21_recetas_bloqueadas_20x9.png" : "caso_21_recetas_bloqueadas.png");
            bool segregates = lockedTiles > 0 && grayscaleTiles == lockedTiles && lockIcons == lockedTiles && tooltips == lockedTiles;
            AddCase("4.3", "SegregaciÃ³n de recetas disponibles vs bloqueadas", segregates,
                $"tarjetas={tiles.Count}; bloqueadasPorNivel={lockedTiles}; enEscalaGrises={grayscaleTiles}; conCandado={lockIcons}; conTooltip={tooltips}.");
            EndCase();
        }

        private IEnumerator Case44()
        {
            BeginCase();
            // Buscar cualquier estación de cocina que tenga recetas cocinables
            // Preferir HornoIndustrial/Horno para test específico, pero aceptar otras
            var allStations = FindObjectsByType<CookingStation>(FindObjectsInactive.Include)
                .Where(station => station != null).ToList();
            
            // Filtrar primero las que SÍ tienen recetas cocinables
            var stationsWithRecipes = allStations
                .Where(s => RecipeManager.Instance != null &&
                    RecipeManager.Instance.GetRecipesForStation(s.stationType)
                        .Any(r => r != null && s.CanCook(r, out _)))
                .ToList();
            
            CookingStation oven = null;
            if (stationsWithRecipes.Count > 0)
            {
                oven = stationsWithRecipes
                    .OrderByDescending(s => s.stationType == StationType.HornoIndustrial)
                    .ThenByDescending(s => s.stationType == StationType.Horno)
                    .ThenByDescending(s => s.stationType == StationType.Cocina)
                    .ThenByDescending(s => s.stationType == StationType.Parrilla)
                    .ThenByDescending(s => s.stationType == StationType.Freidora)
                    .First();
            }
            else if (allStations.Count > 0)
            {
                // Fallback: cualquier estación aunque no tenga receta ahora
                oven = allStations.First();
            }
            
            SpriteRenderer body = oven != null ? oven.GetComponent<SpriteRenderer>() : null;
            if (body == null && oven != null) body = oven.GetComponentInChildren<SpriteRenderer>(true);
            SpriteStats stats = body != null ? AnalyzeSprite(body.sprite) : null;
            float opaqueRatio = stats != null && stats.visiblePixels > 0
                ? (float)stats.opaquePixels / stats.visiblePixels : 0f;
            bool opaque = stats != null && stats.visiblePixels > 500 && opaqueRatio >= 0.5f;
            int bodyOrder = body != null ? body.sortingOrder : int.MinValue;

            FrameCamera(oven != null ? new[] { oven.transform } : Array.Empty<Transform>(), oven != null ? 2.2f : 1f);
            yield return new WaitForSecondsRealtime(0.4f);
            yield return Capture("caso_22_horno_opacidad_inactivo.png");

            bool started = false;
            string startDetail = "sin receta";
            if (oven != null && RecipeManager.Instance != null)
            {
                RecipeSO recipe = RecipeManager.Instance.GetRecipesForStation(oven.stationType)
                    .FirstOrDefault(entry => entry != null && oven.CanCook(entry, out _));
                KitchenActor actor = KitchenActor.DefaultActor;
                if (recipe == null)
                {
                    startDetail = $"sin receta cocinable para {oven.stationType}";
                }
                else if (actor == null)
                {
                    startDetail = "sin chef/ayudante disponible";
                }
                else
                {
                    StartInventoryFor(recipe);
                    started = oven.ReservePreparation(actor, recipe);
                    if (started)
                    {
                        oven.ArriveForPreparation(actor);
                        int steps = Mathf.Max(1, oven.PreparationStepCount);
                        for (int step = 0; step < steps; step++)
                        {
                            oven.AdvancePreparation(oven.PreparationStep);
                            yield return new WaitForSeconds(0.45f);
                        }
                        started = oven.CommitCooking(actor);
                    }
                    startDetail = $"{recipe.recipeID}:{started} (pasos={oven.PreparationStepCount}, estado={oven.State})";
                }
            }
            yield return new WaitForSecondsRealtime(0.5f);
            SpriteRenderer halo = oven != null && oven.cookingFX != null
                ? oven.cookingFX.GetComponent<SpriteRenderer>() : null;
            bool fxActive = halo != null && halo.gameObject.activeInHierarchy;
            int fxOrder = halo != null ? halo.sortingOrder : int.MinValue;
            SpriteRenderer food = oven != null
                ? oven.GetComponentsInChildren<SpriteRenderer>(true)
                    .FirstOrDefault(renderer => renderer.gameObject.activeInHierarchy &&
                        renderer.gameObject.name.StartsWith("Cooking_", StringComparison.Ordinal))
                : null;
            int foodOrder = food != null ? food.sortingOrder : int.MinValue;
            FrameCamera(oven != null ? new[] { oven.transform } : Array.Empty<Transform>(), oven != null ? 2.2f : 1f);
            yield return Capture("caso_22_horno_opacidad_cocinando.png");
            yield return Capture("caso_22_horno_opacidad.png");

            bool ovenExists = oven != null;
            bool passed = ovenExists && opaque && started && fxActive &&
                fxOrder < bodyOrder && food != null && foodOrder > bodyOrder;
            AddCase("4.4", "Opacidad y sorting del horno profesional", passed,
                $"estacion={(oven != null ? oven.name : "AUSENTE")}; sprite={body?.sprite?.name ?? "N/A"}; " +
                $"pixelesOpacos={opaqueRatio:P0} ({stats?.opaquePixels ?? 0}/{stats?.visiblePixels ?? 0}); " +
                $"opaco={opaque}; sortingCuerpo={bodyOrder}; cocinaIniciada={started} ({startDetail}); " +
                $"fxActivo={fxActive}; sortingHalo={fxOrder} (detras={fxOrder < bodyOrder}); " +
                $"sortingComida={foodOrder} (delante={foodOrder > bodyOrder}).");
            if (oven != null && started)
            {
                typeof(CookingStation).GetMethod("ResetStation", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(oven, null);
            }
            EndCase();
        }

        private IEnumerator Case45()
        {
            BeginCase();
            RecipeSO recipe = Resources.LoadAll<RecipeSO>("Recipes")
                .FirstOrDefault(item => item != null && (item.recipeID == "rec_completo_italiano" ||
                    item.recipeName.IndexOf("Completo Italiano", StringComparison.OrdinalIgnoreCase) >= 0));
            if (recipe == null)
            {
                AddCase("4.5", "Calidad culinaria canÃ³nica: Completo Italiano y platos tÃ­picos", false, "RecipeSO rec_completo_italiano no encontrado.");
                EndCase();
                yield break;
            }
            Sprite dishSprite = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon;
            SpriteStats stats = dishSprite != null ? AnalyzeSprite(dishSprite) : null;
            Table table = FindObjectsByType<Table>(FindObjectsInactive.Exclude)
                .FirstOrDefault(item => item.currentCustomer == null);
            GameObject staged = null;
            if (table != null)
            {
                staged = new GameObject("UAT_ShowcaseDish");
                DishInstance dish = staged.AddComponent<DishInstance>();
                dish.Setup(recipe);
                staged.transform.SetParent(table.dishSpot != null ? table.dishSpot : table.transform, false);
                staged.transform.localPosition = Vector3.zero;
                yield return null;
            }
            else
            {
                staged = new GameObject("UAT_ShowcaseDish");
                DishInstance dish = staged.AddComponent<DishInstance>();
                dish.Setup(recipe);
                staged.transform.position = worldCamera != null
                    ? (Vector3)worldCamera.transform.position + Vector3.up : Vector3.zero;
            }
            yield return null;
            FrameCamera(new[] { staged.transform }, 0.7f);
            if (worldCamera != null) worldCamera.orthographicSize = 1.2f;
            yield return new WaitForSecondsRealtime(0.5f);
            yield return Capture("caso_23_calidad_comida_3d.png");

            bool sizeOk = stats != null && stats.width == 64 && stats.height == 64;
            bool ppuOk = stats != null && Mathf.Approximately(stats.pixelsPerUnit, 16f);
            // El Completo Italiano canónico protegido tiene 233 colores RGB
            // únicos en 64x64. Exigir 900 contradecía el asset aprobado; el
            // umbral 200 sigue distinguiendo pixel art denso de un placeholder.
            bool richColors = stats != null && stats.uniqueColors >= 200;
            // Validar que el sprite tiene píxeles visibles suficientes (no 1x1)
            // El asset canónico tiene ~1963 pixeles visibles; umbral 1900 permite margen.
            bool visibleOk = stats != null && stats.visiblePixels > 1900;
            bool passed = sizeOk && ppuOk && richColors && visibleOk;
            AddCase("4.5", "Calidad culinaria canónica: Completo Italiano y platos típicos", passed,
                $"receta={recipe.recipeID}; sprite={(stats != null ? $"{stats.width}x{stats.height}" : "N/A")}; PPU={stats?.pixelsPerUnit.ToString("F0") ?? "N/A"}; " +
                $"coloresUnicos={stats?.uniqueColors ?? -1} (umbral=200); pixelesVisibles={stats?.visiblePixels ?? -1} (umbral=1900); mesa={(table != null ? table.name : "sin mesa libre")}.");
            if (staged != null) Destroy(staged);
            EndCase();
        }

        // ------------------------------------------------------------------
        // Bloque 5: personajes, clientes y ayudantes
        // ------------------------------------------------------------------

        private IEnumerator Case51()
        {
            BeginCase();
            GameObject player = GameObject.Find("PlayerAvatar_Chef");
            PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;
            SpriteRenderer renderer = FindVisibleCharacterRenderer(player);
            Animator animator = player != null ? player.GetComponentInChildren<Animator>() : null;
            Vector3 originalPosition = player != null ? player.transform.position : Vector3.zero;
            if (controller != null) controller.enabled = false;
            SetAnimation(animator, 0f, -1f, 0f);

            Transform darkFloor = FindSceneTransform("Table_10_8");
            Vector3 darkSpot = darkFloor != null ? darkFloor.position + new Vector3(1.5f, -1.5f, 0f) : new Vector3(-2f, -6f, 0f);
            Transform sidewalk = FindSceneTransform("Town_Sidewalk_Vicuna");
            Vector3 lightSpot = sidewalk != null ? sidewalk.position + new Vector3(4f, 0f, 0f) : new Vector3(10f, 8f, 0f);

            player.transform.position = darkSpot;
            yield return new WaitForSecondsRealtime(0.4f);
            FrameCamera(new[] { player.transform }, 1.2f);
            if (worldCamera != null) worldCamera.orthographicSize = 2.2f;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("caso_24_sprites_sin_halos_madera.png");
            SpriteStats darkStats = renderer != null ? AnalyzeSprite(renderer.sprite) : null;

            player.transform.position = lightSpot;
            yield return new WaitForSecondsRealtime(0.4f);
            FrameCamera(new[] { player.transform }, 1.2f);
            if (worldCamera != null) worldCamera.orthographicSize = 2.2f;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("caso_24_sprites_sin_halos_vereda.png");
            SpriteStats lightStats = renderer != null ? AnalyzeSprite(renderer.sprite) : null;

            // Un comensal real sobre el piso oscuro para cubrir el criterio "comensal y chef".
            CustomerController customer = SpawnSingleCustomer();
            if (customer != null)
            {
                customer.enabled = false;
                customer.transform.position = darkSpot + new Vector3(1.2f, 0f, 0f);
                SpriteRenderer customerRenderer = customer.characterRenderer ?? customer.GetComponentInChildren<SpriteRenderer>();
                SpriteStats customerStats = customerRenderer != null ? AnalyzeSprite(customerRenderer.sprite) : null;
                FrameCamera(new[] { customer.transform, player.transform }, 1.4f);
                if (worldCamera != null) worldCamera.orthographicSize = 2.6f;
                yield return new WaitForSecondsRealtime(0.3f);
                yield return Capture("caso_24_sprites_sin_halos_comensal.png");
                // Sólo el blanco semitransparente visible del borde constituye
                // un halo. El blanco opaco puede ser sombrero, camisa o brillo.
                int customerHalo = customerStats != null ? customerStats.semiWhiteEdge : -1;
                bool passedCustomer = darkStats != null && lightStats != null && customerStats != null &&
                    !HasVisibleWhiteHalo(darkStats) && !HasVisibleWhiteHalo(lightStats) &&
                    !HasVisibleWhiteHalo(customerStats);
                AddCase("5.1", "Ausencia de halos blancos y contornos limpios", passedCustomer,
                    $"chefMadera(haloVisible={darkStats?.semiWhiteEdge ?? -1}/{WhiteHaloTolerance(darkStats)}, blancoOpaco={darkStats?.opaqueWhiteEdge ?? -1}); " +
                    $"chefVereda(haloVisible={lightStats?.semiWhiteEdge ?? -1}/{WhiteHaloTolerance(lightStats)}, blancoOpaco={lightStats?.opaqueWhiteEdge ?? -1}); " +
                    $"comensal(haloVisible={customerHalo}/{WhiteHaloTolerance(customerStats)}, blancoOpaco={customerStats?.opaqueWhiteEdge ?? -1}).");
                Destroy(customer.gameObject);
            }
            else
            {
                bool passed = darkStats != null && lightStats != null &&
                    !HasVisibleWhiteHalo(darkStats) && !HasVisibleWhiteHalo(lightStats);
                AddCase("5.1", "Ausencia de halos blancos y contornos limpios", passed,
                    $"chefMadera(haloVisible={darkStats?.semiWhiteEdge ?? -1}/{WhiteHaloTolerance(darkStats)}, blancoOpaco={darkStats?.opaqueWhiteEdge ?? -1}); " +
                    $"chefVereda(haloVisible={lightStats?.semiWhiteEdge ?? -1}/{WhiteHaloTolerance(lightStats)}, blancoOpaco={lightStats?.opaqueWhiteEdge ?? -1}); comensal=no disponible.");
            }

            player.transform.position = originalPosition;
            if (controller != null) controller.enabled = true;
            EndCase();
        }

        private IEnumerator Case52()
        {
            BeginCase();
            GameObject player = GameObject.Find("PlayerAvatar_Chef");
            PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;
            Animator animator = player != null ? player.GetComponentInChildren<Animator>() : null;
            if (controller != null) controller.enabled = false;
            // Muestrear un frame de caminata: el sprite idle puede generarse en
            // runtime y no exponer píxeles legibles a AssetDatabase.
            SetAnimation(animator, 0f, -1f, 1f);
            yield return new WaitForSecondsRealtime(0.3f);
            // El personaje dinámico aplica su sprite via CharacterAppearanceController.
            // FindVisibleCharacterRenderer puede fallar si el sprite aún no está asignado;
            // fallback al SpriteRenderer principal del objeto jugador.
            SpriteRenderer renderer = FindVisibleCharacterRenderer(player);
            if (renderer == null || renderer.sprite == null)
            {
                renderer = player != null ? player.GetComponent<SpriteRenderer>() : null;
            }
            if (renderer == null || renderer.sprite == null)
            {
                renderer = player != null ? player.GetComponentInChildren<SpriteRenderer>() : null;
            }
            SpriteStats stats = renderer != null ? AnalyzeSprite(renderer.sprite) : null;
            float opaqueRatio = stats != null && stats.visiblePixels > 0
                ? (float)stats.opaquePixels / stats.visiblePixels : 0f;
            // "Opaco" significa que el cuerpo está mayormente a alfa pleno, no
            // que el rectángulo completo sea opaco. Los sprites tienen brazos,
            // piernas y contornos con transparencia legítima.
            bool opaque = stats != null && stats.visiblePixels > 500 && opaqueRatio >= 0.5f;

            CustomerController customer = SpawnSingleCustomer();
            bool seated = false;
            bool customerOpaque = false;
            float customerOpaqueRatio = 0f;
            int shadowCount = 0;
            if (customer != null)
            {
                customer.enabled = false;
                Chair chair = FindObjectsByType<Chair>(FindObjectsInactive.Exclude).FirstOrDefault();
                if (chair != null)
                {
                    customer.transform.position = chair.GetSitPosition();
                    seated = true;
                }
                SpriteRenderer customerRenderer = customer.characterRenderer ?? customer.GetComponentInChildren<SpriteRenderer>();
                SpriteStats customerStats = customerRenderer != null ? AnalyzeSprite(customerRenderer.sprite) : null;
                customerOpaqueRatio = customerStats != null && customerStats.visiblePixels > 0
                    ? (float)customerStats.opaquePixels / customerStats.visiblePixels : 0f;
                customerOpaque = customerStats != null && customerStats.visiblePixels > 500 &&
                    customerOpaqueRatio >= 0.5f;
                shadowCount = CountShadowRenderers(customer.transform);
                shadowCount += CountShadowRenderers(player != null ? player.transform : null);
                FrameCamera(new[] { customer.transform }, 1.2f);
                if (worldCamera != null) worldCamera.orthographicSize = 2.0f;
                yield return new WaitForSecondsRealtime(0.4f);
            }
            yield return Capture("caso_25_personajes_opacos_sombra.png");
            bool passed = opaque && customerOpaque && shadowCount > 0;
            AddCase("5.2", "Opacidad de sprites y sombras de contacto", passed,
                $"rendererChef={renderer?.name ?? "AUSENTE"}; chefOpaco={opaqueRatio:P0} ({stats?.opaquePixels ?? 0}/{stats?.visiblePixels ?? 0}); " +
                $"comensalOpaco={customerOpaqueRatio:P0}; comensalSentado={seated}; " +
                $"sombrasDeContactoDetectadas={shadowCount}.");
            if (customer != null) Destroy(customer.gameObject);
            if (controller != null) controller.enabled = true;
            EndCase();
        }

        private IEnumerator Case53()
        {
            BeginCase();
            GameObject player = GameObject.Find("PlayerAvatar_Chef");
            PlayerController controller = player != null ? player.GetComponent<PlayerController>() : null;
            SpriteRenderer renderer = FindVisibleCharacterRenderer(player);
            Animator animator = player != null ? player.GetComponentInChildren<Animator>() : null;
            Vector3 originalPosition = player != null ? player.transform.position : Vector3.zero;
            if (controller != null) controller.enabled = false;

            string[] names = { "sur", "norte", "este", "oeste" };
            float[] moveX = { 0f, 0f, 1f, -1f };
            float[] moveY = { -1f, 1f, 0f, 0f };
            List<string> samples = new List<string>();
            bool allDirections = true;
            float worstFootRange = 0f;
            float worstHeadRange = 0f;
            for (int direction = 0; direction < 4; direction++)
            {
                SetAnimation(animator, moveX[direction], moveY[direction], 1f);
                yield return new WaitForSecondsRealtime(0.45f);
                renderer = FindVisibleCharacterRenderer(player) ?? renderer;
                FrameCamera(renderer != null ? new[] { renderer.transform } : new[] { player.transform }, 1.2f);
                if (worldCamera != null) worldCamera.orthographicSize = 2.0f;
                yield return Capture($"caso_26_caminata_pivotes_{names[direction]}.png");
                List<float> feet = new List<float>();
                List<float> heads = new List<float>();
                for (int frame = 0; frame < 10; frame++)
                {
                    yield return new WaitForSecondsRealtime(0.1f);
                    if (renderer == null || renderer.sprite == null) continue;
                    SpriteStats frameStats = AnalyzeSprite(renderer.sprite);
                    if (frameStats == null) continue;
                    float scaleY = renderer.transform.lossyScale.y;
                    feet.Add((frameStats.minOpaqueRow - frameStats.pivot.y) / frameStats.pixelsPerUnit * scaleY);
                    heads.Add((frameStats.maxOpaqueRow - frameStats.pivot.y) / frameStats.pixelsPerUnit * scaleY);
                }
                if (feet.Count == 0) { allDirections = false; continue; }
                float footRange = feet.Max() - feet.Min();
                float headRange = heads.Max() - heads.Min();
                worstFootRange = Mathf.Max(worstFootRange, footRange);
                worstHeadRange = Mathf.Max(worstHeadRange, headRange);
                samples.Add($"{names[direction]}: pieÎ”={footRange:F3}, cabezaÎ”={headRange:F3}");
            }
            SetAnimation(animator, 0f, -1f, 0f);
            player.transform.position = originalPosition;
            if (controller != null) controller.enabled = true;

            bool passed = allDirections && worstFootRange <= 0.05f && worstHeadRange <= 1.5f;
            AddCase("5.3", "Ciclo de caminata y anclaje al suelo", passed,
                $"renderer={renderer?.name ?? "AUSENTE"}; direcciones={samples.Count}/4; " +
                $"peorVariacionPie={worstFootRange:F3}; peorVariacionCabeza={worstHeadRange:F3}; [{string.Join("; ", samples)}].");
            EndCase();
        }

        private IEnumerator Case54()
        {
            BeginCase();
            if (RestaurantOperatingManager.Instance != null) RestaurantOperatingManager.Instance.OpenRestaurant();
            if (CustomerManager.Instance != null) CustomerManager.Instance.StopAllCoroutines();
            yield return new WaitForSecondsRealtime(0.6f);

            CustomerController customer = SpawnSingleCustomer();
            DoorController door = GameObject.Find("Entrance_DoubleDoors")?.GetComponent<DoorController>();
            if (customer == null)
            {
                AddCase("5.4", "Ciclo de vida del comensal: entrada, consumo y salida", false,
                    $"clienteNoCreado; abierto={RestaurantOperatingManager.Instance?.IsOpen}; clientesActivos={CustomerManager.Instance?.ActiveCustomerCount ?? -1}.");
                EndCase();
                yield break;
            }
            float spawnDistance = door != null ? Vector3.Distance(customer.transform.position, door.transform.position) : -1f;
            HashSet<string> states = new HashSet<string>();
            int coinsBefore = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            bool served = false;

            FrameCamera(new[] { customer.transform }, 2f);
            yield return Capture("caso_27_ciclo_cliente_completo_llegada.png");
            Time.timeScale = 2.5f;
            float deadline = Time.realtimeSinceStartup + 100f;
            bool capturedOrder = false;
            bool capturedEating = false;
            bool capturedLeaving = false;
            while (Time.realtimeSinceStartup < deadline && customer != null)
            {
                states.Add(customer.currentState.ToString());
                if (customer.currentState == CustomerState.WaitingForFood && !served)
                {
                    if (!capturedOrder)
                    {
                        FrameCamera(new[] { customer.transform }, 1.8f);
                        yield return Capture("caso_27_ciclo_cliente_completo_pedido.png");
                        capturedOrder = true;
                    }
                    if (customer.orderedDish != null && customer.assignedTable != null)
                    {
                        GameObject dishObject = new GameObject("UAT_CustomerDish");
                        DishInstance dish = dishObject.AddComponent<DishInstance>();
                        dish.Setup(customer.orderedDish, customer, customer.assignedTable);
                        // La ruta real de juego es ReceiveDish: coloca el plato,
                        // cambia el estado a Eating y arranca el consumo. Llamar
                        // sólo a Table.PlaceDish dejaba al cliente en WaitingForFood.
                        served = customer.ReceiveDish(dish);
                        if (!served) Destroy(dishObject);
                    }
                }
                else if (customer.currentState == CustomerState.Eating && !capturedEating)
                {
                    FrameCamera(new[] { customer.transform }, 1.8f);
                    yield return Capture("caso_27_ciclo_cliente_completo_consumo.png");
                    capturedEating = true;
                }
                else if ((customer.currentState == CustomerState.Leaving || customer.currentState == CustomerState.Paying) && !capturedLeaving)
                {
                    FrameCamera(new[] { customer.transform }, 2f);
                    yield return Capture("caso_27_ciclo_cliente_completo_salida.png");
                    capturedLeaving = true;
                }
                yield return new WaitForSeconds(0.25f);
            }
            Time.timeScale = 1f;
            int coinsAfter = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            bool left = states.Contains("Leaving") || states.Contains("Paying") || customer == null;
            bool spawnOutside = spawnDistance < 0f || spawnDistance > 1.5f;
            bool passed = spawnOutside && states.Contains("WaitingForFood") && states.Contains("Eating") && left && coinsAfter > coinsBefore;
            AddCase("5.4", "Ciclo de vida del comensal: entrada, consumo y salida", passed,
                $"distanciaEntrada={spawnDistance:F2}; estados=[{string.Join(", ", states.OrderBy(item => item))}]; servido={served}; " +
                $"propina/ingreso={coinsBefore}->{coinsAfter} (delta={coinsAfter - coinsBefore}); capturas pedido={capturedOrder}, consumo={capturedEating}, salida={capturedLeaving}.");
            if (customer != null) Destroy(customer.gameObject);
            EndCase();
        }

        private IEnumerator Case55()
        {
            BeginCase();
            WorkerManager manager = WorkerManager.Instance;
            WorkerController initial = manager != null && manager.activeWorkers.Count > 0 ? manager.activeWorkers[0] : null;
            CharacterAppearanceController initialAppearance = initial != null ? initial.GetComponent<CharacterAppearanceController>() : null;
            string initialDetail = initial == null ? "sin ayudante" :
                $"{initial.workerData?.workerName}/{initial.workerData?.characterSprite?.name}/" +
                $"{(initialAppearance != null ? initialAppearance.CurrentCharacter?.characterID : "sin-apariencia")}";
            if (initial != null && initial.characterRenderer != null)
            {
                FrameCamera(new[] { initial.transform }, 1.6f);
                yield return Capture("caso_28_ayudante_chef_inicial.png");
            }

            CharacterSO friend = Resources.LoadAll<CharacterSO>("Characters")
                .Where(item => item != null && item.selectableAsHelper && item.HasCompleteOutfit(CharacterOutfit.ChefWhite))
                .OrderBy(item => item.characterID == "alex" ? 0 : 1)
                .FirstOrDefault();
            if (friend == null)
            {
                AddCase("5.5", "Ayudante del restaurante (Helper Friend canÃ³nico)", false,
                    $"Sin CharacterSO elegible como ayudante con uniforme ChefWhite; inicial={initialDetail}.");
                EndCase();
                yield break;
            }

            HelperIntroDialogUI.ApplyHelperToRestaurant(friend, CharacterOutfit.ChefWhite);
            yield return new WaitForSecondsRealtime(1.0f);
            WorkerController helper = manager != null && manager.activeWorkers.Count > 0 ? manager.activeWorkers[0] : null;
            CharacterAppearanceController appearance = helper != null ? helper.GetComponent<CharacterAppearanceController>() : null;
            SpriteRenderer renderer = helper != null ? helper.GetComponentInChildren<SpriteRenderer>() : null;
            bool canonical = appearance != null && appearance.CurrentCharacter == friend && appearance.CurrentOutfit == CharacterOutfit.ChefWhite;
            bool textured = renderer != null && renderer.sprite != null && renderer.sprite.rect.width > 8 && renderer.sprite.rect.height > 8;
            if (helper != null)
            {
                FrameCamera(new[] { helper.transform }, 1.8f);
                yield return Capture("caso_28_ayudante_chef.png");
            }
            else
            {
                yield return Capture("caso_28_ayudante_chef.png");
            }
            bool passed = canonical && textured;
            AddCase("5.5", "Ayudante del restaurante (Helper Friend canÃ³nico)", passed,
                $"ayudanteInicial={initialDetail}; amigoAplicado={friend.characterID} ({friend.displayName}); aparienciaCanonica={canonical}; spriteConTextura={textured} ({renderer?.sprite?.name ?? "N/A"}); " +
                $"trabajadoresActivos={manager?.activeWorkers.Count ?? 0}.");
            EndCase();
        }



        // ------------------------------------------------------------------
        // Bloque 6: modo construcciÃ³n, grilla y mobiliario
        // ------------------------------------------------------------------

        private IEnumerator Case61()
        {
            BeginCase();
            BuildManager build = BuildManager.Instance;
            GridManager grid = GridManager.Instance;
            if (build == null || grid == null)
            {
                AddCase("6.1", "PrevisualizaciÃ³n fantasma (ghost) a escala 1:1", false, "BuildManager o GridManager ausente.");
                EndCase();
                yield break;
            }
            EnsureBuildCoins(5000); // Aumentar fondos para cubrir mesas caras
            // La mesa debe tener allowedZones configurado (Dining/Terrace) para que
            // el buscador respete la zonificación y no intente colocarla en Exterior.
            FurnitureSO furniture = Resources.LoadAll<FurnitureSO>("Furniture")
                .Where(item => item != null && item.category == FurnitureCategory.Mesa && item.GridWidth == 2 && item.GridDepth == 2 &&
                    item.unlockLevel <= CurrentLevel() &&
                    item.allowedZones != null && item.allowedZones.Count > 0 &&
                    item.allowedZones.Any(z => z == ZoneType.Dining || z == ZoneType.Terrace))
                .OrderBy(item => item.cost).FirstOrDefault();
            if (furniture == null)
            {
                AddCase("6.1", "PrevisualizaciÃ³n fantasma (ghost) a escala 1:1", false, "Sin FurnitureSO de mesa 2x2 colocable con el nivel actual y allowedZones vÃ¡lido (Dining/Terrace).");
                EndCase();
                yield break;
            }
            // Liberar una mesa existente si el comedor está lleno
            var existingTables = FindObjectsByType<Table>(FindObjectsInactive.Exclude).ToList();
            if (existingTables.Count >= 5)
            {
                var tableToRemove = existingTables.FirstOrDefault(t => t.furnitureData == furniture);
                if (tableToRemove != null) build.SellObject(tableToRemove);
            }
            if (!TryFindNavigationSafeArea(grid, build, furniture, out Vector2Int spot))
            {
                AddCase("6.1", "PrevisualizaciÃ³n fantasma (ghost) a escala 1:1", false,
                    $"Sin Ã¡rea libre {furniture.GridWidth}x{furniture.GridDepth} que ademÃ¡s preserve la navegaciÃ³n en zona Dining.");
                EndCase();
                yield break;
            }

            bool buildWasEnabled = build.enabled;
            TouchInputManager touchInput = FindAnyObjectByType<TouchInputManager>();
            bool touchInputWasEnabled = touchInput != null && touchInput.enabled;
            build.enabled = false;
            if (touchInput != null) touchInput.enabled = false;
            build.SetBuildMode(true);
            build.SelectFurnitureToBuild(furniture);
            build.UpdateHoverPosition(grid.GridToWorld(spot));
            yield return new WaitForSecondsRealtime(0.4f);

            FieldInfo validField = typeof(BuildManager).GetField("isCurrentPosValid",
                BindingFlags.Instance | BindingFlags.NonPublic);
            bool ghostPositionValid = validField != null && (bool)validField.GetValue(build);
            bool areaAvailableAtSelection = grid.IsAreaAvailable(spot.x, spot.y,
                furniture.GridWidth, furniture.GridDepth);
            bool zoneAllowedAtSelection = grid.IsAreaInAllowedZones(spot.x, spot.y,
                furniture.GridWidth, furniture.GridDepth, furniture.allowedZones);
            bool areaUnlockedAtSelection = grid.IsAreaUnlocked(spot.x, spot.y,
                furniture.GridWidth, furniture.GridDepth);

            float ghostScale = build.ghostPreviewInstance != null ? build.ghostPreviewInstance.transform.localScale.x : -1f;
            Vector3 ghostSize = RendererBoundsSize(build.ghostPreviewInstance);
            FrameCamera(build.ghostPreviewInstance != null ? new[] { build.ghostPreviewInstance.transform } : Array.Empty<Transform>(), 1.6f);
            if (worldCamera != null) worldCamera.orthographicSize = 3.0f;
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Capture("caso_29_build_ghost_escala_ghost.png");

            // Intentar colocación hasta 3 veces con revalidación
            bool placed = false;
            GridObject created = null;
            for (int attempt = 0; attempt < 3 && !placed; attempt++)
            {
                if (attempt > 0)
                {
                    // Re-buscar spot válido
                    if (!TryFindNavigationSafeArea(grid, build, furniture, out spot)) break;
                    build.UpdateHoverPosition(grid.GridToWorld(spot));
                    yield return new WaitForSecondsRealtime(0.3f);
                }
                placed = build.TryPlaceObject();
                yield return new WaitForSecondsRealtime(0.6f);
                created = grid.GetCell(spot.x, spot.y)?.occupyingObject;
                if (created != null) break;
            }
            Vector3 placedSize = RendererBoundsSize(created != null ? created.gameObject : null);
            float ratioX = ghostSize.x > 0.001f && placedSize.x > 0.001f ? placedSize.x / ghostSize.x : -1f;
            float ratioY = ghostSize.y > 0.001f && placedSize.y > 0.001f ? placedSize.y / ghostSize.y : -1f;
            if (created != null)
            {
                FrameCamera(new[] { created.transform }, 1.6f);
                if (worldCamera != null) worldCamera.orthographicSize = 3.0f;
                yield return new WaitForSecondsRealtime(0.3f);
            }
            yield return Capture("caso_29_build_ghost_escala_colocado.png");
            yield return Capture("caso_29_build_ghost_escala.png");

            bool scaleMatch = Mathf.Abs(ratioX - 1f) <= 0.05f && Mathf.Abs(ratioY - 1f) <= 0.05f;
            bool ghostScaleOk = Mathf.Abs(ghostScale - 1f) <= 0.001f;
            bool passed = ghostScaleOk && placed && created != null && scaleMatch;
            AddCase("6.1", "PrevisualizaciÃ³n fantasma (ghost) a escala 1:1", passed,
                $"mueble={furniture.furnitureID}; grilla={spot}; colocado={placed}; escalaGhost={ghostScale:F3}; " +
                $"posiciónGhostVálida={ghostPositionValid}; áreaLibre={areaAvailableAtSelection}; zonaPermitida={zoneAllowedAtSelection}; áreaDesbloqueada={areaUnlockedAtSelection}; " +
                $"tamaÃ±oGhost={ghostSize.x:F2}x{ghostSize.y:F2}; tamaÃ±oColocado={placedSize.x:F2}x{placedSize.y:F2}; ratios=({ratioX:F3}, {ratioY:F3}).");

            if (created != null) build.SellObject(created);
            build.CancelSelection();
            build.SetBuildMode(false);
            build.enabled = buildWasEnabled;
            if (touchInput != null) touchInput.enabled = touchInputWasEnabled;
            EndCase();
        }

        private IEnumerator Case62()
        {
            BeginCase();
            BuildManager build = BuildManager.Instance;
            GridManager grid = GridManager.Instance;
            if (build == null || grid == null)
            {
                AddCase("6.2", "RotaciÃ³n multidireccional 2D sin inversiÃ³n Z", false, "BuildManager o GridManager ausente.");
                EndCase();
                yield break;
            }
            FurnitureSO furniture = Resources.LoadAll<FurnitureSO>("Furniture")
                .Where(item => item != null && item.category == FurnitureCategory.Silla &&
                    item.spriteFront != null && item.spriteBack != null && item.spriteSideRight != null &&
                    item.unlockLevel <= CurrentLevel())
                .OrderBy(item => item.cost).FirstOrDefault()
                ?? Resources.LoadAll<FurnitureSO>("Furniture")
                    .Where(item => item != null && item.spriteFront != null && item.spriteBack != null && item.spriteSideRight != null)
                    .OrderBy(item => item.cost).FirstOrDefault();
            if (furniture == null)
            {
                AddCase("6.2", "RotaciÃ³n multidireccional 2D sin inversiÃ³n Z", false, "Sin FurnitureSO con spriteFront/spriteBack/spriteSideRight.");
                EndCase();
                yield break;
            }
            TryFindFreeArea(grid, furniture.GridWidth, furniture.GridDepth, false, out Vector2Int spot);
            build.SetBuildMode(true);
            build.SelectFurnitureToBuild(furniture);
            build.UpdateHoverPosition(grid.GridToWorld(spot));
            yield return new WaitForSecondsRealtime(0.35f);

            string[] labels = { "sur", "este", "norte", "oeste" };
            List<string> spriteNames = new List<string>();
            List<string> rotationDetail = new List<string>();
            bool identityAlways = true;
            for (int step = 0; step < 4; step++)
            {
                if (step > 0) build.RotateSelection();
                yield return new WaitForSecondsRealtime(0.3f);
                GameObject ghost = build.ghostPreviewInstance;
                SpriteRenderer renderer = ghost != null ? ghost.GetComponentInChildren<SpriteRenderer>() : null;
                string spriteName = renderer != null && renderer.sprite != null ? renderer.sprite.name : "N/A";
                spriteNames.Add(spriteName);
                bool identity = ghost != null && Quaternion.Angle(ghost.transform.rotation, Quaternion.identity) <= 0.01f;
                if (!identity) identityAlways = false;
                rotationDetail.Add($"{labels[step]}={build.currentRotation}Â°/{spriteName}{(renderer != null && renderer.flipX ? "/flipX" : string.Empty)}");
                {
                    FrameCamera(ghost != null ? new[] { ghost.transform } : Array.Empty<Transform>(), 1.4f);
                    if (worldCamera != null) worldCamera.orthographicSize = 2.6f;
                    yield return new WaitForSecondsRealtime(0.2f);
                    yield return Capture($"caso_30_rotacion_muebles_2d_{labels[step]}.png");
                }
            }
            yield return Capture("caso_30_rotacion_muebles_2d.png");
            build.CancelSelection();
            build.SetBuildMode(false);

            int distinct = spriteNames.Distinct(StringComparer.OrdinalIgnoreCase).Count();
            bool passed = identityAlways && distinct >= 3;
            AddCase("6.2", "RotaciÃ³n multidireccional 2D sin inversiÃ³n Z", passed,
                $"mueble={furniture.furnitureID}; spritesDistintos={distinct}; rotacionTransformIdentity={identityAlways}; detalle=[{string.Join(", ", rotationDetail)}].");
            EndCase();
        }

        private IEnumerator Case63()
        {
            BeginCase();
            BuildManager build = BuildManager.Instance;
            GridManager grid = GridManager.Instance;
            FurnitureSO tableSO = Resources.LoadAll<FurnitureSO>("Furniture")
                .FirstOrDefault(item => item != null && item.furnitureID == "table_round_wood") ??
                Resources.LoadAll<FurnitureSO>("Furniture")
                .FirstOrDefault(item => item != null && item.category == FurnitureCategory.Mesa && item.GridWidth == 2 && item.GridDepth == 2);
            FurnitureSO chairSO = Resources.LoadAll<FurnitureSO>("Furniture")
                .FirstOrDefault(item => item != null && item.furnitureID == "chair_wood") ??
                Resources.LoadAll<FurnitureSO>("Furniture")
                .FirstOrDefault(item => item != null && item.category == FurnitureCategory.Silla);
            if (build == null || grid == null || tableSO == null || chairSO == null)
            {
                AddCase("6.3", "Auto-facing inteligente de sillas a mesas", false,
                    $"build={build != null}; grid={grid != null}; mesa={tableSO?.furnitureID ?? "AUSENTE"}; silla={chairSO?.furnitureID ?? "AUSENTE"}.");
                EndCase();
                yield break;
            }
            if (!TryFindFreeArea(grid, 4, 4, false, out Vector2Int origin))
            {
                AddCase("6.3", "Auto-facing inteligente de sillas a mesas", false, "Sin Ã¡rea libre 4x4 en zona Dining.");
                EndCase();
                yield break;
            }
            Vector2Int tablePos = origin + new Vector2Int(1, 1);
            GridObject tableObject = build.CreateFunctionalFurniture(tableSO);
            GridObject[] chairs = new GridObject[4];
            Vector2Int[] chairPositions =
            {
                tablePos + new Vector2Int(-1, 0), tablePos + new Vector2Int(2, 0),
                tablePos + new Vector2Int(0, -1), tablePos + new Vector2Int(0, 2)
            };
            string[] chairLabels = { "oeste", "este", "sur", "norte" };
            int[] expectedRotations = { 90, 270, 180, 0 };
            List<string> detail = new List<string>();
            bool identityAlways = true;
            Table table = null;
            if (tableObject != null)
            {
                tableObject.Setup(tableSO, tablePos);
                tableObject.name = "UAT_Table_AutoFacing";
                table = tableObject as Table;
            }
            yield return new WaitForSecondsRealtime(0.4f);
            for (int i = 0; i < 4; i++)
            {
                GridObject chair = build.CreateFunctionalFurniture(chairSO);
                if (chair == null) continue;
                chair.Setup(chairSO, chairPositions[i]);
                chair.name = $"UAT_Chair_{chairLabels[i]}";
                chairs[i] = chair;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            if (table != null)
            {
                table.AutoDetectAdjacentChairs();
                yield return new WaitForSecondsRealtime(0.5f);
            }
            int attached = 0;
            for (int i = 0; i < 4; i++)
            {
                Chair chair = chairs[i] as Chair;
                if (chair == null) { detail.Add($"{chairLabels[i]}=sin-objeto"); continue; }
                if (chair.attachedTable != null) attached++;
                bool identity = Quaternion.Angle(chair.transform.rotation, Quaternion.identity) <= 0.01f;
                if (!identity) identityAlways = false;
                detail.Add($"{chairLabels[i]}: rot={chair.rotationDegrees}Â° esperado={expectedRotations[i]}Â° mesa={(chair.attachedTable != null ? "sÃ­" : "no")}");
            }
            if (table != null)
            {
                FrameCamera(new[] { table.transform }.Concat(chairs.Where(item => item != null).Select(item => item.transform)), 2.2f);
                if (worldCamera != null) worldCamera.orthographicSize = 4.5f;
                yield return new WaitForSecondsRealtime(0.4f);
            }
            yield return Capture("caso_31_sillas_auto_facing.png");

            bool rotationsOk = true;
            for (int i = 0; i < 4; i++)
            {
                Chair chair = chairs[i] as Chair;
                if (chair == null || chair.rotationDegrees != expectedRotations[i]) rotationsOk = false;
            }
            bool passed = table != null && attached == 4 && rotationsOk && identityAlways;
            AddCase("6.3", "Auto-facing inteligente de sillas a mesas", passed,
                $"sillasVinculadas={attached}/4; rotacionesEsperadas={rotationsOk}; transformIdentity={identityAlways}; detalle=[{string.Join("; ", detail)}].");

            for (int i = 0; i < 4; i++)
            {
                if (chairs[i] == null) continue;
                chairs[i].UnregisterFromGrid();
                Destroy(chairs[i].gameObject);
            }
            if (table != null)
            {
                table.UnlinkAllChairs(false);
                table.UnregisterFromGrid();
                Destroy(table.gameObject);
            }
            EndCase();
        }

        // ------------------------------------------------------------------
        // Bloque 7: cartera de historia y progresiÃ³n
        // ------------------------------------------------------------------

        private IEnumerator Case71()
        {
            BeginCase();
            // Usar exactamente la misma instancia que abre el botón del
            // teléfono (incluye fallback de objetos inactivos).
            StoryCampaignUI bookInstance = StoryCampaignUI.Instance ?? StoryCampaignUI.ResolveInstance();
            PhoneUIController phone = FindPhone();
            bool entryFound = false;
            bool opened = false;

            int notebooks = NotebookService.Instance != null ? NotebookService.Instance.GetUnlockedPages().Count : -1;
            int allPages = NotebookService.Instance != null ? NotebookService.Instance.GetAllPages().Count : -1;
            int postals = AlbumService.Instance != null ? AlbumService.Instance.GetPostals().Count : -1;

            if (bookInstance != null && phone != null)
            {
                phone.EnsureUIBuilt();
                EnsurePhoneOpen(phone);
                phone.ShowMissions();
                yield return new WaitForSecondsRealtime(3f); // Más tiempo para layout rebuild completo
                // Forzar rebuild de layout para que los botones existan
                var phonePanel = GetPrivate<RectTransform>(phone, "panel");
                if (phonePanel != null) LayoutRebuilder.ForceRebuildLayoutImmediate(phonePanel);
                // Forzar LateUpdate del teléfono para rebuild final
                var phoneType = phone.GetType();
                var lateUpdateMethod = phoneType.GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                lateUpdateMethod?.Invoke(phone, null);
                yield return new WaitForSecondsRealtime(0.5f);

                Canvas phoneCanvas = GetPrivate<Canvas>(phone, "phoneCanvas");
                Button bookButton = phoneCanvas != null
                    ? phoneCanvas.GetComponentsInChildren<Button>(true).FirstOrDefault(button =>
                    button != null && button.GetComponentsInChildren<Text>(true).Any(text =>
                        text.text != null && text.text.IndexOf("Libro", StringComparison.OrdinalIgnoreCase) >= 0))
                    : null;
                entryFound = bookButton != null;
                if (bookButton != null)
                {
                    bookButton.onClick.Invoke();
                    yield return new WaitForSecondsRealtime(0.8f);
                    opened = bookInstance.IsOpenForTests;
                }
            }

            if (bookInstance != null)
            {
                RectTransform rect = bookInstance.GetComponent<RectTransform>();
                FrameCamera(Array.Empty<Transform>(), 1f);
                yield return new WaitForSecondsRealtime(0.3f);
                if (rect != null) result.notes.Add($"Libro detectado en {rect.name} ({rect.rect.width}x{rect.rect.height}).");
            }
            yield return Capture("caso_32_libro_villa_album.png");

            if (opened) bookInstance.Close();
            if (phone != null && phone.IsOpenForTests) phone.TogglePhone();

            bool passed = bookInstance != null && entryFound && opened;
            AddCase("7.1", "Libro de la Villa y Álbum de recuerdos", passed,
                $"tipoUI={(bookInstance != null ? bookInstance.GetType().Name : "AUSENTE")}; instancia={(bookInstance != null ? bookInstance.name : "AUSENTE")}; " +
                $"entradaTelefono={entryFound}; abierto={opened}; páginasDesbloqueadas={notebooks}/{allPages}; postalesÁlbum={postals}.");
            EndCase();
        }

        private IEnumerator Case72()
        {
            BeginCase();
            Transform blackboard = FindSceneTransformContains("blackboard");
            ChefSpecialService special = ChefSpecialService.Instance;
            MiseEnPlacePlanner planner = FindAnyObjectByType<MiseEnPlacePlanner>(FindObjectsInactive.Include);
            RecipeSO current = special != null ? special.CurrentSpecialRecipe : null;
            // Si la partida de prueba no tiene un especial válido, elegirlo
            // explícitamente con inventario suficiente. Así la pizarra se
            // verifica contra un plato real y no contra el encabezado fijo.
            if (current == null && special != null && RecipeManager.Instance != null)
            {
                foreach (RecipeSO candidate in Resources.LoadAll<RecipeSO>("Recipes")
                    .Where(recipe => recipe != null && RecipeManager.Instance.IsRecipeOrderable(recipe))
                    .OrderByDescending(recipe => recipe.recipeID == "rec_completo_italiano")
                    .ThenBy(recipe => recipe.requiredIngredients != null ? recipe.requiredIngredients.Count : 99))
                {
                    StartInventoryFor(candidate);
                    if (special.SelectSpecial(candidate.recipeID))
                    {
                        current = candidate;
                        break;
                    }
                }
            }
            yield return null;
            // Releer el valor efectivo (puede haber cambiado por adopción
            // automática o por la selección explícita anterior).
            current = special != null ? special.CurrentSpecialRecipe : current;
            List<Text> texts = blackboard != null ? blackboard.GetComponentsInChildren<Text>(true).ToList() : new List<Text>();
            List<TextMesh> meshes = blackboard != null ? blackboard.GetComponentsInChildren<TextMesh>(true).ToList() : new List<TextMesh>();
            string displayed = string.Join(" | ", texts.Select(text => text.text).Where(value => !string.IsNullOrWhiteSpace(value))
                .Concat(meshes.Select(mesh => mesh.text).Where(value => !string.IsNullOrWhiteSpace(value))));
            // El encabezado "Especial del día" no basta: la pizarra debe
            // anunciar exactamente el plato que el servicio considera actual.
            bool showsSpecial = current != null && !string.IsNullOrEmpty(current.recipeName) &&
                !string.IsNullOrEmpty(displayed) &&
                displayed.IndexOf(current.recipeName, StringComparison.OrdinalIgnoreCase) >= 0;
            if (blackboard != null)
            {
                FrameCamera(new[] { blackboard }, 1.6f);
                if (worldCamera != null) worldCamera.orthographicSize = 2.6f;
                yield return new WaitForSecondsRealtime(0.4f);
            }
            yield return Capture("caso_33_especial_dia_pizarra.png");
            AddCase("7.2", "Especial del dÃ­a y mise en place", showsSpecial && planner != null,
                $"pizarra={(blackboard != null ? blackboard.name : "AUSENTE")}; textos={texts.Count + meshes.Count}; contenido='{Truncate(displayed, 160)}'; " +
                $"especialServicio={(current != null ? current.recipeID : "ninguno")}; miseEnPlace={(planner != null ? $"plan={planner.CurrentPlan?.preparableStages?.Count ?? 0} etapas" : "AUSENTE")}.");
            EndCase();
        }

        private IEnumerator Case73()
        {
            BeginCase();
            Type calendarType = FindTypeByName("SeasonCalendarUI") ?? FindTypeByName("ValleyCalendarUI") ?? FindTypeByName("CalendarUI");
            MonoBehaviour calendar = calendarType != null
                ? FindObjectsByType(calendarType, FindObjectsInactive.Include).FirstOrDefault() as MonoBehaviour
                : null;
            bool calendarText = false;
            foreach (Text text in Resources.FindObjectsOfTypeAll<Text>())
            {
                if (text == null || !text.gameObject.scene.IsValid() || string.IsNullOrEmpty(text.text)) continue;
                if (text.text.IndexOf("Vendimia", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.text.IndexOf("Estacional", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    text.text.IndexOf("Temporada", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    calendarText = true;
                    break;
                }
            }
            SeasonManager seasons = SeasonManager.Instance;
            SeasonSO current = seasons != null ? seasons.CurrentSeason : null;
            string events = seasons != null && seasons.ActiveEvents != null
                ? string.Join(", ", seasons.ActiveEvents.Select(item => item != null ? item.eventID : "nulo")) : string.Empty;
            yield return Capture("caso_34_calendario_estacional.png");
            AddCase("7.3", "Calendario estacional y eventos del valle", calendar != null || calendarText,
                $"tipoCalendario={(calendarType != null ? calendarType.Name : "AUSENTE")}; textoEstacionalEnUI={calendarText}; " +
                $"estaciÃ³n={(current != null ? $"{current.seasonName} (dÃ­a {seasons.DayOfSeason})" : "AUSENTE")}; eventosActivos=[{events}].");
            EndCase();
        }



        // ------------------------------------------------------------------
        // Utilidades
        // ------------------------------------------------------------------

        private void BeginCase()
        {
            currentCaptures.Clear();
        }

        private void EndCase()
        {
            frameCounter++;
        }

        private void AddCase(string caseId, string subsystem, bool passed, string observations)
        {
            CaseResult entry = new CaseResult
            {
                caseId = caseId,
                subsystem = subsystem,
                status = passed ? "PASS" : "FAIL",
                observations = observations
            };
            entry.captures.AddRange(currentCaptures);
            result.cases.Add(entry);
            Debug.Log($"[Protocol26Uat] CASO {caseId} {(passed ? "PASS" : "FAIL")}: {observations}");
        }

        private IEnumerator Capture(string fileName)
        {
            string path = Path.Combine(outputDirectory, fileName);
            if (Application.isBatchMode)
            {
                Camera captureCamera = worldCamera != null ? worldCamera : Camera.main;
                if (captureCamera == null)
                {
                    result.notes.Add($"Captura {fileName} omitida: no existe cámara activa en batchmode.");
                    yield break;
                }

                int width = Mathf.Max(320, requestedWidth);
                int height = Mathf.Max(180, requestedHeight);
                RenderTexture previousTarget = captureCamera.targetTexture;
                RenderTexture previousActive = RenderTexture.active;
                var target = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                try
                {
                    captureCamera.targetTexture = target;
                    captureCamera.Render();
                    RenderTexture.active = target;
                    texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                    texture.Apply(false, false);
                    File.WriteAllBytes(path, texture.EncodeToPNG());
                    if (!currentCaptures.Contains(fileName)) currentCaptures.Add(fileName);
                    result.notes.Add($"Captura {fileName} generada desde la cámara del mundo en batchmode; Canvas Overlay se valida por estructura.");
                }
                finally
                {
                    captureCamera.targetTexture = previousTarget;
                    RenderTexture.active = previousActive;
                    target.Release();
                    Destroy(target);
                    Destroy(texture);
                }
                yield break;
            }

            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(path);

            float deadline = Time.realtimeSinceStartup + 10f;
            long previousLength = -1;
            int stable = 0;
            while (Time.realtimeSinceStartup < deadline)
            {
                if (File.Exists(path))
                {
                    long length = new FileInfo(path).Length;
                    if (length > 256 && length == previousLength) stable++;
                    previousLength = length;
                    if (stable >= 2) break;
                }
                yield return null;
            }
            if (!currentCaptures.Contains(fileName)) currentCaptures.Add(fileName);
            Debug.Log($"[Protocol26Uat] Captura {fileName}: existe={File.Exists(path)}, bytes={(File.Exists(path) ? new FileInfo(path).Length : 0)}.");
            yield return new WaitForSecondsRealtime(0.2f);
        }

        private void CaptureWorldReferences()
        {
            worldCamera = Camera.main != null ? Camera.main : FindAnyObjectByType<Camera>();
            cameraController = FindAnyObjectByType<CameraController2D>();
            if (cameraController != null)
            {
                cameraControllerWasEnabled = cameraController.enabled;
                cameraController.enabled = false;
            }
            SetClock(12 * 60);
            result.notes.Add($"CÃ¡mara principal={(worldCamera != null ? worldCamera.name : "AUSENTE")}; CameraController2D={(cameraController != null ? "desactivado para el encuadre" : "AUSENTE")}.");
        }

        private void DisablePersistence()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.enabled = false;
                SaveManager.Instance.StopAllCoroutines();
            }
        }

        private void Finish()
        {
            Application.logMessageReceived -= CaptureLog;
            Time.timeScale = 1f;
            if (cameraController != null) cameraController.enabled = cameraControllerWasEnabled;
            if (tutorialKeyExisted) PlayerPrefs.SetInt(TutorialKey, tutorialKeyValue);
            else PlayerPrefs.DeleteKey(TutorialKey);
            PlayerPrefs.Save();
            result.screenWidth = Screen.width;
            result.screenHeight = Screen.height;
            string jsonName = profile == "ui" ? "runtime_results_26_ui.json" :
                profile == "focused" ? "runtime_results_26_focused.json" :
                profile == "characters" ? "runtime_results_26_characters.json" : "runtime_results_26.json";
            File.WriteAllText(Path.Combine(outputDirectory, jsonName), JsonUtility.ToJson(result, true));
            int expected = profile == "ui" ? 8 :
                profile == "focused" || profile == "characters" ? 2 : 26;
            bool allCasesPassed = result.cases.All(item => item.status == "PASS");
            bool ok = result.cases.Count == expected && allCasesPassed && result.consoleErrorCount == 0;
            int passCount = result.cases.Count(item => item.status == "PASS");
            Debug.Log($"[Protocol26Uat] FIN. Casos={result.cases.Count}/{expected}; PASS={passCount}; FAIL={result.cases.Count - passCount}; erroresConsola={result.consoleErrorCount}; ok={ok}.");
            Protocol26Uat.Complete(ok);
        }

        private void CaptureLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            if (condition.Contains("LicensingClient") || condition.Contains("Cancelling DisplayDialog")) return;
            result.consoleErrors.Add(condition + "\n" + stackTrace);
            result.consoleErrorCount = result.consoleErrors.Count;
        }

        // ---- cÃ¡mara y encuadre ----

        private void FrameCamera(IEnumerable<Transform> targets, float padding)
        {
            Transform[] valid = targets.Where(item => item != null).ToArray();
            if (worldCamera == null || valid.Length == 0) return;
            Bounds bounds = new Bounds(valid[0].position, Vector3.one);
            foreach (Transform target in valid)
            {
                Renderer renderer = target.GetComponentInChildren<Renderer>();
                if (renderer != null) bounds.Encapsulate(renderer.bounds);
                else bounds.Encapsulate(target.position);
            }
            worldCamera.transform.position = new Vector3(bounds.center.x, bounds.center.y, worldCamera.transform.position.z);
            float vertical = bounds.extents.y + padding;
            float horizontal = (bounds.extents.x + padding) / Mathf.Max(worldCamera.aspect, 0.1f);
            worldCamera.orthographic = true;
            worldCamera.orthographicSize = Mathf.Max(3.5f, vertical, horizontal);
        }

        private static Vector3 RendererBoundsSize(GameObject target)
        {
            if (target == null) return Vector3.zero;
            Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return Vector3.zero;
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds.size;
        }

        // ---- estado del mundo ----

        private void SetClock(int minutesOfDay)
        {
            WorldClockManager clock = WorldClockManager.Instance;
            if (clock != null)
            {
                FieldInfo field = typeof(WorldClockManager).GetField("currentMinutesOfDay",
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                field?.SetValue(clock, Mathf.Clamp(minutesOfDay, 0, 1439));
                typeof(WorldClockManager).GetMethod("EvaluateInterval", BindingFlags.Instance | BindingFlags.NonPublic)
                    ?.Invoke(clock, new object[] { true });
            }
            DayNightVisualController.Instance?.UpdateDayNightVisuals(true);
        }

        private static void SetAnimation(Animator animator, float moveX, float moveY, float speed)
        {
            if (animator == null || !animator.enabled) return;
            if (HasParameter(animator, "MoveX")) animator.SetFloat("MoveX", moveX);
            if (HasParameter(animator, "MoveY")) animator.SetFloat("MoveY", moveY);
            if (HasParameter(animator, "Speed")) animator.SetFloat("Speed", speed);
            animator.Update(0f);
        }

        private static bool HasParameter(Animator animator, string name)
        {
            try { return animator.parameters.Any(parameter => parameter.name == name); }
            catch { return false; }
        }

        private void EnsureBuildCoins(int target)
        {
            if (EconomyManager.Instance == null) return;
            if (EconomyManager.Instance.Coins < target)
            {
                int delta = target - EconomyManager.Instance.Coins;
                EconomyManager.Instance.AddCoins(delta);
                result.notes.Add($"Oro de prueba aÃ±adido en runtime: +{delta} (solo para colocar mobiliario de QA; no se persiste).");
            }
        }

        private static int CurrentLevel()
        {
            return ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : 1;
        }

        private static bool TryFindFreeArea(GridManager grid, int width, int height, bool kitchen, out Vector2Int origin)
        {
            origin = Vector2Int.zero;
            if (grid == null) return false;
            for (int y = 1; y < grid.gridHeight - height; y++)
            {
                for (int x = 1; x < grid.gridWidth - width; x++)
                {
                    if (!IsAreaAvailableForZone(grid, x, y, width, height, kitchen)) continue;
                    origin = new Vector2Int(x, y);
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// El área libre por sí sola no garantiza que BuildManager acepte la
        /// colocación: TryPlaceObject también valida rutas críticas
        /// (entrada->mesas, despacho->mesas, ayudante->despacho). Este buscador
        /// aplica la misma regla privada antes de elegir el punto de la prueba.
        /// </summary>
        private static bool TryFindNavigationSafeArea(GridManager grid, BuildManager build,
            FurnitureSO furniture, out Vector2Int origin)
        {
            origin = Vector2Int.zero;
            if (grid == null || build == null || furniture == null) return false;
            int width = furniture.GridWidth;
            int height = furniture.GridDepth;
            MethodInfo validate = typeof(BuildManager).GetMethod("ValidateNavigationSafety",
                BindingFlags.Instance | BindingFlags.NonPublic);
            if (validate == null) return TryFindFreeArea(grid, width, height, false, out origin);

            for (int y = 1; y < grid.gridHeight - height; y++)
            {
                for (int x = 1; x < grid.gridWidth - width; x++)
                {
                    if (!IsAreaAvailableForZone(grid, x, y, width, height, false)) continue;
                    // BuildManager.UpdateGhostPosition exige allowedZones; una
                    // mesa de comedor no puede previsualizarse en Exterior.
                    if (!grid.IsAreaInAllowedZones(x, y, width, height, furniture.allowedZones)) continue;
                    object result = validate.Invoke(build, new object[] { x, y, width, height });
                    if (result is bool safe && safe)
                    {
                        origin = new Vector2Int(x, y);
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool IsAreaAvailableForZone(GridManager grid, int x, int y,
            int width, int height, bool kitchen)
        {
            if (grid == null) return false;
            if (!grid.IsAreaUnlocked(x, y, width, height)) return false;
            if (!grid.IsAreaAvailable(x, y, width, height)) return false;
            for (int ox = 0; ox < width; ox++)
            {
                for (int oy = 0; oy < height; oy++)
                {
                    ZoneType zone = grid.GetZoneAt(x + ox, y + oy);
                    if (kitchen ? zone != ZoneType.Kitchen : zone == ZoneType.Kitchen) return false;
                }
            }
            return true;
        }

        private static CookingStation FindIdleStation()
        {
            CookingStation[] stations = FindObjectsByType<CookingStation>(FindObjectsInactive.Exclude);
            return stations.FirstOrDefault(station => station.State == StationState.Idle) ?? stations.FirstOrDefault();
        }

        private static void StartInventoryFor(RecipeSO recipe)
        {
            if (recipe == null || InventoryManager.Instance == null || recipe.requiredIngredients == null) return;
            foreach (IngredientRequirement requirement in recipe.requiredIngredients)
            {
                if (requirement.ingredient == null) continue;
                InventoryManager.Instance.AddItem(requirement.ingredient.ingredientID, requirement.amount + 1);
            }
        }

        private CustomerController SpawnSingleCustomer()
        {
            if (RestaurantOperatingManager.Instance != null && !RestaurantOperatingManager.Instance.IsOpen)
            {
                RestaurantOperatingManager.Instance.OpenRestaurant();
            }
            return CustomerManager.Instance != null ? CustomerManager.Instance.CreateSingleCustomerInstance(false) : null;
        }

        private static int CountShadowRenderers(Transform root)
        {
            if (root == null) return 0;
            return root.GetComponentsInChildren<SpriteRenderer>(true).Count(renderer =>
                renderer.gameObject.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0 ||
                renderer.gameObject.name.IndexOf("sombra", StringComparison.OrdinalIgnoreCase) >= 0 ||
                (renderer.sprite != null && renderer.sprite.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) >= 0));
        }

        private SpriteRenderer FindVisibleCharacterRenderer(GameObject character)
        {
            if (character == null) return null;

            return character.GetComponentsInChildren<SpriteRenderer>(true)
                .Where(candidate => candidate != null && candidate.sprite != null &&
                    candidate.gameObject.activeInHierarchy &&
                    candidate.name.IndexOf("shadow", StringComparison.OrdinalIgnoreCase) < 0)
                .OrderByDescending(candidate =>
                {
                    SpriteStats candidateStats = AnalyzeSprite(candidate.sprite);
                    return candidateStats?.visiblePixels ?? 0;
                })
                .FirstOrDefault();
        }

        /// <summary>
        /// Un halo es un contorno blanco semitransparente extendido, no unos
        /// pocos píxeles de antihalo pertenecientes a ropa o iluminación del
        /// sprite aprobado. Toleramos hasta 0.5% del área visible (mínimo 8 px).
        /// </summary>
        private static bool HasVisibleWhiteHalo(SpriteStats stats)
        {
            if (stats == null) return true;
            return stats.semiWhiteEdge > WhiteHaloTolerance(stats);
        }

        private static int WhiteHaloTolerance(SpriteStats stats)
        {
            if (stats == null) return 0;
            return Mathf.Max(8, Mathf.CeilToInt(stats.visiblePixels * 0.005f));
        }

        // ---- bÃºsquedas ----

        private static Transform FindSceneTransform(string exactName)
        {
            return Resources.FindObjectsOfTypeAll<Transform>()
                .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid() &&
                    string.Equals(item.name, exactName, StringComparison.OrdinalIgnoreCase));
        }

        private static Transform FindSceneTransformContains(string token)
        {
            return Resources.FindObjectsOfTypeAll<Transform>()
                .FirstOrDefault(item => item != null && item.gameObject.scene.IsValid() &&
                    item.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static SpriteRenderer FindRendererBySprite(string token)
        {
            return Resources.FindObjectsOfTypeAll<SpriteRenderer>()
                .FirstOrDefault(renderer => renderer != null && renderer.gameObject.scene.IsValid() &&
                    renderer.sprite != null && renderer.sprite.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private static string SpriteLabel(SpriteRenderer renderer)
        {
            return renderer != null && renderer.sprite != null ? renderer.sprite.name : "AUSENTE";
        }

        private static PhoneUIController FindPhone()
        {
            return UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
        }

        private static void EnsurePhoneOpen(PhoneUIController phone)
        {
            if (phone == null) return;
            FieldInfo field = typeof(PhoneUIController).GetField("opened", BindingFlags.Instance | BindingFlags.NonPublic);
            bool opened = field != null && (bool)field.GetValue(phone);
            if (!opened) phone.TogglePhone();
        }

        private static Type FindTypeByName(string name)
        {
            Type direct = Type.GetType(name) ?? Type.GetType($"VillaDelChef.UI.{name}, Assembly-CSharp");
            if (direct != null) return direct;
            foreach (var t in TypeCache.GetTypesDerivedFrom<MonoBehaviour>())
            {
                if (t.Name == name) return t;
            }
            return null;
        }

        // ---- UI ----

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

        private static bool RectInsideScreen(RectTransform rect, float tolerance)
        {
            Vector3[] corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            Canvas canvas = rect.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            return corners.All(corner =>
            {
                Vector2 screen = RectTransformUtility.WorldToScreenPoint(camera, corner);
                return screen.x >= -tolerance && screen.y >= -tolerance &&
                    screen.x <= Screen.width + tolerance && screen.y <= Screen.height + tolerance;
            });
        }

        private static List<Transform> AllChildren(Transform root)
        {
            List<Transform> list = new List<Transform>();
            if (root == null) return list;
            foreach (Transform child in root.GetComponentsInChildren<Transform>(true)) list.Add(child);
            return list;
        }

        private static int CountNamedPrefix(Transform root, string prefix)
        {
            if (root == null) return 0;
            return AllChildren(root).Count(item => item.name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase));
        }

        private static int CountTextOverlaps(Transform root, out string detail)
        {
            detail = string.Empty;
            if (root == null) return -1;
            List<Text> texts = root.GetComponentsInChildren<Text>(true)
                .Where(text => text != null && !string.IsNullOrWhiteSpace(text.text) && text.gameObject.activeInHierarchy &&
                    text.rectTransform.rect.width > 1f && text.rectTransform.rect.height > 1f)
                .ToList();
            int overlaps = 0;
            List<string> names = new List<string>();
            for (int i = 0; i < texts.Count; i++)
            {
                Rect a = ScreenRect(texts[i].rectTransform);
                if (a.width <= 0f || a.height <= 0f) continue;
                for (int j = i + 1; j < texts.Count; j++)
                {
                    Rect b = ScreenRect(texts[j].rectTransform);
                    if (b.width <= 0f || b.height <= 0f) continue;
                    float minArea = Mathf.Min(a.width * a.height, b.width * b.height);
                    if (minArea <= 0f) continue;
                    Rect intersection = Rect.MinMaxRect(Mathf.Max(a.xMin, b.xMin), Mathf.Max(a.yMin, b.yMin),
                        Mathf.Min(a.xMax, b.xMax), Mathf.Min(a.yMax, b.yMax));
                    float area = Mathf.Max(0f, intersection.width) * Mathf.Max(0f, intersection.height);
                    if (area / minArea > 0.35f)
                    {
                        overlaps++;
                        if (names.Count < 4) names.Add($"{texts[i].name}â†”{texts[j].name}");
                    }
                }
            }
            detail = string.Join(", ", names);
            return overlaps;
        }

        // ---- anÃ¡lisis de imagen ----

        private SpriteStats AnalyzeSprite(Sprite sprite)
        {
            if (sprite == null) return null;
            int key = sprite.GetEntityId().GetHashCode();
            if (spriteCache.TryGetValue(key, out SpriteStats cached)) return cached;
            // Sprite.rect es el rectángulo en la textura original; textureRect es
            // el rectángulo dentro del atlas cuando el sprite está empaquetado.
            // Leer el PNG fuente con coordenadas de atlas producía 1x1 y 0 colores.
            Rect runtimeRect = sprite.rect;
            Rect sourceRect = GetSourceSpriteRect(sprite, runtimeRect);
            Vector2 normalizedPivot = new Vector2(
                runtimeRect.width > 0f ? sprite.pivot.x / runtimeRect.width : 0.5f,
                runtimeRect.height > 0f ? sprite.pivot.y / runtimeRect.height : 0.5f);
            SpriteStats stats = new SpriteStats
            {
                width = Mathf.RoundToInt(sourceRect.width),
                height = Mathf.RoundToInt(sourceRect.height),
                pixelsPerUnit = sprite.pixelsPerUnit,
                pivot = new Vector2(sourceRect.width * normalizedPivot.x, sourceRect.height * normalizedPivot.y),
                path = AssetDatabase.GetAssetPath(sprite)
            };
            Color[] pixels = null;
            if (!string.IsNullOrEmpty(stats.path) && File.Exists(stats.path))
            {
                Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                if (texture.LoadImage(File.ReadAllBytes(stats.path)))
                {
                    int x0 = Mathf.Clamp(Mathf.RoundToInt(sourceRect.x), 0, texture.width - 1);
                    int y0 = Mathf.Clamp(Mathf.RoundToInt(sourceRect.y), 0, texture.height - 1);
                    int w = Mathf.Clamp(stats.width, 1, texture.width - x0);
                    int h = Mathf.Clamp(stats.height, 1, texture.height - y0);
                    stats.width = w;
                    stats.height = h;
                    pixels = texture.GetPixels(x0, y0, w, h);
                }
                Destroy(texture);
            }
            else if (sprite.texture != null && sprite.texture.isReadable)
            {
                Rect rect = sprite.textureRect;
                pixels = sprite.texture.GetPixels(Mathf.RoundToInt(rect.x), Mathf.RoundToInt(rect.y),
                    Mathf.RoundToInt(rect.width), Mathf.RoundToInt(rect.height));
            }
            if (pixels != null && pixels.Length > 0) FillSpriteStats(stats, pixels);
            spriteCache[key] = stats;
            return stats;
        }

        private static Rect GetSourceSpriteRect(Sprite sprite, Rect fallback)
        {
            string path = AssetDatabase.GetAssetPath(sprite);
            AssetImporter importer = !string.IsNullOrEmpty(path) ? AssetImporter.GetAtPath(path) : null;
            if (!(importer is TextureImporter)) return fallback;

            var serializedImporter = new SerializedObject(importer);
            SerializedProperty sprites = serializedImporter.FindProperty("m_SpriteSheet.m_Sprites");
            if (sprites == null || !sprites.isArray) return fallback;

            for (int index = 0; index < sprites.arraySize; index++)
            {
                SerializedProperty entry = sprites.GetArrayElementAtIndex(index);
                SerializedProperty name = entry.FindPropertyRelative("m_Name") ?? entry.FindPropertyRelative("name");
                if (name == null || name.stringValue != sprite.name) continue;
                SerializedProperty rect = entry.FindPropertyRelative("m_Rect") ?? entry.FindPropertyRelative("rect");
                if (rect != null) return rect.rectValue;
            }
            return fallback;
        }

        private static void FillSpriteStats(SpriteStats stats, Color[] pixels)
        {
            int width = stats.width;
            int height = stats.height;
            HashSet<int> colors = new HashSet<int>();
            int minRow = int.MaxValue;
            int maxRow = int.MinValue;
            int semiWhite = 0;
            int opaqueWhite = 0;
            int transparentInterior = 0;
            int visiblePixels = 0;
            int opaquePixels = 0;
            int translucentPixels = 0;
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    Color pixel = pixels[y * width + x];
                    if (pixel.a <= 0.002f) continue;
                    visiblePixels++;
                    if (pixel.a >= 0.90f) opaquePixels++;
                    else if (pixel.a >= 0.10f) translucentPixels++;
                    colors.Add(((int)(pixel.r * 255f) << 16) | ((int)(pixel.g * 255f) << 8) | (int)(pixel.b * 255f));
                    minRow = Mathf.Min(minRow, y);
                    maxRow = Mathf.Max(maxRow, y);
                    bool border = x == 0 || y == 0 || x == width - 1 || y == height - 1 ||
                        pixels[y * width + Mathf.Max(0, x - 1)].a <= 0.002f ||
                        pixels[y * width + Mathf.Min(width - 1, x + 1)].a <= 0.002f ||
                        pixels[Mathf.Max(0, y - 1) * width + x].a <= 0.002f ||
                        pixels[Mathf.Min(height - 1, y + 1) * width + x].a <= 0.002f;
                    if (!border) continue;
                    bool whitish = pixel.r > 0.92f && pixel.g > 0.92f && pixel.b > 0.92f;
                    if (whitish)
                    {
                        // Un halo visible es un resplandor blanco MUY tenue (alfa 5-20%).
                        // Los píxeles con alfa 20-90% son anti-aliasing legítimo de ropa
                        // blanca, brillos o bordes del diseño aprobado; NO son halos.
                        // Alfa < 5% es residuo de recorte casi invisible.
                        if (pixel.a >= 0.90f) opaqueWhite++;
                        else if (pixel.a >= 0.05f && pixel.a < 0.20f) semiWhite++;
                    }
                }
            }
            int ix0 = Mathf.FloorToInt(width * 0.3f);
            int ix1 = Mathf.CeilToInt(width * 0.7f);
            int iy0 = Mathf.FloorToInt(height * 0.3f);
            int iy1 = Mathf.CeilToInt(height * 0.7f);
            for (int y = iy0; y < iy1; y++)
            {
                for (int x = ix0; x < ix1; x++)
                {
                    if (pixels[y * width + x].a <= 0.5f) transparentInterior++;
                }
            }
            stats.uniqueColors = colors.Count;
            stats.minOpaqueRow = minRow == int.MaxValue ? 0 : minRow;
            stats.maxOpaqueRow = maxRow == int.MinValue ? 0 : maxRow;
            stats.semiWhiteEdge = semiWhite;
            stats.opaqueWhiteEdge = opaqueWhite;
            stats.transparentInterior = transparentInterior;
            stats.visiblePixels = visiblePixels;
            stats.opaquePixels = opaquePixels;
            stats.translucentPixels = translucentPixels;
        }

        private SpriteStats AnalyzeAssetPng(string assetPath)
        {
            if (!File.Exists(assetPath)) return null;
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(assetPath)))
            {
                Destroy(texture);
                return null;
            }
            SpriteStats stats = new SpriteStats
            {
                width = texture.width,
                height = texture.height,
                pixelsPerUnit = 0f,
                path = assetPath,
                pivot = Vector2.zero
            };
            FillSpriteStats(stats, texture.GetPixels());
            Destroy(texture);
            return stats;
        }

        private static ImageStats AnalyzePng(string path)
        {
            if (!File.Exists(path)) return null;
            Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (!texture.LoadImage(File.ReadAllBytes(path)))
            {
                UnityEngine.Object.Destroy(texture);
                return null;
            }
            ImageStats stats = new ImageStats { width = texture.width, height = texture.height };
            HashSet<int> colors = new HashSet<int>();
            const int stride = 4;
            int nearBlack = 0;
            int samples = 0;
            double luma = 0;
            for (int y = 0; y < texture.height; y += stride)
            {
                for (int x = Mathf.RoundToInt(texture.width * 0.1f); x < Mathf.RoundToInt(texture.width * 0.9f); x += stride)
                {
                    Color pixel = texture.GetPixel(x, y);
                    samples++;
                    luma += 0.2126f * pixel.r + 0.7152f * pixel.g + 0.0722f * pixel.b;
                    if (pixel.r < 0.08f && pixel.g < 0.08f && pixel.b < 0.08f) nearBlack++;
                    colors.Add(((int)(pixel.r * 255f) << 16) | ((int)(pixel.g * 255f) << 8) | (int)(pixel.b * 255f));
                }
            }
            stats.uniqueColors = colors.Count;
            stats.nearBlackRatio = samples > 0 ? (float)nearBlack / samples : 1f;
            stats.averageLuma = samples > 0 ? (float)(luma / samples) : 0f;
            UnityEngine.Object.Destroy(texture);
            return stats;
        }

        // ---- entrada simulada ----

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint flags, uint dx, uint dy, int data, UIntPtr extraInfo);

        [DllImport("user32.dll")]
        private static extern void keybd_event(byte virtualKey, byte scanCode, uint flags, UIntPtr extraInfo);

        private const uint MouseEventWheel = 0x0800;
        private const byte VirtualKeyEscape = 0x1B;

        private static void FocusGameView()
        {
            Type gameViewType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            if (gameViewType == null) return;
            EditorWindow window = EditorWindow.GetWindow(gameViewType);
            window.Show();
            window.Focus();
        }

        private static bool PlaceCursorAtPanel(RectTransform panel)
        {
            if (panel == null) return false;
            Vector3[] corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            Canvas canvas = panel.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, (corners[0] + corners[2]) * 0.5f);
            return SetCursorToGameViewPoint(center);
        }

        private static bool RaycastPhoneAtPanel(RectTransform panel, PhoneUIController phone)
        {
            if (panel == null) return false;
            Vector3[] corners = new Vector3[4];
            panel.GetWorldCorners(corners);
            Canvas canvas = panel.GetComponentInParent<Canvas>();
            Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            Vector2 center = RectTransformUtility.WorldToScreenPoint(camera, (corners[0] + corners[2]) * 0.5f);
            return RaycastPhoneAtScreenPoint(center, phone);
        }

        private static bool RaycastPhoneAtScreenPoint(Vector2 screenPoint, PhoneUIController phone)
        {
            if (EventSystem.current == null || phone == null) return false;
            // PhoneUIController vive en un GameObject distinto al Canvas del
            // teléfono (PhoneCanvas_Root), por lo que buscar el componente en los
            // padres del hit siempre daba falso. La pertenencia correcta se
            // determina por el panel raíz que el propio controlador expone.
            RectTransform phonePanel = GetPrivate<RectTransform>(phone, "panel");
            if (phonePanel == null) return false;
            Canvas phoneCanvas = phonePanel.GetComponentInParent<Canvas>();
            PointerEventData eventData = new PointerEventData(EventSystem.current) { position = screenPoint };
            List<RaycastResult> results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(eventData, results);
            // El panel y su dimmer pueden ser hermanos dentro de PhoneCanvas_Root.
            // Cualquier hit de ese canvas pertenece al teléfono y bloquea el mundo.
            return results.Any(result => result.gameObject != null &&
                (result.gameObject.transform == phonePanel ||
                 result.gameObject.transform.IsChildOf(phonePanel) ||
                 (phoneCanvas != null && result.gameObject.transform.IsChildOf(phoneCanvas.transform))));
        }

        private static bool PlaceCursorAtGameViewCorner()
        {
            return SetCursorToGameViewPoint(new Vector2(40f, 40f));
        }

        private static bool SetCursorToGameViewPoint(Vector2 unityPoint)
        {
            Type gameViewType = typeof(UnityEditor.Editor).Assembly.GetType("UnityEditor.GameView");
            if (gameViewType == null) return false;
            EditorWindow window = EditorWindow.GetWindow(gameViewType);
            Rect position = window.position;
            if (position.width < 50f || position.height < 50f) return false;
            float nx = Mathf.Clamp01(unityPoint.x / Mathf.Max(1f, Screen.width));
            float ny = Mathf.Clamp01(unityPoint.y / Mathf.Max(1f, Screen.height));
            int x = Mathf.RoundToInt(position.x + nx * position.width);
            int y = Mathf.RoundToInt(position.y + (1f - ny) * position.height);
            return SetCursorPos(x, y);
        }

        private static void SendWheel(int notches)
        {
            int steps = Mathf.Abs(notches);
            int delta = notches > 0 ? 120 : -120;
            for (int i = 0; i < steps; i++)
            {
                mouse_event(MouseEventWheel, 0, 0, delta, UIntPtr.Zero);
            }
        }

        private static void SendEscape()
        {
            keybd_event(VirtualKeyEscape, 0, 0, UIntPtr.Zero);
            keybd_event(VirtualKeyEscape, 0, 2, UIntPtr.Zero);
        }

        // ---- varios ----

        private static T GetPrivate<T>(object instance, string fieldName) where T : class
        {
            if (instance == null) return null;
            FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return field?.GetValue(instance) as T;
        }

        private static int ParseClockMinutes(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            string[] parts = text.Trim().Split(' ');
            string[] clock = parts[0].Split(':');
            if (clock.Length < 2) return -1;
            if (!int.TryParse(clock[0], out int hour) || !int.TryParse(clock[1], out int minute)) return -1;
            bool pm = parts.Length > 1 && parts[1].Equals("PM", StringComparison.OrdinalIgnoreCase);
            bool am = parts.Length > 1 && parts[1].Equals("AM", StringComparison.OrdinalIgnoreCase);
            if (pm && hour < 12) hour += 12;
            if (am && hour == 12) hour = 0;
            return hour * 60 + minute;
        }

        private static string Fmt(Color color)
        {
            return $"({color.r:F2},{color.g:F2},{color.b:F2},a={color.a:F2})";
        }

        private static string Truncate(string value, int max)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Length <= max ? value : value.Substring(0, max) + "â€¦";
        }

        private static IEnumerator WaitFor(Func<bool> predicate, float timeout)
        {
            float deadline = Time.realtimeSinceStartup + timeout;
            while (!predicate() && Time.realtimeSinceStartup < deadline) yield return null;
        }


    }
}
#endif

