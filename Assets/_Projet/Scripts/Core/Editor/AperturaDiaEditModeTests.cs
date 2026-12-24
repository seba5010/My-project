#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("QA_APERTURA_DIA")]
    public sealed class AperturaDiaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;
            public int SaveCalls { get; private set; }

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }

            public override bool SaveGame()
            {
                SaveCalls++;
                isSaveDirty = false;
                return true;
            }
        }

        private const BindingFlags InstanceMembers = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags StaticMembers = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly Stack<Action> restoreActions = new Stack<Action>();
        private readonly List<UnityEngine.Object> createdAssets = new List<UnityEngine.Object>();
        private GameObject root;
        private MockSaveManager mockSave;
        private float originalTimeScale;

        [SetUp]
        public void SetUp()
        {
            originalTimeScale = Time.timeScale;
            Time.timeScale = 1f;
            root = new GameObject(nameof(AperturaDiaEditModeTests));

            var saveGo = new GameObject("MockSaveManager");
            saveGo.transform.SetParent(root.transform, false);
            saveGo.SetActive(false);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            BindStatic<SaveManager>(mockSave, "_instance");
        }

        [TearDown]
        public void TearDown()
        {
            const int maxRestoreIterations = 50;
            for (int iter = 0; iter < maxRestoreIterations && restoreActions.Count > 0; iter++)
            {
                restoreActions.Pop()?.Invoke();
            }
            if (restoreActions.Count > 0)
            {
                Assert.Fail($"TearDown de AperturaDiaEditModeTests excedió el máximo de {maxRestoreIterations} iteraciones (restantes: {restoreActions.Count}).");
            }

            for (int i = 0; i < createdAssets.Count; i++)
            {
                if (createdAssets[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdAssets[i]);
                }
            }
            createdAssets.Clear();

            if (root != null)
            {
                UnityEngine.Object.DestroyImmediate(root);
                root = null;
            }

            Time.timeScale = originalTimeScale > 0f ? originalTimeScale : 1f;
        }

        private T CreateComponent<T>(string name = null) where T : Component
        {
            var go = new GameObject(name ?? typeof(T).Name);
            go.transform.SetParent(root.transform, false);
            return go.AddComponent<T>();
        }

        private void BindStatic<T>(T value, string fieldName = null)
        {
            FieldInfo field = null;
            if (!string.IsNullOrEmpty(fieldName))
            {
                field = typeof(T).GetField(fieldName, StaticMembers);
            }
            else
            {
                string[] candidateNames = { "<Instance>k__BackingField", "_instance", "instance" };
                for (int i = 0; i < candidateNames.Length; i++)
                {
                    field = typeof(T).GetField(candidateNames[i], StaticMembers);
                    if (field != null) break;
                }

                if (field == null)
                {
                    field = Array.Find(typeof(T).GetFields(StaticMembers), f => f.FieldType == typeof(T));
                }
            }

            Assert.IsNotNull(field, $"{typeof(T).Name}.{fieldName ?? "<static instance>"} no encontrado.");
            object previous = field.GetValue(null);
            restoreActions.Push(() => field.SetValue(null, previous));
            field.SetValue(null, value);
        }

        private static object GetMember(object target, string name)
        {
            var type = target.GetType();
            var prop = type.GetProperty(name, InstanceMembers);
            if (prop != null) return prop.GetValue(target);
            var field = type.GetField(name, InstanceMembers);
            Assert.IsNotNull(field, $"{type.Name}.{name} no encontrado.");
            return field.GetValue(target);
        }

        private static void SetMember(object target, string name, object value)
        {
            var type = target.GetType();
            var prop = type.GetProperty(name, InstanceMembers);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(target, value);
                return;
            }
            var field = type.GetField(name, InstanceMembers);
            Assert.IsNotNull(field, $"{type.Name}.{name} no encontrado.");
            field.SetValue(target, value);
        }

        private static object InvokeMethod(object target, string name, params object[] args)
        {
            var method = target.GetType().GetMethod(name, InstanceMembers);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{name} no encontrado.");
            return method.Invoke(target, args);
        }

        [Test]
        public void OpenRestaurant_DoesNotOpenTwice_AndEmitsSingleTransition()
        {
            BindStatic<CustomerManager>(null);
            BindStatic<AudioManager>(null, "_instance");
            var operating = CreateComponent<RestaurantOperatingManager>();
            BindStatic(operating);

            int stateChangedCount = 0;
            var phases = new List<RestaurantOperatingState>();
            operating.OnOperatingStateChanged += _ => stateChangedCount++;
            operating.OnOperatingPhaseChanged += p => phases.Add(p);

            operating.OpenRestaurant();
            operating.OpenRestaurant();

            Assert.IsTrue(operating.IsOpen);
            Assert.AreEqual(RestaurantOperatingState.Open, operating.State);
            Assert.IsTrue(mockSave.CurrentSave.restaurantOpen);
            Assert.AreEqual(1, stateChangedCount, "Abrir dos veces no debe emitir OnOperatingStateChanged dos veces.");
            CollectionAssert.AreEqual(
                new[] { RestaurantOperatingState.Opening, RestaurantOperatingState.Open },
                phases);
        }

        [Test]
        public void CloseRestaurant_WithActiveCustomer_EntersClosing_ThenClosedWhenCustomerLeaves()
        {
            BindStatic<AudioManager>(null, "_instance");
            var customers = CreateComponent<CustomerManager>();
            BindStatic(customers);
            var operating = CreateComponent<RestaurantOperatingManager>();
            BindStatic(operating);

            var diner = CreateComponent<CustomerController>("Diner");
            customers.activeCustomers.Add(diner);

            operating.OpenRestaurant();
            operating.CloseRestaurant();

            Assert.IsFalse(operating.IsOpen);
            Assert.AreEqual(RestaurantOperatingState.Closing, operating.State);
            Assert.IsFalse(mockSave.CurrentSave.restaurantOpen);

            customers.activeCustomers.Clear();
            InvokeMethod(operating, "CompleteCloseIfEmpty");

            Assert.AreEqual(RestaurantOperatingState.Closed, operating.State);
        }

        [Test]
        public void HUDButton_ReflectsOperatingState_AfterLoadAndToggle()
        {
            BindStatic<AudioManager>(null, "_instance");
            var customers = CreateComponent<CustomerManager>();
            BindStatic(customers);
            var operating = CreateComponent<RestaurantOperatingManager>();
            BindStatic(operating);

            mockSave.CurrentSave.restaurantOpen = false;
            InvokeMethod(operating, "Start");

            var hud = CreateComponent<HUDController>();
            var btnGo = new GameObject("OpenCloseBtn");
            btnGo.transform.SetParent(root.transform, false);
            var img = btnGo.AddComponent<Image>();
            var btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = img;
            var labelGo = new GameObject("Label");
            labelGo.transform.SetParent(btnGo.transform, false);
            var label = labelGo.AddComponent<Text>();

            hud.openCloseButton = btn;
            hud.openCloseText = label;

            InvokeMethod(hud, "BindOperatingManager", operating);
            Assert.AreEqual("CERRADO", label.text);

            InvokeMethod(hud, "OnOpenCloseClicked");
            Assert.AreEqual(RestaurantOperatingState.Open, operating.State);
            Assert.AreEqual("ABIERTO", label.text);

            var diner = CreateComponent<CustomerController>("DinerHUD");
            customers.activeCustomers.Add(diner);
            InvokeMethod(hud, "OnOpenCloseClicked");
            Assert.AreEqual(RestaurantOperatingState.Closing, operating.State);
            Assert.AreEqual("CERRANDO", label.text);
        }

        [Test]
        public void WorldClockManager_ShouldTickClock_FalseWhenPausedOrZeroTimeScale()
        {
            var clock = CreateComponent<WorldClockManager>();
            BindStatic(clock);

            Assert.IsTrue(clock.ShouldTickClock());

            clock.isClockPaused = true;
            Assert.IsFalse(clock.ShouldTickClock(), "No debe avanzar cuando isClockPaused es true.");
            clock.isClockPaused = false;

            Time.timeScale = 0f;
            Assert.IsFalse(clock.ShouldTickClock(), "No debe avanzar cuando Time.timeScale es 0.");
            Time.timeScale = 1f;

            var pause = CreateComponent<PauseMenuUI>();
            BindStatic(pause, "instance");
            SetMember(pause, "isPaused", true);
            Assert.IsFalse(clock.ShouldTickClock(), "No debe avanzar cuando PauseMenuUI.IsPaused es true.");
            SetMember(pause, "isPaused", false);

            Assert.IsTrue(clock.ShouldTickClock());
        }

        [Test]
        public void WorldClockManager_AdvanceGameMinute_ChangesDayOnceAtMidnight()
        {
            BindStatic<RecipeManager>(null);
            var clock = CreateComponent<WorldClockManager>();
            BindStatic(clock);

            SetMember(clock, "currentDay", 1);
            SetMember(clock, "currentMinutesOfDay", 1439);

            var newDays = new List<int>();
            Action<int> onNewDay = d => newDays.Add(d);
            GameEvents.OnNewDay += onNewDay;
            restoreActions.Push(() => GameEvents.OnNewDay -= onNewDay);

            clock.AdvanceGameMinute();

            Assert.AreEqual(2, clock.DayOfPlaythrough);
            Assert.AreEqual(0, clock.CurrentMinutesOfDay);
            CollectionAssert.AreEqual(new[] { 2 }, newDays, "El cambio de día debe disparar OnNewDay una sola vez.");
        }

        [Test]
        public void WorldClockManager_ReloadFromSave_UpdatesClockAndClearsStaleSpecials()
        {
            var clock = CreateComponent<WorldClockManager>();
            BindStatic(clock);

            SetMember(clock, "currentDay", 5);
            SetMember(clock, "currentMinutesOfDay", 1320);
            clock.dailyMenuSpecials = new List<string> { "rec_cazuela" };

            mockSave.CurrentSave.gameDay = 2;
            mockSave.CurrentSave.currentDay = 2;
            mockSave.CurrentSave.gameTimeMinutes = 615;
            mockSave.CurrentSave.worldClockInitialized = true;
            mockSave.CurrentSave.dailyMenuSpecialRecipeIDs = new List<string>();

            clock.ReloadFromSave();

            Assert.AreEqual(2, clock.DayOfPlaythrough);
            Assert.AreEqual(10, clock.CurrentHour);
            Assert.AreEqual(15, clock.CurrentMinute);
            Assert.AreEqual(0, clock.dailyMenuSpecials.Count);
        }

        [Test]
        public void CustomerManager_CanAdmitCustomers_RespectsClosedStateAndLevel1And2Cap()
        {
            var build = CreateComponent<BuildManager>();
            BindStatic(build);
            var table = CreateComponent<Table>();
            var chair1 = CreateComponent<Chair>();
            var chair2 = CreateComponent<Chair>();
            var chair3 = CreateComponent<Chair>();
            table.chairs.AddRange(new[] { chair1, chair2, chair3 });
            build.activeFurniture.Add(table);

            var progression = CreateComponent<ProgressionManager>();
            BindStatic(progression);
            SetMember(progression, "currentLevel", 1);

            var operating = CreateComponent<RestaurantOperatingManager>();
            BindStatic(operating);
            var customers = CreateComponent<CustomerManager>();
            BindStatic(customers);

            Assert.IsFalse((bool)InvokeMethod(customers, "CanAdmitCustomers", 1), "Cerrado no debe admitir clientes.");

            operating.OpenRestaurant();
            Assert.IsTrue((bool)InvokeMethod(customers, "CanAdmitCustomers", 1));

            var c1 = CreateComponent<CustomerController>("C1");
            var c2 = CreateComponent<CustomerController>("C2");
            customers.activeCustomers.Add(c1);
            customers.activeCustomers.Add(c2);

            Assert.IsFalse((bool)InvokeMethod(customers, "CanAdmitCustomers", 1), "Nivel 1 tiene tope de 2 clientes.");

            SetMember(progression, "currentLevel", 2);
            Assert.IsFalse((bool)InvokeMethod(customers, "CanAdmitCustomers", 1), "Nivel 2 tiene tope de 2 clientes.");

            SetMember(progression, "currentLevel", 3);
            Assert.IsTrue((bool)InvokeMethod(customers, "CanAdmitCustomers", 1), "Nivel 3 permite hasta maxSimultaneousCustomers.");
        }

        [Test]
        public void QuestManager_OnNewDay_RefreshesDailyQuests()
        {
            BindStatic<RecipeManager>(null);
            BindStatic<DeliveryCounter>(null);
            BindStatic<ExpansionManager>(null);

            var clock = CreateComponent<WorldClockManager>();
            BindStatic(clock);
            SetMember(clock, "currentDay", 1);
            SetMember(clock, "currentMinutesOfDay", 1439);

            var questManager = CreateComponent<QuestManager>();
            BindStatic(questManager);

            for (int i = 0; i < 6; i++)
            {
                var q = ScriptableObject.CreateInstance<QuestSO>();
                q.questID = $"daily_test_{i}";
                q.title = $"Diaria {i}";
                q.category = QuestCategory.Diaria;
                q.requiredAmount = 1;
                createdAssets.Add(q);
                questManager.allQuests.Add(q);
            }

            mockSave.CurrentSave.gameDay = 1;
            mockSave.CurrentSave.currentDay = 1;
            mockSave.CurrentSave.dailyQuestsDay = 1;
            mockSave.CurrentSave.dailyQuestIDs = new List<string> { "daily_test_0", "daily_test_1", "daily_test_2" };

            InvokeMethod(questManager, "Start");
            Assert.AreEqual(1, mockSave.CurrentSave.dailyQuestsDay);

            clock.AdvanceGameMinute();

            Assert.AreEqual(2, mockSave.CurrentSave.dailyQuestsDay);
            Assert.AreEqual(QuestManager.DailyQuestsPerDay, mockSave.CurrentSave.dailyQuestIDs.Count);
            Assert.AreEqual(QuestManager.DailyQuestsPerDay, questManager.GetActiveDailyQuests().Count);
        }

        [Test]
        public void WorkerManager_OnClosed_ReleasesAllWorkerReservations()
        {
            BindStatic<DeliveryCounter>(null);
            var workerManager = CreateComponent<WorkerManager>();
            BindStatic(workerManager);

            var worker = CreateComponent<WorkerController>("Helper");
            SetMember(worker, "currentState", WorkerState.DeliveringToTable);
            workerManager.activeWorkers.Add(worker);

            workerManager.HandleOperatingPhaseChanged(RestaurantOperatingState.Closed);

            Assert.AreEqual(WorkerState.Idle, (WorkerState)GetMember(worker, "currentState"));
        }

        [Test]
        public void MidShiftLoad_ApplySessionLoadPolicy_RestoresClosedStateAndPreventsDuplicateCustomers()
        {
            var data = new SaveData
            {
                restaurantOpen = true,
                waitingDiners = new List<WaitingDinerSaveEntry>
                {
                    new WaitingDinerSaveEntry { characterID = "friend_elena", customerID = "cust_1", patience = 20f }
                }
            };

            typeof(SaveManager).GetMethod("ApplySessionLoadPolicy", StaticMembers)?.Invoke(null, new object[] { data });
            Assert.IsFalse(data.restaurantOpen, "ADR-ORDER-01 exige cargar con admisión cerrada.");

            mockSave.CurrentSave = data;
            var customers = CreateComponent<CustomerManager>();
            BindStatic(customers);
            var operating = CreateComponent<RestaurantOperatingManager>();
            BindStatic(operating);

            InvokeMethod(operating, "Start");
            Assert.IsFalse(operating.IsOpen);
            Assert.AreEqual(RestaurantOperatingState.Closing, operating.State);

            var friend = ScriptableObject.CreateInstance<CharacterSO>();
            friend.characterID = "friend_elena";
            createdAssets.Add(friend);

            var activeDiner = CreateComponent<CustomerController>("ExistingElena");
            activeDiner.characterAppearance = friend;
            customers.activeCustomers.Add(activeDiner);

            Assert.IsTrue(customers.IsFriendCurrentlyCustomer("friend_elena"), "Debe detectar cliente activo para no duplicarlo al restaurar.");
        }
    }
}
#endif
