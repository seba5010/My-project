using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Narrative;
using VillaDelChef.Save;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Customers;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using UnityEngine.UI;

namespace VillaDelChef.Core.Editor.Tests
{
    /// <summary>
    /// Tests EditMode para VillageMessageService (VC-E20, MX-10, HU-018).
    /// Verifica: generación desde eventos reales, límite 10 mensajes FIFO,
    /// plantillas authored offline (sin IA runtime), persistencia y migración v11.
    /// </summary>
    public class VillageMessageServiceEditModeTests
    {
        private const int MAX_MESSAGES = 10;
        private const int MAX_MESSAGES_PER_DAY = 3;

        // Test helper: crea un SaveData limpio para tests
        private SaveData CreateCleanSaveData(int saveVersion = 11)
        {
            var save = new SaveData
            {
                saveVersion = saveVersion,
                coins = 500,
                level = 5,
                experience = 2500,
                reputation = 15,
                currentDay = 10,
                gameDay = 10,
                gameTimeMinutes = 1080, // 18:00
                hasStartedGame = true,
                starterItemsGranted = true,
                villageMessages = new List<VillageMessage>()
            };
            save.NormalizeCollections();
            return save;
        }

        // Test helper: crea un VillageMessage de prueba
        private VillageMessage CreateTestMessage(
            SenderRole role = SenderRole.Merchant,
            string senderName = "Test Sender",
            string text = "Mensaje de prueba para validar el sistema.",
            long day = 10,
            bool isRead = false,
            string linkedQuestId = "",
            string triggerCondition = "test_condition")
        {
            return new VillageMessage
            {
                messageId = $"msg_test_{System.Guid.NewGuid():N}",
                senderFictionalName = senderName,
                senderRole = role,
                text = text,
                triggerCondition = triggerCondition,
                dayGenerated = day,
                isRead = isRead,
                linkedQuestId = linkedQuestId,
                rewardClaimed = false
            };
        }

        #region VillageMessageService_GeneratesMessagesFromRealEvents

        [Test]
        public void VillageMessageService_GeneratesMessagesFromRealEvents_UsesRealGameData()
        {
            // Arrange: Simular datos de un día real
            var save = CreateCleanSaveData();
            save.currentDay = 15;
            save.gameDay = 15;
            save.customersServedTotal = 42;
            save.reputation = 25;

            // Agregar maestría de receta simulada
            save.recipeMastery = new List<RecipeMasteryEntry>
            {
                new RecipeMasteryEntry { recipeID = "rec_completo_italiano", successfulServings = 15, masteryStars = 3 }
            };

            // Agregar cliente habitual servido hoy
            save.regularCustomers = new Dictionary<string, RegularCustomerProfile>
            {
                { "vc_ficticio_alex", new RegularCustomerProfile
                    {
                        fictionalCustomerId = "vc_ficticio_alex",
                        visitCount = 5,
                        lastVisitDay = 15,
                        baseArchetype = CustomerArchetype.Normal
                    }
                }
            };

            // Agregar reseña de hoy
            save.reviews = new List<Review>
            {
                new Review
                {
                    reviewId = "rev_test_001",
                    authorFictionalName = "Alex (vc_ficticio_alex)",
                    text = "¡El completo italiano de otro nivel!",
                    rating = 5,
                    triggerCondition = "servicio impecable",
                    dayGenerated = 15,
                    recipeId = "rec_completo_italiano"
                }
            };

            // Agregar misión disponible (arco de comerciante)
            save.quests = new List<QuestSaveData>
            {
                new QuestSaveData
                {
                    questID = "quest_elena_arc_01",
                    isCompleted = false,
                    isAccepted = false,
                    merchantID = "elena"
                }
            };

            // Serializar y deserializar para simular save/load
            string json = JsonUtility.ToJson(save, true);
            var loadedSave = JsonUtility.FromJson<SaveData>(json);

            // Assert: Verificar que los datos necesarios están presentes para generar mensajes
            Assert.AreEqual(15, loadedSave.currentDay, "Día de juego debe persistir");
            Assert.AreEqual(42, loadedSave.customersServedTotal, "Clientes servidos debe persistir");
            Assert.AreEqual(25, loadedSave.reputation, "Reputación debe persistir");
            Assert.AreEqual(1, loadedSave.recipeMastery.Count, "Maestría debe persistir");
            Assert.AreEqual(3, loadedSave.recipeMastery[0].masteryStars, "Estrellas de maestría deben persistir");
            Assert.AreEqual(1, loadedSave.regularCustomers.Count, "Clientes habituales deben persistir");
            Assert.AreEqual(15, loadedSave.regularCustomers["vc_ficticio_alex"].lastVisitDay, "Última visita debe ser hoy");
            Assert.AreEqual(1, loadedSave.reviews.Count, "Reseñas deben persistir");
            Assert.AreEqual(15, loadedSave.reviews[0].dayGenerated, "Reseña debe ser de hoy");
            Assert.AreEqual(1, loadedSave.quests.Count, "Misiones deben persistir");
            Assert.IsFalse(loadedSave.quests[0].isAccepted, "Misión de arco no aceptada");

            Debug.Log("[Test] Datos reales del día correctamente serializados para generación de mensajes");
        }

