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

                // 1. Reconstruir catálogo de tema exterior (383 PNGs)
                Debug.Log("[ComprehensiveIntegration] Construyendo catálogo ExteriorUITheme...");
                try
                {
                    ExteriorUIThemeBuilder.BuildTheme();
                    var theme = VillaDelChef.UI.ExteriorUITheme.Current;
                    bool themeValid = theme != null && theme.hudPanel != null && theme.kitchenWindow != null;
                    writer.WriteLine($"1. ExteriorUITheme Builder: {(themeValid ? "PASS" : "FAIL")}");
                    if (!themeValid) totalErrors++;
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[ComprehensiveIntegration] Error al construir tema: {ex}");
                    writer.WriteLine($"1. ExteriorUITheme Builder: FAIL ({ex.Message})");
                    totalErrors++;
                }

                // 2. Game Data Validation
                Debug.Log("[ComprehensiveIntegration] Ejecutando GameDataValidatorEditor...");
                bool dataValid = GameDataValidatorEditor.ValidateAllGameData();
                writer.WriteLine($"2. GameDataValidator: {(dataValid ? "PASS" : "FAIL / WITH ISSUES")}");
                if (!dataValid) totalErrors++;

                // 3. Interfaces & UI Layout Verification
                Debug.Log("[ComprehensiveIntegration] Ejecutando AllInterfacesVerificationTest...");
                bool interfacesValid = AllInterfacesVerificationTest.RunVerification();
                writer.WriteLine($"3. AllInterfacesVerification: {(interfacesValid ? "PASS" : "FAIL")}");
                if (!interfacesValid) totalErrors++;

                // 4. Verificación de Persistencia de Campaña (G07 - P0)
                Debug.Log("[ComprehensiveIntegration] Verificando persistencia de campaña G07...");
                bool g07Valid = false;
                try
                {
                    var contract = ScriptableObject.CreateInstance<VillaDelChef.Narrative.CampaignContract>();
                    contract.InitializeDefaultContract();
                    contract.chapters[0].objectives[0].Current = 1;
                    contract.chapters[0].objectives[1].Current = 25;
                    contract.SetCurrentState(VillaDelChef.Narrative.CampaignContract.CampaignState.InProgress);

                    var save = new VillaDelChef.Save.SaveData();
                    save.campaignState = contract.currentState.ToString();
                    foreach (var ch in contract.chapters)
                    {
                        foreach (var obj in ch.objectives)
                        {
                            save.campaignObjectives.Add(new VillaDelChef.Save.ChapterObjectiveProgressSave
                            {
                                chapterID = ch.chapterID,
                                objectiveID = obj.objectiveID,
                                current = obj.current,
                                isCompleted = obj.IsCompleted
                            });
                        }
                    }

                    var restored = ScriptableObject.CreateInstance<VillaDelChef.Narrative.CampaignContract>();
                    restored.InitializeDefaultContract();
                    foreach (var savedObj in save.campaignObjectives)
                    {
                        var ch = restored.chapters.Find(c => c.chapterID == savedObj.chapterID);
                        var obj = ch?.objectives.Find(o => o.objectiveID == savedObj.objectiveID);
                        if (obj != null) obj.current = savedObj.current;
                    }

                    g07Valid = (restored.chapters[0].objectives[0].current == 1) &&
                               (restored.chapters[0].objectives[1].current == 25) &&
                               (restored.chapters[0].objectives[0].IsCompleted);

                    contract.ResetProgress();
                    g07Valid = g07Valid && (contract.currentState == VillaDelChef.Narrative.CampaignContract.CampaignState.NotStarted);

                    UnityEngine.Object.DestroyImmediate(contract);
                    UnityEngine.Object.DestroyImmediate(restored);
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[ComprehensiveIntegration] Error en test G07: {ex}");
                }
                writer.WriteLine($"4. CampaignObjectivePersistence (G07): {(g07Valid ? "PASS" : "FAIL")}");
                if (!g07Valid) totalErrors++;

                // 5. Verificación de Economía Chilena CLP 2026 (G08)
                Debug.Log("[ComprehensiveIntegration] Verificando economía CLP 2026...");
                bool clpValid = (VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital == 250000) &&
                                (VillaDelChef.Phone.PhoneShopPricing.ParcelFlatFee == 1500) &&
                                (VillaDelChef.Phone.PhoneShopPricing.DirectSurchargePercent == 25);
                writer.WriteLine($"5. ChileEconomyPrices 2026 (G08): {(clpValid ? "PASS" : "FAIL")}");
                if (!clpValid) totalErrors++;

                // 6. Verificación de Capítulos Narrativa vs Sistema (G11)
                Debug.Log("[ComprehensiveIntegration] Verificando clasificación de capítulos G11...");
                bool g11Valid = VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH01") &&
                                VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH12") &&
                                !VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH13") &&
                                VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH13") &&
                                VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH24") &&
                                !VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH01");
                writer.WriteLine($"6. ChapterClassification (G11): {(g11Valid ? "PASS" : "FAIL")}");
                if (!g11Valid) totalErrors++;

                writer.WriteLine(new string('-', 60));
                writer.WriteLine($"TOTAL ERRORES: {totalErrors}");
                writer.WriteLine($"ESTADO GENERAL: {(totalErrors == 0 ? "PASSED (100% OK)" : "COMPLETED WITH WARNINGS/ERRORS")}");
            }

            Debug.Log($"<color=cyan><b>=== VERIFICACIÓN FINALIZADA. Errores: {totalErrors}. Reporte: {reportPath} ===</b></color>");
        }
    }
}
#endif
