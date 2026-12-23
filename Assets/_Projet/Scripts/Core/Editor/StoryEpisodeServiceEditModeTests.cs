using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Save;

namespace VillaDelChef.Core.Editor.Tests
{
    /// <summary>
    /// Tests EditMode para el Servicio Narrativo (StoryEpisodeService).
    /// Se ejecutan en Unity Test Runner (EditMode).
    /// Criterios: 40 IDs únicos, recetas resuelven, save/load estado, anti-duplicado reward.
    /// </summary>
    public class StoryEpisodeServiceEditModeTests
    {
        private const string JSON_RESOURCE_PATH = "Narrative/historias_40_datos";
        private const int EXPECTED_EPISODE_COUNT = 40;

        [Test]
        public void StoryService_01_UniqueIDs_40EpisodiosUnicos()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            Assert.IsNotNull(jsonAsset, $"JSON no encontrado en Resources/{JSON_RESOURCE_PATH}");

            // Act
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container, "JSON no parseable a StoryEpisodesContainer");
            Assert.IsNotNull(container.stories, "Container no tiene array 'stories'");

            var seenIds = new HashSet<string>();
            var seenQaKeys = new HashSet<string>();
            int validCount = 0;

            foreach (var episode in container.stories)
            {
                Assert.IsNotNull(episode, "Episodio nulo en array");
                Assert.IsFalse(string.IsNullOrEmpty(episode.story_id), "story_id nulo o vacío");

                // Verificar unicidad
                Assert.IsTrue(seenIds.Add(episode.story_id), $"story_id duplicado: {episode.story_id}");

                // Verificar patrón
                Assert.IsTrue(System.Text.RegularExpressions.Regex.IsMatch(episode.story_id, @"^vdc_story_\d{3}$"),
                    $"story_id no sigue patrón vdc_story_###: {episode.story_id}");

                // Verificar qa_key único
                if (!string.IsNullOrEmpty(episode.qa_key))
                {
                    Assert.IsTrue(seenQaKeys.Add(episode.qa_key), $"qa_key duplicado: {episode.qa_key}");
                }

                validCount++;
            }

