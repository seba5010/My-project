#if UNITY_EDITOR
using System;
using NUnit.Framework;
using VillaDelChef.EditorTools;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public class BuildSwitchesEditModeTests
    {
        private const string Root = "Assets/_Projet/Scenes/";
        private static readonly string[] Current =
        {
            Root + "00_Boot.unity",
            Root + "01_MainMenu.unity",
            Root + "02_Restaurant.unity",
            Root + "03_Prologue.unity",
            Root + "02_Restaurant_Plaza.unity",
            Root + "04_ShopInterior.unity",
            Root + "05_Vicuna.unity"
        };

        [Test]
        public void DefaultsPreserveCurrentBuild()
        {
            var args = Array.Empty<string>();
            var scenes = BuildSwitches.SelectScenes((string[])Current.Clone(), args);
            CollectionAssert.AreEqual(Current, scenes);
            Assert.IsFalse(BuildSwitches.UseAab(args));
            Assert.AreEqual(0, BuildSwitches.TargetSdk(args));
        }

        [Test]
        public void CompletoPreservesEnabledOrderWithoutRequiringVicuna()
        {
            var enabled = new[] { Current[0], Current[1], Current[3], Current[2], Current[4], Current[5] };
            CollectionAssert.AreEqual(enabled,
                BuildSwitches.SelectScenes((string[])enabled.Clone(), new[] { "-scope", "Completo" }));
        }

        [Test]
        public void SoloRestauranteSelectsFourScenesInLaunchOrder()
        {
            var args = new[] { "-scope", "SoloRestaurante" };
            var expected = new[]
            {
                Root + "00_Boot.unity",
                Root + "01_MainMenu.unity",
                Root + "03_Prologue.unity",
                Root + "02_Restaurant.unity"
            };
            CollectionAssert.AreEqual(expected, BuildSwitches.SelectScenes(Current, args));
            var onlyFour = new[] { Current[0], Current[1], Current[2], Current[3] };
            CollectionAssert.AreEqual(expected, BuildSwitches.SelectScenes(onlyFour, args));
            Assert.Throws<ArgumentException>(() => BuildSwitches.SelectScenes(onlyFour, Array.Empty<string>()));
            Assert.Throws<ArgumentException>(() =>
                BuildSwitches.SelectScenes(new[] { Current[0], Current[1], Current[2] }, args));
        }

        [Test]
        public void AndroidOverridesAndInvalidArguments()
        {
            var args = new[] { "-aab", "-targetSdk", "35" };
            Assert.IsTrue(BuildSwitches.UseAab(args));
            Assert.AreEqual(35, BuildSwitches.TargetSdk(args));
            Assert.Throws<ArgumentException>(() => BuildSwitches.TargetSdk(new[] { "-targetSdk", "25" }));
            Assert.Throws<ArgumentException>(() => BuildSwitches.TargetSdk(new[] { "-targetSdk" }));
            Assert.Throws<ArgumentException>(() => BuildSwitches.SelectScenes(Current, new[] { "-scope", "Otro" }));
        }
    }
}
#endif
