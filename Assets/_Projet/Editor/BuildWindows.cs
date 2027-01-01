using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Punto de entrada reproducible para compilar Villa del Chef en Windows x64.
    /// Se puede ejecutar desde el menú de Unity o en batchmode con
    /// -executeMethod VillaDelChef.EditorTools.BuildWindows.BuildFromBatch.
    /// </summary>
    public static class BuildWindows
    {
        private const string OutputDirectory = "Builds/Windows/VillaDelChef";
        private const string ExecutableName = "VillaDelChef.exe";

        private const string ReleaseOutputDirectory = "Builds/Windows/VillaDelChef_Release";

        [MenuItem("Tools/Villa del Chef/Build/Windows x64 (Development)")]
        public static void BuildFromMenu()
        {
            Build(false, false);
        }

        public static void BuildFromBatch()
        {
            Build(true, false);
        }

        [MenuItem("Tools/Villa del Chef/Build/Windows x64 (Release 1.0)")]
        public static void BuildReleaseFromMenu()
        {
            Build(false, true);
        }

        public static void BuildReleaseFromBatch()
        {
            Build(true, true);
        }

        private static void Build(bool exitAfterBuild, bool isRelease)
        {
            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            try
            {
                enabledScenes = BuildSwitches.SelectScenes(enabledScenes, System.Environment.GetCommandLineArgs());
            }
            catch (ArgumentException error)
            {
                Debug.LogError($"[BuildWindows] {error.Message}");
                Exit(exitAfterBuild, 1);
                return;
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string targetDir = isRelease ? ReleaseOutputDirectory : OutputDirectory;
            // Entrega en una carpeta nueva para conservar las compilaciones anteriores.
            if (isRelease && Application.isBatchMode &&
                System.Environment.GetCommandLineArgs().Contains("-vdcEntrega"))
            {
                targetDir = Path.Combine("Builds", "Windows", "Entrega_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
                if (Directory.Exists(Path.Combine(projectRoot, targetDir)))
                    throw new BuildFailedException("La carpeta de entrega ya existe.");
            }
            string outputDirectory = Path.Combine(projectRoot, targetDir);
            string executablePath = Path.Combine(outputDirectory, ExecutableName);

            Directory.CreateDirectory(outputDirectory);

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes,
                locationPathName = executablePath,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                // LZ4HC: comprime los datos sin pérdida (no altera el pixel art).
                options = BuildOptions.CompressWithLz4HC | (isRelease ? BuildOptions.None : BuildOptions.Development)
            };

            string buildProfileName = isRelease ? "Release 1.0 (Sin depuración)" : "Development";
            Debug.Log($"[BuildWindows] Compilando Windows x64 ({buildProfileName}) en: {executablePath}");
            Debug.Log($"[BuildWindows] Escenas ({enabledScenes.Length}): {string.Join(", ", enabledScenes)}");

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[BuildWindows] Resultado: {summary.result} | " +
                $"Errores: {summary.totalErrors} | Advertencias: {summary.totalWarnings} | " +
                $"Tamaño: {summary.totalSize / (1024f * 1024f):F1} MB | " +
                $"Duración: {summary.totalTime}");

            if (summary.result == BuildResult.Succeeded && File.Exists(executablePath))
            {
                Debug.Log($"[BuildWindows] BUILD OK: {executablePath}");
                Exit(exitAfterBuild, 0);
            }
            else
            {
                Debug.LogError($"[BuildWindows] BUILD FAILED: {summary.result}");
                Exit(exitAfterBuild, 1);
            }
        }

        private static void Exit(bool exitAfterBuild, int exitCode)
        {
            if (exitAfterBuild && Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
            else if (exitCode != 0)
            {
                throw new BuildFailedException("[BuildWindows] La compilación de Windows x64 falló.");
            }
        }

        [MenuItem("Tools/Villa del Chef/Build/Add Plaza Scene to Build Settings")]
        public static void AddPlazaSceneToBuildSettings()
        {
            const string plazaScene = BuildSwitches.Plaza;
            
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == plazaScene))
            {
                scenes.Add(new EditorBuildSettingsScene(plazaScene, true));
                EditorBuildSettings.scenes = scenes.ToArray();
                AssetDatabase.SaveAssets();
                Debug.Log($"[BuildWindows] Escena {plazaScene} añadida a Build Settings");
            }
            else
            {
                // Asegurar que está habilitada
                var scene = scenes.First(s => s.path == plazaScene);
                if (!scene.enabled)
                {
                    scene.enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    AssetDatabase.SaveAssets();
                    Debug.Log($"[BuildWindows] Escena {plazaScene} habilitada en Build Settings");
                }
                else
                {
                    Debug.Log($"[BuildWindows] Escena {plazaScene} ya está en Build Settings y habilitada");
                }
            }
        }
    }
}
