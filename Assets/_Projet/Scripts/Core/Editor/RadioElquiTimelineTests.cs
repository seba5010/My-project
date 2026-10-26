#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.UI;

namespace VillaDelChef.Tests
{
    public class RadioElquiTimelineTests
    {
        [Test] public void FormatsZero() => Assert.AreEqual("0:00", RadioElquiTimelineView.FormatTime(0f));
        [Test] public void FormatsSeconds() => Assert.AreEqual("0:09", RadioElquiTimelineView.FormatTime(9.7f));
        [Test] public void FormatsMinutes() => Assert.AreEqual("3:42", RadioElquiTimelineView.FormatTime(222.2f));
        [Test] public void FormatsHours() => Assert.AreEqual("1:02:03", RadioElquiTimelineView.FormatTime(3723f));
        [Test] public void GuardsNegativeAndInvalid()
        {
            Assert.AreEqual("0:00", RadioElquiTimelineView.FormatTime(-10f));
            Assert.AreEqual("0:00", RadioElquiTimelineView.FormatTime(float.NaN));
        }
    }
}
#endif