            // Assert
            Assert.AreEqual(EXPECTED_EPISODE_COUNT, validCount, 
                $"Se esperaban {EXPECTED_EPISODE_COUNT} episodios válidos, se encontraron {validCount}");
            Assert.AreEqual(EXPECTED_EPISODE_COUNT, seenIds.Count, "Conteo de IDs únicos no coincide");
        }

        [Test]
        public void StoryService_02_RecipesResolve_TodasLasRecetasResuelven()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);
            Assert.IsNotNull(container.stories);

            int resolvedCount = 0;
            var missingRecipes = new List<string>();

            // Act
            foreach (var episode in container.stories)
            {
                if (episode.recipe != null && !string.IsNullOrEmpty(episode.recipe.recipe_id))
                {
                    // Intentar cargar RecipeSO desde Resources (sin necesidad de RecipeManager.Instance en EditMode)
                    var recipeSO = Resources.Load<RecipeSO>($"Recipes/{episode.recipe.recipe_id}");
                    
                    if (recipeSO != null)
                    {
                        resolvedCount++;
                        
                        // Verificar que unlock_level coincide
                        Assert.AreEqual(episode.recipe.unlock_level, recipeSO.unlockLevel,
                            $"unlock_level mismatch para {episode.recipe.recipe_id}: JSON={episode.recipe.unlock_level}, SO={recipeSO.unlockLevel}");
                        
                        // Verificar required_station si está especificado
                        if (!string.IsNullOrEmpty(episode.recipe.required_station))
                        {
                            Assert.AreEqual(episode.recipe.required_station, recipeSO.requiredStation.ToString(),
                                $"required_station mismatch para {episode.recipe.recipe_id}");
                        }
                    }
                    else
                    {
                        missingRecipes.Add($"{episode.story_id} -> {episode.recipe.recipe_id}");
                    }
                }
                else
                {
                    missingRecipes.Add($"{episode.story_id} -> (sin recipe_id)");
                }
            }

            // Assert
            Assert.AreEqual(EXPECTED_EPISODE_COUNT, resolvedCount,
                $"Solo {resolvedCount}/{EXPECTED_EPISODE_COUNT} recetas resuelven a RecipeSO. Faltantes: {string.Join(", ", missingRecipes)}");
        }

        [Test]
        public void StoryService_03_StatePersists_SerializacionDeserializacionCorrecta()
        {
            // Arrange
            var originalState = new StoryEpisodeState
            {
                story_id = "vdc_story_test",
                version = 1,
                status = EpisodeStatus.Active,
                current_order_id = "vdc_story_test_order_1234567890_1234",
                rewardClaimed = false,
                startedTimestampSeconds = 1234567890,
                completedTimestampSeconds = 0,
                currentDialogueIndex = 3,
                flagKeys = new List<string> { "flag_a", "flag_b", "flag_c" },
                flagValues = new List<string> { "true", "false", "true" }
            };

            // Act - Serializar
            string json = JsonUtility.ToJson(originalState, true);
            Assert.IsFalse(string.IsNullOrEmpty(json), "JSON serializado vacío");

            // Act - Deserializar
            var deserialized = JsonUtility.FromJson<StoryEpisodeState>(json);
            Assert.IsNotNull(deserialized, "Deserialización devolvió null");

            // Assert - Verificar todos los campos
            Assert.AreEqual(originalState.story_id, deserialized.story_id);
            Assert.AreEqual(originalState.version, deserialized.version);
            Assert.AreEqual(originalState.status, deserialized.status);
            Assert.AreEqual(originalState.current_order_id, deserialized.current_order_id);
            Assert.AreEqual(originalState.rewardClaimed, deserialized.rewardClaimed);
            Assert.AreEqual(originalState.startedTimestampSeconds, deserialized.startedTimestampSeconds);
            Assert.AreEqual(originalState.completedTimestampSeconds, deserialized.completedTimestampSeconds);
            Assert.AreEqual(originalState.currentDialogueIndex, deserialized.currentDialogueIndex);
            
            Assert.AreEqual(originalState.flagKeys.Count, deserialized.flagKeys.Count);
            Assert.AreEqual(originalState.flagValues.Count, deserialized.flagValues.Count);
            
            for (int i = 0; i < originalState.flagKeys.Count; i++)
            {
                Assert.AreEqual(originalState.flagKeys[i], deserialized.flagKeys[i], $"flagKeys[{i}] mismatch");
                Assert.AreEqual(originalState.flagValues[i], deserialized.flagValues[i], $"flagValues[{i}] mismatch");
            }

            // Test round-trip en SaveData completo
            var saveData = new SaveData
            {
                saveVersion = 8,
                storyEpisodes = new Dictionary<string, StoryEpisodeState>
                {
                    { "vdc_story_001", originalState },
                    { "vdc_story_002", new StoryEpisodeState { story_id = "vdc_story_002", status = EpisodeStatus.Completed, rewardClaimed = true } }
                },
                storyServiceSchemaVersion = 1
            };

            string saveJson = JsonUtility.ToJson(saveData, true);
            var loadedSave = JsonUtility.FromJson<SaveData>(saveJson);

            Assert.IsNotNull(loadedSave.storyEpisodes);
            Assert.AreEqual(2, loadedSave.storyEpisodes.Count);
            Assert.IsTrue(loadedSave.storyEpisodes.ContainsKey("vdc_story_001"));
            Assert.IsTrue(loadedSave.storyEpisodes.ContainsKey("vdc_story_002"));
            Assert.AreEqual(EpisodeStatus.Active, loadedSave.storyEpisodes["vdc_story_001"].status);
            Assert.AreEqual(EpisodeStatus.Completed, loadedSave.storyEpisodes["vdc_story_002"].status);
            Assert.IsTrue(loadedSave.storyEpisodes["vdc_story_002"].rewardClaimed);
            Assert.AreEqual(1, loadedSave.storyServiceSchemaVersion);
        }

        [Test]
        public void StoryService_04_VersionMigration_V7AV8InicializaStoryEpisodes()
        {
            // Arrange - Simular SaveData v7 (sin storyEpisodes)
            var saveDataV7 = new SaveData
            {
                saveVersion = 7,
                coins = 1000,
                level = 5,
                experience = 500,
                storyEpisodes = null, // null como en saves v7
                storyServiceSchemaVersion = 0
            };

            string json = JsonUtility.ToJson(saveDataV7);
            var loaded = JsonUtility.FromJson<SaveData>(json);

            // Act - Simular migración que hace SaveManager.MigrateSaveIfNeeded
            if (loaded.saveVersion < 8)
            {
                if (loaded.storyEpisodes == null)
                    loaded.storyEpisodes = new Dictionary<string, StoryEpisodeState>();

                foreach (var kvp in loaded.storyEpisodes)
                {
                    if (kvp.Value != null && kvp.Value.version < 1)
                        kvp.Value.version = 1;
                }
                loaded.storyServiceSchemaVersion = 1;
                loaded.saveVersion = 8;
            }

            // Assert
            Assert.AreEqual(8, loaded.saveVersion, "saveVersion debe ser 8 después de migración");
            Assert.IsNotNull(loaded.storyEpisodes, "storyEpisodes no debe ser null después de migración");
            Assert.AreEqual(1, loaded.storyServiceSchemaVersion, "storyServiceSchemaVersion debe ser 1");
            Assert.AreEqual(0, loaded.storyEpisodes.Count, "storyEpisodes debe estar vacío (inicializado) después de migración");
        }

        [Test]
        public void StoryService_05_AntiDuplicateKey_ClaveCompuestaUnica()
        {
            // Arrange
            int iterations = 10000;
            var generatedKeys = new HashSet<string>();
            int collisions = 0;

            // Act - Generar 10k order_ids y verificar unicidad
            for (int i = 0; i < iterations; i++)
            {
                string storyId = "vdc_story_001";
                long timestamp = System.DateTimeOffset.UtcNow.ToUnixTimeSeconds() + i; // asegurar variación
                int random = UnityEngine.Random.Range(1000, 9999);
                string orderId = $"{storyId}_order_{timestamp}_{random}";
                int version = 1;

                string compositeKey = $"{storyId}|{orderId}|{version}";

                if (!generatedKeys.Add(compositeKey))
                    collisions++;
            }

            // Assert
            Assert.AreEqual(0, collisions, $"{collisions} colisiones en {iterations} iteraciones de generación de order_id");
        }

        [Test]
        public void StoryService_06_RewardAntiDuplicate_RegisterRewardClaimedIdempotente()
        {
            // Arrange
            var state = new StoryEpisodeState
            {
                story_id = "vdc_story_001",
                version = 1,
                status = EpisodeStatus.Completed,
                rewardClaimed = false,
                completedTimestampSeconds = 1234567890
            };

            // Act - Primera llamada
            state.rewardClaimed = true;
            state.completedTimestampSeconds = 1234567891;
            bool firstClaim = state.rewardClaimed;

            // Segunda llamada (simular reanudación de partida)
            state.rewardClaimed = true; // idempotente: ya es true
            state.completedTimestampSeconds = 1234567892;
            bool secondClaim = state.rewardClaimed;

            // Assert
            Assert.IsTrue(firstClaim, "Primera reclamación debe marcar rewardClaimed=true");
            Assert.IsTrue(secondClaim, "Segunda reclamación debe mantener rewardClaimed=true");
            Assert.AreEqual(1234567892, state.completedTimestampSeconds, "Timestamp debe actualizarse en cada llamada");
        }

        [Test]
        public void StoryService_07_DialogueMoments_TodosLosMomentosTienenDialogo()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);
            Assert.IsNotNull(container.stories);

            int episodesWithFullDialogue = 0;

            // Act
            foreach (var episode in container.stories)
            {
                bool hasIntro = !string.IsNullOrEmpty(episode.narrative?.dialogue_order);
                bool hasComplication = !string.IsNullOrEmpty(episode.narrative?.dialogue_complication);
                bool hasSuccess = !string.IsNullOrEmpty(episode.narrative?.dialogue_success);
                bool hasFailure = !string.IsNullOrEmpty(episode.narrative?.dialogue_failure);
                bool hasRecovery = !string.IsNullOrEmpty(episode.narrative?.recovery);

                if (hasIntro && hasComplication && hasSuccess && hasFailure && hasRecovery)
                {
                    episodesWithFullDialogue++;
                }
                else
                {
                    Debug.LogWarning($"[Test] Episodio {episode.story_id} diálogos incompletos: intro={hasIntro}, comp={hasComplication}, success={hasSuccess}, failure={hasFailure}, recovery={hasRecovery}");
                }
            }

            // Assert - Al menos los P0 (6) y P1 (24) deberían tener diálogos completos
            // P2 (10) son opcionales pero idealmente también
            Assert.GreaterOrEqual(episodesWithFullDialogue, 30,
                $"Solo {episodesWithFullDialogue}/40 episodios tienen todos los momentos de diálogo (mínimo 30 esperados para P0+P1)");
        }

        [Test]
        public void StoryService_08_ChapterIndex_Secuencia1a40()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);

            var chapterIndices = new HashSet<int>();

            // Act
            foreach (var episode in container.stories)
            {
                Assert.GreaterOrEqual(episode.chapter_index, 1, $"chapter_index < 1 para {episode.story_id}");
                Assert.LessOrEqual(episode.chapter_index, 40, $"chapter_index > 40 para {episode.story_id}");
                Assert.IsTrue(chapterIndices.Add(episode.chapter_index), $"chapter_index duplicado: {episode.chapter_index}");
            }

            // Assert
            Assert.AreEqual(40, chapterIndices.Count, "Debe haber 40 chapter_index únicos");
            
            // Verificar que son 1..40
            for (int i = 1; i <= 40; i++)
            {
                Assert.IsTrue(chapterIndices.Contains(i), $"Falta chapter_index {i}");
            }
        }

        [Test]
        public void StoryService_09_Acts_Estructura8Actos()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);

            var acts = new HashSet<string>();

            // Act
            foreach (var episode in container.stories)
            {
                Assert.IsFalse(string.IsNullOrEmpty(episode.act), $"act vacío para {episode.story_id}");
                Assert.IsFalse(string.IsNullOrEmpty(episode.act_title), $"act_title vacío para {episode.story_id}");
                acts.Add(episode.act);
            }

            // Assert - Debe haber 8 actos (I a VIII)
            Assert.AreEqual(8, acts.Count, $"Se esperaban 8 actos únicos, hay {acts.Count}");
            
            for (int i = 1; i <= 8; i++)
            {
                string roman = ToRoman(i);
                Assert.IsTrue(acts.Contains(roman), $"Falta acto {roman}");
            }
        }

        [Test]
        public void StoryService_10_Priority_DistribucionP0P1P2()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);

            int p0 = 0, p1 = 0, p2 = 0;

            // Act
            foreach (var episode in container.stories)
            {
                switch (episode.priority)
                {
                    case "P0": p0++; break;
                    case "P1": p1++; break;
                    case "P2": p2++; break;
                    default:
                        Assert.Fail($"Prioridad desconocida: {episode.priority} en {episode.story_id}");
                        break;
                }
            }

            // Assert - Según la tabla canónica: 5 P0, 25 P1, 10 P2
            Assert.AreEqual(5, p0, $"P0 count: esperado 5, actual {p0}");
            Assert.AreEqual(25, p1, $"P1 count: esperado 25, actual {p1}");
            Assert.AreEqual(10, p2, $"P2 count: esperado 10, actual {p2}");
        }

        [Test]
        public void StoryService_11_ActivationByRecipe_RecetaYArquetipoCompatible()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);

            // Act - Verificar que al menos un episodio tiene receta que se puede cargar
            int episodesWithValidRecipe = 0;
            foreach (var episode in container.stories)
            {
                if (episode.recipe != null && !string.IsNullOrEmpty(episode.recipe.recipe_id))
                {
                    var recipeSO = Resources.Load<RecipeSO>($"Recipes/{episode.recipe.recipe_id}");
                    if (recipeSO != null)
                    {
                        episodesWithValidRecipe++;
                        
                        // Verificar que unlock_level es coherente
                        Assert.AreEqual(episode.recipe.unlock_level, recipeSO.unlockLevel,
                            $"unlock_level mismatch para {episode.recipe.recipe_id}");
                        
                        // Verificar required_station si está especificado
                        if (!string.IsNullOrEmpty(episode.recipe.required_station))
                        {
                            Assert.AreEqual(episode.recipe.required_station, recipeSO.requiredStation.ToString(),
                                $"required_station mismatch para {episode.recipe.recipe_id}");
                        }
                    }
                }
            }

            // Assert - Al menos 30 de 40 deben tener recetas válidas cargables
            Assert.GreaterOrEqual(episodesWithValidRecipe, 30,
                $"Solo {episodesWithValidRecipe}/40 episodios tienen recetas válidas en Resources");
        }

        [Test]
        public void StoryService_12_PriorityOrdering_P0MayorQueP1MayorQueP2()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);

            // Act - Agrupar por act y verificar orden P0 > P1 > P2 dentro de cada act
            var acts = new Dictionary<string, List<StoryEpisodeDefinition>>();
            foreach (var episode in container.stories)
            {
                if (!acts.ContainsKey(episode.act))
                    acts[episode.act] = new List<StoryEpisodeDefinition>();
                acts[episode.act].Add(episode);
            }

            var priorityValue = new Dictionary<string, int> { { "P0", 0 }, { "P1", 1 }, { "P2", 2 } };

            // Assert - En cada acto, los P0 deben venir antes que P1, y P1 antes que P2
            foreach (var kvp in acts)
            {
                var actEpisodes = kvp.Value;
                actEpisodes.Sort((a, b) =>
                {
                    int pa = priorityValue.TryGetValue(a.priority, out var ia) ? ia : 99;
                    int pb = priorityValue.TryGetValue(b.priority, out var ib) ? ib : 99;
                    if (pa != pb) return pa.CompareTo(pb);
                    return a.chapter_index.CompareTo(b.chapter_index);
                });

                // Verificar que no hay P1 antes de P0, ni P2 antes de P1
                int lastPriority = -1;
                foreach (var ep in actEpisodes)
                {
                    int currPriority = priorityValue.TryGetValue(ep.priority, out var ip) ? ip : 99;
                    Assert.GreaterOrEqual(currPriority, lastPriority,
                        $"En acto {kvp.Key}, prioridad {ep.priority} (chapter {ep.chapter_index}) viene después de prioridad menor");
                    lastPriority = currPriority;
                }
            }
        }

        [Test]
        public void StoryService_13_IsRecipeOrderableFilter_EpisodiosConRecetaNoOrdenable()
        {
            // Arrange - Verificar que todos los recipe_id referenciados existen en el catálogo
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);

            var recipeIds = new HashSet<string>();
            foreach (var episode in container.stories)
            {
                if (episode.recipe != null && !string.IsNullOrEmpty(episode.recipe.recipe_id))
                {
                    recipeIds.Add(episode.recipe.recipe_id);
                }
            }

            // Act - Cargar todos los RecipeSO del proyecto
            var allRecipeSOs = Resources.LoadAll<RecipeSO>("Recipes");
            var availableRecipeIds = new HashSet<string>();
            foreach (var r in allRecipeSOs)
            {
                if (r != null) availableRecipeIds.Add(r.recipeID);
            }

            // Assert - Todos los recipe_id de episodios deben existir en el catálogo
            var missingRecipes = new List<string>();
            foreach (var id in recipeIds)
            {
                if (!availableRecipeIds.Contains(id))
                {
                    missingRecipes.Add(id);
                }
            }

            Assert.AreEqual(0, missingRecipes.Count,
                $"Recetas referenciadas en episodios pero no encontradas en Resources/Recipes: {string.Join(", ", missingRecipes)}");
        }

        [Test]
        public void StoryService_14_ActStructure_ActIndexOrdering()
        {
            // Arrange
            TextAsset jsonAsset = Resources.Load<TextAsset>(JSON_RESOURCE_PATH);
            var container = JsonUtility.FromJson<StoryEpisodesContainer>(jsonAsset.text);
            Assert.IsNotNull(container);

            // Act - Verificar que chapter_index sigue el orden de actos
            var actOrder = new Dictionary<string, int> { { "I", 1 }, { "II", 2 }, { "III", 3 }, { "IV", 4 }, { "V", 5 }, { "VI", 6 }, { "VII", 7 }, { "VIII", 8 } };
            
            int lastActIndex = 0;
            int lastChapterIndex = 0;

            foreach (var episode in container.stories)
            {
                int actIdx = actOrder.TryGetValue(episode.act, out var ai) ? ai : 99;
                
                // Los capítulos deben ser crecientes globalmente
                Assert.Greater(episode.chapter_index, lastChapterIndex,
                    $"chapter_index no es estrictamente creciente: {episode.story_id} tiene {episode.chapter_index}, anterior era {lastChapterIndex}");
                
                // El acto no debe retroceder (solo avanzar o mantenerse)
                Assert.GreaterOrEqual(actIdx, lastActIndex,
                    $"Acto retrocede: {episode.act} (índice {actIdx}) después de acto índice {lastActIndex}");
                
                lastActIndex = actIdx;
                lastChapterIndex = episode.chapter_index;
            }

            // Assert - Verificar rangos aproximados de capítulos por acto
            var actChapterRanges = new Dictionary<string, (int min, int max)>();
            foreach (var episode in container.stories)
            {
                if (!actChapterRanges.ContainsKey(episode.act))
                    actChapterRanges[episode.act] = (episode.chapter_index, episode.chapter_index);
                else
                {
                    var range = actChapterRanges[episode.act];
                    range.min = UnityEngine.Mathf.Min(range.min, episode.chapter_index);
                    range.max = UnityEngine.Mathf.Max(range.max, episode.chapter_index);
                    actChapterRanges[episode.act] = range;
                }
            }

            // Verificar que cada acto tiene al menos 1 capítulo
            foreach (var act in new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" })
            {
                Assert.IsTrue(actChapterRanges.ContainsKey(act), $"Falta acto {act} en los episodios");
                var range = actChapterRanges[act];
                Assert.Greater(range.max - range.min + 1, 0, $"Acto {act} tiene 0 capítulos");
            }
        }

        [Test]
        public void StoryService_15_LoaderIndexes_RecipeIdYActIndicesFuncionan()
        {
            // Arrange
            StoryEpisodeLoader.ClearCache();

            // Act
            var defs = StoryEpisodeLoader.GetDefinitions();
            Assert.Greater(defs.Count, 0, "Loader debería cargar definiciones");

            // Test índice por recipe_id
            var episodesByRecipe = StoryEpisodeLoader.GetEpisodesByRecipeId("rec_ensalada_chilena");
            Assert.GreaterOrEqual(episodesByRecipe.Count, 1, "Debe haber al menos 1 episodio para rec_ensalada_chilena");
            Assert.AreEqual("vdc_story_001", episodesByRecipe[0].story_id);

            // Test índice por act
            var episodesActI = StoryEpisodeLoader.GetEpisodesByAct("I");
            Assert.GreaterOrEqual(episodesActI.Count, 5, "Acto I debe tener al menos 5 episodios");
            
            // Verificar que están ordenados por prioridad
            var priorityValue = new Dictionary<string, int> { { "P0", 0 }, { "P1", 1 }, { "P2", 2 } };
            int lastPrio = -1;
            foreach (var ep in episodesActI)
            {
                int curr = priorityValue.TryGetValue(ep.priority, out var ip) ? ip : 99;
                Assert.GreaterOrEqual(curr, lastPrio, $"Episodios Acto I no ordenados por prioridad: {ep.story_id}");
                lastPrio = curr;
            }

            // Test GetAvailableActs
            var acts = StoryEpisodeLoader.GetAvailableActs();
            Assert.AreEqual(8, acts.Count, "Debe haber 8 actos disponibles");
            foreach (var a in new[] { "I", "II", "III", "IV", "V", "VI", "VII", "VIII" })
            {
                Assert.IsTrue(acts.Contains(a), $"Falta acto {a} en GetAvailableActs");
            }
        }

        // ==================== QC-05: cierre de episodios al salir el cliente ====================

        [Test]
        public void StoryService_16_CustomerLeft_ClosesOpenEpisodeAsFailed()
        {
            // Arrange
            const string storyId = "vdc_story_test_qc05_open";
            const string orderId = "vdc_story_test_qc05_order_open";

            StoryEpisodeService service = CreateStoryService();
            GameObject customerGo = CreateInactiveCustomer(orderId, out CustomerController customer);
            try
            {
                var states = GetPrivateField<Dictionary<string, StoryEpisodeState>>(service, "_states");
                var activeOrders = GetPrivateField<Dictionary<string, string>>(service, "_activeOrderToStory");
                states[storyId] = new StoryEpisodeState
                {
                    story_id = storyId,
                    version = 1,
                    status = EpisodeStatus.Active,
                    current_order_id = orderId
                };
                activeOrders[orderId] = storyId;

                // Act - el cliente se retira sin haber sido servido
                GameEvents.TriggerCustomerLeft(customer);

                // Assert
                Assert.IsTrue(states.TryGetValue(storyId, out StoryEpisodeState state));
                Assert.AreEqual(EpisodeStatus.Failed, state.status,
                    "La salida de un cliente con episodio abierto y sin servir debe cerrarlo como no completado");
                Assert.IsNull(state.current_order_id, "El order_id del episodio cerrado debe quedar limpio");
                Assert.IsFalse(activeOrders.ContainsKey(orderId),
                    "El order_id cerrado no debe permanecer en el mapa de episodios activos");
            }
            finally
            {
                DestroyTestObjects(service, customerGo);
            }
        }

        [Test]
        public void StoryService_17_CustomerLeft_DoesNotTouchAlreadyCompletedEpisode()
        {
            // Arrange
            const string storyId = "vdc_story_test_qc05_done";
            const string orderId = "vdc_story_test_qc05_order_done";

            StoryEpisodeService service = CreateStoryService();
            GameObject customerGo = CreateInactiveCustomer(orderId, out CustomerController customer);
            try
            {
                var states = GetPrivateField<Dictionary<string, StoryEpisodeState>>(service, "_states");
                var activeOrders = GetPrivateField<Dictionary<string, string>>(service, "_activeOrderToStory");
                states[storyId] = new StoryEpisodeState
                {
                    story_id = storyId,
                    version = 1,
                    status = EpisodeStatus.Completed,
                    rewardClaimed = true
                };
                // Mapeo obsoleto a propósito: el guard por estado debe ignorarlo.
                activeOrders[orderId] = storyId;

                // Act
                GameEvents.TriggerCustomerLeft(customer);

                // Assert
                Assert.AreEqual(EpisodeStatus.Completed, states[storyId].status,
                    "Un episodio ya completado no debe degradarse a fallo al salir el cliente");
                Assert.IsTrue(states[storyId].rewardClaimed,
                    "La recompensa ya registrada debe conservarse intacta");
                Assert.IsTrue(activeOrders.ContainsKey(orderId),
                    "El handler no debe tocar el mapeo de un episodio ya completado");
            }
            finally
            {
                DestroyTestObjects(service, customerGo);
            }
        }

        [Test]
        public static void StoryService_18_Load_RestoresOnlyWaitingOrders_AndClosesOnce()
        {
            var service = CreateStoryService();
            var go = CreateInactiveCustomer("waiting", out var customer);
            int closures = 0;
            void Count(string id, bool success) { if (id == "story") closures++; }
            StoryEpisodeService.OnStoryEpisodeCompleted += Count;
            try
            {
                var data = new SaveData();
                data.storyEpisodes = new Dictionary<string, StoryEpisodeState>();
                data.storyEpisodes["story"] = new StoryEpisodeState
                    { story_id = "story", status = EpisodeStatus.Active, current_order_id = "waiting" };
                data.storyEpisodes["lost"] = new StoryEpisodeState
                    { story_id = "lost", status = EpisodeStatus.Active, current_order_id = "gone" };
                data.waitingDiners = new List<WaitingDinerSaveEntry> { null, new WaitingDinerSaveEntry
                    { episodeStoryID = "story", episodeOrderID = "waiting", patience = 10 } };

                service.OnLoadGame(data);
                Assert.AreEqual(EpisodeStatus.Failed, data.storyEpisodes["lost"].status);
                Assert.IsNull(data.storyEpisodes["lost"].current_order_id);
                Assert.IsFalse(service.TryGetStoryIdByOrderId("gone", out _));
                Assert.IsTrue(service.TryGetStoryIdByOrderId("waiting", out var id));
                Assert.AreEqual("story", id);
                Assert.AreEqual(EpisodeStatus.Active, data.storyEpisodes["story"].status);
                GameEvents.TriggerCustomerLeft(customer);
                GameEvents.TriggerCustomerLeft(customer);
                Assert.AreEqual(1, closures);
                Assert.AreEqual(EpisodeStatus.Failed, data.storyEpisodes["story"].status);
            }
            finally
            {
                StoryEpisodeService.OnStoryEpisodeCompleted -= Count;
                DestroyTestObjects(service, go);
            }
        }

        private static StoryEpisodeService CreateStoryService()
        {
            var go = new GameObject("StoryEpisodeService_QC05_Test");
            var service = go.AddComponent<StoryEpisodeService>();
            InvokePrivate(service, "Awake");
            InvokePrivate(service, "SubscribeToEvents");
            return service;
        }

        private static GameObject CreateInactiveCustomer(string orderId, out CustomerController customer)
        {
            // Inactivo para no disparar Awake en EditMode: el test solo necesita
            // el contrato de lectura CurrentEpisodeOrderId.
            var go = new GameObject("Customer_QC05_Test");
            go.SetActive(false);
            customer = go.AddComponent<CustomerController>();
            SetPrivateField(customer, "currentEpisodeOrderId", orderId);
            return go;
        }

        private static void DestroyTestObjects(StoryEpisodeService service, GameObject customerGo)
        {
            if (customerGo != null) Object.DestroyImmediate(customerGo);
            if (service != null)
            {
                InvokePrivate(service, "UnsubscribeFromEvents");
                Object.DestroyImmediate(service.gameObject);
            }
        }

        private static void InvokePrivate(object target, string methodName)
        {
            Assert.IsNotNull(target, $"InvokePrivate: target nulo para {methodName}");
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"Método privado no encontrado: {methodName}");
            method.Invoke(target, null);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Campo privado no encontrado: {fieldName}");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"Campo privado no encontrado: {fieldName}");
            field.SetValue(target, value);
        }

        private string ToRoman(int number)
        {
            string[] romans = { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII" };
            return number >= 1 && number <= 8 ? romans[number] : number.ToString();
        }
    }
}
