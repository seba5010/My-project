#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Auditoría de solo lectura para comprobar la identidad, la fila canónica
    /// y los componentes de entrada de las siete tiendas exteriores, además de
    /// los interiores horneados en 04_ShopInterior.
    /// </summary>
    public static class ShopDoorAuditEditor
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string ShopScenePath = "Assets/_Projet/Scenes/04_ShopInterior.unity";
        private const string AuditFlagPath = "Temp/shop_door_audit.flag";
        private const string ReportPath = "Logs/shop_door_audit.txt";

        private static readonly string[] CanonicalStorefronts =
        {
            "Tienda_Pescaderia_Marina",
            "Tienda_Carniceria_Bruno",
            "Tienda_Verduleria_Elena",
            "Tienda_Panaderia_Tomas",
            "Tienda_Especias_Condimentos",
            "Tienda_Bazar_Amelia",
            "Tienda_Queseria_Sofia"
        };

        [InitializeOnLoadMethod]
        private static void CheckAuditRequest()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(AuditFlagPath)) return;
                File.Delete(AuditFlagPath);
                RunAudit();
            };
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Auditar Tiendas y Puertas", false, 200)]
        public static void RunAudit()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[ShopDoorAudit] Sal de Play Mode antes de auditar.");
                return;
            }

            var sb = new StringBuilder();
            sb.AppendLine("=== SHOP DOOR / LAYOUT AUDIT ===");
            sb.AppendLine($"Date: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine();

            Scene restaurant = SceneManager.GetActiveScene();
            bool openedRestaurant = restaurant.path != RestaurantScenePath || !restaurant.isLoaded;
            if (openedRestaurant)
            {
                if (EditorSceneManager.GetActiveScene().isDirty)
                {
                    Debug.LogError("[ShopDoorAudit] La escena activa tiene cambios sin guardar.");
                    return;
                }
                restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            }

            Scene shopScene = SceneManager.GetSceneByPath(ShopScenePath);
            bool openedShop = !shopScene.IsValid() || !shopScene.isLoaded;
            if (openedShop)
            {
                shopScene = EditorSceneManager.OpenScene(ShopScenePath, OpenSceneMode.Additive);
            }

            try
            {
                AppendRestaurantAudit(sb, restaurant);
                AppendInteriorAudit(sb, shopScene);
            }
            finally
            {
                if (openedShop)
                {
                    EditorSceneManager.CloseScene(shopScene, true);
                }
                if (openedRestaurant)
                {
                    EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
                }
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ReportPath) ?? "Logs");
            File.WriteAllText(ReportPath, sb.ToString(), new UTF8Encoding(false));
            Debug.Log($"[ShopDoorAudit] Reporte escrito en {ReportPath}");
        }

        private static void AppendRestaurantAudit(StringBuilder sb, Scene scene)
        {
            sb.AppendLine("--- 02_RESTAURANT: CANONICAL STOREFRONTS ---");

            var allVendors = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<VendorBuilding>(true))
                .ToArray();

            foreach (string name in CanonicalStorefronts)
            {
                GameObject go = FindInScene(scene, name);
                sb.AppendLine();
                sb.AppendLine($"[{name}] {(go != null ? "FOUND" : "MISSING")}");
                if (go == null) continue;

                sb.AppendLine($"  activeSelf={go.activeSelf} activeInHierarchy={go.activeInHierarchy} pos={go.transform.position}");
                SpriteRenderer facade = go.GetComponent<SpriteRenderer>();
                sb.AppendLine($"  facadeSprite={(facade != null && facade.sprite != null ? facade.sprite.name : "<null>")}");
                BoxCollider2D solid = go.GetComponent<BoxCollider2D>();
                sb.AppendLine($"  solidCollider={(solid != null ? $"size={solid.size} offset={solid.offset} isTrigger={solid.isTrigger} enabled={solid.enabled}" : "<none>")}");

                VendorBuilding vb = go.GetComponent<VendorBuilding>();
                if (vb == null)
                {
                    sb.AppendLine("  VendorBuilding=<none>");
                }
                else
                {
                    sb.AppendLine($"  shopID='{vb.shopID}' shopName='{vb.shopName}' unlockLevel={vb.unlockLevelRequirement}");
                    sb.AppendLine($"  npcData={(vb.npcData != null ? $"{vb.npcData.name} ({vb.npcData.npcID}, {vb.npcData.npcName})" : "<null>")}");
                    AppendNpc(sb, "  associatedNPC", vb.associatedNPC);
                    sb.AppendLine($"  stallRenderer={(vb.stallRenderer != null ? vb.stallRenderer.name : "<null>")}");
                    sb.AppendLine($"  gridPosition={vb.gridPosition} size=({vb.sizeX},{vb.sizeY})");
                    Bounds opening = vb.GetDoorOpeningBounds();
                    StorefrontCollisionSegment[] blockers = vb.GetComponentsInChildren<StorefrontCollisionSegment>(true);
                    sb.AppendLine($"  doorOpeningLocal={opening} facadeBlockers={blockers.Length}");
                    foreach (StorefrontCollisionSegment blocker in blockers)
                    {
                        BoxCollider2D blockerCollider = blocker.GetComponent<BoxCollider2D>();
                        sb.AppendLine($"    {blocker.name}: enabled={(blockerCollider != null && blockerCollider.enabled)} size={(blockerCollider != null ? blockerCollider.size.ToString() : "<none>")}");
                    }
                }

                ShopDoorTrigger door = go.GetComponentInChildren<ShopDoorTrigger>(true);
                sb.AppendLine($"  doorTrigger={(door != null ? $"{door.name} shopID='{door.shopID}' shopName='{door.shopName}' npcID='{door.npcID}'" : "<none>")}");
                if (door != null)
                {
                    BoxCollider2D doorCollider = door.GetComponent<BoxCollider2D>();
                    sb.AppendLine($"    trigger={(doorCollider != null && doorCollider.isTrigger)} enabled={(doorCollider != null && doorCollider.enabled)} size={(doorCollider != null ? doorCollider.size.ToString() : "<none>")} localPos={door.transform.localPosition}");
                    Vector3 returnPosition = door.transform.parent != null
                        ? door.transform.parent.position + door.returnOffset
                        : door.transform.position + door.returnOffset;
                    sb.AppendLine($"    returnOffset={door.returnOffset} returnWorldPos={returnPosition}");
                }
                Transform openDoor = FindDeepChild(go.transform, "Puerta_Abierta");
                sb.AppendLine($"  openDoorVisual={(openDoor != null ? $"{openDoor.name} active={openDoor.gameObject.activeSelf}" : "<none>")}");

                var npcs = go.GetComponentsInChildren<NPCController>(true);
                sb.AppendLine($"  childNPCs={npcs.Length}");
                foreach (NPCController npc in npcs)
                {
                    AppendNpc(sb, "    -", npc);
                }
            }

            sb.AppendLine();
            sb.AppendLine("--- ALL VendorBuilding COMPONENTS ---");
            foreach (VendorBuilding vb in allVendors.OrderBy(v => v.transform.position.x))
            {
                string npcId = vb.associatedNPC?.npcData?.npcID ?? vb.npcData?.npcID ?? "<none>";
                sb.AppendLine($"  {vb.name} | id='{vb.shopID}' | pos={vb.transform.position} | npc={npcId} | associated={(vb.associatedNPC != null ? vb.associatedNPC.name : "<null>")} | active={vb.gameObject.activeSelf}");
            }

            sb.AppendLine();
            sb.AppendLine("--- ALL NPCController IN SCENE ---");
            var allNpcs = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<NPCController>(true))
                .ToArray();
            foreach (NPCController npc in allNpcs)
            {
                AppendNpc(sb, "  ", npc);
            }
        }

        private static void AppendInteriorAudit(StringBuilder sb, Scene scene)
        {
            sb.AppendLine();
            sb.AppendLine("--- 04_SHOP_INTERIOR: BAKED ROOMS ---");
            var rooms = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<BakedShopRoom>(true))
                .ToArray();
            sb.AppendLine($"BakedShopRoom count={rooms.Length}");
            foreach (BakedShopRoom room in rooms.OrderBy(r => r.transform.position.x))
            {
                sb.AppendLine();
                sb.AppendLine($"  [{room.gameObject.name}] shopID='{room.shopID}' active={room.gameObject.activeSelf} localPos={room.transform.localPosition}");
                var merchants = room.GetComponentsInChildren<NPCController>(true);
                sb.AppendLine($"    merchants={merchants.Length}");
                NPCController primaryMerchant = merchants.FirstOrDefault(merchant => merchant != null);
                VendorSO vendor = primaryMerchant != null && primaryMerchant.npcData != null
                    ? primaryMerchant.npcData.vendorData
                    : null;
                sb.AppendLine($"    catalogVendor={(vendor != null ? vendor.vendorID : "<null>")} entries={(vendor != null && vendor.catalog != null ? vendor.catalog.Count : 0)}");
                if (vendor != null && vendor.catalog != null)
                {
                    foreach (VendorItemEntry item in vendor.catalog)
                    {
                        if (item == null) continue;
                        sb.AppendLine($"      item='{item.itemID}' icon={(item.icon != null ? item.icon.name : "<null>")}");
                    }
                }
                foreach (NPCController npc in merchants)
                {
                    AppendNpc(sb, "      ", npc);
                }
                var foodItems = room.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.name.StartsWith("FoodItem_", StringComparison.Ordinal))
                    .Select(sr => sr.sprite != null ? sr.sprite.name : "<null>")
                    .ToArray();
                sb.AppendLine($"    foodItems={string.Join(", ", foodItems)}");
                var decorations = room.GetComponentsInChildren<SpriteRenderer>(true)
                    .Where(sr => sr.name.StartsWith("Deco_", StringComparison.Ordinal))
                    .Select(sr => sr.sprite != null ? sr.sprite.name : "<null>")
                    .ToArray();
                sb.AppendLine($"    decorations={string.Join(", ", decorations)}");
            }

            sb.AppendLine();
            sb.AppendLine("--- ShopInteriorController ---");
            var controllers = scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<ShopInteriorController>(true))
                .ToArray();
            foreach (ShopInteriorController controller in controllers)
            {
                NPCController merchant = controller.GetComponentInChildren<NPCController>(true);
                sb.AppendLine($"  {controller.name}: shopID='{controller.shopID}' shopName='{controller.shopName}' npcID='{controller.npcID}' preferBakedRooms={controller.preferBakedRooms} merchant={(merchant != null ? merchant.name : "<null>")}");
            }
        }

        private static void AppendNpc(StringBuilder sb, string prefix, NPCController npc)
        {
            if (npc == null)
            {
                sb.AppendLine($"{prefix}=<null>");
                return;
            }

            NPCSO data = npc.npcData;
            string sprite = npc.characterRenderer != null && npc.characterRenderer.sprite != null
                ? npc.characterRenderer.sprite.name
                : "<null>";
            sb.AppendLine($"{prefix}={npc.name} | data={(data != null ? $"{data.name} ({data.npcID}, {data.npcName})" : "<null>")} | sprite={sprite}");
        }

        private static GameObject FindInScene(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
                {
                    if (candidate.name == name) return candidate.gameObject;
                }
            }
            return null;
        }

        private static Transform FindDeepChild(Transform parent, string name)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name) return child;
            }
            return null;
        }
    }
}
#endif
