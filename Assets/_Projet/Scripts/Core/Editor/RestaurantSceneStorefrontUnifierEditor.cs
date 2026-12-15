#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Discovery;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Unifica los puestos comerciales y hornea a Chef Matías y cachés de recetas
    /// directamente en 02_Restaurant.unity en Modo Edición.
    /// Resuelve el problema donde los edificios solo aparecían al iniciar (Play Mode)
    /// o estaban divididos en dos GameObjects separados, permitiendo al desarrollador
    /// mover todo el puesto (arte, NPC y cartel) como una sola entidad en el Scene View.
    /// </summary>
    public static class RestaurantSceneStorefrontUnifierEditor
    {
        private const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string TriggerPath = "Temp/unify_storefronts_trigger.flag";
        private const string ChefMatiasNpcAssetPath = "Assets/_Projet/Resources/NPC/npc_chef_matias.asset";

        [InitializeOnLoadMethod]
        private static void CheckAutoTrigger()
        {
            EditorApplication.delayCall += () =>
            {
                if (System.IO.File.Exists(TriggerPath))
                {
                    try { System.IO.File.Delete(TriggerPath); } catch {}
                    UnifyAndBakeStorefronts();
                }
            };
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Unificar Tiendas y Hornear Edificios Editables", false, 191)]
        public static void UnifyAndBakeStorefronts()
        {
            UnifyAndBakeStorefrontsInternal();
        }

        /// <summary>
        /// Variante reutilizable por el horneado general. Devuelve false si no
        /// pudo trabajar (por ejemplo, en Play Mode).
        /// </summary>
        public static bool UnifyAndBakeStorefrontsInternal()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[StorefrontUnifier] Sal de Play Mode antes de unificar la escena.");
                return false;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            Debug.Log("[StorefrontUnifier] Iniciando unificación y horneado de puestos comerciales en 02_Restaurant...");

            // 1. Encontrar o asegurar raíz en jerarquía
            GameObject exteriorRoot = GameObject.Find("--- EXTERIOR & FARMING ---");
            if (exteriorRoot == null)
            {
                exteriorRoot = new GameObject("--- EXTERIOR & FARMING ---");
                Undo.RegisterCreatedObjectUndo(exteriorRoot, "Crear exterior root");
            }

            // 2. Unificar puestos comerciales
            UnifyMarketStalls(exteriorRoot);

            // 3. Hornear a Chef Matías si no existe
            BakeChefMatias(exteriorRoot);

            // 4. Hornear cachés de recetas si no existen
            BakeRecipeCaches(exteriorRoot);

            // 5. Guardar escena
            EditorUtility.SetDirty(exteriorRoot);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("<color=#27AE60><b>[StorefrontUnifier]</b></color> ¡Puestos comerciales unificados y horneados con éxito en 02_Restaurant.unity! Ahora cada puesto es un solo GameObject arrastrable en el Scene View.");
            return true;
        }

        private struct CanonicalShopConfig
        {
            public string shopID;
            public string cleanName;
            public string shopDisplayName;
            public string npcID;
            public string storeSpritePath;
            public string signSpritePath;
            public Vector3 defaultPos;
            public int minLevel;
        }

        private static void UnifyMarketStalls(GameObject exteriorRoot)
        {
            var canonicalShops = new[]
            {
                new CanonicalShopConfig
                {
                    shopID = "shop_marina",
                    cleanName = "Tienda_Pescaderia_Marina",
                    shopDisplayName = "Pescadería de Marina",
                    npcID = "npc_marina",
                    storeSpritePath = "Exterior/store_pescaderia_lucas",
                    signSpritePath = "Assets/_Projet/Art/Exterior/Signs/sign_stall_marina.png",
                    defaultPos = new Vector3(-18f, 21f, 0f),
                    minLevel = 2
                },
                new CanonicalShopConfig
                {
                    shopID = "shop_bruno",
                    cleanName = "Tienda_Carniceria_Bruno",
                    shopDisplayName = "Carnicería Criolla de Bruno",
                    npcID = "npc_bruno",
                    storeSpritePath = "Exterior/store_carniceria_bruno",
                    signSpritePath = "Assets/_Projet/Art/Exterior/Signs/sign_stall_bruno.png",
                    defaultPos = new Vector3(-12f, 21f, 0f),
                    minLevel = 1
                },
                new CanonicalShopConfig
                {
                    shopID = "shop_elena",
                    cleanName = "Tienda_Verduleria_Elena",
                    shopDisplayName = "Verdulería de Elena",
                    npcID = "npc_elena",
                    storeSpritePath = "Exterior/store_verduleria_elena",
                    signSpritePath = "Assets/_Projet/Art/Exterior/Signs/sign_stall_elena.png",
                    defaultPos = new Vector3(-6f, 21f, 0f),
                    minLevel = 1
                },
                new CanonicalShopConfig
                {
                    shopID = "shop_tomas",
                    cleanName = "Tienda_Panaderia_Tomas",
                    shopDisplayName = "Panadería y Molino de Tomás",
                    npcID = "npc_tomas",
                    storeSpritePath = "Exterior/store_panaderia_tomas",
                    signSpritePath = "Assets/_Projet/Art/Exterior/Signs/sign_stall_tomas.png",
                    defaultPos = new Vector3(0f, 21f, 0f),
                    minLevel = 1
                },
                new CanonicalShopConfig
                {
                    shopID = "shop_condimentos",
                    cleanName = "Tienda_Especias_Condimentos",
                    shopDisplayName = "Especias del Valle",
                    npcID = "npc_condimentos",
                    storeSpritePath = "Exterior/store_especias_condimentos",
                    signSpritePath = "Assets/_Projet/Art/Exterior/Signs/sign_stall_condimentos.png",
                    defaultPos = new Vector3(6f, 21f, 0f),
                    minLevel = 1
                },
                new CanonicalShopConfig
                {
                    shopID = "shop_amelia",
                    cleanName = "Tienda_Bazar_Amelia",
                    shopDisplayName = "Equipamiento Gourmet de Amelia",
                    npcID = "npc_amelia",
                    storeSpritePath = "Exterior/store_bazar_amelia",
                    signSpritePath = "Assets/_Projet/Art/Exterior/Signs/sign_stall_amelia.png",
                    defaultPos = new Vector3(12f, 21f, 0f),
                    minLevel = 3
                },
                new CanonicalShopConfig
                {
                    shopID = "shop_sofia",
                    cleanName = "Tienda_Queseria_Sofia",
                    shopDisplayName = "Decoraciones y Paisajismo de Sofía",
                    npcID = "npc_sofia",
                    storeSpritePath = "Exterior/store_queseria_sofia",
                    signSpritePath = "Assets/_Projet/Art/Exterior/Signs/sign_stall_sofia.png",
                    defaultPos = new Vector3(18f, 21f, 0f),
                    minLevel = 2
                }
            };

            foreach (var shopConfig in canonicalShops)
            {
                // 1. Buscar si ya existe el GameObject de la tienda
                GameObject shopGO = FindAnySceneObjectByName(shopConfig.cleanName);
                if (shopGO == null)
                {
                    // Buscar por VendorBuilding con el mismo shopID
                    foreach (var candidateVB in Object.FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include))
                    {
                        if (candidateVB != null && string.Equals(candidateVB.shopID, shopConfig.shopID, System.StringComparison.OrdinalIgnoreCase))
                        {
                            shopGO = candidateVB.gameObject;
                            break;
                        }
                    }
                }

                if (shopGO == null)
                {
                    shopGO = new GameObject(shopConfig.cleanName);
                    shopGO.transform.position = shopConfig.defaultPos;
                    Undo.RegisterCreatedObjectUndo(shopGO, "Crear puesto " + shopConfig.cleanName);
                }
                else
                {
                    shopGO.name = shopConfig.cleanName;
                }

                shopGO.transform.SetParent(exteriorRoot.transform, true);

                // 2. Sprite de fachada comercial
                Sprite stallSprite = Resources.Load<Sprite>(shopConfig.storeSpritePath);
#if UNITY_EDITOR
                if (stallSprite == null)
                {
                    stallSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/" + shopConfig.storeSpritePath + ".png");
                }
#endif
                if (stallSprite == null)
                {
                    stallSprite = Resources.Load<Sprite>("Exterior/shop_market_stall");
                }

                SpriteRenderer sr = shopGO.GetComponent<SpriteRenderer>();
                if (sr == null) sr = shopGO.AddComponent<SpriteRenderer>();
                if (stallSprite != null) sr.sprite = stallSprite;
                sr.sortingOrder = 5;
                sr.enabled = true;

                // 3. Componente VendorBuilding
                VendorBuilding vb = shopGO.GetComponent<VendorBuilding>();
                if (vb == null) vb = shopGO.AddComponent<VendorBuilding>();
                vb.shopID = shopConfig.shopID;
                vb.shopName = shopConfig.shopDisplayName;
                vb.unlockLevelRequirement = shopConfig.minLevel;
                vb.stallRenderer = sr;
                NPCSO npcSO = Resources.Load<NPCSO>($"NPC/{shopConfig.npcID}");
                if (npcSO != null) vb.npcData = npcSO;

                // 4. BoxCollider2D físico (4x5 centrado a 2.5 en Y)
                BoxCollider2D col = shopGO.GetComponent<BoxCollider2D>();
                if (col == null) col = shopGO.AddComponent<BoxCollider2D>();
                col.size = new Vector2(4f, 5f);
                col.offset = new Vector2(0f, 2.5f);
                col.isTrigger = false;

                // 5. VendorScheduleController
                if (shopGO.GetComponent<VendorScheduleController>() == null)
                {
                    shopGO.AddComponent<VendorScheduleController>();
                }

                // 6. Cartel de tienda
                Transform signTF = shopGO.transform.Find("Sign_Indicator");
                GameObject signGO = signTF != null ? signTF.gameObject : vb.floatingSign;
                if (signGO == null)
                {
                    signGO = new GameObject("Sign_Indicator");
                    signGO.transform.SetParent(shopGO.transform, false);
                    Undo.RegisterCreatedObjectUndo(signGO, "Crear letrero " + shopConfig.cleanName);
                }
                else
                {
                    signGO.transform.SetParent(shopGO.transform, true);
                }
                signGO.transform.localPosition = new Vector3(0f, 1.65f, 0f);
                signGO.transform.localScale = Vector3.one;

                SpriteRenderer signSR = signGO.GetComponent<SpriteRenderer>();
                if (signSR == null) signSR = signGO.AddComponent<SpriteRenderer>();
                Sprite signSprite = AssetDatabase.LoadAssetAtPath<Sprite>(shopConfig.signSpritePath);
                if (signSprite == null) signSprite = Resources.Load<Sprite>("Exterior/sign_stall_wood");
                if (signSprite != null) signSR.sprite = signSprite;
                signSR.sortingOrder = 24;
                signSR.enabled = true;
                vb.floatingSign = signGO;

                // 7. NPC comerciante asociado
                Transform npcTF = shopGO.transform.Find($"NPC_{shopConfig.npcID}") ?? shopGO.transform.Find("NPC");
                GameObject npcGO = npcTF != null ? npcTF.gameObject : (vb.associatedNPC != null ? vb.associatedNPC.gameObject : null);
                if (npcGO == null)
                {
                    npcGO = new GameObject($"NPC_{shopConfig.npcID}");
                    npcGO.transform.SetParent(shopGO.transform, false);
                    Undo.RegisterCreatedObjectUndo(npcGO, "Crear NPC " + shopConfig.npcID);
                }
                else
                {
                    npcGO.transform.SetParent(shopGO.transform, true);
                }
                npcGO.transform.localPosition = new Vector3(-0.6f, -0.5f, 0f);

                SpriteRenderer npcSR = npcGO.GetComponent<SpriteRenderer>();
                if (npcSR == null) npcSR = npcGO.AddComponent<SpriteRenderer>();
                npcSR.sortingOrder = 7;
                npcSR.enabled = true;

                Sprite npcWorldSpr = npcSO != null ? npcSO.GetWorldSprite() : null;
                if (npcWorldSpr != null) npcSR.sprite = npcWorldSpr;

                // Calibración estricta de escala humana chibi (1.20 unidades)
                if (npcSR.sprite != null)
                {
                    float currentH = npcSR.sprite.rect.height / npcSR.sprite.pixelsPerUnit;
                    if (currentH > 0.05f)
                    {
                        float targetScale = Characters.CharacterAppearanceController.TargetWorldHeight / currentH;
                        npcGO.transform.localScale = new Vector3(targetScale, targetScale, 1f);
                    }
                }
                else
                {
                    npcGO.transform.localScale = new Vector3(0.13714286f, 0.13714286f, 1f);
                }

                BoxCollider2D npcCol = npcGO.GetComponent<BoxCollider2D>();
                if (npcCol == null) npcCol = npcGO.AddComponent<BoxCollider2D>();
                float sx = Mathf.Max(0.005f, Mathf.Abs(npcGO.transform.localScale.x));
                float sy = Mathf.Max(0.005f, Mathf.Abs(npcGO.transform.localScale.y));
                npcCol.size = new Vector2(0.8f / sx, 1.2f / sy);
                npcCol.offset = Vector2.zero;
                npcCol.isTrigger = true;

                NPCController npcCtrl = npcGO.GetComponent<NPCController>();
                if (npcCtrl == null) npcCtrl = npcGO.AddComponent<NPCController>();
                npcCtrl.npcData = npcSO;
                npcCtrl.characterRenderer = npcSR;
                vb.associatedNPC = npcCtrl;

                shopGO.transform.position = shopConfig.defaultPos;
                shopGO.SetActive(true);
                EditorUtility.SetDirty(shopGO);
                Debug.Log($"[StorefrontUnifier] Puesto '{shopConfig.cleanName}' consolidado en {shopGO.transform.position}.");
            }

            // Eliminar las fachadas duplicadas sueltas/inactivas en San Martín (03_Landmarks_Facades_Stores)
            string[] duplicateFacadeNames = new string[]
            {
                "Store_store_carniceria_bruno",
                "Store_store_verduleria_elena",
                "Store_store_panaderia_tomas",
                "Store_store_bazar_amelia",
                "Store_store_pescaderia_lucas",
                "Store_store_queseria_sofia",
                "Store_store_especias_condimentos"
            };
            foreach (string dupName in duplicateFacadeNames)
            {
                GameObject dup = FindAnySceneObjectByName(dupName);
                if (dup != null)
                {
                    Object.DestroyImmediate(dup);
                }
            }
        }

        private static GameObject FindAnySceneObjectByName(string objectName)
        {
            foreach (Transform candidate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include))
            {
                if (candidate != null && candidate.name == objectName && candidate.gameObject.scene.IsValid())
                {
                    return candidate.gameObject;
                }
            }
            return null;
        }

        private static void BakeChefMatias(GameObject exteriorRoot)
        {
            if (Object.FindAnyObjectByType<ChefMatiasVendorController>(FindObjectsInactive.Include) != null ||
                GameObject.Find("NPC_Chef_Matias") != null)
            {
                Debug.Log("[StorefrontUnifier] Chef Matías ya existe en la escena. Omitiendo creación.");
                return;
            }

            Vector3 matiasPos = new Vector3(28.0f, 7.0f, 0f);
            GameObject matiasRoot = new GameObject("NPC_Chef_Matias");
            matiasRoot.transform.SetParent(exteriorRoot.transform, false);
            matiasRoot.transform.position = matiasPos;
            Undo.RegisterCreatedObjectUndo(matiasRoot, "Crear Chef Matias horneado");

            // 1. Puesto rústico de mercado de fondo
            GameObject stallObj = new GameObject("Stall_Backdrop");
            stallObj.transform.SetParent(matiasRoot.transform, false);
            stallObj.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            var stallSR = stallObj.AddComponent<SpriteRenderer>();
            stallSR.sprite = Resources.Load<Sprite>("Exterior/sign_stall_wood")
                          ?? Resources.Load<Sprite>("Furniture/sign_wood")
                          ?? Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            stallSR.sortingOrder = 2;
            if (stallSR.sprite != null)
            {
                float w = stallSR.sprite.rect.width / stallSR.sprite.pixelsPerUnit;
                float h = stallSR.sprite.rect.height / stallSR.sprite.pixelsPerUnit;
                float maxDim = Mathf.Max(w, h);
                if (maxDim > 2.5f)
                {
                    float scale = 2.2f / maxDim;
                    stallObj.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            // 2. Sprite del Chef Matías
            var charSO = Resources.Load<CharacterSO>("Characters/maty_hermano")
                      ?? Resources.Load<CharacterSO>("Characters/seba");
            var chefSR = matiasRoot.AddComponent<SpriteRenderer>();
            chefSR.sprite = charSO != null && charSO.normalPreview != null
                ? charSO.normalPreview
                : (charSO != null && charSO.normalMovementSprites != null && charSO.normalMovementSprites.Length > 0
                    ? charSO.normalMovementSprites[0]
                    : Resources.Load<Sprite>("UI/Phone/avatar_chef"));
            chefSR.sortingOrder = 5;
            if (chefSR.sprite != null)
            {
                float h = chefSR.sprite.rect.height / chefSR.sprite.pixelsPerUnit;
                if (h > 2.2f)
                {
                    float scale = 1.9f / h;
                    chefSR.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            // 3. Colisionador e Interacción
            var col = matiasRoot.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 1.3f;
            float mScaleX = Mathf.Max(0.005f, Mathf.Abs(matiasRoot.transform.localScale.x));
            float mScaleY = Mathf.Max(0.005f, Mathf.Abs(matiasRoot.transform.localScale.y));
            var boxCol = matiasRoot.AddComponent<BoxCollider2D>();
            boxCol.isTrigger = true;
            boxCol.size = new Vector2(1.4f / mScaleX, 1.8f / mScaleY);
            boxCol.offset = new Vector2(0f, 0.4f / mScaleY);

            // 4. Vendor Controller de Matías con catálogo rotativo
            var matiasVendor = matiasRoot.AddComponent<ChefMatiasVendorController>();
            matiasVendor.EvaluateWeeklyCatalogRotation(true);

            // 5. NPC Controller y datos narrativos persistidos como asset
            var npc = matiasRoot.AddComponent<NPCController>();
            NPCSO npcData = LoadOrCreateChefMatiasData(charSO, chefSR.sprite);
            npc.npcData = npcData;
            npc.vendorController = matiasVendor;

            EditorUtility.SetDirty(matiasRoot);
            Debug.Log("[StorefrontUnifier] Chef Matías horneado con éxito en la escena en (28, 7, 0).");
        }

        private static NPCSO LoadOrCreateChefMatiasData(CharacterSO charSO, Sprite worldSprite)
        {
            NPCSO npcData = AssetDatabase.LoadAssetAtPath<NPCSO>(ChefMatiasNpcAssetPath);
            bool created = false;
            if (npcData == null)
            {
                npcData = ScriptableObject.CreateInstance<NPCSO>();
                created = true;
            }

            npcData.npcID = "npc_chef_matias";
            npcData.npcName = "Chef Matías";
            npcData.roleTitle = "Maestro Culinario del Valle";
            npcData.characterReference = charSO != null ? charSO : npcData.characterReference;
            npcData.worldSprite = worldSprite != null ? worldSprite : npcData.worldSprite;
            if (npcData.portrait == null)
            {
                npcData.portrait = charSO != null
                    ? (charSO.portrait != null ? charSO.portrait : charSO.normalPreview)
                    : npcData.worldSprite;
            }
            npcData.greetingDialogue = "¡Buenas, chef! Te he visto por acá y parece que recién estás empezando con tu restaurante.\n\nMira, yo llevo años aprendiendo recetas del Valle. ¿Qué te parece si le echas un vistazo a mi puesto?\n\nTodas las semanas traigo preparaciones distintas. Algunas son sencillitas, pero otras te van a exigir experiencia.\n\nY te cuento un secreto: las mejores recetas no siempre se compran. A veces hay que conversar con la gente, investigar y probar cosas nuevas en la cocina.\n\n¡Pasa a mirar, que algo bueno vas a encontrar!";

            if (created)
            {
                AssetDatabase.CreateAsset(npcData, ChefMatiasNpcAssetPath);
                AssetDatabase.SaveAssets();
            }
            else
            {
                EditorUtility.SetDirty(npcData);
            }

            return npcData;
        }

        private static void BakeRecipeCaches(GameObject exteriorRoot)
        {
            if (Object.FindAnyObjectByType<SecretRecipeCache>(FindObjectsInactive.Include) != null ||
                GameObject.Find("RecipeDiscovery_WorldCaches") != null)
            {
                Debug.Log("[StorefrontUnifier] Cachés de recetas ya existen en la escena. Omitiendo creación.");
                return;
            }

            GameObject container = new GameObject("RecipeDiscovery_WorldCaches");
            container.transform.SetParent(exteriorRoot.transform, false);
            Undo.RegisterCreatedObjectUndo(container, "Crear RecipeDiscovery_WorldCaches");

            CreateSpot(container.transform, "Spot_Caja_Restaurante",
                new Vector3(6.0f, 2.5f, 0f),
                "RecipeDiscovery/Clues/clue_01_caja_pastel",
                "RecipeDiscovery/World/obj_caja_recetas",
                "rec_pastel_choclo_abuela", "pastel_abue_01",
                "Caja de recetas", "Busca una caja de papeles en el restaurante.", "Primera hoja recuperada.", "quest_elena_01");

            CreateSpot(container.transform, "Spot_Atril_Mercado",
                new Vector3(22.0f, 5.0f, 0f),
                "RecipeDiscovery/Clues/clue_02_atril_elena",
                "RecipeDiscovery/World/obj_atril_recetas",
                "rec_pastel_choclo_abuela", "pastel_abue_02",
                "Atril del mercado", "Consulta el atril cercano al puesto de Elena.", "Segunda hoja recuperada.", null);

            CreateSpot(container.transform, "Spot_Tarro_Elena",
                new Vector3(25.5f, 8.5f, 0f),
                "RecipeDiscovery/Clues/clue_03_tarro_elena",
                "RecipeDiscovery/World/obj_tarro_recetas",
                "rec_pastel_choclo_abuela", "pastel_abue_03",
                "Tarro de recetas", "Un tarro del mercado guarda notas de cocina elquina.", "Tercera hoja recuperada.", null);

            EditorUtility.SetDirty(container);
            Debug.Log("[StorefrontUnifier] Cachés de recetas secretas horneados con éxito en la escena.");
        }

        private static void CreateSpot(Transform parent, string spotName, Vector3 pos,
            string clueResourcePath, string worldSpritePath,
            string targetRecipeID, string fragmentID,
            string spotDisplayName, string clueText, string fragmentFoundText, string requiredQuestID)
        {
            GameObject spotGO = new GameObject(spotName);
            spotGO.transform.SetParent(parent, false);
            spotGO.transform.position = pos;

            var sr = spotGO.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>(worldSpritePath)
                     ?? Resources.Load<Sprite>("Decorations/decor_caja_madera")
                     ?? Resources.Load<Sprite>("Furniture/sign_wood");
            sr.sortingOrder = 4;
            if (sr.sprite != null)
            {
                float maxDim = Mathf.Max(sr.sprite.rect.width, sr.sprite.rect.height) / sr.sprite.pixelsPerUnit;
                if (maxDim > 1.2f)
                {
                    float scale = 1.0f / maxDim;
                    spotGO.transform.localScale = new Vector3(scale, scale, 1f);
                }
            }

            var col = spotGO.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.85f;

            var cache = spotGO.AddComponent<SecretRecipeCache>();
            var clue = Resources.Load<SecretRecipeClueSO>(clueResourcePath);
            if (clue == null)
            {
                clue = ScriptableObject.CreateInstance<SecretRecipeClueSO>();
                clue.recipeID = targetRecipeID;
                clue.fragmentID = fragmentID;
                clue.displayName = spotDisplayName;
                clue.publicHint = clueText;
                clue.discoveredText = fragmentFoundText;
                clue.worldSprite = sr.sprite;
            }
            else if (clue.worldSprite == null)
            {
                clue.worldSprite = sr.sprite;
            }

            cache.clue = clue;
            cache.interactionRadius = 2.2f;
            cache.activationQuestID = requiredQuestID ?? "";
        }
    }
}
#endif
