#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using VillaDelChef.Phone;

namespace VillaDelChef.Tests
{
    public class RadioElquiFederatedTests
    {
        private static VillaMusicTrack Make(string title, string artist, string provider, string id)
        {
            return new VillaMusicTrack { title = title, artist = artist, id = id, provider = provider };
        }

        [Test]
        public void AudioMime_AdmiteFormatosSoportados()
        {
            Assert.AreEqual("audio/mpeg", RadioElquiFederatedProviders.GetSupportedAudioType("audio/mpeg", "https://example.com/stream"));
            Assert.AreEqual("audio/ogg", RadioElquiFederatedProviders.GetSupportedAudioType("", "https://example.com/a.ogg"));
            Assert.AreEqual("audio/wav", RadioElquiFederatedProviders.GetSupportedAudioType("audio/x-wav", "https://example.com/stream"));
            Assert.IsNull(RadioElquiFederatedProviders.GetSupportedAudioType("audio/flac", "https://example.com/audio.flac"));
        }

        [Test]
        public void Merge_EliminaDuplicadosEntreProveedores()
        {
            var songs = new List<VillaMusicTrack> {
                Make("Canción", "Grupo Elqui", "openverse", "open-1"),
                Make("Cancion", "Grupo-Elqui", "audius", "aud-1"),
                Make("Otra", "Grupo Elqui", "ccmixter", "cc-2")
            };
            var merged = RadioElquiFederatedProviders.EditorMergeForTests(songs, "Grupo Elqui");
            Assert.AreEqual(2, merged.Count);
            Assert.AreEqual("audius", merged.Find(x => x.title == "Cancion").provider);
        }

        [Test]
        public void Merge_DescartaResultadosQueNoCoinciden()
        {
            var songs = new List<VillaMusicTrack> {
                Make("Cancion ajena", "Artista ajeno", "audius", "bad-1"),
                Make("Rock Elqui", "Banda", "openverse", "good-1")
            };
            var merged = RadioElquiFederatedProviders.EditorMergeForTests(songs, "Elqui");
            Assert.AreEqual(1, merged.Count);
            Assert.AreEqual("Rock Elqui", merged[0].title);
        }

        [Test]
        public void License_NoAutorizarNcNiOrigenInseguro()
        {
            var track = Make("Song", "Author", "openverse", "ov-1");
            track.streamUrl = "https://example.org/song.mp3";
            track.mediaType = "audio/mpeg";
            track.licenseCode = "BY-NC";
            track.licenseUrl = "https://creativecommons.org/licenses/by-nc/4.0/";
            Assert.IsFalse(RadioElquiFederatedProviders.HasValidStream(track));
            track.licenseCode = "BY";
            track.licenseUrl = "https://creativecommons.org/licenses/by/4.0/";
            Assert.IsTrue(RadioElquiFederatedProviders.HasValidStream(track));
            track.streamUrl = "http://example.org/song.mp3";
            Assert.IsFalse(RadioElquiFederatedProviders.HasValidStream(track));
        }

        [Test]
        public void Failure_OcultaPistaSinBorrarlaDelObjeto()
        {
            var song = Make("Prueba de red", "Grupo", "audius", "unavailable-unique-test-track");
            Assert.IsTrue(RadioElquiFederatedProviders.Visible(song));
            RadioElquiFederatedProviders.HideFailedTrack(song);
            Assert.IsFalse(RadioElquiFederatedProviders.Visible(song));
            Assert.AreEqual("Prueba de red", song.title);
        }
    }
}
#endif
