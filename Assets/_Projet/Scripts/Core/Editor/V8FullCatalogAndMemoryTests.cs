#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTools
{
    public sealed class V8FullCatalogAndMemoryTests
    {
        private static V8DialogueContext Context(string player = "seba")
        {
            return new V8DialogueContext {
                PlayerCharacterId = player, HelperCharacterId = "",
                PartySize = 1, Location = "restaurant",
                EventKey = "arrival", Topic = "solo_arrival",
                RelationshipLevel = 0, EventSessionId = "qa_arrival_1",
                OwningSystemValidatedEvent = true
            };
        }

        [Test]
        public void OriginalProfilesContain300LegacyLinesPerCharacter()
        {
            string[] names = { "andrea","bastian","belial","benja_bacaba","camilo","carlos",
                "conny","dana","diego_serena","diego_vallenar","erin","jorge","juan",
                "mario","maty_hermano","millaray","nico","nikol","rafa","seba",
                "sebas","tori","zack" };
            var bank = new V8LegacyDialogueBank();
            foreach (var id in names)
                Assert.AreEqual(300, bank.CountLegacyLines(id), "FullProfiles/" + id);
        }

        [Test]
        public void LegacyEventNeedsValidatedOwner()
        {
            var bank = new V8LegacyDialogueBank();
            var ctx = Context();
            ctx.OwningSystemValidatedEvent = false;
            Assert.IsFalse(bank.TryResolveSolo("camilo", "solo_arrival", ctx, out _));
        }

        [Test]
        public void LegacyCannotStealWrongEvent()
        {
            var bank = new V8LegacyDialogueBank();
            var ctx = Context();
            ctx.EventKey = "order";
            Assert.IsFalse(bank.TryResolveSolo("camilo", "solo_arrival", ctx, out _));
        }

        [Test]
        public void BastianDoesNotCallOtherPlayerSir()
        {
            var bank = new V8LegacyDialogueBank();
            var ctx = Context("zack");
            if (bank.TryResolveSolo("bastian", "solo_arrival", ctx, out var turn))
                StringAssert.DoesNotContain("señor", turn.Text.ToLowerInvariant());
        }

        [Test]
        public void OldSaveInitializesMemoryWithoutMigration()
        {
            var save = new SaveData();
            save.v8SocialMemory = null;
            Assert.AreEqual(0, V8SocialMemory.GetFamiliarity(save, "camilo"));
            Assert.IsTrue(V8SocialMemory.Record(save, "camilo", "served", 1, "seba", "nico"));
            Assert.AreEqual(1, V8SocialMemory.GetFamiliarity(save, "camilo"));
            Assert.IsFalse(V8SocialMemory.Record(save, "camilo", "served", 1, "seba", "nico"));
            Assert.AreEqual(1, V8SocialMemory.GetFamiliarity(save, "camilo"));
            Assert.IsTrue(V8SocialMemory.Record(save, "camilo", "served", 2, "seba", "nico"));
            Assert.AreEqual(2, V8SocialMemory.GetFamiliarity(save, "camilo"));
        }

        [Test]
        public void NoMemoryForPlayerOrHelper()
        {
            var save = new SaveData();
            Assert.IsFalse(V8SocialMemory.Record(save, "seba", "plaza", 1, "seba", "nico"));
            Assert.IsFalse(V8SocialMemory.Record(save, "nico", "plaza", 1, "seba", "nico"));
            Assert.AreEqual(0, save.v8SocialMemory.Count);
        }
    }
}
#endif
