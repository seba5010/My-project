#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Narrative;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-PH-04: Pruebas EditMode para las 4 apps nuevas del teléfono:
    /// Mi día (estadísticas de hoy + historial 7 días en PlayerPrefs VDC_DayHistory),
    /// Personal (ayudante real vs texto de ayuda sin dummy + StaffMenuUI),
    /// Álbum (instanciación segura de AlbumUI + resumen de NotebookService) y
    /// Ajustes (volumen música/efectos + tamaño de texto VDC_TextScale persistidos en PlayerPrefs).
    /// </summary>
    [Category("VDC_PH_04_PHONE_APPS")]
    public class PhoneAppsV2EditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGO;
        private GameObject phoneGO;
        private GameObject audioGO;
        private GameObject workerMgrGO;
        private GameObject workerGO;
        private GameObject opMgrGO;
        private MockSaveManager save;
        private PhoneUIController phone;
        private AudioManager audioMgr;
        private WorkerManager workerMgr;
        private RestaurantOperatingManager opMgr;
        private readonly List<Object> createdAssets = new List<Object>();
        private readonly List<GameObject> extraObjects = new List<GameObject>();

        // Snapshot de PlayerPrefs para no ensuciar el entorno local del desarrollador
        private bool hadHistoryKey;
        private string prevHistory;
        private bool hadMusicKey;
        private float prevMusic;
        private bool hadSfxKey;
        private float prevSfx;
        private bool hadTextScaleKey;
        private float prevTextScale;

        [SetUp]
        public void SetUp()
        {
            hadHistoryKey = PlayerPrefs.HasKey(DayStatsTracker.DayHistoryPrefsKey);
            prevHistory = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);
            hadMusicKey = PlayerPrefs.HasKey(PhoneUIController.MusicVolumePrefsKey);
            prevMusic = PlayerPrefs.GetFloat(PhoneUIController.MusicVolumePrefsKey, 0.8f);
            hadSfxKey = PlayerPrefs.HasKey(PhoneUIController.SfxVolumePrefsKey);
            prevSfx = PlayerPrefs.GetFloat(PhoneUIController.SfxVolumePrefsKey, 0.8f);
            hadTextScaleKey = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            prevTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);

            DayStatsTracker.ClearDayHistory();
            DayStatsTracker.Reset();
            PlayerPrefs.DeleteKey(PhoneUIController.MusicVolumePrefsKey);
            PlayerPrefs.DeleteKey(PhoneUIController.SfxVolumePrefsKey);
            PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            PlayerPrefs.Save();

            saveGO = new GameObject("PhoneAppsTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave.coins = 8500;
            save.CurrentSave.selectedHelperCharacterID = string.Empty;
            SetStaticField(typeof(SaveManager), "_instance", save);

            phoneGO = new GameObject("PhoneAppsTest_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
        }

        [TearDown]
        public void TearDown()
        {
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();

            if (phone != null)
            {
                InvokePrivateMethod(phone, "OnDestroy");
            }
            if (phoneGO != null) Object.DestroyImmediate(phoneGO);

            if (workerGO != null) Object.DestroyImmediate(workerGO);
            if (workerMgrGO != null)
            {
                SetStaticPropertyOrField(typeof(WorkerManager), "Instance", null);
                Object.DestroyImmediate(workerMgrGO);
            }

            if (audioGO != null)
            {
                SetStaticField(typeof(AudioManager), "_instance", null);
                Object.DestroyImmediate(audioGO);
            }

            if (opMgrGO != null)
            {
                SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", null);
                Object.DestroyImmediate(opMgrGO);
            }

            // Limpiar instancias creadas durante el test (ej. AlbumUI_Auto)
            AlbumUI autoAlbum = Object.FindAnyObjectByType<AlbumUI>(FindObjectsInactive.Include);
            if (autoAlbum != null && autoAlbum.gameObject.name == "AlbumUI_Auto")
            {
                Object.DestroyImmediate(autoAlbum.gameObject);
            }

            for (int i = 0; i < extraObjects.Count; i++)
            {
                if (extraObjects[i] != null) Object.DestroyImmediate(extraObjects[i]);
            }
            extraObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", null);
            if (saveGO != null) Object.DestroyImmediate(saveGO);

            for (int i = 0; i < createdAssets.Count; i++)
            {
                if (createdAssets[i] != null) Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();

            // Restaurar PlayerPrefs
            if (hadHistoryKey) PlayerPrefs.SetString(DayStatsTracker.DayHistoryPrefsKey, prevHistory);
            else PlayerPrefs.DeleteKey(DayStatsTracker.DayHistoryPrefsKey);

            if (hadMusicKey) PlayerPrefs.SetFloat(PhoneUIController.MusicVolumePrefsKey, prevMusic);
            else PlayerPrefs.DeleteKey(PhoneUIController.MusicVolumePrefsKey);

            if (hadSfxKey) PlayerPrefs.SetFloat(PhoneUIController.SfxVolumePrefsKey, prevSfx);
            else PlayerPrefs.DeleteKey(PhoneUIController.SfxVolumePrefsKey);

            if (hadTextScaleKey) PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, prevTextScale);
            else PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);

            PlayerPrefs.Save();
        }

        [Test]
        public void DayHistory_AppendsRowOnClose_AndKeepsMaximumSevenEntries()
        {
            // 1. Insertar 9 días consecutivos y verificar tope estricto de 7 (más reciente primero)
            for (int d = 1; d <= 9; d++)
            {
                DayStatsTracker.RecordDayHistory(d, d * 1000, d * 2, d * 150, d % 3, d);
            }

            List<DayStatsTracker.DayHistoryEntry> history = DayStatsTracker.LoadDayHistory();
            Assert.AreEqual(7, history.Count, "El historial debe conservar exactamente 7 días como máximo.");
            Assert.AreEqual(9, history[0].day, "La fila más reciente debe quedar primera.");
            Assert.AreEqual(3, history[6].day, "Los días más antiguos (1 y 2) deben descartarse.");

            string rawJson = PlayerPrefs.GetString(DayStatsTracker.DayHistoryPrefsKey, string.Empty);
            Assert.IsFalse(string.IsNullOrEmpty(rawJson), "El historial debe persistirse en PlayerPrefs bajo VDC_DayHistory.");
            Assert.IsFalse(rawJson.Contains("\n"), "El JSON guardado debe ser compacto (sin prettyPrint).");

            // 2. Verificar que cerrar el restaurante agrega una fila automáticamente
            DayStatsTracker.ClearDayHistory();
            opMgrGO = new GameObject("PhoneAppsTest_OpMgr");
            opMgr = opMgrGO.AddComponent<RestaurantOperatingManager>();
            SetStaticPropertyOrField(typeof(RestaurantOperatingManager), "Instance", opMgr);
            DayStatsTracker.AttachOperatingManager(opMgr);

            opMgr.OpenRestaurant();
            opMgr.CloseRestaurant();

            List<DayStatsTracker.DayHistoryEntry> afterClose = DayStatsTracker.LoadDayHistory();
            Assert.AreEqual(1, afterClose.Count, "Cerrar el restaurante debe agregar 1 fila al historial VDC_DayHistory.");

            // 3. Verificar renderizado de ShowMiDia
            phone.ShowMiDia();
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(content.Find("MiDiaTodayCard"), "ShowMiDia debe renderizar MiDiaTodayCard.");
            Assert.IsNotNull(content.Find("DayHistoryRow_0"), "ShowMiDia debe renderizar al menos DayHistoryRow_0.");
        }

        [Test]
        public void Ajustes_SlidersAndTextScale_PersistInPlayerPrefs_AndApplyToAudioAndFontHelper()
        {
            audioGO = new GameObject("PhoneAppsTest_Audio");
            audioMgr = audioGO.AddComponent<AudioManager>();
            audioMgr.musicSource = audioGO.AddComponent<AudioSource>();
            audioMgr.sfxSource = audioGO.AddComponent<AudioSource>();
            SetStaticField(typeof(AudioManager), "_instance", audioMgr);

            phone.ShowAjustes();
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");
            Assert.IsNotNull(content.Find("SettingsAudioCard"), "ShowAjustes debe renderizar SettingsAudioCard.");
            Assert.IsNotNull(content.Find("SettingsTextScaleCard"), "ShowAjustes debe renderizar SettingsTextScaleCard.");

            Slider musicSlider = FindChildByName<Slider>(content, "MusicVolumeSlider");
            Slider sfxSlider = FindChildByName<Slider>(content, "SfxVolumeSlider");
            Assert.IsNotNull(musicSlider, "Debe existir MusicVolumeSlider.");
            Assert.IsNotNull(sfxSlider, "Debe existir SfxVolumeSlider.");

            musicSlider.value = 0.35f;
            sfxSlider.value = 0.65f;

            Assert.AreEqual(0.35f, PlayerPrefs.GetFloat(PhoneUIController.MusicVolumePrefsKey), 0.001f);
            Assert.AreEqual(0.65f, PlayerPrefs.GetFloat(PhoneUIController.SfxVolumePrefsKey), 0.001f);
            Assert.AreEqual(0.35f, audioMgr.musicSource.volume, 0.001f, "AudioManager.musicSource debe recibir el volumen.");
            Assert.AreEqual(0.65f, audioMgr.sfxSource.volume, 0.001f, "AudioManager.sfxSource debe recibir el volumen.");

            // Cambiar tamaño de texto a Grande y verificar persistencia + UIFontHelper (sin romper R28.4)
            Button largeBtn = FindChildByName<Button>(content, "BtnTextScale_Large");
            Assert.IsNotNull(largeBtn, "Debe existir BtnTextScale_Large.");
            largeBtn.onClick.Invoke();

            Assert.IsTrue(PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey), "VDC_TextScale debe guardarse en PlayerPrefs.");
            Assert.IsTrue(UIFontHelper.IsLargeTextEnabled(), "UIFontHelper debe reflejar texto Grande.");
            Assert.Greater(UIFontHelper.ScaleFontSize(16), 16, "En modo Grande el tamaño escalado debe ser mayor al base.");

            // Volver a Normal y verificar que respeta el piso R28.4
            content = GetPrivateField<RectTransform>(phone, "screenContent");
            Button normalBtn = FindChildByName<Button>(content, "BtnTextScale_Normal");
            Assert.IsNotNull(normalBtn, "Debe existir BtnTextScale_Normal.");
            normalBtn.onClick.Invoke();

            Assert.IsFalse(UIFontHelper.IsLargeTextEnabled(), "UIFontHelper debe volver a Normal.");
            Assert.AreEqual(16, UIFontHelper.ScaleFontSize(16), "En modo Normal el tamaño base debe conservarse intacto.");
        }

        [Test]
        public void Personal_WithoutHelper_ShowsHelpText_AndDoesNotSpawnDummy()
        {
            workerMgrGO = new GameObject("PhoneAppsTest_WorkerMgr");
            workerMgr = workerMgrGO.AddComponent<WorkerManager>();
            workerMgr.activeWorkers = new List<WorkerController>();
            SetStaticPropertyOrField(typeof(WorkerManager), "Instance", workerMgr);

            save.CurrentSave.selectedHelperCharacterID = string.Empty;

            phone.ShowPersonal();
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");

            Assert.IsNotNull(content.Find("PersonalNoHelperCard"), "Sin ayudante debe mostrarse PersonalNoHelperCard.");
            Assert.IsNull(content.Find("PersonalHelperCard"), "Sin ayudante no debe renderizarse PersonalHelperCard.");
            Assert.AreEqual(0, workerMgr.activeWorkers.Count, "No se debe instanciar ningún dummy en WorkerManager.");

            Text helpText = FindChildByName<Text>(content, "PersonalEmptyHelpText");
            Assert.IsNotNull(helpText, "Debe existir texto de ayuda explicativo.");
            Assert.IsFalse(string.IsNullOrWhiteSpace(helpText.text), "El texto de ayuda no puede estar vacío.");
        }

        [Test]
        public void Personal_WithActiveWorker_ShowsNameAndState_AndRespectsR27()
        {
            workerMgrGO = new GameObject("PhoneAppsTest_WorkerMgr");
            workerMgr = workerMgrGO.AddComponent<WorkerManager>();
            workerMgr.activeWorkers = new List<WorkerController>();
            SetStaticPropertyOrField(typeof(WorkerManager), "Instance", workerMgr);

            workerGO = new GameObject("Worker_Millaray");
            WorkerController wc = workerGO.AddComponent<WorkerController>();
            WorkerSO wso = ScriptableObject.CreateInstance<WorkerSO>();
            wso.workerID = "worker_millaray";
            wso.workerName = "Millaray";
            createdAssets.Add(wso);
            wc.workerData = wso;
            wc.currentState = WorkerState.DeliveringToTable;
            workerMgr.activeWorkers.Add(wc);

            phone.ShowPersonal();
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");

            Assert.IsNotNull(content.Find("PersonalHelperCard"), "Con ayudante activo debe mostrarse PersonalHelperCard.");
            Text nameTxt = FindChildByName<Text>(content, "PersonalHelperName");
            Text statusTxt = FindChildByName<Text>(content, "PersonalHelperStatus");
            Assert.IsNotNull(nameTxt);
            Assert.IsNotNull(statusTxt);
            Assert.AreEqual("Millaray", nameTxt.text);
            StringAssert.Contains("Sirviendo una mesa", statusTxt.text);

            // R27: la imagen del avatar sin sprite no debe quedar habilitada como cuadro blanco
            Image avatarIcon = FindChildByName<Image>(content, "HelperAvatarIcon");
            if (avatarIcon != null && avatarIcon.sprite == null)
            {
                Assert.IsFalse(avatarIcon.enabled, "R27: HelperAvatarIcon con sprite null debe estar deshabilitado.");
            }
        }

        [Test]
        public void Album_RendersSummary_AndSafelyCreatesAlbumUIWhenMissing()
        {
            phone.ShowAlbum();
            RectTransform content = GetPrivateField<RectTransform>(phone, "screenContent");

            Assert.IsNotNull(content.Find("AlbumPostalsCard"), "ShowAlbum debe renderizar AlbumPostalsCard.");
            Assert.IsNotNull(content.Find("AlbumNotebookHeader"), "ShowAlbum debe renderizar AlbumNotebookHeader.");

            Button openBtn = FindChildByName<Button>(content, "ActionBtn_Abrir Álbum de Postales");
            Assert.IsNotNull(openBtn, "Debe existir el botón para abrir AlbumUI.");
            openBtn.onClick.Invoke();

            AlbumUI albumUI = Object.FindAnyObjectByType<AlbumUI>(FindObjectsInactive.Include);
            Assert.IsNotNull(albumUI, "Al pulsar Abrir Álbum de Postales debe existir o crearse AlbumUI de forma segura.");
        }

        // ==================== REFLECTION HELPERS ====================

        private static T FindChildByName<T>(Transform root, string name) where T : Component
        {
            if (root == null) return null;
            T[] all = root.GetComponentsInChildren<T>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].gameObject.name == name)
                    return all[i];
            }
            return null;
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo fi = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(fi, $"Campo privado '{fieldName}' no encontrado en {target.GetType().Name}.");
            return (T)fi.GetValue(target);
        }

        private static void InvokePrivateMethod(object target, string methodName)
        {
            MethodInfo mi = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(mi, $"{target.GetType().Name}.{methodName} not found");
            mi.Invoke(target, null);
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo fi = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (fi != null) fi.SetValue(null, value);
        }

        private static void SetStaticPropertyOrField(System.Type type, string memberName, object value)
        {
            PropertyInfo pi = type.GetProperty(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (pi != null && pi.SetMethod != null)
            {
                pi.SetValue(null, value);
                return;
            }
            FieldInfo fi = type.GetField(memberName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                ?? type.GetField("<" + memberName + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (fi != null) fi.SetValue(null, value);
        }
    }
}
#endif
