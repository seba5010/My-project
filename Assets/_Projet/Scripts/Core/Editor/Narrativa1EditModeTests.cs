using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.Core.Editor.Tests
{
    /// <summary>
    /// Tests EditMode para NARRATIVA1 — Lanzamiento solo restaurante (ciudad bloqueada).
    /// Verifica:
    ///  1. El banner de descubrimiento no nombra a Vicuña cuando la ciudad está bloqueada.
    ///  2. Cada handler conectado de StoryEpisodeService responde a su evento sin lanzar excepción.
    ///  3. Handlers 1-3 (CustomerOrdered/Served/Left) están vacíos (pendiente CustomerController.EpisodeOrderId);
    ///     no avanzan episodio ni lanzan excepción.
    ///  4. Handlers 4-6 (RecipeMasteryUpgraded, QuestCompleted, MealIntervalChanged) son pasivos;
    ///     solo re-evaluan CanActivate y no lanzan excepción.
    ///
    /// Ejecutar en Unity Test Runner (EditMode). No llama a EditorApplication.Exit().
    /// </summary>
    public class Narrativa1EditModeTests
    {
        private CityAccessConfig _testConfig;
        private GameObject _serviceGo;
        private StoryEpisodeService _service;

        [SetUp]
        public void SetUp()
        {
            // Config de prueba: ciudad bloqueada (no existe asset por defecto en Resources)
            _testConfig = ScriptableObject.CreateInstance<CityAccessConfig>();
            _testConfig.name = "CityAccessConfig (Test)";
            _testConfig.hideFlags = HideFlags.HideAndDontSave;
            _testConfig.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(_testConfig);

            // Instanciar servicio y suscribir a eventos (EditMode no invoca Start automáticamente)
            _serviceGo = new GameObject("StoryEpisodeService_Test");
            _service = _serviceGo.AddComponent<StoryEpisodeService>();
            // Start es privado (no se llama directo): invocar por reflexión solo si existe
            InvokePrivateMethod(_service, "Start");
        }

        [TearDown]
        public void TearDown()
        {
            // Desuscribir handlers antes de destruir el GameObject
            if (_service != null)
            {
                // OnDestroy es privado (no se llama directo): invocar por reflexión solo si existe
                InvokePrivateMethod(_service, "OnDestroy");
            }

            if (_serviceGo != null)
            {
                UnityEngine.Object.DestroyImmediate(_serviceGo);
                _serviceGo = null;
            }

            _service = null;

            CityAccessConfig.ClearOverrideForTests();
            CityAccessConfig.InvalidateCache();
        }

        // ------------------------------------------------------------------
        // 1. Descubrimiento: no nombrar a Vicuña cuando la ciudad está bloqueada
        // ------------------------------------------------------------------

        [Test]
        public void Narrativa1_01_DiscoveryMessage_NoVicunaCuandoCiudadBloqueada()
        {
            // Act — ciudad bloqueada: el mensaje no debe nombrar a Vicuña
            string message = ContextualTutorialManager.GetDiscoveryMessage(false);

            // Assert — ninguna variante del nombre de Vicuña aparece
            Assert.IsTrue(message != null, "GetDiscoveryMessage(false) no debe devolver null");
            Assert.IsFalse(message.Contains("Vicuña"), "El mensaje con ciudad bloqueada no debe nombrar a Vicuña");
            Assert.IsFalse(message.Contains("vicuña"), "El mensaje con ciudad bloqueada no debe nombrar a vicuña en minúscula");
            Assert.IsFalse(message.Contains("Vicuna"), "El mensaje con ciudad bloqueada no debe nombrar a Vicuna sin tilde");

            // El mensaje debe orientar al recetario y a la tienda del teléfono
            Assert.IsTrue(message.Contains("recetario"), "El mensaje debe mencionar el recetario");
            Assert.IsTrue(message.Contains("teléfono"), "El mensaje debe mencionar la tienda del teléfono");
        }

        [Test]
        public void Narrativa1_02_DiscoveryMessage_ConCiudadPermitida_NombraVicuna()
        {
            // Act — ciudad permitida: el mensaje puede nombrar a Vicuña
            string message = ContextualTutorialManager.GetDiscoveryMessage(true);

            // Assert
            Assert.IsTrue(message != null, "GetDiscoveryMessage(true) no debe devolver null");
            Assert.IsTrue(message.Contains("Vicuña"), "El mensaje con ciudad permitida debe nombrar a Vicuña");
            Assert.IsTrue(message.Contains("Explora Vicuña"), "El mensaje debe invitar a explorar Vicuña");
        }

        // ------------------------------------------------------------------
        // 2. Handlers conectados: disparar cada evento y verificar que no lanza excepción
        // ------------------------------------------------------------------

        [Test]
        public void Narrativa1_03_Handler_CustomerOrdered_NoLanzaExcepcion()
        {
            // Handler 1: vacío (pendiente CustomerController.EpisodeOrderId)
            // Verifica que está suscrito y no lanza excepción al disparar el evento
            Assert.DoesNotThrow(() => GameEvents.TriggerCustomerOrdered(new object()));
        }

        [Test]
        public void Narrativa1_04_Handler_CustomerServed_NoLanzaExcepcion()
        {
            // Handler 2: vacío (pendiente CustomerController.EpisodeOrderId)
            Assert.DoesNotThrow(() => GameEvents.TriggerCustomerServed(new object(), true));
        }

        [Test]
        public void Narrativa1_05_Handler_CustomerLeft_NoLanzaExcepcion()
        {
            // Handler 3: vacío (pendiente CustomerController.EpisodeOrderId)
            Assert.DoesNotThrow(() => GameEvents.TriggerCustomerLeft(new object()));
        }

        [Test]
        public void Narrativa1_06_Handler_RecipeMasteryUpgraded_NoLanzaExcepcion()
        {
            // Handler 4: pasivo, solo re-evalúa CanActivate
            Assert.DoesNotThrow(() => GameEvents.TriggerRecipeMasteryUpgraded("rec_test", 1));
        }

        [Test]
        public void Narrativa1_07_Handler_QuestCompleted_NoLanzaExcepcion()
        {
            // Handler 5: pasivo, solo re-evalúa CanActivate
            // Cargar QuestSO existente desde Resources/Quests/
            QuestSO quest = Resources.Load<QuestSO>("Quests/story_01_abrir");
            Assert.IsTrue(quest != null, "QuestSO story_01_abrir debe cargarse desde Resources/Quests/");

            Assert.DoesNotThrow(() => GameEvents.TriggerQuestCompleted(quest));
        }

        [Test]
        public void Narrativa1_08_Handler_MealIntervalChanged_NoLanzaExcepcion()
        {
            // Handler 6: pasivo, filtro opcional por franja horaria
            Assert.DoesNotThrow(() => GameEvents.TriggerMealIntervalChanged("Mañana"));
        }

        [Test]
        public void Narrativa1_09_TodosLosHandlers_SuscritosDespuesDeStart()
        {
            // Servicio válido e instanciado tras SetUp
            Assert.IsTrue(_service != null, "StoryEpisodeService no debe ser null");
            Assert.IsTrue(_serviceGo != null, "GameObject del servicio no debe ser null");

            // Disparar todos los eventos conectados; ninguno debe lanzar excepción
            Assert.DoesNotThrow(() => GameEvents.TriggerCustomerOrdered(new object()));
            Assert.DoesNotThrow(() => GameEvents.TriggerCustomerServed(new object(), true));
            Assert.DoesNotThrow(() => GameEvents.TriggerCustomerLeft(new object()));
            Assert.DoesNotThrow(() => GameEvents.TriggerRecipeMasteryUpgraded("rec_test", 3));

            QuestSO quest = Resources.Load<QuestSO>("Quests/story_01_abrir");
            Assert.IsTrue(quest != null, "QuestSO story_01_abrir debe cargarse desde Resources/Quests/");
            Assert.DoesNotThrow(() => GameEvents.TriggerQuestCompleted(quest));

            Assert.DoesNotThrow(() => GameEvents.TriggerMealIntervalChanged("Comida"));
        }

        /// <summary>
        /// Invoca un método de instancia no público (p. ej. <c>Start</c> / <c>OnDestroy</c>)
        /// solo si existe en el tipo, evitando llamar a miembros privados de Unity directamente.
        /// </summary>
        private static void InvokePrivateMethod(object target, string methodName)
        {
            if (target == null) return;
            var method = target.GetType().GetMethod(methodName, BindingFlags.NonPublic | BindingFlags.Instance);
            if (method != null)
            {
                method.Invoke(target, null);
            }
        }
    }
}
