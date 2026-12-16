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
    /// Deja las siete fachadas en una sola fila canónica, con su comerciante
    /// correcto y una puerta de proximidad que abre antes de entrar al interior.
    /// </summary>
    public static class ShopDoorSetupEditor
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string SetupRequestPath = "Temp/shop_doors_setup.flag";
        private const string PipelineRequestPath = "Temp/shop_doors_pipeline.flag";
        private const string PersistentPipelineRequestPath = "Logs/shop_doors_pipeline.request";
        private const string SetupReportPath = "Logs/shop_doors_setup.txt";
        private const string PipelineReportPath = "Logs/shop_doors_pipeline.txt";
        private const string DoorSpritePath = "Assets/_Projet/Art/Construction/Doors/door_kitchen_rustic_open.png";
        private const string ClosedDoorSpritePath = "Assets/_Projet/Art/Construction/Doors/door_kitchen_rustic_closed.png";
        private const string DoorVisualName = "Puerta_Abierta";
        private const string ClosedDoorVisualName = "Puerta_Cerrada";
        private const string DoorTriggerName = "Entrada_Tienda";

        private sealed class StorefrontDefinition
        {
            public string objectName;
            public string shopID;
            public string shopName;
            public string npcID;
            public Vector3 position;
            public Vector2Int grid;
            public string facadePath;
        }

        private static readonly StorefrontDefinition[] Storefronts =
        {
            new StorefrontDefinition { objectName = "Tienda_Pescaderia_Marina",    shopID = "shop_marina",      shopName = "Pescadería de Marina",  npcID = "npc_marina",      position = new Vector3(-18f, 21f, 0f), grid = new Vector2Int(1, 20),  facadePath = "Assets/_Projet/Art/Exterior/Stores/store_pescaderia_lucas.png" },
            new StorefrontDefinition { objectName = "Tienda_Carniceria_Bruno",     shopID = "shop_bruno",       shopName = "Carnicería de Bruno",   npcID = "npc_bruno",       position = new Vector3(-12f, 21f, 0f), grid = new Vector2Int(5, 20),  facadePath = "Assets/_Projet/Art/Exterior/Stores/store_carniceria_bruno.png" },
            new StorefrontDefinition { objectName = "Tienda_Verduleria_Elena",     shopID = "shop_elena",       shopName = "Verdulería de Elena",   npcID = "npc_elena",       position = new Vector3(-6f, 21f, 0f),  grid = new Vector2Int(9, 20),  facadePath = "Assets/_Projet/Art/Exterior/Stores/store_verduleria_elena.png" },
            new StorefrontDefinition { objectName = "Tienda_Panaderia_Tomas",      shopID = "shop_tomas",       shopName = "Panadería de Tomás",    npcID = "npc_tomas",       position = new Vector3(0f, 21f, 0f),   grid = new Vector2Int(13, 20), facadePath = "Assets/_Projet/Art/Exterior/Stores/store_panaderia_tomas.png" },
            new StorefrontDefinition { objectName = "Tienda_Especias_Condimentos", shopID = "shop_condimentos", shopName = "Especias del Valle", npcID = "npc_condimentos", position = new Vector3(6f, 21f, 0f),   grid = new Vector2Int(17, 20), facadePath = "Assets/_Projet/Art/Exterior/Stores/store_especias_condimentos.png" },
            new StorefrontDefinition { objectName = "Tienda_Bazar_Amelia",         shopID = "shop_amelia",      shopName = "Bazar de Amelia",       npcID = "npc_amelia",      position = new Vector3(12f, 21f, 0f),  grid = new Vector2Int(21, 20), facadePath = "Assets/_Projet/Art/Exterior/Stores/store_bazar_amelia.png" },
            new StorefrontDefinition { objectName = "Tienda_Queseria_Sofia",       shopID = "shop_sofia",       shopName = "Quesería de Sofía",     npcID = "npc_sofia",       position = new Vector3(18f, 21f, 0f),  grid = new Vector2Int(25, 20), facadePath = "Assets/_Projet/Art/Exterior/Stores/store_queseria_sofia.png" }
        };

        [InitializeOnLoadMethod]
        private static void CheckRequests()
        {
            EditorApplication.update -= OnEditorUpdate;
            EditorApplication.update += OnEditorUpdate;
            EditorApplication.delayCall += ProcessRequests;
        }

        private static void OnEditorUpdate()
        {
            ProcessRequests();
        }

        private static void ProcessRequests()
        {
            if (File.Exists(PipelineRequestPath) || File.Exists(PersistentPipelineRequestPath))
            {
                try { File.Delete(PipelineRequestPath); } catch { }
                try { File.Delete(PersistentPipelineRequestPath); } catch { }
                RunPipeline();
                return;
            }

            if (File.Exists(SetupRequestPath))
            {
                try { File.Delete(SetupRequestPath); } catch { }
                SetupStorefronts();
            }
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Configurar Puertas y Fila de Tiendas", false, 197)]
        public static void SetupStorefronts()
        {
            SetupStorefrontsInternal();
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Configurar Tiendas + Hornear Interiores", false, 198)]
        public static void RunPipelineFromMenu()
        {
            RunPipeline();
        }

        public static bool SetupStorefrontsInternal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[ShopDoorSetup] Sal de Play Mode antes de configurar las tiendas.");
                return false;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != RestaurantScenePath)
            {
                if (scene.isDirty)
                {
                    Debug.LogError("[ShopDoorSetup] La escena activa tiene cambios sin guardar. " +
                                   "Guarda o descarta los cambios antes de continuar.");
                    return false;
                }
                scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            }

            Sprite doorSprite = AssetDatabase.LoadAssetAtPath<Sprite>(DoorSpritePath);
            Sprite closedDoorSprite = AssetDatabase.LoadAssetAtPath<Sprite>(ClosedDoorSpritePath);
            if (doorSprite == null)
            {
                Debug.LogError($"[ShopDoorSetup] No se encontró la puerta abierta en {DoorSpritePath}.");
                return false;
            }

            var report = new StringBuilder();
            report.AppendLine("timestamp=" + DateTimeOffset.Now.ToString("O"));
            report.AppendLine("scene=" + RestaurantScenePath);
            report.AppendLine();

            int configured = 0;
            foreach (StorefrontDefinition definition in Storefronts)
            {
                GameObject storefront = FindSceneObject(scene, definition.objectName);
                if (storefront == null && definition.objectName == "Tienda_Pescaderia_Marina")
                {
                    storefront = FindSceneObject(scene, "Tienda_Pescaderia_Lucas");
                }
                if (storefront == null)
                {
                    report.AppendLine($"MISSING storefront object '{definition.objectName}'");
                    continue;
                }

                ConfigureStorefront(storefront, definition, doorSprite, closedDoorSprite, report);
                configured++;
            }

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            report.AppendLine();
            report.AppendLine($"configured={configured}/{Storefronts.Length}");
            report.AppendLine($"saved={saved}");
            Directory.CreateDirectory(Path.GetDirectoryName(SetupReportPath) ?? "Logs");
            File.WriteAllText(SetupReportPath, report.ToString(), new UTF8Encoding(false));

            Debug.Log($"[ShopDoorSetup] {configured}/{Storefronts.Length} fachadas configuradas. " +
                      $"Evidencia: {SetupReportPath}");
            return saved && configured == Storefronts.Length;
        }

        private static void ConfigureStorefront(GameObject storefront, StorefrontDefinition definition,
            Sprite doorSprite, Sprite closedDoorSprite, StringBuilder report)
        {
            storefront.name = definition.objectName;
            storefront.transform.position = definition.position;
            storefront.transform.rotation = Quaternion.identity;
            storefront.SetActive(true);

            VendorBuilding vendor = storefront.GetComponent<VendorBuilding>();
            if (vendor == null) vendor = storefront.AddComponent<VendorBuilding>();

            NPCSO npcData = AssetDatabase.LoadAssetAtPath<NPCSO>(
                $"Assets/_Projet/Resources/NPC/{definition.npcID}.asset");
            if (npcData == null)
            {
                report.AppendLine($"  MISSING NPC asset {definition.npcID}");
            }
            else
            {
                EnsureNpcArtData(npcData, definition.npcID);
            }

            Sprite facade = AssetDatabase.LoadAssetAtPath<Sprite>(definition.facadePath);
            SpriteRenderer facadeRenderer = storefront.GetComponent<SpriteRenderer>();
            if (facadeRenderer == null) facadeRenderer = storefront.AddComponent<SpriteRenderer>();
            if (facade != null) facadeRenderer.sprite = facade;
            facadeRenderer.sortingOrder = 5;
            facadeRenderer.enabled = true;

            BoxCollider2D facadeCollider = storefront.GetComponent<BoxCollider2D>();
            if (facadeCollider != null)
            {
                // El colisionador monolítico se desactiva para no bloquear el vano de la puerta;
                // la colisión se maneja mediante los segmentos FacadeBlock_Left, FacadeBlock_Right y FacadeBlock_Lintel
                facadeCollider.enabled = false;
            }

            vendor.shopID = definition.shopID;
            vendor.shopName = definition.shopName;
            vendor.npcData = npcData;
            vendor.stallRenderer = facadeRenderer;
            vendor.gridPosition = definition.grid;
            vendor.enabled = true;

            NPCController merchant = storefront.GetComponentInChildren<NPCController>(true);
            if (merchant == null && npcData != null)
            {
                merchant = CreateMerchant(storefront, npcData);
            }
            if (merchant != null && npcData != null)
            {
                merchant.npcData = npcData;
                if (merchant.characterRenderer == null)
                {
                    merchant.characterRenderer = merchant.GetComponentInChildren<SpriteRenderer>(true);
                }
                if (merchant.characterRenderer == null)
                {
                    merchant.characterRenderer = merchant.gameObject.AddComponent<SpriteRenderer>();
                }

                Sprite worldSprite = npcData.worldSprite ?? npcData.portrait;
                if (worldSprite != null) merchant.characterRenderer.sprite = worldSprite;
                merchant.characterRenderer.sortingOrder = 7;
                merchant.name = $"NPC_{npcData.npcName}";
                merchant.transform.SetParent(storefront.transform, true);
                merchant.transform.localPosition = new Vector3(-0.6f, -0.5f, 0f);
                merchant.transform.localRotation = Quaternion.identity;
                merchant.UpdateVisuals();
                // El sprite estático único del personaje se conserva aunque el animator
                // se encargue del movimiento en Play Mode.
                if (worldSprite != null) merchant.characterRenderer.sprite = worldSprite;
                merchant.CalibrateScale();

                BoxCollider2D merchantCollider = merchant.GetComponent<BoxCollider2D>();
                if (merchantCollider == null) merchantCollider = merchant.gameObject.AddComponent<BoxCollider2D>();
                float sx = Mathf.Max(0.005f, Mathf.Abs(merchant.transform.localScale.x));
                float sy = Mathf.Max(0.005f, Mathf.Abs(merchant.transform.localScale.y));
                merchantCollider.size = new Vector2(0.8f / sx, 1.2f / sy);
                merchantCollider.offset = Vector2.zero;
                merchantCollider.isTrigger = true;

                vendor.associatedNPC = merchant;
                vendor.RefreshUnlockState();
            }

            if (storefront.GetComponent<VendorScheduleController>() == null)
            {
                storefront.AddComponent<VendorScheduleController>();
            }

            ShopDoorTrigger trigger = ConfigureDoor(storefront, definition, doorSprite, closedDoorSprite);
            vendor.doorTrigger = trigger;
            vendor.ConfigureStorefrontColliders();

            report.AppendLine($"OK {definition.objectName} | id={definition.shopID} | " +
                              $"pos={storefront.transform.position} | npc={(merchant != null ? merchant.name : "<none>")} | " +
                              $"facade={(facade != null ? facade.name : "<missing>")} | door={trigger.name}");

            EditorUtility.SetDirty(storefront);
            EditorUtility.SetDirty(vendor);
            EditorUtility.SetDirty(facadeRenderer);
            if (merchant != null) EditorUtility.SetDirty(merchant);
            foreach (Transform child in storefront.transform)
            {
                if (child != null) EditorUtility.SetDirty(child.gameObject);
            }
        }

        private static void EnsureNpcArtData(NPCSO npcData, string npcID)
        {
            if (npcData == null || npcID != "npc_condimentos") return;

            // Don Eliseo es el comerciante canonico de especias y condimentos del Valle
            CharacterSO amaro = AssetDatabase.LoadAssetAtPath<CharacterSO>(
                "Assets/_Projet/Resources/Characters/amaro.asset");
            if (amaro == null) return;

            bool changed = false;
            if (npcData.characterReference != amaro)
            {
                npcData.characterReference = amaro;
                changed = true;
            }
            if (npcData.npcName != "Don Eliseo")
            {
                npcData.npcName = "Don Eliseo";
                changed = true;
            }
            Sprite amaroPortrait = amaro.portrait ?? amaro.normalPreview;
            if (amaroPortrait != null && npcData.portrait != amaroPortrait)
            {
                npcData.portrait = amaroPortrait;
                changed = true;
            }
            Sprite amaroWorld = amaro.normalPreview ?? amaroPortrait;
            if (amaroWorld != null && npcData.worldSprite != amaroWorld)
            {
                npcData.worldSprite = amaroWorld;
                changed = true;
            }
            if (amaro.normalAnimator != null && npcData.animatorController != amaro.normalAnimator)
            {
                npcData.animatorController = amaro.normalAnimator;
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(npcData);
                AssetDatabase.SaveAssets();
            }
        }

        private static NPCController CreateMerchant(GameObject storefront, NPCSO npcData)
        {
            GameObject merchantGO = new GameObject($"NPC_{npcData.npcName}");
            merchantGO.transform.SetParent(storefront.transform, false);
            merchantGO.transform.localPosition = new Vector3(-0.6f, -0.5f, 0f);

            SpriteRenderer renderer = merchantGO.AddComponent<SpriteRenderer>();
            renderer.sprite = npcData.worldSprite ?? npcData.portrait;
            renderer.sortingOrder = 7;

            BoxCollider2D collider = merchantGO.AddComponent<BoxCollider2D>();
            collider.size = new Vector2(0.8f, 1.2f);
            collider.isTrigger = true;

            NPCController merchant = merchantGO.AddComponent<NPCController>();
            merchant.npcData = npcData;
            merchant.characterRenderer = renderer;
            return merchant;
        }

        private static ShopDoorTrigger ConfigureDoor(GameObject storefront, StorefrontDefinition definition,
            Sprite doorSprite, Sprite closedDoorSprite)
        {
            ShopDoorTrigger trigger = storefront.GetComponentInChildren<ShopDoorTrigger>(true);
            GameObject triggerGO = trigger != null ? trigger.gameObject : null;
            if (triggerGO == null)
            {
                triggerGO = new GameObject(DoorTriggerName);
                triggerGO.transform.SetParent(storefront.transform, false);
                trigger = triggerGO.AddComponent<ShopDoorTrigger>();
            }

            triggerGO.name = DoorTriggerName;
            triggerGO.SetActive(true);
            triggerGO.transform.SetParent(storefront.transform, false);
            VendorBuilding vendor = storefront.GetComponent<VendorBuilding>();
            Bounds opening = vendor != null
                ? vendor.GetDoorOpeningBounds()
                : new Bounds(new Vector3(1.1f, 2.3f, 0f), new Vector3(1.2f, 2.9f, 0f));
            float triggerY = opening.min.y + Mathf.Min(0.55f, opening.size.y * 0.22f);
            triggerGO.transform.localPosition = new Vector3(opening.center.x, triggerY, 0f);
            triggerGO.transform.localRotation = Quaternion.identity;
            triggerGO.transform.localScale = Vector3.one;

            BoxCollider2D triggerCollider = triggerGO.GetComponent<BoxCollider2D>();
            if (triggerCollider == null) triggerCollider = triggerGO.AddComponent<BoxCollider2D>();
            triggerCollider.size = new Vector2(Mathf.Min(1.2f, opening.size.x), 1.4f);
            triggerCollider.offset = Vector2.zero;
            triggerCollider.isTrigger = true;
            triggerCollider.enabled = true;

            trigger.shopID = definition.shopID;
            trigger.shopName = definition.shopName;
            trigger.npcID = definition.npcID;
            trigger.returnOffset = new Vector3(opening.center.x, opening.min.y - 1.25f, 0f);

            // 1. Puerta cerrada visible en Edit Mode y mientras el jugador camina
            SpriteRenderer closedDoor = null;
            Transform closedTr = triggerGO.transform.Find(ClosedDoorVisualName);
            if (closedTr != null) closedDoor = closedTr.GetComponent<SpriteRenderer>();
            if (closedDoor == null)
            {
                GameObject closedGO = new GameObject(ClosedDoorVisualName);
                closedGO.transform.SetParent(triggerGO.transform, false);
                closedDoor = closedGO.AddComponent<SpriteRenderer>();
            }
            closedDoor.gameObject.name = ClosedDoorVisualName;
            closedDoor.transform.SetParent(triggerGO.transform, false);
            closedDoor.transform.localPosition = new Vector3(0f, opening.center.y - triggerY, 0f);
            closedDoor.transform.localRotation = Quaternion.identity;
            closedDoor.sprite = closedDoorSprite ?? doorSprite;
            closedDoor.transform.localScale = new Vector3(
                opening.size.x / Mathf.Max(0.01f, closedDoor.sprite.bounds.size.x),
                opening.size.y / Mathf.Max(0.01f, closedDoor.sprite.bounds.size.y), 1f);
            closedDoor.sortingOrder = 6;
            closedDoor.enabled = true;
            trigger.closedDoorVisual = closedDoor;

            // 2. Puerta abierta que se muestra y anima al entrar
            SpriteRenderer openDoor = null;
            Transform openTr = triggerGO.transform.Find(DoorVisualName);
            if (openTr != null) openDoor = openTr.GetComponent<SpriteRenderer>();
            if (openDoor == null)
            {
                GameObject visualGO = new GameObject(DoorVisualName);
                visualGO.transform.SetParent(triggerGO.transform, false);
                openDoor = visualGO.AddComponent<SpriteRenderer>();
            }

            openDoor.gameObject.name = DoorVisualName;
            openDoor.transform.SetParent(triggerGO.transform, false);
            openDoor.transform.localPosition = new Vector3(0f, opening.center.y - triggerY, 0f);
            openDoor.transform.localRotation = Quaternion.identity;
            openDoor.sprite = doorSprite;
            openDoor.transform.localScale = new Vector3(
                opening.size.x / Mathf.Max(0.01f, openDoor.sprite.bounds.size.x),
                opening.size.y / Mathf.Max(0.01f, openDoor.sprite.bounds.size.y), 1f);
            openDoor.sortingOrder = 6;
            openDoor.enabled = false;
            trigger.openDoorVisual = openDoor;

            return trigger;
        }

        private static GameObject FindSceneObject(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
                {
                    if (candidate.name == objectName) return candidate.gameObject;
                }
            }
            return null;
        }

        public static bool RunPipeline()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[ShopDoorSetup] Sal de Play Mode antes de ejecutar el pipeline.");
                return false;
            }

            bool setup = SetupStorefrontsInternal();
            if (!setup)
            {
                WritePipelineReport(setup: false, baked: false, audit: false,
                    detail: "La configuración de fachadas no terminó correctamente.");
                return false;
            }

            bool baked = false;
            try
            {
                baked = ShopInteriorBakeEditor.BakeAllShopInteriors(false);
            }
            catch (Exception exception)
            {
                Debug.LogError("[ShopDoorSetup] El horneado de interiores falló: " + exception);
            }

            // El horneado deja abierta 04_ShopInterior. Volvemos siempre al restaurante.
            Scene restaurant = SceneManager.GetSceneByPath(RestaurantScenePath);
            if (!restaurant.IsValid() || !restaurant.isLoaded)
            {
                restaurant = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            }
            else
            {
                SceneManager.SetActiveScene(restaurant);
            }

            bool audit = false;
            try
            {
                ShopDoorAuditEditor.RunAudit();
                audit = File.Exists("Logs/shop_door_audit.txt");
            }
            catch (Exception exception)
            {
                Debug.LogError("[ShopDoorSetup] La auditoría final falló: " + exception);
            }

            WritePipelineReport(setup, baked, audit,
                detail: $"interiores={(baked ? "horneados" : "sin hornear")}; auditoría={(audit ? "ok" : "falló")}");
            return baked && audit;
        }

        private static void WritePipelineReport(bool setup, bool baked, bool audit, string detail)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PipelineReportPath) ?? "Logs");
            File.WriteAllLines(PipelineReportPath, new[]
            {
                "timestamp=" + DateTimeOffset.Now.ToString("O"),
                "storefronts=" + setup,
                "interiors=" + baked,
                "audit=" + audit,
                "detail=" + detail
            }, new UTF8Encoding(false));
        }
    }
}
#endif
 
