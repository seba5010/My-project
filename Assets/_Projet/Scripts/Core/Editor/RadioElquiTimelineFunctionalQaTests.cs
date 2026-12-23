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
        private bool createdHost;
        private bool redirectedSave;
        // SessionState sobrevive a la recarga de dominio. -1 indica que no iniciamos la transición.
        private const string OptionsKey = "VillaDelChef.RadioElquiFunctionalQA.PreviousOptionsEnabled";

        private void RecordPlaybackError(string message) => playbackError = message;

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            if (Application.isBatchMode)
                Assert.Ignore("La QA de radio requiere reproducción en tiempo real fuera de batchmode.");
            if (AudioSettings.outputSampleRate <= 0 ||
                Array.Exists(System.Environment.GetCommandLineArgs(), arg => string.Equals(arg, "-noaudio", StringComparison.OrdinalIgnoreCase)))
                Assert.Ignore("No hay salida de audio habilitada.");

            Assert.That(UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode, Is.False,
                "La QA de radio debe comenzar en Edit Mode.");
            // La QA de red necesita una recarga de dominio real.
            UnityEditor.SessionState.SetInt(OptionsKey, UnityEditor.EditorSettings.enterPlayModeOptionsEnabled ? 1 : 0);
            UnityEditor.EditorSettings.enterPlayModeOptionsEnabled = false;
            yield return new EnterPlayMode();
            Assert.That(Application.isPlaying, Is.True, "No se pudo entrar en Play Mode.");

            // Una frecuencia configurada no garantiza que el dispositivo esté procesando audio.
            double startDsp = AudioSettings.dspTime;
            double deadline = Time.realtimeSinceStartupAsDouble + 2;
            while (AudioSettings.dspTime <= startDsp && Time.realtimeSinceStartupAsDouble < deadline)
                yield return null;
            if (AudioSettings.dspTime <= startDsp)
                Assert.Ignore("El reloj DSP no avanza. Se necesita una salida de audio activa.");

            playbackError = null;
            // Redirigir el save a un archivo temporal para blindar los datos del usuario real
            VillaDelChef.Save.SaveManager.SetSaveFilePathForTests(
                System.IO.Path.Combine(Application.temporaryCachePath, "radio_qa_save.json"));
            redirectedSave = true;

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
                createdHost = true;
                UnityEngine.Object.DontDestroyOnLoad(host);
                if (UnityEngine.Object.FindAnyObjectByType<AudioListener>() == null)
                {
                    host.AddComponent<AudioListener>();
                }
                radio = host.AddComponent<CustomRadioManager>();
            }
            radio.OnPlaybackError += RecordPlaybackError;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            int previous = UnityEditor.SessionState.GetInt(OptionsKey, -1);
            if (previous < 0) yield break;

            try
            {
                if (redirectedSave)
                {
                    VillaDelChef.Save.SaveManager.ClearSaveFilePathForTests();
                    redirectedSave = false;
                }
                if (radio != null)
                {
                    radio.OnPlaybackError -= RecordPlaybackError;
                    radio.StopRadio();
                }
                if (createdHost && host != null) UnityEngine.Object.Destroy(host);
                host = null;
                radio = null;
                createdHost = false;
            }
            finally
            {
                UnityEditor.EditorSettings.enterPlayModeOptionsEnabled = previous != 0;
                UnityEditor.SessionState.EraseInt(OptionsKey);
            }

            if (UnityEditor.EditorApplication.isPlaying && UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator LocalMp3_LoadsAdvancesPausesAndSeeks()
        {
            string path = System.Environment.GetEnvironmentVariable("RADIO_ELQUI_QA_MP3");
            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path))
            {
                path = System.IO.Path.GetFullPath("Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav");
            }

            Assert.That(System.IO.File.Exists(path), Is.True, "El archivo de audio local canónico para QA debe existir en el proyecto.");

            radio.PlayUnifiedTrack(new VillaMusicTrack
            {
                id = "qa-local",
                title = "QA Cozy Restaurant BGM",
                artist = "Villa del Chef",
                provider = "local",
                localPath = path,
                availability = MusicAvailability.LocalFile
            });

            yield return WaitUntilLoaded(30f);
            Assert.That(radio.PlaybackDuration, Is.GreaterThan(5f), "La duración del audio local debe ser superior a 5 segundos.");
            Assert.That(radio.CanSeek, Is.True, "El reproductor debe permitir desplazamiento (seek) en audio local.");
            
            float seekTarget = Mathf.Min(6f, radio.PlaybackDuration * 0.5f);
            Assert.That(radio.SeekToSeconds(seekTarget), Is.True, "SeekToSeconds debe retornar verdadero.");
            yield return null;
            Assert.That(radio.PlaybackPosition, Is.InRange(Mathf.Max(0f, seekTarget - 3f), seekTarget + 3f));

            radio.TogglePlayPause();
            Assert.That(radio.IsPlaying, Is.False, "El reproductor debe pausarse correctamente.");
            Assert.That(radio.CanSeek, Is.True);
            Assert.That(radio.SeekToSeconds(2f), Is.True);
            yield return null;
            Assert.That(radio.PlaybackPosition, Is.InRange(0f, 5f));

            radio.TogglePlayPause();
            Assert.That(radio.IsPlaying, Is.True, "El reproductor debe reanudar la reproducción tras pausa.");
            radio.StopRadio();
            Assert.That(radio.IsPlaying, Is.False, "StopRadio debe detener la reproducción y liberar el AudioSource.");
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
