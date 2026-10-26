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

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            yield return new EnterPlayMode();
            host = new GameObject("RadioElquiTimelineFunctionalQA");
            host.AddComponent<AudioListener>();
            radio = host.AddComponent<CustomRadioManager>();
            radio.OnPlaybackError += message => playbackError = message;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (radio != null) radio.StopRadio();
            if (host != null) UnityEngine.Object.Destroy(host);
            yield return null;
            yield return new ExitPlayMode();
        }

        [UnityTest]
        public IEnumerator LocalMp3_LoadsAdvancesPausesAndSeeks()
        {
            string path = System.Environment.GetEnvironmentVariable("RADIO_ELQUI_QA_MP3");
            Assert.That(path, Is.Not.Null.And.Not.Empty, "Falta RADIO_ELQUI_QA_MP3");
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
            Assert.That(id, Is.Not.Null.And.Not.Empty, "Falta RADIO_ELQUI_QA_AUDIUS_ID");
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

        private IEnumerator WaitUntilLoaded(float timeoutSeconds)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (radio.IsLoading && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(radio.IsLoading, Is.False, "La carga excedio el timeout");
            Assert.That(radio.IsPlaying, Is.True,
                "Unity no inicio el AudioSource. Duracion=" + radio.PlaybackDuration +
                "; error=" + (playbackError ?? "<sin evento>"));
        }
    }
}
#endif
