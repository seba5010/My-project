using Newtonsoft.Json;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Phone;

namespace VillaDelChef.Core.Editor
{
    public class MusicaDispositivoEditModeTests
    {
        [Test]
        public void LeeUnicodeYComillas()
        {
            Assert.IsTrue(DeviceNowPlayingService.TryParse(
                "{\"playing\":true,\"title\":\" Río \",\"artist\":\"Grupo \\\"Sol\\\"\"}", out var song));
            Assert.AreEqual("Río", song.title);
            Assert.AreEqual("Grupo \"Sol\"", song.artist);
            Assert.AreEqual("Desconocido", song.genre);
        }

        [TestCase(null)]
        [TestCase("{")]
        [TestCase("null")]
        [TestCase("{\"playing\":false,\"title\":\"Sol\"}")]
        [TestCase("{\"playing\":\"true\",\"title\":\"Sol\"}")]
        [TestCase("{\"playing\":true,\"title\":42}")]
        [TestCase("{\"playing\":true,\"title\":\" \"}")]
        public void IgnoraSesionesInvalidas(string json)
        {
            Assert.IsFalse(DeviceNowPlayingService.TryParse(json, out var song));
            Assert.IsNull(song);
        }

        [Test]
        public void SinAmbosPermisosNoSeConstruyePeticion()
        {
            var options = new DeviceMusicSettings();
            Assert.IsFalse(options.detect);
            Assert.IsFalse(options.lookup);
            Assert.IsNull(options.SearchUrl("Sol", "Mar"));
            options.detect = true;
            Assert.IsNull(options.SearchUrl("Sol", "Mar"));
            options.detect = false;
            options.lookup = true;
            Assert.IsNull(options.SearchUrl("Sol", "Mar"));
        }

        [TestCase("Hip-Hop", "urbano")]
        [TestCase(null, "Desconocido")]
        public void CachePersisteYSeIgnoraAlRetirarPermiso(string genre, string expected)
        {
            var options = new DeviceMusicSettings { detect = true, lookup = true };
            string key = DeviceMusicSettings.Key("A&B", "Mar");
            StringAssert.Contains("%26", options.SearchUrl("A&B", "Mar"));
            options.Remember(key, genre);
            var restored = JsonConvert.DeserializeObject<DeviceMusicSettings>(JsonConvert.SerializeObject(options));
            Assert.AreEqual(expected, restored.Genre(key));
            Assert.IsNull(restored.SearchUrl("A&B", "Mar"));
            Assert.IsNotNull(restored.SearchUrl("A&B", "Otro"));
            restored.lookup = false;
            Assert.IsNull(restored.Genre(key));
            Assert.IsNull(restored.SearchUrl("A&B", "Mar"));
        }

        [TestCase(RuntimePlatform.Android, true)]
        [TestCase(RuntimePlatform.IPhonePlayer, false)]
        [TestCase(RuntimePlatform.LinuxPlayer, false)]
        [TestCase(RuntimePlatform.OSXEditor, false)]
        [TestCase(RuntimePlatform.WindowsEditor, true)]
        [TestCase(RuntimePlatform.WindowsPlayer, true)]
        public void PlataformasCompatibles(RuntimePlatform platform, bool expected)
        {
            Assert.AreEqual(expected, DeviceNowPlayingService.Supported(platform));
        }
    }
}
