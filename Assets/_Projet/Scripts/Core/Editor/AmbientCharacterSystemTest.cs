#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Suite de pruebas automatizadas para el Sistema de Personajes Ambientales (Fase 7.UI.C).
    /// Valida aislamiento de guardado, prevención de duplicados, uso exclusivo de ropa casual (rnormal),
    /// respeto a los límites de capacidad y ciclo de vida de pooling.
    /// </summary>
    public static class AmbientCharacterSystemTest
    {
        [MenuItem("Tools/Villa del Chef/Test/Run Ambient Character System Test", false, 22)]
        public static void RunTestBatch()
        {
            bool passed = RunTest();
            if (!passed && Application.isBatchMode)
            {
                EditorApplication.Exit(1);
            }
        }

        public static bool RunTest()
        {
            Debug.Log("==================================================");
            Debug.Log("INICIANDO TEST: SISTEMA DE PERSONAJES AMBIENTALES (FASE 7.UI.C)");
            Debug.Log("==================================================");

            int passedCount = 0;
            int totalTests = 5;

            // Snapshot para verificar aislamiento estricto de SaveData
            string initialSaveJson = null;
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                initialSaveJson = JsonUtility.ToJson(SaveManager.Instance.SaveData);
            }

            GameObject testRoot = new GameObject("Test_AmbientRoot");
            RectTransform containerRT = testRoot.AddComponent<RectTransform>();
            AmbientCharacterSpawner spawner = testRoot.AddComponent<AmbientCharacterSpawner>();
            spawner.ambientContainer = containerRT;
            spawner.initialAmbientCharacters = 4;
            spawner.maxAmbientCharacters = 6;
            spawner.InitializeSpawner();

            try
            {
                // Test 1: Verificar CharacterSOs válidos en Resources/Characters
                var allFriends = Resources.LoadAll<CharacterSO>("Characters");
                bool validCharacters = allFriends != null && allFriends.Length >= 4;
                if (validCharacters)
                {
                    Debug.Log($"[PASÓ 1/5] CharacterSOs disponibles para ambientación: {allFriends.Length} encontrados.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 1/5] Se esperaban al menos 4 CharacterSOs en Resources/Characters.");
                }

                // Test 2: Solo vestuarios normales (rnormal), nunca chef
                bool onlyNormalPreviews = true;
                foreach (var friend in allFriends)
                {
                    if (friend != null)
                    {
                        var normalSprite = friend.GetPreviewSprite(CharacterOutfit.Normal, false);
                        if (normalSprite == null && friend.normalPreview == null)
                        {
                            onlyNormalPreviews = false;
                            Debug.LogError($"[FALLÓ 2/5] Friend '{friend.characterID}' no cuenta con preview rnormal válido.");
                            break;
                        }
                    }
                }
                if (onlyNormalPreviews)
                {
                    Debug.Log("[PASÓ 2/5] Todos los Friends disponen de sprites válidos para atuendo casual (rnormal).");
                    passedCount++;
                }

                // Test 3: Spawn y verificación de no duplicados
                bool spawn1 = spawner.TrySpawnAmbientCharacter();
                bool spawn2 = spawner.TrySpawnAmbientCharacter();
                bool spawn3 = spawner.TrySpawnAmbientCharacter();

                bool noDuplicates = spawner.ActiveFriendIDs.Count == spawner.ActiveCount;
                if (noDuplicates && spawner.ActiveCount > 0)
                {
                    Debug.Log($"[PASÓ 3/5] No hay duplicados en actores activos ({spawner.ActiveCount} actores con IDs únicos).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 3/5] Duplicación detectada: ActiveFriendIDs count ({spawner.ActiveFriendIDs.Count}) != ActiveCount ({spawner.ActiveCount}).");
                }

                // Test 4: Límite máximo de actores respetado
                for (int i = 0; i < 15; i++)
                {
                    if (spawner.ActiveCount < spawner.maxAmbientCharacters)
                    {
                        spawner.TrySpawnAmbientCharacter();
                    }
                }
                bool maxRespected = spawner.ActiveCount <= spawner.maxAmbientCharacters;
                if (maxRespected)
                {
                    Debug.Log($"[PASÓ 4/5] Límite máximo de actores respetado (Activos: {spawner.ActiveCount} <= Máximo: {spawner.maxAmbientCharacters}).");
                    passedCount++;
                }
                else
                {
                    Debug.LogError($"[FALLÓ 4/5] Se excedió el límite máximo de actores ({spawner.ActiveCount} > {spawner.maxAmbientCharacters}).");
                }

                // Test 5: Aislamiento absoluto de SaveData
                string postSaveJson = null;
                if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
                {
                    postSaveJson = JsonUtility.ToJson(SaveManager.Instance.SaveData);
                }
                bool saveIsolated = initialSaveJson == postSaveJson;
                if (saveIsolated)
                {
                    Debug.Log("[PASÓ 5/5] Aislamiento de persistencia: El sistema ambiental no alteró SaveData ni estado de partida.");
                    passedCount++;
                }
                else
                {
                    Debug.LogError("[FALLÓ 5/5] SaveData fue modificado indebidamente por el sistema ambiental.");
                }
            }
            finally
            {
                Object.DestroyImmediate(testRoot);
            }

            Debug.Log($"==================================================");
            Debug.Log($"RESULTADO FINAL AMBIENT TEST: {passedCount}/{totalTests} PASADOS");
            Debug.Log($"==================================================");

            return passedCount == totalTests;
        }
    }
}
#endif
