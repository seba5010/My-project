#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_TEL_MISIONES_RECETARIO: Pruebas EditMode para Misiones y Recetario del teléfono
    /// (pestañas >= 14 pt, anti doble toque en Cobrar + refresco, bloqueo de misiones de ciudad,
    /// iconos sin cuadros blancos, nivel/estación en recetas bloqueadas, RectMask2D y volver atrás).
    /// </summary>
    [Category("VDC_QA_TEL_MISIONES_RECETARIO")]
    public class QaTelMisionesRecetarioEditModeTests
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
        private GameObject recipeGO;
        private GameObject phoneGO;
        private MockSaveManager save;
        private QuestManager questMgr;
        private RecipeManager recipeMgr;
        private PhoneUIController phone;
        private CityAccessConfig cityConfig;
        private readonly List<ScriptableObject> createdSOs = new List<ScriptableObject>();

        [SetUp]
        public void SetUp()
        {
            saveGO = new GameObject("QaTelTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", save);

            questGO = new GameObject("QaTelTest_QuestMgr");
            questMgr = questGO.AddComponent<QuestManager>();
            questMgr.allQuests = new List<QuestSO>();
            questMgr.activeQuests = new List<ActiveQuest>();
            SetStaticPropertyOrField(typeof(QuestManager), "Instance", questMgr);

            recipeGO = new GameObject("QaTelTest_RecipeMgr");
            recipeMgr = recipeGO.AddComponent<RecipeManager>();
            recipeMgr.allRecipes = new List<RecipeSO>();
            SetStaticPropertyOrField(typeof(RecipeManager), "Instance", recipeMgr);

            cityConfig = ScriptableObject.CreateInstance<CityAccessConfig>();
            cityConfig.mode = CityAccessMode.Bloqueada;
            createdSOs.Add(cityConfig);
            CityAccessConfig.SetOverrideForTests(cityConfig);

            phoneGO = new GameObject("QaTelTest_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.SetOverrideForTests(null);

            if (phone != null)
            {
                InvokePrivateMethod(phone, "OnDestroy");
            }
            if (phoneGO != null) UnityEngine.Object.DestroyImmediate(phoneGO);

            SetStaticPropertyOrField(typeof(RecipeManager), "Instance", null);
            if (recipeGO != null) UnityEngine.Object.DestroyImmediate(recipeGO);

            SetStaticPropertyOrField(typeof(QuestManager), "Instance", null);
            if (questGO != null) UnityEngine.Object.DestroyImmediate(questGO);

            SetStaticField(typeof(SaveManager), "_instance", null);
            if (saveGO != null) UnityEngine.Object.DestroyImmediate(saveGO);

            for (int i = 0; i < createdSOs.Count; i++)
            {
                if (createdSOs[i] != null) UnityEngine.Object.DestroyImmediate(createdSOs[i]);
            }
            createdSOs.Clear();
        }

        private ActiveQuest AddQuest(
            string id,
            string title,
            QuestCategory category,
            QuestType type = QuestType.CookDishes,
            int requiredAmount = 3,
            int currentProgress = 0,
            bool isCompleted = false,
            bool isPartOfArc = false,
            string merchantID = "")
        {
            QuestSO so = ScriptableObject.CreateInstance<QuestSO>();
            so.questID = id;
            so.title = title;
            so.description = "Objetivo de " + title;
            so.category = category;
            so.questType = type;
            so.requiredAmount = requiredAmount;
            so.rewardCoins = 500;
            so.rewardXP = 25;
            so.isPartOfArc = isPartOfArc;
            so.merchantID = merchantID;
            createdSOs.Add(so);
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
        public void MissionsTabs_EnCurso_Completadas_Comerciantes_HaveMin14Pt()
        {
            AddQuest("story_1", "Cocinar 2 platos", QuestCategory.Historia, requiredAmount: 2, currentProgress: 1);
            AddQuest("merch_1", "Encargo de Elena", QuestCategory.Comerciante, requiredAmount: 2, currentProgress: 1, isPartOfArc: true, merchantID: "elena");
            AddQuest("done_1", "Primer plato", QuestCategory.Historia, requiredAmount: 1, currentProgress: 1, isCompleted: true);

            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(content);

            phone.SelectMissionTab(PhoneUIController.MissionTab.EnCurso);
            Assert.AreEqual(PhoneUIController.MissionTab.Historia, phone.CurrentMissionTab);

            string[] pillNames = { "Pill_Historia", "Pill_Comerciantes", "Pill_Diarias", "Pill_Hechas" };
            for (int i = 0; i < pillNames.Length; i++)
            {
                Transform pill = FindDescendant(content, pillNames[i]);
                Assert.IsNotNull(pill, $"Falta pestaña {pillNames[i]}");
                Text txt = pill.GetComponentInChildren<Text>(true);
                Assert.IsNotNull(txt);
                Assert.GreaterOrEqual(txt.fontSize, 14, $"{pillNames[i]} debe tener fontSize >= 14 pt");
                if (txt.resizeTextForBestFit)
                {
                    Assert.GreaterOrEqual(txt.resizeTextMinSize, 14, $"{pillNames[i]} min best-fit debe ser >= 14 pt");
                }
            }

            LayoutElement comerciantesLe = FindDescendant(content, "Pill_Comerciantes").GetComponent<LayoutElement>();
            Assert.IsNotNull(comerciantesLe);
            Assert.Greater(comerciantesLe.flexibleWidth, 1.4f, "Comerciantes necesita ancho extra para no cortarse.");

            phone.SelectMissionTab(PhoneUIController.MissionTab.Completadas);
            Assert.AreEqual(PhoneUIController.MissionTab.Hechas, phone.CurrentMissionTab);
            Assert.IsNotNull(FindDescendant(content, "QuestCard_done_1"));

            phone.SelectMissionTab(PhoneUIController.MissionTab.Comerciantes);
            Assert.AreEqual(PhoneUIController.MissionTab.Comerciantes, phone.CurrentMissionTab);
            Assert.IsNotNull(FindDescendant(content, "QuestCard_merch_1"));
        }

        [Test]
        public void ClaimButton_DoubleTap_OnlyClaimsOnceAndRefreshes()
        {
            ActiveQuest ready = AddQuest("story_claim", "Servir 2 platos", QuestCategory.Historia, requiredAmount: 2, currentProgress: 2);
            phone.ShowMissions();

            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Transform card = FindDescendant(content, "QuestCard_story_claim");
            Assert.IsNotNull(card);

            Transform claimTr = FindDescendant(card, "PillBtn_Cobrar");
            Assert.IsNotNull(claimTr, "La misión lista debe mostrar el botón Cobrar.");
            Button claimBtn = claimTr.GetComponent<Button>();
            Assert.IsNotNull(claimBtn);

            int completedCalls = 0;
            Action<QuestSO> onCompleted = _ => completedCalls++;
            GameEvents.OnQuestCompleted += onCompleted;
            try
            {
                claimBtn.onClick.Invoke();
                claimBtn.onClick.Invoke();
            }
            finally
            {
                GameEvents.OnQuestCompleted -= onCompleted;
            }

            Assert.IsTrue(ready.isCompleted);
            Assert.AreEqual(1, completedCalls, "El doble toque en Cobrar no debe completar ni premiar dos veces.");
            Assert.IsFalse(claimBtn.interactable, "El botón Cobrar debe quedar deshabilitado tras el primer toque.");
            Assert.AreEqual(0, PhoneUIController.GetClaimableMissionsCount(questMgr));
            Assert.IsNotNull(FindDescendant(content, "QuestRewardSummary"), "Debe refrescar a la vista de recompensa.");
        }

        [Test]
        public void CityLockedQuest_IsNotClaimableInPhoneMissions()
        {
            cityConfig.mode = CityAccessMode.Bloqueada;
            ActiveQuest cityDaily = AddQuest(
                "daily_city_bound",
                "Hablar con comerciante en plaza",
                QuestCategory.Diaria,
                QuestType.StartMerchantMission,
                requiredAmount: 1,
                currentProgress: 1);

            Assert.IsTrue(QuestManager.IsCityBoundDailyQuest(cityDaily.questData));
            Assert.IsFalse(PhoneUIController.CanClaimMissionInPhone(questMgr, cityDaily),
                "Con ciudad bloqueada, una misión de ciudad no debe ser cobrable en el teléfono.");
            Assert.AreEqual(0, PhoneUIController.GetClaimableMissionsCount(questMgr));

            phone.SelectMissionTab(PhoneUIController.MissionTab.Diarias);
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Transform card = FindDescendant(content, "QuestCard_daily_city_bound");
            Assert.IsNull(card,
                "Con ciudad bloqueada, una diaria de mapa/ciudad no debe aparecer en la lista (no es cobrable ni accionable).");
        }

        [Test]
        public void RecipeBook_LockedRecipe_ShowsLevelAndStation_NoWhiteSquare_AndRectMask2D()
        {
            RecipeSO locked = ScriptableObject.CreateInstance<RecipeSO>();
            locked.recipeID = "rec_qa_locked";
            locked.recipeName = "Pastel QA";
            locked.unlockLevel = 4;
            locked.requiredStation = StationType.Horno;
            locked.discoveryMode = RecipeDiscoveryMode.Automatico;
            locked.icon = null;
            locked.finishedDishSprite = null;
            createdSOs.Add(locked);
            recipeMgr.allRecipes.Add(locked);

            phone.ShowRecipeBook();

            ScrollRect scroll = GetPrivateField<ScrollRect>(phone, "contentScroll");
            Assert.IsNotNull(scroll);
            Assert.IsNotNull(scroll.viewport);
            Assert.IsNotNull(scroll.viewport.GetComponent<RectMask2D>(), "El viewport del scroll debe tener RectMask2D.");

            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Transform row = FindDescendant(content, "RecipeBook_rec_qa_locked");
            Assert.IsNotNull(row);

            Transform iconTr = FindDescendant(row, "RecipeIcon");
            Assert.IsNotNull(iconTr);
            Image iconImg = iconTr.GetComponent<Image>();
            Assert.IsNotNull(iconImg);
            if (iconImg.sprite == null)
            {
                Assert.IsFalse(iconImg.enabled, "Si no hay sprite de receta/candado, la imagen debe deshabilitarse para no mostrar cuadro blanco.");
            }

            List<string> rowTexts = CollectTexts(row);
            Assert.IsTrue(rowTexts.Exists(t => t.Contains("Nivel 4") && t.Contains("Horno")),
                "La fila de receta bloqueada debe mostrar su nivel y estación requerida.");

            phone.ShowRecipeBookPage(locked);
            List<string> pageTexts = CollectTexts(content);
            Assert.IsTrue(pageTexts.Exists(t => t.Contains("Nivel mínimo: 4") && t.Contains("Estación requerida: Horno")),
                "La ficha de receta bloqueada debe mostrar nivel mínimo y estación requerida.");
        }

        [Test]
        public void RecipeBook_NavigateBack_NeverLeavesEmptyScreen()
        {
            phone.ShowRecipeBookPage(null);
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.Greater(content.childCount, 0, "ShowRecipeBookPage(null) debe caer al recetario con contenido.");
            Assert.AreEqual(PhoneUIController.View.Recetario, GetPrivateField<PhoneUIController.View>(phone, "currentView"));

            phone.ShowRecipeBookExperiment();
            Assert.AreEqual(PhoneUIController.View.RecetarioLaboratorio, GetPrivateField<PhoneUIController.View>(phone, "currentView"));

            InvokePrivateMethod(phone, "NavigateBack");
            Assert.AreEqual(PhoneUIController.View.Recetario, GetPrivateField<PhoneUIController.View>(phone, "currentView"));
            Assert.Greater(content.childCount, 0, "Volver desde Laboratorio no debe dejar el recetario vacío.");

            InvokePrivateMethod(phone, "NavigateBack");
            Assert.AreEqual(PhoneUIController.View.Inicio, GetPrivateField<PhoneUIController.View>(phone, "currentView"));
            Assert.Greater(content.childCount, 0, "Volver desde Recetario debe mostrar Inicio con contenido.");
        }

        private static List<string> CollectTexts(Transform root)
        {
            var result = new List<string>();
            if (root == null) return result;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] != null && !string.IsNullOrEmpty(texts[i].text))
                {
                    result.Add(texts[i].text);
                }
            }
            return result;
        }

        private static Transform FindDescendant(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return fi != null ? (T)fi.GetValue(target) : default;
        }

        private static void InvokePrivateMethod(object target, string methodName)
        {
            MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(mi, $"{target.GetType().Name}.{methodName} not found");
            mi.Invoke(target, null);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null) fi.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(Type type, string memberName, object value)
        {
            PropertyInfo pi = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (pi != null && pi.SetMethod != null)
            {
                pi.SetValue(null, value);
                return;
            }
            SetStaticField(type, memberName, value);
        }
    }
}
#endif
