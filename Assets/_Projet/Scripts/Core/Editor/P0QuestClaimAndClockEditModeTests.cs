#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// P0: el objetivo de una misión queda listo para reclamar, pero la recompensa
    /// se acredita una sola vez al cobrar. También protege el caso 00:00 del reloj
    /// y la sincronización del día/hora con los campos legacy de SaveData.
    /// </summary>
    [Category("VDC_P0_CLAIM_CLOCK")]
    public class P0QuestClaimAndClockEditModeTests
    {
        [MenuItem("Tools/Villa del Chef/QA/Run P0 Tests Batch", priority = 26)]
        public static void RunP0TestsBatch()
        {
            var suite = new P0QuestClaimAndClockEditModeTests();
            try
            {
                suite.QuestProgress_ShowsReadyToClaim_AndRewardsOnceOnly();
                suite.TearDown();

                suite.Clock_MidnightZeroMinutes_IsRestoredAsMidnight();
                suite.TearDown();

                suite.Clock_LegacyMissingClockField_DefaultsToNineAm();
                suite.TearDown();

                suite.Clock_2359ToMidnight_IncrementsDayOnce_AndPersistsMidnight();
                suite.TearDown();

                suite.Clock_SyncToSave_WritesCanonicalAndLegacyFields();
                suite.TearDown();

                suite.Clock_FullDayDuration_IsExactlyTwentyRealMinutes();
                suite.TearDown();

                suite.QuestPinning_OnlyExplicitSelectionPersistsAndClaimUnpins();
                suite.TearDown();

                Debug.Log("<color=green>[P0 TESTS PASS] All 7 P0 claim, pinning and clock tests PASSED successfully!</color>");
            }
            finally
            {
                suite.TearDown();
            }
        }

        private GameObject questObject;
        private GameObject economyObject;
        private GameObject clockObject;
        private GameObject saveObject;
        private string savePath;

        [SetUp]
        public void SetUp()
        {
            TearDown();
        }

        [TearDown]
        public void TearDown()
        {
            DestroyImmediateSafe(ref clockObject);
            DestroyImmediateSafe(ref economyObject);
            DestroyImmediateSafe(ref questObject);
            DestroyImmediateSafe(ref saveObject);

            foreach (var sm in UnityEngine.Object.FindObjectsByType<SaveManager>())
            {
                if (sm != null) UnityEngine.Object.DestroyImmediate(sm.gameObject);
            }
            foreach (var wc in UnityEngine.Object.FindObjectsByType<WorldClockManager>())
            {
                if (wc != null) UnityEngine.Object.DestroyImmediate(wc.gameObject);
            }

            ClearSingleton(typeof(QuestManager), "Instance");
            ClearSingleton(typeof(EconomyManager), "Instance");
            ClearSingleton(typeof(WorldClockManager), "Instance");
            ClearSingleton(typeof(SaveManager), "_instance");

            SaveManager.ClearSaveFilePathForTests();
            if (!string.IsNullOrEmpty(savePath))
            {
                TryDelete(savePath);
                TryDelete(savePath + ".bak");
                TryDelete(savePath + ".tmp");
            }
        }

        [Test]
        public void QuestProgress_ShowsReadyToClaim_AndRewardsOnceOnly()
        {
            questObject = new GameObject("P0_QuestManager");
            var questManager = questObject.AddComponent<QuestManager>();

            economyObject = new GameObject("P0_EconomyManager");
            var economy = economyObject.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "Instance", economy);
            var activeEconomy = EconomyManager.Instance != null ? EconomyManager.Instance : economy;
            SetPrivateField(activeEconomy, "coins", 500);

            var questSO = ScriptableObject.CreateInstance<QuestSO>();
            questSO.questID = "p0_claim_test";
            questSO.title = "Servicio de prueba";
            questSO.description = "Atiende un cliente.";
            questSO.questType = QuestType.ServeCustomers;
            questSO.requiredAmount = 1;
            questSO.rewardCoins = 100;
            questSO.rewardXP = 0;
            questSO.rewardReputation = 0;

            var active = new ActiveQuest
            {
                questData = questSO,
                currentProgress = 0,
                isCompleted = false,
                isAccepted = true
            };
            questManager.activeQuests.Clear();
            questManager.activeQuests.Add(active);

            int startCoins = activeEconomy.Coins;
            Func<int> currentCoins = () => EconomyManager.Instance != null ? EconomyManager.Instance.Coins : activeEconomy.Coins;
            bool readyEvent = false;
            Action<QuestSO> listener = q => readyEvent = q == questSO;
            GameEvents.OnQuestReadyToClaim += listener;
            try
            {
                InvokePrivate(questManager, "HandleQuestProgress", QuestType.ServeCustomers, "", 1);

                Assert.IsFalse(active.isCompleted, "La misión no debe cerrarse automáticamente.");
                Assert.IsTrue(questManager.IsReadyToClaim(active), "La misión debe quedar lista para reclamar.");
                Assert.AreEqual(startCoins, currentCoins(), "La recompensa no se acredita antes del cobro.");
                Assert.IsTrue(readyEvent, "El HUD/teléfono deben recibir el aviso de recompensa lista.");
                Assert.AreEqual(100, questSO.rewardCoins, "El SO de prueba debe tener recompensa.");

                questManager.CompleteQuest(active);
                Assert.IsTrue(active.isCompleted, "La misión debe cerrarse al reclamar.");
                Assert.AreEqual(startCoins + 100, currentCoins(), "El cobro acredita la recompensa una vez.");

                questManager.CompleteQuest(active);
                InvokePrivate(questManager, "HandleQuestProgress", QuestType.ServeCustomers, "", 1);
                Assert.AreEqual(startCoins + 100, currentCoins(), "Reclamar dos veces no duplica la recompensa.");
            }
            finally
            {
                GameEvents.OnQuestReadyToClaim -= listener;
                UnityEngine.Object.DestroyImmediate(questSO);
            }
        }

        [Test]
        public void Clock_MidnightZeroMinutes_IsRestoredAsMidnight()
        {
            var save = CreateClockSave();
            save.gameTimeMinutes = 0;
            save.gameDay = 3;
            save.currentDay = 3;
            save.worldClockInitialized = true;
            InstallSave(save);

            var clock = CreateClock();
            InvokePrivate(clock, "LoadClockFromSave");

            Assert.AreEqual(0, clock.CurrentMinutesOfDay, "00:00 debe ser una hora válida, no el valor por defecto.");
            Assert.AreEqual(0, clock.CurrentHour);
            Assert.AreEqual(3, clock.DayOfPlaythrough);
            Assert.AreEqual(0, save.gameTimeMinutes);
            Assert.AreEqual(3, save.currentDay, "currentDay legacy debe quedar sincronizado.");
            Assert.IsTrue(save.worldClockInitialized);
        }

        [Test]
        public void Clock_LegacyMissingClockField_DefaultsToNineAm()
        {
            var save = CreateClockSave();
            save.gameTimeMinutes = 0;
            save.gameDay = 1;
            save.currentDay = 1;
            save.dayTimeSeconds = 337.5f; // 09:00 en el día real de 900 segundos
            save.worldClockInitialized = false;
            InstallSave(save);

            var clock = CreateClock();
            InvokePrivate(clock, "LoadClockFromSave");

            Assert.AreEqual(540, clock.CurrentMinutesOfDay, "Una partida antigua sin reloj debe iniciar a las 09:00.");
            Assert.AreEqual(540, save.gameTimeMinutes);
            Assert.AreEqual(450f, save.dayTimeSeconds, 0.01f);
            Assert.IsTrue(save.worldClockInitialized);
        }

        [Test]
        public void Clock_2359ToMidnight_IncrementsDayOnce_AndPersistsMidnight()
        {
            var save = CreateClockSave();
            save.gameTimeMinutes = 1439;
            save.gameDay = 2;
            save.currentDay = 2;
            save.worldClockInitialized = true;
            InstallSave(save);

            var clock = CreateClock();
            SetPrivateField(clock, "currentMinutesOfDay", 1439);
            SetPrivateField(clock, "currentDay", 2);

            clock.AdvanceGameMinute();

            Assert.AreEqual(0, clock.CurrentMinutesOfDay, "23:59 debe avanzar exactamente a 00:00.");
            Assert.AreEqual(0, clock.CurrentHour);
            Assert.AreEqual(3, clock.DayOfPlaythrough, "El día debe incrementarse una sola vez al cruzar medianoche.");
            Assert.AreEqual(3, save.gameDay);
            Assert.AreEqual(3, save.currentDay);
            Assert.AreEqual(0, save.gameTimeMinutes);

            // Simular reapertura: el reloj vuelve a cargar el save que quedó a medianoche.
            SetPrivateField(clock, "currentMinutesOfDay", 540);
            SetPrivateField(clock, "currentDay", 99);
            InvokePrivate(clock, "LoadClockFromSave");

            Assert.AreEqual(0, clock.CurrentMinutesOfDay, "Un save de medianoche debe reabrir a 00:00, no a 09:00.");
            Assert.AreEqual(3, clock.DayOfPlaythrough);
        }

        [Test]
        public void Clock_SyncToSave_WritesCanonicalAndLegacyFields()
        {
            var save = CreateClockSave();
            InstallSave(save);

            var clock = CreateClock();
            SetPrivateField(clock, "currentMinutesOfDay", 0);
            SetPrivateField(clock, "currentDay", 4);
            clock.SyncToSave();

            Assert.AreEqual(0, save.gameTimeMinutes);
            Assert.AreEqual(4, save.gameDay);
            Assert.AreEqual(4, save.currentDay);
            Assert.AreEqual(0f, save.dayTimeSeconds, 0.01f);
            Assert.IsTrue(save.worldClockInitialized);
        }

        [Test]
        public void Clock_FullDayDuration_IsExactlyTwentyRealMinutes()
        {
            var clock = CreateClock();

            Assert.AreEqual(1200f, WorldClockManager.RealSecondsPerFullDay, 0.0001f,
                "Un día completo debe durar exactamente 20 minutos reales.");
            Assert.AreEqual(1200f / 1440f, WorldClockManager.RealSecondsPerGameMinuteDefault, 0.0001f);
            Assert.AreEqual(WorldClockManager.RealSecondsPerGameMinuteDefault,
                clock.realSecondsPerGameMinute, 0.0001f,
                "Una instancia nueva no debe conservar el ritmo legacy de 15 minutos.");
            Assert.AreEqual(1200f, clock.realSecondsPerGameMinute * 1440f, 0.01f);
        }

        [Test]
        public void QuestPinning_OnlyExplicitSelectionPersistsAndClaimUnpins()
        {
            SaveData save = CreateClockSave();
            InstallSave(save);
            questObject = new GameObject("P0_QuestPinning");
            QuestManager manager = questObject.AddComponent<QuestManager>();
            QuestSO first = ScriptableObject.CreateInstance<QuestSO>();
            QuestSO second = ScriptableObject.CreateInstance<QuestSO>();
            try
            {
                first.questID = "pin_first";
                first.questType = QuestType.ServeCustomers;
                first.requiredAmount = 1;
                second.questID = "pin_second";
                second.questType = QuestType.ServeCustomers;
                second.requiredAmount = 1;
                ActiveQuest q1 = new ActiveQuest { questData = first, isAccepted = true, currentProgress = 0 };
                ActiveQuest q2 = new ActiveQuest { questData = second, isAccepted = true, currentProgress = 0 };
                manager.activeQuests.Clear();
                manager.activeQuests.Add(q1);
                manager.activeQuests.Add(q2);

                Assert.IsNull(manager.GetPinnedQuest(), "La partida comienza sin misión fijada.");
                Assert.IsFalse(manager.SetPinnedQuest("quest_missing"), "No se puede fijar una misión inexistente.");
                Assert.IsTrue(manager.SetPinnedQuest(first.questID));
                Assert.AreSame(q1, manager.GetPinnedQuest());
                Assert.AreEqual(first.questID, save.pinnedQuestID);
                var serialized = JsonUtility.ToJson(save);
                Assert.AreEqual(first.questID, JsonUtility.FromJson<SaveData>(serialized).pinnedQuestID,
                    "La misión fijada debe sobrevivir al guardado.");
                Assert.IsTrue(manager.SetPinnedQuest(""), "Se puede quitar seguimiento voluntariamente.");
                Assert.IsNull(manager.GetPinnedQuest(), "No se debe seleccionar otra misión automáticamente.");

                Assert.IsTrue(manager.SetPinnedQuest(first.questID));
                q1.currentProgress = 1;
                manager.CompleteQuest(q1);
                Assert.IsTrue(q1.isCompleted);
                Assert.AreEqual("", save.pinnedQuestID, "Cobrar debe quitar el pin de la misión completada.");
                Assert.IsNull(manager.GetPinnedQuest(), "La segunda misión no se fija automáticamente.");
                Assert.IsFalse(q2.isCompleted);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(first);
                UnityEngine.Object.DestroyImmediate(second);
            }
        }

        private SaveData CreateClockSave()
        {
            savePath = Path.Combine(Path.GetTempPath(), "vdc_p0_clock_" + Guid.NewGuid().ToString("N") + ".json");
            SaveManager.SetSaveFilePathForTests(savePath);
            saveObject = new GameObject("P0_SaveManager");
            var manager = saveObject.AddComponent<SaveManager>();
            var save = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                hasStartedGame = true,
                starterItemsGranted = true,
                gameTimeMinutes = 540,
                gameDay = 1,
                currentDay = 1,
                dayTimeSeconds = 337.5f,
                worldClockInitialized = false
            };
            SetPrivateField(manager, "currentSaveData", save);
            SetSingleton(typeof(SaveManager), "Instance", manager);
            return save;
        }

        private void InstallSave(SaveData save)
        {
            var manager = saveObject != null ? saveObject.GetComponent<SaveManager>() : null;
            Assert.IsNotNull(manager, "El SaveManager de prueba debe existir.");
            SetPrivateField(manager, "currentSaveData", save);
        }

        private WorldClockManager CreateClock()
        {
            clockObject = new GameObject("P0_WorldClock");
            var clock = clockObject.AddComponent<WorldClockManager>();
            SetSingleton(typeof(WorldClockManager), "Instance", clock);
            return clock;
        }

        private static void InvokePrivate(object target, string method, params object[] args)
        {
            MethodInfo info = target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(info, $"No se encontró el método privado {method}.");
            info.Invoke(target, args);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo privado {fieldName}.");
            field.SetValue(target, value);
        }

        private static void ClearSingleton(Type type, string fieldName)
        {
            SetSingleton(type, fieldName, null);
        }

        private static void SetSingleton(Type type, string propertyName, object value)
        {
            var property = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
                return;
            }

            var field = type.GetField(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        ?? type.GetField("<" + propertyName + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{type.Name}.{propertyName} not found");
            field.SetValue(null, value);
        }

        private static void DestroyImmediateSafe(ref GameObject go)
        {
            if (go != null) UnityEngine.Object.DestroyImmediate(go);
            go = null;
        }

        private static void TryDelete(string path)
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch { }
        }
    }
}
#endif
