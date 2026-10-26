#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using VillaDelChef.Phone;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Tests
{
    public sealed class RadioElquiV3Tests
    {
        [Test]
        public void Matcher_OrdersExactBeforePartialAndRejectsUnrelatedArtist()
        {
            int exact = MusicTrackMatcher.Score("Kidd Voodoo", "Tema", "Kidd Voodoo", "Latin");
            int partial = MusicTrackMatcher.Score("Kidd", "Tema", "Kidd Voodoo", "Latin");
            int unrelated = MusicTrackMatcher.Score("Kidd Voodoo", "Hidden in Plain Sight", "VoodooGod1", "");
            Assert.Greater(exact, partial);
            Assert.Greater(partial, 0);
            Assert.AreEqual(0, unrelated);
        }

        [Test]
        public void RightsPolicy_OnlyPlaysAuthorizedAudiusOrLocalAudio()
        {
            var audius = new VillaMusicTrack
            {
                id = "track-id", provider = "audius", availability = MusicAvailability.Streamable
            };
            var catalogOnly = new VillaMusicTrack
            {
                id = "catalog-id", provider = "audiomack", availability = MusicAvailability.Unavailable
            };
            var imported = new VillaMusicTrack { id = "import:1", provider = "import" };
            Assert.IsTrue(MusicRightsPolicy.CanPlay(audius));
            Assert.IsFalse(MusicRightsPolicy.CanPlay(catalogOnly));
            Assert.IsFalse(MusicRightsPolicy.CanPlay(imported));
        }

        [Test]
        public void LegacyAudiusTrack_IsMigratedWithoutChangingIdentity()
        {
            var track = new VillaMusicTrack { id = "old-id", title = "Tema", provider = "audius" };
            MusicRightsPolicy.MigrateLegacy(track);
            Assert.AreEqual("old-id", track.id);
            Assert.AreEqual("Tema", track.title);
            Assert.AreEqual("Audius", track.sourceLabel);
            Assert.AreEqual(MusicAvailability.Streamable, track.availability);
        }

        [Test]
        public void Audiomack_RemainsDisabledUntilRightsAndCredentialsAreVerified()
        {
            var provider = new AudiomackProvider();
            Assert.IsFalse(provider.IsEnabled);
            Assert.IsFalse(provider.Capabilities.inGameAudio);
            StringAssert.Contains("autorizacion", provider.DisabledReason);
        }

        [Test]
        public void LocalTrack_RequiresARealPrivateFile()
        {
            string path = Path.GetTempFileName();
            try
            {
                var local = new VillaMusicTrack
                {
                    provider = "local", localPath = path, availability = MusicAvailability.LocalFile
                };
                Assert.IsTrue(MusicRightsPolicy.CanPlay(local));
                File.Delete(path);
                Assert.IsFalse(MusicRightsPolicy.CanPlay(local));
            }
            finally
            {
                if (File.Exists(path)) File.Delete(path);
            }
        }
    }
}
#endif
