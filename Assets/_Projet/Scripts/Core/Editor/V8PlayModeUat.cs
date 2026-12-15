// Villa del Chef V8 — UAT PlayMode de la burbuja y la cola.
// El proyecto carga 00_Boot/01_MainMenu desde RuntimeInitializeOnLoad, por lo
// que un [UnityTest] del Test Runner queda esperando la escena de test. Este
// driver sigue el patrón de los UAT PlayMode existentes: escena vacía, driver
// persistente, resultados JSON y salida con código 0/2.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTools
{
    [InitializeOnLoad]
    public static class V8PlayModeUat
    {
        private const string ActiveKey = "VDC.V8PlayModeUat.Active";
        private const string DoneKey = "VDC.V8PlayModeUat.Done";
        private const string ExitCodeKey = "VDC.V8PlayModeUat.ExitCode";
        private const string ResultPathKey = "VDC.V8PlayModeUat.ResultPath";
        private const string IsolatedSavePathKey = "VDC.V8PlayModeUat.IsolatedSavePath";

        static V8PlayModeUat()
        {
            bool requested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(V8PlayModeUat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (!requested && SessionState.GetBool(ActiveKey, false))
            {
                SessionState.SetBool(ActiveKey, false);
                SessionState.SetBool(DoneKey, false);
                SessionState.EraseString(ResultPathKey);
                SessionState.EraseString(IsolatedSavePathKey);
                SaveManager.ClearSaveFilePathForTests();
                Debug.LogWarning("[V8PlayModeUat] Se limpió una sesión abandonada.");
            }
            EditorApplication.update += ResumeRun;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("Tools/Villa del Chef/QA/Run V8 PlayMode UAT")]
        public static void RunFromBatch()
        {
            EditorApplication.isPaused = false;
            if (EditorApplication.isPlaying) Time.timeScale = 1f;

            string resultPath = GetCommandLineArg("-v8Results");
            if (string.IsNullOrWhiteSpace(resultPath))
            {
                resultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "V8Uat",
                    $"v8_playmode_{DateTime.Now:yyyyMMdd_HHmmss_fff}.json"));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(resultPath));

            string isolatedSavePath = Path.Combine(
                Directory.GetParent(Application.dataPath).FullName,
                "Library", "V8Uat", $"v8_uat_isolated_save_{DateTime.Now:yyyyMMdd_HHmmss_fff}.json");
            Directory.CreateDirectory(Path.GetDirectoryName(isolatedSavePath));
            SessionState.SetString(IsolatedSavePathKey, isolatedSavePath);
            SaveManager.SetSaveFilePathForTests(isolatedSavePath);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(DoneKey, false);
            SessionState.SetInt(ExitCodeKey, 1);
            SessionState.SetString(ResultPathKey, resultPath);

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            AssetDatabase.DisallowAutoRefresh();
            EditorApplication.LockReloadAssemblies();
            Debug.Log("[V8PlayModeUat] Preparado; entrando en Play Mode.");
            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ActiveKey, false))
                EnsureDriver();
        }

        private static void EnsureDriver()
        {
            if (UnityEngine.Object.FindAnyObjectByType<V8PlayModeUatDriver>() != null) return;
            var go = new GameObject("V8PlayModeUat");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<V8PlayModeUatDriver>();
        }

        internal static void RestoreIsolatedSaveOverride()
        {
            string path = SessionState.GetString(IsolatedSavePathKey, string.Empty);
            if (!string.IsNullOrEmpty(path))
                SaveManager.SetSaveFilePathForTests(path);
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
            SessionState.EraseString(ResultPathKey);
            SessionState.EraseString(IsolatedSavePathKey);
            SaveManager.ClearSaveFilePathForTests();
            EditorApplication.UnlockReloadAssemblies();
            AssetDatabase.AllowAutoRefresh();
            EditorApplication.delayCall += () => EditorApplication.Exit(exitCode);
        }

        internal static void Complete(bool passed)
        {
            SessionState.SetInt(ExitCodeKey, passed ? 0 : 2);
            SessionState.SetBool(DoneKey, true);
            EditorApplication.ExitPlaymode();
        }

        internal static string ResultPath =>
            SessionState.GetString(ResultPathKey, string.Empty);

        private static string GetCommandLineArg(string key)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int index = Array.IndexOf(args, key);
            return index >= 0 && index + 1 < args.Length ? args[index + 1] : string.Empty;
        }
    }

    public sealed class V8PlayModeUatDriver : MonoBehaviour
    {
        [Serializable]
        private sealed class CaseResult
        {
            public string name;
            public bool passed;
            public string message;
            public float duration;
        }

        [Serializable]
        private sealed class SuiteResult
        {
            public string suite = "V8ConversationPlayModeUat";
            public string timestamp;
            public int total;
            public int passed;
            public int failed;
            public List<CaseResult> cases = new List<CaseResult>();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ConfigureIsolatedSaveBeforeSceneLoad()
        {
            V8PlayModeUat.RestoreIsolatedSaveOverride();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapBatchRun()
        {
            bool requested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(V8PlayModeUat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (!requested) return;
            if (UnityEngine.Object.FindAnyObjectByType<V8PlayModeUatDriver>() != null) return;
            var go = new GameObject("V8PlayModeUat");
            UnityEngine.Object.DontDestroyOnLoad(go);
            go.AddComponent<V8PlayModeUatDriver>();
        }

        private void Start()
        {
            StartCoroutine(RunSuite());
        }

        private IEnumerator RunSuite()
        {
            var results = new List<CaseResult>();
            yield return RunCase("SoloBubbleShowsDarkTextAndAdvances",
                CaseSoloBubbleShowsDarkTextAndAdvances, results);
            yield return RunCase("CloseButtonCancelsWithoutLeavingBubble",
                CaseCloseButtonCancelsWithoutLeavingBubble, results);
            yield return RunCase("SameEventSessionCannotEmitTwice",
                CaseSameEventSessionCannotEmitTwice, results);
            yield return RunCase("BlockedGameplayRejectsRequest",
                CaseBlockedGameplayRejectsRequest, results);

            var suite = new SuiteResult
            {
                timestamp = DateTime.UtcNow.ToString("o"),
                total = results.Count,
                passed = results.Count(r => r.passed),
                failed = results.Count(r => !r.passed),
                cases = results
            };
            string path = V8PlayModeUat.ResultPath;
            if (string.IsNullOrWhiteSpace(path))
            {
                path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "V8Uat",
                    "v8_playmode_result.json"));
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, JsonUtility.ToJson(suite, true));
            Debug.Log($"[V8PlayModeUat] {suite.passed}/{suite.total} PASS; results={path}");

            V8PlayModeUat.Complete(suite.failed == 0);
        }

        private static IEnumerator RunCase(string name, Func<IEnumerator> body,
            List<CaseResult> results)
        {
            float started = Time.realtimeSinceStartup;
            var result = new CaseResult { name = name };
            IEnumerator routine = null;
            try
            {
                routine = body();
            }
            catch (Exception ex)
            {
                result.message = ex.Message;
                Debug.LogException(ex);
            }

            if (routine != null)
            {
                while (true)
                {
                    object current;
                    try
                    {
                        if (!routine.MoveNext()) break;
                        current = routine.Current;
                    }
                    catch (Exception ex)
                    {
                        result.message = ex.Message;
                        Debug.LogException(ex);
                        break;
                    }
                    yield return current;
                }
            }

            result.passed = string.IsNullOrEmpty(result.message);
            result.duration = Time.realtimeSinceStartup - started;
            results.Add(result);
            yield return null;
        }

        private static IEnumerator CaseSoloBubbleShowsDarkTextAndAdvances()
        {
            V8ConversationCoordinator coordinator = ResetCoordinator();
            Assert(coordinator != null, "El coordinador V8 debe instalarse en PlayMode.");
            var ctx = BuildSoloContext("uat_show");
            Assert(coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, null, 80, out _, null, isExplicitPlayerInteraction: true),
                "La línea real de Camilo debe resolverse.");

            yield return WaitFor(() => coordinator.BubbleUI != null && coordinator.BubbleUI.IsShowing,
                4f, "La burbuja V8 debe mostrarse.");
            Assert(coordinator.BubbleUI.SpeakerText.text == "Camilo", "Nombre de hablante inesperado.");
            Assert(!string.IsNullOrWhiteSpace(coordinator.BubbleUI.BodyText.text), "Texto vacío.");
            Assert(coordinator.BubbleUI.BodyText.color.r < 0.35f, "El texto debe ser oscuro.");
            Assert(coordinator.BubbleUI.BackgroundImage.color.r > 0.8f,
                "La superficie debe ser clara.");

            coordinator.BubbleUI.NextButton.onClick.Invoke();
            yield return WaitFor(() => !coordinator.IsBusy, 6f, "La conversación debe terminar.");
            Assert(!coordinator.BubbleUI.IsShowing, "La burbuja debe ocultarse al terminar.");
            coordinator.ClearTemporary();
        }

        private static IEnumerator CaseCloseButtonCancelsWithoutLeavingBubble()
        {
            V8ConversationCoordinator coordinator = ResetCoordinator();
            var ctx = BuildSoloContext("uat_cancel");
            Assert(coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, null, 80, out _, null, isExplicitPlayerInteraction: true),
                "La línea real de Camilo debe resolverse.");
            yield return WaitFor(() => coordinator.BubbleUI != null && coordinator.BubbleUI.IsShowing,
                4f, "La burbuja debe mostrarse antes de cancelar.");

            coordinator.BubbleUI.CloseButton.onClick.Invoke();
            yield return WaitFor(() => !coordinator.IsBusy, 6f, "Cerrar debe liberar la cola.");
            Assert(!coordinator.BubbleUI.IsShowing, "La burbuja debe ocultarse al cerrar.");
            coordinator.ClearTemporary();
        }

        private static IEnumerator CaseSameEventSessionCannotEmitTwice()
        {
            V8ConversationCoordinator coordinator = ResetCoordinator();
            var ctx = BuildSoloContext("uat_duplicate");
            Assert(coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, null, 80, out _),
                "La primera solicitud debe aceptarse.");
            Assert(!coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, null, 80, out _),
                "El mismo token no debe encolarse dos veces.");

            yield return WaitFor(() => !coordinator.IsBusy, 6f, "La conversación debe terminar.");
            Assert(!coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, null, 80, out _),
                "Un evento ya emitido no debe repetirse en la misma sesión.");
            coordinator.ClearTemporary();
        }

        private static IEnumerator CaseBlockedGameplayRejectsRequest()
        {
            V8ConversationCoordinator coordinator = ResetCoordinator();
            var ctx = BuildSoloContext("uat_blocked");
            Time.timeScale = 0f;
            try
            {
                Assert(!coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, null, 80, out _),
                    "Con el juego pausado no debe iniciar una burbuja.");
            }
            finally
            {
                Time.timeScale = 1f;
            }
            coordinator.ClearTemporary();
            yield return null;
        }

        private static V8ConversationCoordinator ResetCoordinator()
        {
            V8ConversationCoordinator coordinator = V8ConversationCoordinator.EnsureInstance();
            if (coordinator != null)
            {
                coordinator.ClearTemporary();
                // El boot del proyecto carga 01_MainMenu durante el arranque de
                // PlayMode. En producción el coordinador es por escena; este UAT
                // lo conserva para poder ejecutar los cuatro casos seguidos.
                UnityEngine.Object.DontDestroyOnLoad(coordinator.gameObject);
            }
            return coordinator;
        }

        private static V8DialogueContext BuildSoloContext(string sessionPrefix)
        {
            return new V8DialogueContext
            {
                Topic = "solo_arrival",
                EventKey = "arrival",
                Location = "restaurant",
                PartySize = 1,
                EventSessionId = sessionPrefix + "_" + Guid.NewGuid().ToString("N"),
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                SpeakersAreNearAndVisible = true,
                PlayerCharacterId = "seba",
                HelperCharacterId = ""
            };
        }

        private static IEnumerator WaitFor(Func<bool> condition, float timeoutSeconds,
            string failureMessage)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert(condition(), failureMessage);
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
#endif
