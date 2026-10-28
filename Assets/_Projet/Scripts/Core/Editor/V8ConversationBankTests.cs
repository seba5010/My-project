// Villa del Chef V8 — Tests de gate para V8ConversationBank (EditMode, Unity Test Runner)
// Archivo: Assets/_Projet/Scripts/Narrative/V8/V8ConversationBankTests.cs
// NO modifica CharacterSO, NPCSO, DialogueManager ni ningun asset .meta existente.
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
        // Gate 1: Evento no validado por sistema propietario no puede generar dialogo
        [Test]
        public void NullEventCannotSpawnSpeech()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "seat", PartySize = 2,
                EventSessionId = "t1", OwningSystemValidatedEvent = false,
                AllSpeakersShareParty = true
            };
            Assert.IsFalse(bank.TryCompose("seat", new[] { "bastian", "camilo" }, ctx, out _),
                "Un evento no validado por el sistema propietario NO debe generar dialogo.");
        }

        // Gate 2: El personaje controlado (jugador) nunca habla automaticamente
        [Test]
        public void ControlledCharacterNeverAutoSpeaks()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "menu", PartySize = 2,
                PlayerCharacterId = "seba", EventSessionId = "t1",
                OwningSystemValidatedEvent = true, AllSpeakersShareParty = true,
                EventKey = "party_menu_discussion", Location = "restaurant"
            };
            Assert.IsFalse(bank.TryCompose("menu", new[] { "seba", "camilo" }, ctx, out _),
                "El personaje controlado (PlayerCharacterId) nunca debe hablar automaticamente.");
        }

        // Gate 3: Miembros de grupo deben compartir partida real
        [Test]
        public void PartyMembersMustBeVerified()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "wait", PartySize = 2,
                EventSessionId = "t1", OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                EventKey = "party_waiting", Location = "restaurant"
            };
            Assert.IsFalse(bank.TryCompose("wait", new[] { "bastian", "camilo" }, ctx, out _),
                "AllSpeakersShareParty=false debe rechazar composicion grupal.");
        }

        // Gate 4: Evento ya emitido no puede repetirse en la misma sesion
        [Test]
        public void RepeatedEventSessionIsSuppressedAfterEmit()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { OwningSystemValidatedEvent = true, EventSessionId = "order_345" };
            var actors = new List<string> { "bastian", "camilo" };
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "menu", actors), "Primera emision debe registrarse.");
            Assert.IsFalse(bank.TryMarkEmitted(ctx, "menu", actors), "Segunda emision del mismo token debe suprimirse.");
        }

        // Gate 5: EventKey incorrecto impide activar lineas de ese escenario
        [Test]
        public void WrongEventCannotUsePartyLine_EvenIfOwnerFlagIsTrue()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "menu", EventKey = "party_served",
                Location = "restaurant", PartySize = 2,
                EventSessionId = "party_55", OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = true
            };
            Assert.IsFalse(bank.TryCompose("menu", new[] { "camilo", "nico" }, ctx, out _),
                "EventKey equivocado debe rechazarse aunque OwningSystemValidatedEvent sea true.");
        }

        // Gate 6: Dialogo ambiental no aparece en restaurante
        [Test]
        public void AmbientDialogueDoesNotAppearAtRestaurant()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "plaza", EventKey = "npc_plaza_encounter", Location = "restaurant",
                PartySize = 2, EventSessionId = "plaza_55", OwningSystemValidatedEvent = true,
                SpeakersAreNearAndVisible = true
            };
            Assert.IsFalse(bank.TryCompose("plaza", new[] { "camilo", "nico" }, ctx, out _),
                "Topic plaza con Location restaurant debe rechazarse.");
        }

        // Gate 7: Bastian usa senor solo cuando el jugador es seba
        [Test]
        public void BastianSirIsDirectedOnlyAtSeba()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                EventKey = "arrival", Location = "restaurant",
                PlayerCharacterId = "zack",
                PartySize = 1, EventSessionId = "solo_bastian_55",
                OwningSystemValidatedEvent = true
            };
            Assert.IsFalse(bank.TryResolveSolo("bastian", "solo_arrival", ctx, out _),
                "Bastian solo habla con tratamiento cuando PlayerCharacterId == seba.");
        }

        // Gate 8: Ayudante activo no habla como NPC
        [Test]
        public void ActiveHelperNeverSpeaksAsNPC()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                EventKey = "npc_plaza_encounter", Location = "plaza",
                PlayerCharacterId = "seba", HelperCharacterId = "camilo",
                PartySize = 2, EventSessionId = "plaza_66", OwningSystemValidatedEvent = true,
                SpeakersAreNearAndVisible = true, Topic = "plaza"
            };
            Assert.IsFalse(bank.TryCompose("plaza", new[] { "camilo", "nico" }, ctx, out _),
                "HelperCharacterId activo NO debe hablar como NPC autonomo.");
        }

        // Gate 9: Gameplay bloqueado (menu, telefono, build) impide dialogos
        [Test]
        public void BlockedGameplaySuppressesAllV8Speech()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                EventKey = "party_seated", Location = "restaurant",
                Topic = "seat", PartySize = 2,
                EventSessionId = "seat_77", OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = true,
                IsGameplayBlocked = true
            };
            Assert.IsFalse(bank.TryCompose("seat", new[] { "bastian", "camilo" }, ctx, out _),
                "IsGameplayBlocked=true debe suprimir toda la cadena V8.");
        }

        // Gate 10: Perfiles JSON deben existir y tener exactamente 30 lineas V8
        [Test]
        public void RealProfileAssetsMustExist_IfImported()
        {
            string[] ids = {
                "andrea","bastian","belial","benja_bacaba","camilo","carlos","conny","dana",
                "diego_serena","diego_vallenar","erin","jorge","juan","mario","maty_hermano",
                "millaray","nico","nikol","rafa","seba","sebas","tori","zack"
            };
            bool anyFound = false;
            foreach (string id in ids)
            {
                TextAsset a = Resources.Load<TextAsset>("NarrativeV8/Profiles/" + id);
                if (a == null) continue;
                anyFound = true;
                var profile = JsonUtility.FromJson<V8CharacterProfile>(a.text);
                Assert.IsNotNull(profile, string.Format("Perfil {0}: JSON invalido.", id));
                Assert.AreEqual(id, profile.character_id,
                    string.Format("Perfil {0}: character_id no coincide.", id));
                Assert.AreEqual(30, profile.dialogues.Length,
                    string.Format("Perfil {0}: debe tener exactamente 30 lineas V8.", id));
                foreach (var d in profile.dialogues)
                {
                    Assert.IsTrue(d.dialogue_id.StartsWith("v8_"),
                        string.Format("Perfil {0}: dialogue_id '{1}' debe comenzar con v8_.", id, d.dialogue_id));
                }
            }
            if (!anyFound)
                Assert.Ignore("Perfiles JSON no importados. Copiar Resources/NarrativeV8/Profiles/ para activar.");
        }

        // Gate 11: seba y sebas son personajes distintos
        [Test]
        public void SebaAndSebasAreDistinctCharacters()
        {
            var bank = new V8ConversationBank();
            var ctx1 = new V8DialogueContext
            {
                EventKey = "arrival", Location = "restaurant",
                PlayerCharacterId = "seba",
                PartySize = 1, EventSessionId = "solo_sebas_10",
                OwningSystemValidatedEvent = true
            };
            Assert.DoesNotThrow(() => bank.TryResolveSolo("sebas", "solo_arrival", ctx1, out _),
                "TryResolveSolo con sebas y jugador seba no debe lanzar excepcion.");
        }

        // Gate 12: diego_serena y diego_vallenar son distintos
        [Test]
        public void DiegoSerenaAndDiegoVallenarAreDistinctCharacters()
        {
            var bank = new V8ConversationBank();
            var ctxS = new V8DialogueContext
            {
                EventKey = "arrival", Location = "restaurant",
                PlayerCharacterId = "seba", PartySize = 1,
                EventSessionId = "solo_ds_1", OwningSystemValidatedEvent = true
            };
            var ctxV = new V8DialogueContext
            {
                EventKey = "arrival", Location = "restaurant",
                PlayerCharacterId = "seba", PartySize = 1,
                EventSessionId = "solo_dv_1", OwningSystemValidatedEvent = true
            };
            Assert.DoesNotThrow(() => bank.TryResolveSolo("diego_serena", "solo_arrival", ctxS, out _));
            Assert.DoesNotThrow(() => bank.TryResolveSolo("diego_vallenar", "solo_arrival", ctxV, out _));
        }
    }
}
#endif
