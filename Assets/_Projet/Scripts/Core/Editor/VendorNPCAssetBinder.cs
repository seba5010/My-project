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
            { "marina", "stall_especias_condimentos" },
            { "sofia", "stall_queseria_sofia" },
            { "tomas", "stall_panaderia_tomas" }
        };

        private static Vector3 GetCanonicalCasonaPosition(string merchantId)
        {
            switch (merchantId)
            {
                case "amelia": return new Vector3(56f, 37f, 0f);    // Casona Norte 1
                case "bruno": return new Vector3(63.5f, 24f, 0f);   // Casona Este 2
                case "elena": return new Vector3(63.5f, 14f, 0f);   // Casona Este 3
                case "lucas": return new Vector3(63.5f, 4f, 0f);    // Casona Este 4
                case "marina": return new Vector3(50f, -7.5f, 0f);  // Casona Sur 5
                case "sofia": return new Vector3(30f, -7.5f, 0f);   // Casona Sur 6
                case "tomas": return new Vector3(56f, 37f, 0f);     // Casona Norte 1
                default: return new Vector3(50f, -7.5f, 0f);
            }
        }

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

            foreach (VendorBuilding building in Object.FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include))
            {
                if (building == null) continue;
                string id = (building.shopID ?? "").ToLowerInvariant();
                foreach (var entry in Fronts)
                {
                    bool match = id.Contains(entry.Key) || (entry.Key == "marina" && id.Contains("condimentos"));
                    if (!match || string.IsNullOrEmpty(entry.Value)) continue;

                    VendorScheduleController schedule = building.GetComponent<VendorScheduleController>();
                    if (schedule == null) schedule = Undo.AddComponent<VendorScheduleController>(building.gameObject);
                    string path = "Assets/_Projet/Art/Exterior/Storefronts/" + entry.Value;
                    schedule.openStallSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path + ".png");
                    schedule.closedStallSprite = AssetDatabase.LoadAssetAtPath<Sprite>(path + "_closed.png");
                    if (schedule.openStallSprite == null || schedule.closedStallSprite == null)
                        Debug.LogWarning("[VendorNPCAssetBinder] Faltan sprites abierto/cerrado: " + path);

                    if (schedule.shopEntrance == null)
                    {
                        Transform se = building.transform.Find("ShopEntrance");
                        if (se == null)
                        {
                            GameObject seGo = new GameObject("ShopEntrance");
                            seGo.transform.parent = building.transform;
                            seGo.transform.position = building.transform.position + new Vector3(0f, -1.0f, 0f);
                            se = seGo.transform;
                        }
                        schedule.shopEntrance = se;
                    }

                    if (schedule.homeEntrance == null)
                    {
                        GameObject residentialRoot = GameObject.Find("Residential_Waypoints");
                        if (residentialRoot == null) residentialRoot = new GameObject("Residential_Waypoints");
                        Transform he = residentialRoot.transform.Find("Home_" + entry.Key);
                        if (he == null)
                        {
                            GameObject heGo = new GameObject("Home_" + entry.Key);
                            heGo.transform.parent = residentialRoot.transform;
                            heGo.transform.position = GetCanonicalCasonaPosition(entry.Key);
                            he = heGo.transform;
                        }
                        schedule.homeEntrance = he;
                    }

                    EditorUtility.SetDirty(schedule);
                    sprites++;
                    break;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[VendorNPCAssetBinder] NPC vinculados " + linked +
                " / 7; locales configurados " + sprites + "; NPC faltantes " + missing +
                ". Rutas peatonales y residenciales vinculadas.");
        }
    }
}
#endif
