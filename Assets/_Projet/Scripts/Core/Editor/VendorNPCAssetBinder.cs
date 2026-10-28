#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Idempotent binding for the canonical seven vendor identities and the already
    /// present open/closed storefront textures. Does NOT fabricate directional frames.
    /// </summary>
    public static class VendorNPCAssetBinder
    {
        private static readonly Dictionary<string, string> Fronts = new Dictionary<string, string>
        {
            { "amelia", "stall_bazar_amelia" },
            { "bruno", "stall_carniceria_bruno" },
            { "elena", "stall_verduleria_elena" },
            { "lucas", "stall_pescaderia_lucas" },
            { "marina", "" }, // Marina needs a scene-specific storefront mapping.
            { "sofia", "stall_queseria_sofia" },
            { "tomas", "stall_panaderia_tomas" }
        };

        [MenuItem("Tools/Villa del Chef/NPC/Vincular identidades y horarios de vendedores")]
        public static void Bind()
        {
            int linked = 0, sprites = 0, missing = 0;
            foreach (var entry in Fronts)
            {
                NPCSO npc = AssetDatabase.LoadAssetAtPath<NPCSO>(
                    "Assets/_Projet/Resources/NPC/npc_" + entry.Key + ".asset");
                CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(
                    "Assets/_Projet/Resources/Characters/" + entry.Key + ".asset");
                if (npc == null || character == null)
                {
                    Debug.LogWarning("[VendorNPCAssetBinder] Falta CharacterSO/NPCSO para " + entry.Key);
                    missing++;
                    continue;
                }
                npc.characterReference = character;
                if (character.normalAnimator != null) npc.animatorController = character.normalAnimator;
                EditorUtility.SetDirty(npc);
                linked++;
            }

            foreach (VendorBuilding building in Object.FindObjectsByType<VendorBuilding>(
                FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (building == null) continue;
                string id = (building.shopID ?? "").ToLowerInvariant();
                foreach (var entry in Fronts)
                {
                    if (!id.Contains(entry.Key) || string.IsNullOrEmpty(entry.Value)) continue;
                    VendorScheduleController schedule = building.GetComponent<VendorScheduleController>();
                    if (schedule == null) schedule = Undo.AddComponent<VendorScheduleController>(building.gameObject);
                    string path = "Assets/_Projet/Art/Exterior/Storefronts/" + entry.Value;
                    schedule.openStallSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path + ".png");
                    schedule.closedStallSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path + "_closed.png");
                    if (schedule.openStallSprite == null || schedule.closedStallSprite == null)
                        Debug.LogWarning("[VendorNPCAssetBinder] Faltan sprites abierto/cerrado: " + path);
                    if (!schedule.HasHomeRoute)
                        Debug.LogWarning("[VendorNPCAssetBinder] Configura entrada de tienda y casa para " + building.shopID);
                    EditorUtility.SetDirty(schedule);
                    sprites++;
                    break;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[VendorNPCAssetBinder] NPC vinculados " + linked +
                " / 7; locales configurados " + sprites + "; NPC faltantes " + missing +
                ". Pendiente: arte 4 direcciones y rutas residenciales.");
        }
    }
}
#endif
