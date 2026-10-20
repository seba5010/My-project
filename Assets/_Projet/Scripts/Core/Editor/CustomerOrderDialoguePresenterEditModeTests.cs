#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_ORD_007_DIALOGUE")]
    public sealed class CustomerOrderDialoguePresenterEditModeTests
    {
        private CustomerDialogueSO catalog;
        private CustomerOrderDialoguePresenter presenter;

        [SetUp]
        public void SetUp()
        {
            catalog = ScriptableObject.CreateInstance<CustomerDialogueSO>();
            Add(CustomerDialogueEvent.Order, CustomerArchetype.Normal, "Quiero un {recipeName}, por favor.");
            Add(CustomerDialogueEvent.Order, CustomerArchetype.Normal, "Me tinca un {recipeName}; eso sí.");
            Add(CustomerDialogueEvent.Order, CustomerArchetype.Normal, "Pedido general: {recipeName}.", true);
            Add(CustomerDialogueEvent.WaitingSoft, CustomerArchetype.Normal, "¿Cómo viene ese {recipeName}?");
            Add(CustomerDialogueEvent.WaitingSoft30, CustomerArchetype.Normal, "¿Cómo viene ese {recipeName}?");
            Add(CustomerDialogueEvent.WaitingUrgent, CustomerArchetype.Normal, "¿Y mi pedido?");
            Add(CustomerDialogueEvent.Served, CustomerArchetype.Normal, "Gracias; se ve muy bien.");
            presenter = new CustomerOrderDialoguePresenter(catalog);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(catalog);
        }

        [Test]
        public void T1_StoryHasPriorityOverArchetypeAndGeneral()
        {
            bool shown = Present("o1", CustomerDialogueEvent.Order, "Historia: {recipeName}.", out string text);

            Assert.IsTrue(shown);
            Assert.AreEqual("Historia: Completo italiano.", text);
        }

        [Test]
        public void T2_ExactRecipeNameIsSanitizedAndInserted()
        {
            bool shown = presenter.TryPresent(
                "o2", CustomerDialogueEvent.Order, CustomerArchetype.Normal,
                "Cazuela\nchilena", "rec_cazuela", null, null, 10f, 0, out string text);

            Assert.IsTrue(shown);
            StringAssert.Contains("Cazuela chilena", text);
            StringAssert.DoesNotContain("rec_cazuela", text);
        }

        [Test]
        public void T3_EventEmitsOnlyOncePerOrder()
        {
            Assert.IsTrue(Present("o3", CustomerDialogueEvent.Order, null, out _));
            Assert.IsFalse(Present("o3", CustomerDialogueEvent.Order, null, out _));
        }

        [Test]
        public void T4_ArchetypePrecedesGeneralFallback()
        {
            Assert.IsTrue(Present("o4", CustomerDialogueEvent.Order, null, out string text));
            Assert.AreEqual("Quiero un Completo italiano, por favor.", text);
        }

        [Test]
        public void T5_MultipleThresholdCrossingEmitsOnlyMostSevere()
        {
            Assert.IsTrue(presenter.TryReservePatienceEvent("o5", 1f, 0.05f, out CustomerDialogueEvent dialogueEvent));
            Assert.AreEqual(CustomerDialogueEvent.WaitingUrgent, dialogueEvent);
            Assert.IsTrue(presenter.HasEmitted("o5", CustomerDialogueEvent.WaitingSoft));
            Assert.IsTrue(presenter.HasEmitted("o5", CustomerDialogueEvent.WaitingSoft30));
            Assert.IsFalse(presenter.TryReservePatienceEvent("o5", 0.05f, 0.01f, out _));
        }

        [Test]
        public void T6_ThresholdsEmitOnceWhenCrossedSeparately()
        {
            Assert.IsTrue(presenter.TryReservePatienceEvent("o6", 1f, 0.59f, out CustomerDialogueEvent soft));
            Assert.AreEqual(CustomerDialogueEvent.WaitingSoft, soft);
            Assert.IsTrue(Present("o6", soft, null, out _));
            Assert.IsTrue(presenter.TryReservePatienceEvent("o6", 0.59f, 0.29f, out CustomerDialogueEvent soft30));
            Assert.AreEqual(CustomerDialogueEvent.WaitingSoft30, soft30);
            Assert.IsTrue(Present("o6", soft30, null, out _));
            Assert.IsTrue(presenter.TryReservePatienceEvent("o6", 0.29f, 0.09f, out CustomerDialogueEvent urgent));
            Assert.AreEqual(CustomerDialogueEvent.WaitingUrgent, urgent);
        }

        [Test]
        public void T7_RoundRobinAvoidsImmediateRepeat()
        {
            Assert.IsTrue(Present("o7a", CustomerDialogueEvent.Order, null, out string first));
            Assert.IsTrue(Present("o7b", CustomerDialogueEvent.Order, null, out string second));
            Assert.AreNotEqual(first, second);
        }

        [Test]
        public void T8_TerminalEventCancelsPendingThresholds()
        {
            Assert.IsTrue(Present("o8", CustomerDialogueEvent.Served, null, out _));
            Assert.IsFalse(presenter.TryReservePatienceEvent("o8", 1f, 0.05f, out _));
        }

        private bool Present(string orderId, CustomerDialogueEvent dialogueEvent, string storyText, out string text)
        {
            return presenter.TryPresent(
                orderId, dialogueEvent, CustomerArchetype.Normal,
                "Completo italiano", "rec_completo_italiano", "vdc_story_001", storyText,
                10f, 0, out text);
        }

        private void Add(
            CustomerDialogueEvent dialogueEvent,
            CustomerArchetype archetype,
            string text,
            bool isGeneral = false)
        {
            catalog.entries.Add(new CustomerDialogueEntry
            {
                dialogueEvent = dialogueEvent,
                archetype = archetype,
                text = text,
                isGeneral = isGeneral
            });
        }
    }
}
#endif
