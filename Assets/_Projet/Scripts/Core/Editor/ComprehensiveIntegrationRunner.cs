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

                // 3. Verificación de Persistencia de Campaña (G07 - P0)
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
                writer.WriteLine($"3. CampaignObjectivePersistence (G07): {(g07Valid ? "PASS" : "FAIL")}");
                if (!g07Valid) totalErrors++;

                // 4. Verificación de Economía Chilena CLP 2026 (G08)
                Debug.Log("[ComprehensiveIntegration] Verificando economía CLP 2026...");
                bool clpValid = (VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital == 250000) &&
                                (VillaDelChef.Phone.PhoneShopPricing.ParcelFlatFee == 1500) &&
                                (VillaDelChef.Phone.PhoneShopPricing.DirectSurchargePercent == 25);
                writer.WriteLine($"4. ChileEconomyPrices 2026 (G08): {(clpValid ? "PASS" : "FAIL")}");
                if (!clpValid) totalErrors++;

                // 5. Verificación de Capítulos Narrativa vs Sistema (G11)
                Debug.Log("[ComprehensiveIntegration] Verificando clasificación de capítulos G11...");
                bool g11Valid = VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH01") &&
                                VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH12") &&
                                !VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsStoryChapter("CH13") &&
                                VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH13") &&
                                VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH24") &&
                                !VillaDelChef.Narrative.Chapters.ChaptersInitializer.IsSystemModule("CH01");
                writer.WriteLine($"5. ChapterClassification (G11): {(g11Valid ? "PASS" : "FAIL")}");
                // 6. Verificación de Integración de NPC, Ayudantes, Navegación y Comerciantes
                Debug.Log("[ComprehensiveIntegration] Verificando integración definitiva de NPC y Comerciantes...");
                bool npcValid = true;
                string[] merchants = { "amelia", "bruno", "elena", "lucas", "marina", "sofia", "tomas" };
                foreach (string m in merchants)
                {
                    string p = Path.Combine(Application.dataPath, "_Projet", "Generated", "CharacterSprites", m, $"movimientos_{m}_rnormal_reconstructed.png");
                    if (!File.Exists(p)) npcValid = false;
                }
                var testSchedule = new GameObject("CheckSchedule", typeof(VillaDelChef.NPC.VendorScheduleController)).GetComponent<VillaDelChef.NPC.VendorScheduleController>();
                testSchedule.openAtMinute = 370;
                testSchedule.closeAtMinute = 1200;
                if (!testSchedule.IsWithinHours(370) || testSchedule.IsWithinHours(369) || testSchedule.IsWithinHours(1200)) npcValid = false;
                UnityEngine.Object.DestroyImmediate(testSchedule.gameObject);

                if (VillaDelChef.Economy.MusicTasteTipPolicy.CalculateBonus(50000, 1.0f, 8f) != 1500) npcValid = false;

                writer.WriteLine($"6. NPC, Ayudantes & Merchants Integration: {(npcValid ? "PASS" : "FAIL")}");
                if (!npcValid) totalErrors++;

                // 7. Verificación de Propinas Musicales, Personalidades y Peatones
                Debug.Log("[ComprehensiveIntegration] Verificando propinas musicales y peatones...");
                bool musicValid = (VillaDelChef.Economy.MusicTasteTipPolicy.NormalizeGenre("Hip Hop") == "urbano") &&
                                  (VillaDelChef.Economy.MusicTasteTipPolicy.NormalizeGenre("EDM") == "electronica") &&
                                  (VillaDelChef.Economy.MusicTasteTipPolicy.CalculatePedestrianBonus("alex") >= 100) &&
                                  (VillaDelChef.Economy.MusicTasteTipPolicy.CalculatePedestrianBonus("alex") <= 300) &&
                                  !string.IsNullOrEmpty(VillaDelChef.URBAN.PedestrianMusicDialogueCatalog.GetReactionDialogue(null));
                writer.WriteLine($"7. MusicTips & PedestrianPersonality: {(musicValid ? "PASS" : "FAIL")}");
                if (!musicValid) totalErrors++;

                // 8. Verificación de Variantes Horarias en Arquitectura (Muros, Puertas y Edificios en 4 Fases)
                Debug.Log("[ComprehensiveIntegration] Verificando variantes horarias de arquitectura...");
                var s1 = Resources.Load<Sprite>("Construction/wall_wood_rustic_dawn");
                var s2 = Resources.Load<Sprite>("Construction/wall_wood_rustic_sunset");
                var s3 = Resources.Load<Sprite>("Construction/wall_wood_rustic_night");
                var s4 = Resources.Load<Sprite>("Decorations/door_restaurant_double_dawn");
                var s5 = Resources.Load<Sprite>("Decorations/door_restaurant_double_sunset");
                var s6 = Resources.Load<Sprite>("Decorations/door_restaurant_double_night");
                var s7 = Resources.Load<Sprite>("Exterior/facade_hotel_viento_vicuna_dawn");
                var s8 = Resources.Load<Sprite>("Exterior/facade_hotel_viento_vicuna_sunset");
                var s9 = Resources.Load<Sprite>("Exterior/facade_casona_colonial_vicuna_dawn");
                Debug.Log($"[ComprehensiveIntegration] ArchVariants breakdown: s1={s1 != null}, s2={s2 != null}, s3={s3 != null}, s4={s4 != null}, s5={s5 != null}, s6={s6 != null}, s7={s7 != null}, s8={s8 != null}, s9={s9 != null}");
                bool archValid = (s1 != null && s2 != null && s3 != null && s4 != null && s5 != null && s6 != null && s7 != null && s8 != null && s9 != null);
                writer.WriteLine($"8. ArchitectureTimeVariants (Muros, Puertas, Edificios 4 Fases): {(archValid ? "PASS" : "FAIL")}");
                if (!archValid) totalErrors++;

                writer.WriteLine(new string('-', 60));
                writer.WriteLine($"TOTAL ERRORES: {totalErrors}");
                writer.WriteLine($"ESTADO GENERAL: {(totalErrors == 0 ? "PASSED (100% OK)" : "COMPLETED WITH WARNINGS/ERRORS")}");
            }

            Debug.Log($"<color=cyan><b>=== VERIFICACIÓN FINALIZADA. Errores: {totalErrors}. Reporte: {reportPath} ===</b></color>");
        }
    }
}
#endif
