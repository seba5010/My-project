#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.Core;

namespace VillaDelChef.EditorTests
{
    public class QaCicloVidaAndroidEditModeTests
    {
        [TestCase(true)]
        [TestCase(false)]
        public void FocusPauseQuit_OneWriteUntilBothSignalsClear(bool focusFirst)
        {
            var state = new AppInterruption();
            int writes = 0;
            bool Write() { writes++; return true; }

            if (focusFirst) state.SetFocus(false);
            else state.SetPause(true);
            state.SaveOnce(1, false, false, Write);
            state.SetFocus(false);
            state.SetPause(true);
            state.SaveOnce(200, false, false, Write);
            state.SaveOnce(201, false, false, Write);
            Assert.AreEqual(1, writes);

            if (focusFirst) state.SetFocus(true);
            else state.SetPause(false);
            Assert.IsTrue(state.Suspended);
            state.SetFocus(true);
            state.SetPause(false);
            Assert.IsFalse(state.Suspended);
            state.SetPause(true);
            state.SaveOnce(202, false, false, Write);
            Assert.AreEqual(2, writes);
        }

        [Test]
        public void LoadingSkipsWrite_FailureAllowsRetry_DirtyChangesPersist()
        {
            var state = new AppInterruption();
            state.SetPause(true);
            int attempts = 0;
            bool Write() => ++attempts > 1;
            state.SaveOnce(1, true, true, Write);
            Assert.Zero(attempts);
            state.SaveOnce(2, false, false, Write);
            state.SaveOnce(3, false, false, Write);
            state.SaveOnce(4, false, false, Write);
            Assert.AreEqual(2, attempts);
            state.SaveOnce(5, false, true, Write);
            Assert.AreEqual(3, attempts);
        }

        [Test]
        public void ManualSaveThenPauseSameFrame_NoSecondWrite()
        {
            var state = new AppInterruption();
            state.RecordSave(42);
            state.SetPause(true);
            state.SaveOnce(42, false, false, () => throw new AssertionException("Duplicate pause"));
            state.SaveOnce(43, false, false, () => throw new AssertionException("Duplicate quit"));
        }
    }
}
#endif
