using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Tests.EditMode
{
    [TestFixture]
    public class PedidosTelefonoEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData _mockSave = new SaveData { level = 1, hasStartedGame = true };
            public int DirtyCalls { get; private set; }

            public override SaveData CurrentSave
            {
                get => _mockSave;
                set => _mockSave = value;
            }

            public override SaveData SaveData => _mockSave;

            public override void MarkDirty()
            {
                DirtyCalls++;
                isSaveDirty = true;
            }

            public override void RequestSaveSoon(string motivo)
            {
                MarkDirty();
            }
        }

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();
        private MockSaveManager _saveManager;
        private CityAccessConfig _cityConfig;

        [SetUp]
        public void SetUp()
        {
            CleanupExistingSingletons();

            _cityConfig = ScriptableObject.CreateInstance<CityAccessConfig>();
            _cityConfig.mode = CityAccessMode.Bloqueada;
            _cityConfig.requiredLevel = 99;
            _createdObjects.Add(_cityConfig);
            CityAccessConfig.SetOverrideForTests(_cityConfig);

            var saveGo = new GameObject("MockSaveManager_Test");
            _createdObjects.Add(saveGo);
            _saveManager = saveGo.AddComponent<MockSaveManager>();
            SetPrivateStaticField(typeof(SaveManager), "_instance", _saveManager);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                CityAccessConfig.ClearOverrideForTests();

                for (int i = _createdObjects.Count - 1; i >= 0; i--)
                {
                    var obj = _createdObjects[i];
                    if (obj == null) continue;

                    if (obj is GameObject go)
                    {
                        InvokeLifecycleIfPresent(go, "OnDisable");
                        InvokeLifecycleIfPresent(go, "OnDestroy");
                        UnityEngine.Object.DestroyImmediate(go);
                    }
                    else
                    {
                        UnityEngine.Object.DestroyImmediate(obj);
                    }
                }
                _createdObjects.Clear();
            }
            finally
            {
                CleanupExistingSingletons();
            }
        }

        private static void CleanupExistingSingletons()
        {
            DestroySingletonIfAny<PhoneUIController>("active");
            DestroySingletonIfAny<QuestHUDTrackerUI>("<Instance>k__BackingField");
            DestroySingletonIfAny<QuestManager>("<Instance>k__BackingField");
            DestroySingletonIfAny<RecipeManager>("_instance");
            DestroySingletonIfAny<EconomyManager>("<Instance>k__BackingField");
            DestroySingletonIfAny<SaveManager>("_instance");
            CookingStation.allActiveStations.Clear();
        }

        private static void DestroySingletonIfAny<T>(string staticFieldName) where T : MonoBehaviour
        {
            var found = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < found.Length; i++)
            {
                var comp = found[i];
                if (comp == null) continue;
                InvokeMethod(comp, "OnDisable");
                InvokeMethod(comp, "OnDestroy");
                if (comp.gameObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(comp.gameObject);
                }
            }
            SetPrivateStaticField(typeof(T), staticFieldName, null);
        }

        private static void InvokeLifecycleIfPresent(GameObject go, string methodName)
        {
            var behaviours = go.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                if (behaviours[i] != null)
                {
                    InvokeMethod(behaviours[i], methodName);
                }
            }
        }

        private static object InvokeMethod(object target, string methodName, params object[] args)
        {
            if (target == null) return null;
            Type t = target.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            while (t != null)
            {
                MethodInfo mi = t.GetMethod(methodName, flags | BindingFlags.DeclaredOnly);
                if (mi != null && mi.GetParameters().Length == (args?.Length ?? 0))
                {
                    return mi.Invoke(target, args);
                }
                t = t.BaseType;
            }
            return null;
        }

        private static object InvokeStaticMethod(Type type, string methodName, params object[] args)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo mi = type.GetMethod(methodName, flags);
            return mi != null ? mi.Invoke(null, args) : null;
        }

        private static T GetField<T>(object target, string fieldName)
        {
            Type t = target.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            while (t != null)
            {
                FieldInfo fi = t.GetField(fieldName, flags | BindingFlags.DeclaredOnly);
                if (fi != null) return (T)fi.GetValue(target);
                t = t.BaseType;
            }
            return default;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            Type t = target.GetType();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            while (t != null)
            {
                FieldInfo fi = t.GetField(fieldName, flags | BindingFlags.DeclaredOnly);
                if (fi != null)
                {
                    fi.SetValue(target, value);
                    return;
                }
                t = t.BaseType;
            }
        }

        private static void SetPrivateStaticField(Type type, string fieldName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo fi = type.GetField(fieldName, flags);
            if (fi != null) fi.SetValue(null, value);
        }

        private QuestManager CreateQuestManager(params QuestSO[] quests)
        {
            var go = new GameObject("QuestManager_Test");
            _createdObjects.Add(go);
            var qm = go.AddComponent<QuestManager>();
            SetPrivateStaticField(typeof(QuestManager), "<Instance>k__BackingField", qm);
            qm.allQuests = new List<QuestSO>(quests);
            return qm;
        }

        private EconomyManager CreateEconomyManager(int initialCoins = 100)
        {
            var go = new GameObject("EconomyManager_Test");
            _createdObjects.Add(go);
            var em = go.AddComponent<EconomyManager>();
            SetPrivateStaticField(typeof(EconomyManager), "<Instance>k__BackingField", em);
            _saveManager.CurrentSave.coins = initialCoins;
            SetField(em, "coins", initialCoins);
            return em;
        }

        private RecipeManager CreateRecipeManager(params RecipeSO[] recipes)
        {
            var go = new GameObject("RecipeManager_Test");
            _createdObjects.Add(go);
            var rm = go.AddComponent<RecipeManager>();
            SetPrivateStaticField(typeof(RecipeManager), "_instance", rm);
            rm.allRecipes = new List<RecipeSO>(recipes);
            var unlocked = GetField<HashSet<string>>(rm, "unlockedRecipeIDs");
            foreach (var r in recipes)
            {
                if (r != null && !string.IsNullOrEmpty(r.recipeID))
                    unlocked.Add(r.recipeID);
            }
            return rm;
        }

        private CookingStation CreateCookingStation(StationType stationType)
        {
            var go = new GameObject($"Station_{stationType}_Test");
            _createdObjects.Add(go);
            var st = go.AddComponent<CookingStation>();
            st.stationType = stationType;
            CookingStation.allActiveStations.Add(st);
            return st;
        }

        private QuestSO CreateQuestSO(
            string id,
            string title,
            QuestType type,
            QuestCategory category,
            string targetID = "",
            int requiredAmount = 1,
            int rewardCoins = 250,
            int requiredLevel = 1,
            bool isPartOfArc = false,
            string merchantID = "")
        {
            var q = ScriptableObject.CreateInstance<QuestSO>();
            q.questID = id;
            q.title = title;
            q.description = title;
            q.questType = type;
            q.category = category;
            q.targetID = targetID;
            q.requiredAmount = requiredAmount;
            q.rewardCoins = rewardCoins;
            q.rewardXP = 20;
            q.requiredLevel = requiredLevel;
            q.isPartOfArc = isPartOfArc;
            q.merchantID = merchantID;
            if (isPartOfArc && !string.IsNullOrEmpty(merchantID))
            {
                q.parentArcID = merchantID;
            }
            _createdObjects.Add(q);
            return q;
        }

        private RecipeSO CreateRecipeSO(string id, string name, int unlockLevel, StationType station)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = name;
            r.unlockLevel = unlockLevel;
            r.requiredStation = station;
            r.discoveryMode = RecipeDiscoveryMode.Automatico;
            r.hiddenInV1 = false;
            _createdObjects.Add(r);
            return r;
        }

        private PhoneUIController CreatePhoneUIWithCanvas()
        {
            var canvasGo = new GameObject("PhoneCanvas_Root", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            _createdObjects.Add(canvasGo);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);

            var phoneGo = new GameObject("PhoneUI_Test");
            _createdObjects.Add(phoneGo);
            var phone = phoneGo.AddComponent<PhoneUIController>();
            SetPrivateStaticField(typeof(PhoneUIController), "active", phone);
            InvokeMethod(phone, "LoadResources");
            InvokeMethod(phone, "BuildUI");
            InvokeMethod(phone, "OnEnable");
            return phone;
        }

        [Test]
        public void CompleteQuest_NoEntregaRecompensaDosVeces_AlCobrarRapidoORecargar()
        {
            var quest = CreateQuestSO("test_double_claim", "Preparar 1 plato", QuestType.CookDishes, QuestCategory.Historia, "", 1, 300);
            var eco = CreateEconomyManager(100);
            var qm = CreateQuestManager(quest);
            qm.ReloadQuestsFromSave();

            var aq = qm.activeQuests.Find(x => x.questData == quest);
            Assert.IsNotNull(aq);
            aq.currentProgress = 1;
            Assert.IsTrue(qm.IsReadyToClaim(aq));

            // Dos cobros rápidos consecutivos
            qm.CompleteQuest(aq);
            qm.CompleteQuest(aq);

            Assert.AreEqual(400, eco.Coins, "El segundo cobro rápido no debe sumar oro otra vez.");
            Assert.IsTrue(aq.isCompleted);

            // Simular recarga de partida y nuevo intento de cobro
            qm.ReloadQuestsFromSave();
            var reloaded = qm.activeQuests.Find(x => x.questData == quest);
            Assert.IsNotNull(reloaded);
            Assert.IsTrue(reloaded.isCompleted);
            Assert.IsFalse(qm.IsReadyToClaim(reloaded));

            qm.CompleteQuest(reloaded);
            Assert.AreEqual(400, eco.Coins, "Tras recargar no debe volver a entregarse la recompensa.");
        }

        [Test]
        public void ShowMissions_MisionCompletada_ApareceEnPestanaCompletadas()
        {
            var quest = CreateQuestSO("test_completed_tab", "Misión Completa", QuestType.ServeCustomers, QuestCategory.Historia, "", 1, 150);
            CreateEconomyManager(0);
            var qm = CreateQuestManager(quest);
            qm.ReloadQuestsFromSave();

            var aq = qm.activeQuests.Find(x => x.questData == quest);
            aq.currentProgress = 1;
            qm.CompleteQuest(aq);

            var filteredCompletadas = PhoneUIController.FilterMissionsForTab(qm.activeQuests, PhoneUIController.MissionTab.Completadas);
            Assert.IsTrue(filteredCompletadas.Exists(x => x.questData == quest),
                "La misión completada debe aparecer al filtrar por MissionTab.Completadas.");

            var phone = CreatePhoneUIWithCanvas();
            phone.SelectMissionTab(PhoneUIController.MissionTab.Completadas);

            var screenContent = GetField<RectTransform>(phone, "screenContent");
            Transform card = screenContent.Find("QuestCard_test_completed_tab");
            Assert.IsNotNull(card, "La tarjeta de la misión completada debe renderizarse en la pestaña Completadas/Hechas.");
        }

        [Test]
        public void CiudadBloqueada_MisionesDeCiudadNoSeCuelanEnRestaurante()
        {
            _cityConfig.mode = CityAccessMode.Bloqueada;

            var cityNonArcMerchant = CreateQuestSO(
                "city_merchant_non_arc",
                "Visita al puesto de la plaza",
                QuestType.UnlockMerchantRecipe,
                QuestCategory.Comerciante,
                merchantID: "elena",
                isPartOfArc: false);

            var cityImproveRel = CreateQuestSO(
                "city_improve_rel",
                "Conversa en la plaza",
                QuestType.ImproveMerchantRelationship,
                QuestCategory.Secundaria,
                isPartOfArc: false);

            var restaurantStory = CreateQuestSO(
                "rest_story_01",
                "Historia del Restaurante",
                QuestType.ServeCustomers,
                QuestCategory.Historia);

            var qm = CreateQuestManager(cityNonArcMerchant, cityImproveRel, restaurantStory);
            qm.ReloadQuestsFromSave();

            Assert.IsFalse(qm.activeQuests.Exists(q => q.questData == cityNonArcMerchant),
                "Las misiones de comerciante de ciudad no-arco no deben activarse en el restaurante con ciudad bloqueada.");
            Assert.IsFalse(qm.activeQuests.Exists(q => q.questData == cityImproveRel),
                "Las misiones de interacción en ciudad no deben colarse como disponibles en el restaurante.");
            Assert.IsTrue(qm.activeQuests.Exists(q => q.questData == restaurantStory),
                "Las historias del restaurante sí deben activarse.");
        }

        [Test]
        public void PedidoPorTelefono_RechazaPlatoConNivelSuperiorAlDelJugador()
        {
            _saveManager.CurrentSave.level = 1;
            var nivelAltoRecipe = CreateRecipeSO("rec_pastel_test", "Pastel de Choclo", unlockLevel: 5, StationType.Cocina);

            CreateRecipeManager(nivelAltoRecipe);

            var offerNivelAlto = CreateQuestSO(
                "arc_nivel_alto",
                "Pedido especial nivel 5",
                QuestType.CookDishes,
                QuestCategory.Comerciante,
                targetID: "rec_pastel_test",
                requiredLevel: 1,
                isPartOfArc: true,
                merchantID: "elena");

            var qm = CreateQuestManager(offerNivelAlto);
            qm.ReloadQuestsFromSave();

            Assert.IsFalse(qm.AcceptArcQuest(offerNivelAlto),
                "No debe permitir aceptar un pedido por teléfono cuyo plato exige un nivel superior al del jugador.");
        }

        [Test]
        public void EntregarPlatoPedido_AvanzaProgresoDeMisionServeCustomersConTargetID()
        {
            var completo = CreateRecipeSO("rec_completo_test", "Completo Italiano", 1, StationType.Parrilla);
            var cazuela = CreateRecipeSO("rec_cazuela_test", "Cazuela", 1, StationType.Cocina);
            CreateEconomyManager(0);

            var quest = CreateQuestSO(
                "quest_entregar_completo",
                "Sirve 2 Completos",
                QuestType.ServeCustomers,
                QuestCategory.Historia,
                targetID: "rec_completo_test",
                requiredAmount: 2);

            var qm = CreateQuestManager(quest);
            qm.ReloadQuestsFromSave();
            Action<QuestType, string, int, string> handler = (t, id, amt, origin) =>
                InvokeMethod(qm, "HandleQuestProgressWithOrigin", t, id, amt, origin);
            GameEvents.OnQuestProgressMadeWithOrigin += handler;
            try
            {
                var customerGo = new GameObject("Customer_Test");
                _createdObjects.Add(customerGo);
                var customer = customerGo.AddComponent<CustomerController>();

                // Servir primero otro plato distinto -> no debe avanzar
                customer.orderedDish = cazuela;
                InvokeMethod(customer, "TryPayForMeal", false, 0f);
                var aq = qm.activeQuests.Find(x => x.questData == quest);
                Assert.AreEqual(0, aq.currentProgress, "Servir otro plato no debe avanzar la misión específica.");

                // Nuevo cliente que pide el plato correcto
                var customerGo2 = new GameObject("Customer_Test2");
                _createdObjects.Add(customerGo2);
                var customer2 = customerGo2.AddComponent<CustomerController>();
                customer2.orderedDish = completo;
                InvokeMethod(customer2, "TryPayForMeal", false, 0f);

                Assert.AreEqual(1, aq.currentProgress, "Entregar/servir el plato pedido debe avanzar el progreso de la misión.");
            }
            finally
            {
                GameEvents.OnQuestProgressMadeWithOrigin -= handler;
            }
        }

        [Test]
        public void ContadorMisionesHUD_SeActualizaInmediatamenteAlCambiarMisiones()
        {
            var quest = CreateQuestSO("quest_hud_badge", "Objetivo HUD", QuestType.CookDishes, QuestCategory.Historia, "", 1, 100);
            CreateEconomyManager(0);
            var qm = CreateQuestManager(quest);
            qm.ReloadQuestsFromSave();

            var phone = CreatePhoneUIWithCanvas();
            var badgeObj = GetField<GameObject>(phone, "phoneTabBadgeObj");
            var badgeText = GetField<Text>(phone, "phoneTabBadgeText");
            Assert.IsFalse(badgeObj.activeSelf, "Sin misiones listas para cobrar ni paquetes, el badge debe estar oculto.");

            var aq = qm.activeQuests.Find(x => x.questData == quest);
            aq.currentProgress = 1;
            InvokeStaticMethod(typeof(QuestManager), "RaiseQuestsChanged");

            Assert.IsTrue(badgeObj.activeSelf, "El badge del HUD debe activarse inmediatamente al quedar una misión lista para cobrar.");
            Assert.AreEqual("1", badgeText.text);

            // Verificar además que QuestHUDTrackerUI sigue anclado en la esquina superior derecha (R14)
            var trackerGo = new GameObject("QuestHUDTrackerUI_Test", typeof(RectTransform));
            _createdObjects.Add(trackerGo);
            var tracker = trackerGo.AddComponent<QuestHUDTrackerUI>();
            tracker.EnsureLayout();
            Assert.AreEqual(Vector2.one, tracker.trackerCard.anchorMin, "R14: Tracker debe estar en esquina superior derecha.");
            Assert.AreEqual(Vector2.one, tracker.trackerCard.anchorMax, "R14: Tracker debe estar en esquina superior derecha.");
        }
    }
}
