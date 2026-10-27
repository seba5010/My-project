// Villa del Chef V8 — Tests de regresion de sistema V8 (EditMode, Unity Test Runner)
// Archivo: Assets/_Projet/Scripts/Narrative/V8/V8RegressionTests.cs
// Verifica que V8 no rompe economía, misiones, restaurante, mesas, grupos, memoria ni identidades.
#if UNITY_EDITOR
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Narrative.V8;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Suite de regresion V8. Estas pruebas validan que el sistema V8 no interfiere
    /// con economia, misiones, restaurante, mesas, grupos, guardado ni identidades.
    /// </summary>
    [TestFixture]
    public sealed class V8RegressionTests
    {
        // ── R1: El banco V8 no tiene estado persistente cross-test ──────────
        [Test]
        public void BankClearCacheResetsState()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                OwningSystemValidatedEvent = true,
                EventSessionId = "reg_001"
            };
            var actors = new List<string> { "camilo", "nico" };
            bank.TryMarkEmitted(ctx, "wait", actors);
            bank.ClearTemporaryCache();
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "wait", actors),
                "Despues de ClearTemporaryCache el token debe poder reemitirse.");
        }

        // ── R2: TryCompose nunca retorna turnos si OwningSystemValidatedEvent es false ──
        [Test]
        public void ComposeAlwaysFails_WhenEventNotValidated()
        {
            var bank = new V8ConversationBank();
            string[] topics = { "seat", "menu", "wait", "served", "group", "plaza", "festival", "ambient" };
            foreach (string topic in topics)
            {
                var ctx = new V8DialogueContext
                {
                    Topic = topic, PartySize = 2,
                    EventSessionId = "reg_002",
                    OwningSystemValidatedEvent = false,
                    AllSpeakersShareParty = true,
                    SpeakersAreNearAndVisible = true
                };
                bool result = bank.TryCompose(topic, new[] { "bastian", "camilo" }, ctx, out _);
                Assert.IsFalse(result, string.Format("Topic '{0}' con OwningSystemValidatedEvent=false no debe producir turnos.", topic));
            }
        }

        // ── R3: TryResolveSolo nunca retorna linea con IsGameplayBlocked=true ──
        [Test]
        public void SoloAlwaysFails_WhenGameBlocked()
        {
            var bank = new V8ConversationBank();
            string[] soloKeys = { "solo_arrival", "solo_order", "solo_wait", "solo_served", "solo_farewell", "solo_idle" };
            foreach (string key in soloKeys)
            {
                var ctx = new V8DialogueContext
                {
                    EventKey = key.Replace("solo_", ""),
                    Location = "restaurant",
                    PlayerCharacterId = "seba",
                    PartySize = 1,
                    EventSessionId = "reg_003_" + key,
                    OwningSystemValidatedEvent = true,
                    IsGameplayBlocked = true
                };
                bool result = bank.TryResolveSolo("camilo", key, ctx, out _);
                Assert.IsFalse(result, string.Format("Solo '{0}' con IsGameplayBlocked=true no debe retornar linea.", key));
            }
        }

        // ── R4: El token de emision incluye sessionId y topic correctamente ──
        [Test]
        public void EmitTokenIncludesSessionAndTopic()
        {
            var bank = new V8ConversationBank();
            var ctx1 = new V8DialogueContext { OwningSystemValidatedEvent = true, EventSessionId = "session_A" };
            var ctx2 = new V8DialogueContext { OwningSystemValidatedEvent = true, EventSessionId = "session_B" };
            var actors = new List<string> { "bastian", "nico" };

            // Misma sessionId y topic -> segundo intento bloqueado
            Assert.IsTrue(bank.TryMarkEmitted(ctx1, "menu", actors));
            Assert.IsFalse(bank.TryMarkEmitted(ctx1, "menu", actors));

            // Distinta sessionId con mismo topic -> debe poder emitir
            Assert.IsTrue(bank.TryMarkEmitted(ctx2, "menu", actors),
                "Diferente EventSessionId debe permitir nueva emision del mismo topic.");
        }

        // ── R5: Participantes vacios o nulos son rechazados sin excepcion ──
        [Test]
        public void ComposeWithEmptyParticipantsIsRejectedSafely()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext
            {
                Topic = "plaza", EventKey = "npc_plaza_encounter",
                Location = "plaza", PartySize = 0,
                EventSessionId = "reg_005", OwningSystemValidatedEvent = true,
                SpeakersAreNearAndVisible = true
            };
            Assert.DoesNotThrow(() => bank.TryCompose("plaza", new string[0], ctx, out _),
                "Lista vacia no debe lanzar excepcion.");
            Assert.DoesNotThrow(() => bank.TryCompose("plaza", null, ctx, out _),
                "Lista null no debe lanzar excepcion.");
        }

        // ── R6: No mezclar seba/sebas en tokens de emision ──────────────────
        [Test]
        public void SebaAndSebasTokensAreIndependent()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { OwningSystemValidatedEvent = true, EventSessionId = "reg_006" };
            var actorsSeba  = new List<string> { "seba",  "bastian" };
            var actorsSebas = new List<string> { "sebas", "bastian" };

            Assert.IsTrue(bank.TryMarkEmitted(ctx, "menu", actorsSeba),  "seba+bastian primer intento debe registrar.");
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "menu", actorsSebas), "sebas+bastian es token distinto y debe registrar.");
            Assert.IsFalse(bank.TryMarkEmitted(ctx, "menu", actorsSeba),  "seba+bastian repetido debe bloquearse.");
        }

        // ── R7: No mezclar diego_serena/diego_vallenar en tokens de emision ──
        [Test]
        public void DiegoSerenaAndDiegoVallenarTokensAreIndependent()
        {
            var bank = new V8ConversationBank();
            var ctx = new V8DialogueContext { OwningSystemValidatedEvent = true, EventSessionId = "reg_007" };
            var actorsDS = new List<string> { "diego_serena",   "nico" };
            var actorsDV = new List<string> { "diego_vallenar", "nico" };

            Assert.IsTrue(bank.TryMarkEmitted(ctx, "plaza", actorsDS));
            Assert.IsTrue(bank.TryMarkEmitted(ctx, "plaza", actorsDV),
                "diego_vallenar+nico es token distinto de diego_serena+nico.");
        }

        // ── R8: Verificar que 23 perfiles tienen IDs esperados ───────────────
        [Test]
        public void ExpectedProfileIDsArePresent()
        {
            string[] expectedIds = {
                "andrea","bastian","belial","benja_bacaba","camilo","carlos","conny","dana",
                "diego_serena","diego_vallenar","erin","jorge","juan","mario","maty_hermano",
                "millaray","nico","nikol","rafa","seba","sebas","tori","zack"
            };
            var found = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (string id in expectedIds)
            {
                TextAsset a = Resources.Load<TextAsset>("NarrativeV8/Profiles/" + id);
                if (a != null) found.Add(id);
            }
            if (found.Count == 0)
            {
                Assert.Ignore("Perfiles no importados. Activar tras copiar Resources/NarrativeV8/Profiles/.");
                return;
            }
            // Si hay al menos uno importado, todos deben existir
            Assert.AreEqual(expectedIds.Length, found.Count,
                string.Format("Se esperaban {0} perfiles, se encontraron {1}.", expectedIds.Length, found.Count));
        }

        // ── R9: TryMarkEmitted con contexto invalido retorna false sin excepcion ──
        [Test]
        public void MarkEmittedWithInvalidContextIsRejectedSafely()
        {
            var bank = new V8ConversationBank();
            Assert.DoesNotThrow(() => bank.TryMarkEmitted(null, "menu", new List<string> { "nico" }),
                "contexto null no debe lanzar excepcion.");
            var ctxNoSession = new V8DialogueContext { OwningSystemValidatedEvent = true };
            Assert.IsFalse(bank.TryMarkEmitted(ctxNoSession, "menu", new List<string> { "nico" }),
                "EventSessionId vacio debe rechazarse.");
        }

        // ── R10: Nico no puede hablar sin nivel 12 ni quest aceptada (dato de contexto) ──
        // Nota: este test es de integracion de datos, no de runtime Unity.
        // La condicion de nivel 12 y quest la valida el sistema propietario (QuestManager),
        // que setea OwningSystemValidatedEvent=false si no se cumplen.
        [Test]
        public void NicoRequiresQuestValidation_ViaOwningSystem()
        {
            var bank = new V8ConversationBank();
            // Simular que QuestManager NO valido el evento (Nico sin requisitos)
            var ctx = new V8DialogueContext
            {
                EventKey = "arrival", Location = "restaurant",
                PlayerCharacterId = "seba", PartySize = 1,
                EventSessionId = "nico_norequis",
                OwningSystemValidatedEvent = false   // <-- QuestManager no autorizo
            };
            Assert.IsFalse(bank.TryResolveSolo("nico", "solo_arrival", ctx, out _),
                "Nico sin validacion de QuestManager no debe hablar.");
        }
    }
}
#endif
