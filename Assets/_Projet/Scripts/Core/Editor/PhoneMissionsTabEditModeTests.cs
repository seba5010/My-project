#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-PH-02: Misiones del teléfono (pestañas Historia, Comerciantes, Diarias y Hechas,
    /// racha y bono diario de L3-01, preservación de pestaña activa al refrescar, tarjetas con
    /// título, barra de progreso, recompensa y botón Cobrar cuando está lista).
    /// </summary>
    [Category("VDC_PH_02_PHONE_MISSIONS")]
    public class PhoneMissionsTabEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGO;
        private GameObject questGO;
        private GameObject phoneGO;
        private MockSaveManager save;
        private QuestManager questMgr;
        private PhoneUIController phone;
        private readonly List<QuestSO> createdQuests = new List<QuestSO>();

        [SetUp]
        public void SetUp()
        {
            saveGO = new GameObject("PhoneMissionsTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", save);

            questGO = new GameObject("PhoneMissionsTest_QuestMgr");
            questMgr = questGO.AddComponent<QuestManager>();
            questMgr.allQuests = new List<QuestSO>();
            questMgr.activeQuests = new List<ActiveQuest>();
            SetStaticPropertyOrField(typeof(QuestManager), "Instance", questMgr);

            phoneGO = new GameObject("PhoneMissionsTest_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
        }

        [TearDown]
        public void TearDown()
        {
            if (phone != null)
            {
                InvokePrivateMethod(phone, "OnDestroy");
            }
            if (phoneGO != null) Object.DestroyImmediate(phoneGO);

            SetStaticPropertyOrField(typeof(QuestManager), "Instance", null);
            if (questGO != null) Object.DestroyImmediate(questGO);

            SetStaticField(typeof(SaveManager), "_instance", null);
            if (saveGO != null) Object.DestroyImmediate(saveGO);

            for (int i = 0; i < createdQuests.Count; i++)
            {
                if (createdQuests[i] != null) Object.DestroyImmediate(createdQuests[i]);
            }
            createdQuests.Clear();
        }

        private ActiveQuest AddTestQuest(
            string id,
            string title,
            QuestCategory category,
            int requiredAmount = 5,
            int currentProgress = 0,
            bool isCompleted = false,
            bool isPartOfArc = false,
            string merchantID = "",
            int rewardCoins = 1000,
            int rewardXP = 50)
        {
            QuestSO so = ScriptableObject.CreateInstance<QuestSO>();
            so.questID = id;
            so.title = title;
            so.description = "Descripción de " + title;
            so.category = category;
            so.requiredAmount = requiredAmount;
            so.rewardCoins = rewardCoins;
            so.rewardXP = rewardXP;
            so.isPartOfArc = isPartOfArc;
            so.merchantID = merchantID;
            createdQuests.Add(so);
            questMgr.allQuests.Add(so);

            ActiveQuest aq = new ActiveQuest
            {
                questData = so,
                currentProgress = currentProgress,
                isCompleted = isCompleted,
                isAccepted = true,
                merchantID = merchantID
            };
            questMgr.activeQuests.Add(aq);
            return aq;
        }

        [Test]
        public void EachTab_FiltersCorrectly_Historia_Comerciantes_Diarias_Hechas()
        {
            AddTestQuest("story_active", "Abrir el restaurante", QuestCategory.Historia, 3, 1, false);
            AddTestQuest("merchant_arc", "Verduras de Elena", QuestCategory.Comerciante, 4, 2, false, isPartOfArc: true, merchantID: "elena");
            AddTestQuest("merchant_id_only", "Encargo de Bruno", QuestCategory.Secundaria, 2, 0, false, isPartOfArc: false, merchantID: "bruno");
            AddTestQuest("daily_active", "Servir 3 completos", QuestCategory.Diaria, 3, 1, false);
            AddTestQuest("story_done", "Primer plato servido", QuestCategory.Historia, 1, 1, true);

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(screenContent);

            // 1. Pestaña Historia
            phone.SelectMissionTab(PhoneUIController.MissionTab.Historia);
            Assert.IsNotNull(FindDescendant(screenContent, "Pill_Historia"));
            Assert.IsNotNull(FindDescendant(screenContent, "Pill_Comerciantes"));
            Assert.IsNotNull(FindDescendant(screenContent, "Pill_Diarias"));
            Assert.IsNotNull(FindDescendant(screenContent, "Pill_Hechas"));

            Assert.IsNotNull(FindDescendant(screenContent, "QuestCard_story_active"), "Historia debe mostrar misión de Historia activa");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_merchant_arc"), "Historia no debe mostrar misiones de comerciantes");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_merchant_id_only"), "Historia no debe mostrar misiones con merchantID");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_daily_active"), "Historia no debe mostrar encargos diarios");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_story_done"), "Historia no debe mostrar misiones completadas");

            // 2. Pestaña Comerciantes
            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            Assert.IsNotNull(FindDescendant(screenContent, "QuestCard_merchant_arc"), "Comerciantes debe mostrar misiones isPartOfArc");
            Assert.IsNotNull(FindDescendant(screenContent, "QuestCard_merchant_id_only"), "Comerciantes debe mostrar misiones con merchantID");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_story_active"), "Comerciantes no debe mostrar misiones de Historia");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_daily_active"), "Comerciantes no debe mostrar encargos diarios");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_story_done"), "Comerciantes no debe mostrar misiones completadas");

            // 3. Pestaña Diarias
            phone.SelectMissionTab(PhoneUIController.MissionTab.Diarias);
            Assert.IsNotNull(FindDescendant(screenContent, "QuestCard_daily_active"), "Diarias debe mostrar misiones de categoría Diaria");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_story_active"), "Diarias no debe mostrar misiones de Historia");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_merchant_arc"), "Diarias no debe mostrar misiones de comerciantes");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_story_done"), "Diarias no debe mostrar misiones no diarias completadas");

            // 4. Pestaña Hechas
            phone.SelectMissionTab(PhoneUIController.MissionTab.Hechas);
            Assert.IsNotNull(FindDescendant(screenContent, "QuestCard_story_done"), "Hechas debe mostrar misiones completadas");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_story_active"), "Hechas no debe mostrar misiones activas");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_merchant_arc"), "Hechas no debe mostrar misiones activas de comerciantes");
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_daily_active"), "Hechas no debe mostrar misiones diarias activas");
        }

        [Test]
        public void DiariasTab_ShowsCurrentStreak_AndTodayBonus_FromQuestManagerAndSaveData()
        {
            save.CurrentSave.dailyStreak = 4;
            save.CurrentSave.dailyQuestsDay = 5;
            save.CurrentSave.lastDailyStreakDay = 4;
            save.CurrentSave.dailyBonusClaimedToday = false;
            save.CurrentSave.dailyQuestIDs = new List<string> { "daily_01", "daily_02", "daily_03" };
            save.CurrentSave.dailyCompletedQuestIDs = new List<string> { "daily_01" };

            AddTestQuest("daily_01", "Encargo 1", QuestCategory.Diaria, 2, 2, true);
            AddTestQuest("daily_02", "Encargo 2", QuestCategory.Diaria, 3, 1, false);
            AddTestQuest("daily_03", "Encargo 3", QuestCategory.Diaria, 5, 0, false);

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            phone.SelectMissionTab(PhoneUIController.MissionTab.Diarias);

            Transform streakCard = FindDescendant(screenContent, "DailyStreakCard");
            Assert.IsNotNull(streakCard, "La pestaña Diarias debe mostrar la tarjeta de racha y bono diario");

            Text streakTxt = FindDescendant(streakCard, "DailyStreakLabel")?.GetComponent<Text>();
            Text bonusTxt = FindDescendant(streakCard, "DailyBonusLabel")?.GetComponent<Text>();
            Assert.IsNotNull(streakTxt);
            Assert.IsNotNull(bonusTxt);

            StringAssert.Contains("4 días", streakTxt.text);
            StringAssert.Contains("1/3", streakTxt.text);
            // Al completar 3/3 en día 5 continuando racha de día 4 -> racha 5 -> bono 5 * 2000 = 10.000
            StringAssert.Contains("10.000", bonusTxt.text);

            // Caso bono ya cobrado hoy
            save.CurrentSave.dailyBonusClaimedToday = true;
            phone.ShowMissions();

            streakCard = FindDescendant(screenContent, "DailyStreakCard");
            bonusTxt = FindDescendant(streakCard, "DailyBonusLabel")?.GetComponent<Text>();
            Assert.IsNotNull(bonusTxt);
            StringAssert.Contains("8.000", bonusTxt.text);
            StringAssert.Contains("Cobrado", bonusTxt.text);
        }

        [Test]
        public void ActiveTab_IsPreserved_OnRefresh()
        {
            AddTestQuest("merchant_01", "Pedido de Elena", QuestCategory.Comerciante, 2, 0, false, isPartOfArc: true, merchantID: "elena");
            AddTestQuest("daily_01", "Servir 2 clientes", QuestCategory.Diaria, 2, 0, false);

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");

            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            Assert.AreEqual(PhoneUIController.MissionTab.Comerciantes, phone.CurrentMissionTab);

            // Refrescar ShowMissions() no debe reiniciar la pestaña a Historia
            phone.ShowMissions();
            Assert.AreEqual(PhoneUIController.MissionTab.Comerciantes, phone.CurrentMissionTab);
            Assert.IsNotNull(FindDescendant(screenContent, "QuestCard_merchant_01"));
            Assert.IsNull(FindDescendant(screenContent, "QuestCard_daily_01"));

            phone.SelectMissionTab(PhoneUIController.MissionTab.Diarias);
            phone.ShowMissions();
            Assert.AreEqual(PhoneUIController.MissionTab.Diarias, phone.CurrentMissionTab);
            Assert.IsNotNull(FindDescendant(screenContent, "DailyStreakCard"));
            Assert.IsNotNull(FindDescendant(screenContent, "QuestCard_daily_01"));
        }

        [Test]
        public void MissionCard_DisplaysTitle_ProgressBar_Reward_AndCobrarButtonOnlyWhenReady()
        {
            AddTestQuest("story_in_progress", "Cocinar 5 empanadas", QuestCategory.Historia, 5, 2, false, rewardCoins: 2500, rewardXP: 40);
            ActiveQuest readyQuest = AddTestQuest("story_ready", "Atender 3 clientes", QuestCategory.Historia, 3, 3, false, rewardCoins: 5000, rewardXP: 80);

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            phone.SelectMissionTab(PhoneUIController.MissionTab.Historia);

            // Tarjeta en progreso: tiene título, barra, recompensa y NO tiene botón Cobrar
            Transform inProgCard = FindDescendant(screenContent, "QuestCard_story_in_progress");
            Assert.IsNotNull(inProgCard);
            Text inProgTitle = FindDescendant(inProgCard, "QuestTitle")?.GetComponent<Text>();
            Text inProgLabel = FindDescendant(inProgCard, "ProgressLabel")?.GetComponent<Text>();
            Text inProgReward = FindDescendant(inProgCard, "RewardLabel")?.GetComponent<Text>();
            RectTransform inProgFill = FindDescendant(inProgCard, "ProgressBarBg")?.Find("Fill") as RectTransform;

            Assert.IsNotNull(inProgTitle);
            StringAssert.Contains("Cocinar 5 empanadas", inProgTitle.text);
            Assert.IsNotNull(inProgLabel);
            Assert.AreEqual("2 / 5", inProgLabel.text);
            Assert.IsNotNull(inProgFill);
            Assert.AreEqual(Vector2.zero, inProgFill.anchorMin);
            Assert.AreEqual(0.4f, inProgFill.anchorMax.x, 0.01f);
            Assert.IsNotNull(inProgReward);
            StringAssert.Contains("40 XP", inProgReward.text);
            Assert.IsNull(FindDescendant(inProgCard, "PillBtn_Cobrar"), "Una misión en curso no debe mostrar botón Cobrar");

            // Tarjeta lista para cobrar: tiene botón Cobrar y al pulsarlo completa la misión
            Transform readyCard = FindDescendant(screenContent, "QuestCard_story_ready");
            Assert.IsNotNull(readyCard);
            RectTransform readyFill = FindDescendant(readyCard, "ProgressBarBg")?.Find("Fill") as RectTransform;
            Assert.IsNotNull(readyFill);
            Assert.AreEqual(1f, readyFill.anchorMax.x, 0.01f);

            Transform claimBtnObj = FindDescendant(readyCard, "PillBtn_Cobrar");
            Assert.IsNotNull(claimBtnObj, "Una misión lista debe mostrar el botón Cobrar");
            Button claimBtn = claimBtnObj.GetComponent<Button>();
            Assert.IsNotNull(claimBtn);

            claimBtn.onClick.Invoke();
            Assert.IsTrue(readyQuest.isCompleted, "Al pulsar Cobrar la misión debe marcarse completada");
            Assert.IsNotNull(FindDescendant(screenContent, "QuestRewardSummary"), "Debe mostrarse el resumen de recompensa tras cobrar");
        }

        private static Transform FindDescendant(Transform root, string targetName)
        {
            if (root == null) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child.name == targetName) return child;
                Transform nested = FindDescendant(child, targetName);
                if (nested != null) return nested;
            }
            return null;
        }

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null ? field.GetValue(target) as T : null;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(System.Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)
                ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (backing != null) backing.SetValue(null, value);
        }

        private static void InvokePrivateMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"{target.GetType().Name}.{methodName} not found");
            method.Invoke(target, null);
        }
    }
}
#endif
