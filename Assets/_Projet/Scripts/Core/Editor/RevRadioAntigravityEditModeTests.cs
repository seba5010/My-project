using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Phone;

namespace VillaDelChef.Core.Editor
{
    public class RevRadioAntigravityEditModeTests
    {
        [Test]
        public void BibliotecaPreviaConservaListasYRecuperaPreferenciasUnaVez()
        {
            const string original = @"{""playlists"":[{""name"":""Sol"",""tracks"":[{""title"":""Mar""}]}],""queue"":[1],""history"":[2]}";
            DeviceMusicSettings settings = DeviceMusicSettings.ReadPreferences(original,
                () => @"{""detect"":true,""lookup"":true,""genres"":{""k"":""rock""}}");
            Assert.AreEqual("rock", settings.Genre("k"));
            settings.detect = false;
            string merged = settings.MergeInto(original);
            JObject library = JObject.Parse(merged);
            Assert.IsTrue(library.Remove("deviceMusic"));
            Assert.IsTrue(JToken.DeepEquals(JObject.Parse(original), library));
            Assert.IsFalse(DeviceMusicSettings.ReadPreferences(merged,
                () => throw new System.InvalidOperationException()).detect);
        }

        [Test]
        public void NoReemplazaBibliotecaTruncada()
        {
            Assert.Throws<JsonReaderException>(() => new DeviceMusicSettings().MergeInto("{"));
        }

        [Test]
        public void MismaCancionReintentaTrasEsperaSinDuplicarConsultaEnCache()
        {
            DeviceMusicSettings settings = DeviceMusicSettings.ReadPreferences("{}", () => null);
            string key = DeviceMusicSettings.Key("Sol", "Mar");
            Assert.IsFalse(settings.detect);
            Assert.IsFalse(settings.lookup);
            settings.detect = true;
            Assert.IsFalse(settings.ShouldLookup(key, true));
            settings.lookup = true;
            Assert.IsFalse(settings.ShouldLookup(key, false));
            Assert.IsTrue(settings.ShouldLookup(key, true));
            string genre;
            Assert.IsFalse(DeviceNowPlayingService.TryReadGenre("<html>", out genre));
            Assert.IsFalse(DeviceNowPlayingService.TryReadGenre("{}", out genre));
            Assert.IsTrue(DeviceNowPlayingService.TryReadGenre(@"{""results"":[{""primaryGenreName"":""Rock""}]}", out genre));
            settings.Remember(key, genre);
            Assert.IsFalse(settings.ShouldLookup(key, true));
        }

        [TestCase(RuntimePlatform.WindowsPlayer, DeviceNowPlayingService.SourceKind.Windows)]
        [TestCase(RuntimePlatform.Android, DeviceNowPlayingService.SourceKind.Android)]
        public void SeleccionaFuente(RuntimePlatform platform, DeviceNowPlayingService.SourceKind expected)
        {
            Assert.AreEqual(expected, DeviceNowPlayingService.SelectSource(platform));
        }
    }
}
