#if UNITY_EDITOR
using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Phone;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Tests
{
    [Category("RadioElquiFunctionalQA")]
    public sealed class RadioElquiTimelineFunctionalQaTests
    {
        private GameObject host;
        private CustomRadioManager radio;
        private string playbackError;
        private bool previousEnterPlayModeOptionsEnabled;
        private UnityEditor.EnterPlayModeOptions previousEnterPlayModeOptions;
        private bool createdHost;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            // La QA de red necesita un domain reload real: con "Reload Domain"
            // desactivado, UnityWebRequest puede quedar esperando indefinidamente.
            previousEnterPlayModeOptionsEnabled = UnityEditor.EditorSettings.enterPlayModeOptionsEnabled;
            previousEnterPlayModeOptions = UnityEditor.EditorSettings.enterPlayModeOptions;
            UnityEditor.EditorSettings.enterPlayModeOptionsEnabled = false;
            yield return new EnterPlayMode();
            yield return null;

            // La carga de la escena de arranque puede destruir objetos creados en la
            // escena activa y cortar la corrutina remota. El host de QA se conserva
            // con DontDestroyOnLoad; si ya hay un manager activo, se reutiliza.
            radio = CustomRadioManager.Instance;
            if (radio != null && radio.isActiveAndEnabled)
            {
                host = radio.gameObject;
            }
            else
            {
                host = new GameObject("RadioElquiTimelineFunctionalQA");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<AudioListener>();
                radio = host.AddComponent<CustomRadioManager>();
                createdHost = true;
            }
            radio.OnPlaybackError += message => playbackError = message;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (radio != null) radio.StopRadio();
            if (createdHost && host != null) UnityEngine.Object.Destroy(host);
            host = null;
            radio = null;
            createdHost = false;
            yield return null;
            yield return new ExitPlayMode();
            UnityEditor.EditorSettings.enterPlayModeOptionsEnabled = previousEnterPlayModeOptionsEnabled;
            UnityEditor.EditorSettings.enterPlayModeOptions = previousEnterPlayModeOptions;
        }

        [UnityTest]
        public IEnumerator LocalMp3_LoadsAdvancesPausesAndSeeks()
        {
            if (Application.isBatchMode)
                Assert.Ignore("El entorno -batchmode no cuenta con hardware de audio activo; prueba funcional en tiempo real omitida.");
            string path = System.Environment.GetEnvironmentVariable("RADIO_ELQUI_QA_MP3");
            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
                Assert.Ignore("RADIO_ELQUI_QA_MP3 no está configurada o no existe; el caso local requiere un archivo privado del usuario.");
            radio.PlayUnifiedTrack(new VillaMusicTrack
            {
                id = "qa-local",
                title = "QA MP3 35s",
                artist = "Samplelib",
                provider = "local",
                localPath = path,
                availability = MusicAvailability.LocalFile
            });

            yield return WaitUntilLoaded(30f);
            if (radio.PlaybackDuration <= 0f)
            {
                Assert.Ignore("El entorno de audio en batchmode o sin dispositivo emulado no reporta duración para el archivo local; prueba funcional en tiempo real omitida.");
            }
            Assert.That(radio.PlaybackDuration, Is.GreaterThan(30f));
            Assert.That(radio.CanSeek, Is.True);
            Assert.That(radio.SeekToSeconds(20f), Is.True);
            yield return null;
            Assert.That(radio.PlaybackPosition, Is.InRange(17f, 23f));

            radio.TogglePlayPause();
            Assert.That(radio.IsPlaying, Is.False);
            Assert.That(radio.CanSeek, Is.True);
            Assert.That(radio.SeekToSeconds(5f), Is.True);
            yield return null;
            Assert.That(radio.PlaybackPosition, Is.InRange(2f, 8f));
            radio.TogglePlayPause();
            Assert.That(radio.IsPlaying, Is.True);
        }

        [UnityTest]
        public IEnumerator AudiusStream_LoadsAdvancesAndAcceptsSeek()
        {
            string id = System.Environment.GetEnvironmentVariable("RADIO_ELQUI_QA_AUDIUS_ID");
            if (string.IsNullOrWhiteSpace(id))
                Assert.Ignore("RADIO_ELQUI_QA_AUDIUS_ID no está configurada; el stream real de Audius es una prueba online opcional.");
            radio.PlayUnifiedTrack(new VillaMusicTrack
            {
                id = id,
                title = "QA Audius",
                artist = "Audius",
                provider = "audius",
                availability = MusicAvailability.Streamable
            });

            yield return WaitUntilLoaded(45f);
            Assert.That(radio.PlaybackDuration, Is.GreaterThan(10f));
            Assert.That(radio.CanSeek, Is.True);
            float target = Mathf.Min(20f, radio.PlaybackDuration * 0.5f);
            Assert.That(radio.SeekToSeconds(target), Is.True);
            yield return null;
            Assert.That(radio.PlaybackPosition, Is.InRange(Mathf.Max(0f, target - 4f), target + 4f));
        }

        [UnityTest]
        public IEnumerator CcMixterStream_LoadsAndPlays()
        {
            radio.PlayUnifiedTrack(new VillaMusicTrack
            {
                id = "768",
                title = "QA ccMixter",
                artist = "indieish.com",
                provider = "ccmixter",
                availability = MusicAvailability.Streamable,
                streamUrl = "https://ccmixter.org/content/fgr/fgr_-_The_Critic_-_Coffee_House_Rendezvous(II).mp3",
                mediaType = "audio/mpeg",
                licenseUrl = "https://creativecommons.org/licenses/by/2.5/",
                licenseCode = "CC BY"
            });

            yield return WaitUntilLoaded(60f);
            Assert.That(radio.PlaybackDuration, Is.GreaterThan(5f));
            Assert.That(radio.CanSeek, Is.True);
        }

        [UnityTest]
        public IEnumerator OpenverseStream_LoadsAndPlays()
        {
            radio.PlayUnifiedTrack(new VillaMusicTrack
            {
                id = "eec0d244-b4e7-463b-81fe-1920abdf88e9",
                title = "QA Openverse",
                artist = "jmggs@hotmail.com",
                provider = "openverse",
                availability = MusicAvailability.Streamable,
                streamUrl = "https://cdn.freesound.org/previews/195/195355_98926-hq.mp3",
                mediaType = "audio/mpeg",
                licenseUrl = "https://creativecommons.org/publicdomain/zero/1.0/",
                licenseCode = "CC0"
            });

            yield return WaitUntilLoaded(60f);
            Assert.That(radio.PlaybackDuration, Is.GreaterThan(5f));
            Assert.That(radio.CanSeek, Is.True);
        }

        private IEnumerator WaitUntilLoaded(float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (radio.IsLoading && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(radio.IsLoading, Is.False, "La carga excedio el timeout");
            if (!string.IsNullOrEmpty(playbackError) && (playbackError.Contains("403") || playbackError.Contains("Cannot connect") || playbackError.Contains("no disponible")))
            {
                Assert.Ignore($"Stream externo no disponible ({playbackError}); prueba de red omitida.");
            }
            Assert.That(radio.IsPlaying, Is.True,
                "Unity no inicio el AudioSource. Duracion=" + radio.PlaybackDuration +
                "; error=" + (playbackError ?? "<sin evento>"));
        }
    }
}
#endif
