#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// A1/A6 (Reports/L4_12/AGY/AUDIT_AUDIO_AJUSTES.md): SaveData.musicVolume/sfxVolume
    /// es la única fuente de verdad de volumen. PlayerPrefs del teléfono solo migra
    /// una vez (SaveData aún en defecto 1f) y nunca pisa un valor ya guardado por el
    /// jugador. Los setters de AudioManager deben marcar el guardado como sucio (A6).
    /// En EditMode Awake/Start no se llaman solos: Start se invoca por reflexión y
    /// los singletons se registran fijando los campos estáticos _instance.
    /// </summary>
    public class AudioVolumePersistenceEditModeTests
    {
        private const string MusicPrefsKey = "VDC_MusicVolume";
        private const string SfxPrefsKey = "VDC_SfxVolume";

        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public int MarkDirtyCount { get; private set; }
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty()
            {
                MarkDirtyCount++;
                isSaveDirty = true;
            }
            public void ResetDirty()
            {
                MarkDirtyCount = 0;
                isSaveDirty = false;
            }
        }

        private EditModeStaticScope scope;
        private GameObject saveGO;
        private GameObject audioGO;
        private MockSaveManager save;
        private AudioManager audioMgr;

        private bool hadMusicKey;
        private float prevMusic;
        private bool hadSfxKey;
        private float prevSfx;

        [SetUp]
        public void SetUp()
        {
            scope = new EditModeStaticScope(typeof(AudioManager), typeof(SaveManager));
            hadMusicKey = PlayerPrefs.HasKey(MusicPrefsKey);
            prevMusic = PlayerPrefs.GetFloat(MusicPrefsKey, 0.8f);
            hadSfxKey = PlayerPrefs.HasKey(SfxPrefsKey);
            prevSfx = PlayerPrefs.GetFloat(SfxPrefsKey, 0.8f);
            PlayerPrefs.DeleteKey(MusicPrefsKey);
            PlayerPrefs.DeleteKey(SfxPrefsKey);
            PlayerPrefs.Save();

            saveGO = new GameObject("AudioVolumeTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave.musicVolume = 1f;
            save.CurrentSave.sfxVolume = 1f;
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, save);

            audioGO = new GameObject("AudioVolumeTest_Audio");
            audioMgr = audioGO.AddComponent<AudioManager>();
            audioMgr.musicSource = audioGO.AddComponent<AudioSource>();
            audioMgr.sfxSource = audioGO.AddComponent<AudioSource>();
            EditModeStaticScope.InstanceField(typeof(AudioManager)).SetValue(null, audioMgr);
        }

        [TearDown]
        public void TearDown()
        {
            using (scope)
            {
                if (audioMgr != null)
                    typeof(AudioManager).GetMethod("UnregisterEvents",
                        BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic).Invoke(audioMgr, null);
                if (audioGO != null) Object.DestroyImmediate(audioGO);
                if (saveGO != null) Object.DestroyImmediate(saveGO);
            }

            if (hadMusicKey) PlayerPrefs.SetFloat(MusicPrefsKey, prevMusic);
            else PlayerPrefs.DeleteKey(MusicPrefsKey);
            if (hadSfxKey) PlayerPrefs.SetFloat(SfxPrefsKey, prevSfx);
            else PlayerPrefs.DeleteKey(SfxPrefsKey);
            PlayerPrefs.Save();
        }

        [Test]
        public void Start_DoesNotOverwriteSaveDataWithStalePlayerPrefs_WhenPlayerAlreadySavedVolume()
        {
            save.CurrentSave.musicVolume = 0.8f;
            save.CurrentSave.sfxVolume = 0.6f;
            PlayerPrefs.SetFloat(MusicPrefsKey, 0.3f);
            PlayerPrefs.SetFloat(SfxPrefsKey, 0.2f);
            PlayerPrefs.Save();

            InvokeStart(audioMgr);

            Assert.AreEqual(0.8f, save.CurrentSave.musicVolume, 0.001f, "A1: SaveData del jugador debe ganar sobre PlayerPrefs antiguo.");
            Assert.AreEqual(0.6f, save.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(0.8f, audioMgr.musicSource.volume, 0.001f);
            Assert.AreEqual(0.6f, audioMgr.sfxSource.volume, 0.001f);
            Assert.IsFalse(PlayerPrefs.HasKey(MusicPrefsKey), "A1: la clave legacy debe consumirse tras ignorarla.");
            Assert.IsFalse(PlayerPrefs.HasKey(SfxPrefsKey));
        }

        [Test]
        public void Start_MigratesLegacyPlayerPrefsOnce_WhenSaveDataStillDefault_ThenIgnoresPlayerPrefs()
        {
            Assert.AreEqual(1f, save.CurrentSave.musicVolume, 0.001f);
            Assert.AreEqual(1f, save.CurrentSave.sfxVolume, 0.001f);
            PlayerPrefs.SetFloat(MusicPrefsKey, 0.3f);
            PlayerPrefs.SetFloat(SfxPrefsKey, 0.25f);
            PlayerPrefs.Save();

            InvokeStart(audioMgr);

            Assert.AreEqual(0.3f, save.CurrentSave.musicVolume, 0.001f, "A1: migración única PlayerPrefs -> SaveData.");
            Assert.AreEqual(0.25f, save.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(0.3f, audioMgr.musicSource.volume, 0.001f);
            Assert.AreEqual(0.25f, audioMgr.sfxSource.volume, 0.001f);
            Assert.IsFalse(PlayerPrefs.HasKey(MusicPrefsKey), "A1: tras migrar, la clave legacy no debe revivir el valor antiguo.");
            Assert.IsFalse(PlayerPrefs.HasKey(SfxPrefsKey));

            // Segundo arranque simulado: un PlayerPrefs reaparecido ya no manda.
            PlayerPrefs.SetFloat(MusicPrefsKey, 0.9f);
            PlayerPrefs.SetFloat(SfxPrefsKey, 0.9f);
            PlayerPrefs.Save();

            InvokeStart(audioMgr);

            Assert.AreEqual(0.3f, save.CurrentSave.musicVolume, 0.001f, "A1: tras la migración se ignora PlayerPrefs.");
            Assert.AreEqual(0.25f, save.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(0.3f, audioMgr.musicSource.volume, 0.001f);
            Assert.AreEqual(0.25f, audioMgr.sfxSource.volume, 0.001f);
        }

        [Test]
        public void SetVolumes_UpdateSaveDataSources_AndMarkSaveDirty()
        {
            save.ResetDirty();

            audioMgr.SetMusicVolume(0.42f);

            Assert.AreEqual(0.42f, save.CurrentSave.musicVolume, 0.001f);
            Assert.AreEqual(0.42f, audioMgr.musicSource.volume, 0.001f);
            Assert.GreaterOrEqual(save.MarkDirtyCount, 1, "A6: SetMusicVolume debe llamar a MarkDirty().");
            Assert.IsTrue(save.isSaveDirty, "A6: el guardado debe quedar sucio tras cambiar el volumen.");

            save.ResetDirty();

            audioMgr.SetSFXVolume(0.33f);

            Assert.AreEqual(0.33f, save.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(0.33f, audioMgr.sfxSource.volume, 0.001f);
            Assert.GreaterOrEqual(save.MarkDirtyCount, 1, "A6: SetSFXVolume debe llamar a MarkDirty().");
            Assert.IsTrue(save.isSaveDirty);
        }

        [Test]
        public void PhoneVolumeSetting_StillWritesPlayerPrefs_AndSyncsSaveData()
        {
            save.ResetDirty();

            PhoneUIController.SetMusicVolumeSetting(0.35f);
            PhoneUIController.SetSfxVolumeSetting(0.65f);

            Assert.AreEqual(0.35f, PlayerPrefs.GetFloat(PhoneUIController.MusicVolumePrefsKey), 0.001f, "El teléfono debe seguir escribiendo PlayerPrefs.");
            Assert.AreEqual(0.65f, PlayerPrefs.GetFloat(PhoneUIController.SfxVolumePrefsKey), 0.001f);
            Assert.AreEqual(0.35f, save.CurrentSave.musicVolume, 0.001f, "A1: el ajuste del teléfono debe sincronizar SaveData.");
            Assert.AreEqual(0.65f, save.CurrentSave.sfxVolume, 0.001f);
            Assert.AreEqual(0.35f, audioMgr.musicSource.volume, 0.001f);
            Assert.AreEqual(0.65f, audioMgr.sfxSource.volume, 0.001f);
            Assert.GreaterOrEqual(save.MarkDirtyCount, 1, "A6: el ajuste del teléfono debe ensuciar el guardado vía setter.");
        }

        [Test]
        public void PhoneGetSavedVolume_PrefersSaveDataOverStalePlayerPrefs()
        {
            save.CurrentSave.musicVolume = 0.8f;
            save.CurrentSave.sfxVolume = 0.7f;
            PlayerPrefs.SetFloat(MusicPrefsKey, 0.3f);
            PlayerPrefs.SetFloat(SfxPrefsKey, 0.2f);
            PlayerPrefs.Save();

            Assert.AreEqual(0.8f, PhoneUIController.GetSavedMusicVolume(), 0.001f, "A1: el teléfono debe leer SaveData antes que PlayerPrefs antiguo.");
            Assert.AreEqual(0.7f, PhoneUIController.GetSavedSfxVolume(), 0.001f);
        }

        private static void InvokeStart(AudioManager target)
        {
            MethodInfo start = target.GetType().GetMethod("Start", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(start, "AudioManager.Start no encontrado por reflexión.");
            start.Invoke(target, null);
        }

    }
}
#endif
