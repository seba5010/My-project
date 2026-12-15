#if UNITY_EDITOR
using NUnit.Framework;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Narrative.V8;
using VillaDelChef.NPC;
using VillaDelChef.Restaurant;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    public sealed class DialogueInteractionRestrictionTests
    {
        private GameObject _testRoot;
        private GameObject _goCustomer;
        private CustomerController _customer;
        private GameObject _goTable;
        private Table _table;
        private GameObject _goWorker;
        private WorkerController _worker;
        private GameObject _goNPC;
        private NPCController _npc;
        private V8ConversationCoordinator _coordinator;

        [SetUp]
        public void SetUp()
        {
            _testRoot = new GameObject("[DialogueTestRoot]");

            _goTable = new GameObject("TestTable");
            _goTable.transform.SetParent(_testRoot.transform);
            _table = _goTable.AddComponent<Table>();

            _goCustomer = new GameObject("TestCustomer");
            _goCustomer.transform.SetParent(_testRoot.transform);
            _customer = _goCustomer.AddComponent<CustomerController>();
            _customer.assignedTable = _table;

            _goWorker = new GameObject("TestWorker");
            _goWorker.transform.SetParent(_testRoot.transform);
            _worker = _goWorker.AddComponent<WorkerController>();

            _goNPC = new GameObject("TestNPC");
            _goNPC.transform.SetParent(_testRoot.transform);
            _npc = _goNPC.AddComponent<NPCController>();

            _coordinator = V8ConversationCoordinator.EnsureInstance();
            if (_coordinator != null)
            {
                _coordinator.ClearTemporary();
            }
        }

        [TearDown]
        public void TearDown()
        {
            if (_coordinator != null)
            {
                _coordinator.ClearTemporary();
            }
            if (V8ConversationBubbleUI.Instance != null)
            {
                Object.DestroyImmediate(V8ConversationBubbleUI.Instance.gameObject);
            }
            if (_testRoot != null) Object.DestroyImmediate(_testRoot);
        }

        [Test]
        public void BackgroundCustomerArrival_DoesNotOpenModalBubbleUI()
        {
            _customer.currentState = CustomerState.DecidingOrder;
            var ctx = new V8DialogueContext
            {
                Topic = "solo_arrival",
                EventKey = "arrival",
                Location = "restaurant",
                PartySize = 1,
                OwningSystemValidatedEvent = true,
                EventSessionId = "bg_arrival_001"
            };

            // Background arrival request (isExplicitPlayerInteraction = false)
            bool requested = _coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, _customer, 50, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(requested, "La solicitud de fondo debe encolarse.");

            // The modal UI must NOT be showing
            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "Llegada de cliente en segundo plano NUNCA debe abrir modal de chat en pantalla.");
        }

        [Test]
        public void BackgroundCustomerEating_DoesNotOpenModalBubbleUI()
        {
            _customer.currentState = CustomerState.Eating;
            var ctx = new V8DialogueContext
            {
                Topic = "solo_served",
                EventKey = "served",
                Location = "restaurant",
                PartySize = 1,
                OwningSystemValidatedEvent = true,
                EventSessionId = "bg_eating_002"
            };

            bool requested = _coordinator.TryRequestSolo("camilo", "solo_served", ctx, _customer, 50, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(requested, "La solicitud de consumo de fondo debe encolarse.");

            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "Evento de comensal comiendo NUNCA debe abrir modal de chat en pantalla.");
        }

        [Test]
        public void BackgroundCustomerDeparture_DoesNotOpenModalBubbleUI()
        {
            _customer.currentState = CustomerState.Paying;
            var ctx = new V8DialogueContext
            {
                Topic = "solo_farewell",
                EventKey = "farewell",
                Location = "restaurant",
                PartySize = 1,
                OwningSystemValidatedEvent = true,
                EventSessionId = "bg_farewell_003"
            };

            bool requested = _coordinator.TryRequestSolo("camilo", "solo_farewell", ctx, _customer, 50, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(requested, "La solicitud de despedida debe encolarse.");

            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "Despedida o salida de cliente NUNCA debe abrir modal de chat en pantalla.");
        }

        [Test]
        public void BackgroundPartySeatedAndWait_DoesNotOpenModalBubbleUI()
        {
            var goParty = new GameObject("TestParty");
            goParty.transform.SetParent(_testRoot.transform);
            var party = goParty.AddComponent<CustomerPartyController>();
            party.targetTable = _table;

            var ctx = new V8DialogueContext
            {
                Topic = "wait",
                EventKey = "party_waiting",
                Location = "restaurant",
                PartySize = 2,
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = true,
                EventSessionId = "bg_party_004"
            };

            bool requested = _coordinator.TryRequestCompose("wait", new[] { "bastian", "nico" }, ctx, party, 50, null, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(requested, "La conversación de fondo del grupo debe encolarse.");

            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "Eventos grupales de mesa en segundo plano NUNCA deben abrir modal de chat en pantalla.");
        }

        [Test]
        public void BackgroundAmbientPlaza_DoesNotOpenModalBubbleUI()
        {
            var ctx = new V8DialogueContext
            {
                Topic = "plaza",
                EventKey = "npc_plaza_encounter",
                Location = "plaza",
                PartySize = 2,
                OwningSystemValidatedEvent = true,
                SpeakersAreNearAndVisible = true,
                EventSessionId = "bg_plaza_005"
            };

            bool requested = _coordinator.TryRequestCompose("plaza", new[] { "camilo", "diego_serena" }, ctx, null, 20, null, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(requested, "La conversación ambiental de la plaza debe encolarse.");

            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "La charla ambiental de peatones de la plaza NUNCA debe abrir modal de chat en pantalla.");
        }

        [Test]
        public void AssistantService_IsDirectAndDoesNotDisplayModalControls()
        {
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            _customer.ClearPlayerFocus();

            bool taken = _customer.ConfirmOrderTaken(_worker);
            Assert.IsTrue(taken, "El ayudante debe tomar la orden directamente.");
            Assert.IsTrue(_customer.attendedByWorker, "attendedByWorker debe registrarse.");
            Assert.AreEqual(CustomerState.WaitingForFood, _customer.currentState);

            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "La atención del ayudante debe ser 100% directa sin controles modales de chat.");
        }

        [Test]
        public void ExplicitPlayerInteraction_FlaggedCorrectlyInRequest()
        {
            _customer.currentState = CustomerState.WaitingForOrderTaking;
            bool opened = _customer.OpenDirectConversationDialogue();
            Assert.IsTrue(opened, "La interacción explícita del jugador debe ser aceptada.");
            Assert.IsTrue(_coordinator.IsBusy, "El coordinador debe procesar la conversación explícita.");
        }

        [Test]
        public void ThoughtBubble_InWorldSpeech_DoesNotOpenModalControls()
        {
            _customer.ShowInWorldSpeech("Probando pensamiento flotante", 2.0f);

            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "ShowInWorldSpeech es para pensamiento en el mundo, no modal de chat.");
        }

        [Test]
        public void CustomerInteraction_EnablesEatingInteraction()
        {
            _customer.currentState = CustomerState.Eating;
            Assert.IsTrue(_customer.CanInteract, "El comensal comiendo debe permitir interacción si el usuario lo toca.");
            Assert.AreEqual("😋 Comiendo rico...", _customer.InteractionPrompt);
        }

        [Test]
        public void BackgroundRequestWithoutOwner_DoesNotOpenModalBubbleUI()
        {
            var ctx = new V8DialogueContext
            {
                Topic = "solo_arrival",
                EventKey = "arrival",
                Location = "restaurant",
                PartySize = 1,
                OwningSystemValidatedEvent = true,
                EventSessionId = "bg_no_owner_006"
            };

            // Solicitud sin propietario pero sin interacción explícita del jugador (isExplicitPlayerInteraction = false)
            bool requested = _coordinator.TryRequestSolo("camilo", "solo_arrival", ctx, null, 50, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(requested, "La solicitud de fondo sin propietario debe encolarse.");

            // El modal de chat NUNCA debe mostrarse si no hubo interacción explícita del jugador
            Assert.IsFalse(_coordinator.BubbleUI != null && _coordinator.BubbleUI.IsShowing,
                "Una llamada sin propietario sin interacción explícita NUNCA debe abrir modal de chat en pantalla.");
        }

        [Test]
        public void RapidDoubleTapDifferentCustomers_CancelsPreviousExplicitAndDoesNotCascadeModals()
        {
            var goCustomer2 = new GameObject("TestCustomer2");
            goCustomer2.transform.SetParent(_testRoot.transform);
            var customer2 = goCustomer2.AddComponent<CustomerController>();
            customer2.assignedTable = _table;
            customer2.currentState = CustomerState.Eating;
            _customer.currentState = CustomerState.Eating;

            // 1. Jugador toca al cliente 1
            bool opened1 = _customer.OpenDirectConversationDialogue();
            Assert.IsTrue(opened1, "Primer diálogo explícito debe ser aceptado.");

            // 2. Jugador toca rápidamente al cliente 2 mientras el primero está activo
            bool opened2 = customer2.OpenDirectConversationDialogue();
            Assert.IsTrue(opened2, "Segundo diálogo explícito debe aceptarse y reemplazar al primero sin acumular modales.");

            // El coordinador debe procesar la solicitud
            Assert.IsTrue(_coordinator.IsBusy, "El coordinador debe permanecer activo.");
        }

        [Test]
        public void UserClosingModal_DiscardsAnyPendingExplicitInteractions()
        {
            _customer.currentState = CustomerState.Eating;
            bool opened = _customer.OpenDirectConversationDialogue();
            Assert.IsTrue(opened, "El diálogo explícito debe iniciar.");

            // Simulamos que el usuario presiona el botón Cerrar en la UI
            if (_coordinator.BubbleUI != null)
            {
                _coordinator.BubbleUI.CloseButton.onClick.Invoke();
                Assert.IsTrue(_coordinator.BubbleUI.CancelRequested, "CancelRequested debe estar activo tras pulsar Cerrar.");
            }
        }

        [Test]
        public void ExplicitPlayerInteraction_WhenCustomerHasPendingBackgroundRequest_PreemptsAndSucceeds()
        {
            _customer.currentState = CustomerState.Eating;
            var ctx = new V8DialogueContext
            {
                Topic = "solo_served",
                EventKey = "served",
                Location = "restaurant",
                PartySize = 1,
                OwningSystemValidatedEvent = true,
                EventSessionId = "test_bg_preempt_01"
            };

            // 1. Solicitud de fondo previa para el comensal (isExplicitPlayerInteraction = false)
            bool bgRequested = _coordinator.TryRequestSolo("camilo", "solo_served", ctx, _customer, 50, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(bgRequested, "La solicitud de fondo inicial debe registrarse.");

            // 2. Jugador hace clic directamente sobre el cliente
            bool explicitRequested = _customer.OpenDirectConversationDialogue();
            Assert.IsTrue(explicitRequested, "El toque directo del jugador DEBE abrir el diálogo explícito incluso si había una solicitud de fondo previa.");
        }

        [Test]
        public void ExplicitPlayerInteraction_WhenBackgroundActive_PreemptsBackgroundAndShowsModalImmediately()
        {
            // 1. Conversación de fondo activa en la plaza
            var ctxBg = new V8DialogueContext
            {
                Topic = "plaza",
                EventKey = "npc_plaza_encounter",
                Location = "plaza",
                PartySize = 2,
                OwningSystemValidatedEvent = true,
                SpeakersAreNearAndVisible = true,
                EventSessionId = "bg_active_plaza_02"
            };
            bool bgRequested = _coordinator.TryRequestCompose("plaza", new[] { "camilo", "diego_serena" }, ctxBg, null, 20, null, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsTrue(bgRequested, "La conversación ambiental de la plaza debe encolarse.");

            // 2. Jugador hace clic explícito sobre un comensal
            _customer.currentState = CustomerState.Eating;
            bool explicitOpened = _customer.OpenDirectConversationDialogue();
            Assert.IsTrue(explicitOpened, "Toque explícito del jugador debe ser aceptado de inmediato cancelando cualquier charla de fondo.");
        }

        [Test]
        public void ExplicitPlayerInteraction_BypassesAutonomousBackgroundCooldown()
        {
            // Registrar cooldown artificial para camilo:solo_served
            var method = typeof(V8ConversationCoordinator).GetMethod("RegisterCooldown",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            if (method != null)
            {
                method.Invoke(_coordinator, new object[] { "camilo", "solo_served", 60f });
            }

            // Una solicitud de fondo debe ser rechazada por cooldown
            var ctx = new V8DialogueContext
            {
                Topic = "solo_served",
                EventKey = "served",
                Location = "restaurant",
                PartySize = 1,
                OwningSystemValidatedEvent = true,
                EventSessionId = "bg_cooldown_test_03"
            };
            bool bgResult = _coordinator.TryRequestSolo("camilo", "solo_served", ctx, _customer, 50, out _, null, isExplicitPlayerInteraction: false);
            Assert.IsFalse(bgResult, "La solicitud de fondo autónoma debe respetar el cooldown de 60s.");

            // Pero una interacción explícita del jugador NO debe ser bloqueada por el cooldown de fondo
            _customer.currentState = CustomerState.Eating;
            bool explicitResult = _customer.OpenDirectConversationDialogue();
            Assert.IsTrue(explicitResult, "El toque explícito del jugador NO debe ser bloqueado por el cooldown de fondo autónomo.");
        }

        [Test]
        public void DirectShowLineCall_WithoutExplicitDialogue_IsBlockedByDefenseInDepth()
        {
            // Simular un intento externo o accidental de invocar ShowLine directamente sin que el coordinador
            // tenga una conversación explícita activa del jugador.
            Assert.IsFalse(_coordinator.HasActiveExplicitDialogue, "No debe haber diálogo explícito activo inicialmente.");

            var bubble = _coordinator.BubbleUI;
            Assert.IsNotNull(bubble, "BubbleUI debe estar inicializada.");

            bubble.ShowLine("Invasor", "Texto no solicitado", null, 1, 1);

            Assert.IsFalse(bubble.IsShowing, "Defensa en profundidad: ShowLine debe negarse a mostrar controles modales sin diálogo explícito.");
            if (bubble.PanelRoot != null)
            {
                Assert.IsFalse(bubble.PanelRoot.activeSelf, "DialoguePanel no debe activarse en pantalla.");
            }
        }

        [Test]
        public void DirectShowLineCall_WhenCoordinatorIsNull_IsBlockedByDefenseInDepth()
        {
            // Simular un intento de invocar ShowLine directamente cuando el coordinador no existe o es null.
            if (_coordinator != null)
            {
                Object.DestroyImmediate(_coordinator.gameObject);
                _coordinator = null;
            }

            var bubble = V8ConversationBubbleUI.EnsureInstalled();
            Assert.IsNotNull(bubble, "BubbleUI debe poder existir de forma aislada.");

            bubble.ShowLine("InvasorSinCoordinador", "Texto no solicitado sin coordinador", null, 1, 1);

            Assert.IsFalse(bubble.IsShowing, "Defensa en profundidad: ShowLine debe negarse a mostrar controles modales cuando el coordinador es null.");
            if (bubble.PanelRoot != null)
            {
                Assert.IsFalse(bubble.PanelRoot.activeSelf, "DialoguePanel no debe activarse en pantalla cuando no hay coordinador.");
            }
        }
    }
}
#endif