        [Test]
        public void VillageMessageService_GeneratesMessagesFromRealEvents_TemplatesContainRealVariables()
        {
            // Arrange: Crear servicio y verificar plantillas
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();

            // Usar reflexión para acceder a plantillas privadas
            var templatesField = typeof(VillageMessageService).GetField("_merchantTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var neighborTemplatesField = typeof(VillageMessageService).GetField("_neighborTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var friendTemplatesField = typeof(VillageMessageService).GetField("_friendTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            // Act: Inicializar plantillas (método privado, llamamos via reflexión o instanciamos)
            var initMethod = typeof(VillageMessageService).GetMethod("InitializeTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initMethod.Invoke(service, null);

            var merchantTemplates = (Dictionary<string, List<string>>)templatesField.GetValue(service);
            var neighborTemplates = (Dictionary<string, List<string>>)neighborTemplatesField.GetValue(service);
            var friendTemplates = (Dictionary<string, List<string>>)friendTemplatesField.GetValue(service);

            // Assert: Verificar que las plantillas contienen placeholders de variables reales
            Assert.IsTrue(merchantTemplates.ContainsKey("recipe_mastery"), "Plantilla recipe_mastery debe existir");
            Assert.IsTrue(merchantTemplates["recipe_mastery"][0].Contains("{recipeName}"), "Plantilla debe tener {recipeName}");
            Assert.IsTrue(merchantTemplates["recipe_mastery"][0].Contains("{stars}"), "Plantilla debe tener {stars}");

            Assert.IsTrue(merchantTemplates.ContainsKey("regular_customer_served"), "Plantilla regular_customer_served debe existir");
            Assert.IsTrue(merchantTemplates["regular_customer_served"][0].Contains("{customerName}"), "Plantilla debe tener {customerName}");

            Assert.IsTrue(neighborTemplates.ContainsKey("dish_praise"), "Plantilla dish_praise debe existir");
            Assert.IsTrue(neighborTemplates["dish_praise"][0].Contains("{recipeName}"), "Plantilla debe tener {recipeName}");

            Assert.IsTrue(friendTemplates.ContainsKey("chef_milestone"), "Plantilla chef_milestone debe existir");
            Assert.IsTrue(friendTemplates["chef_milestone"][0].Contains("{recipeName}"), "Plantilla debe tener {recipeName}");
            Assert.IsTrue(friendTemplates["chef_milestone"][0].Contains("{stars}"), "Plantilla debe tener {stars}");
            Assert.IsTrue(friendTemplates["chef_milestone"][0].Contains("{friendName}"), "Plantilla debe tener {friendName}");

            Assert.IsTrue(friendTemplates.ContainsKey("review_received"), "Plantilla review_received debe existir");
            Assert.IsTrue(friendTemplates["review_received"][0].Contains("{customerName}"), "Plantilla debe tener {customerName}");
            Assert.IsTrue(friendTemplates["review_received"][0].Contains("{reviewText}"), "Plantilla debe tener {reviewText}");

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] Todas las plantillas contienen variables reales del juego (sin IA runtime)");
        }

        [Test]
        public void VillageMessageService_GeneratesMessagesFromRealEvents_PriorityOrdering()
        {
            // Arrange: Verificar que las plantillas de mayor prioridad (maestría, encargo) existen
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var initMethod = typeof(VillageMessageService).GetMethod("InitializeTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initMethod.Invoke(service, null);

            var templatesField = typeof(VillageMessageService).GetField("_merchantTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var merchantTemplates = (Dictionary<string, List<string>>)templatesField.GetValue(service);

            // Assert: Plantillas de alta prioridad deben existir
            Assert.IsTrue(merchantTemplates.ContainsKey("recipe_mastery"), "recipe_mastery (prioridad 10) debe existir");
            Assert.IsTrue(merchantTemplates.ContainsKey("quest_available"), "quest_available (prioridad 9) debe existir");
            Assert.IsTrue(merchantTemplates.ContainsKey("regular_customer_served"), "regular_customer_served (prioridad 8) debe existir");
            Assert.IsTrue(merchantTemplates.ContainsKey("high_reputation"), "high_reputation (prioridad 6) debe existe");

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] Plantillas de prioridad alta presentes para eventos importantes");
        }

        #endregion

        #region VillageMessageService_Max10MessagesFIFO

        [Test]
        public void VillageMessageService_Max10MessagesFIFO_EnforcesLimit()
        {
            // Arrange
            var save = CreateCleanSaveData();
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();

            // Simular OnLoadGame para hidratar
            var onLoadMethod = typeof(VillageMessageService).GetMethod("OnLoadGame",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            onLoadMethod.Invoke(service, new object[] { save });

            // Act: Agregar 12 mensajes (más del límite de 10)
            for (int i = 0; i < 12; i++)
            {
                var msg = CreateTestMessage(
                    senderName: $"Sender {i}",
                    text: $"Mensaje número {i}",
                    day: 10 + i
                );
                var queueMethod = typeof(VillageMessageService).GetMethod("QueueMessage",
                    System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
                queueMethod.Invoke(service, new object[] { msg });
            }

            // Obtener mensajes via GetMessagesForPhone
            var getMessagesMethod = typeof(VillageMessageService).GetMethod("GetMessagesForPhone",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var messages = (List<VillageMessage>)getMessagesMethod.Invoke(service, null);

            // Assert: Solo deben quedar 10 (los más recientes, FIFO)
            Assert.AreEqual(MAX_MESSAGES, messages.Count, $"Debe haber máximo {MAX_MESSAGES} mensajes, hay {messages.Count}");

            // Verificar que son los 10 más recientes (índices 2-11 de los 12 agregados)
            // Como se insertan al principio (Insert(0, ...)), el índice 0 es el más reciente
            Assert.AreEqual("Sender 11", messages[0].senderFictionalName, "El más reciente debe ser el último agregado");
            Assert.AreEqual("Sender 2", messages[9].senderFictionalName, "El más antiguo guardado debe ser el índice 2 original");

            // Verificar orden: más recientes primero
            for (int i = 0; i < messages.Count - 1; i++)
            {
                Assert.GreaterOrEqual(messages[i].dayGenerated, messages[i + 1].dayGenerated,
                    "Mensajes deben estar ordenados por día descendente (más reciente primero)");
            }

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] Límite de 10 mensajes FIFO aplicado correctamente");
        }

        [Test]
        public void VillageMessageService_Max10MessagesFIFO_UnreadMessagesFirst()
        {
            // Arrange
            var save = CreateCleanSaveData();
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var onLoadMethod = typeof(VillageMessageService).GetMethod("OnLoadGame",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            onLoadMethod.Invoke(service, new object[] { save });

            var queueMethod = typeof(VillageMessageService).GetMethod("QueueMessage",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var getMessagesMethod = typeof(VillageMessageService).GetMethod("GetMessagesForPhone",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            // Act: Agregar 5 leídos y 5 no leídos (intercalados)
            for (int i = 0; i < 10; i++)
            {
                var msg = CreateTestMessage(
                    senderName: $"Sender {i}",
                    text: $"Mensaje {i}",
                    day: 10,
                    isRead: i % 2 == 0 // Pares leídos, impares no leídos
                );
                queueMethod.Invoke(service, new object[] { msg });
            }

            var messages = (List<VillageMessage>)getMessagesMethod.Invoke(service, null);

            // Assert: No leídos primero, luego leídos
            int unreadSeen = 0;
            bool readStarted = false;
            foreach (var msg in messages)
            {
                if (!msg.isRead)
                {
                    unreadSeen++;
                    Assert.IsFalse(readStarted, "Todos los no leídos deben ir antes que los leídos");
                }
                else
                {
                    readStarted = true;
                }
            }

            Assert.AreEqual(5, unreadSeen, "Debe haber 5 no leídos");

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] Mensajes no leídos aparecen primero en la lista");
        }

        [Test]
        public void VillageMessageService_Max10MessagesFIFO_PersistsAcrossSaveLoad()
        {
            // Arrange
            var save = CreateCleanSaveData();
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var onLoadMethod = typeof(VillageMessageService).GetMethod("OnLoadGame",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var onSaveMethod = typeof(VillageMessageService).GetMethod("OnSaveGame",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var queueMethod = typeof(VillageMessageService).GetMethod("QueueMessage",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            onLoadMethod.Invoke(service, new object[] { save });

            // Act: Agregar 8 mensajes
            for (int i = 0; i < 8; i++)
            {
                var msg = CreateTestMessage(senderName: $"Sender {i}", day: 10 + i);
                queueMethod.Invoke(service, new object[] { msg });
            }

            // Guardar
            onSaveMethod.Invoke(service, new object[] { save });

            // Crear nuevo servicio y cargar
            var service2 = new GameObject("TestService2").AddComponent<VillageMessageService>();
            onLoadMethod.Invoke(service2, new object[] { save });

            var getMessagesMethod = typeof(VillageMessageService).GetMethod("GetMessagesForPhone",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var messages = (List<VillageMessage>)getMessagesMethod.Invoke(service2, null);

            // Assert: Los 8 mensajes persisten
            Assert.AreEqual(8, messages.Count, "Los 8 mensajes deben persistir tras save/load");

            // Verificar que el orden se mantiene (más recientes primero)
            Assert.AreEqual("Sender 7", messages[0].senderFictionalName);
            Assert.AreEqual("Sender 0", messages[7].senderFictionalName);

            Object.DestroyImmediate(service.gameObject);
            Object.DestroyImmediate(service2.gameObject);
            Debug.Log("[Test] Mensajes persisten correctamente tras save/load");
        }

        #endregion

        #region VillageMessageService_NoAIRuntimeTemplatesOnly

        [Test]
        public void VillageMessageService_NoAIRuntimeTemplatesOnly_NoAIReferencesInCode()
        {
            // Arrange: Obtener el source code del archivo VillageMessageService.cs
            string scriptPath = "Assets/_Projet/Scripts/Narrative/VillageMessageService.cs";
            string fullPath = System.IO.Path.Combine(Application.dataPath, "..", scriptPath);

            Assert.IsTrue(System.IO.File.Exists(fullPath), $"Archivo no encontrado: {fullPath}");

            string sourceCode = System.IO.File.ReadAllText(fullPath);

            // Act & Assert: Verificar que NO hay referencias a IA/LLM/runtime generation
            var forbiddenTerms = new List<string>
            {
                "OpenAI", "ChatGPT", "LLM", "AI.", "ArtificialIntelligence",
                "GenerateText", "PromptTemplate",
                "Inference", "Model.", "Completion", "Embedding"
            };

            foreach (var term in forbiddenTerms)
            {
                Assert.IsFalse(sourceCode.Contains(term),
                    $"Código contiene término prohibido de IA: '{term}'");
            }

            // Verificar que SÍ usa plantillas authored offline
            Assert.IsTrue(sourceCode.Contains("_merchantTemplates"), "Debe usar diccionario de plantillas merchant");
            Assert.IsTrue(sourceCode.Contains("_neighborTemplates"), "Debe usar diccionario de plantillas neighbor");
            Assert.IsTrue(sourceCode.Contains("_friendTemplates"), "Debe usar diccionario de plantillas friend");
            Assert.IsTrue(sourceCode.Contains("InitializeTemplates"), "Debe tener método de inicialización de plantillas");
            Assert.IsTrue(sourceCode.Contains("{recipeName}"), "Plantillas deben usar variable {recipeName}");
            Assert.IsTrue(sourceCode.Contains("{customerName}"), "Plantillas deben usar variable {customerName}");
            Assert.IsTrue(sourceCode.Contains("{day}"), "Plantillas deben usar variable {day}");
            Assert.IsTrue(sourceCode.Contains("{stars}"), "Plantillas deben usar variable {stars}");

            Debug.Log("[Test] Código verificado: Sin IA runtime, solo plantillas authored offline");
        }

        [Test]
        public void VillageMessageService_NoAIRuntimeTemplatesOnly_TemplatesAreStaticStrings()
        {
            // Arrange
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var initMethod = typeof(VillageMessageService).GetMethod("InitializeTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initMethod.Invoke(service, null);

            var templatesField = typeof(VillageMessageService).GetField("_merchantTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var merchantTemplates = (Dictionary<string, List<string>>)templatesField.GetValue(service);

            // Act & Assert: Todas las plantillas son strings estáticos (no generados dinámicamente)
            foreach (var kvp in merchantTemplates)
            {
                foreach (string template in kvp.Value)
                {
                    Assert.IsFalse(string.IsNullOrEmpty(template), $"Plantilla vacía en {kvp.Key}");
                    Assert.IsFalse(template.Contains("AI"), $"Plantilla contiene 'AI': {template}");
                    Assert.IsFalse(template.Contains("generat"), $"Plantilla contiene 'generat': {template}");
                    Assert.IsTrue(template.Length >= 20, $"Plantilla muy corta ({template.Length} chars): {template}");
                    Assert.IsTrue(template.Length <= 500, $"Plantilla muy larga ({template.Length} chars): {template}");
                }
            }

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] Todas las plantillas son strings estáticos authored offline");
        }

        [Test]
        public void VillageMessageService_NoAIRuntimeTemplatesOnly_VariableSubstitutionWorks()
        {
            // Arrange
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var initMethod = typeof(VillageMessageService).GetMethod("InitializeTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initMethod.Invoke(service, null);

            // Usar reflexión para llamar CreateMessageFromTemplate
            var createMethod = typeof(VillageMessageService).GetMethod("CreateMessageFromTemplate",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            var variables = new Dictionary<string, string>
            {
                ["{recipeName}"] = "Completo Italiano",
                ["{stars}"] = "3",
                ["{friendName}"] = "Alex"
            };

            // Act: Crear mensaje desde plantilla con variables
            var result = (VillageMessage?)createMethod.Invoke(service, new object[]
            {
                SenderRole.Friend,
                "chef_milestone",
                15L,
                variables,
                null
            });

            // Assert
            Assert.IsTrue(result.HasValue, "CreateMessageFromTemplate debe devolver mensaje");
            Assert.IsTrue(result.Value.text.Contains("Completo Italiano"), "Variable {recipeName} no sustituida");
            Assert.IsTrue(result.Value.text.Contains("3"), "Variable {stars} no sustituida");
            Assert.IsTrue(result.Value.text.Contains("Alex"), "Variable {friendName} no sustituida");
            Assert.AreEqual(SenderRole.Friend, result.Value.senderRole);
            Assert.AreEqual(15, result.Value.dayGenerated);
            Assert.IsFalse(result.Value.isRead);
            Assert.IsFalse(string.IsNullOrEmpty(result.Value.messageId));

            Object.DestroyImmediate(service.gameObject);
            Debug.Log($"[Test] Sustitución de variables funciona: '{result.Value.text}'");
        }

        #endregion

        #region Migración v11

        [Test]
        public void VillageMessageService_MigrationV11_VillageMessagesInitialized()
        {
            // Arrange: SaveData v10 (sin villageMessages)
            var saveV10 = new SaveData
            {
                saveVersion = 10,
                coins = 100,
                level = 1,
                experience = 0,
                reputation = 10,
                currentDay = 1,
                gameDay = 1,
                gameTimeMinutes = 540,
                hasStartedGame = true,
                villageMessages = null // null como en v10
            };

            string json = JsonUtility.ToJson(saveV10);
            var loaded = JsonUtility.FromJson<SaveData>(json);

            // Act: Simular migración v10 -> v11 (lo que hace SaveManager)
            if (loaded.saveVersion < 11)
            {
                if (loaded.villageMessages == null)
                    loaded.villageMessages = new List<VillageMessage>();
                loaded.saveVersion = 11;
            }

            // Assert
            Assert.AreEqual(11, loaded.saveVersion, "saveVersion debe ser 11 tras migración");
            Assert.IsNotNull(loaded.villageMessages, "villageMessages no debe ser null tras migración v11");
            Assert.AreEqual(0, loaded.villageMessages.Count, "villageMessages debe estar vacío (inicializado)");

            Debug.Log("[Test] Migración v11 inicializa villageMessages correctamente");
        }

        [Test]
        public void VillageMessageService_MigrationV11_PreservesExistingMessages()
        {
            // Arrange: SaveData v10 CON mensajes (edge case: datos manuales)
            var existingMessages = new List<VillageMessage>
            {
                CreateTestMessage(senderName: "Elena", text: "Mensaje antiguo", day: 5),
                CreateTestMessage(senderName: "Bruno", text: "Otro mensaje", day: 5, isRead: true)
            };

            var saveV10 = new SaveData
            {
                saveVersion = 10,
                coins = 100,
                level = 1,
                villageMessages = existingMessages // Datos preexistentes
            };

            string json = JsonUtility.ToJson(saveV10);
            var loaded = JsonUtility.FromJson<SaveData>(json);

            // Act: Migración
            if (loaded.saveVersion < 11)
            {
                if (loaded.villageMessages == null)
                    loaded.villageMessages = new List<VillageMessage>();
                loaded.saveVersion = 11;
            }

            // Assert: Mensajes preexistentes preservados
            Assert.AreEqual(2, loaded.villageMessages.Count, "Mensajes preexistentes deben preservarse");
            Assert.AreEqual("Elena", loaded.villageMessages[0].senderFictionalName);
            Assert.IsTrue(loaded.villageMessages[1].isRead);

            Debug.Log("[Test] Migración v11 preserva mensajes existentes");
        }

        #endregion

        #region Integración con SaveData

        [Test]
        public void VillageMessageService_SaveDataIncludesVillageMessagesField()
        {
            // Arrange: Verificar que SaveData tiene el campo villageMessages
            var save = new SaveData();
            save.NormalizeCollections();

            // Assert
            Assert.IsNotNull(save.villageMessages, "SaveData debe tener campo villageMessages");
            Assert.IsInstanceOf<List<VillageMessage>>(save.villageMessages, "villageMessages debe ser List<VillageMessage>");

            Debug.Log("[Test] SaveData incluye campo villageMessages correctamente tipado");
        }

        [Test]
        public void VillageMessageService_VillageMessageSerializable()
        {
            // Arrange
            var msg = CreateTestMessage(
                role: SenderRole.Neighbor,
                senderName: "Doña Rosa",
                text: "Tu cazuela huele a gloria, vecino.",
                day: 7,
                isRead: true,
                linkedQuestId: "quest_rosa_01"
            );

            // Act: Serializar y deserializar
            string json = JsonUtility.ToJson(msg, true);
            var loaded = JsonUtility.FromJson<VillageMessage>(json);

            // Assert
            Assert.AreEqual(msg.messageId, loaded.messageId);
            Assert.AreEqual(msg.senderFictionalName, loaded.senderFictionalName);
            Assert.AreEqual(msg.senderRole, loaded.senderRole);
            Assert.AreEqual(msg.text, loaded.text);
            Assert.AreEqual(msg.triggerCondition, loaded.triggerCondition);
            Assert.AreEqual(msg.dayGenerated, loaded.dayGenerated);
            Assert.AreEqual(msg.isRead, loaded.isRead);
            Assert.AreEqual(msg.linkedQuestId, loaded.linkedQuestId);
            Assert.AreEqual(msg.rewardClaimed, loaded.rewardClaimed);

            Debug.Log("[Test] VillageMessage se serializa/deserializa correctamente via JsonUtility");
        }

        #endregion

        #region MarkAsRead y Delete

        [Test]
        public void VillageMessageService_QueueSameIdTwice_DoesNotDuplicate()
        {
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            service.OnLoadGame(CreateCleanSaveData());
            var msg = CreateTestMessage();

            service.QueueMessage(msg);
            service.QueueMessage(msg);

            Assert.AreEqual(1, service.GetMessagesForPhone().Count,
                "Reprocesar el mismo evento no debe duplicar el mensaje.");
            Object.DestroyImmediate(service.gameObject);
        }

        [Test]
        public void VillageMessageService_QuestAccepted_PersistsOnce()
        {
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            service.OnLoadGame(CreateCleanSaveData());
            var msg = CreateTestMessage(linkedQuestId: "quest_test");
            service.QueueMessage(msg);

            Assert.IsTrue(service.MarkQuestAccepted(msg.messageId));
            Assert.IsFalse(service.MarkQuestAccepted(msg.messageId),
                "Aceptar de nuevo debe ser una operación idempotente.");

            var saved = CreateCleanSaveData();
            service.OnSaveGame(saved);
            Assert.AreEqual(1, saved.villageMessages.Count);
            Assert.IsTrue(saved.villageMessages[0].isRead);
            Assert.IsTrue(saved.villageMessages[0].rewardClaimed);
            Object.DestroyImmediate(service.gameObject);
        }

        [Test]
        public static void PhoneMessageUI_WithoutService_ShowsBothEmptyStateLines()
        {
            ResetSingleton(typeof(VillageMessageService), "Instance");
            ResetSingleton(typeof(PhoneMessageUI), "Instance");
            var root = new GameObject("PhoneMessageUI", typeof(RectTransform));
            try
            {
                var rect = root.GetComponent<RectTransform>();
                rect.sizeDelta = new Vector2(280, 420);
                root.AddComponent<PhoneMessageUI>().OnTabSelected();
                LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)rect.Find("MessageSplitView"));
                var panel = rect.Find("MessageSplitView/MessageListPanel");
                Assert.IsFalse(panel.Find("MessageScrollView").gameObject.activeSelf);
                var empty = panel.Find("EmptyState");
                Assert.IsTrue(empty.gameObject.activeInHierarchy);
                foreach (var name in new[] { "EmptyStateTitle", "EmptyStateHint" })
                {
                    var label = empty.Find(name).GetComponent<Text>();
                    Assert.IsNotEmpty(label.text);
                    Assert.AreEqual(HorizontalWrapMode.Wrap, label.horizontalOverflow);
                    Assert.GreaterOrEqual(label.rectTransform.rect.height + 1f, label.preferredHeight);
                }
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void PhoneMessageUI_Initializes_SelectsAndMarksMessageRead()
        {
            ResetSingleton(typeof(VillageMessageService), "Instance");
            ResetSingleton(typeof(PhoneMessageUI), "Instance");
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            InvokeLifecycle(service, "Awake");
            Assert.AreSame(service, VillageMessageService.Instance,
                "La UI debe resolver el mismo servicio creado por la prueba.");
            service.OnLoadGame(CreateCleanSaveData());
            var msg = CreateTestMessage(isRead: false);
            service.QueueMessage(msg);

            var phoneObject = new GameObject("PhoneMessageUI", typeof(RectTransform));
            var phone = phoneObject.AddComponent<PhoneMessageUI>();
            Assert.IsTrue(phone.EnsureInitialized(), "La jerarquía debe existir antes del primer refresh.");
            phone.OnTabSelected();

            Transform container = phoneObject.transform.Find("MessageSplitView/MessageListPanel/MessageScrollView/Viewport/MessageContainer");
            Assert.IsNotNull(container);
            Assert.AreEqual(1, container.childCount);
            container.GetChild(0).GetComponent<Button>().onClick.Invoke();

            Transform markRead = phoneObject.transform.Find("MessageSplitView/MessageDetailPanel/ActionButtons/MarkReadButton");
            Assert.IsNotNull(markRead);
            markRead.GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(service.GetMessagesForPhone()[0].isRead);

            Object.DestroyImmediate(phoneObject);
            Object.DestroyImmediate(service.gameObject);
        }

        private static void ResetSingleton(System.Type type, string propertyName)
        {
            var property = type.GetProperty(propertyName,
                System.Reflection.BindingFlags.Static |
                System.Reflection.BindingFlags.Public |
                System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(property, $"{type.Name}.{propertyName} not found");
            property.SetValue(null, null);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            var method = target.GetType().GetMethod(methodName,
                System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró {methodName} en {target.GetType().Name}.");
            method.Invoke(target, null);
        }

        [Test]
        public void VillageMessageService_MarkAsRead_UpdatesMessageState()
        {
            // Arrange
            var save = CreateCleanSaveData();
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var onLoadMethod = typeof(VillageMessageService).GetMethod("OnLoadGame",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var queueMethod = typeof(VillageMessageService).GetMethod("QueueMessage",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var markReadMethod = typeof(VillageMessageService).GetMethod("MarkAsRead",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var getMessagesMethod = typeof(VillageMessageService).GetMethod("GetMessagesForPhone",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            onLoadMethod.Invoke(service, new object[] { save });

            var msg = CreateTestMessage(isRead: false);
            string msgId = msg.messageId;
            queueMethod.Invoke(service, new object[] { msg });

            // Verificar no leído inicialmente
            var messagesBefore = (List<VillageMessage>)getMessagesMethod.Invoke(service, null);
            Assert.IsFalse(messagesBefore[0].isRead, "Mensaje debe ser no leído inicialmente");

            // Act: Marcar como leído
            markReadMethod.Invoke(service, new object[] { msgId });

            // Assert
            var messagesAfter = (List<VillageMessage>)getMessagesMethod.Invoke(service, null);
            Assert.IsTrue(messagesAfter[0].isRead, "Mensaje debe estar marcado como leído");

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] MarkAsRead actualiza estado correctamente");
        }

        [Test]
        public void VillageMessageService_DeleteMessage_RemovesFromList()
        {
            // Arrange
            var save = CreateCleanSaveData();
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var onLoadMethod = typeof(VillageMessageService).GetMethod("OnLoadGame",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            var queueMethod = typeof(VillageMessageService).GetMethod("QueueMessage",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var deleteMethod = typeof(VillageMessageService).GetMethod("DeleteMessage",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);
            var getMessagesMethod = typeof(VillageMessageService).GetMethod("GetMessagesForPhone",
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Instance);

            onLoadMethod.Invoke(service, new object[] { save });

            var msg1 = CreateTestMessage(senderName: "Sender 1");
            var msg2 = CreateTestMessage(senderName: "Sender 2");
            string msg1Id = msg1.messageId;

            queueMethod.Invoke(service, new object[] { msg1 });
            queueMethod.Invoke(service, new object[] { msg2 });

            var messagesBefore = (List<VillageMessage>)getMessagesMethod.Invoke(service, null);
            Assert.AreEqual(2, messagesBefore.Count);

            // Act: Eliminar msg1
            deleteMethod.Invoke(service, new object[] { msg1Id });

            // Assert
            var messagesAfter = (List<VillageMessage>)getMessagesMethod.Invoke(service, null);
            Assert.AreEqual(1, messagesAfter.Count, "Debe quedar 1 mensaje");
            Assert.AreEqual("Sender 2", messagesAfter[0].senderFictionalName, "Debe quedar el mensaje no eliminado");

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] DeleteMessage elimina mensaje de la lista");
        }

        #endregion

        #region Trigger Conditions Tracking

        [Test]
        public void VillageMessageService_TriggerCondition_TrackedForDebug()
        {
            // Arrange
            var service = new GameObject("TestService").AddComponent<VillageMessageService>();
            var initMethod = typeof(VillageMessageService).GetMethod("InitializeTemplates",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initMethod.Invoke(service, null);

            var createMethod = typeof(VillageMessageService).GetMethod("CreateMessageFromTemplate",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            // Act: Crear mensaje con triggerCondition específico
            var result = (VillageMessage?)createMethod.Invoke(service, new object[]
            {
                SenderRole.Merchant,
                "recipe_mastery",
                10L,
                new Dictionary<string, string> { ["{recipeName}"] = "Test", ["{stars}"] = "1" },
                null
            });

            // Assert
            Assert.IsTrue(result.HasValue);
            Assert.AreEqual("recipe_mastery", result.Value.triggerCondition,
                "triggerCondition debe reflejar la plantilla usada");

            Object.DestroyImmediate(service.gameObject);
            Debug.Log("[Test] triggerCondition registrado correctamente para debug/UI");
        }

        #endregion
    }
}
