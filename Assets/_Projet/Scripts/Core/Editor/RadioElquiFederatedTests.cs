#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using VillaDelChef.Phone;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Tests
{
    /// <summary>
    /// Pruebas de la capa federada V5 sin depender de red: licencias, deduplicacion,
    /// prioridad, cuarentena temporal y migracion de datos V2-V4.
    /// </summary>
    public class RadioElquiFederatedTests
    {
        [SetUp]
        public void SetUp()
        {
            RadioElquiFederatedProviders.ClearTemporaryFailuresForTests();
        }

        [TearDown]
        public void TearDown()
        {
            RadioElquiFederatedProviders.ClearTemporaryFailuresForTests();
        }

        private static VillaMusicTrack Make(string title, string artist, string provider, string id)
        {
            return new VillaMusicTrack { title = title, artist = artist, id = id, provider = provider };
        }

        private static VillaMusicTrack CcMixter(string id = "42", string title = "Canción Elqui",
            string artist = "Grupo Elqui")
        {
            return new VillaMusicTrack
            {
                id = id,
                title = title,
                artist = artist,
                provider = "ccmixter",
                availability = MusicAvailability.Streamable,
                streamUrl = "https://ccmixter.org/content/42/42_-_Grupo_Elqui_-_Cancion_Elqui.mp3",
                mediaType = "audio/mpeg",
                licenseUrl = "https://creativecommons.org/licenses/by/3.0/",
                licenseCode = "CC BY"
            };
        }

        private static VillaMusicTrack Openverse(string id = "open-1", string license = "by")
        {
            return new VillaMusicTrack
            {
                id = id,
                title = "Canción Elqui",
                artist = "Grupo Elqui",
                provider = "openverse",
                availability = MusicAvailability.Streamable,
                streamUrl = "https://upload.wikimedia.org/audio/elqui.ogg",
                mediaType = "audio/ogg",
                licenseUrl = license == "cc0"
                    ? "https://creativecommons.org/publicdomain/zero/1.0/"
                    : "https://creativecommons.org/licenses/by/4.0/",
                licenseCode = license.ToUpperInvariant()
            };
        }

        [Test]
        public void AudioMime_AdmiteFormatosSoportados()
        {
            Assert.AreEqual("audio/mpeg", RadioElquiFederatedProviders.GetSupportedAudioType("audio/mpeg", "https://example.com/stream"));
            Assert.AreEqual("audio/ogg", RadioElquiFederatedProviders.GetSupportedAudioType("", "https://example.com/a.ogg"));
            Assert.AreEqual("audio/wav", RadioElquiFederatedProviders.GetSupportedAudioType("audio/x-wav", "https://example.com/stream"));
            Assert.AreEqual("audio/mpeg", RadioElquiFederatedProviders.GetSupportedAudioType("mp3", "https://example.com/no-extension"));
            Assert.IsNull(RadioElquiFederatedProviders.GetSupportedAudioType("audio/flac", "https://example.com/stream.flac"));
        }

        [Test]
        public void License_NoAutorizaNcNiHttp()
        {
            Assert.IsTrue(RadioElquiFederatedProviders.IsAllowedOpenLicense("by",
                "https://creativecommons.org/licenses/by/4.0/"));
            Assert.IsTrue(RadioElquiFederatedProviders.IsAllowedOpenLicense("cc0",
                "https://creativecommons.org/publicdomain/zero/1.0/"));
            Assert.IsFalse(RadioElquiFederatedProviders.IsAllowedOpenLicense("by-nc",
                "https://creativecommons.org/licenses/by-nc/4.0/"));
            Assert.IsFalse(RadioElquiFederatedProviders.IsAllowedOpenLicense("by",
                "http://creativecommons.org/licenses/by/4.0/"));
        }

        [Test]
        public void License_NormalizaCreativeCommonsHttps()
        {
            Assert.AreEqual("https://creativecommons.org/licenses/by/2.5/",
                RadioElquiFederatedProviders.NormalizeCreativeCommonsHttpsUrl(
                    "http://creativecommons.org/licenses/by/2.5/"));
            Assert.AreEqual("https://creativecommons.org/publicdomain/zero/1.0/",
                RadioElquiFederatedProviders.NormalizeCreativeCommonsHttpsUrl(
                    "https://creativecommons.org/publicdomain/zero/1.0/"));
            Assert.IsNull(RadioElquiFederatedProviders.NormalizeCreativeCommonsHttpsUrl(
                "https://example.com/license"));
        }

        [Test]
        public void RightsPolicy_AllowsCcMixterAndOpenverseWithValidStream()
        {
            Assert.IsTrue(MusicRightsPolicy.CanPlay(CcMixter()));
            Assert.IsTrue(MusicRightsPolicy.CanPlay(Openverse()));
            Assert.IsTrue(MusicRightsPolicy.CanPlay(Openverse("open-2", "cc0")));
            Assert.IsFalse(MusicRightsPolicy.CanPlay(Openverse("open-3", "by-nc")));

            var insecure = CcMixter();
            insecure.streamUrl = "http://ccmixter.org/content/42/42.mp3";
            Assert.IsFalse(MusicRightsPolicy.CanPlay(insecure));
        }

        [Test]
        public void Merge_EliminaDuplicadosYRespetaPrioridadAudius()
        {
            var merged = RadioElquiFederatedProviders.EditorMergeForTests(new List<VillaMusicTrack>
            {
                Make("Canción", "Grupo Elqui", "ccmixter", "c1"),
                Make("Cancion", "Grupo-Elqui", "audius", "a1"),
                Make("Otra", "Grupo Elqui", "openverse", "o1")
            }, "Grupo Elqui");

            Assert.AreEqual(2, merged.Count);
            Assert.AreEqual("audius", merged.Find(x => x.title == "Cancion").provider);
        }

        [Test]
        public void Merge_ConservaResultadosDelBuscadorAunqueNoCoincidanEnTitulo()
        {
            var merged = RadioElquiFederatedProviders.EditorMergeForTests(new List<VillaMusicTrack>
            {
                Make("Canción ajena", "Artista ajeno", "openverse", "x"),
                Make("Rock Elqui", "Banda", "ccmixter", "y")
            }, "Elqui");

            // La API ya aplica la busqueda; el merge no debe borrar grabaciones distintas.
            Assert.AreEqual(2, merged.Count);
            Assert.AreEqual("Rock Elqui", merged[0].title);
        }

        [Test]
        public void Failure_OcultaPistaYLaReapareceTrasVencimiento()
        {
            var song = CcMixter("hidden-1");
            Assert.IsTrue(RadioElquiFederatedProviders.Visible(song));

            RadioElquiFederatedProviders.HideFailedTrack(song);
            Assert.IsFalse(RadioElquiFederatedProviders.Visible(song));
            Assert.IsTrue(RadioElquiFederatedProviders.IsTrackHidden(song));
            Assert.IsFalse(MusicRightsPolicy.CanPlayNow(song));

            RadioElquiFederatedProviders.ExpireTemporaryFailuresForTests();
            Assert.IsTrue(RadioElquiFederatedProviders.HasExpiredFailures());
            Assert.IsTrue(RadioElquiFederatedProviders.Visible(song));
            Assert.IsTrue(MusicRightsPolicy.CanPlayNow(song));
        }

        [Test]
        public void Failure_ApiPausadaNoBloqueaOtrasFuentes()
        {
            RadioElquiFederatedProviders.HideFailedApi("ccmixter", 429);
            Assert.IsFalse(RadioElquiFederatedProviders.CanQueryApi("ccmixter"));
            Assert.IsTrue(RadioElquiFederatedProviders.CanQueryApi("audius"));
            Assert.IsTrue(RadioElquiFederatedProviders.CanQueryApi("openverse"));
            Assert.AreEqual("disponible", RadioElquiFederatedProviders.ApiStatusLabel("audius"));
        }

        [Test]
        public void MigrateLegacy_InfiereDisponibilidadSinBorrarMetadatos()
        {
            var song = CcMixter("legacy-1", "Vieja canción", "Artista");
            song.availability = MusicAvailability.Unavailable;
            song.sourceLabel = string.Empty;

            MusicRightsPolicy.MigrateLegacy(song);

            Assert.AreEqual(MusicAvailability.Streamable, song.availability);
            Assert.AreEqual("ccMixter", song.sourceLabel);
            Assert.AreEqual("Vieja canción", song.title);
            Assert.AreEqual("Artista", song.artist);
            Assert.AreEqual("https://ccmixter.org/content/42/42_-_Grupo_Elqui_-_Cancion_Elqui.mp3", song.streamUrl);
        }

        [Test]
        public void LibraryVersion_EsV5()
        {
            System.Type libraryType = typeof(UnifiedMusicHub).Assembly.GetType(
                "VillaDelChef.Phone.VillaMusicLibraryData");
            Assert.IsNotNull(libraryType);
            object library = System.Activator.CreateInstance(libraryType, true);
            FieldInfo versionField = libraryType.GetField("version");
            Assert.IsNotNull(versionField);
            Assert.AreEqual(5, versionField.GetValue(library));
        }

        [Test]
        public void Clone_ConservaCamposNuevosV5()
        {
            var source = CcMixter("clone-1");
            source.attribution = "Canción Elqui — Grupo Elqui — CC BY";
            MethodInfo cloneMethod = typeof(UnifiedMusicHub).GetMethod(
                "Clone", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(cloneMethod, "No se encontro UnifiedMusicHub.Clone");

            var clone = (VillaMusicTrack)cloneMethod.Invoke(null, new object[] { source });

            Assert.AreNotSame(source, clone);
            Assert.AreEqual(source.streamUrl, clone.streamUrl);
            Assert.AreEqual(source.mediaType, clone.mediaType);
            Assert.AreEqual(source.licenseUrl, clone.licenseUrl);
            Assert.AreEqual(source.licenseCode, clone.licenseCode);
            Assert.AreEqual(source.attribution, clone.attribution);
            Assert.AreEqual(source.availability, clone.availability);
        }
    }
}
#endif
