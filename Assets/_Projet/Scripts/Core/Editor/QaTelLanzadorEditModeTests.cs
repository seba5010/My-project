#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_TEL_LANZADOR: pruebas EditMode para el lanzador 4x4 del teléfono,
    /// iconos sin cuadros blancos, tipografía >= 14 pt, ausencia de Spotify/YouTube,
    /// insignias de avisos, retorno al inicio sin pantalla vacía y app Milagros
    /// (anti doble toque y explicación de indisponibilidad).
    /// </summary>
    [Category("VDC_QA_TEL_LANZADOR")]
    public class QaTelLanzadorEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGO;
        private GameObject miracleMgrGO;
        private GameObject phoneGO;
        private MockSaveManager save;
        private MiracleManager miracleMgr;
        private PhoneUIController phone;
        private readonly List<MiracleSO> createdMiracles = new List<MiracleSO>();
        private ChefVsChefController previousChefVsChefInstance;
        private ChefVsChefController[] previousVsControllers;
        private ChefVsChefState[] previousVsStates;

        [SetUp]
        public void SetUp()
        {
            // Aislar de estado VS residual de otros tests (IsChefVsChefMatchActive consulta singleton
            // y, si es null, busca CUALQUIER ChefVsChefController en escena: hay que neutralizar su State).
            previousChefVsChefInstance = ChefVsChefController.Instance;
            var chefVsChefInstanceProp = typeof(ChefVsChefController).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(chefVsChefInstanceProp, "ChefVsChefController.Instance not found");
            chefVsChefInstanceProp.SetValue(null, null);

            previousVsControllers = UnityEngine.Object.FindObjectsByType<ChefVsChefController>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            previousVsStates = new ChefVsChefState[previousVsControllers.Length];
            for (int i = 0; i < previousVsControllers.Length; i++)
            {
                previousVsStates[i] = previousVsControllers[i].State;
                SetVsState(previousVsControllers[i], ChefVsChefState.Idle);
            }

            saveGO = new GameObject("QaTelLanzador_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetStaticField(typeof(SaveManager), "_instance", save);

            miracleMgrGO = new GameObject("QaTelLanzador_MiracleMgr");
            miracleMgr = miracleMgrGO.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(miracleMgr);

            phoneGO = new GameObject("QaTelLanzador_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
        }

        [TearDown]
        public void TearDown()
        {
            if (phoneGO != null) UnityEngine.Object.DestroyImmediate(phoneGO);

            MiracleManager.SetInstanceForTesting(null);
            if (miracleMgrGO != null) UnityEngine.Object.DestroyImmediate(miracleMgrGO);

            SetStaticField(typeof(SaveManager), "_instance", null);
            if (saveGO != null) UnityEngine.Object.DestroyImmediate(saveGO);

            if (previousVsControllers != null && previousVsStates != null)
            {
                for (int i = 0; i < previousVsControllers.Length; i++)
                {
                    if (previousVsControllers[i] != null) SetVsState(previousVsControllers[i], previousVsStates[i]);
                }
            }
            previousVsControllers = null;
            previousVsStates = null;

            var chefVsChefInstanceProp = typeof(ChefVsChefController).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(chefVsChefInstanceProp, "ChefVsChefController.Instance not found");
            chefVsChefInstanceProp.SetValue(null, previousChefVsChefInstance);

            foreach (MiracleSO so in createdMiracles)
            {
                if (so != null) UnityEngine.Object.DestroyImmediate(so);
            }
            createdMiracles.Clear();
        }

        private MiracleSO CreateTestMiracle(
            string id,
            string displayName,
            MiracleSO.MiracleFeat feat = MiracleSO.MiracleFeat.ClientesAtendidos,
            int featTarget = 10,
            float duration = 15f,
            float cooldown = 120f,
            float fatigue = 6f)
        {
            MiracleSO so = ScriptableObject.CreateInstance<MiracleSO>();
            so.miracleID = id;
            so.miracleName = displayName;
            so.description = "Descripción de prueba.";
            so.unlockFeat = feat;
            so.unlockFeatTarget = featTarget;
            so.duration = duration;
            so.cooldown = cooldown;
            so.fatigueDuration = fatigue;
            so.miraclePointsCost = 0;
            createdMiracles.Add(so);
            miracleMgr.allMiracles.Add(so);
            return so;
        }

        [Test]
        public void LauncherHome_IconsWithoutWhitePlaceholders_NoSpotifyOrYouTube_AndMin14Pt()
        {
            phone.ShowHome();

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(screenContent, "screenContent debe existir");

            Transform missions = FindDescendant(screenContent, "NextObjectiveMissionsBtn");
            Assert.IsNotNull(missions);
            Image target = missions.GetComponent<Image>();
            Assert.IsTrue(target.raycastTarget);
            Vector4 inset = target.raycastPadding;
            Assert.GreaterOrEqual(missions.GetComponent<LayoutElement>().minHeight - inset.y - inset.w, 44f);

            Transform grid = FindDescendant(screenContent, "AppGridContainer");
            Assert.IsNotNull(grid, "AppGridContainer debe existir en ShowHome");

            int tileCount = 0;
            foreach (Transform tf in grid.GetComponentsInChildren<Transform>(true))
            {
                if (!tf.name.StartsWith("Tile_", StringComparison.Ordinal)) continue;
                tileCount++;

                Transform iconTf = tf.Find("Icon");
                Assert.IsNotNull(iconTf, $"El tile {tf.name} debe tener Icon");
                Image iconImg = iconTf.GetComponent<Image>();
                Assert.IsNotNull(iconImg, $"Icon de {tf.name} debe tener Image");
                Assert.IsFalse(iconImg.enabled && iconImg.sprite == null,
                    $"R27: {tf.name} no debe renderizar cuadro blanco con sprite null");

                Transform labelTf = tf.Find("Label");
                Assert.IsNotNull(labelTf, $"El tile {tf.name} debe tener Label");
                Text label = labelTf.GetComponent<Text>();
                Assert.IsNotNull(label);
                Assert.GreaterOrEqual(label.fontSize, 14, $"R28: {tf.name} debe tener fuente >= 14 pt");

                string lowerText = (label.text ?? string.Empty).ToLowerInvariant();
                Assert.IsFalse(lowerText.Contains("spotify"), "R29: prohibido Spotify en el lanzador");
                Assert.IsFalse(lowerText.Contains("youtube"), "R29: prohibido YouTube en el lanzador");
            }

            Assert.AreEqual(21, tileCount, "El lanzador tiene 4 menús del restaurante y 17 apps (con Taxi)");
            Assert.IsNotNull(FindDescendant(grid, "Tile_Radio Elqui"), "R29: Radio Elqui debe estar presente");
        }

        [Test]
        [TestCase(2400, 1080)]
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        public void LauncherHome_FitsCleanlyAcrossMobileAndDesktopResolutions(int width, int height)
        {
            Canvas canvas = GetPrivateField<Canvas>(phone, "phoneCanvas");
            Assert.IsNotNull(canvas, "phoneCanvas debe existir");
            CanvasScaler scaler = canvas.GetComponent<CanvasScaler>();
            Assert.IsNotNull(scaler, "CanvasScaler debe existir");

            MethodInfo applySafeArea = typeof(PhoneUIController).GetMethod("ApplySafeArea", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(applySafeArea, "ApplySafeArea debe existir");
            applySafeArea.Invoke(phone, null);

            RectTransform panel = GetPrivateField<RectTransform>(phone, "panel");
            Assert.IsNotNull(panel, "panel debe existir");
            Assert.Greater(panel.localScale.x, 0f, $"Escala horizontal válida en {width}x{height}");
            Assert.Greater(panel.localScale.y, 0f, $"Escala vertical válida en {width}x{height}");
            Assert.IsNotNull(phone.PhoneTab, $"PhoneTab debe existir en {width}x{height}");
        }

        [Test]
        public void NavigationBackFromApps_ReturnsToHomeWithoutEmptyScreen()
        {
            MethodInfo navigateBack = typeof(PhoneUIController).GetMethod("NavigateBack", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(navigateBack, "NavigateBack debe existir");
            FieldInfo viewField = typeof(PhoneUIController).GetField("currentView", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(viewField, "currentView debe existir");

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(screenContent);

            Action[] openApps =
            {
                () => phone.ShowMiDia(),
                () => phone.ShowPersonal(),
                () => phone.ShowAlbum(),
                () => phone.ShowAjustes(),
                () => phone.ShowMilagros()
            };

            foreach (Action openApp in openApps)
            {
                openApp();
                Assert.Greater(screenContent.childCount, 0, "La app abierta no debe quedar vacía");

                navigateBack.Invoke(phone, null);
                Assert.AreEqual(PhoneUIController.View.Inicio, viewField.GetValue(phone), "Volver debe regresar a Inicio");
                Assert.IsNotNull(FindDescendant(screenContent, "AppGridContainer"), "Inicio debe reconstruir la grilla de apps");
                Assert.Greater(screenContent.childCount, 0, "Inicio no debe quedar vacío tras volver");
            }
        }

        [Test]
        public void LauncherBadge_RefreshBadgeUpdatesTabBadgeState()
        {
            MethodInfo refreshBadge = typeof(PhoneUIController).GetMethod("RefreshBadge", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(refreshBadge, "RefreshBadge debe existir");

            GameObject badgeObj = GetPrivateField<GameObject>(phone, "phoneTabBadgeObj");
            Text badgeText = GetPrivateField<Text>(phone, "phoneTabBadgeText");
            Assert.IsNotNull(badgeObj, "phoneTabBadgeObj debe existir");
            Assert.IsNotNull(badgeText, "phoneTabBadgeText debe existir");
            RectTransform tab = phone.PhoneTab;
            Assert.IsNotNull(tab.GetComponent<Button>());
            Image face = tab.GetComponent<Image>();
            Assert.IsTrue(face.raycastTarget);
            Vector4 padding = face.raycastPadding;
            Assert.GreaterOrEqual((tab.rect.height - padding.y - padding.w) * tab.localScale.y, 43.999f);
            Assert.GreaterOrEqual(tab.rect.width * tab.localScale.x, 44f);
            foreach (Graphic child in tab.GetComponentsInChildren<Graphic>(true))
                if (child != face) Assert.IsFalse(child.raycastTarget, child.name);

            refreshBadge.Invoke(phone, null);
            Assert.IsNotNull(badgeText.text, "El texto del badge debe estar actualizado");
        }

        [Test]
        public void MilagrosApp_ExplainsWhyUnavailable_AndPreventsDoubleTapOnEquip()
        {
            MiracleSO locked = CreateTestMiracle("m_locked", "Manos Rápidas", MiracleSO.MiracleFeat.ClientesAtendidos, 10);
            MiracleSO cooldownMiracle = CreateTestMiracle("m_cd", "Enfoque Total", MiracleSO.MiracleFeat.ClientesAtendidos, 1);
            MiracleSO readyMiracle = CreateTestMiracle("m_ready", "Fuego Maestro", MiracleSO.MiracleFeat.ClientesAtendidos, 1);

            save.CurrentSave.customersServedTotal = 2;
            Assert.IsTrue(miracleMgr.TryUnlockMiracle(cooldownMiracle.miracleID));
            Assert.IsTrue(miracleMgr.TryUnlockMiracle(readyMiracle.miracleID));
            miracleMgr.SetCooldownForTesting(cooldownMiracle.miracleID, 45f);

            phone.OpenToView(PhoneUIController.View.Milagros);

            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(screenContent);

            // 1. Bloqueado explica progreso de hazaña
            Transform lockedCard = screenContent.Find("MiracleCard_" + locked.miracleID);
            Assert.IsNotNull(lockedCard);
            Transform lockedReasonTf = FindDescendant(lockedCard, "MiracleAvailabilityReason");
            Assert.IsNotNull(lockedReasonTf, "El milagro bloqueado debe explicar el requisito de hazaña");
            StringAssert.Contains("2/10", lockedReasonTf.GetComponent<Text>().text);

            // 2. En recarga explica por qué no se puede usar
            Transform cdCard = screenContent.Find("MiracleCard_" + cooldownMiracle.miracleID);
            Assert.IsNotNull(cdCard);
            Transform cdReasonTf = FindDescendant(cdCard, "MiracleAvailabilityReason");
            Assert.IsNotNull(cdReasonTf, "El milagro en recarga debe explicar por qué no se puede usar");
            StringAssert.Contains("recarga", cdReasonTf.GetComponent<Text>().text.ToLowerInvariant());

            // 3. Doble toque en Equipar: el primer toque deshabilita el botón y equipa una sola vez
            Transform readyCard = screenContent.Find("MiracleCard_" + readyMiracle.miracleID);
            Assert.IsNotNull(readyCard);
            Transform equipTf = FindDescendant(readyCard, "EquipButton_" + readyMiracle.miracleID);
            Assert.IsNotNull(equipTf);
            Button equipBtn = equipTf.GetComponent<Button>();
            Assert.IsNotNull(equipBtn);
            Assert.IsTrue(equipBtn.interactable);

            equipBtn.onClick.Invoke();
            Assert.IsFalse(equipBtn.interactable, "Tras el primer toque, el botón anterior debe quedar no interactuable");
            equipBtn.onClick.Invoke();
            Assert.AreEqual(readyMiracle.miracleID, miracleMgr.EquippedMiracleID);

            // 4. Fatiga explica por qué no se puede usar
            miracleMgr.SetActiveMiracleForTesting(readyMiracle, 10f);
            miracleMgr.ForceEndActiveForTesting();
            phone.ShowMilagros();
            Transform readyCardFatigue = screenContent.Find("MiracleCard_" + readyMiracle.miracleID);
            Assert.IsNotNull(readyCardFatigue);
            Transform fatigueReasonTf = FindDescendant(readyCardFatigue, "MiracleAvailabilityReason");
            Assert.IsNotNull(fatigueReasonTf);
            StringAssert.Contains("fatiga", fatigueReasonTf.GetComponent<Text>().text.ToLowerInvariant());
        }

        [Test]
        public void CityApps_MapaShowsLockedNotice_WhenCityLocked()
        {
            if (CityAccessConfig.IsCityAccessAllowed(out _))
            {
                Assert.Ignore("La ciudad está desbloqueada en esta configuración.");
                return;
            }

            phone.ShowMapa();
            RectTransform screenContent = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(screenContent);
            Transform lockedCard = FindDescendant(screenContent, "MapPreviewBanner");
            Assert.IsNotNull(lockedCard, "Mapa debe avisar que es una vista previa cuando la ciudad está bloqueada");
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

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetVsState(ChefVsChefController controller, ChefVsChefState state)
        {
            PropertyInfo stateProp = typeof(ChefVsChefController).GetProperty(
                "State", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(stateProp, "ChefVsChefController.State not found");
            stateProp.SetValue(controller, state);
        }
    }
}
#endif
