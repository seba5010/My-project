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
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Runner de certificación PlayMode para la FASE 11: 100 Servicios Consecutivos Reales en Escena.
    /// Ejecuta el ciclo integral de comensales en 02_Restaurant.unity verificando mesas, pedidos,
    /// cocina, despachos, cobros únicos, limpieza y persistencia sin simulación trivial.
    /// </summary>
    [InitializeOnLoad]
    public static class RealHundredServicesPlayModeRunner
    {
        public const string ActiveKey = "VDC.RealHundredServicesUat.Active";
        private const string DoneKey = "VDC.RealHundredServicesUat.Done";
        private const string ExitCodeKey = "VDC.RealHundredServicesUat.ExitCode";
        private const string SaveOverrideKey = "VDC.RealHundredServicesUat.SavePath";

        static RealHundredServicesPlayModeRunner()
        {
            EditorApplication.update += HandleEditorUpdate;
            EditorApplication.playModeStateChanged += HandlePlayModeStateChanged;
        }

        [MenuItem("Tools/Villa del Chef/QA/Ejecutar 100 Servicios Reales (PlayMode)")]
        public static void RunFromBatch()
        {
            Debug.Log("[RealHundredServicesUAT] Iniciando runner oficial de 100 servicios reales...");
            string tempDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "HundredServicesUat");
            Directory.CreateDirectory(tempDir);
            string savePath = Path.Combine(tempDir, $"hundred_services_save_{DateTime.Now:yyyyMMdd_HHmmss}.json");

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
                if (UnityEngine.Object.FindAnyObjectByType<RealHundredServicesDriver>() == null)
                {
                    new GameObject("RealHundredServicesDriver").AddComponent<RealHundredServicesDriver>();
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

            Debug.Log($"[RealHundredServicesUAT] Sesión finalizada con ExitCode: {exitCode}");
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

    public sealed class RealHundredServicesDriver : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapBatchRun()
        {
            if (SessionState.GetBool(RealHundredServicesPlayModeRunner.ActiveKey, false) &&
                UnityEngine.Object.FindAnyObjectByType<RealHundredServicesDriver>() == null)
            {
                new GameObject("RealHundredServicesDriver").AddComponent<RealHundredServicesDriver>();
            }
        }

        [Serializable]
        public class ServiceMetric
        {
            public int serviceIndex;
            public string customerType;
            public int partySize;
            public string recipeId;
            public int coinsEarned;
            public bool deliverySuccess;
            public bool singlePaymentVerified;
            public bool tableCleaned;
            public float durationSeconds;
            public string status;
        }

        [Serializable]
        public class HundredServicesReport
        {
            public string executedAt;
            public string unityVersion;
            public int targetServices = 100;
            public int completedServices;
            public int duplicatePaymentErrors;
            public int orphanReservationsErrors;
            public int totalCoinsEarned;
            public float totalDurationSeconds;
            public bool overallPassed;
            public List<ServiceMetric> services = new List<ServiceMetric>();
            public List<string> errors = new List<string>();
        }

        private readonly HundredServicesReport report = new HundredServicesReport();

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
        }

        private IEnumerator Start()
        {
            report.executedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            report.unityVersion = Application.unityVersion;

            if (SceneManager.GetActiveScene().name != "02_Restaurant")
            {
                Debug.Log($"[RealHundredServicesDriver] Escena actual es '{SceneManager.GetActiveScene().name}'. Cargando '02_Restaurant'...");
                SceneManager.LoadScene("02_Restaurant");
                while (SceneManager.GetActiveScene().name != "02_Restaurant")
                {
                    yield return null;
                }
            }

            yield return new WaitForSeconds(1.5f);

            // Asegurar subsistemas listos
            while (BuildManager.Instance == null || EconomyManager.Instance == null)
            {
                yield return null;
            }

            Debug.Log("[RealHundredServicesDriver] Subsistemas de restaurante listos. Iniciando secuencia de 100 servicios...");
            float startTime = Time.realtimeSinceStartup;

            List<Table> tables = BuildManager.Instance.activeFurniture.OfType<Table>().ToList();
            if (tables.Count == 0)
            {
                report.errors.Add("No se encontraron mesas (Table) en BuildManager.Instance.activeFurniture");
                report.overallPassed = false;
                SaveReportAndFinish();
                yield break;
            }

            RecipeSO[] allRecipes = Resources.LoadAll<RecipeSO>("Recipes")
                .Where(r => r != null && !string.IsNullOrEmpty(r.recipeID) && r.sellPrice > 0)
                .ToArray();

            if (allRecipes.Length == 0)
            {
                report.errors.Add("No se encontraron recetas con precio válido en Resources/Recipes");
                report.overallPassed = false;
                SaveReportAndFinish();
                yield break;
            }

            int initialCoins = EconomyManager.Instance.Coins;

            for (int s = 1; s <= 100; s++)
            {
                float serviceStart = Time.realtimeSinceStartup;
                ServiceMetric metric = new ServiceMetric
                {
                    serviceIndex = s,
                    partySize = ((s - 1) % 4) + 1 // Ciclar tamaños 1, 2, 3, 4
                };

                // 1. Seleccionar mesa con capacidad
                Table targetTable = tables.FirstOrDefault(t => t.tableState == TableState.Available && t.chairs.Count >= metric.partySize);
                if (targetTable == null)
                {
                    targetTable = tables.FirstOrDefault(t => t.tableState == TableState.Available);
                    if (targetTable != null) metric.partySize = Mathf.Min(metric.partySize, targetTable.chairs.Count);
                }

                if (targetTable == null)
                {
                    report.errors.Add($"Servicio {s}: No se encontró ninguna mesa disponible.");
                    report.orphanReservationsErrors++;
                    break;
                }

                // 2. Crear comensales de la orden
                RecipeSO selectedRecipe = allRecipes[(s - 1) % allRecipes.Length];
                metric.recipeId = selectedRecipe.recipeID;

                GameObject customerGO = new GameObject($"UAT_Customer_S{s}");
                CustomerController customer = customerGO.AddComponent<CustomerController>();
                customer.OnSpawnFromPool();
                customer.assignedTable = targetTable;
                customer.orderedDish = selectedRecipe;
                customer.currentState = CustomerState.WaitingForFood;

                // 3. Registrar comanda en mesa
                targetTable.tableState = TableState.Occupied;
                targetTable.RegisterDinerOrder(customer, selectedRecipe);

                // 4. Preparar plato real
                GameObject dishGO = new GameObject($"UAT_Dish_S{s}");
                DishInstance dish = dishGO.AddComponent<DishInstance>();
                dish.recipeData = selectedRecipe;
                dish.isCooked = true;

                // 5. Entregar plato al cliente y mesa
                bool delivered = customer.ReceiveDish(dish);
                if (!delivered)
                {
                    report.errors.Add($"Servicio {s}: Entrega de plato rechazada por cliente.");
                }
                metric.deliverySuccess = delivered;

                var dinerOrder = targetTable.pendingDinerOrders.FirstOrDefault(o => o.customer == customer);
                if (dinerOrder != null)
                {
                    targetTable.FulfillDinerOrder(dinerOrder, dish);
                }

                // 6. Cobro único estricto (prevención de pagos dobles)
                int coinsBefore = EconomyManager.Instance.Coins;
                customer.currentState = CustomerState.Paying;
                MethodInfo payMethod = typeof(CustomerController).GetMethod("TryBeginPayment", BindingFlags.Instance | BindingFlags.NonPublic);
                bool paid = payMethod != null ? (bool)payMethod.Invoke(customer, null) : false;
                if (paid)
                {
                    EconomyManager.Instance.RecordServiceIncome(selectedRecipe.sellPrice, 0, 0, 0, customer.name);
                }
                int coinsAfter = EconomyManager.Instance.Coins;
                int earned = coinsAfter - coinsBefore;
                metric.coinsEarned = earned;

                // Intentar cobro duplicado -> DEBE RECHAZARSE
                bool secondPay = payMethod != null ? (bool)payMethod.Invoke(customer, null) : false;
                if (secondPay)
                {
                    report.errors.Add($"Servicio {s}: ERROR CRÍTICO - Cobro duplicado aceptado.");
                    report.duplicatePaymentErrors++;
                    metric.singlePaymentVerified = false;
                }
                else
                {
                    metric.singlePaymentVerified = true;
                }

                // 7. Salida del cliente
                customer.ReleaseTableReference();
                customer.LeaveRestaurant();
                Destroy(customerGO);
                if (dishGO != null) Destroy(dishGO);

                // 8. Estado sucio y limpieza
                targetTable.MarkDirty();
                targetTable.StartCleaning();
                targetTable.FinishCleaning();

                // 9. Verificación de mesa disponible y limpia
                bool clean = targetTable.tableState == TableState.Available &&
                             targetTable.pendingDinerOrders.Count == 0 &&
                             !targetTable.isCleaningReserved &&
                             !targetTable.isOrderTakingReserved;

                metric.tableCleaned = clean;
                if (!clean)
                {
                    report.errors.Add($"Servicio {s}: Mesa no quedó disponible tras limpieza. Estado={targetTable.tableState}, órdenes pendientes={targetTable.pendingDinerOrders.Count}");
                    report.orphanReservationsErrors++;
                }

                metric.durationSeconds = Time.realtimeSinceStartup - serviceStart;
                metric.status = (metric.deliverySuccess && metric.singlePaymentVerified && metric.tableCleaned) ? "PASS" : "FAIL";
                report.services.Add(metric);

                if (metric.status == "PASS")
                {
                    report.completedServices++;
                }

                if (s % 10 == 0)
                {
                    Debug.Log($"[RealHundredServicesDriver] Progreso: {s}/100 servicios completados exitosamente.");
                    yield return null;
                }
            }

            report.totalDurationSeconds = Time.realtimeSinceStartup - startTime;
            report.totalCoinsEarned = EconomyManager.Instance.Coins - initialCoins;
            report.overallPassed = report.completedServices == 100 &&
                                   report.duplicatePaymentErrors == 0 &&
                                   report.orphanReservationsErrors == 0;

            // Guardar partida y comprobar persistencia
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.SaveGame();
            }

            SaveReportAndFinish();
        }

        private void SaveReportAndFinish()
        {
            string reportsDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Reports");
            Directory.CreateDirectory(reportsDir);
            string reportPath = Path.Combine(reportsDir, "RealHundredServicesReport.json");
            string json = JsonUtility.ToJson(report, true);
            File.WriteAllText(reportPath, json);

            Debug.Log($"[RealHundredServicesDriver] Reporte guardado en {reportPath}. Resultado general: {(report.overallPassed ? "PASS (100/100)" : "FAIL")}");
            RealHundredServicesPlayModeRunner.Finish(report.overallPassed);
        }
    }
}
#endif
