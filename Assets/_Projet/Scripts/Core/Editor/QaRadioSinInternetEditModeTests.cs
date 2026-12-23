#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Tests
{
    [Category("VDC_QA_RADIO")]
    public sealed class QaRadioSinInternetEditModeTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            RadioElquiFederatedProviders.ClearTemporaryFailuresForTests();
        }

        [TearDown]
        public void TearDown()
        {
            RadioElquiFederatedProviders.ClearTemporaryFailuresForTests();
            AudioManager.MenuPaused = false;
            AudioListener.pause = false;

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                GameObject go = createdObjects[i];
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
            createdObjects.Clear();
        }

        private GameObject NewHost(string name)
        {
            GameObject go = new GameObject(name);
            go.SetActive(false);
            createdObjects.Add(go);
            return go;
        }

        private static void InvokeNonPublic(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "No se encontro el metodo " + methodName + " en " + target.GetType().Name);
            method.Invoke(target, args);
        }

        private sealed class SimulatedFailingProvider : IMusicProvider
        {
            private readonly string id;
            private readonly string displayName;
            private readonly long statusCode;
            private readonly string errorMessage;

            public int CallCount { get; private set; }

            public SimulatedFailingProvider(string providerId, string name, long httpStatus, string message)
            {
                id = providerId;
                displayName = name;
                statusCode = httpStatus;
                errorMessage = message;
            }

            public string Id => id;
            public string DisplayName => displayName;
            public bool IsEnabled => true;
            public string DisabledReason => string.Empty;
            public MusicProviderCapabilities Capabilities => new MusicProviderCapabilities
            {
                searchTracks = true,
                searchArtists = false,
                metadata = true,
                inGameAudio = true
            };

            public bool CanPlay(VillaMusicTrack track) => false;
            public string GetAttributionUrl(VillaMusicTrack track) => string.Empty;

            public IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed)
            {
                CallCount++;
                RadioElquiFederatedProviders.HideFailedApi(id, statusCode);
                completed(new MusicProviderResult
                {
                    succeeded = false,
                    message = errorMessage
                });
                yield break;
            }
        }

        [Test]
        public void OfflineAndSlowProviders_FailWithClearSpanishMessageAndBackoff_NoSpam()
        {
            GameObject host = NewHost("QaRadio_OfflineHost");
            UnifiedMusicHub hub = host.AddComponent<UnifiedMusicHub>();

            var audius = new SimulatedFailingProvider("audius", "Audius", 0, "Audius: sin conexión o tiempo de espera agotado.");
            var ccmixter = new SimulatedFailingProvider("ccmixter", "ccMixter", 0, "ccMixter: sin conexión o tiempo de espera agotado.");
            var openverse = new SimulatedFailingProvider("openverse", "Openverse", 429, "Openverse: límite temporal de consultas.");

            var coordinator = new MusicSearchCoordinator(hub, new IMusicProvider[] { audius, ccmixter, openverse });

            string finalSummary = null;
            List<VillaMusicTrack> finalTracks = null;
            IEnumerator routine = coordinator.Search("cueca", () => false, (tracks, summary) =>
            {
                finalTracks = tracks;
                finalSummary = summary;
            });

            int steps = 0;
            while (routine.MoveNext() && steps < 100) steps++;

            Assert.Less(steps, 100, "La busqueda offline no debe colgarse.");
            Assert.IsNotNull(finalTracks);
            Assert.AreEqual(0, finalTracks.Count);
            Assert.IsNotNull(finalSummary);
            StringAssert.Contains("Audius: sin conexión", finalSummary);
            StringAssert.Contains("ccMixter: sin conexión", finalSummary);
            StringAssert.Contains("Openverse: límite temporal", finalSummary);

            // Segunda consulta inmediata: el backoff debe evitar reconsultar las APIs cada segundo.
            Assert.IsFalse(RadioElquiFederatedProviders.CanQueryApi("audius"));
            Assert.IsFalse(RadioElquiFederatedProviders.CanQueryApi("ccmixter"));
            Assert.IsFalse(RadioElquiFederatedProviders.CanQueryApi("openverse"));

            string secondSummary = null;
            IEnumerator secondRoutine = coordinator.Search("cueca", () => false, (_, summary) => secondSummary = summary);
            steps = 0;
            while (secondRoutine.MoveNext() && steps < 100) steps++;

            Assert.AreEqual(1, audius.CallCount, "El backoff debe impedir repetir llamadas cada segundo.");
            Assert.AreEqual(1, ccmixter.CallCount, "El backoff debe impedir repetir llamadas cada segundo.");
            Assert.AreEqual(1, openverse.CallCount, "El backoff debe impedir repetir llamadas cada segundo.");
            StringAssert.Contains("en pausa", secondSummary);

            // iTunes backoff en RadioElquiFederatedProviders
            RadioElquiFederatedProviders.HideFailedApi("itunes", 0);
            Assert.IsFalse(RadioElquiFederatedProviders.CanQueryApi("itunes"));
            StringAssert.Contains("en pausa", RadioElquiFederatedProviders.ApiStatusLabel("itunes"));
        }

        [Test]
        public void NoLocalFiles_ScanAndNavigation_SafeWithoutErrors()
        {
            GameObject host = NewHost("QaRadio_NoLocalFiles");
            CustomRadioManager radio = host.AddComponent<CustomRadioManager>();
            InvokeNonPublic(radio, "Awake");

            FieldInfo dirField = typeof(CustomRadioManager).GetField("musicDirectoryPath", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(dirField);
            string emptyDir = Path.Combine(Path.GetTempPath(), "QaRadioEmpty_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(emptyDir);
            try
            {
                dirField.SetValue(radio, emptyDir);
                radio.ScanTracks();
                Assert.AreEqual(0, radio.TrackCount);
                Assert.DoesNotThrow(() => radio.PlayTrack(0));
                Assert.DoesNotThrow(() => radio.NextTrack());
                Assert.DoesNotThrow(() => radio.PreviousTrack());
                Assert.DoesNotThrow(() => radio.TogglePlayPause());
                Assert.IsFalse(radio.IsPlaying);
            }
            finally
            {
                InvokeNonPublic(radio, "OnDestroy");
                if (Directory.Exists(emptyDir)) Directory.Delete(emptyDir, true);
            }
        }

        [Test]
        public void CorruptAudioFile_RejectedBySignatureAndEmptyFileCheck()
        {
            byte[] htmlGarbage = System.Text.Encoding.UTF8.GetBytes("<html><body>404 Not Found</body></html>");
            Assert.IsFalse(RadioElquiFederatedProviders.HasAudioSignature(htmlGarbage, "audio/mpeg"));
            Assert.IsFalse(RadioElquiFederatedProviders.HasAudioSignature(htmlGarbage, "audio/ogg"));
            Assert.IsFalse(RadioElquiFederatedProviders.HasAudioSignature(htmlGarbage, "audio/wav"));
            Assert.IsFalse(RadioElquiFederatedProviders.HasAudioSignature(Array.Empty<byte>(), "audio/mpeg"));

            // Archivo local corrupto de 0 bytes: falla de forma limpia con OnPlaybackError y sin colgarse.
            GameObject host = NewHost("QaRadio_CorruptFile");
            CustomRadioManager radio = host.AddComponent<CustomRadioManager>();
            InvokeNonPublic(radio, "Awake");

            string tempFile = Path.Combine(Path.GetTempPath(), "corrupto_" + Guid.NewGuid().ToString("N") + ".mp3");
            File.WriteAllBytes(tempFile, Array.Empty<byte>());
            try
            {
                string playbackError = null;
                radio.OnPlaybackError += msg => playbackError = msg;

                var track = new CustomRadioManager.LocalTrack
                {
                    title = "Pista Corrupta",
                    filePath = tempFile,
                    audioType = AudioType.MPEG
                };

                MethodInfo loadRoutineMethod = typeof(CustomRadioManager).GetMethod("LoadAndPlayRoutine", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(loadRoutineMethod);
                IEnumerator routine = loadRoutineMethod.Invoke(radio, new object[] { track, 0 }) as IEnumerator;
                Assert.IsNotNull(routine);

                int steps = 0;
                while (routine.MoveNext() && steps < 20) steps++;
                Assert.Less(steps, 20, "Un archivo corrupto de 0 bytes debe abortar de inmediato.");
                Assert.IsFalse(radio.IsLoading);
                Assert.IsNotNull(playbackError, "Debe emitir OnPlaybackError para archivo corrupto.");
            }
            finally
            {
                InvokeNonPublic(radio, "OnDestroy");
                if (File.Exists(tempFile)) File.Delete(tempFile);
            }
        }

        [Test]
        public void PauseAndAndroidBackground_SilenceAndResumeRadioWithoutConflict()
        {
            GameObject host = NewHost("QaRadio_PauseHost");
            CustomRadioManager radio = host.AddComponent<CustomRadioManager>();
            InvokeNonPublic(radio, "Awake");

            AudioSource source = host.GetComponent<AudioSource>();
            Assert.IsNotNull(source);
            AudioClip clip = AudioClip.Create("QaTestClip", 44100, 1, 44100, false);
            source.clip = clip;

            try
            {
                FieldInfo startedField = typeof(CustomRadioManager).GetField("startedClip", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo resumeField = typeof(CustomRadioManager).GetField("resumeTrackAfterPause", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(startedField);
                Assert.IsNotNull(resumeField);

                startedField.SetValue(radio, true);

                // 1. Pausa del menu silencia la radio y guarda intencion de reanudar.
                InvokeNonPublic(radio, "SetMenuPaused", true);
                Assert.IsTrue((bool)resumeField.GetValue(radio));

                // 2. Android segundo plano mientras esta en menu de pausa no pisa el estado.
                InvokeNonPublic(radio, "SetAppSuspended", true);
                Assert.IsTrue((bool)resumeField.GetValue(radio));

                // 3. Volver de segundo plano mientras el menu de pausa sigue abierto no reanuda aun.
                InvokeNonPublic(radio, "SetAppSuspended", false);
                Assert.IsTrue((bool)resumeField.GetValue(radio));

                // 4. Cerrar menu de pausa libera la reproduccion.
                InvokeNonPublic(radio, "SetMenuPaused", false);
                Assert.IsFalse((bool)resumeField.GetValue(radio));

                // 5. Segundo plano directo (sin menu de pausa) y retorno.
                InvokeNonPublic(radio, "SetAppSuspended", true);
                Assert.IsTrue((bool)resumeField.GetValue(radio));
                InvokeNonPublic(radio, "SetAppSuspended", false);
                Assert.IsFalse((bool)resumeField.GetValue(radio));
            }
            finally
            {
                InvokeNonPublic(radio, "OnDestroy");
                UnityEngine.Object.DestroyImmediate(clip);
            }
        }

        [Test]
        public void SceneTransition_SingletonAndNoOrphanAudioSource()
        {
            GameObject host1 = NewHost(CustomRadioManager.PersistentHostName);
            CustomRadioManager radio1 = host1.AddComponent<CustomRadioManager>();
            InvokeNonPublic(radio1, "Awake");
            Assert.AreSame(radio1, CustomRadioManager.Instance);
            Assert.IsNotNull(host1.GetComponent<AudioSource>());

            // Simular segundo objeto en otra escena (03_Prologue -> 02_Restaurant): no debe crear AudioSource ni duplicar Instance.
            GameObject host2 = NewHost("DuplicateRadioHost");
            CustomRadioManager radio2 = host2.AddComponent<CustomRadioManager>();
            InvokeNonPublic(radio2, "Awake");
            Assert.AreSame(radio1, CustomRadioManager.Instance);
            Assert.IsNull(host2.GetComponent<AudioSource>(), "Una instancia duplicada no debe crear un AudioSource huerfano.");

            // Al destruir el componente principal, el AudioSource debe quedar detenido y sin clip.
            AudioSource source1 = host1.GetComponent<AudioSource>();
            AudioClip clip = AudioClip.Create("QaSceneClip", 44100, 1, 44100, false);
            source1.clip = clip;
            InvokeNonPublic(radio1, "OnDestroy");
            Assert.IsNull(CustomRadioManager.Instance);
            Assert.IsNull(source1.clip, "OnDestroy debe limpiar el clip del AudioSource para no dejarlo huerfano.");
            UnityEngine.Object.DestroyImmediate(clip);
        }

        [Test]
        public void RuleR29_PersistenceOnlyInMusicaUsuarioJson_AndSymmetricUnquote()
        {
            // 1. Verificar Unquote simetrico en CSV y TXT
            string csv = "Track Name,Artist Name\n\"Tema \"\"Elqui\"\"\",\"Grupo \"\"Elqui\"\"\"\n";
            PlaylistImportParser.Result parsedCsv = PlaylistImportParser.Parse(csv, true);
            Assert.AreEqual(1, parsedCsv.songs.Count);
            Assert.AreEqual("Tema \"Elqui\"", parsedCsv.songs[0].title);
            Assert.AreEqual("Grupo \"Elqui\"", parsedCsv.songs[0].artist);

            string txt = "\"Grupo \"Elqui\"\" - \"Tema \"Valle\"\"";
            PlaylistImportParser.Result parsedTxt = PlaylistImportParser.Parse(txt, true);
            Assert.AreEqual(1, parsedTxt.songs.Count);
            Assert.AreEqual("Grupo \"Elqui\"", parsedTxt.songs[0].artist);
            Assert.AreEqual("Tema \"Valle\"", parsedTxt.songs[0].title);

            // 2. Verificar que UnifiedMusicHub y DeviceNowPlayingService apuntan ambos a RadioElqui/musica_usuario.json
            GameObject hubHost = NewHost("QaRadio_R29Hub");
            UnifiedMusicHub hub = hubHost.AddComponent<UnifiedMusicHub>();
            PropertyInfo savePathProp = typeof(UnifiedMusicHub).GetProperty("SavePath", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(savePathProp);
            string hubPath = savePathProp.GetValue(hub) as string;
            string expectedSuffix = Path.Combine("RadioElqui", "musica_usuario.json");
            Assert.IsTrue(hubPath != null && hubPath.EndsWith(expectedSuffix, StringComparison.Ordinal),
                "UnifiedMusicHub debe persistir en RadioElqui/musica_usuario.json.");

            GameObject devHost = NewHost("QaRadio_R29Device");
            DeviceNowPlayingService dev = devHost.AddComponent<DeviceNowPlayingService>();
            InvokeNonPublic(dev, "Awake");
            FieldInfo devPathField = typeof(DeviceNowPlayingService).GetField("path", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(devPathField);
            string devPath = devPathField.GetValue(dev) as string;
            if (DeviceNowPlayingService.Supported(Application.platform))
            {
                Assert.IsTrue(devPath != null && devPath.EndsWith(expectedSuffix, StringComparison.Ordinal),
                    "DeviceNowPlayingService debe persistir en RadioElqui/musica_usuario.json (R29).");
            }
            InvokeNonPublic(dev, "OnDestroy");
        }
    }
}
#endif
