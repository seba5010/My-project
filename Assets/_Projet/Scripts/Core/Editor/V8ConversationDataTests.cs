// Villa del Chef V8 — pruebas de datos y gates del banco.
// EditMode. No instancia escenas ni modifica assets.
#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Narrative.V8;

namespace VillaDelChef.EditorTools
{
    [TestFixture]
    public sealed class V8ConversationDataTests
    {
        private static readonly string[] ProfileIds =
        {
            "andrea", "bastian", "belial", "benja_bacaba", "camilo", "carlos", "conny",
            "dana", "diego_serena", "diego_vallenar", "erin", "jorge", "juan", "mario",
            "maty_hermano", "millaray", "nico", "nikol", "rafa", "seba", "sebas", "tori",
            "zack"
        };

        [Test]
        public void PortraitsForCharactersAndMerchantsAreAvailableInRuntimeResources()
        {
            string[] ids = {
                "alex", "amaro", "amelia", "andrea", "andres_arica", "bastian",
                "belial", "benja_bacaba", "bruno", "camilo", "carlos", "conny",
                "dafne", "dana", "diego_serena", "diego_vallenar", "duvan", "elena",
                "erin", "jorge", "juan", "lucas", "marina", "mario",
                "maty_hermano", "mauricio", "millaray", "nico", "nikol", "rafa",
                "seba", "sebas", "sofia", "tomas", "tori", "zack"
            };
            foreach (string id in ids)
            {
                Sprite portrait = Resources.Load<Sprite>("NarrativeV8/Portraits/" + id);
                Assert.IsNotNull(portrait, "No importó el retrato Android del personaje: " + id);
                Assert.AreSame(portrait, V8IdentityResolver.GetPortrait(id),
                    "El diálogo V8 debe utilizar el retrato empaquetado, no un sprite genérico: " + id);
            }
            Assert.AreSame(V8IdentityResolver.GetPortrait("diego_serena"),
                V8IdentityResolver.GetPortrait("diego_rojas"));
            Assert.AreSame(V8IdentityResolver.GetPortrait("benja_bacaba"),
                V8IdentityResolver.GetPortrait("benja_inacap_t"));
            Assert.AreNotSame(V8IdentityResolver.GetPortrait("seba"),
                V8IdentityResolver.GetPortrait("sebas"));
        }

        [Test]
        public void AllTwentyThreeReducedProfilesAreImported()
        {
            int totalLines = 0;
            foreach (string id in ProfileIds)
            {
                TextAsset asset = Resources.Load<TextAsset>("NarrativeV8/Profiles/" + id);
                Assert.IsNotNull(asset, "Falta el perfil V8: " + id);
                V8CharacterProfile profile = JsonUtility.FromJson<V8CharacterProfile>(asset.text);
                Assert.IsNotNull(profile, "JSON inválido: " + id);
                Assert.AreEqual(id, profile.character_id, "character_id no coincide: " + id);
                Assert.IsNotNull(profile.dialogues, "Sin diálogos: " + id);
                Assert.AreEqual(30, profile.dialogues.Length,
                    "Cada perfil reducido debe tener 30 líneas V8: " + id);
                totalLines += profile.dialogues.Length;

                int solo = 0;
                var ids = new HashSet<string>();
                foreach (V8DialogueLine line in profile.dialogues)
                {
                    Assert.IsNotNull(line);
                    Assert.IsTrue(line.dialogue_id.StartsWith("v8_"), "ID no V8: " + line.dialogue_id);
                    Assert.IsTrue(ids.Add(line.dialogue_id), "ID duplicado: " + line.dialogue_id);
                    Assert.AreEqual(id, line.character_id, "Hablante cruzado en " + line.dialogue_id);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(line.text), "Texto vacío: " + line.dialogue_id);
                    Assert.IsTrue(line.editorial_review_required,
                        "Toda línea V8 nueva exige revisión editorial: " + line.dialogue_id);
                    Assert.AreEqual("flavor_only", line.narrative_effect,
                        "V8 no debe alterar economía/misiones: " + line.dialogue_id);
                    if (line.scenario_key.StartsWith("solo_")) solo++;
                    else if (line.scenario_key == "seat" || line.scenario_key == "menu" ||
                             line.scenario_key == "wait" || line.scenario_key == "served" ||
                             line.scenario_key == "group")
                        Assert.IsTrue(line.requires_same_party,
                            "Las líneas de mesa deben exigir grupo real: " + line.dialogue_id);
                    else
                        Assert.IsFalse(line.requires_same_party,
                            "Las líneas de plaza no deben exigir grupo: " + line.dialogue_id);
                }
                Assert.AreEqual(6, solo, "Se esperan 6 líneas solo por perfil: " + id);
            }
            Assert.AreEqual(690, totalLines, "Los 23 perfiles deben sumar 690 líneas V8.");
        }

