using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using AndroidSettings = UnityEditor.PlayerSettings.Android;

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
        private const string PackageName = "VillaDelChef_1.0.0";

        public static string[] RequiredScenes => BuildSwitches.RequiredScenes(BuildSwitches.DefaultScope);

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

            var args = System.Environment.GetCommandLineArgs();
            bool aab = BuildSwitches.UseAab(args);
            AndroidSdkVersions targetSdk;
            try
            {
                enabledScenes = BuildSwitches.SelectScenes(enabledScenes, args);
                targetSdk = (AndroidSdkVersions)BuildSwitches.TargetSdk(args);
            }
            catch (ArgumentException error)
            {
                Debug.LogError($"[BuildAndroid] {error.Message}");
                Exit(exitAfterBuild, 1);
                return;
            }

            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string outputDir = Path.Combine(projectRoot, OutputDirectory);
            string fileName = PackageName + (isDevelopment ? "_Dev" : "") + (aab ? ".aab" : ".apk");
            string packagePath = Path.Combine(outputDir, fileName);

            Directory.CreateDirectory(outputDir);

            // Configurar target de Android y settings de empaquetado
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            AndroidSettings.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
            AndroidSettings.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;

            // LZ4HC: comprime los datos sin pérdida (no altera el pixel art).
            var buildOptions = BuildOptions.CompressWithLz4HC;
            if (isDevelopment)
            {
                buildOptions |= BuildOptions.Development;
            }

            var options = new BuildPlayerOptions
            {
                scenes = enabledScenes,
                locationPathName = packagePath,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = buildOptions
            };

            Debug.Log($"[BuildAndroid] Iniciando compilación Android (Dev={isDevelopment}) en: {packagePath}");
            Debug.Log($"[BuildAndroid] Escenas ({enabledScenes.Length}): {string.Join(", ", enabledScenes)}");

            var previousBundle = EditorUserBuildSettings.buildAppBundle;
            var previousSdk = AndroidSettings.targetSdkVersion;
            BuildReport report;
            try
            {
                EditorUserBuildSettings.buildAppBundle = aab;
                AndroidSettings.targetSdkVersion = targetSdk;
                report = BuildWithOptionalSigning(options);
            }
            finally
            {
                if (aab) EditorUserBuildSettings.buildAppBundle = previousBundle;
                if (targetSdk != AndroidSdkVersions.AndroidApiLevelAuto)
                    AndroidSettings.targetSdkVersion = previousSdk;
            }

            if (report == null)
            {
                Exit(exitAfterBuild, 1);
                return;
            }
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[BuildAndroid] Resultado: {summary.result} | " +
                $"Errores: {summary.totalErrors} | Advertencias: {summary.totalWarnings} | " +
                $"Tamaño: {summary.totalSize / (1024f * 1024f):F1} MB | " +
                $"Duración: {summary.totalTime}");

            if (summary.result == BuildResult.Succeeded && File.Exists(packagePath))
            {
                Debug.Log($"[BuildAndroid] BUILD OK: {packagePath}");
                Exit(exitAfterBuild, 0);
            }
            else
            {
                Debug.LogError($"[BuildAndroid] BUILD FAILED: {summary.result}");
                Exit(exitAfterBuild, 1);
            }
        }

        private static BuildReport BuildWithOptionalSigning(BuildPlayerOptions options)
        {
            string path = System.Environment.GetEnvironmentVariable("VDC_KEYSTORE_PATH");
            string alias = System.Environment.GetEnvironmentVariable("VDC_KEY_ALIAS");
            if (string.IsNullOrEmpty(path) && string.IsNullOrEmpty(alias))
                return BuildPipeline.BuildPlayer(options);

            string storePassword = System.Environment.GetEnvironmentVariable("VDC_KEYSTORE_PASSWORD");
            string keyPassword = System.Environment.GetEnvironmentVariable("VDC_KEY_PASSWORD");
            if (!File.Exists(path) || string.IsNullOrWhiteSpace(alias) ||
                string.IsNullOrEmpty(storePassword) || string.IsNullOrEmpty(keyPassword))
            {
                Debug.LogError("[BuildAndroid] Firma incompleta. Revisa el keystore y las variables VDC de firma.");
                return null;
            }

            bool previousCustom = AndroidSettings.useCustomKeystore;
            string previousPath = AndroidSettings.keystoreName;
            string previousAlias = AndroidSettings.keyaliasName;
            string previousStorePassword = AndroidSettings.keystorePass;
            string previousKeyPassword = AndroidSettings.keyaliasPass;
            try
            {
                AndroidSettings.useCustomKeystore = true;
                AndroidSettings.keystoreName = path;
                AndroidSettings.keyaliasName = alias;
                AndroidSettings.keystorePass = storePassword;
                AndroidSettings.keyaliasPass = keyPassword;
                return BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                AndroidSettings.keystoreName = previousPath;
                AndroidSettings.keyaliasName = previousAlias;
                AndroidSettings.keystorePass = previousStorePassword;
                AndroidSettings.keyaliasPass = previousKeyPassword;
                AndroidSettings.useCustomKeystore = previousCustom;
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
