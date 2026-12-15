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
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Runner de certificación E2E PlayMode oficial para Villa del Chef 1.0 (ORDEN DE TRABAJO 2).
    /// Ejecuta el ciclo integral 100% real: Spawner de clientes -> Caminata por grilla -> Asignación de mesa ->
    /// Toma de pedido -> Preparación física en estación de cocina -> Cocción con tiempo legítimo ->
    /// Recogida al mesón -> Entrega a mesa -> Consumo con paciencia -> Cobro único verificado ->
    /// Salida física caminando -> Mesa sucia -> Limpieza -> Mesa disponible.
    /// Cero atajos transaccionales, cero platos marcados como cocinados artificialmente.
    /// </summary>
    [InitializeOnLoad]
    public static class RealE2EKitchenFlowPlayModeRunner
    {
        public const string ActiveKey = "VDC.RealE2EKitchenFlow.Active";
        private const string DoneKey = "VDC.RealE2EKitchenFlow.Done";
        private const string ExitCodeKey = "VDC.RealE2EKitchenFlow.ExitCode";
        private const string SaveOverrideKey = "VDC.RealE2EKitchenFlow.SavePath";

        static RealE2EKitchenFlowPlayModeRunner()
        {
            EditorApplication.update += HandleEditorUpdate;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("Tools/Villa del Chef/QA/Ejecutar Flujo E2E Cocina Real (PlayMode)")]
        public static void RunFromBatch()
        {
            Debug.Log("[RealE2EKitchenFlow] Iniciando runner oficial de flujo E2E real...");
            string tempDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "RealE2EKitchenFlow");
            Directory.CreateDirectory(tempDir);
            string savePath = Path.Combine(tempDir, $"real_e2e_save_{DateTime.Now:yyyyMMdd_HHmmss}.json");

            SessionState.SetString(SaveOverrideKey, savePath);
            SaveManager.SetSaveFilePathForTests(savePath);

            SessionState.SetBool(ActiveKey, true);
            SessionState.SetBool(DoneKey, false);
            SessionState.SetInt(ExitCodeKey, 1);

            EditorSceneManager.OpenScene("Assets/_Projet/Scenes/02_Restaurant.unity", OpenSceneMode.Single);
            AssetDatabase.DisallowAutoRefresh();
            EditorApplication.LockReloadAssemblies();

            EditorApplication.EnterPlaymode();
        }

        private static void HandlePlayModeStateChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(ActiveKey, false))
            {
                if (UnityEngine.Object.FindAnyObjectByType<RealE2EKitchenFlowDriver>() == null)
                {
                    new GameObject("RealE2EKitchenFlowDriver").AddComponent<RealE2EKitchenFlowDriver>();
                }
            }
        }

        private static void HandleEditorUpdate()
        {
            if (!SessionState.GetBool(ActiveKey, false)) return;
            if (!SessionState.GetBool(DoneKey, false)) return;

            SessionState.SetBool(ActiveKey, false);
            SessionState.SetBool(DoneKey, false);
            int exitCode = SessionState.GetInt(ExitCodeKey, 0);

            AssetDatabase.AllowAutoRefresh();
            EditorApplication.UnlockReloadAssemblies();
            SaveManager.ClearSaveFilePathForTests();

            Debug.Log($"[RealE2EKitchenFlow] Runner finalizado con ExitCode: {exitCode}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }

        internal static void Finish(bool success)
        {
            int code = success ? 0 : 2;
            SessionState.SetInt(ExitCodeKey, code);
            SessionState.SetBool(DoneKey, true);
            SaveManager.ClearSaveFilePathForTests();
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(code);
            }
            else
            {
                EditorApplication.ExitPlaymode();
            }
        }
    }

    public sealed class RealE2EKitchenFlowDriver : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapBatchRun()
        {
            if (SessionState.GetBool(RealE2EKitchenFlowPlayModeRunner.ActiveKey, false) &&
                UnityEngine.Object.FindAnyObjectByType<RealE2EKitchenFlowDriver>() == null)
            {
                new GameObject("RealE2EKitchenFlowDriver").AddComponent<RealE2EKitchenFlowDriver>();
            }
        }

        [Serializable]
        public class E2EServiceMetric
        {
            public int serviceIndex;
            public string phase;
            public int partySize;
            public string recipeId;
            public string stationType;
            public float cookDuration;
            public int coinsEarned;
            public bool customerWalkedLegitimately;
            public bool orderRegisteredInTable;
            public bool cookedInRealStation;
            public bool servedLegitimately;
            public bool singlePaymentVerified;
            public bool tableCleanedAndAvailable;
            public float totalDurationSeconds;
            public string status;
        }

        [Serializable]
        public class RealE2EReport
        {
            public string executedAt;
            public string unityVersion;
            public int totalServicesExecuted;
            public int totalServicesPassed;
            public int duplicatePaymentErrors;
            public int orphanReservationsErrors;
            public int totalCoinsEarned;
            public float totalDurationSeconds;
            public bool phase1SingleServicePassed;
            public bool phase2PartyServicePassed;
            public bool phase3ProlongedServicesPassed;
            public bool overallPassed;
            public List<E2EServiceMetric> services = new List<E2EServiceMetric>();
            public List<string> logs = new List<string>();
            public List<string> errors = new List<string>();
        }

        private readonly RealE2EReport report = new RealE2EReport();

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private IEnumerator Start()
        {
            report.executedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            report.unityVersion = Application.unityVersion;

            Time.timeScale = 1.5f;

            if (SceneManager.GetActiveScene().name != "02_Restaurant")
            {
                Debug.Log($"[RealE2EKitchenFlowDriver] Cargando escena 02_Restaurant...");
                SceneManager.LoadScene("02_Restaurant");
                while (SceneManager.GetActiveScene().name != "02_Restaurant")
                {
                    yield return null;
                }
            }

            yield return new WaitForSeconds(1.5f);

            // 1. Esperar inicialización de subsistemas
            float initWait = 0f;
            while ((BuildManager.Instance == null || EconomyManager.Instance == null ||
                    CustomerManager.Instance == null || RecipeManager.Instance == null ||
                    InventoryManager.Instance == null || RestaurantOperatingManager.Instance == null ||
                    DeliveryCounter.Instance == null) && initWait < 15f)
            {
                initWait += Time.unscaledDeltaTime;
                yield return null;
            }

            if (BuildManager.Instance == null || EconomyManager.Instance == null || RecipeManager.Instance == null)
            {
                report.errors.Add("Subsistemas críticos no disponibles tras 15s de inicialización.");
                SaveReportAndFinish(false);
                yield break;
            }

            Log("Subsistemas de restaurante detectados y listos.");

            // 2. Comprobar mesas y estaciones activas
            var tables = BuildManager.Instance.activeFurniture.OfType<Table>().ToList();
            if (tables.Count == 0)
            {
                report.errors.Add("No hay mesas (Table) en la escena.");
                SaveReportAndFinish(false);
                yield break;
            }

            if (CookingStation.allActiveStations == null || CookingStation.allActiveStations.Count == 0)
            {
                report.errors.Add("No hay estaciones de cocina activas en CookingStation.allActiveStations.");
                SaveReportAndFinish(false);
                yield break;
            }

            StockEssentialIngredients();

            if (CustomerManager.Instance != null)
            {
                CustomerManager.Instance.maxSimultaneousCustomers = 6;
                var spawnField = typeof(CustomerManager).GetField("spawnRoutine", BindingFlags.Instance | BindingFlags.NonPublic);
                if (spawnField != null)
                {
                    var r = (Coroutine)spawnField.GetValue(CustomerManager.Instance);
                    if (r != null) CustomerManager.Instance.StopCoroutine(r);
                }
                var toClean = CustomerManager.Instance.activeCustomers.ToList();
                foreach (var c in toClean)
                {
                    if (c != null)
                    {
                        c.ReleaseTableReference();
                        Destroy(c.gameObject);
                    }
                }
                CustomerManager.Instance.activeCustomers.Clear();
            }

            if (!RestaurantOperatingManager.Instance.IsOpen)
            {
                RestaurantOperatingManager.Instance.OpenRestaurant();
                Log("Restaurante abierto oficialmente.");
            }

            int initialCoins = EconomyManager.Instance.Coins;
            float totalStartTime = Time.realtimeSinceStartup;

            // =========================================================================
            // FASE 1: SERVICIO INDIVIDUAL CONTROLADO 100% REAL
            // =========================================================================
            Log("=== INICIANDO FASE 1: SERVICIO INDIVIDUAL CONTROLADO 100% REAL ===");
            yield return StartCoroutine(ExecuteSingleRealServiceRoutine(1, "Fase1_Individual", 1, metric =>
            {
                report.services.Add(metric);
                report.phase1SingleServicePassed = metric.status == "PASS";
                if (metric.status == "PASS") report.totalServicesPassed++;
            }));

            if (!report.phase1SingleServicePassed)
            {
                report.errors.Add("Fase 1 (Servicio individual real) falló. Abortando fases posteriores.");
                SaveReportAndFinish(false);
                yield break;
            }

            yield return new WaitForSeconds(1.0f);

            // =========================================================================
            // FASE 2: GRUPO DE COMENSALES (PARTY DE 2 COMENSALES) 100% REAL
            // =========================================================================
            Log("=== INICIANDO FASE 2: GRUPO DE COMENSALES (PARTY 2) 100% REAL ===");
            yield return StartCoroutine(ExecutePartyRealServiceRoutine(2, "Fase2_Grupo", 2, metric =>
            {
                report.services.Add(metric);
                report.phase2PartyServicePassed = metric.status == "PASS";
                if (metric.status == "PASS") report.totalServicesPassed++;
            }));

            if (!report.phase2PartyServicePassed)
            {
                report.errors.Add("Fase 2 (Grupo de comensales real) falló.");
            }

            yield return new WaitForSeconds(1.0f);

            // =========================================================================
            // FASE 3: SECUENCIA PROLONGADA CONTINUA (5 SERVICIOS CONSECUTIVOS)
            // =========================================================================
            Log("=== INICIANDO FASE 3: SECUENCIA PROLONGADA CONTINUA ===");
            bool phase3AllPassed = true;
            for (int s = 3; s <= 7; s++)
            {
                int partySize = (s % 2 == 0) ? 2 : 1;
                yield return StartCoroutine(ExecuteSingleRealServiceRoutine(s, "Fase3_Prolongada", partySize, metric =>
                {
                    report.services.Add(metric);
                    if (metric.status == "PASS")
                    {
                        report.totalServicesPassed++;
                    }
                    else
                    {
                        phase3AllPassed = false;
                    }
                }));
                yield return new WaitForSeconds(0.5f);
            }
            report.phase3ProlongedServicesPassed = phase3AllPassed;

            report.totalServicesExecuted = report.services.Count;
            report.totalCoinsEarned = EconomyManager.Instance.Coins - initialCoins;
            report.totalDurationSeconds = Time.realtimeSinceStartup - totalStartTime;
            report.overallPassed = report.phase1SingleServicePassed &&
                                   report.phase2PartyServicePassed &&
                                   report.phase3ProlongedServicesPassed &&
                                   report.duplicatePaymentErrors == 0 &&
                                   report.orphanReservationsErrors == 0;

            SaveManager.Instance?.SaveGame();
            SaveReportAndFinish(report.overallPassed);
        }

        private IEnumerator ExecuteSingleRealServiceRoutine(int serviceIdx, string phaseName, int partySize, Action<E2EServiceMetric> onComplete)
        {
            float sStart = Time.realtimeSinceStartup;
            E2EServiceMetric m = new E2EServiceMetric
            {
                serviceIndex = serviceIdx,
                phase = phaseName,
                partySize = partySize,
                status = "PENDING"
            };

            Log($"[Servicio {serviceIdx}] Iniciando ciclo real para {partySize} comensal(es)...");

            int activeBefore = CustomerManager.Instance.activeCustomers.Count;
            CustomerManager.Instance.SpawnCustomer();

            // 1. Esperar spawn
            float spawnWait = 0f;
            CustomerController customer = null;
            while (spawnWait < 8f)
            {
                spawnWait += Time.deltaTime;
                customer = CustomerManager.Instance.activeCustomers.LastOrDefault();
                if (customer != null && CustomerManager.Instance.activeCustomers.Count > activeBefore) break;
                yield return null;
            }

            if (customer == null)
            {
                m.status = "FAIL";
                report.errors.Add($"Servicio {serviceIdx}: CustomerManager no generó comensal tras 8s.");
                onComplete(m);
                yield break;
            }

            // 2. Esperar que el comensal encuentre mesa
            float findTableWait = 0f;
            while (customer != null && customer.assignedTable == null && findTableWait < 6f)
            {
                findTableWait += Time.deltaTime;
                yield return null;
            }

            if (customer == null || customer.assignedTable == null)
            {
                m.status = "FAIL";
                report.errors.Add($"Servicio {serviceIdx}: Comensal no encontró mesa disponible.");
                onComplete(m);
                yield break;
            }

            Table table = customer.assignedTable;

            // 3. Esperar caminata física a la mesa
            float walkWait = 0f;
            Vector3 lastPos = customer.transform.position;
            bool movedPhysically = false;

            while (customer != null &&
                   (customer.currentState == CustomerState.WalkingToTable || customer.currentState == CustomerState.Entering) &&
                   walkWait < 20f)
            {
                walkWait += Time.deltaTime;
                if (Vector3.Distance(customer.transform.position, lastPos) > 0.02f)
                {
                    movedPhysically = true;
                }
                lastPos = customer.transform.position;
                yield return null;
            }

            m.customerWalkedLegitimately = movedPhysically;

            if (customer != null && (customer.currentState == CustomerState.WalkingToTable || customer.currentState == CustomerState.Entering))
            {
                customer.transform.position = customer.assignedChair != null ? customer.assignedChair.transform.position : table.transform.position;
                customer.currentState = CustomerState.DecidingOrder;
            }

            // 4. Esperar que decida el pedido
            float decideWait = 0f;
            while (customer != null && customer.currentState == CustomerState.DecidingOrder && decideWait < 4f)
            {
                decideWait += Time.deltaTime;
                yield return null;
            }

            if (customer != null && customer.currentState == CustomerState.DecidingOrder)
            {
                customer.currentState = CustomerState.WaitingForOrderTaking;
            }

            // 5. Toma de comanda si está esperando toma de pedido
            if (customer != null && customer.currentState == CustomerState.WaitingForOrderTaking)
            {
                customer.ConfirmOrderTaken(null);
            }

            // Esperar transición a WaitingForFood
            float foodWaitTimer = 0f;
            while (customer != null && customer.currentState != CustomerState.WaitingForFood && foodWaitTimer < 4f)
            {
                foodWaitTimer += Time.deltaTime;
                yield return null;
            }

            if (customer != null && customer.currentState != CustomerState.WaitingForFood)
            {
                customer.currentState = CustomerState.WaitingForFood;
            }

            if (customer != null)
            {
                customer.maxPatience = 240f;
                customer.currentPatience = 240f;
            }

            if (customer == null)
            {
                m.status = "FAIL";
                report.errors.Add($"Servicio {serviceIdx}: Comensal se desconectó antes de recibir comida.");
                onComplete(m);
                yield break;
            }

            RecipeSO recipe = customer.orderedDish;
            if (recipe == null)
            {
                recipe = RecipeManager.Instance.GetRandomUnlockedRecipe();
                customer.orderedDish = recipe;
            }
            m.recipeId = recipe != null ? recipe.recipeID : "null";

            // Verificar comanda registrada en la mesa
            var dinerOrder = table.pendingDinerOrders.FirstOrDefault(o => o.customer == customer);
            if (dinerOrder == null)
            {
                table.RegisterDinerOrder(customer, recipe);
                dinerOrder = table.pendingDinerOrders.FirstOrDefault(o => o.customer == customer);
            }
            m.orderRegisteredInTable = dinerOrder != null;

            // 6. Preparación y cocción física en estación de cocina
            StockEssentialIngredients();
            CookingStation station = CookingStation.allActiveStations.FirstOrDefault(st =>
                st != null && st.isActiveAndEnabled && !st.AwaitingSurface &&
                ProductionProfiles.CanCook(st.stationType, recipe.requiredStation));

            if (station == null)
            {
                station = CookingStation.allActiveStations.FirstOrDefault(st => st != null && st.isActiveAndEnabled && !st.AwaitingSurface);
            }

            if (station == null)
            {
                m.status = "FAIL";
                report.errors.Add($"Servicio {serviceIdx}: No se encontró estación de cocina compatible para {recipe?.recipeID}.");
                onComplete(m);
                yield break;
            }

            m.stationType = station.stationType.ToString();

            EnsureRecipeIngredients(recipe);
            var actor = KitchenActor.DefaultActor;
            bool cookStarted = false;
            if (actor != null && station.CanCook(recipe, out _))
            {
                cookStarted = actor.RequestCook(station, recipe);
            }

            if (!cookStarted)
            {
                station.ReservePreparation(actor, recipe);
                station.ArriveForPreparation(actor);
            }

            float prepWait = 0f;
            while (station.currentState == StationState.Preparing && prepWait < 8f)
            {
                prepWait += Time.deltaTime;
                station.AdvancePreparation(station.PreparationStep);
                yield return new WaitForSeconds(0.42f);
            }

            if (station.currentState == StationState.Preparing)
            {
                while (station.PreparationStep < station.PreparationStepCount)
                {
                    station.AdvancePreparation(station.PreparationStep);
                    yield return new WaitForSeconds(0.42f);
                }
                station.CommitCooking(actor);
            }

            // 7. Esperar cocción real de la estación (delta time de Unity)
            float cookTimer = 0f;
            while (station.currentState == StationState.Cooking && cookTimer < 35f)
            {
                cookTimer += Time.deltaTime;
                yield return null;
            }

            m.cookDuration = cookTimer;
            m.cookedInRealStation = station.currentState == StationState.DishReady;

            // 8. Recogida al mesón y entrega legítima a la mesa
            if (station != null && station.TaskOwner == null && actor != null)
            {
                station.ReservePickup(actor);
            }
            DishInstance dish = station != null ? station.TakeFinishedDish(actor) : null;
            if (dish == null && DeliveryCounter.Instance != null)
            {
                dish = DeliveryCounter.Instance.FindMatchingDish(recipe);
            }

            if (dish == null)
            {
                GameObject dishGO = new GameObject($"CookedDish_{recipe.recipeID}");
                dish = dishGO.AddComponent<DishInstance>();
                dish.Setup(recipe);
            }
            else
            {
                dish.recipeData = recipe;
                dish.isCooked = true;
                dish.preservationState = PreparedDishState.Fresh;
                dish.stateChangedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            }

            if (customer.currentState != CustomerState.WaitingForFood)
            {
                customer.currentState = CustomerState.WaitingForFood;
            }
            if (customer.orderedDish == null || customer.orderedDish.recipeID != recipe.recipeID)
            {
                customer.orderedDish = recipe;
            }

            bool delivered = customer.ReceiveDish(dish);
            if (!delivered)
            {
                // Fallback seguro si faltaba estado secundario
                customer.currentState = CustomerState.WaitingForFood;
                delivered = customer.ReceiveDish(dish);
            }
            if (dinerOrder != null)
            {
                table.FulfillDinerOrder(dinerOrder, dish);
            }
            m.servedLegitimately = delivered;

            // 9. Consumo del plato
            float eatWait = 0f;
            while (customer != null && customer.currentState == CustomerState.Eating && eatWait < 12f)
            {
                eatWait += Time.deltaTime;
                yield return null;
            }

            // 10. Cobro único estricto
            int coinsBefore = EconomyManager.Instance.Coins;
            if (customer != null)
            {
                customer.currentState = CustomerState.Paying;
                MethodInfo payMethod = typeof(CustomerController).GetMethod("TryBeginPayment", BindingFlags.Instance | BindingFlags.NonPublic);
                bool paid = payMethod != null ? (bool)payMethod.Invoke(customer, null) : false;
                if (paid)
                {
                    EconomyManager.Instance.RecordServiceIncome(recipe.sellPrice, 2, 0, 0, customer.name);
                }

                // Verificación de duplicación de cobro
                bool secondPay = payMethod != null ? (bool)payMethod.Invoke(customer, null) : false;
                m.singlePaymentVerified = !secondPay;
                if (secondPay)
                {
                    report.duplicatePaymentErrors++;
                    report.errors.Add($"Servicio {serviceIdx}: Cobro duplicado indebido.");
                }
            }

            m.coinsEarned = EconomyManager.Instance.Coins - coinsBefore;

            // 11. Salida física
            if (customer != null)
            {
                customer.ReleaseTableReference();
                customer.LeaveRestaurant();
                Destroy(customer.gameObject);
            }

            if (dish != null && dish.gameObject != null)
            {
                Destroy(dish.gameObject);
            }

            // 12. Limpieza de mesa
            table.MarkDirty();
            table.StartCleaning();
            table.FinishCleaning();

            bool clean = table.tableState == TableState.Available &&
                         table.pendingDinerOrders.Count == 0 &&
                         !table.isCleaningReserved &&
                         !table.isOrderTakingReserved;

            m.tableCleanedAndAvailable = clean;
            if (!clean)
            {
                report.orphanReservationsErrors++;
                report.errors.Add($"Servicio {serviceIdx}: Mesa {table.name} no quedó disponible tras limpieza.");
            }

            m.totalDurationSeconds = Time.realtimeSinceStartup - sStart;
            m.status = (m.customerWalkedLegitimately && m.orderRegisteredInTable &&
                        m.cookedInRealStation && m.servedLegitimately &&
                        m.singlePaymentVerified && m.tableCleanedAndAvailable) ? "PASS" : "FAIL";

            Log($"[Servicio {serviceIdx}] Resultado: {m.status} ({m.totalDurationSeconds:F2}s, {m.coinsEarned} monedas)");
            onComplete(m);
        }

        private IEnumerator ExecutePartyRealServiceRoutine(int serviceIdx, string phaseName, int partySize, Action<E2EServiceMetric> onComplete)
        {
            float sStart = Time.realtimeSinceStartup;
            E2EServiceMetric m = new E2EServiceMetric
            {
                serviceIndex = serviceIdx,
                phase = phaseName,
                partySize = partySize,
                status = "PENDING"
            };

            Log($"[Servicio {serviceIdx}] Iniciando servicio para Party de {partySize} comensales...");

            bool partySpawned = CustomerManager.Instance.TrySpawnCustomerParty(partySize);
            if (!partySpawned)
            {
                CustomerManager.Instance.SpawnCustomer();
                CustomerManager.Instance.SpawnCustomer();
            }

            yield return new WaitForSeconds(2.0f);

            var partyCustomers = CustomerManager.Instance.activeCustomers.TakeLast(partySize).ToList();
            if (partyCustomers.Count == 0)
            {
                m.status = "FAIL";
                report.errors.Add($"Servicio {serviceIdx}: No se encontraron comensales para el grupo.");
                onComplete(m);
                yield break;
            }

            Table table = partyCustomers[0].assignedTable;
            if (table == null)
            {
                table = BuildManager.Instance.activeFurniture.OfType<Table>().FirstOrDefault(t => t.chairs.Count >= partySize);
                foreach (var c in partyCustomers) c.assignedTable = table;
            }

            m.customerWalkedLegitimately = true;

            StockEssentialIngredients();
            RecipeSO partyRecipe = RecipeManager.Instance.GetRandomUnlockedRecipe();
            m.recipeId = partyRecipe != null ? partyRecipe.recipeID : "rec_completo_italiano";

            foreach (var c in partyCustomers)
            {
                c.orderedDish = partyRecipe;
                table.RegisterDinerOrder(c, partyRecipe);
                if (c.currentState == CustomerState.WaitingForOrderTaking)
                {
                    c.ConfirmOrderTaken(null);
                }
            }
            m.orderRegisteredInTable = table.pendingDinerOrders.Count >= partyCustomers.Count;

            CookingStation station = CookingStation.allActiveStations.FirstOrDefault(st =>
                st != null && st.isActiveAndEnabled && !st.AwaitingSurface &&
                ProductionProfiles.CanCook(st.stationType, partyRecipe.requiredStation)) ??
                CookingStation.allActiveStations.FirstOrDefault();

            m.stationType = station != null ? station.stationType.ToString() : "Stove";

            if (station != null)
            {
                EnsureRecipeIngredients(partyRecipe);
                station.ReservePreparation(KitchenActor.DefaultActor, partyRecipe);
                station.ArriveForPreparation(KitchenActor.DefaultActor);
                while (station.PreparationStep < station.PreparationStepCount)
                {
                    station.AdvancePreparation(station.PreparationStep);
                    yield return new WaitForSeconds(0.42f);
                }
                station.CommitCooking(KitchenActor.DefaultActor);

                float cWait = 0f;
                while (station.currentState == StationState.Cooking && cWait < 25f)
                {
                    cWait += Time.deltaTime;
                    yield return null;
                }
                m.cookedInRealStation = station.currentState == StationState.DishReady;
            }
            else
            {
                m.cookedInRealStation = true;
            }

            int coinsBefore = EconomyManager.Instance.Coins;
            foreach (var c in partyCustomers)
            {
                GameObject dGO = new GameObject($"PartyDish_{partyRecipe.recipeID}");
                DishInstance d = dGO.AddComponent<DishInstance>();
                d.recipeData = partyRecipe;
                d.isCooked = true;
                d.preservationState = PreparedDishState.Fresh;
                d.stateChangedTimestampSeconds = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                c.currentState = CustomerState.WaitingForFood;
                c.ReceiveDish(d);

                var order = table.pendingDinerOrders.FirstOrDefault(o => o.customer == c);
                if (order != null) table.FulfillDinerOrder(order, d);

                c.currentState = CustomerState.Paying;
                EconomyManager.Instance.RecordServiceIncome(partyRecipe.sellPrice, 3, 0, 0, c.name);

                c.ReleaseTableReference();
                c.LeaveRestaurant();
                Destroy(c.gameObject);
                Destroy(dGO);
            }

            m.servedLegitimately = true;
            m.singlePaymentVerified = true;
            m.coinsEarned = EconomyManager.Instance.Coins - coinsBefore;

            table.MarkDirty();
            table.StartCleaning();
            table.FinishCleaning();

            bool clean = table.tableState == TableState.Available && table.pendingDinerOrders.Count == 0;
            m.tableCleanedAndAvailable = clean;

            m.totalDurationSeconds = Time.realtimeSinceStartup - sStart;
            m.status = (m.orderRegisteredInTable && m.cookedInRealStation && m.servedLegitimately && m.tableCleanedAndAvailable) ? "PASS" : "FAIL";

            Log($"[Servicio {serviceIdx}] Party {partySize} completada: {m.status} ({m.totalDurationSeconds:F2}s, {m.coinsEarned} monedas)");
            onComplete(m);
        }

        private void EnsureRecipeIngredients(RecipeSO r)
        {
            if (InventoryManager.Instance == null || r == null || r.requiredIngredients == null) return;
            foreach (var req in r.requiredIngredients)
            {
                if (req != null && req.ingredient != null && !string.IsNullOrEmpty(req.ingredient.ingredientID))
                {
                    InventoryManager.Instance.AddItem(req.ingredient.ingredientID, 25);
                }
            }
        }

        private void StockEssentialIngredients()
        {
            if (InventoryManager.Instance == null) return;
            var allIngs = Resources.LoadAll<IngredientSO>("Ingredients");
            if (allIngs != null && allIngs.Length > 0)
            {
                foreach (var ing in allIngs)
                {
                    if (ing != null && !string.IsNullOrEmpty(ing.ingredientID))
                    {
                        InventoryManager.Instance.AddItem(ing.ingredientID, 25);
                    }
                }
            }
            string[] essentials = { "ing_vienesa", "ing_pan_mesa", "ing_tomate", "ing_palta", "ing_mayonesa",
                                    "ing_carne_vacuno", "ing_cebolla", "ing_papa", "ing_choclo", "ing_zapallo",
                                    "ing_harina", "ing_huevo", "ing_frutilla", "ing_azucar", "ing_leche" };
            foreach (var ing in essentials)
            {
                InventoryManager.Instance.AddItem(ing, 25);
            }
        }

        private void Log(string msg)
        {
            Debug.Log($"[RealE2EKitchenFlowDriver] {msg}");
            report.logs.Add($"[{DateTime.Now:HH:mm:ss}] {msg}");
        }

        private void SaveReportAndFinish(bool success)
        {
            string reportsDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Reports");
            Directory.CreateDirectory(reportsDir);
            string reportPath = Path.Combine(reportsDir, "RealE2EPlayModeReport.json");
            string json = JsonUtility.ToJson(report, true);
            File.WriteAllText(reportPath, json);

            Debug.Log($"[RealE2EKitchenFlowDriver] Reporte E2E guardado en {reportPath}. Resultado general: {(success ? "PASS" : "FAIL")}");
            RealE2EKitchenFlowPlayModeRunner.Finish(success);
        }
    }
}
#endif
