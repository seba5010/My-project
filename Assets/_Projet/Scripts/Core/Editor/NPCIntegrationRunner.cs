#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public static class NPCIntegrationRunner
    {
        [MenuItem("Tools/Villa del Chef/NPC/Ejecutar Reconstruccion y Vinculacion Total de Comerciantes")]
        public static void RunFullMerchantPipeline()
        {
            Debug.Log("<color=green><b>=== INICIANDO PIPELINE DE COMERCIANTES Y AYUDANTES ===</b></color>");
            try
            {
                // 1. Reconstruir hojas canónicas, slices y animadores
                Debug.Log("[NPCIntegrationRunner] Paso 1: Reconstruyendo hojas canónicas y animadores...");
                UniversalCharacterReconstructionEditor.RebuildMerchantsAndValidate();

                // 2. Vincular identidades en NPCSO y locales comerciales
                Debug.Log("[NPCIntegrationRunner] Paso 2: Vinculando identidades NPCSO y horarios de vendedores...");
                VendorNPCAssetBinder.Bind();

                // 3. Calibrar hojas extendidas de acciones aditivas
                Debug.Log("[NPCIntegrationRunner] Paso 3: Calibrando hojas extendidas (Sit, Jump, Eat, Talk)...");
                UniversalCharacterReconstructionEditor.CalibrateExtendedSheets();

                // 4. Auditoría de resultados de comerciantes
                string[] merchantIDs = { "amelia", "bruno", "elena", "lucas", "marina", "sofia", "tomas" };
                int passCount = 0;
                foreach (string id in merchantIDs)
                {
                    CharacterSO charSO = AssetDatabase.LoadAssetAtPath<CharacterSO>($"Assets/_Projet/Resources/Characters/{id}.asset");
                    NPCSO npcSO = AssetDatabase.LoadAssetAtPath<NPCSO>($"Assets/_Projet/Resources/NPC/npc_{id}.asset");
                    bool hasNormalAnimator = charSO != null && charSO.normalAnimator != null;
                    bool hasSprites = charSO != null && charSO.normalMovementSprites != null && charSO.normalMovementSprites.Length == 64;
                    bool npcLinked = npcSO != null && npcSO.characterReference == charSO && npcSO.animatorController == charSO.normalAnimator;

                    if (hasNormalAnimator && hasSprites && npcLinked)
                    {
                        Debug.Log($"<color=cyan>[NPCIntegrationRunner] Comerciante {id.ToUpper()}: PASS (64 sprites, AnimatorController asignado, NPCSO vinculado)</color>");
                        passCount++;
                    }
                    else
                    {
                        Debug.LogError($"[NPCIntegrationRunner] Comerciante {id.ToUpper()}: FAIL (hasAnim={hasNormalAnimator}, sprites={(charSO?.normalMovementSprites?.Length ?? 0)}, linked={npcLinked})");
                    }
                }

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log($"<color=green><b>=== PIPELINE DE COMERCIANTES Y EXTENDIDOS FINALIZADO: {passCount} / 7 COMERCIANTES VERIFICADOS CON ÉXITO ===</b></color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NPCIntegrationRunner] Error crítico en pipeline: {ex}");
                throw;
            }
        }

        [MenuItem("Tools/Villa del Chef/NPC/Ejecutar Tests de Integracion de NPC Batch")]
        public static void RunNPCIntegrationTestsBatch()
        {
            Debug.Log("<color=green><b>=== INICIANDO BATCH EDITMODE DE INTEGRACIÓN NPC ===</b></color>");
            var suite = new VillaDelChef.EditorTests.NPCIntegrationSuiteEditModeTests();
            int passed = 0;

            Action[] tests =
            {
                suite.VendorSchedule_BusinessHoursEvaluation,
                suite.VendorBuilding_ClosedBlocksInteraction,
                suite.Customer_PhysicsNavigationComponents,
                suite.MerchantAssetIntegrity_SevenCanonicalSheetsExist,
                suite.MusicTasteTip_PreservesCanonicalRules
            };

            for (int i = 0; i < tests.Length; i++)
            {
                try
                {
                    tests[i]();
                    passed++;
                    Debug.Log($"<color=green>[PASS] {tests[i].Method.Name}</color>");
                }
                catch (Exception ex)
                {
                    Debug.LogError($"<color=red>[FAIL] {tests[i].Method.Name}: {ex.Message}</color>");
                    throw;
                }
            }

            Debug.Log($"<color=green><b>=== TODOS LOS {passed} TESTS DE INTEGRACIÓN NPC APROBADOS CON ÉXITO ===</b></color>");
        }
    }
}
#endif