        [Test]
        public void SoloArrivalResolvesOnlyWithRealEventAndIdentity()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "solo_arrival",
                EventKey = "arrival",
                Location = "restaurant",
                PartySize = 1,
                EventSessionId = "data_solo_1",
                OwningSystemValidatedEvent = true,
                PlayerCharacterId = "seba",
                HelperCharacterId = ""
            };
            Assert.IsTrue(bank.TryResolveSolo("camilo", "solo_arrival", ctx, out V8SpokenTurn turn));
            Assert.AreEqual("camilo", turn.SpeakerId);
            Assert.IsFalse(string.IsNullOrWhiteSpace(turn.Text));

            ctx.EventKey = "order";
            Assert.IsFalse(bank.TryResolveSolo("camilo", "solo_arrival", ctx, out _),
                "Un EventKey distinto no puede activar solo_arrival.");
            ctx.EventKey = "arrival";
            ctx.PlayerCharacterId = "camilo";
            Assert.IsFalse(bank.TryResolveSolo("camilo", "solo_arrival", ctx, out _),
                "El protagonista/ayudante no habla como NPC.");
        }

        [Test]
        public void SoloWaitUsesPatienceEventKeyNotSixtySecondTimer()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "solo_wait",
                EventKey = "waiting_60",
                Location = "restaurant",
                PartySize = 1,
                EventSessionId = "data_wait_1",
                OwningSystemValidatedEvent = true,
                PlayerCharacterId = "seba"
            };
            Assert.IsTrue(bank.TryResolveSolo("camilo", "solo_wait", ctx, out _));
            ctx.EventKey = "idle";
            Assert.IsFalse(bank.TryResolveSolo("camilo", "solo_wait", ctx, out _),
                "solo_wait sólo se activa con el evento real de paciencia.");
        }

        [Test]
        public void TwoPersonPartyReusesFirstSpeakerForClosing()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "seat",
                EventKey = "party_seated",
                Location = "restaurant",
                PartySize = 2,
                EventSessionId = "data_party_2",
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = true
            };
            Assert.IsTrue(bank.TryCompose("seat", new[] { "camilo", "nico" }, ctx,
                out V8SpokenTurn[] turns));
            Assert.AreEqual(3, turns.Length);
            Assert.AreEqual("camilo", turns[0].SpeakerId);
            Assert.AreEqual("nico", turns[1].SpeakerId);
            Assert.AreEqual("camilo", turns[2].SpeakerId);
        }

        [Test]
        public void FourPersonPartyUsesAtMostThreeVoices()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "group",
                EventKey = "party_arrival",
                Location = "restaurant",
                PartySize = 4,
                EventSessionId = "data_party_4",
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = true
            };
            Assert.IsTrue(bank.TryCompose("group", new[] { "camilo", "nico", "bastian" }, ctx,
                out V8SpokenTurn[] turns));
            Assert.AreEqual(3, turns.Length);
            Assert.AreEqual("camilo", turns[0].SpeakerId);
            Assert.AreEqual("nico", turns[1].SpeakerId);
            Assert.AreEqual("bastian", turns[2].SpeakerId);
        }

        [Test]
        public void AmbientRequiresNearAndVisibleFlag()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "plaza",
                EventKey = "npc_plaza_encounter",
                Location = "plaza",
                PartySize = 2,
                EventSessionId = "data_plaza_1",
                OwningSystemValidatedEvent = true,
                SpeakersAreNearAndVisible = false
            };
            Assert.IsFalse(bank.TryCompose("plaza", new[] { "camilo", "nico" }, ctx, out _));
            ctx.SpeakersAreNearAndVisible = true;
            Assert.IsTrue(bank.TryCompose("plaza", new[] { "camilo", "nico" }, ctx, out _));
        }

        [Test]
        public void AliasesPreserveSeparateIdentities()
        {
            Assert.AreEqual("diego_serena", V8IdentityResolver.NormalizeId("Diego Rojas"));
            Assert.AreEqual("benja_bacaba", V8IdentityResolver.NormalizeId("Benja Inacap T"));
            Assert.AreEqual("seba", V8IdentityResolver.NormalizeId("seba"));
            Assert.AreEqual("sebas", V8IdentityResolver.NormalizeId("sebas"));
            Assert.AreNotEqual(V8IdentityResolver.NormalizeId("seba"),
                V8IdentityResolver.NormalizeId("sebas"));
            Assert.AreNotEqual(V8IdentityResolver.NormalizeId("diego_serena"),
                V8IdentityResolver.NormalizeId("diego_vallenar"));
        }

        [Test]
        public void EventTokensAreScopedBySessionTopicAndActors()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                OwningSystemValidatedEvent = true,
                EventSessionId = "token_session_a"
            };
            var actors = new List<string> { "seba", "bastian" };
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "menu", actors));
            Assert.IsFalse(bank.TryMarkEmitted(ctx, "menu", actors));
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "menu", new List<string> { "sebas", "bastian" }),
                "seba y sebas deben tener tokens independientes.");
            ctx.EventSessionId = "token_session_b";
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "menu", actors),
                "Otra sesión debe poder emitir el mismo tema.");
        }
    }
}
#endif
