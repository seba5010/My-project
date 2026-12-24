using NUnit.Framework;
using UnityEngine.Video;
using VillaDelChef.Core;

namespace VillaDelChef.EditorTests
{
    /// <summary>Video de apertura al abrir el juego (pedido del dueño 2026-12-24).</summary>
    public class OpeningIntroEditModeTests
    {
        [Test]
        public void Clip_ExistsAndIsLightForMobile()
        {
            VideoClip clip = OpeningIntroPlayer.LoadClip();
            Assert.IsNotNull(clip, "Falta Resources/Video/apertura_juego.");
            Assert.AreEqual(1280, (int)clip.width);
            Assert.AreEqual(720, (int)clip.height);
            Assert.That(clip.length, Is.InRange(30.0, 60.0));
            Assert.AreEqual(1, clip.audioTrackCount, "La apertura lleva música.");
            Assert.Less(new System.IO.FileInfo(UnityEditor.AssetDatabase.GetAssetPath(clip)).Length, 25L * 1024 * 1024);
        }

        [Test]
        public void ShouldPlay_NeverInBatchModeOrWithoutClip()
        {
            Assert.IsTrue(OpeningIntroPlayer.ShouldPlay(false, true));
            Assert.IsFalse(OpeningIntroPlayer.ShouldPlay(true, true));
            Assert.IsFalse(OpeningIntroPlayer.ShouldPlay(false, false));
        }

        [Test]
        public void ShouldFinish_OnSkipEndErrorOrTimeout_ButIgnoresTheOpeningTap()
        {
            Assert.IsFalse(OpeningIntroPlayer.ShouldFinish(10f, 45, false, false, false));
            Assert.IsFalse(OpeningIntroPlayer.ShouldFinish(0.1f, 45, true, false, false), "El toque que abrió la app no salta.");
            Assert.IsTrue(OpeningIntroPlayer.ShouldFinish(1f, 45, true, false, false));
            Assert.IsTrue(OpeningIntroPlayer.ShouldFinish(45f, 45, false, true, false));
            Assert.IsTrue(OpeningIntroPlayer.ShouldFinish(0f, 45, false, false, true));
            Assert.IsTrue(OpeningIntroPlayer.ShouldFinish(48f, 45, false, false, false));
        }
    }
}
