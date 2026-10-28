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

                // 3. Auditoría de resultados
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
                Debug.Log($"<color=green><b>=== PIPELINE DE COMERCIANTES FINALIZADO: {passCount} / 7 COMERCIANTES VERIFICADOS CON ÉXITO ===</b></color>");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[NPCIntegrationRunner] Error crítico en pipeline: {ex}");
                throw;
            }
        }
    }
}
#endif
