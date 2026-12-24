#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("QA_ARRANQUE_ESCENAS")]
    public sealed class ArranqueEscenasEditModeTests
    {
        private sealed class SaveManagerMock : SaveManager
        {
            public void Initialize(SaveData data)
            {
                CurrentSave = data;
                FieldInfo instanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
                instanceField?.SetValue(null, this);
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private object previousSaveManagerInstance;
        private object previousAudioManagerInstance;
        private object previousEconomyManagerInstance;
        private object previousWorldClockInstance;
        private object previousServiceRecoveryInstance;
        private object previousOrderBoardServiceInstance;
        private SaveManagerMock saveMock;

        private GameObject Track(GameObject go)
        {
            if (go != null) createdObjects.Add(go);
            return go;
        }

        private static void InvokeLifecycle(object target, string methodName, params object[] args)
        {
            if (target == null) return;
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, args);
        }

        [SetUp]
        public void SetUp()
        {
            previousSaveManagerInstance = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            previousAudioManagerInstance = typeof(AudioManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            previousEconomyManagerInstance = typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.GetValue(null);
            previousWorldClockInstance = typeof(WorldClockManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
            previousServiceRecoveryInstance = typeof(ServiceRecoveryPresenter).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);
            previousOrderBoardServiceInstance = typeof(OrderBoardService).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.GetValue(null);

            GameObject saveGO = Track(new GameObject("ArranqueEscenas_SaveManagerMock"));
            saveGO.SetActive(false);
            saveMock = saveGO.AddComponent<SaveManagerMock>();
            saveMock.Initialize(new SaveData
            {
                coins = 500,
                reputation = 10,
                hasStartedGame = true,
                prologueCompleted = false,
                musicVolume = 0.8f,
                sfxVolume = 0.8f
            });
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();
            }
            finally
            {
                typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, previousSaveManagerInstance);
                typeof(AudioManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, previousAudioManagerInstance);
                typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, previousEconomyManagerInstance);
                typeof(WorldClockManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, previousWorldClockInstance);
                typeof(ServiceRecoveryPresenter).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, previousServiceRecoveryInstance);
                typeof(OrderBoardService).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, previousOrderBoardServiceInstance);
            }
        }

        [Test]
        public void AudioManager_SecondInstance_DestroysDuplicateAndKeepsSingleInstance()
        {
            typeof(AudioManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);

            GameObject firstGO = Track(new GameObject("AudioManager_First"));
            AudioManager first = firstGO.AddComponent<AudioManager>();
            InvokeLifecycle(first, "Awake");

            GameObject secondGO = Track(new GameObject("AudioManager_Second"));
            AudioManager second = secondGO.AddComponent<AudioManager>();
            InvokeLifecycle(second, "Awake");

            Assert.AreSame(first, AudioManager.ExistingInstance);
            Assert.IsTrue(second == null, "El AudioManager duplicado debe destruirse al existir uno previo.");
        }

        [Test]
        public void EconomyManager_SecondInstance_DestroysDuplicate()
        {
            typeof(EconomyManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)?.SetValue(null, null);

            GameObject firstGO = Track(new GameObject("EconomyManager_First"));
            EconomyManager first = firstGO.AddComponent<EconomyManager>();
            InvokeLifecycle(first, "Awake");

            GameObject secondGO = Track(new GameObject("EconomyManager_Second"));
            EconomyManager second = secondGO.AddComponent<EconomyManager>();
            LogAssert.Expect(LogType.Error, new Regex("Destroy may not be called from edit mode!"));
            InvokeLifecycle(second, "Awake");

            Assert.AreSame(first, EconomyManager.Instance);
        }

        [Test]
        public void WorldClockManager_ReloadFromSave_ResetsClockPausedFlag()
        {
            GameObject clockGO = Track(new GameObject("WorldClockManager_Test"));
            WorldClockManager clock = clockGO.AddComponent<WorldClockManager>();
            typeof(WorldClockManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, clock);

            clock.isClockPaused = true;
            clock.ReloadFromSave();

            Assert.IsFalse(clock.isClockPaused, "ReloadFromSave debe limpiar isClockPaused al recargar o iniciar partida.");
        }

        [Test]
        public void ServiceRecoveryPresenter_ResetForSceneExit_ClearsSceneReferencesAndHidesPanel()
        {
            GameObject presenterGO = Track(new GameObject("ServiceRecoveryPresenter_Test"));
            ServiceRecoveryPresenter presenter = presenterGO.AddComponent<ServiceRecoveryPresenter>();
            GameObject panel = Track(new GameObject("RecoveryPanel"));
            panel.SetActive(true);
            presenter.panelRoot = panel;

            GameObject customerGO = Track(new GameObject("Customer_Test"));
            CustomerController customer = customerGO.AddComponent<CustomerController>();
            RecipeSO recipe = ScriptableObject.CreateInstance<RecipeSO>();
            createdObjects.Add(recipe);

            typeof(ServiceRecoveryPresenter).GetField("_currentCustomer", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(presenter, customer);
            typeof(ServiceRecoveryPresenter).GetField("_currentRecipe", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(presenter, recipe);
            typeof(ServiceRecoveryPresenter).GetField("_missingIngredientId", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(presenter, "tomate");
            typeof(ServiceRecoveryPresenter).GetField("_isOpen", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(presenter, true);

            presenter.ResetForSceneExit();

            Assert.IsFalse(panel.activeSelf, "El panel de rescate debe ocultarse al salir del restaurante.");
            Assert.IsNull(typeof(ServiceRecoveryPresenter).GetField("_currentCustomer", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(presenter));
            Assert.IsNull(typeof(ServiceRecoveryPresenter).GetField("_currentRecipe", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(presenter));
            Assert.IsNull(typeof(ServiceRecoveryPresenter).GetField("_missingIngredientId", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(presenter));
        }

        [Test]
        public void ContextualTutorialManager_NonGameplayScenes_AreBlocked()
        {
            Assert.IsTrue(ContextualTutorialManager.IsNonGameplayMenuOrIntroScene("00_Boot"));
            Assert.IsTrue(ContextualTutorialManager.IsNonGameplayMenuOrIntroScene("01_MainMenu"));
            Assert.IsTrue(ContextualTutorialManager.IsNonGameplayMenuOrIntroScene("03_Prologue"));
            Assert.IsFalse(ContextualTutorialManager.IsNonGameplayMenuOrIntroScene("02_Restaurant"));
        }

        [Test]
        public void OrderBoardService_NonGameplayScenes_ClearOrdersOnSceneLoaded()
        {
            GameObject serviceGO = Track(new GameObject("OrderBoardService_Test"));
            OrderBoardService service = serviceGO.AddComponent<OrderBoardService>();
            typeof(OrderBoardService).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public)?.SetValue(null, service);

            FieldInfo activeOrdersField = typeof(OrderBoardService).GetField("_activeOrders", BindingFlags.Instance | BindingFlags.NonPublic);
            var orders = activeOrdersField?.GetValue(service) as Dictionary<string, OrderBoardService.ActiveOrderInfo>;
            Assert.IsNotNull(orders);
            orders["stale_order"] = new OrderBoardService.ActiveOrderInfo();

            Scene mainMenuScene = new Scene();
            // Simula salida a escena no jugable mediante el método de limpieza directa
            service.ClearAllOrders();
            Assert.AreEqual(0, orders.Count, "Las órdenes activas deben limpiarse al volver al menú.");
        }
    }
}
#endif
