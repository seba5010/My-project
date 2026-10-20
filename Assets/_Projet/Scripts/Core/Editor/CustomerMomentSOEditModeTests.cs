using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Narrative;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.Core.Editor.Tests
{
    /// <summary>
    /// Tests de modo edición para CustomerMomentSO y CustomerMomentService.
    /// Ejecutar desde Test Runner > EditMode.
    /// </summary>
    public class CustomerMomentSOEditModeTests
    {
        private const string RESOURCES_PATH = "Narrative/customer_moments_catalog";
        private static readonly string[] RequiredMomentIds = new[]
        {
            "arrival", "order", "waiting_60", "waiting_30", "waiting_10", "served", "failed"
        };
        private static readonly CustomerArchetype[] PrimaryArchetypes = new[]
        {
            CustomerArchetype.Normal, CustomerArchetype.Impaciente, CustomerArchetype.Gourmet, CustomerArchetype.Turista
        };
        private const int MinVariantsPerArchetype = 3;

        private CustomerMomentSO[] _loadedMoments;
        private CustomerMomentService _service;
        private GameObject _serviceGO;

        [SetUp]
        public void SetUp()
        {
            // Cargar momentos desde Resources
            _loadedMoments = Resources.LoadAll<CustomerMomentSO>(RESOURCES_PATH);

            // Crear servicio de prueba
            _serviceGO = new GameObject("TestCustomerMomentService");
            _service = _serviceGO.AddComponent<CustomerMomentService>();
            _service.momentsCatalog = _loadedMoments;
            _service.autoLoadFromResources = false;
            _service.Initialize();
        }

        [TearDown]
        public void TearDown()
        {
            if (_serviceGO != null)
            {
                Object.DestroyImmediate(_serviceGO);
            }
            _service = null;
            _loadedMoments = null;
        }

        [Test]
        public void CustomerMoments_HasRequiredMoments()
        {
            // Arrange
            Assert.IsNotNull(_loadedMoments, "No se cargaron momentos desde Resources");
            Assert.Greater(_loadedMoments.Length, 0, "Catálogo vacío");

            // Act
            var momentIdsPresent = new HashSet<string>(
                _loadedMoments.Where(m => !string.IsNullOrWhiteSpace(m.momentId)).Select(m => m.momentId));

            // Assert
            foreach (var requiredId in RequiredMomentIds)
            {
                Assert.IsTrue(momentIdsPresent.Contains(requiredId),
                    $"Falta momento base requerido: '{requiredId}'");
            }
        }

        [Test]
        public void CustomerMoments_HasVariantsPerArchetype()
        {
            // Arrange
            Assert.IsNotNull(_loadedMoments);

            // Act & Assert
            foreach (var archetype in PrimaryArchetypes)
            {
                var archetypeMoments = _loadedMoments.Where(m => m.archetype == archetype).ToArray();

                foreach (var requiredMomentId in RequiredMomentIds)
                {
                    var momentsForMoment = archetypeMoments.Where(m => m.momentId == requiredMomentId).ToArray();
                    int totalVariants = momentsForMoment.Sum(m =>
                        m.dialogueVariants?.Count(v => !string.IsNullOrWhiteSpace(v.text)) ?? 0);

                    Assert.GreaterOrEqual(totalVariants, MinVariantsPerArchetype,
                        $"Arquetipo '{archetype}', momento '{requiredMomentId}': " +
                        $"solo {totalVariants} variantes (mínimo {MinVariantsPerArchetype})");
                }
            }
        }

        [Test]
        public void CustomerMomentService_ReturnsDialogueForContext()
        {
            // Arrange
            Assert.IsNotNull(_service);
            Assert.IsNotNull(_loadedMoments);
            Assert.Greater(_loadedMoments.Length, 0);

            var customer = ScriptableObject.CreateInstance<CustomerSO>();
            customer.archetype = CustomerArchetype.Normal;
            customer.customerID = "test_customer";

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_test_chilean";
            recipe.recipeName = "Test Chileno";

            var context = new Dictionary<string, object>
            {
                { "customerSessionId", "test_session_123" },
                { "timeOfDay", "lunch" },
                { "storyTags", "first_visit" }
            };

            // Act - probar cada momento base
            foreach (var momentId in RequiredMomentIds)
            {
                string dialogue = _service.GetDialogueForMoment(momentId, customer, recipe, context);

                // Assert
                Assert.IsFalse(string.IsNullOrWhiteSpace(dialogue),
                    $"GetDialogueForMoment devolvió vacío para momentId='{momentId}' con cliente Normal");
                Assert.Greater(dialogue.Length, 5, $"Diálogo demasiado corto para '{momentId}': '{dialogue}'");
            }

            Object.DestroyImmediate(customer);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void CustomerMomentService_AntiRepeatWorks()
        {
            // Arrange
            Assert.IsNotNull(_service);

            var customer = ScriptableObject.CreateInstance<CustomerSO>();
            customer.archetype = CustomerArchetype.Normal;

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_test";

            var context = new Dictionary<string, object>
            {
                { "customerSessionId", "anti_repeat_test_session" },
                { "timeOfDay", "lunch" }
            };

            // Act - solicitar mismo momento múltiples veces
            var dialogues = new HashSet<string>();
            for (int i = 0; i < 10; i++)
            {
                string dialogue = _service.GetDialogueForMoment("arrival", customer, recipe, context);
                dialogues.Add(dialogue);
            }

            // Assert - debería haber al menos 2 diálogos distintos (anti-repeat funcionando)
            // Nota: si solo hay 1 variante en el catálogo, esto fallará correctamente
            var momentsForArrival = _loadedMoments.Where(m => m.momentId == "arrival" && m.archetype == CustomerArchetype.Normal).ToArray();
            int totalVariants = momentsForArrival.Sum(m => m.dialogueVariants?.Count(v => !string.IsNullOrWhiteSpace(v.text)) ?? 0);

            if (totalVariants >= 2)
            {
                Assert.GreaterOrEqual(dialogues.Count, 2,
                    "Anti-repeat no funcionó: se repitió la misma variante en llamadas consecutivas");
            }
            else
            {
                Assert.AreEqual(1, dialogues.Count,
                    "Solo hay 1 variante disponible, anti-repeat no puede evitar repetición");
            }

            Object.DestroyImmediate(customer);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void CustomerMomentService_PriorityOrdering()
        {
            // Arrange
            Assert.IsNotNull(_service);

            var customer = ScriptableObject.CreateInstance<CustomerSO>();
            customer.archetype = CustomerArchetype.Gourmet;

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_gourmet_special";

            var context = new Dictionary<string, object>
            {
                { "customerSessionId", "priority_test_session" },
                { "timeOfDay", "dinner" }
            };

            // Act
            string dialogue = _service.GetDialogueForMoment("order", customer, recipe, context);

            // Assert - debe devolver algún diálogo (no vacío)
            Assert.IsFalse(string.IsNullOrWhiteSpace(dialogue),
                "Prioridad de arquetipo Gourmet no resolvió diálogo para momento 'order'");

            Object.DestroyImmediate(customer);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void CustomerMomentService_StoryEpisodeIntegration()
        {
            // Arrange
            Assert.IsNotNull(_service);

            var customer = ScriptableObject.CreateInstance<CustomerSO>();
            customer.archetype = CustomerArchetype.Normal;

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_story_test";

            var context = new Dictionary<string, object>
            {
                { "customerSessionId", "story_test_session" },
                { "timeOfDay", "lunch" },
                { "activeStoryId", "vdc_story_001" } // Simular episodio activo
            };

            // Act
            string dialogue = _service.GetDialogueForMoment("arrival", customer, recipe, context);

            // Assert - con historia activa, debe intentar usar StoryEpisodeService
            // (puede devolver vacío si el episodio no existe, pero no debe crashear)
            Assert.IsNotNull(dialogue, "Integración con StoryEpisodeService causó null reference");

            Object.DestroyImmediate(customer);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void CustomerMomentSO_Validation_Method()
        {
            // Arrange
            Assert.IsNotNull(_loadedMoments);
            Assert.Greater(_loadedMoments.Length, 0);

            // Act & Assert - cada momento debe ser válido según su propio método IsValid
            foreach (var moment in _loadedMoments)
            {
                bool isValid = moment.IsValid(out string error);
                Assert.IsTrue(isValid, $"Momento '{moment.momentId}' inválido: {error}");

                // Verificar que las variantes tengan variantId asignado
                if (moment.dialogueVariants != null)
                {
                    foreach (var variant in moment.dialogueVariants)
                    {
                        if (!string.IsNullOrWhiteSpace(variant.text))
                        {
                            Assert.IsFalse(string.IsNullOrWhiteSpace(variant.variantId),
                                $"Variante sin variantId en momento '{moment.momentId}'");
                        }
                    }
                }
            }
        }

        [Test]
        public void CustomerMomentService_ClearCustomerSession()
        {
            // Arrange
            Assert.IsNotNull(_service);

            var customer = ScriptableObject.CreateInstance<CustomerSO>();
            customer.archetype = CustomerArchetype.Normal;

            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_clear_test";

            var context = new Dictionary<string, object>
            {
                { "customerSessionId", "clear_session_test" },
                { "timeOfDay", "lunch" }
            };

            // Act - generar algunos diálogos
            for (int i = 0; i < 3; i++)
            {
                _service.GetDialogueForMoment("arrival", customer, recipe, context);
            }

            // Limpiar sesión
            _service.ClearCustomerSession("clear_session_test");

            // Solicitar de nuevo - debería poder repetir variantes
            var dialoguesAfterClear = new HashSet<string>();
            for (int i = 0; i < 3; i++)
            {
                string dialogue = _service.GetDialogueForMoment("arrival", customer, recipe, context);
                dialoguesAfterClear.Add(dialogue);
            }

            // Assert - no debe crashear y debe devolver diálogos
            Assert.Greater(dialoguesAfterClear.Count, 0, "ClearCustomerSession rompió la selección de diálogos");

            Object.DestroyImmediate(customer);
            Object.DestroyImmediate(recipe);
        }

        [Test]
        public void CustomerMomentService_HasMoment_ReturnsCorrectly()
        {
            // Arrange
            Assert.IsNotNull(_service);

            // Act & Assert
            foreach (var momentId in RequiredMomentIds)
            {
                bool hasMoment = _service.HasMoment(momentId);
                Assert.IsTrue(hasMoment, $"HasMoment('{momentId}') debería ser true");
            }

            Assert.IsFalse(_service.HasMoment("nonexistent_moment"), "HasMoment para momento inexistente debería ser false");
        }

        [Test]
        public void CustomerMomentService_GetAvailableMomentIds()
        {
            // Arrange
            Assert.IsNotNull(_service);

            // Act
            var availableIds = _service.GetAvailableMomentIds();

            // Assert
            Assert.IsNotNull(availableIds);
            Assert.Greater(availableIds.Length, 0);

            foreach (var requiredId in RequiredMomentIds)
            {
                Assert.Contains(requiredId, availableIds, $"Available moment IDs debe incluir '{requiredId}'");
            }
        }
    }
}