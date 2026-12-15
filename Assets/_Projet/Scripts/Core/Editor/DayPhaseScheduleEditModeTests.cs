#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Environment;

namespace VillaDelChef.EditorTests
{
    public sealed class DayPhaseScheduleEditModeTests
    {
        [TestCase(4.99f, DayPhase.DeepNight)]
        [TestCase(5.0f, DayPhase.Dawn)]
        [TestCase(8.49f, DayPhase.Dawn)]
        [TestCase(8.5f, DayPhase.Day)]
        [TestCase(17.99f, DayPhase.Day)]
        [TestCase(18.0f, DayPhase.Sunset)]
        [TestCase(20.49f, DayPhase.Sunset)]
        [TestCase(20.5f, DayPhase.Night)]
        [TestCase(23.49f, DayPhase.Night)]
        [TestCase(23.5f, DayPhase.DeepNight)]
        [TestCase(0f, DayPhase.DeepNight)]
        [TestCase(24.0f, DayPhase.DeepNight)]
        [TestCase(26.0f, DayPhase.DeepNight)]
        public void GetPhase_ReturnsExpectedPhase(float hour, DayPhase expected)
        {
            Assert.AreEqual(expected, DayPhaseSchedule.GetPhase(hour));
        }

        [TestCase(5.99f, false)]
        [TestCase(6.0f, true)]
        [TestCase(20.49f, true)]
        [TestCase(20.5f, false)]
        public void IsShopOpen_ReturnsExpectedResult(float hour, bool expected)
        {
            Assert.AreEqual(expected, DayPhaseSchedule.IsShopOpen(hour));
        }

        [TestCase(20.5f, true)]
        [TestCase(12.0f, false)]
        [TestCase(3.0f, true)]
        public void AreLightsOn_ReturnsExpectedResult(float hour, bool expected)
        {
            Assert.AreEqual(expected, DayPhaseSchedule.AreLightsOn(hour));
        }

        [Test]
        public void GetPatienceDecayMultiplier_13h_ReturnsLunchMultiplier()
        {
            Assert.AreEqual(1.15f, DayPhaseSchedule.GetPatienceDecayMultiplier(13f), 0.0001f);
        }

        [Test]
        public void GetPatienceDecayMultiplier_20h_ReturnsDinnerMultiplier()
        {
            Assert.AreEqual(1.10f, DayPhaseSchedule.GetPatienceDecayMultiplier(20f), 0.0001f);
        }

        [Test]
        public void GetPatienceDecayMultiplier_16h_ReturnsAfternoonMultiplier()
        {
            Assert.AreEqual(0.90f, DayPhaseSchedule.GetPatienceDecayMultiplier(16f), 0.0001f);
        }

        [Test]
        public void GetPatienceDecayMultiplier_9h_ReturnsDefaultMultiplier()
        {
            Assert.AreEqual(1.0f, DayPhaseSchedule.GetPatienceDecayMultiplier(9f), 0.0001f);
        }
    }
}
#endif
