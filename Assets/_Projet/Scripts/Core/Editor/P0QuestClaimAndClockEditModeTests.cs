#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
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
        private GameObject questObject;
        private GameObject economyObject;
        private GameObject clockObject;
        private GameObject saveObject;
        private string savePath;

        [TearDown]
        public void TearDown()
        {
            DestroyImmediateSafe(ref clockObject);
            DestroyImmediateSafe(ref economyObject);
            DestroyImmediateSafe(ref questObject);
            DestroyImmediateSafe(ref saveObject);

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
            SetPrivateField(economy, "coins", 500);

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

            int startCoins = economy.Coins;
            bool readyEvent = false;
            Action<QuestSO> listener = q => readyEvent = q == questSO;
            GameEvents.OnQuestReadyToClaim += listener;
            try
            {
                InvokePrivate(questManager, "HandleQuestProgress", QuestType.ServeCustomers, "", 1);

                Assert.IsFalse(active.isCompleted, "La misión no debe cerrarse automáticamente.");
                Assert.IsTrue(questManager.IsReadyToClaim(active), "La misión debe quedar lista para reclamar.");
                Assert.AreEqual(startCoins, economy.Coins, "La recompensa no se acredita antes del cobro.");
                Assert.IsTrue(readyEvent, "El HUD/teléfono deben recibir el aviso de recompensa lista.");

                questManager.CompleteQuest(active);
                Assert.IsTrue(active.isCompleted, "La misión debe cerrarse al reclamar.");
                Assert.AreEqual(startCoins + 100, economy.Coins, "El cobro acredita la recompensa una vez.");

                questManager.CompleteQuest(active);
                InvokePrivate(questManager, "HandleQuestProgress", QuestType.ServeCustomers, "", 1);
                Assert.AreEqual(startCoins + 100, economy.Coins, "Reclamar dos veces no duplica la recompensa.");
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
            Assert.AreEqual(337.5f, save.dayTimeSeconds, 0.01f);
            Assert.IsTrue(save.worldClockInitialized);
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
            return clockObject.AddComponent<WorldClockManager>();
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
            var property = type.GetProperty(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, null);
                return;
            }

            var field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        ?? type.GetField("<" + fieldName + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            field?.SetValue(null, null);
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
