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
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Certificación PlayMode P0 aislada de la GPU. No captura pantallas ni llama a
    /// Camera.Render: verifica el flujo real de reclamo desde el teléfono, la
    /// persistencia en disco, el reinicio de la hidratación y la medianoche.
    /// </summary>
    [InitializeOnLoad]
    public static class P0PlayModeRuntimeUat
    {
        private const string ActiveKey = "VDC.P0PlayModeRuntimeUat.Active";
        private const string DoneKey = "VDC.P0PlayModeRuntimeUat.Done";
        private const string ExitCodeKey = "VDC.P0PlayModeRuntimeUat.ExitCode";
        private const string TempFolderName = "P0PlayModeUat";
        private const string TempFileName = "p0_runtime_save.json";

        private static string TempDirectory => Path.Combine(
            Directory.GetParent(Application.dataPath).FullName, "Library", TempFolderName);
        internal static string TempSavePath => Path.Combine(TempDirectory, TempFileName);

        static P0PlayModeRuntimeUat()
        {
            bool explicitlyRequested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(P0PlayModeRuntimeUat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (explicitlyRequested)
            {
                // Se ejecuta tras el domain reload, antes de que 00_Boot despierte
                // a SaveManager. Ningún archivo del jugador real se abre ni se escribe.
                Directory.CreateDirectory(TempDirectory);
                SaveManager.SetSaveFilePathForTests(TempSavePath);
            }
            EditorApplication.update += ResumeRun;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("Tools/Villa del Chef/QA/Run P0 PlayMode Runtime UAT")]
        public static void RunFromBatch()
        {
            Directory.CreateDirectory(TempDirectory);
            DeleteIfExists(TempSavePath);
            DeleteIfExists(TempSavePath + ".bak");
            DeleteIfExists(TempSavePath + ".tmp");
            SaveManager.SetSaveFilePathForTests(TempSavePath);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(DoneKey, false);
            SessionState.SetInt(ExitCodeKey, 1);

            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/00_Boot.unity", OpenSceneMode.Single);
            AssetDatabase.DisallowAutoRefresh();
            EditorApplication.LockReloadAssemblies();
            Debug.Log("[P0PlayModeRuntimeUat] Preparado; entrando en Play Mode aislado.");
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
            if (UnityEngine.Object.FindAnyObjectByType<P0PlayModeRuntimeUatDriver>() == null)
            {
                new GameObject("P0PlayModeRuntimeUat").AddComponent<P0PlayModeRuntimeUatDriver>();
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

        private static void DeleteIfExists(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[P0PlayModeRuntimeUat] No se pudo limpiar {path}: {ex.Message}");
            }
        }
    }

    public sealed class P0PlayModeRuntimeUatDriver : MonoBehaviour
    {
        [Serializable]
        private sealed class CaseResult
        {
            public string id;
            public string status;
            public string observations;
        }

        [Serializable]
        private sealed class SuiteResult
        {
            public string executedAt;
            public string unityVersion;
            public string mode = "PlayMode sin render GPU";
            public string savePath;
            public int consoleErrorCount;
            public List<string> consoleErrors = new List<string>();
            public List<CaseResult> cases = new List<CaseResult>();
        }

        private readonly SuiteResult result = new SuiteResult();
        private readonly List<CaseResult> cases = new List<CaseResult>();
        private string outputDirectory;
        private bool finished;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapBatchRun()
        {
            bool explicitlyRequested = System.Environment.GetCommandLineArgs()
                .Any(arg => arg.IndexOf(nameof(P0PlayModeRuntimeUat), StringComparison.OrdinalIgnoreCase) >= 0);
            if (explicitlyRequested && FindAnyObjectByType<P0PlayModeRuntimeUatDriver>() == null)
            {
                new GameObject("P0PlayModeRuntimeUat").AddComponent<P0PlayModeRuntimeUatDriver>();
            }
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            result.executedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss zzz");
            result.unityVersion = Application.unityVersion;
            result.savePath = P0PlayModeRuntimeUat.TempSavePath;
            outputDirectory = Path.Combine(Directory.GetParent(Application.dataPath).FullName,
                "Library", "P0PlayModeUat", "latest");
            Directory.CreateDirectory(outputDirectory);
            Application.logMessageReceived += HandleLog;
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void HandleLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
            string line = $"[{type}] {condition}";
            result.consoleErrors.Add(line);
            Debug.LogWarning("[P0PlayModeRuntimeUat][Console] " + line);
        }

        private IEnumerator Start()
        {
            yield return WaitFor(() =>
            {
                string scene = SceneManager.GetActiveScene().name;
                return scene == "01_MainMenu" || scene == "02_Restaurant";
            }, 40f);

            if (SceneManager.GetActiveScene().name != "02_Restaurant")
            {
                SceneManager.LoadScene("02_Restaurant");
                yield return WaitFor(() => SceneManager.GetActiveScene().name == "02_Restaurant", 30f);
            }

            yield return new WaitForSecondsRealtime(8f);
            yield return WaitFor(() =>
                SaveManager.Instance != null && QuestManager.Instance != null &&
                EconomyManager.Instance != null && WorldClockManager.Instance != null, 30f);

            if (SaveManager.Instance == null || QuestManager.Instance == null ||
                EconomyManager.Instance == null || WorldClockManager.Instance == null)
            {
                Add("P0_UAT_BOOTSTRAP", false,
                    "Faltan managers: " + DescribeMissingManagers());
                Finish();
                yield break;
            }

            yield return CasePhoneQuestClaimAndReload();
            yield return CaseMidnightRolloverAndReload();
            yield return CasePhoneAppNavigation();

            Finish();
        }

        private IEnumerator CasePhoneQuestClaimAndReload()
        {
            QuestManager quests = QuestManager.Instance;
            EconomyManager economy = EconomyManager.Instance;
            SaveManager saves = SaveManager.Instance;
            PhoneUIController phone = PhoneUIController.Instance ??
                                      UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);

            int baselineCoins = economy.Coins;
            int readyEvents = 0;
            Action<QuestSO> onReady = q =>
            {
                if (q != null && q.questID == "p0_uat_claim_quest") readyEvents++;
            };
            GameEvents.OnQuestReadyToClaim += onReady;

            QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.name = "P0_UAT_Claim_Quest";
            quest.questID = "p0_uat_claim_quest";
            quest.title = "P0 UAT: cobro único";
            quest.description = "Verifica que la recompensa se cobre una sola vez.";
            quest.questType = QuestType.ServeCustomers;
            quest.targetID = "";
            quest.requiredAmount = 2;
            quest.rewardCoins = 77;
            quest.rewardXP = 0;
            quest.rewardReputation = 0;

            quests.allQuests.Add(quest);
            var active = new ActiveQuest
            {
                questData = quest,
                currentProgress = 0,
                isCompleted = false,
                isAccepted = true
            };
            quests.activeQuests.Add(active);

            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 2);
            yield return null;

            bool readyWithoutReward = active.currentProgress >= 2 && !active.isCompleted &&
                                      economy.Coins == baselineCoins && readyEvents == 1;
            Add("P0_QUEST_READY_NO_PAYMENT", readyWithoutReward,
                $"progreso={active.currentProgress}; completada={active.isCompleted}; " +
                $"oro={economy.Coins}/{baselineCoins}; eventosLista={readyEvents}");

            bool phoneClaimed = false;
            string phoneObservation = "PhoneUIController no disponible";
            if (phone != null)
            {
                phone.EnsureUIBuilt();
                phone.OpenToView(PhoneUIController.View.Misiones);
                yield return null;
                phone.ShowMissions();
                yield return null;

                // El canvas del teléfono es un root independiente (PhoneCanvas_Root),
                // no un hijo de VillaPhone_Runtime. Hay que buscar en ese canvas.
                GameObject phoneCanvasRoot = GameObject.Find("PhoneCanvas_Root");
                Transform phoneSearchRoot = phoneCanvasRoot != null ? phoneCanvasRoot.transform : phone.transform;
                Button[] phoneButtons = phoneSearchRoot.GetComponentsInChildren<Button>(true);
                Button claimButton = phoneButtons.FirstOrDefault(button =>
                {
                    Text text = button.GetComponentInChildren<Text>(true);
                    return text != null && text.text.IndexOf("Reclamar", StringComparison.OrdinalIgnoreCase) >= 0;
                });

                string[] texts = phoneSearchRoot.GetComponentsInChildren<Text>(true)
                    .Select(text => text.text)
                    .Where(text => !string.IsNullOrEmpty(text))
                    .Take(40)
                    .ToArray();

                if (claimButton != null)
                {
                    claimButton.onClick.Invoke();
                    yield return null;
                    phoneClaimed = active.isCompleted && economy.Coins == baselineCoins + quest.rewardCoins;
                    phoneObservation = $"botonReclamar=True; completada={active.isCompleted}; " +
                                       $"oro={economy.Coins}; esperado={baselineCoins + quest.rewardCoins}; " +
                                       $"botones={phoneButtons.Length}; lista={quests.IsReadyToClaim(active)}";
                }
                else
                {
                    phoneObservation = $"No se encontró botón Reclamar; phone={phone.name}; " +
                                       $"botones={phoneButtons.Length}; activos={quests.activeQuests.Count}; " +
                                       $"lista={quests.IsReadyToClaim(active)}; textos=" +
                                       string.Join("¦", texts);
                }
            }

            Add("P0_PHONE_CLAIM_SINGLE_PAYMENT", phoneClaimed, phoneObservation);

            int coinsAfterPhone = economy.Coins;
            if (!active.isCompleted)
            {
                // Fallback explícito para que la prueba de idempotencia siga midiendo
                // un segundo cobro y no un primer cobro encubierto.
                quests.CompleteQuest(quest);
                yield return null;
            }
            int coinsAfterFirstClaim = economy.Coins;
            quests.CompleteQuest(quest);
            yield return null;
            Add("P0_CLAIM_IDEMPOTENT_IN_MEMORY",
                economy.Coins == coinsAfterFirstClaim,
                $"oro={economy.Coins}; antes={coinsAfterFirstClaim}; trasTelefono={coinsAfterPhone}; " +
                $"completada={active.isCompleted}");

            bool saved = saves.SaveGame();
            bool fileExists = File.Exists(P0PlayModeRuntimeUat.TempSavePath);
            bool persisted = false;
            string persistedObservation = "archivo no disponible";
            if (saved && fileExists)
            {
                string json = File.ReadAllText(P0PlayModeRuntimeUat.TempSavePath);
                SaveData reloaded = JsonUtility.FromJson<SaveData>(json);
                QuestSaveData savedQuest = reloaded != null && reloaded.quests != null
                    ? reloaded.quests.FirstOrDefault(q => q.questID == quest.questID)
                    : null;
                persisted = savedQuest != null && savedQuest.isCompleted;
                persistedObservation = $"guardado={savedQuest != null}; completada={savedQuest?.isCompleted}; " +
                                       $"oro={reloaded?.coins}; archivo={Path.GetFileName(P0PlayModeRuntimeUat.TempSavePath)}";
            }
            Add("P0_SAVE_QUEST_COMPLETED_IN_FILE", persisted, persistedObservation);

            // Simular cierre/reapertura: se recarga el archivo y se hidrata el diario.
            saves.LoadOrCreateData();
            InvokePrivate(quests, "LoadQuests");
            yield return null;

            ActiveQuest reloadedQuest = quests.activeQuests.FirstOrDefault(q =>
                q != null && q.questData != null && q.questData.questID == quest.questID);
            int coinsBeforeSecondClaim = economy.Coins;
            quests.CompleteQuest(quest);
            yield return null;

            Add("P0_RELOAD_NO_DUPLICATE_REWARD",
                reloadedQuest != null && reloadedQuest.isCompleted &&
                economy.Coins == coinsBeforeSecondClaim,
                $"recargada={reloadedQuest != null}; completada={reloadedQuest?.isCompleted}; " +
                $"oro={economy.Coins}; antesSegundoCobro={coinsBeforeSecondClaim}");

            GameEvents.OnQuestReadyToClaim -= onReady;
            if (quests.activeQuests.Contains(active)) quests.activeQuests.Remove(active);
            if (quests.allQuests.Contains(quest)) quests.allQuests.Remove(quest);
            UnityEngine.Object.Destroy(quest);
        }

        private IEnumerator CaseMidnightRolloverAndReload()
        {
            SaveManager saves = SaveManager.Instance;
            WorldClockManager clock = WorldClockManager.Instance;

            // El reloj avanza por Update cada minuto real. Para certificar el borde
            // exacto 23:59 -> 00:00 hay que detenerlo y avanzar manualmente.
            clock.isClockPaused = true;
            SetPrivateField(clock, "currentMinutesOfDay", 1439);
            SetPrivateField(clock, "currentDay", 7);
            clock.AdvanceGameMinute();
            yield return null;

            bool rolled = clock.CurrentMinutesOfDay == 0 && clock.DayOfPlaythrough == 8;
            Add("P0_CLOCK_2359_TO_0000", rolled,
                $"hora={clock.CurrentMinutesOfDay}; dia={clock.DayOfPlaythrough}; esperado=0/8");

            bool saved = saves.SaveGame();
            bool persisted = false;
            string observation = "archivo no disponible";
            if (saved && File.Exists(P0PlayModeRuntimeUat.TempSavePath))
            {
                SaveData disk = JsonUtility.FromJson<SaveData>(File.ReadAllText(P0PlayModeRuntimeUat.TempSavePath));
                persisted = disk != null && disk.worldClockInitialized &&
                            disk.gameTimeMinutes == 0 && disk.gameDay == 8;
                observation = $"inicializado={disk?.worldClockInitialized}; minutos={disk?.gameTimeMinutes}; " +
                              $"dia={disk?.gameDay}; archivo={Path.GetFileName(P0PlayModeRuntimeUat.TempSavePath)}";
            }
            Add("P0_SAVE_MIDNIGHT_IS_VALID", persisted, observation);

            // Despertar el reloj con un valor distinto y rehidratar desde el archivo.
            SetPrivateField(clock, "currentMinutesOfDay", 540);
            SetPrivateField(clock, "currentDay", 99);
            InvokePrivate(clock, "LoadClockFromSave");
            yield return null;

            Add("P0_RELOAD_MIDNIGHT_NOT_MORNING",
                clock.CurrentMinutesOfDay == 0 && clock.DayOfPlaythrough == 8,
                $"hora={clock.CurrentMinutesOfDay}; dia={clock.DayOfPlaythrough}; esperado=0/8");

            clock.isClockPaused = false;
        }

        private IEnumerator CasePhoneAppNavigation()
        {
            PhoneUIController phone = PhoneUIController.Instance ??
                                      UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            if (phone == null)
            {
                Add("P0_PHONE_APPS_NAVIGATE", false, "PhoneUIController no disponible.");
                yield break;
            }

            phone.EnsureUIBuilt();
            var views = new[]
            {
                PhoneUIController.View.Inicio,
                PhoneUIController.View.Tienda,
                PhoneUIController.View.Paquetes,
                PhoneUIController.View.Musica,
                PhoneUIController.View.Chat,
                PhoneUIController.View.Perfil,
                PhoneUIController.View.Carta,
                PhoneUIController.View.Misiones
            };

            var failures = new List<string>();
            foreach (PhoneUIController.View view in views)
            {
                Exception actionEx = null;
                try
                {
                    phone.OpenToView(view);
                }
                catch (Exception ex)
                {
                    actionEx = ex;
                }

                if (actionEx != null)
                {
                    failures.Add($"{view}: {actionEx.GetType().Name} {actionEx.Message}");
                    continue;
                }

                yield return null;

                try
                {
                    phone.ShowHome();
                }
                catch (Exception ex)
                {
                    actionEx = ex;
                }

                if (actionEx != null)
                {
                    failures.Add($"{view}_Home: {actionEx.GetType().Name} {actionEx.Message}");
                }

                yield return null;
            }

            Add("P0_PHONE_APPS_NAVIGATE", failures.Count == 0,
                failures.Count == 0
                    ? "8 vistas abiertas/cerradas sin excepciones."
                    : string.Join(" | ", failures));
        }

        private void Add(string id, bool passed, string observations)
        {
            cases.Add(new CaseResult
            {
                id = id,
                status = passed ? "PASS" : "FAIL",
                observations = observations
            });
            Debug.Log($"[P0PlayModeRuntimeUat] {(passed ? "PASS" : "FAIL")} {id}: {observations}");
        }

        private void Finish()
        {
            if (finished) return;
            finished = true;
            result.cases = cases;
            result.consoleErrors = result.consoleErrors.Distinct().ToList();
            result.consoleErrorCount = result.consoleErrors.Count;
            bool passed = cases.All(c => c.status == "PASS") && result.consoleErrorCount == 0;
            result.savePath = P0PlayModeRuntimeUat.TempSavePath;

            string json = JsonUtility.ToJson(result, true);
            File.WriteAllText(Path.Combine(outputDirectory, "p0_runtime_results.json"), json);
            Debug.Log("[P0PlayModeRuntimeUat] RESULTADO " + (passed ? "PASS" : "FAIL"));
            Debug.Log(json);

            P0PlayModeRuntimeUat.Complete(passed);
        }

        private static IEnumerator WaitFor(Func<bool> predicate, float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!predicate() && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }
        }

        private static string DescribeMissingManagers()
        {
            var missing = new List<string>();
            if (SaveManager.Instance == null) missing.Add("SaveManager");
            if (QuestManager.Instance == null) missing.Add("QuestManager");
            if (EconomyManager.Instance == null) missing.Add("EconomyManager");
            if (WorldClockManager.Instance == null) missing.Add("WorldClockManager");
            return string.Join(", ", missing);
        }

        private static void SetPrivateField(object target, string field, object value)
        {
            FieldInfo info = target.GetType().GetField(field,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (info == null) throw new MissingFieldException(target.GetType().Name, field);
            info.SetValue(target, value);
        }

        private static object InvokePrivate(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (info == null) throw new MissingMethodException(target.GetType().Name, method);
            return info.Invoke(target, args);
        }
    }
}
#endif
