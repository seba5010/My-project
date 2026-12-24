#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Utilities;

namespace VillaDelChef.EditorTools
{
    [TestFixture]
    public class AntiAtascoEditModeTests
    {
        [Test]
        public void EvaluateHistory_ReturnsNone_WhenHistoryTooShortOrWindowNotElapsed()
        {
            Assert.AreEqual(StuckDecision.None, MovementStuckDetector.EvaluateHistory(null, 0));

            var single = new List<PositionTimeSample>
            {
                new PositionTimeSample(Vector2.zero, 0f)
            };
            Assert.AreEqual(StuckDecision.None, MovementStuckDetector.EvaluateHistory(single, 0));

            var underWindow = new List<PositionTimeSample>
            {
                new PositionTimeSample(Vector2.zero, 0f),
                new PositionTimeSample(Vector2.zero, 5.9f)
            };
            Assert.AreEqual(StuckDecision.None, MovementStuckDetector.EvaluateHistory(underWindow, 0));
        }

        [Test]
        public void EvaluateHistory_ReturnsNone_WhenCharacterAdvancesMoreThanThreshold()
        {
            var history = new List<PositionTimeSample>
            {
                new PositionTimeSample(new Vector2(0f, 0f), 0f),
                new PositionTimeSample(new Vector2(0.15f, 0f), 3f),
                new PositionTimeSample(new Vector2(0.25f, 0f), 6f)
            };

            Assert.AreEqual(StuckDecision.None, MovementStuckDetector.EvaluateHistory(history, 0));
        }

        [Test]
        public void EvaluateHistory_ReturnsRecalculateFirst_ThenGiveUp_WhenStuckInSixSeconds()
        {
            var history = new List<PositionTimeSample>
            {
                new PositionTimeSample(new Vector2(1f, 2f), 0f),
                new PositionTimeSample(new Vector2(1.1f, 2f), 3f),
                new PositionTimeSample(new Vector2(1.15f, 2f), 6f)
            };

            Assert.AreEqual(StuckDecision.Recalculate, MovementStuckDetector.EvaluateHistory(history, 0));
            Assert.AreEqual(StuckDecision.GiveUp, MovementStuckDetector.EvaluateHistory(history, 1));
        }

        [Test]
        public void EvaluateHistory_UsesSlidingWindow_AfterInitialNormalMovement()
        {
            var history = new List<PositionTimeSample>
            {
                new PositionTimeSample(new Vector2(0f, 0f), 0f),
                new PositionTimeSample(new Vector2(5f, 0f), 4f),
                new PositionTimeSample(new Vector2(5.05f, 0f), 7f),
                new PositionTimeSample(new Vector2(5.02f, 0f), 10f)
            };

            Assert.AreEqual(StuckDecision.Recalculate, MovementStuckDetector.EvaluateHistory(history, 0));
        }

        [Test]
        public void Tracker_RespectsPause_WhenDeltaGameTimeIsZero()
        {
            var tracker = new MovementStuckTracker();
            Assert.AreEqual(StuckDecision.None, tracker.Step(Vector2.zero, 0.5f));

            for (int i = 0; i < 100; i++)
            {
                Assert.AreEqual(StuckDecision.None, tracker.Step(Vector2.zero, 0f));
            }

            Assert.AreEqual(0.5f, tracker.ElapsedGameTime, 0.001f);
            Assert.AreEqual(0, tracker.RecalculationsUsed);
        }

        [Test]
        public void Tracker_RecalculatesOnce_AndGivesUpOnSecondSixSecondStall()
        {
            var tracker = new MovementStuckTracker();
            Vector2 pos = Vector2.zero;

            // 1. Avance normal inicial (2s)
            Assert.AreEqual(StuckDecision.None, tracker.Step(pos, 1f));
            pos = new Vector2(2f, 0f);
            Assert.AreEqual(StuckDecision.None, tracker.Step(pos, 1f));

            // 2. Atasco durante 5s desde el último punto (sin llegar a 6s todavía)
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(StuckDecision.None, tracker.Step(pos, 1f));
            }

            // 3. Al completar 6s sin avanzar > 0.2u -> Recalculate
            Assert.AreEqual(StuckDecision.Recalculate, tracker.Step(pos, 1f));
            Assert.AreEqual(1, tracker.RecalculationsUsed);

            // 4. Sigue atascado otros 5s -> None
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(StuckDecision.None, tracker.Step(pos, 1f));
            }

            // 5. Al completar otros 6s sin avanzar -> GiveUp
            Assert.AreEqual(StuckDecision.GiveUp, tracker.Step(pos, 1f));
        }

        [Test]
        public void Tracker_DoesNotGiveUp_WhenCharacterResumesMovingAfterRecalculate()
        {
            var tracker = new MovementStuckTracker();
            Vector2 pos = Vector2.zero;

            Assert.AreEqual(StuckDecision.None, tracker.Step(pos, 1f));
            for (int i = 0; i < 5; i++)
            {
                Assert.AreEqual(StuckDecision.None, tracker.Step(pos, 1f));
            }
            Assert.AreEqual(StuckDecision.Recalculate, tracker.Step(pos, 1f));

            // Tras recalcular, avanza 1.5 unidades cada segundo
            for (int i = 1; i <= 8; i++)
            {
                pos = new Vector2(i * 1.5f, 0f);
                Assert.AreEqual(StuckDecision.None, tracker.Step(pos, 1f));
            }
        }
    }
}
#endif
