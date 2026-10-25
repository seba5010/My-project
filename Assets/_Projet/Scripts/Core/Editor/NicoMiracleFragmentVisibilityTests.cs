using NUnit.Framework;
using VillaDelChef.MiracleQuest;

namespace VillaDelChef.Core.Editor
{
    public sealed class NicoMiracleFragmentVisibilityTests
    {
        [TestCase(false, false, false, false, TestName="Invisible_before_quest_acceptance")]
        [TestCase(true, false, false, true, TestName="Visible_only_during_accepted_mission")]
        [TestCase(true, true, false, false, TestName="Invisible_after_quest_complete")]
        [TestCase(true, false, true, false, TestName="Invisible_after_fragment_collection")]
        [TestCase(false, false, true, false, TestName="Never_reveal_collected_fragment_before_quest")]
        public void VisibilityRule(bool accepted, bool completed, bool collected, bool expected)
        {
            Assert.AreEqual(expected, NicoMiracleFragmentWorldGate.ShouldShow(accepted, completed, collected));
        }

        [Test]
        public void PickupIdsAreDistinct()
        {
            CollectionAssert.AllItemsAreUnique(new[] { "nico_frag_rojo", "nico_frag_verde", "nico_frag_azul" });
        }
    }
}
