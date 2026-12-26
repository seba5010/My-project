using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Narrative.V8;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.Core.Editor
{
    [Category("VDC_V8_FRASES_NUEVAS")]
    public sealed class V8FrasesNuevasEditModeTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null) UnityEngine.Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();
        }

        private static List<string> LoadAllProfileIds()
        {
            string dir = Path.Combine(Application.dataPath, "_Projet/Resources/NarrativeV8/FullProfiles");
            string[] files = Directory.GetFiles(dir, "*.json");
            var ids = new List<string>(files.Length);
            for (int i = 0; i < files.Length; i++)
            {
                ids.Add(Path.GetFileNameWithoutExtension(files[i]));
            }
            ids.Sort(StringComparer.OrdinalIgnoreCase);
            return ids;
        }

        private static V8DialogueContext BuildContext(string eventKey, string location, string playerId, string helperId, string sessionId)
        {
            return new V8DialogueContext
            {
                Topic = eventKey,
                EventKey = eventKey,
                Location = location,
                PartySize = 1,
                RelationshipLevel = 5,
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                SpeakersAreNearAndVisible = true,
                IsGameplayBlocked = false,
                EventSessionId = sessionId,
                PlayerCharacterId = playerId,
                HelperCharacterId = helperId
            };
        }

        [Test]
        public void TodosLos23Perfiles_EntreganFrasesEnRestaurante_SinLugaresProhibidos()
        {
            List<string> profileIds = LoadAllProfileIds();
            Assert.AreEqual(23, profileIds.Count, "Se esperan exactamente 23 perfiles en FullProfiles.");

            var bank = new V8LegacyDialogueBank();
            string[] customerEvents = { "waiting_30", "waiting_10", "failed" };
            string[] helperEvents = { "opening", "closing", "frenzy" };

            foreach (string id in profileIds)
            {
                foreach (string evt in customerEvents)
                {
                    var ctx = BuildContext(evt, "restaurant", "__test_player__", "__test_helper__", "sess_" + id + "_" + evt);
                    bool ok = bank.TryResolveValidatedEvent(id, evt, ctx, out V8SpokenTurn turn);
                    Assert.IsTrue(ok, $"El perfil '{id}' debe entregar frase de cliente para '{evt}' en restaurante.");
                    Assert.IsNotNull(turn);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(turn.Text));
                    Assert.IsFalse(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace(turn.Text),
                        $"La frase '{turn.Text}' de '{id}' ({evt}) menciona un lugar prohibido en restaurante.");
                }

                foreach (string evt in helperEvents)
                {
                    var ctx = BuildContext(evt, "restaurant", "__test_player__", id, "sess_" + id + "_" + evt);
                    bool ok = bank.TryResolveHelperEvent(id, evt, ctx, out V8SpokenTurn turn);
                    Assert.IsTrue(ok, $"El perfil '{id}' debe entregar frase de ayudante para '{evt}' en restaurante.");
                    Assert.IsNotNull(turn);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(turn.Text));
                    Assert.IsFalse(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace(turn.Text),
                        $"La frase '{turn.Text}' de '{id}' ({evt}) menciona un lugar prohibido en restaurante.");
                }
            }
        }

        [Test]
        public void FiltroDeLugares_ComparaPorPalabraCompleta_SinTildesNiMayusculas()
        {
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Nos vemos en Vicuña hoy"));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("VICUNA tiene buen clima"));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("El viento del Elqui"));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Todo el valle lo comenta"));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Cerca de la plaza!"));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Pasé por la feria."));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("En ese puesto venden pan"));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Los puestos abrieron"));
            Assert.IsTrue(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Se prendieron las farolas"));

            // No debe tapar palabras que solo contienen el fragmento
            Assert.IsFalse(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Viajamos a Vallenar"));
            Assert.IsFalse(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Estoy dispuesto a ayudar"));
            Assert.IsFalse(V8LegacyDialogueBank.ContainsDisallowedRestaurantPlace("Por supuesto que sí"));
        }

        [Test]
        public void AyudanteRespondePorMetodoNuevo_YClienteEsRechazadoPorElNuevo()
        {
            var bank = new V8LegacyDialogueBank();
            string helperId = "camilo";
            string clientId = "diego";

            var helperCtx = BuildContext("opening", "restaurant", "seba", helperId, "sess_helper_1");
            Assert.IsTrue(bank.TryResolveHelperEvent(helperId, "opening", helperCtx, out V8SpokenTurn helperTurn));
            Assert.IsFalse(string.IsNullOrWhiteSpace(helperTurn.Text));
            Assert.IsFalse(bank.TryResolveValidatedEvent(helperId, "opening", helperCtx, out _),
                "TryResolveValidatedEvent debe seguir rechazando al ayudante activo.");

            var clientCtx = BuildContext("opening", "restaurant", "seba", helperId, "sess_client_1");
            Assert.IsFalse(bank.TryResolveHelperEvent(clientId, "opening", clientCtx, out _),
                "TryResolveHelperEvent debe rechazar a un cliente que no es el ayudante activo.");
        }

        [Test]
        public void HelperComments_RespetaLimiteDe3PorDia_90Segundos_YUnaVezPorMomento()
        {
            var go = new GameObject("Test_V8HelperComments", typeof(V8HelperComments));
            _created.Add(go);
            var comments = go.GetComponent<V8HelperComments>();
            comments.ResetLimitsForTests();

            // 1. Primer comentario del día 1
            Assert.IsTrue(comments.TryEmitComment("opening", "camilo", "seba", dayOverride: 1, nowSecondsOverride: 100f, enqueueToService: false));

            // 2. Mismo momento el mismo día -> rechazado aunque pasen 90s
            Assert.IsFalse(comments.TryEmitComment("opening", "camilo", "seba", dayOverride: 1, nowSecondsOverride: 250f, enqueueToService: false));

            // 3. Momento distinto antes de 90s -> rechazado
            Assert.IsFalse(comments.TryEmitComment("frenzy", "camilo", "seba", dayOverride: 1, nowSecondsOverride: 150f, enqueueToService: false));

            // 4. Segundo y tercer comentario del día 1 tras 90s
            Assert.IsTrue(comments.TryEmitComment("frenzy", "camilo", "seba", dayOverride: 1, nowSecondsOverride: 200f, enqueueToService: false));
            Assert.IsTrue(comments.TryEmitComment("closing", "camilo", "seba", dayOverride: 1, nowSecondsOverride: 300f, enqueueToService: false));

            // 5. Cuarto comentario en el mismo día -> rechazado (máximo 3 por día)
            Assert.IsFalse(comments.TryEmitComment("night", "camilo", "seba", dayOverride: 1, nowSecondsOverride: 400f, enqueueToService: false));

            // 6. Día siguiente -> se reinicia el cupo y los momentos del día
            Assert.IsTrue(comments.TryEmitComment("opening", "camilo", "seba", dayOverride: 2, nowSecondsOverride: 500f, enqueueToService: false));
        }

        [Test]
        public void TryMap_CubreLosTresEventosNuevos_YLeavingAngryValidaConEstadoLeaving()
        {
            Assert.IsTrue(V8CustomerSoloBridge.TryMap(CustomerDialogueEvent.WaitingSoft30, out string s30, out string e30, out int p30));
            Assert.AreEqual("solo_wait30", s30);
            Assert.AreEqual("waiting_30", e30);

            Assert.IsTrue(V8CustomerSoloBridge.TryMap(CustomerDialogueEvent.WaitingUrgent, out string s10, out string e10, out int p10));
            Assert.AreEqual("solo_urgent", s10);
            Assert.AreEqual("waiting_10", e10);

            Assert.IsTrue(V8CustomerSoloBridge.TryMap(CustomerDialogueEvent.LeavingAngry, out string sf, out string ef, out int pf));
            Assert.AreEqual("solo_failed", sf);
            Assert.AreEqual("failed", ef);

            Assert.IsTrue(V8CustomerSoloBridge.TryMap(CustomerDialogueEvent.Idle, out _, out _, out int pIdle));
            Assert.Greater(p10, pIdle, "La urgencia debe tener mayor prioridad que la charla idle.");
            Assert.Greater(pf, pIdle, "El enojo debe tener mayor prioridad que la charla idle.");
            Assert.Greater(p30, 0);

            var custGo = new GameObject("Test_Customer", typeof(SpriteRenderer), typeof(CustomerController));
            _created.Add(custGo);
            var customer = custGo.GetComponent<CustomerController>();
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            _created.Add(recipe);
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.Leaving;

            Assert.IsTrue(V8CustomerSoloBridge.IsRealEvent(customer, CustomerDialogueEvent.LeavingAngry, "solo_failed"),
                "LeavingAngry debe validarse aun cuando BeginDeparture() ya cambió currentState a Leaving.");

            Assert.IsFalse(WorkerController.ShowHelperBubbles, "El ayudante no debe mostrar globos sobre su cabeza.");
        }
    }
}
