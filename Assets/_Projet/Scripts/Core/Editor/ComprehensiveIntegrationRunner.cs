#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core.Editor;
using VillaDelChef.EditorTools;

namespace VillaDelChef.EditorTools
{
    public static class ComprehensiveIntegrationRunner
    {
        [MenuItem("Tools/Villa del Chef/Run Comprehensive Integration Verification")]
        public static void RunAll()
        {
            Debug.Log("<color=green><b>=== INICIANDO VERIFICACIÓN INTEGRAL DE SISTEMAS EN UNITY ===</b></color>");

            int totalErrors = 0;
            string reportPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Reports", "IntegrationVerificationReport.txt");
            Directory.CreateDirectory(Path.GetDirectoryName(reportPath));
            using (var writer = new StreamWriter(reportPath, false))
            {
                writer.WriteLine($"VERIFICACIÓN INTEGRAL DE SISTEMAS — {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
                writer.WriteLine(new string('-', 60));

                // 1. Game Data Validation
                Debug.Log("[ComprehensiveIntegration] Ejecutando GameDataValidatorEditor...");
                bool dataValid = GameDataValidatorEditor.ValidateAllGameData();
                writer.WriteLine($"1. GameDataValidator: {(dataValid ? "PASS" : "FAIL / WITH ISSUES")}");
                if (!dataValid) totalErrors++;

                // 2. Interfaces & UI Layout Verification
                Debug.Log("[ComprehensiveIntegration] Ejecutando AllInterfacesVerificationTest...");
                bool interfacesValid = AllInterfacesVerificationTest.RunVerification();
                writer.WriteLine($"2. AllInterfacesVerification: {(interfacesValid ? "PASS" : "FAIL")}");
                if (!interfacesValid) totalErrors++;

                writer.WriteLine(new string('-', 60));
                writer.WriteLine($"TOTAL ERRORES: {totalErrors}");
                writer.WriteLine($"ESTADO GENERAL: {(totalErrors == 0 ? "PASSED (100% OK)" : "COMPLETED WITH WARNINGS/ERRORS")}");
            }

            Debug.Log($"<color=cyan><b>=== VERIFICACIÓN FINALIZADA. Errores: {totalErrors}. Reporte: {reportPath} ===</b></color>");

            if (Application.isBatchMode)
            {
                EditorApplication.Exit(totalErrors == 0 ? 0 : 1);
            }
        }
    }
}
#endif
