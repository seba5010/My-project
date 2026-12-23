using System.Threading;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Phone;
using Kind = VillaDelChef.Phone.DeviceNowPlayingService.SourceKind;

namespace VillaDelChef.Core.Editor
{
    public class MusicaDispositivoAndroidEditModeTests
    {
        [TestCase(RuntimePlatform.Android, Kind.Android)]
        [TestCase(RuntimePlatform.WindowsEditor, Kind.Windows)]
        [TestCase(RuntimePlatform.WindowsPlayer, Kind.Windows)]
        [TestCase(RuntimePlatform.OSXEditor, Kind.None)]
        [TestCase(RuntimePlatform.IPhonePlayer, Kind.None)]
        public void SeleccionaFuente(RuntimePlatform platform, Kind expected)
        {
            Assert.AreEqual(expected, DeviceNowPlayingService.SelectSource(platform));
        }

        [Test]
        public void SinAccesoEnEditorNoPublicaPista()
        {
            var source = new AndroidNowPlayingSource();
            source.RefreshAccess();
            Assert.IsFalse(source.HasAccess);
            string result = source.ReadAsync(CancellationToken.None).GetAwaiter().GetResult();
            Assert.IsNull(result);
            Assert.IsFalse(DeviceNowPlayingService.TryParse(result, out VillaMusicTrack song));
            Assert.IsNull(song);
        }
    }
}
