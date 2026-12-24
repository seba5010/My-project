#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_CAPITULOS_WIRING: regresión EditMode del cableado de CH13/CH14.
    /// - Una misión real completada avanza CH13 exactamente una vez.
    /// - Re-suscribirse o re-inicializar no duplica progreso.
    /// - Las misiones de ciudad bloqueadas no cuentan.
    /// - La sincronización de misiones activas siembra línea base al cargar y solo
    ///   suma las nuevas.
    /// - CH14 reconcilia su conteo al reabrir sin duplicar.
    /// </summary>
    [Category("VDC_L4_12_FIX_CAPITULOS_WIRING")]
    public class CapitulosWiringEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<GameObject> objects = new List<GameObject>();
        private readonly List<ScriptableObject> scriptables = new List<ScriptableObject>();
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            Cleanup();

            var saveGo = new GameObject("MockSaveManager_FIX_CAPITULOS");
            objects.Add(saveGo);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                coins = 0,
                quests = new List<QuestSaveData>()
            };
            SetSingleton(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown() => Cleanup();

        [Test]
        public void QuestCompleted_AdvancesCH13Once_EvenIfBridgeSubscribesTwice()
        {
            var chapter = CreateObject("CH13").AddComponent<Chapter13_SistemaMisiones>();
            chapter.Initialize();

            var bridge = CreateObject("Bridge").AddComponent<ChapterEventBridge>();
            InvokeInstance(bridge, "Subscribe");
            InvokeInstance(bridge, "Subscribe");

            int forwardedReward = -1;
            Action<MissionSO, int> rewardHandler = (_, reward) => forwardedReward = reward;
            ChapterGameEvents.OnMissionCompleted += rewardHandler;

            var quest = CreateQuest("quest_wiring_01", "Misión de prueba");
            try
            {
                GameEvents.TriggerQuestCompleted(quest);
            }
            finally
            {
                ChapterGameEvents.OnMissionCompleted -= rewardHandler;
            }

            Assert.AreEqual(0, forwardedReward,
                "La recompensa real ya la pagó QuestManager: el bridge no debe reenviarla.");
            Assert.AreEqual(1, chapter.totalMisionesCompletadas,
                "Una misión real completada debe sumar a CH13 una sola vez.");
            Assert.AreEqual(1, chapter.listaMisiones.Count,
                "La misión debe registrarse una sola vez.");

            GameEvents.TriggerQuestCompleted(quest);

            Assert.AreEqual(1, chapter.totalMisionesCompletadas,
                "Reemitir la misma misión no debe duplicar el progreso.");
        }

        [Test]
        public void ReinitializingCH13_DoesNotDoubleCountSameQuest()
        {
            var chapter = CreateObject("CH13").AddComponent<Chapter13_SistemaMisiones>();
            chapter.Initialize();
            chapter.Initialize();

            var bridge = CreateObject("Bridge").AddComponent<ChapterEventBridge>();
            InvokeInstance(bridge, "Subscribe");

            var quest = CreateQuest("quest_wiring_02", "Misión reinit");
            GameEvents.TriggerQuestCompleted(quest);

            Assert.AreEqual(1, chapter.totalMisionesCompletadas,
                "Re-inicializar CH13 no debe duplicar la suscripción al bus narrativo.");
        }

        [Test]
        public void CityLockedQuest_DoesNotCount_UntilCityAccessAllowed()
        {
            var config = ScriptableObject.CreateInstance<CityAccessConfig>();
            scriptables.Add(config);
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);

            var chapter = CreateObject("CH13").AddComponent<Chapter13_SistemaMisiones>();
            chapter.Initialize();
            var bridge = CreateObject("Bridge").AddComponent<ChapterEventBridge>();
            InvokeInstance(bridge, "Subscribe");

            var quest = CreateQuest("quest_city_01", "Encargo de ciudad");
            quest.category = QuestCategory.Diaria;
            quest.questType = QuestType.StartMerchantMission;

            GameEvents.TriggerQuestCompleted(quest);
            Assert.AreEqual(0, chapter.totalMisionesCompletadas,
                "Con la ciudad bloqueada, una misión de mapa de ciudad no debe contar.");

            config.mode = CityAccessMode.Abierta;
            GameEvents.TriggerQuestCompleted(quest);
            Assert.AreEqual(1, chapter.totalMisionesCompletadas,
                "Con la ciudad abierta la misma misión sí debe contar.");
        }

        [Test]
        public void ActiveQuestSync_SeedsBaselineOnLoad_ThenCountsOnlyNewMissionsOnce()
        {
            var chapter = CreateObject("CH13").AddComponent<Chapter13_SistemaMisiones>();
            chapter.Initialize();

            var bridge = CreateObject("Bridge").AddComponent<ChapterEventBridge>();
            var manager = CreateObject("QuestManager").AddComponent<QuestManager>();
            // En EditMode Awake no corre: fijar el singleton para la consulta del bridge.
            SetSingleton(typeof(QuestManager), "Instance", manager);
            manager.activeQuests = new List<ActiveQuest>();

            var questA = CreateQuest("quest_active_a", "Activa A");
            manager.activeQuests.Add(new ActiveQuest { questData = questA, isAccepted = true, isCompleted = false });

            InvokeInstance(bridge, "HandleQuestsChanged");
            Assert.AreEqual(0, chapter.totalMisionesActivas,
                "La carga inicial no debe duplicar misiones activas ya restauradas del save.");

            var questB = CreateQuest("quest_active_b", "Activa B");
            manager.activeQuests.Add(new ActiveQuest { questData = questB, isAccepted = true, isCompleted = false });

            InvokeInstance(bridge, "HandleQuestsChanged");
            Assert.AreEqual(1, chapter.totalMisionesActivas,
                "Una misión nueva debe sumar exactamente una vez.");

            InvokeInstance(bridge, "HandleQuestsChanged");
            Assert.AreEqual(1, chapter.totalMisionesActivas,
                "Repetir la sincronización no debe duplicar el conteo.");
        }

        [Test]
        public void CH14_Initialize_ReconcilesUnlockedCountWithoutDuplicating()
        {
            mockSave.CurrentSave.definicionesLogros = new List<Chapter14_LogrosTrofeos.LogroDefinicion>
            {
                new Chapter14_LogrosTrofeos.LogroDefinicion
                {
                    nombreLogro = "Logro A", desbloqueado = true, progresoActual = 1, progresoRequerido = 1
                },
                new Chapter14_LogrosTrofeos.LogroDefinicion
                {
                    nombreLogro = "Logro B", desbloqueado = true, progresoActual = 1, progresoRequerido = 1
                }
            };
            mockSave.CurrentSave.totalLogrosDesbloqueados = 0;

            var chapter = CreateObject("CH14").AddComponent<Chapter14_LogrosTrofeos>();
            chapter.Initialize();

            Assert.AreEqual(2, chapter.totalLogrosDesbloqueados,
                "Al reabrir, el total debe reconciliarse con los logros realmente desbloqueados.");
        }

        private QuestSO CreateQuest(string id, string title)
        {
            var quest = ScriptableObject.CreateInstance<QuestSO>();
            scriptables.Add(quest);
            quest.questID = id;
            quest.title = title;
            quest.description = title;
            quest.rewardCoins = 10;
            quest.rewardXP = 5;
            return quest;
        }

        private GameObject CreateObject(string name)
        {
            var go = new GameObject(name);
            objects.Add(go);
            return go;
        }

        private void Cleanup()
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null) UnityEngine.Object.DestroyImmediate(objects[i]);
            }
            objects.Clear();

            for (int i = 0; i < scriptables.Count; i++)
            {
                if (scriptables[i] != null) UnityEngine.Object.DestroyImmediate(scriptables[i]);
            }
            scriptables.Clear();

            ClearSingleton(typeof(SaveManager), "_instance");
            ClearSingleton(typeof(QuestManager), "Instance");
            ClearSingleton(typeof(ChapterEventBridge), "Instance");
            CityAccessConfig.ClearOverrideForTests();
            SaveManager.ClearSaveFilePathForTests();
        }

        private static void InvokeInstance(object target, string methodName, params object[] args)
        {
            Assert.IsNotNull(target, "Objeto objetivo nulo para invocar " + methodName);
            MethodInfo method = target.GetType().GetMethod(
                methodName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "No se encontró el método " + methodName);
            method.Invoke(target, args);
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void ClearSingleton(Type type, string memberName)
        {
            SetSingleton(type, memberName, null);
        }
    }
}
#endif
