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
    /// Pipeline reproducible de compilación para Android (APK / AAB) de Villa del Chef 1.0.
    /// Ejecutable desde el menú Tools o en batchmode:
    /// -executeMethod VillaDelChef.EditorTools.BuildAndroid.BuildFromBatch
    /// </summary>
    public static class BuildAndroid
    {
        private const string OutputDirectory = "Builds/Android";
        private const string PackageName = "VillaDelChef_1.0.0.apk";

        public static readonly string[] RequiredScenes =
        {
            "Assets/_Projet/Scenes/00_Boot.unity",
            "Assets/_Projet/Scenes/01_MainMenu.unity",
            "Assets/_Projet/Scenes/02_Restaurant.unity",
            "Assets/_Projet/Scenes/03_Prologue.unity",
            "Assets/_Projet/Scenes/02_Restaurant_Plaza.unity",
            "Assets/_Projet/Scenes/04_ShopInterior.unity"
        };

        [MenuItem("Tools/Villa del Chef/Build/Android APK (Release 1.0)")]
        public static void BuildFromMenu()
        {
            Build(false, false);
        }

        [MenuItem("Tools/Villa del Chef/Build/Android APK (Development)")]
        public static void BuildDevelopmentFromMenu()
        {
            Build(false, true);
        }

        public static void BuildFromBatch()
        {
            Build(true, false);
        }

        public static void BuildDevelopmentFromBatch()
        {
            Build(true, true);
        }

        private static void Build(bool exitAfterBuild, bool isDevelopment)
        {
            string[] enabledScenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            string missingScene = RequiredScenes.FirstOrDefault(
                required => !enabledScenes.Contains(required));

            if (missingScene != null)
            {
                Debug.LogError($"[BuildAndroid] Falta una escena obligatoria en Build Settings: {missingScene}");
                Exit(exitAfterBuild, 1);
                return;
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDir = Path.Combine(projectRoot, OutputDirectory);
            string apkPath = Path.Combine(outputDir, isDevelopment ? "VillaDelChef_1.0.0_Dev.apk" : PackageName);

            Directory.CreateDirectory(outputDir);

            // Configurar target de Android y settings de empaquetado
            EditorUserBuildSettings.buildAppBundle = false; // Generar APK directamente para pruebas físicas
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            var buildOptions = BuildOptions.None;
            if (isDevelopment)
            {
                buildOptions |= BuildOptions.Development;
            }

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = buildOptions
            };

            Debug.Log($"[BuildAndroid] Iniciando compilación Android (Dev={isDevelopment}) en: {apkPath}");
            Debug.Log($"[BuildAndroid] Escenas ({enabledScenes.Length}): {string.Join(", ", enabledScenes)}");

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[BuildAndroid] Resultado: {summary.result} | " +
                $"Errores: {summary.totalErrors} | Advertencias: {summary.totalWarnings} | " +
                $"Tamaño: {summary.totalSize / (1024f * 1024f):F1} MB | " +
                $"Duración: {summary.totalTime}");

            if (summary.result == BuildResult.Succeeded && File.Exists(apkPath))
            {
                Debug.Log($"[BuildAndroid] BUILD OK: {apkPath}");
                Exit(exitAfterBuild, 0);
            }
            else
            {
                Debug.LogError($"[BuildAndroid] BUILD FAILED: {summary.result}");
                Exit(exitAfterBuild, 1);
            }
        }

        private static void Exit(bool exitAfterBuild, int exitCode)
        {
            if (exitAfterBuild && Application.isBatchMode)
            {
                EditorApplication.Exit(exitCode);
            }
        }
    }
}
