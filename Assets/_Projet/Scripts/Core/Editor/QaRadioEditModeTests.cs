#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Phone;
using VillaDelChef.Phone.MusicProviders;
using VillaDelChef.UI;

namespace VillaDelChef.Tests
{
    [Category("VDC_QA_RADIO")]
    public sealed class QaRadioEditModeTests
    {
        private GameObject host;

        [SetUp]
        public void SetUp()
        {
            RadioElquiFederatedProviders.ClearTemporaryFailuresForTests();
            host = new GameObject("QaRadioTestHost");
            // El hub activo persiste la biblioteca personal en OnDisable.
            host.SetActive(false);
        }

        [TearDown]
        public void TearDown()
        {
            RadioElquiFederatedProviders.ClearTemporaryFailuresForTests();
            if (host != null) UnityEngine.Object.DestroyImmediate(host);
        }

        [Test]
        public void PlaylistImportParser_UnquoteSymetric_PreservesInternalQuotes()
        {
            string csv = "Track Name,Artist Name\n\"Tema \"\"Elqui\"\"\",\"Grupo \"\"Elqui\"\"\"\n";
            var parsed = PlaylistImportParser.Parse(csv, true);
            Assert.AreEqual(1, parsed.songs.Count);
            Assert.AreEqual("Tema \"Elqui\"", parsed.songs[0].title);
            Assert.AreEqual("Grupo \"Elqui\"", parsed.songs[0].artist);

            string txt = "\"Grupo \"Elqui\"\" - \"Tema \"Norte\"\"";
            var parsedTxt = PlaylistImportParser.Parse(txt, true);
            Assert.AreEqual(1, parsedTxt.songs.Count);
            Assert.AreEqual("Grupo \"Elqui\"", parsedTxt.songs[0].artist);
            Assert.AreEqual("Tema \"Norte\"", parsedTxt.songs[0].title);
        }

        [Test]
        public void Providers_OnlyAuthorizedSourcesEnabled_AudiomackDisabled()
        {
            var coordinator = new MusicSearchCoordinator(host.AddComponent<UnifiedMusicHub>(), new IMusicProvider[]
            {
                new AudiusProvider(() => string.Empty),
                new CcMixterProvider(),
                new OpenverseProvider(),
                new LocalMusicProvider(null),
                new AudiomackProvider()
            });

            bool audius = false, ccmixter = false, openverse = false, audiomackDisabled = false;
            foreach (IMusicProvider p in coordinator.Providers)
            {
                if (p.Id == "audius" && p.IsEnabled) audius = true;
                if (p.Id == "ccmixter" && p.IsEnabled) ccmixter = true;
                if (p.Id == "openverse" && p.IsEnabled) openverse = true;
                if (p.Id == "audiomack" && !p.IsEnabled) audiomackDisabled = true;
            }
            Assert.IsTrue(audius && ccmixter && openverse && audiomackDisabled);
        }

        [Test]
        public void UnifiedMusicHub_SavePathAndOfflineBackoff_ShowsClearWarningWithoutFreeze()
        {
            UnifiedMusicHub hub = host.AddComponent<UnifiedMusicHub>();
            PropertyInfo savePathProp = typeof(UnifiedMusicHub).GetProperty("SavePath",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(savePathProp);
            string savePath = savePathProp.GetValue(hub) as string;
            string expectedSuffix = Path.Combine("RadioElqui", "musica_usuario.json");
            Assert.IsTrue(savePath != null && savePath.EndsWith(expectedSuffix, StringComparison.Ordinal));

            RadioElquiFederatedProviders.HideFailedApi("audius", 0);
            // ImportPlaylistText escribe en persistentDataPath incluso en EditMode.
            ((System.Collections.Generic.List<VillaMusicPlaylist>)hub.Playlists)
                .Add(new VillaMusicPlaylist { name = "Test" });
            hub.ResolveSelectedPlaylist();
            Assert.IsFalse(hub.ResolvingImports);
            Assert.IsTrue(hub.Info.Contains("Audius:"), "Debe mostrar aviso claro cuando Audius está en pausa/sin red.");

            FieldInfo radioField = typeof(UnifiedMusicHub).GetField("radio",
                BindingFlags.Instance | BindingFlags.NonPublic);
            radioField.SetValue(hub, null);
            Assert.DoesNotThrow(() => hub.ShowLocalLibrary());
        }

        [Test]
        public void RadioElquiUI_FontsMin14_RectMask2D_NoWhitePlaceholders_NoForbiddenBrands()
        {
            PhoneUIController phone = host.AddComponent<PhoneUIController>();
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            typeof(PhoneUIController).GetField("musicHub", flags).SetValue(phone, host.AddComponent<UnifiedMusicHub>());
            typeof(PhoneUIController).GetMethod("LoadResources", flags).Invoke(phone, null);
            phone.ShowMusic();

            // AddCard usa el propio teléfono cuando no se construye el canvas global.
            Transform screenContent = phone.transform;

            Text[] texts = screenContent.GetComponentsInChildren<Text>(true);
            Assert.Greater(texts.Length, 0);
            foreach (Text t in texts)
            {
                Assert.GreaterOrEqual(t.fontSize, 14, $"Texto '{t.text}' tiene fuente < 14 pt ({t.fontSize}).");
                string lower = (t.text ?? string.Empty).ToLowerInvariant();
                Assert.IsFalse(lower.Contains("spotify"), $"Mención prohibida a Spotify en '{t.text}'.");
                Assert.IsFalse(lower.Contains("youtube"), $"Mención prohibida a YouTube en '{t.text}'.");
            }

            RectMask2D[] masks = screenContent.GetComponentsInChildren<RectMask2D>(true);
            Assert.Greater(masks.Length, 0, "Debe existir RectMask2D en las listas con scroll.");

            Image[] images = screenContent.GetComponentsInChildren<Image>(true);
            foreach (Image img in images)
            {
                if (!img.enabled || img.sprite != null) continue;
                bool isAllowedWhite = img.gameObject.name == "SeekHandle" ||
                                      img.gameObject.name == "MusicInput" ||
                                      img.gameObject.name == "ImportText";
                if (!isAllowedWhite)
                {
                    Assert.IsFalse(img.color == Color.white,
                        $"Cuadro blanco sin sprite detectado en '{img.gameObject.name}'.");
                }
            }
        }

        [Test]
        public void RadioPauseAndAudioPlayback_SkipsRealAudioInBatchmode()
        {
            CustomRadioManager radio = host.AddComponent<CustomRadioManager>();
            MethodInfo setMenuPaused = typeof(CustomRadioManager).GetMethod("SetMenuPaused",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(setMenuPaused);
            setMenuPaused.Invoke(radio, new object[] { true });
            setMenuPaused.Invoke(radio, new object[] { false });

            if (Application.isBatchMode)
            {
                Assert.Ignore("Entorno -batchmode sin hardware de audio activo; reproducción real omitida.");
            }
        }
    }
}
#endif
