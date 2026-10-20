#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Restaurant;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_ORD_015_SHIFT_SUMMARY")]
    public sealed class ShiftSummaryServiceEditModeTests
    {
        private GameObject root;
        private ShiftSummaryService service;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("ShiftSummaryService_Test");
            service = root.AddComponent<ShiftSummaryService>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
        }

        [Test]
        public void T1_ZeroOrdersProducesValidSummary()
        {
            service.BeginShift(10f);
            ShiftSummary summary = service.CloseShift(20f);

            Assert.AreEqual(0, summary.TotalOrders);
            Assert.AreEqual(0f, summary.averageWaitSeconds);
            Assert.AreEqual("vc_review_01", summary.reviews.Single().reviewId);
        }

        [Test]
        public void T2_FinalOutcomesDriveCountsAndAverage()
        {
            service.BeginShift(0f);
            service.RecordOutcome(Outcome("a", true, 10f, "rec_completo_italiano"));
            service.RecordOutcome(Outcome("b", false, 20f, "rec_otro"));
            ShiftSummary summary = service.CloseShift(30f);

            Assert.AreEqual(1, summary.servedOrders);
            Assert.AreEqual(1, summary.abandonedOrders);
            Assert.AreEqual(15f, summary.averageWaitSeconds);
            CollectionAssert.AreEqual(new[] { "rec_completo_italiano" }, summary.servedRecipeIds);
        }

        [Test]
        public void T3_DuplicateOutcomeIsIdempotent()
        {
            service.BeginShift(0f);
            OrderBoardService.OrderOutcome outcome = Outcome("same", true, 8f, "rec_a");
            service.RecordOutcome(outcome);
            service.RecordOutcome(outcome);

            Assert.AreEqual(1, service.CloseShift(10f).TotalOrders);
        }

        [Test]
        public void T4_ClosingTwiceDoesNotDuplicateReviews()
        {
            service.BeginShift(0f);
            service.RecordOutcome(Outcome("a", true, 5f, "rec_a"));
            ShiftSummary first = service.CloseShift(10f);
            ShiftSummary second = service.CloseShift(20f);

            Assert.AreSame(first, second);
            Assert.AreEqual(1, second.reviews.Count);
        }

        [Test]
        public void T5_ReviewsAreAuthoredAndLimitedToThree()
        {
            service.BeginShift(0f);
            service.RecordOutcome(Outcome("a", true, 5f, "rec_completo_italiano"));
            service.RecordOutcome(Outcome("b", true, 6f, "rec_completo_italiano"));
            service.RecordOutcome(Outcome("c", true, 7f, "rec_charquican"));
            service.RecordOutcome(Outcome("d", false, 8f, "rec_otro"));
            ShiftSummary summary = service.CloseShift(10f);

            Assert.LessOrEqual(summary.reviews.Count, 3);
            CollectionAssert.AreEquivalent(
                new[] { "vc_review_08", "vc_review_09", "vc_review_12" },
                summary.reviews.Select(review => review.reviewId));
        }

        [Test]
        public void T6_SummaryContainsNoCustomerIdentityFields()
        {
            HashSet<string> fields = typeof(ShiftSummary).GetFields().Select(field => field.Name).ToHashSet();
            Assert.IsFalse(fields.Contains("customerName"));
            Assert.IsFalse(fields.Contains("customerSessionId"));
            Assert.IsFalse(fields.Contains("customer"));
        }

        private static OrderBoardService.OrderOutcome Outcome(string id, bool served, float wait, string recipeId)
        {
            return new OrderBoardService.OrderOutcome
            {
                outcomeId = id,
                served = served,
                waitSeconds = wait,
                recipeId = recipeId
            };
        }
    }
}
#endif
