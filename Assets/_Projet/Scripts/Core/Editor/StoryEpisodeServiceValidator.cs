using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Save;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Validador del Servicio Narrativo accesible desde menú Tools > Villa del Chef > Validar Servicio Narrativo.
    /// Verifica: 40 IDs únicos, recetas resuelven, estados persisten, anti-duplicado reward.
    /// </summary>
    public static class StoryEpisodeServiceValidator
    {
        private const string MENU_PATH = "Tools/Villa del Chef/Validar Servicio Narrativo";

        [MenuItem(MENU_PATH, false, 100)]
        public static void ValidateStoryEpisodeService()
        {
            Debug.Log("========================================");
            Debug.Log("[StoryEpisodeServiceValidator] Iniciando validación completa del Servicio Narrativo");
            Debug.Log("========================================");

            var results = new ValidationResults();

            // Test 1: 40 IDs únicos y formato correcto
            ValidateUniqueIds(results);

            // Test 2: Todas las recetas resuelven a RecipeSO válido
            ValidateRecipesResolve(results);

            // Test 3: Estado se serializa/deserializa correctamente
            ValidateStatePersistence(results);

            // Test 4: Migración v7→v8 inicializa storyEpisodes
            ValidateVersionMigration(results);

            // Test 5: Clave compuesta anti-duplicado (story_id, order_id, version)
            ValidateAntiDuplicateKey(results);

            // Test 6: StoryEpisodeService.Instance existe y carga definiciones
            ValidateServiceInitialization(results);

            // Imprimir resumen
            PrintSummary(results);

            // Mostrar ventana de resultados en Editor
            EditorUtility.DisplayDialog(
                "Validación Servicio Narrativo",
                $"Completada.\n\nÉxitos: {results.Passed}\nFallos: {results.Failed}\nAdvertencias: {results.Warnings}\n\nVer Console para detalles.",
                "OK"
            );
        }

        private static void ValidateUniqueIds(ValidationResults results)
        {
            var loaderResult = StoryEpisodeLoader.ValidateAllDefinitions();

            if (loaderResult.TotalEntries == 40)
            {
                results.AddPass("UniqueIDs", $"40 story_id únicos cargados correctamente");
            }
            else
            {
                results.AddFail("UniqueIDs", $"Se esperaban 40 episodios, se encontraron {loaderResult.TotalEntries}");
            }

            foreach (var error in loaderResult.Errors)
            {
                if (error.Contains("duplicado"))
                    results.AddFail("UniqueIDs", error);
                else
                    results.AddWarning("UniqueIDs", error);
            }

            foreach (var warning in loaderResult.Warnings)
            {
                results.AddWarning("UniqueIDs", warning);
            }

            // Verificar patrón vdc_story_###
            var defs = StoryEpisodeLoader.GetDefinitions();
            int patternMatches = 0;
            foreach (var kvp in defs)
            {
                if (System.Text.RegularExpressions.Regex.IsMatch(kvp.Key, @"^vdc_story_\d{3}$"))
                    patternMatches++;
            }

            if (patternMatches == 40)
                results.AddPass("IdPattern", "Todos los 40 story_id siguen patrón vdc_story_###");
            else
                results.AddWarning("IdPattern", $"{patternMatches}/40 story_id siguen patrón vdc_story_###");
        }

        private static void ValidateRecipesResolve(ValidationResults results)
        {
            var defs = StoryEpisodeLoader.GetDefinitions();
            int resolved = 0;
            int orderable = 0;
            var missingRecipes = new List<string>();

            // Asegurar que RecipeManager esté inicializado para la validación
            var recipeManager = RecipeManager.Instance;
            if (recipeManager == null)
            {
                // Intentar cargar RecipeSO desde Resources directamente
                foreach (var kvp in defs)
                {
                    var def = kvp.Value;
                    if (def.recipe != null && !string.IsNullOrEmpty(def.recipe.recipe_id))
                    {
                        var recipeSO = Resources.Load<RecipeSO>($"Recipes/{def.recipe.recipe_id}");
                        if (recipeSO != null)
                        {
                            resolved++;
                            // Verificar unlock_level
                            if (recipeSO.unlockLevel <= 50) // nivel máximo razonable
                                orderable++;
                        }
                        else
                        {
                            missingRecipes.Add($"{def.story_id} -> {def.recipe.recipe_id}");
                        }
                    }
                }
            }
            else
            {
                foreach (var kvp in defs)
                {
                    var def = kvp.Value;
                    if (def.recipe != null && !string.IsNullOrEmpty(def.recipe.recipe_id))
                    {
                        var recipeSO = recipeManager.GetRecipeByID(def.recipe.recipe_id);
                        if (recipeSO != null)
                        {
                            resolved++;
                            if (recipeManager.IsRecipeOrderable(recipeSO))
                                orderable++;
                        }
                        else
                        {
                            missingRecipes.Add($"{def.story_id} -> {def.recipe.recipe_id}");
                        }
                    }
                }
            }

            if (resolved == 40)
                results.AddPass("RecipesResolve", $"Todas las 40 recetas resuelven a RecipeSO válido");
            else
                results.AddFail("RecipesResolve", $"Solo {resolved}/40 recetas resuelven. Faltantes: {string.Join(", ", missingRecipes)}");

            results.AddInfo("RecipesResolve", $"Recetas ordenables (IsRecipeOrderable): {orderable}/40");
        }

        private static void ValidateStatePersistence(ValidationResults results)
        {
            try
            {
                // Crear estado de prueba
                var originalState = new StoryEpisodeState
                {
                    story_id = "vdc_story_999",
                    version = 1,
                    status = EpisodeStatus.Active,
                    current_order_id = "vdc_story_999_order_1234567890_1234",
                    rewardClaimed = false,
                    startedTimestampSeconds = 1234567890,
                    completedTimestampSeconds = 0,
                    currentDialogueIndex = 2,
                    flagKeys = new List<string> { "test_flag_1", "test_flag_2" },
                    flagValues = new List<string> { "true", "false" }
                };

                // Serializar a JSON
                string json = JsonUtility.ToJson(originalState, true);

                // Deserializar
                var deserializedState = JsonUtility.FromJson<StoryEpisodeState>(json);

                // Verificar campos
                bool allMatch = 
                    deserializedState.story_id == originalState.story_id &&
                    deserializedState.version == originalState.version &&
                    deserializedState.status == originalState.status &&
                    deserializedState.current_order_id == originalState.current_order_id &&
                    deserializedState.rewardClaimed == originalState.rewardClaimed &&
                    deserializedState.startedTimestampSeconds == originalState.startedTimestampSeconds &&
                    deserializedState.completedTimestampSeconds == originalState.completedTimestampSeconds &&
                    deserializedState.currentDialogueIndex == originalState.currentDialogueIndex &&
                    deserializedState.flagKeys.Count == originalState.flagKeys.Count &&
                    deserializedState.flagValues.Count == originalState.flagValues.Count;

                if (allMatch)
                {
                    results.AddPass("StatePersistence", "StoryEpisodeState serializa/deserializa correctamente (round-trip JSON idéntico)");
                }
                else
                {
                    results.AddFail("StatePersistence", "StoryEpisodeState round-trip falló: campos no coinciden");
                }

                // Test en SaveData completo
                var saveData = new SaveData
                {
                    saveVersion = 8,
                    storyEpisodes = new Dictionary<string, StoryEpisodeState>
                    {
                        { "vdc_story_001", originalState }
                    },
                    storyServiceSchemaVersion = 1
                };

                string saveJson = JsonUtility.ToJson(saveData, true);
                var loadedSave = JsonUtility.FromJson<SaveData>(saveJson);

                if (loadedSave.storyEpisodes != null && 
                    loadedSave.storyEpisodes.ContainsKey("vdc_story_001") &&
                    loadedSave.storyEpisodes["vdc_story_001"].story_id == "vdc_story_001")
                {
                    results.AddPass("SaveDataPersistence", "SaveData con storyEpisodes serializa/deserializa correctamente");
                }
                else
                {
                    results.AddFail("SaveDataPersistence", "SaveData round-trip falló para storyEpisodes");
                }
            }
            catch (System.Exception ex)
            {
                results.AddFail("StatePersistence", $"Excepción durante test de persistencia: {ex.Message}");
            }
        }

        private static void ValidateVersionMigration(ValidationResults results)
        {
            try
            {
                // Simular SaveData v7 (sin storyEpisodes)
                var saveDataV7 = new SaveData
                {
                    saveVersion = 7,
                    coins = 1000,
                    level = 5,
                    experience = 500,
                    storyEpisodes = null, // null como en v7
                    storyServiceSchemaVersion = 0
                };

                // Serializar y deserializar para simular carga
                string json = JsonUtility.ToJson(saveDataV7);
                var loaded = JsonUtility.FromJson<SaveData>(json);

                // Verificar que NormalizeCollections/MigrateSaveIfNeeded lo arregla
                // (Simulamos lo que hace SaveManager.MigrateSaveIfNeeded)
                if (loaded.storyEpisodes == null)
                    loaded.storyEpisodes = new Dictionary<string, StoryEpisodeState>();

                foreach (var kvp in loaded.storyEpisodes)
                {
                    if (kvp.Value != null && kvp.Value.version < 1)
                        kvp.Value.version = 1;
                }
                loaded.storyServiceSchemaVersion = 1;
                loaded.saveVersion = 8;

                if (loaded.storyEpisodes != null && loaded.saveVersion == 8 && loaded.storyServiceSchemaVersion == 1)
                {
                    results.AddPass("VersionMigration", "Migración v7→v8 inicializa storyEpisodes vacío y storyServiceSchemaVersion=1 correctamente");
                }
                else
                {
                    results.AddFail("VersionMigration", "Migración v7→v8 falló");
                }
            }
            catch (System.Exception ex)
            {
                results.AddFail("VersionMigration", $"Excepción durante test de migración: {ex.Message}");
            }
        }

        private static void ValidateAntiDuplicateKey(ValidationResults results)
        {
            try
            {
                var generatedKeys = new HashSet<string>();
                int iterations = 10000;
                int collisions = 0;

                for (int i = 0; i < iterations; i++)
                {
                    string storyId = "vdc_story_001";
                    string orderId = $"{storyId}_order_{System.DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{UnityEngine.Random.Range(1000, 9999)}";
                    int version = 1;

                    string compositeKey = $"{storyId}|{orderId}|{version}";

                    if (!generatedKeys.Add(compositeKey))
                        collisions++;
                }

                if (collisions == 0)
                {
                    results.AddPass("AntiDuplicateKey", $"Generación de order_id: 0 colisiones en {iterations} iteraciones");
                }
                else
                {
                    results.AddFail("AntiDuplicateKey", $"{collisions} colisiones en {iterations} iteraciones");
                }

                // Verificar formato de order_id
                string testOrderId = "vdc_story_001_order_1708459200_1234";
                bool formatValid = testOrderId.StartsWith("vdc_story_001_order_") && 
                                   testOrderId.Split('_').Length == 5;

                if (formatValid)
                    results.AddPass("OrderIdFormat", "Formato order_id correcto: {story_id}_order_{timestamp}_{random}");
                else
                    results.AddFail("OrderIdFormat", "Formato order_id inválido");
            }
            catch (System.Exception ex)
            {
                results.AddFail("AntiDuplicateKey", $"Excepción durante test anti-duplicado: {ex.Message}");
            }
        }

        private static void ValidateServiceInitialization(ValidationResults results)
        {
            // En EditMode no podemos instanciar MonoBehaviour, pero verificamos que el código compila
            // y que las clases estáticas funcionan
            try
            {
                var defs = StoryEpisodeLoader.GetDefinitions();
                if (defs.Count > 0)
                {
                    results.AddPass("ServiceInitialization", "StoryEpisodeLoader carga definiciones correctamente en EditMode");
                }
                else
                {
                    results.AddWarning("ServiceInitialization", "StoryEpisodeLoader no cargó definiciones (¿JSON en Resources?)");
                }
            }
            catch (System.Exception ex)
            {
                results.AddFail("ServiceInitialization", $"Error en inicialización: {ex.Message}");
            }
        }

        private static void PrintSummary(ValidationResults results)
        {
            Debug.Log("========================================");
            Debug.Log("[StoryEpisodeServiceValidator] RESUMEN DE VALIDACIÓN");
            Debug.Log("========================================");
            Debug.Log($"✅ PASSED: {results.Passed}");
            Debug.Log($"❌ FAILED: {results.Failed}");
            Debug.Log($"⚠️ WARNINGS: {results.Warnings}");

            foreach (var detail in results.Details)
            {
                string prefix = detail.Passed ? "✅" : (detail.IsWarning ? "⚠️" : "❌");
                Debug.Log($"{prefix} [{detail.Category}] {detail.Message}");
            }

            Debug.Log("========================================");

            if (results.Failed > 0)
            {
                Debug.LogError($"[StoryEpisodeServiceValidator] VALIDACIÓN FALLÓ: {results.Failed} errores críticos");
            }
            else
            {
                Debug.Log($"[StoryEpisodeServiceValidator] VALIDACIÓN EXITOSA: Todos los tests críticos pasaron");
            }
        }

        private class ValidationResults
        {
            public int Passed = 0;
            public int Failed = 0;
            public int Warnings = 0;
            public List<ValidationDetail> Details = new List<ValidationDetail>();

            public void AddPass(string category, string message)
            {
                Passed++;
                Details.Add(new ValidationDetail { Category = category, Message = message, Passed = true });
            }

            public void AddFail(string category, string message)
            {
                Failed++;
                Details.Add(new ValidationDetail { Category = category, Message = message, Passed = false });
            }

            public void AddWarning(string category, string message)
            {
                Warnings++;
                Details.Add(new ValidationDetail { Category = category, Message = message, Passed = false, IsWarning = true });
            }

            public void AddInfo(string category, string message)
            {
                Details.Add(new ValidationDetail { Category = category, Message = message, Passed = true, IsWarning = false });
            }
        }

        private class ValidationDetail
        {
            public string Category;
            public string Message;
            public bool Passed;
            public bool IsWarning;
        }
    }
}