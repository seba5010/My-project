using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Narrative.V8;

namespace VillaDelChef.EditorTests
{
    /// <summary>Chats con respuestas del jugador y texto letra a letra (reporte del dueño 2026-12-24: "chats muy secos").</summary>
    public class ChatsInteractivosEditModeTests
    {
        [TestCase("solo_wait")]
        [TestCase("solo_served")]
        [TestCase("solo_arrival")]
        [TestCase("solo_idle")]
        public void EveryCustomerChat_HasThreeRepliesWithReactions(string key)
        {
            Assert.IsTrue(V8ChatReplies.HasReplies(key));
            var options = V8ChatReplies.GetOptions(key);
            Assert.AreEqual(3, options.Count);
            foreach (var o in options)
            {
                Assert.IsNotEmpty(o.Label);
                Assert.LessOrEqual(o.Label.Length, 34, "El botón debe caber en un tercio del panel: " + o.Label);
                Assert.IsNotEmpty(o.PlayerLine);
                Assert.GreaterOrEqual(o.Reactions.Length, 2, "Cada respuesta necesita reacciones variadas.");
                Assert.That(o.AffinityDelta, Is.InRange(-5, 5));
            }
        }

        [Test]
        public void Replies_NeverMentionForbiddenPlaces()
        {
            foreach (string key in V8ChatReplies.Keys)
                foreach (var o in V8ChatReplies.GetOptions(key))
                {
                    string all = o.Label + o.PlayerLine + string.Join("|", o.Reactions);
                    StringAssert.DoesNotContain("{", V8ChatReplies.FillDish(all, "Completo"));
                    StringAssert.DoesNotContain("Spotify", all);
                }
        }

        [Test]
        public void FillDish_UsesDishName_OrNaturalFallback()
        {
            Assert.AreEqual("Tranqui, tu Completo ya casi sale de la cocina.",
                V8ChatReplies.FillDish("Tranqui, tu {plato} ya casi sale de la cocina.", "Completo"));
            Assert.AreEqual("Tranqui, tu pedido ya casi sale de la cocina.",
                V8ChatReplies.FillDish("Tranqui, tu {plato} ya casi sale de la cocina.", null));
            Assert.AreEqual("¿Y? ¿Cómo te quedó tu pedido?",
                V8ChatReplies.FillDish("¿Y? ¿Cómo te quedó el {plato}?", ""));
        }

        [Test]
        public void PickReaction_IsStableForSameSession()
        {
            var o = V8ChatReplies.GetOptions("solo_served")[0];
            string a = V8ChatReplies.PickReaction(o, "camilo", "s1", "Cazuela");
            string b = V8ChatReplies.PickReaction(o, "camilo", "s1", "Cazuela");
            Assert.AreEqual(a, b);
            Assert.Contains(a, o.Reactions);
        }

        [Test]
        public void ReplyKey_OnlyForExplicitModalChats()
        {
            Assert.AreEqual("solo_wait", V8ConversationCoordinator.ResolveReplyKey("solo_wait", true, false));
            Assert.IsNull(V8ConversationCoordinator.ResolveReplyKey("solo_wait", false, false), "Chats de fondo no piden respuesta.");
            Assert.IsNull(V8ConversationCoordinator.ResolveReplyKey("solo_wait", true, true), "Burbujas del mundo no piden respuesta.");
            Assert.IsNull(V8ConversationCoordinator.ResolveReplyKey("evento_raro", true, false));
        }

        [Test]
        public void Bubble_ChoicesShowAndSelect()
        {
            var go = new GameObject("BubbleTest");
            try
            {
                var ui = go.AddComponent<V8ConversationBubbleUI>();
                ui.BuildIfNeeded();
                Assert.IsFalse(ui.IsShowingChoices);
                ui.ShowChoices(new[] { "A", "B", "C" });
                Assert.IsTrue(ui.IsShowingChoices);
                Assert.AreEqual(3, ui.ChoiceButtons.Count);
                Assert.AreEqual(-1, ui.SelectedChoice);
                ui.ChoiceButtons[1].onClick.Invoke();
                Assert.AreEqual(1, ui.SelectedChoice);
                Assert.IsFalse(ui.IsShowingChoices);
                ui.ShowChoices(new[] { "X", "Y" });
                Assert.AreEqual(-1, ui.SelectedChoice, "Cada ronda arranca sin selección.");
                Assert.IsFalse(ui.ChoiceButtons[2].gameObject.activeSelf);
                ui.Hide();
                Assert.IsFalse(ui.IsShowingChoices);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Bubble_TypewriterRevealsProgressively_AndCompletes()
        {
            var go = new GameObject("BubbleTypeTest");
            try
            {
                var ui = go.AddComponent<V8ConversationBubbleUI>();
                ui.BuildIfNeeded();
                MethodInfo start = typeof(V8ConversationBubbleUI).GetMethod("StartTypewriter",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(start);
                const string line = "¡Está la raja! Le diste justo en el punto.";
                start.Invoke(ui, new object[] { line });
                Assert.IsTrue(ui.IsTyping);
                Assert.AreEqual(1, ui.BodyText.text.Length);
                ui.TickTypewriter(10f / V8ConversationBubbleUI.TypewriterCharsPerSecond);
                Assert.That(ui.BodyText.text.Length, Is.InRange(10, 12));
                Assert.IsTrue(line.StartsWith(ui.BodyText.text));
                ui.CompleteTyping();
                Assert.IsFalse(ui.IsTyping);
                Assert.AreEqual(line, ui.BodyText.text);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
