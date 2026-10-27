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
using VillaDelChef.Core;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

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
            yield return CasePhoneMessagesReopen();
            yield return CaseCampaignContractIntegrity();
            yield return CasePreserveUnclaimedDishAndReload();
            yield return CaseCustomerFallbackPoolStress();
            yield return CaseWorkerReplanAvoidsObstacle();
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

            // R14: con una misión visible, el tracker contextual es el único
            // acceso; el botón MISIONES del dock no debe duplicarlo.
            yield return null;
            HUDController hud = HUDController.Instance;
            QuestHUDTrackerUI tracker = QuestHUDTrackerUI.Instance;
            bool trackerVisible = tracker != null && tracker.IsVisible;
            bool questButtonHidden = hud != null && hud.questButton != null &&
                                     !hud.questButton.gameObject.activeSelf;
            Add("P0_R14_QUEST_SINGLE_ACCESS", trackerVisible && questButtonHidden,
                $"trackerVisible={trackerVisible}; botonMisionesOculto={questButtonHidden}; " +
                $"hud={hud != null}; boton={hud?.questButton != null}");

            // R31: el tracker debe explicar el siguiente paso sin prometer un
            // cobro directo que en realidad ocurre en la pantalla de Misiones.
            string trackerCta = tracker != null && tracker.progressText != null
                ? tracker.progressText.text
                : "";
            string trackerHeader = tracker != null && tracker.headerText != null
                ? tracker.headerText.text
                : "";
            bool trackerContext = trackerVisible &&
                                  trackerCta.IndexOf("Abre MISIONES", System.StringComparison.OrdinalIgnoreCase) >= 0 &&
                                  trackerHeader.IndexOf("RECOMPENSA", System.StringComparison.OrdinalIgnoreCase) >= 0;
            Add("P0_R31_TRACKER_CONTEXT", trackerContext,
                $"header={trackerHeader}; cta={trackerCta}");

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
                    RectTransform phoneRect = phoneSearchRoot as RectTransform;
                    if (phoneRect != null) LayoutRebuilder.ForceRebuildLayoutImmediate(phoneRect);
                    Canvas.ForceUpdateCanvases();
                    float claimHeight = claimButton.GetComponent<RectTransform>() != null
                        ? claimButton.GetComponent<RectTransform>().rect.height
                        : 0f;

                    claimButton.onClick.Invoke();
                    yield return null;
                    phoneClaimed = active.isCompleted && economy.Coins == baselineCoins + quest.rewardCoins &&
                                   claimHeight >= 44f;
                    phoneObservation = $"botonReclamar=True; completada={active.isCompleted}; " +
                                       $"oro={economy.Coins}; esperado={baselineCoins + quest.rewardCoins}; " +
                                       $"altoBoton={claimHeight:0.#}; " +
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

        private IEnumerator CasePhoneMessagesReopen()
        {
            PhoneUIController phone = PhoneUIController.Instance ??
                                      UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            if (phone == null)
            {
                Add("P0_PHONE_MESSAGES_REOPEN", false, "PhoneUIController no disponible.");
                yield break;
            }

            phone.EnsureUIBuilt();
            Exception exception = null;
            PhoneMessageUI first = null;
            PhoneMessageUI second = null;

            try { phone.OpenToView(PhoneUIController.View.Mensajes); }
            catch (Exception ex) { exception = ex; }
            yield return null;

            first = PhoneMessageUI.Instance;
            bool firstBuilt = first != null && first.EnsureInitialized();

            try { phone.ShowHome(); }
            catch (Exception ex) { exception = exception ?? ex; }
            yield return null;

            bool firstDestroyed = first == null;
            try { phone.OpenToView(PhoneUIController.View.Mensajes); }
            catch (Exception ex) { exception = exception ?? ex; }
            yield return null;

            second = PhoneMessageUI.Instance;
            bool secondBuilt = second != null && second.EnsureInitialized();
            bool noDuplicate = exception == null && firstBuilt && secondBuilt &&
                               (first == null || first == second);

            Add("P0_PHONE_MESSAGES_REOPEN", noDuplicate,
                $"primera={firstBuilt}; destruida={firstDestroyed}; segunda={secondBuilt}; " +
                $"misma={first == second}; error={exception?.GetType().Name ?? "none"}");

            if (phone != null) phone.ShowHome();
        }

        private IEnumerator CaseCampaignContractIntegrity()
        {
            CampaignContractManager manager = CampaignContractManager.Instance ??
                UnityEngine.Object.FindAnyObjectByType<CampaignContractManager>(FindObjectsInactive.Include);
            CampaignContract contract = manager != null && manager.activeContract != null
                ? manager.activeContract
                : Resources.Load<CampaignContract>("CampaignContracts/Default");
            CampaignContract reloaded = Resources.Load<CampaignContract>("CampaignContracts/Default");

            int count = contract != null && contract.chapters != null ? contract.chapters.Count : 0;
            int unique = contract != null && contract.chapters != null
                ? contract.chapters.Where(c => c != null && !string.IsNullOrEmpty(c.chapterID))
                    .Select(c => c.chapterID).Distinct().Count()
                : 0;
            bool stableResource = reloaded != null && contract == reloaded;
            bool passed = contract != null && count == 12 && unique == 12 && stableResource;

            Add("P0_CAMPAIGN_CONTRACT_12_CHAPTERS", passed,
                $"manager={(manager != null)}; capitulos={count}; idsUnicos={unique}; " +
                $"recursoEstable={stableResource}");
            yield break;
        }

        private IEnumerator CasePreserveUnclaimedDishAndReload()
        {
            DeliveryCounter counter = DeliveryCounter.Instance;
            PreservationManager preservation = PreservationManager.Instance;
            SaveManager saves = SaveManager.Instance;
            if (counter == null || preservation == null || saves == null)
            {
                Add("P0_R07_PRESERVE_UNCLAIMED_DISH", false,
                    $"counter={counter != null}; preservation={preservation != null}; saves={saves != null}");
                yield break;
            }

            RecipeSO recipe = Resources.LoadAll<RecipeSO>("Recipes")
                .FirstOrDefault(r => r != null && !string.IsNullOrEmpty(r.recipeID));
            if (recipe == null)
            {
                Add("P0_R07_PRESERVE_UNCLAIMED_DISH", false, "No hay RecipeSO en Resources/Recipes.");
                yield break;
            }

            int before = preservation.GetStoredDishes().Count(e => e.recipeID == recipe.recipeID);
            GameObject dishObject = new GameObject("P0_R07_Dish");
            DishInstance dish = dishObject.AddComponent<DishInstance>();
            dish.Setup(recipe);
            counter.ForceAddOverflowDish(dish);
            bool onCounter = counter.readyDishes.Contains(dish);

            int stored = counter.StoreUnclaimedDishesForRecipe(recipe, false);
            bool removed = !counter.readyDishes.Contains(dish);
            int after = preservation.GetStoredDishes().Count(e => e.recipeID == recipe.recipeID);
            bool inMemory = after == before + 1;

            bool saved = saves.SaveGame();
            bool inFile = false;
            if (saved && File.Exists(P0PlayModeRuntimeUat.TempSavePath))
            {
                SaveData disk = JsonUtility.FromJson<SaveData>(
                    File.ReadAllText(P0PlayModeRuntimeUat.TempSavePath));
                inFile = disk != null && disk.storedPreparedDishes != null &&
                         disk.storedPreparedDishes.Any(e => e.recipeID == recipe.recipeID);
            }

            saves.LoadOrCreateData();
            InvokePrivate(preservation, "LoadColdStorageFromSave");
            bool reloaded = preservation.GetStoredDishes().Any(e => e.recipeID == recipe.recipeID);

            Add("P0_R07_PRESERVE_UNCLAIMED_DISH",
                onCounter && stored > 0 && removed && inMemory && inFile && reloaded,
                $"receta={recipe.recipeID}; enMostrador={onCounter}; guardados={stored}; " +
                $"retirado={removed}; memoria={inMemory}; archivo={inFile}; recargado={reloaded}");
        }

        private IEnumerator CaseCustomerFallbackPoolStress()
        {
            CustomerManager manager = CustomerManager.Instance;
            if (manager == null)
            {
                Add("P0_CUSTOMER_FALLBACK_50_SPAWNS", false, "CustomerManager no disponible.");
                yield break;
            }

            CustomerSO type = manager.availableCustomerTypes.FirstOrDefault();
            if (type == null)
                type = Resources.LoadAll<CustomerSO>("Customers").FirstOrDefault();
            if (type == null)
            {
                Add("P0_CUSTOMER_FALLBACK_50_SPAWNS", false, "No hay CustomerSO disponible.");
                yield break;
            }

            GameObject originalPrefab = manager.customerPrefab;
            manager.customerPrefab = null;
            int created = 0;
            int failed = 0;
            string firstError = null;

            for (int i = 0; i < 50; i++)
            {
                try
                {
                    CustomerController customer = (CustomerController)InvokePrivate(
                        manager, "InstantiateCustomer", type, null, false);
                    if (customer == null)
                    {
                        failed++;
                    }
                    else
                    {
                        created++;
                        customer.StopAllCoroutines();
                        manager.activeCustomers.Remove(customer);
                        UnityEngine.Object.Destroy(customer.gameObject);
                    }
                }
                catch (Exception ex)
                {
                    failed++;
                    if (firstError == null) firstError = ex.GetType().Name + ": " + ex.Message;
                }

                if (i % 5 == 0) yield return null;
            }

            manager.customerPrefab = originalPrefab;
            Add("P0_CUSTOMER_FALLBACK_50_SPAWNS", created == 50 && failed == 0,
                $"creados={created}; fallidos={failed}; prefabNulo=True; error={firstError ?? "none"}");
        }

        private IEnumerator CaseWorkerReplanAvoidsObstacle()
        {
            GridManager grid = GridManager.Instance;
            WorkerManager manager = WorkerManager.Instance;
            if (grid == null || manager == null)
            {
                Add("P0_R06_WORKER_REPLAN", false,
                    $"grid={grid != null}; workerManager={manager != null}");
                yield break;
            }

            WorkerSO workerData = Resources.LoadAll<WorkerSO>("Workers").FirstOrDefault();
            if (workerData == null)
            {
                Add("P0_R06_WORKER_REPLAN", false, "No hay WorkerSO en Resources/Workers.");
                yield break;
            }

            Vector2Int start = default;
            Vector2Int target = default;
            List<Vector2Int> initialPath = null;
            for (int y = 1; y <= 6 && initialPath == null; y++)
            {
                for (int x = 8; x <= 23 && initialPath == null; x++)
                {
                    if (!grid.IsWalkable(x, y)) continue;
                    for (int ty = 1; ty < grid.gridHeight && initialPath == null; ty++)
                    {
                        for (int tx = 8; tx < grid.gridWidth; tx++)
                        {
                            if (Mathf.Abs(tx - x) + Mathf.Abs(ty - y) < 3) continue;
                            if (!grid.IsWalkable(tx, ty)) continue;

                            List<Vector2Int> candidate = GridPathfinding.FindPath(
                                new Vector2Int(x, y), new Vector2Int(tx, ty));
                            if (candidate != null && candidate.Count >= 4)
                            {
                                start = new Vector2Int(x, y);
                                target = new Vector2Int(tx, ty);
                                initialPath = candidate;
                                break;
                            }
                        }
                    }
                }
            }

            if (initialPath == null)
            {
                Add("P0_R06_WORKER_REPLAN", false, "No se encontró una ruta transitable de prueba.");
                yield break;
            }

            int beforeWorkers = manager.activeWorkers.Count;
            manager.SpawnWorker(workerData, start);
            yield return null;

            WorkerController worker = manager.activeWorkers.Count > beforeWorkers
                ? manager.activeWorkers[manager.activeWorkers.Count - 1]
                : null;
            if (worker == null)
            {
                Add("P0_R06_WORKER_REPLAN", false, "WorkerManager no creó el trabajador de prueba.");
                yield break;
            }

            worker.StopAllCoroutines();
            Animator animator = worker.GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
            FieldInfo speedField = typeof(WorkerController).GetField(
                "moveSpeed", BindingFlags.Instance | BindingFlags.NonPublic);
            speedField?.SetValue(worker, 6f);
            worker.transform.position = grid.GridToWorld(start);
            worker.currentState = WorkerState.Idle;

            MethodInfo walkMethod = typeof(WorkerController).GetMethod(
                "WalkToRoutine", BindingFlags.Instance | BindingFlags.NonPublic);
            if (walkMethod == null)
            {
                manager.DespawnWorker(worker);
                Add("P0_R06_WORKER_REPLAN", false, "WalkToRoutine no encontrado.");
                yield break;
            }

            bool callbackInvoked = false;
            bool completed = false;
            Action<bool> callback = result =>
            {
                completed = result;
                callbackInvoked = true;
            };
            IEnumerator routine = (IEnumerator)walkMethod.Invoke(
                worker, new object[] { target, callback });
            worker.StartCoroutine(routine);

            float started = Time.realtimeSinceStartup;
            while (!callbackInvoked &&
                   Time.realtimeSinceStartup - started < 2f &&
                   grid.WorldToGrid(worker.transform.position) != initialPath[0])
            {
                yield return null;
            }

            bool blockedInTime = !callbackInvoked;
            Vector2Int blocked = initialPath[1];
            GridCell blockedCell = grid.GetCell(blocked.x, blocked.y);
            bool wasWalkable = blockedCell != null && blockedCell.isWalkable;
            if (blockedCell != null) blockedCell.isWalkable = false;

            Vector3 lastPosition = worker.transform.position;
            float maxStep = 0f;
            bool enteredBlocked = false;
            float deadline = Time.realtimeSinceStartup + 6f;
            while (!callbackInvoked && Time.realtimeSinceStartup < deadline)
            {
                Vector3 position = worker.transform.position;
                maxStep = Mathf.Max(maxStep, Vector3.Distance(position, lastPosition));
                lastPosition = position;
                if (grid.WorldToGrid(position) == blocked) enteredBlocked = true;
                yield return null;
            }

            if (blockedCell != null) blockedCell.isWalkable = wasWalkable;
            worker.StopAllCoroutines();
            manager.DespawnWorker(worker);

            bool noTeleport = maxStep < 1.0f;
            bool passed = wasWalkable && blockedInTime && callbackInvoked && !enteredBlocked && noTeleport;
            Add("P0_R06_WORKER_REPLAN", passed,
                $"ruta={initialPath.Count}; bloqueada={blocked}; completado={completed}; " +
                $"callback={callbackInvoked}; bloqueoATiempo={blockedInTime}; " +
                $"entroBloqueada={enteredBlocked}; saltoMax={maxStep:0.###}; sinTeleport={noTeleport}");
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
                PhoneUIController.View.Mensajes,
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
                    ? $"{views.Length} vistas abiertas/cerradas sin excepciones."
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
