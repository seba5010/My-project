#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Phone;
using VillaDelChef.UI;

namespace VillaDelChef.Tests
{
    public sealed class RadioElquiMobilePatchTests
    {
        [TestCase("Kidd Voodoo")]
        [TestCase("kid vodoo")]
        public void KiddVoodoo_ToleratesExactNameAndMinorTypo(string query)
        {
            Assert.Greater(UnifiedMusicHub.RadioElquiRelevance(query, "Tema", "Kidd Voodoo", "Latin"), 0);
        }

        [TestCase("Kidd Voodoo", "Hidden in Plain Sight 2", "VooDooGod1")]
        [TestCase("kid vodoo", "1. PsychoMonster Kid", "Voodoo Lirikae")]
        [TestCase("kid vodoo", "JAIDPIT - Voodoo", "JAIDPIT")]
        public void KiddVoodoo_RejectsCurrentAudiusFalsePositives(string query, string title, string artist)
        {
            Assert.AreEqual(0, UnifiedMusicHub.RadioElquiRelevance(query, title, artist, ""));
        }

        [TestCase(0.60f)]
        [TestCase(0.71f)]
        [TestCase(1.86f)]
        public void MobileControlHeight_AlwaysProducesAtLeast44PhysicalPixels(float physicalScale)
        {
            float authored = PhoneUIController.RadioElquiControlHeightForScale(physicalScale);
            Assert.GreaterOrEqual(authored * physicalScale, 44f);
        }
    }
}
#endif
