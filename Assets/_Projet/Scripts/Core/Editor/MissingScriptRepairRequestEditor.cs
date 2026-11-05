#if UNITY_EDITOR
using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.URBAN;
using VillaDelChef.Validation;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// One-shot repair for known QA scenes containing orphaned MonoBehaviour references.
    /// Triggered by creating Logs/repair_missing_scripts.request while Unity is open.
    /// </summary>
    [InitializeOnLoad]
    internal static class MissingScriptRepairRequestEditor
    {
        private static readonly string RequestPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "repair_missing_scripts.request");
        private static readonly string ReportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Logs", "repair_missing_scripts.txt");
        private static readonly string[] ScenePaths =
        {
            "Assets/_Projet/Scenes/TestVicunaQA.unity",
            "Assets/_Projet/Scenes/Testing/TestVicunaQA.unity",
            "Assets/_Projet/Scenes/VicunaTestScene.unity",
            "Assets/_Projet/Scenes/TestAssets.unity"
        };

        static MissingScriptRepairRequestEditor()
        {
            EditorApplication.update -= CheckRequest;
            EditorApplication.update += CheckRequest;
            Application.logMessageReceived -= CaptureMissingScriptWarning;
            Application.logMessageReceived += CaptureMissingScriptWarning;
        }

        private static void CaptureMissingScriptWarning(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Warning) return;
            if (condition == null || !condition.Contains("referenced script (Unknown) on this Behaviour is missing")) return;
            string scenes = string.Empty;
            for (int i = 0; i < SceneManager.sceneCount; i++)
                scenes += SceneManager.GetSceneAt(i).path + " [loaded=" + SceneManager.GetSceneAt(i).isLoaded + "]; ";
            File.AppendAllText(ReportPath, "WARNING | playing=" + EditorApplication.isPlaying + " | scenes=" + scenes + "\n" + stackTrace + "\n---\n");
        }

        private static void CheckRequest()
        {
            if (!File.Exists(RequestPath) || EditorApplication.isCompiling) return;
            if (!EditorApplication.isPlaying && EditorApplication.isPlayingOrWillChangePlaymode) return;

            string request = File.ReadAllText(RequestPath).Trim();

            try { File.Delete(RequestPath); }
            catch (Exception exception)
            {
                Debug.LogError("[MissingScriptRepair] No se pudo consumir la solicitud: " + exception.Message);
                return;
            }

            if (EditorApplication.isPlaying)
            {
                AuditLoadedRuntimeObjects();
                return;
            }

            if (string.Equals(request, "scan", StringComparison.OrdinalIgnoreCase))
            {
                ScanLoadedSceneAndPrefabs();
                return;
            }

            if (!string.Equals(request, "repair", StringComparison.OrdinalIgnoreCase)) return;

            var report = new StringBuilder();
            Scene originalActiveScene = SceneManager.GetActiveScene();
            int totalRemoved = 0;

            try
            {
                foreach (string scenePath in ScenePaths)
                {
                    if (!File.Exists(scenePath))
                    {
                        report.AppendLine(scenePath + ": no existe");
                        continue;
                    }

                    Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                    int removedInScene = 0;
                    foreach (GameObject root in scene.GetRootGameObjects())
                        removedInScene += RemoveMissingRecursively(root);

                    int restoredInScene = 0;
                    if (scenePath.EndsWith("/VicunaTestScene.unity", StringComparison.OrdinalIgnoreCase))
                    {
                        GameObject qaRoot = GameObject.Find("VicunaCityTest");
                        if (qaRoot != null)
                        {
                            restoredInScene += AddIfMissing<PlazaGabrielaMistralManager>(qaRoot);
                            restoredInScene += AddIfMissing<StreetSanMartinManager>(qaRoot);
                            restoredInScene += AddIfMissing<StreetGabrielaMistralManager>(qaRoot);
                            restoredInScene += AddIfMissing<TestVicunaQA>(qaRoot);
                        }
                    }

                    if ((removedInScene > 0 || restoredInScene > 0) && !EditorSceneManager.SaveScene(scene))
                        throw new IOException("No se pudo guardar " + scenePath);

                    totalRemoved += removedInScene;
                    report.AppendLine(scenePath + ": componentes rotos retirados=" + removedInScene + ", scripts reparados=" + restoredInScene);

                    if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                        SceneManager.SetActiveScene(originalActiveScene);
                    EditorSceneManager.CloseScene(scene, true);
                }

                report.AppendLine("TOTAL: " + totalRemoved);
                File.WriteAllText(ReportPath, report.ToString());
                Debug.Log("[MissingScriptRepair] " + totalRemoved + " componentes huérfanos retirados de escenas QA.");
            }
            catch (Exception exception)
            {
                report.AppendLine("ERROR: " + exception);
                File.WriteAllText(ReportPath, report.ToString());
                Debug.LogException(exception);
            }
        }

        private static void ScanLoadedSceneAndPrefabs()
        {
            var report = new StringBuilder();
            int totalMissing = 0;
            Scene originalActiveScene = SceneManager.GetActiveScene();
            foreach (Scene scene in GetLoadedScenes())
            {
                totalMissing += ReportSceneMissingScripts(scene, report);
            }

            foreach (string sceneGuid in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }))
            {
                string scenePath = AssetDatabase.GUIDToAssetPath(sceneGuid);
                Scene scene = SceneManager.GetSceneByPath(scenePath);
                if (scene.IsValid() && scene.isLoaded) continue;

                try
                {
                    scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                    totalMissing += ReportSceneMissingScripts(scene, report);
                    if (originalActiveScene.IsValid() && originalActiveScene.isLoaded)
                        SceneManager.SetActiveScene(originalActiveScene);
                    EditorSceneManager.CloseScene(scene, true);
                }
                catch (Exception exception)
                {
                    report.AppendLine("ERROR SCENE " + scenePath + " | " + exception.Message);
                }
            }

            foreach (string prefabGuid in AssetDatabase.FindAssets("t:Prefab"))
            {
                string prefabPath = AssetDatabase.GUIDToAssetPath(prefabGuid);
                GameObject prefabRoot = null;
                try
                {
                    prefabRoot = PrefabUtility.LoadPrefabContents(prefabPath);
                    int missing = CountMissingRecursively(prefabRoot);
                    if (missing <= 0) continue;
                    totalMissing += missing;
                    report.AppendLine("PREFAB " + prefabPath + " | missing=" + missing);
                }
                catch (Exception exception)
                {
                    report.AppendLine("ERROR " + prefabPath + " | " + exception.Message);
                }
                finally
                {
                    if (prefabRoot != null) PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }

            report.AppendLine("TOTAL: " + totalMissing);
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log("[MissingScriptRepair] Prefabs y escenas cargadas: componentes huérfanos=" + totalMissing);
        }

        private static int ReportSceneMissingScripts(Scene scene, StringBuilder report)
        {
            int total = 0;
            if (!scene.IsValid() || !scene.isLoaded) return total;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                int missing = CountMissingRecursively(root);
                if (missing <= 0) continue;
                total += missing;
                report.AppendLine("SCENE " + scene.path + " | " + root.name + " | missing=" + missing);
            }
            return total;
        }

        private static Scene[] GetLoadedScenes()
        {
            var scenes = new Scene[SceneManager.sceneCount];
            for (int i = 0; i < scenes.Length; i++) scenes[i] = SceneManager.GetSceneAt(i);
            return scenes;
        }

        private static int CountMissingRecursively(GameObject gameObject)
        {
            if (gameObject == null) return 0;
            int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
            for (int i = 0; i < gameObject.transform.childCount; i++)
                missing += CountMissingRecursively(gameObject.transform.GetChild(i).gameObject);
            return missing;
        }

        private static void AuditLoadedRuntimeObjects()
        {
            var report = new StringBuilder();
            int totalMissing = 0;
            foreach (GameObject gameObject in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (gameObject == null || !gameObject.scene.IsValid() || !gameObject.scene.isLoaded) continue;
                int missing = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);
                if (missing <= 0) continue;
                totalMissing += missing;
                report.AppendLine(gameObject.scene.name + " | " + GetHierarchyPath(gameObject.transform) + " | missing=" + missing);
            }

            report.AppendLine("TOTAL: " + totalMissing);
            File.WriteAllText(ReportPath, report.ToString());
            Debug.Log("[MissingScriptRepair] Objetos en escenas cargadas con MonoBehaviour faltante: " + totalMissing);
        }

        private static string GetHierarchyPath(Transform transform)
        {
            string path = transform.name;
            while (transform.parent != null)
            {
                transform = transform.parent;
                path = transform.name + "/" + path;
            }
            return path;
        }

        private static int RemoveMissingRecursively(GameObject gameObject)
        {
            int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(gameObject);
            for (int i = 0; i < gameObject.transform.childCount; i++)
                removed += RemoveMissingRecursively(gameObject.transform.GetChild(i).gameObject);
            return removed;
        }

        private static int AddIfMissing<T>(GameObject gameObject) where T : MonoBehaviour
        {
            if (gameObject.GetComponent<T>() != null) return 0;
            gameObject.AddComponent<T>();
            return 1;
        }
    }
}
#endif
