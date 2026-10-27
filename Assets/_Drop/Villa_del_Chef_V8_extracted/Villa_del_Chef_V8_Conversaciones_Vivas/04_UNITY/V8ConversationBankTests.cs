#if UNITY_EDITOR
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Narrative.V8;

namespace VillaDelChef.EditorTools
{
    [TestFixture]
    public sealed class V8ConversationBankTests
    {
        [Test]
        public void NullEventCannotSpawnSpeech()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { Topic = "seat", PartySize = 2,
                EventSessionId = "t1", OwningSystemValidatedEvent = false,
                AllSpeakersShareParty = true };
            Assert.IsFalse(bank.TryCompose("seat", new[] {"bastian", "camilo"}, ctx, out _));
        }

        [Test]
        public void ControlledCharacterNeverAutoSpeaks()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { Topic = "menu", PartySize = 2,
                PlayerCharacterId = "seba", EventSessionId = "t1",
                OwningSystemValidatedEvent = true, AllSpeakersShareParty = true };
            Assert.IsFalse(bank.TryCompose("menu", new[] {"seba", "camilo"}, ctx, out _));
        }

        [Test]
        public void PartyMembersMustBeVerified()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { Topic = "wait", PartySize = 2,
                EventSessionId = "t1", OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false };
            Assert.IsFalse(bank.TryCompose("wait", new[] {"bastian", "camilo"}, ctx, out _));
        }

        [Test]
        public void RepeatedEventSessionIsSuppressedAfterEmit()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { OwningSystemValidatedEvent = true,
                EventSessionId = "order_345" };
            var actors = new List<string>{"bastian", "camilo"};
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "menu", actors));
            Assert.IsFalse(bank.TryMarkEmitted(ctx, "menu", actors));
        }


        [Test]
        public void WrongEventCannotUsePartyLine_EvenIfOwnerFlagIsTrue()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { Topic = "menu", EventKey = "party_served", Location = "restaurant",
                PartySize = 2, EventSessionId = "party_55", OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = true };
            Assert.IsFalse(bank.TryCompose("menu", new[] { "camilo", "nico" }, ctx, out _));
        }

        [Test]
        public void AmbientDialogueDoesNotAppearAtRestaurant()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { Topic = "plaza", EventKey = "npc_plaza_encounter", Location = "restaurant",
                PartySize = 2, EventSessionId = "plaza_55", OwningSystemValidatedEvent = true,
                SpeakersAreNearAndVisible = true };
            Assert.IsFalse(bank.TryCompose("plaza", new[] { "camilo", "nico" }, ctx, out _));
        }

        [Test]
        public void BastianSirIsDirectedOnlyAtSeba()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { EventKey = "arrival", Location = "restaurant",
                PlayerCharacterId = "zack", PartySize = 1, EventSessionId = "solo_bastian_55",
                OwningSystemValidatedEvent = true };
            Assert.IsFalse(bank.TryResolveSolo("bastian", "solo_arrival", ctx, out _));
        }


        [Test]
        public void RealProfileAssetsMustExist_IfImported()
        {
            TextAsset a = Resources.Load<TextAsset>("NarrativeV8/Profiles/bastian");
            if (a == null) Assert.Ignore("Copiar perfiles JSON a Resources para activar prueba de datos.");
            var profile = JsonUtility.FromJson<V8CharacterProfile>(a.text);
            Assert.AreEqual("bastian", profile.character_id);
            Assert.AreEqual(30, profile.dialogues.Length);
        }
    }
}
#endif
