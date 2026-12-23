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
    /// VDC-L3-07d + L3-07e: enseñanza de Milagros por Don Mateo (solo primera vez, esquina R14)
    /// y app Milagros en PhoneUIController (lista 4+ milagros, R27 iconos null, RectMask2D,
    /// progreso de hazaña y botón Equipar).
    /// </summary>
    [Category("VDC_L3_MIRACLES")]
    public class MiracleTeachingAndPhoneEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGO;
        private GameObject managerGO;
        private GameObject hudGO;
        private GameObject phoneGO;
        private MockSaveManager save;
        private MiracleManager manager;
        private HUDController hud;
        private PhoneUIController phone;
        private readonly List<MiracleSO> createdMiracles = new List<MiracleSO>();
        private bool hadMiracleTaughtPref;
        private int previousMiracleTaughtValue;

        [SetUp]
        public void SetUp()
        {
            hadMiracleTaughtPref = PlayerPrefs.HasKey(HUDController.MiracleTaughtPrefKey);
            previousMiracleTaughtValue = PlayerPrefs.GetInt(HUDController.MiracleTaughtPrefKey, 0);
            PlayerPrefs.DeleteKey(HUDController.MiracleTaughtPrefKey);

            saveGO = new GameObject("MiraclePhoneTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", save);

            managerGO = new GameObject("MiraclePhoneTest_Manager");
            manager = managerGO.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(manager);

            hudGO = new GameObject("MiraclePhoneTest_HUD", typeof(RectTransform));
            hud = hudGO.AddComponent<HUDController>();
            InvokePrivateMethod(hud, "Awake");
            InvokePrivateMethod(hud, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            if (hud != null)
            {
                InvokePrivateMethod(hud, "OnDisable");
                InvokePrivateMethod(hud, "OnDestroy");
            }
            if (hudGO != null) Object.DestroyImmediate(hudGO);
            if (phoneGO != null) Object.DestroyImmediate(phoneGO);

            MiracleManager.SetInstanceForTesting(null);
            if (managerGO != null) Object.DestroyImmediate(managerGO);

            SetStaticField(typeof(SaveManager), "_instance", null);
            if (saveGO != null) Object.DestroyImmediate(saveGO);

            foreach (MiracleSO so in createdMiracles)
            {
                if (so != null) Object.DestroyImmediate(so);
            }
            createdMiracles.Clear();

            if (hadMiracleTaughtPref)
                PlayerPrefs.SetInt(HUDController.MiracleTaughtPrefKey, previousMiracleTaughtValue);
            else
                PlayerPrefs.DeleteKey(HUDController.MiracleTaughtPrefKey);
            PlayerPrefs.Save();
        }

        private MiracleSO CreateTestMiracle(
            string id,
            string displayName,
            string desc,
            MiracleSO.MiracleFeat feat = MiracleSO.MiracleFeat.ClientesAtendidos,
            int featTarget = 10,
            float duration = 15f,
            float cooldown = 120f,
            float fatigue = 6f,
            Sprite icon = null)
        {
            MiracleSO so = ScriptableObject.CreateInstance<MiracleSO>();
            so.miracleID = id;
            so.miracleName = displayName;
            so.description = desc;
            so.unlockFeat = feat;
            so.unlockFeatTarget = featTarget;
            so.duration = duration;
            so.cooldown = cooldown;
            so.fatigueDuration = fatigue;
            so.miraclePointsCost = 0;
            so.icon = icon;
            createdMiracles.Add(so);
            manager.allMiracles.Add(so);
            return so;
        }

        private PhoneUIController CreatePhoneController()
        {
            phoneGO = new GameObject("MiraclePhoneTest_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
            return phone;
        }

        [Test]
        public void FirstMiracleUnlock_ShowsDonMateoCornerNotice_OnlyOnce()
        {
            CreateTestMiracle("m_first", "Manos Rápidas", "Cocinas un 35% más rápido durante 15 s.", MiracleSO.MiracleFeat.ClientesAtendidos, 1);
            CreateTestMiracle("m_second", "Enfoque Total", "Más precisión y velocidad al cocinar.", MiracleSO.MiracleFeat.ClientesAtendidos, 2);

            save.CurrentSave.customersServedTotal = 1;
            List<string> firstUnlocked = manager.EvaluateFeatUnlocks();

            Assert.AreEqual(1, firstUnlocked.Count);
            Assert.AreEqual(1, PlayerPrefs.GetInt(HUDController.MiracleTaughtPrefKey, 0));
            Assert.IsTrue(hud.IsNotificationVisible, "Debe mostrarse el aviso de esquina al primer desbloqueo");
            StringAssert.Contains(TutorialManager.MentorName, hud.LastNotificationMessage);
            StringAssert.Contains("Manos Rápidas", hud.LastNotificationMessage);
            StringAssert.Contains("fatiga", hud.LastNotificationMessage.ToLowerInvariant());
            StringAssert.Contains("recarga", hud.LastNotificationMessage.ToLowerInvariant());

            // Verificar anclaje arriba al centro, bajo la barra y fuera del tracker (nunca modal central R14)
            FieldInfo panelField = typeof(HUDController).GetField("notificationPanel", BindingFlags.Instance | BindingFlags.NonPublic);
            GameObject bannerObj = panelField != null ? panelField.GetValue(hud) as GameObject : null;
            Assert.IsNotNull(bannerObj, "El banner de aviso debe existir");
            RectTransform bannerRect = bannerObj.GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(0.5f, 1f), bannerRect.anchorMin);
            Assert.AreEqual(new Vector2(0.5f, 1f), bannerRect.anchorMax);

            // Segundo desbloqueo NO debe repetir la enseñanza
            hud.ShowNotification("Aviso posterior", 2f);
            save.CurrentSave.customersServedTotal = 2;
            List<string> secondUnlocked = manager.EvaluateFeatUnlocks();

            Assert.AreEqual(1, secondUnlocked.Count);
            Assert.AreEqual("Aviso posterior", hud.LastNotificationMessage, "El aviso de Don Mateo solo debe dispararse una vez");
        }

        [Test]
        public void PhoneMiraclesApp_ListsFourOrMoreMiracles_HasRectMask2D_AndHidesNullIcons()
        {
            CreateTestMiracle("m_1", "Manos Rápidas", "Cocinas más rápido.", MiracleSO.MiracleFeat.ClientesAtendidos, 10, 15f, 120f, 6f, null);
            CreateTestMiracle("m_2", "Enfoque Total", "Platos perfectos.", MiracleSO.MiracleFeat.RecetasDesbloqueadas, 6, 20f, 180f, 8f, null);
            CreateTestMiracle("m_3", "Servicio Impecable", "Más velocidad y reputación.", MiracleSO.MiracleFeat.ClientesAtendidos, 50, 20f, 180f, 8f, null);
            CreateTestMiracle("m_4", "Tiempo Lento", "La paciencia baja a la mitad.", MiracleSO.MiracleFeat.NivelAlcanzado, 8, 12f, 300f, 10f, null);

            save.CurrentSave.customersServedTotal = 4;

            PhoneUIController controller = CreatePhoneController();
            controller.ShowHome();

            RectTransform screenContent = GetPrivateField<RectTransform>(controller, "screenContent");
            Assert.IsNotNull(screenContent);
            Assert.IsNotNull(FindDescendant(screenContent, "Tile_Milagros"), "El lanzador del teléfono debe incluir el tile Milagros");

            controller.OpenToView(PhoneUIController.View.Milagros);

            ScrollRect scroll = GetPrivateField<ScrollRect>(controller, "contentScroll");
            Assert.IsNotNull(scroll);
            Assert.IsNotNull(scroll.viewport);
            Assert.IsNotNull(scroll.viewport.GetComponent<RectMask2D>(), "El scroll de la app Milagros debe tener RectMask2D");

            int cardCount = 0;
            for (int i = 0; i < screenContent.childCount; i++)
            {
                if (screenContent.GetChild(i).name.StartsWith("MiracleCard_"))
                    cardCount++;
            }
            Assert.GreaterOrEqual(cardCount, 4, "La app Milagros debe listar al menos 4 milagros");

            Transform firstCard = screenContent.Find("MiracleCard_m_1");
            Assert.IsNotNull(firstCard);

            Transform iconTf = FindDescendant(firstCard, "MiracleIcon");
            Assert.IsNotNull(iconTf);
            Image iconImg = iconTf.GetComponent<Image>();
            Assert.IsNotNull(iconImg);
            Assert.IsFalse(iconImg.enabled, "R27: si el sprite es null, Image.enabled debe ser false");

            bool foundFeatProgress = false;
            foreach (Text txt in firstCard.GetComponentsInChildren<Text>(true))
            {
                if (txt.text != null && txt.text.Contains("4/10"))
                {
                    foundFeatProgress = true;
                    break;
                }
            }
            Assert.IsTrue(foundFeatProgress, "Los milagros bloqueados deben mostrar su progreso de hazaña vía MiracleManager.GetFeatProgress");
        }

        [Test]
        public void PhoneMiraclesApp_EquipButton_ChangesEquippedMiracleID()
        {
            CreateTestMiracle("m_a", "Manos Rápidas", "Cocinas más rápido.");
            CreateTestMiracle("m_b", "Enfoque Total", "Platos perfectos.");
            Assert.IsTrue(manager.TryUnlockMiracle("m_a"));
            Assert.IsTrue(manager.TryUnlockMiracle("m_b"));
            Assert.IsTrue(manager.EquipMiracle("m_a"));
            Assert.AreEqual("m_a", manager.EquippedMiracleID);

            PhoneUIController controller = CreatePhoneController();
            controller.OpenToView(PhoneUIController.View.Milagros);

            RectTransform screenContent = GetPrivateField<RectTransform>(controller, "screenContent");
            Transform equipBtnTf = FindDescendant(screenContent, "EquipButton_m_b");
            Assert.IsNotNull(equipBtnTf, "Debe existir el botón Equipar para m_b");

            Button equipBtn = equipBtnTf.GetComponent<Button>();
            Assert.IsNotNull(equipBtn);
            Assert.IsTrue(equipBtn.interactable, "Un milagro desbloqueado no equipado debe permitir pulsar Equipar");

            equipBtn.onClick.Invoke();

            Assert.AreEqual("m_b", manager.EquippedMiracleID, "Pulsar Equipar debe llamar EquipMiracle y actualizar EquippedMiracleID");
        }

        private static Transform FindDescendant(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindDescendant(root.GetChild(i), exactName);
                if (found != null) return found;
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
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private static void InvokePrivateMethod(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            if (method != null) method.Invoke(target, null);
        }
    }
}
#endif
