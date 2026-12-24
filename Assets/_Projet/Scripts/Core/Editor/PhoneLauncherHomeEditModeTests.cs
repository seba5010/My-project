#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Environment;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-PH-03: Lanzador 4x4 del teléfono, barra de estado (reloj, fase sol/atardecer/luna,
    /// oro y estrellas), widget Próximo objetivo + clima/estación/evento, contadores dinámicos
    /// (Misiones listas para cobrar, Mensajes no leídos, Diarias pendientes) y stubs PH-04.
    /// </summary>
    [Category("VDC_PH_03_PHONE_LAUNCHER")]
    public class PhoneLauncherHomeEditModeTests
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
        private GameObject msgGO;
        private GameObject seasonGO;
        private MockSaveManager save;
        private QuestManager questMgr;
        private PhoneUIController phone;
        private readonly List<Object> createdAssets = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            saveGO = new GameObject("PhoneLauncherTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave.coins = 12500;
            save.CurrentSave.reputation = 50; // 2.5 estrellas (20 rep por estrella)
            SetStaticField(typeof(SaveManager), "_instance", save);

            questGO = new GameObject("PhoneLauncherTest_QuestMgr");
            questMgr = questGO.AddComponent<QuestManager>();
            questMgr.allQuests = new List<QuestSO>();
            questMgr.activeQuests = new List<ActiveQuest>();
            SetStaticPropertyOrField(typeof(QuestManager), "Instance", questMgr);

            phoneGO = new GameObject("PhoneLauncherTest_Phone");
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

            if (msgGO != null)
            {
                SetStaticPropertyOrField(typeof(VillageMessageService), "Instance", null);
                Object.DestroyImmediate(msgGO);
            }

            if (seasonGO != null)
            {
                SetStaticPropertyOrField(typeof(SeasonManager), "Instance", null);
                Object.DestroyImmediate(seasonGO);
            }

            SetStaticPropertyOrField(typeof(QuestManager), "Instance", null);
            if (questGO != null) Object.DestroyImmediate(questGO);

            SetStaticField(typeof(SaveManager), "_instance", null);
            if (saveGO != null) Object.DestroyImmediate(saveGO);

            for (int i = 0; i < createdAssets.Count; i++)
            {
                if (createdAssets[i] != null) Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();
        }

        private ActiveQuest AddTestQuest(
            string id,
            string title,
            QuestCategory category,
            int requiredAmount,
            int currentProgress,
            bool isCompleted = false)
        {
            QuestSO so = ScriptableObject.CreateInstance<QuestSO>();
            so.questID = id;
            so.title = title;
            so.description = "Descripción " + title;
            so.category = category;
            so.requiredAmount = requiredAmount;
            so.rewardCoins = 1000;
            so.rewardXP = 50;
            createdAssets.Add(so);
            questMgr.allQuests.Add(so);

            ActiveQuest aq = new ActiveQuest
            {
                questData = so,
                currentProgress = currentProgress,
                isCompleted = isCompleted,
                isAccepted = true
            };
            questMgr.activeQuests.Add(aq);
            return aq;
        }

        [Test]
        public void ShowHome_Renders16UniformTiles_In4x4Order_AndRespectsR27NullSpriteGuard()
        {
            phone.ShowHome();

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(screenContent);

            Transform grid = FindDescendant(screenContent, "AppGridContainer");
            Assert.IsNotNull(grid, "AppGridContainer debe existir en ShowHome.");

            string[][] expectedRows =
            {
                new[] { "Tile_Tienda", "Tile_Paquetes", "Tile_Radio Elqui", "Tile_Mapa" },
                new[] { "Tile_Misiones", "Tile_Mi día", "Tile_Carta", "Tile_Recetario" },
                new[] { "Tile_Chat", "Tile_Mensajes", "Tile_Personal", "Tile_Álbum" },
                new[] { "Tile_Milagros", "Tile_Mi perfil", "Tile_Multijugador", "Tile_Ajustes" }
            };

            Transform menus = grid.Find("Row0_Apps");
            Assert.IsNotNull(menus, "Los menús del restaurante van en la primera fila.");
            CollectionAssert.AreEqual(new[] { "Tile_Construir", "Tile_Inventario", "Tile_Almacén", "Tile_Banco" },
                new[] { menus.GetChild(0).name, menus.GetChild(1).name, menus.GetChild(2).name, menus.GetChild(3).name });

            int totalTiles = 0;
            for (int r = 0; r < expectedRows.Length; r++)
            {
                Transform row = grid.Find($"Row{r + 1}_Apps");
                Assert.IsNotNull(row, $"Row{r + 1}_Apps debe existir.");
                Assert.AreEqual(4, row.childCount, $"Row{r + 1}_Apps debe tener exactamente 4 baldosas.");

                for (int c = 0; c < 4; c++)
                {
                    Transform tile = row.GetChild(c);
                    Assert.AreEqual(expectedRows[r][c], tile.name, $"Orden incorrecto en fila {r + 1} col {c + 1}.");
                    totalTiles++;

                    Transform iconTr = tile.Find("Icon");
                    Assert.IsNotNull(iconTr, $"{tile.name} debe contener Icon.");
                    Image iconImg = iconTr.GetComponent<Image>();
                    Assert.IsNotNull(iconImg);
                    if (iconImg.sprite == null)
                    {
                        Assert.IsFalse(iconImg.enabled, $"R27: {tile.name} no puede dejar Image visible con sprite null.");
                    }
                }
            }

            Assert.AreEqual(16, totalTiles, "La grilla del lanzador debe tener exactamente 16 baldosas (4x4).");

            // Verificar stubs de PH-04 con título en pantalla
            Text heading = GetPrivateField<Text>(phone, "heading");
            phone.ShowMiDia();
            Assert.AreEqual("MI DÍA", heading.text);
            phone.ShowPersonal();
            Assert.AreEqual("PERSONAL", heading.text);
            phone.ShowAlbum();
            Assert.AreEqual("ÁLBUM", heading.text);
            phone.ShowAjustes();
            Assert.AreEqual("AJUSTES", heading.text);
        }

        [Test]
        public void ShowHome_MissionsBadge_ReflectsOnlyClaimableQuests_AndMissionsTabCountsPendingDailies()
        {
            // 1 historia en progreso (no cobrable), 1 historia lista para cobrar, 1 ya completada, 2 diarias pendientes
            AddTestQuest("story_in_progress", "Abrir cocina", QuestCategory.Historia, 5, 2, false);
            AddTestQuest("story_ready_1", "Servir completos", QuestCategory.Historia, 3, 3, false);
            AddTestQuest("story_done", "Misión previa", QuestCategory.Historia, 1, 1, true);
            AddTestQuest("daily_01", "Encargo diario 1", QuestCategory.Diaria, 2, 0, false);
            AddTestQuest("daily_02", "Encargo diario 2", QuestCategory.Diaria, 2, 1, false);

            phone.ShowHome();

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Transform missionsTile = FindDescendant(screenContent, "Tile_Misiones");
            Assert.IsNotNull(missionsTile);

            Transform badge = missionsTile.Find("Badge");
            Assert.IsNotNull(badge, "Tile_Misiones debe mostrar badge cuando hay misiones listas para cobrar.");
            Text badgeTxt = badge.GetComponentInChildren<Text>();
            Assert.AreEqual("1", badgeTxt.text, "El badge de Misiones debe reflejar solo las listas para cobrar (1), no todas las activas.");

            // Hacer cobrable también una diaria -> debe subir a 2
            questMgr.activeQuests[3].currentProgress = 2;
            phone.ShowHome();
            missionsTile = FindDescendant(screenContent, "Tile_Misiones");
            badgeTxt = missionsTile.Find("Badge").GetComponentInChildren<Text>();
            Assert.AreEqual("2", badgeTxt.text, "El badge de Misiones debe actualizarse a 2 listas para cobrar.");

            // Verificar contador de Diarias pendientes dentro de Misiones
            phone.ShowMissions();
            Transform diariasPill = FindDescendant(screenContent, "Pill_Diarias");
            Assert.IsNotNull(diariasPill);
            Transform diariasBadge = diariasPill.Find("Badge");
            Assert.IsNotNull(diariasBadge, "La pestaña Diarias en Misiones debe mostrar badge de diarias pendientes.");
            Assert.AreEqual("2", diariasBadge.GetComponentInChildren<Text>().text);
        }

        [Test]
        public void ShowHome_StatusBar_Present_WithClockPhaseIconGoldAndStars()
        {
            phone.ShowHome();

            RectTransform panel = GetPrivateField<RectTransform>(phone, "panel");
            Assert.IsNotNull(panel);

            Transform statusBar = FindDescendant(panel, "StatusBar");
            Assert.IsNotNull(statusBar, "La barra de estado superior debe estar presente.");

            Text phaseTxt = FindDescendant(statusBar, "StatusBarPhaseIcon")?.GetComponent<Text>();
            Text clockTxt = FindDescendant(statusBar, "StatusBarClock")?.GetComponent<Text>();
            Text goldTxt = FindDescendant(statusBar, "StatusBarGold")?.GetComponent<Text>();
            Text starsTxt = FindDescendant(statusBar, "StatusBarStars")?.GetComponent<Text>();

            Assert.IsNotNull(phaseTxt, "Debe existir el icono de fase en la barra de estado.");
            Assert.IsNotNull(clockTxt, "Debe existir el reloj en la barra de estado.");
            Assert.IsNotNull(goldTxt, "Debe existir el indicador de oro en la barra de estado.");
            Assert.IsNotNull(starsTxt, "Debe existir el indicador de estrellas en la barra de estado.");

            phone.RefreshStatusBar(9, 15);
            Assert.AreEqual("09:15", clockTxt.text);
            Assert.AreEqual(PhoneUIController.GetDayPhaseIconSymbol(DayPhase.Day), phaseTxt.text);
            Assert.IsTrue(goldTxt.text.Contains("12.500") || goldTxt.text.Contains("12,500") || goldTxt.text.Contains("12500"),
                $"El oro en barra de estado debe reflejar 12500, obtenido: {goldTxt.text}");
            // Las estrellas se formatean en la barra de estado con la cultura activa del jugador
            // (en Chile, es-CL, el separador decimal es la coma: "★ 2,5"). El valor esperado se
            // construye con exactamente el mismo origen y formato que
            // PhoneUIController.RefreshStatusBar ($"★ {stars:0.0}"), sin fijar el texto a mano.
            float expectedStars = ReputationMilestones.ReadCurrentStars();
            Assert.AreEqual(2.5f, expectedStars, 0.0001f, "La reputación de 50 debe equivaler a 2.5 estrellas.");
            Assert.AreEqual($"★ {expectedStars:0.0}", starsTxt.text,
                $"El indicador de estrellas debe usar el mismo formato cultural que la barra de estado (obtenido: {starsTxt.text}).");

            phone.RefreshStatusBar(19, 0);
            Assert.AreEqual("19:00", clockTxt.text);
            Assert.AreEqual(PhoneUIController.GetDayPhaseIconSymbol(DayPhase.Sunset), phaseTxt.text);

            phone.RefreshStatusBar(22, 30);
            Assert.AreEqual("22:30", clockTxt.text);
            Assert.AreEqual(PhoneUIController.GetDayPhaseIconSymbol(DayPhase.Night), phaseTxt.text);
        }

        [Test]
        public void ShowHome_ReplacesBannerWithNextObjectiveWidget_AndShowsSeasonEventLine()
        {
            ActiveQuest expected = AddTestQuest("story_next", "Preparar Cazuela", QuestCategory.Historia, 4, 1, false);
            AddTestQuest("daily_other", "Encargo secundario", QuestCategory.Diaria, 2, 0, false);

            seasonGO = new GameObject("PhoneLauncherTest_SeasonMgr");
            SeasonManager seasonMgr = seasonGO.AddComponent<SeasonManager>();
            SetStaticPropertyOrField(typeof(SeasonManager), "Instance", seasonMgr);

            SeasonSO summer = ScriptableObject.CreateInstance<SeasonSO>();
            summer.seasonID = "verano";
            summer.seasonName = "Verano Elquino";
            createdAssets.Add(summer);

            SeasonalEvent vendimia = new SeasonalEvent
            {
                eventID = "evt_vendimia",
                eventName = "Fiesta de la Vendimia"
            };
            SetPrivateField(seasonMgr, "currentSeason", summer);
            SetPrivateField(seasonMgr, "activeEvents", new List<SeasonalEvent> { vendimia });

            phone.ShowHome();

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNull(FindDescendant(screenContent, "HomeBanner"), "El antiguo banner de platos debe reemplazarse.");

            Transform widget = FindDescendant(screenContent, "NextObjectiveWidget");
            Assert.IsNotNull(widget, "Debe existir NextObjectiveWidget en ShowHome.");

            ActiveQuest trackerSelected = QuestHUDTrackerUI.SelectPrimaryActiveQuest(questMgr);
            Assert.AreSame(expected, trackerSelected);

            Text titleTxt = FindDescendant(widget, "NextObjectiveTitle")?.GetComponent<Text>();
            Assert.IsNotNull(titleTxt);
            Assert.AreEqual(trackerSelected.questData.title, titleTxt.text,
                "El widget debe mostrar el mismo objetivo seleccionado por QuestHUDTrackerUI.");

            Text climateTxt = FindDescendant(widget, "ClimateSeasonLine")?.GetComponent<Text>();
            Assert.IsNotNull(climateTxt);
            StringAssert.Contains("Verano Elquino", climateTxt.text);
            StringAssert.Contains("Fiesta de la Vendimia", climateTxt.text);

            Button missionsBtn = FindDescendant(widget, "NextObjectiveMissionsBtn")?.GetComponent<Button>();
            Assert.IsNotNull(missionsBtn, "El widget debe incluir botón directo a Misiones.");
            missionsBtn.onClick.Invoke();
            Text heading = GetPrivateField<Text>(phone, "heading");
            Assert.AreEqual("MISIONES DE LA VILLA", heading.text);
        }

        [Test]
        public void ShowHome_MessagesBadge_ReflectsUnreadMessagesCount()
        {
            msgGO = new GameObject("PhoneLauncherTest_MsgService");
            VillageMessageService msgService = msgGO.AddComponent<VillageMessageService>();
            SetStaticPropertyOrField(typeof(VillageMessageService), "Instance", msgService);

            msgService.QueueMessage(new VillageMessage { messageId = "m1", senderFictionalName = "Elena", text = "Hola", isRead = false });
            msgService.QueueMessage(new VillageMessage { messageId = "m2", senderFictionalName = "Bruno", text = "Pedido", isRead = false });
            msgService.QueueMessage(new VillageMessage { messageId = "m3", senderFictionalName = "Marina", text = "Leído", isRead = true });

            phone.ShowHome();

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Transform messagesTile = FindDescendant(screenContent, "Tile_Mensajes");
            Assert.IsNotNull(messagesTile);
            Transform badge = messagesTile.Find("Badge");
            Assert.IsNotNull(badge, "Tile_Mensajes debe mostrar badge cuando existen mensajes no leídos.");
            Assert.AreEqual("2", badge.GetComponentInChildren<Text>().text);
        }

        private static Transform FindDescendant(Transform root, string targetName)
        {
            if (root == null) return null;
            if (root.name == targetName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(root.GetChild(i), targetName);
                if (found != null) return found;
            }
            return null;
        }

        private static T GetPrivateField<T>(object instance, string fieldName)
        {
            FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró campo privado {fieldName}.");
            return (T)field.GetValue(instance);
        }

        private static void SetPrivateField(object instance, string fieldName, object value)
        {
            FieldInfo field = instance.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró campo privado {fieldName}.");
            field.SetValue(instance, value);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró campo estático {type.Name}.{fieldName}.");
            field.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(System.Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.SetMethod != null)
            {
                prop.SetValue(null, value);
                return;
            }

            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic)
                             ?? type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(backing, $"No se encontró propiedad/campo estático {type.Name}.{memberName}.");
            backing.SetValue(null, value);
        }

        private static void InvokePrivateMethod(object instance, string methodName)
        {
            MethodInfo method = instance.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"{instance.GetType().Name}.{methodName} not found");
            method.Invoke(instance, null);
        }
    }
}
#endif
