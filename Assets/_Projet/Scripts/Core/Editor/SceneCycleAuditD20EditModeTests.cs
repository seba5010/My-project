#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// D20: Tests EditMode de auditoría del ciclo entre escenas
    /// (02_Restaurant <-> 05_Vicuna <-> 04_ShopInterior) con managers persistentes.
    /// </summary>
    [TestFixture]
    [Category("VDC_D20_SCENE_CYCLE")]
    public class SceneCycleAuditD20EditModeTests
    {
        private readonly List<GameObject> _createdObjects = new List<GameObject>();
        private string _tempSavePath;
        private string _previousScenePath;

        private sealed class DummyDestroyedListener : MonoBehaviour
        {
            public int calls;
            public void OnCoins(int amount, CoinSource source) => calls++;
            public void OnWorkers() => calls++;
            public void OnOrders() => calls++;
        }

        [SetUp]
        public void SetUp()
        {
            _previousScenePath = SceneManager.GetActiveScene().path;
            _tempSavePath = Path.Combine(Path.GetTempPath(), $"vdc_d20_test_{Guid.NewGuid():N}.json");
            SaveManager.SetSaveFilePathForTests(_tempSavePath);
            ShopTransitionManager.ResetTransitionStateForTests();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();

            // Limpiar host persistente de radio si fue creado durante el test
            GameObject radioHost = GameObject.Find(CustomRadioManager.PersistentHostName);
            if (radioHost != null)
            {
                UnityEngine.Object.DestroyImmediate(radioHost);
            }

            ShopTransitionManager.ResetTransitionStateForTests();
            SaveManager.ClearSaveFilePathForTests();
            TryDeleteFile(_tempSavePath);
            TryDeleteFile(_tempSavePath + ".bak");
            TryDeleteFile(_tempSavePath + ".tmp");

            if (!string.IsNullOrEmpty(_previousScenePath) && _previousScenePath.StartsWith("Assets/") && File.Exists(_previousScenePath))
            {
                EditorSceneManager.OpenScene(_previousScenePath, OpenSceneMode.Single);
            }
        }

        private GameObject Track(GameObject go)
        {
            if (go != null) _createdObjects.Add(go);
            return go;
        }

        private static void TryDeleteFile(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path) && File.Exists(path)) File.Delete(path);
            }
            catch
            {
                // Ignorar limpieza de archivos temporales en tests
            }
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            if (target == null) return;
            MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(mi, $"{target.GetType().Name}.{methodName} not found");
            mi.Invoke(target, null);
        }

        [Test]
        public void D20_01_SaveManager_NonRestaurantScenes_PreserveRestaurantSaveCollections()
        {
            Assert.IsTrue(SaveManager.IsNonRestaurantGameplayScene(ShopTransitionManager.CitySceneName),
                "05_Vicuna debe reconocerse como escena fuera del restaurante.");
            Assert.IsTrue(SaveManager.IsNonRestaurantGameplayScene(ShopTransitionManager.ShopInteriorSceneName),
                "04_ShopInterior debe reconocerse como escena fuera del restaurante.");
            Assert.IsFalse(SaveManager.IsNonRestaurantGameplayScene(ShopTransitionManager.RestaurantSceneName),
                "02_Restaurant debe permitir captura completa de estado de cocina/mesas.");
            Assert.IsFalse(SaveManager.IsNonRestaurantGameplayScene(string.Empty),
                "Escena vacía (tests EditMode) no debe bloquear serialización.");

            // Abrir 05_Vicuna si existe en disco para verificar protección real en SaveGame()
            const string cityScenePath = "Assets/_Projet/Scenes/05_Vicuna.unity";
            const string shopScenePath = "Assets/_Projet/Scenes/04_ShopInterior.unity";
            string targetNonRestaurantPath = File.Exists(cityScenePath) ? cityScenePath
                : (File.Exists(shopScenePath) ? shopScenePath : null);

            if (targetNonRestaurantPath != null)
            {
                EditorSceneManager.OpenScene(targetNonRestaurantPath, OpenSceneMode.Single);

                var data = new SaveData
                {
                    hasStartedGame = true,
                    tableServings = new List<TableServingSaveEntry>
                    {
                        new TableServingSaveEntry { gridX = 10, gridY = 8, slots = new List<TableSlotSaveEntry> { new TableSlotSaveEntry { recipeID = "rec_completo_italiano" } } }
                    },
                    surfaceSlotHosts = new List<SurfaceSlotHostSaveEntry>
                    {
                        new SurfaceSlotHostSaveEntry { hostInstanceID = "host_1", slots = new List<SurfaceSlotItemSaveEntry> { new SurfaceSlotItemSaveEntry { slotId = "Slot_0", itemID = "ing_palta" } } }
                    },
                    craftingStations = new List<CraftingStationSaveEntry>
                    {
                        new CraftingStationSaveEntry { stationID = "craft_station_0", currentCraftID = "craft_pan" }
                    }
                };

                Table.PopulateAllTablesSaveData(data);
                FurnitureSocketHost.PopulateAllSurfaceSlotsSaveData(data);

                GameObject craftGO = Track(new GameObject("D20_CraftingManager_Test"));
                CraftingManager craftMgr = craftGO.AddComponent<CraftingManager>();
                craftMgr.PopulateSaveData(data);

                Assert.AreEqual(1, data.tableServings.Count, "Guardar en ciudad/tienda no debe borrar tableServings.");
                Assert.AreEqual(1, data.surfaceSlotHosts.Count, "Guardar en ciudad/tienda no debe borrar surfaceSlotHosts.");
                Assert.AreEqual(1, data.craftingStations.Count, "Guardar en ciudad/tienda no debe borrar craftingStations.");
            }
        }

        [Test]
        public void D20_03_CustomerManager_ReleaseAllActiveCustomersToPool_PreventsCityGhosts()
        {
            GameObject poolGO = Track(new GameObject("D20_ObjectPool"));
            ObjectPoolManager pool = poolGO.AddComponent<ObjectPoolManager>();
            InvokeLifecycle(pool, "Awake");

            GameObject cmGO = Track(new GameObject("D20_CustomerManager"));
            CustomerManager cm = cmGO.AddComponent<CustomerManager>();
            InvokeLifecycle(cm, "Awake");

            GameObject customerPrefab = Track(new GameObject("D20_CustomerPrefab"));
            customerPrefab.AddComponent<CustomerController>();
            customerPrefab.SetActive(false);

            GameObject spawned = pool.Spawn("Customers", Vector3.zero, Quaternion.identity, customerPrefab);
            Assert.IsNotNull(spawned);
            Assert.IsTrue(spawned.activeSelf);

            CustomerController ctrl = spawned.GetComponent<CustomerController>();
            cm.activeCustomers.Add(ctrl);
            Assert.AreEqual(1, cm.ActiveCustomerCount);

            cm.ReleaseAllActiveCustomersToPool();

            Assert.AreEqual(0, cm.activeCustomers.Count, "activeCustomers debe vaciarse al salir de 02_Restaurant.");
            Assert.IsFalse(spawned.activeSelf, "El cliente devuelto al pool debe quedar desactivado (cero fantasmas en 05_Vicuna).");
            Assert.GreaterOrEqual(pool.GetAvailableCount("Customers"), 1, "El cliente debe reingresar al pool 'Customers'.");
        }

        [Test]
        public void D20_04_RadioElqui_EnsurePersistentInstance_SurvivesPhoneRebuildWithoutDuplication()
        {
            CustomRadioManager radio1 = CustomRadioManager.EnsurePersistentInstance();
            Assert.IsNotNull(radio1, "EnsurePersistentInstance debe crear CustomRadioManager.");
            InvokeLifecycle(radio1, "Awake");

            UnifiedMusicHub hub1 = radio1.GetComponent<UnifiedMusicHub>();
            Assert.IsNotNull(hub1, "El host persistente de Radio Elqui debe incluir UnifiedMusicHub.");
            InvokeLifecycle(hub1, "Awake");

            // Simular destrucción de un PhoneUIController efímero de escena y nueva llamada desde la siguiente escena
            GameObject fakePhone = Track(new GameObject("VillaPhone_Runtime_Test"));
            UnityEngine.Object.DestroyImmediate(fakePhone);

            CustomRadioManager radio2 = CustomRadioManager.EnsurePersistentInstance();
            Assert.AreSame(radio1, radio2, "Radio Elqui debe reutilizar la misma instancia persistente sin duplicarse.");
            Assert.AreSame(hub1, UnifiedMusicHub.Instance, "UnifiedMusicHub debe sobrevivir intacto entre escenas.");
        }

        [Test]
        public void D20_06_OrderBoardService_PurgeStaleOrders_RemovesDestroyedRefs_AndProtectsR34()
        {
            GameObject svcGO = Track(new GameObject("D20_OrderBoardService"));
            OrderBoardService svc = svcGO.AddComponent<OrderBoardService>();
            InvokeLifecycle(svc, "Awake");

            GameObject tableGO = Track(new GameObject("D20_TempTable"));
            Table table = tableGO.AddComponent<Table>();
            GameObject custGO = Track(new GameObject("D20_TempCustomer"));
            CustomerController customer = custGO.AddComponent<CustomerController>();

            // Inyectar una orden activa con referencias a objetos de escena
            FieldInfo ordersField = typeof(OrderBoardService).GetField("_activeOrders", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(ordersField);
            var ordersDict = (Dictionary<string, OrderBoardService.ActiveOrderInfo>)ordersField.GetValue(svc);
            ordersDict["stale_order_1"] = new OrderBoardService.ActiveOrderInfo
            {
                orderId = "stale_order_1",
                table = table,
                customer = customer,
                state = OrderBoardService.OrderState.Pending
            };

            // Simular descarga de escena destruyendo Table y CustomerController
            UnityEngine.Object.DestroyImmediate(tableGO);
            UnityEngine.Object.DestroyImmediate(custGO);

            // Registrar un suscriptor destruido + uno que lanza excepción + uno sano (R34)
            GameObject deadListenerGO = new GameObject("D20_DeadListener");
            DummyDestroyedListener deadListener = deadListenerGO.AddComponent<DummyDestroyedListener>();
            Action throwingHandler = () => throw new InvalidOperationException("Fallo simulado D20");
            int validCalls = 0;
            Action validHandler = () => validCalls++;

            OrderBoardService.OnOrdersChanged += deadListener.OnOrders;
            OrderBoardService.OnOrdersChanged += throwingHandler;
            OrderBoardService.OnOrdersChanged += validHandler;
            UnityEngine.Object.DestroyImmediate(deadListenerGO);

            try
            {
                int purged = svc.PurgeStaleOrders();
                Assert.AreEqual(1, purged, "PurgeStaleOrders debe eliminar la orden con Table/Customer destruidos.");
                Assert.AreEqual(0, ordersDict.Count, "No deben quedar órdenes huérfanas tras descargar la escena.");
                Assert.AreEqual(1, validCalls, "R34: Un suscriptor destruido o con excepción no debe impedir que el suscriptor válido reciba OnOrdersChanged.");
            }
            finally
            {
                OrderBoardService.OnOrdersChanged -= deadListener.OnOrders;
                OrderBoardService.OnOrdersChanged -= throwingHandler;
                OrderBoardService.OnOrdersChanged -= validHandler;
            }
        }

        [Test]
        public void D20_10_EconomyManager_And_WorkerManager_StaticEvents_RespectR34()
        {
            GameObject deadGO = new GameObject("D20_DeadEventTarget");
            DummyDestroyedListener dead = deadGO.AddComponent<DummyDestroyedListener>();

            int validCoinsCalls = 0;
            Action<int, CoinSource> validCoins = (_, __) => validCoinsCalls++;
            Action<int, CoinSource> badCoins = (_, __) => throw new Exception("Simulated coins error");

            int validWorkersCalls = 0;
            Action validWorkers = () => validWorkersCalls++;
            Action badWorkers = () => throw new Exception("Simulated workers error");

            EconomyManager.OnCoinsEarned += dead.OnCoins;
            EconomyManager.OnCoinsEarned += badCoins;
            EconomyManager.OnCoinsEarned += validCoins;

            WorkerManager.OnWorkersChanged += dead.OnWorkers;
            WorkerManager.OnWorkersChanged += badWorkers;
            WorkerManager.OnWorkersChanged += validWorkers;

            UnityEngine.Object.DestroyImmediate(deadGO);

            try
            {
                MethodInfo raiseCoins = typeof(EconomyManager).GetMethod("RaiseCoinsEarned", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.IsNotNull(raiseCoins);
                UnityEngine.TestTools.LogAssert.Expect(LogType.Exception, new System.Text.RegularExpressions.Regex("Simulated coins error"));
                Assert.DoesNotThrow(() => raiseCoins.Invoke(null, new object[] { 100, CoinSource.Venta }));
                Assert.AreEqual(1, validCoinsCalls, "EconomyManager.OnCoinsEarned debe omitir targets destruidos y aislar excepciones (R34).");

                MethodInfo raiseWorkers = typeof(WorkerManager).GetMethod("RaiseWorkersChanged", BindingFlags.Static | BindingFlags.NonPublic);
                Assert.IsNotNull(raiseWorkers);
                Assert.DoesNotThrow(() => raiseWorkers.Invoke(null, null));
                Assert.AreEqual(1, validWorkersCalls, "WorkerManager.OnWorkersChanged debe omitir targets destruidos y aislar excepciones (R34).");
            }
            finally
            {
                EconomyManager.OnCoinsEarned -= dead.OnCoins;
                EconomyManager.OnCoinsEarned -= badCoins;
                EconomyManager.OnCoinsEarned -= validCoins;

                WorkerManager.OnWorkersChanged -= dead.OnWorkers;
                WorkerManager.OnWorkersChanged -= badWorkers;
                WorkerManager.OnWorkersChanged -= validWorkers;
            }
        }

        [Test]
        public void D20_07_AudioManager_OnDestroy_CleansSingletonAndEventSubscriptions()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var audioInstanceField = typeof(AudioManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(audioInstanceField, "AudioManager._instance not found");
            audioInstanceField.SetValue(null, null);

            GameObject audioGO = Track(new GameObject("D20_AudioManager"));
            AudioManager audio = audioGO.AddComponent<AudioManager>();
            InvokeLifecycle(audio, "Awake");
            InvokeLifecycle(audio, "RegisterEvents");

            Assert.AreSame(audio, AudioManager.ExistingInstance);

            InvokeLifecycle(audio, "OnDestroy");
            UnityEngine.Object.DestroyImmediate(audioGO);

            Assert.IsNull(AudioManager.ExistingInstance, "AudioManager.OnDestroy debe limpiar _instance.");
            Assert.DoesNotThrow(() => GameEvents.TriggerCoinsChanged(500),
                "Disparar GameEvents tras destruir AudioManager no debe fallar ni mantener lambdas huérfanas.");
        }

        [Test]
        public void D20_05_RestaurantBootstrap_ConsumesPendingSpawnPositionOnce()
        {
            Vector3 expectedShopReturn = new Vector3(6.0f, 19.2f, 0f);
            ShopTransitionManager.PrepareTransitionToCity(expectedShopReturn);

            GameObject player = Track(new GameObject("PlayerAvatar_Chef"));
            player.transform.position = Vector3.zero;

            bool firstRestored = RestaurantBootstrap.RestorePlayerExteriorPosition(player);
            Assert.IsTrue(firstRestored, "La primera llamada debe restaurar la posición de retorno pendiente.");
            Assert.AreEqual(expectedShopReturn, player.transform.position, "El jugador debe quedar exactamente en la posición exterior guardada.");
            Assert.IsFalse(ShopTransitionManager.HasReturnPosition, "La posición pendiente debe consumirse una sola vez.");
        }
    }
}
#endif
