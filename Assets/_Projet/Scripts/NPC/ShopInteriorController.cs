using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Interaction;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Controlador integral de la escena interior de las tiendas de la villa (04_ShopInterior).
    /// Construye y organiza dinámicamente el local comercial:
    /// - Mostrador principal de madera (servicio y atención al cliente).
    /// - Comerciante especializado detrás del mostrador (Elena, Bruno, Tomás, Marina, etc.).
    /// - Estantes, canastos y vitrinas con alimentos organizados por rubro culinario.
    /// - Puerta y tapete de salida hacia la villa exterior.
    /// - Integración total con VendorUI, Economía e Inventario.
    /// </summary>
    public class ShopInteriorController : MonoBehaviour
    {
        [Header("Runtime Info")]
        public string shopID;
        public string shopName;
        public string npcID;

        private GameObject playerObj;
        private Camera mainCamera;
        private NPCController merchantNpc;

        private void Awake()
        {
            shopID = ShopTransitionManager.CurrentShopID;
            shopName = ShopTransitionManager.CurrentShopName;
            npcID = ShopTransitionManager.CurrentNPCID;

            EnsureRequiredSystems();
        }

        private void Start()
        {
            BuildShopEnvironment();
            SpawnPlayerAndCamera();
            EnsureUIAndBanner();
        }

        private void EnsureRequiredSystems()
        {
            if (FindAnyObjectByType<UnityEngine.EventSystems.EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(UnityEngine.EventSystems.EventSystem), typeof(UnityEngine.EventSystems.StandaloneInputModule));
            }

            if (FindAnyObjectByType<SaveManager>() == null)
            {
                var smGO = new GameObject("SaveManager");
                smGO.AddComponent<SaveManager>();
            }

            if (FindAnyObjectByType<EconomyManager>() == null)
            {
                var ecoGO = new GameObject("EconomyManager");
                ecoGO.AddComponent<EconomyManager>();
            }

            if (FindAnyObjectByType<InventoryManager>() == null)
            {
                var invGO = new GameObject("InventoryManager");
                invGO.AddComponent<InventoryManager>();
            }

            if (FindAnyObjectByType<ProgressionManager>() == null)
            {
                var progGO = new GameObject("ProgressionManager");
                progGO.AddComponent<ProgressionManager>();
            }

            if (FindAnyObjectByType<TouchInputManager>() == null)
            {
                var timGO = new GameObject("TouchInputManager");
                timGO.AddComponent<TouchInputManager>();
            }
        }

        private void BuildShopEnvironment()
        {
            GameObject roomRoot = new GameObject("--- SHOP ROOM STRUCTURE ---");

            // 1. Piso de madera noble colonial (16x12 unidades)
            Sprite woodFloor = Resources.Load<Sprite>("Environment/Tiles/floor_restaurant_wood") 
                            ?? Resources.Load<Sprite>("Tiles/floor_restaurant_wood");
#if UNITY_EDITOR
            if (woodFloor == null) woodFloor = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Tiles/floor_restaurant_wood.png");
#endif
            if (woodFloor != null)
            {
                GameObject floorGO = new GameObject("Shop_Wood_Floor");
                floorGO.transform.SetParent(roomRoot.transform, false);
                floorGO.transform.position = new Vector3(0f, 0.5f, 0f);
                SpriteRenderer fsr = floorGO.AddComponent<SpriteRenderer>();
                fsr.sprite = woodFloor;
                fsr.drawMode = SpriteDrawMode.Tiled;
                fsr.size = new Vector2(16f, 12f);
                fsr.sortingOrder = -50;
            }

            // 2. Paredes perimetrales con colisionadores
            BuildWalls(roomRoot);

            // 3. Mostrador principal de atención (Service Counter)
            BuildCounterAndMerchant(roomRoot);

            // 4. Estantes y exhibidores temáticos de alimentos
            BuildFoodStandsAndDisplays(roomRoot);

            // 5. Puerta y tapete de salida hacia la villa
            BuildExitDoor(roomRoot);
        }

        private void BuildWalls(GameObject parent)
        {
            // Muro norte (fondo)
            GameObject topWall = new GameObject("Wall_Top");
            topWall.transform.SetParent(parent.transform, false);
            topWall.transform.position = new Vector3(0f, 6.2f, 0f);
            var colTop = topWall.AddComponent<BoxCollider2D>();
            colTop.size = new Vector2(18f, 1f);

            // Muro sur (lado inferior) con apertura para la puerta en X = 0
            GameObject botWallLeft = new GameObject("Wall_Bottom_Left");
            botWallLeft.transform.SetParent(parent.transform, false);
            botWallLeft.transform.position = new Vector3(-5f, -5.7f, 0f);
            var colBotL = botWallLeft.AddComponent<BoxCollider2D>();
            colBotL.size = new Vector2(8f, 1f);

            GameObject botWallRight = new GameObject("Wall_Bottom_Right");
            botWallRight.transform.SetParent(parent.transform, false);
            botWallRight.transform.position = new Vector3(5f, -5.7f, 0f);
            var colBotR = botWallRight.AddComponent<BoxCollider2D>();
            colBotR.size = new Vector2(8f, 1f);

            // Muros laterales este y oeste
            GameObject leftWall = new GameObject("Wall_Left");
            leftWall.transform.SetParent(parent.transform, false);
            leftWall.transform.position = new Vector3(-8.2f, 0.5f, 0f);
            var colLeft = leftWall.AddComponent<BoxCollider2D>();
            colLeft.size = new Vector2(1f, 14f);

            GameObject rightWall = new GameObject("Wall_Right");
            rightWall.transform.SetParent(parent.transform, false);
            rightWall.transform.position = new Vector3(8.2f, 0.5f, 0f);
            var colRight = rightWall.AddComponent<BoxCollider2D>();
            colRight.size = new Vector2(1f, 14f);
        }

        private void BuildCounterAndMerchant(GameObject parent)
        {
            // Mostrador de madera (4 unidades de ancho, ubicado en Y = 0.5)
            Sprite counterSprite = Resources.Load<Sprite>("Furniture/Counters/counter_delivery")
                                ?? Resources.Load<Sprite>("Furniture/Kitchen/Stations/counter_service_steel");
#if UNITY_EDITOR
            if (counterSprite == null) counterSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Counters/counter_delivery.png");
#endif

            GameObject counterGO = new GameObject("Mostrador_Principal");
            counterGO.transform.SetParent(parent.transform, false);
            counterGO.transform.position = new Vector3(0f, 0.5f, 0f);

            SpriteRenderer csr = counterGO.AddComponent<SpriteRenderer>();
            csr.sprite = counterSprite;
            csr.sortingOrder = 5;

            var col = counterGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(4.5f, 1.2f);
            col.offset = new Vector2(0f, 0f);

            // Añadir interactuador en el mostrador
            var counterTrigger = counterGO.AddComponent<ShopCounterInteraction>();
            counterTrigger.controller = this;

            // 2. Comerciante detrás del mostrador
            SpawnMerchantBehindCounter(parent);
        }

        private void SpawnMerchantBehindCounter(GameObject parent)
        {
            NPCSO npcData = Resources.Load<NPCSO>($"NPC/{npcID}");
            if (npcData == null)
            {
                var allNPCs = Resources.LoadAll<NPCSO>("NPC");
                if (allNPCs != null && allNPCs.Length > 0)
                {
                    npcData = System.Array.Find(allNPCs, n => n.npcID == npcID) ?? allNPCs[0];
                }
            }

            GameObject npcGO = new GameObject($"Merchant_{npcID}");
            npcGO.transform.SetParent(parent.transform, false);
            npcGO.transform.position = new Vector3(0f, 1.6f, 0f);

            SpriteRenderer nsr = npcGO.AddComponent<SpriteRenderer>();
            nsr.sortingOrder = 4; // Detrás del mostrador
            if (npcData != null)
            {
                nsr.sprite = npcData.worldSprite ?? npcData.portrait;
            }

            // NPC Controller para interacción de comercio
            var npcCtrl = npcGO.AddComponent<NPCController>();
            npcCtrl.npcData = npcData;
            merchantNpc = npcCtrl;

            // Diálogo flotante o letrero "Comerciante listo para atender"
            GameObject labelGO = new GameObject("Merchant_Sign");
            labelGO.transform.SetParent(npcGO.transform, false);
            labelGO.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            TextMesh tm = labelGO.AddComponent<TextMesh>();
            tm.font = UIFontHelper.GetCozyFont();
            tm.text = npcData != null ? $"{npcData.npcName}\n[Tocar para Comprar]" : "Comerciante\n[Tocar]";
            tm.characterSize = 0.016f;
            tm.fontSize = 24;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.98f, 0.92f, 0.75f, 1f);
            MeshRenderer mr = labelGO.GetComponent<MeshRenderer>();
            if (tm.font != null && tm.font.material != null) mr.material = tm.font.material;
            mr.sortingOrder = 20;
        }

        private void BuildFoodStandsAndDisplays(GameObject parent)
        {
            GameObject standsRoot = new GameObject("Food_Displays_Categorized");
            standsRoot.transform.SetParent(parent.transform, false);

            Sprite shelfSprite = Resources.Load<Sprite>("Furniture/Kitchen/Lote04/shelf_pantry_wood_front")
                              ?? Resources.Load<Sprite>("Furniture/Decorations/deco_bookshelf_wood");
#if UNITY_EDITOR
            if (shelfSprite == null) shelfSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Lote04/shelf_pantry_wood_front.png");
            if (shelfSprite == null) shelfSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Decorations/deco_bookshelf_wood.png");
#endif

            // Determinar alimentos temáticos por categoría de la tienda
            List<string> foodAssetPaths = GetThemedFoodSprites();

            // Estante izquierdo (Pared Oeste, X = -5.5, Y = 3.5)
            CreateDisplayShelf(standsRoot, shelfSprite, new Vector3(-5.2f, 3.8f, 0f), "Estante_Izquierdo", foodAssetPaths, 0, 2);

            // Estante derecho (Pared Este, X = 5.5, Y = 3.5)
            CreateDisplayShelf(standsRoot, shelfSprite, new Vector3(5.2f, 3.8f, 0f), "Estante_Derecho", foodAssetPaths, 2, 4);

            // Vitrina central de fondo (Detrás del comerciante, Y = 4.8)
            CreateDisplayShelf(standsRoot, shelfSprite, new Vector3(0f, 4.8f, 0f), "Estante_Fondo", foodAssetPaths, 4, 6);
        }

        private List<string> GetThemedFoodSprites()
        {
            var list = new List<string>();
            string s = shopID.ToLower();

            if (s.Contains("elena") || s.Contains("agricola") || s.Contains("verduleria"))
            {
                list.Add("Food/InUse/Ingredients/Vegetables/ing_tomate.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_choclo.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_palta.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_cebolla.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_papa_entera.png");
                list.Add("Food/InUse/Ingredients/Fruits/strawberry.png");
            }
            else if (s.Contains("bruno") || s.Contains("carniceria"))
            {
                list.Add("Food/InUse/PreparedDishes/95_steak.png");
                list.Add("Food/InUse/Ingredients/Purchasable/10_beef.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_vienesa.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_vacuno_asado.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_pollo_desmenuzado.png");
                list.Add("Food/InUse/PreparedDishes/96_steak_dish.png");
            }
            else if (s.Contains("tomas") || s.Contains("panaderia") || s.Contains("molino"))
            {
                list.Add("Food/InUse/Ingredients/Purchasable/65_loafbread.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_flour_con_polvo.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_mote.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_huevo_frito.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_masa_amasada.png");
                list.Add("Food/InUse/Ingredients/Purchasable/24_cheese.png");
            }
            else if (s.Contains("marina") || s.Contains("pescaderia"))
            {
                list.Add("Food/InUse/PreparedDishes/97_sushi.png");
                list.Add("Food/InUse/PreparedDishes/98_sushi_dish.png");
                list.Add("Food/InUse/Ingredients/Purchasable/10_beef.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_palta.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_tomate.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_lettuce_lavada.png");
            }
            else
            {
                list.Add("Food/InUse/Ingredients/Purchasable/ing_aceite_oliva.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_merken.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_oregano.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_mayonesa.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_chimichurri_frasco.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_salsa_tomate.png");
            }

            return list;
        }

        private void CreateDisplayShelf(GameObject parent, Sprite shelfSprite, Vector3 pos, string name, List<string> foodPaths, int startIndex, int endIndex)
        {
            GameObject shelfGO = new GameObject(name);
            shelfGO.transform.SetParent(parent.transform, false);
            shelfGO.transform.position = pos;

            if (shelfSprite != null)
            {
                SpriteRenderer ssr = shelfGO.AddComponent<SpriteRenderer>();
                ssr.sprite = shelfSprite;
                ssr.sortingOrder = 2;
            }

            var col = shelfGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.8f, 1.4f);

            // Alimentos exhibidos en el estante
            for (int i = startIndex; i < endIndex && i < foodPaths.Count; i++)
            {
                float xOffset = (i - startIndex) == 0 ? -0.65f : 0.65f;
                string path = foodPaths[i];
                Sprite foodSprite = Resources.Load<Sprite>(path.Replace(".png", ""));
#if UNITY_EDITOR
                if (foodSprite == null) foodSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/" + path);
#endif
                if (foodSprite != null)
                {
                    GameObject itemGO = new GameObject($"FoodItem_{i}");
                    itemGO.transform.SetParent(shelfGO.transform, false);
                    itemGO.transform.localPosition = new Vector3(xOffset, 0.45f, 0f);
                    itemGO.transform.localScale = new Vector3(0.85f, 0.85f, 1f);

                    SpriteRenderer isr = itemGO.AddComponent<SpriteRenderer>();
                    isr.sprite = foodSprite;
                    isr.sortingOrder = 6;
                }
            }
        }

        private void BuildExitDoor(GameObject parent)
        {
            GameObject exitGO = new GameObject("Salida_Hacia_Villa");
            exitGO.transform.SetParent(parent.transform, false);
            exitGO.transform.position = new Vector3(0f, -5.2f, 0f);

            Sprite doorSprite = Resources.Load<Sprite>("Environment/Decorations/door_restaurant_double");
#if UNITY_EDITOR
            if (doorSprite == null) doorSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/door_restaurant_double.png");
#endif
            if (doorSprite != null)
            {
                SpriteRenderer dsr = exitGO.AddComponent<SpriteRenderer>();
                dsr.sprite = doorSprite;
                dsr.sortingOrder = 1;
            }

            var col = exitGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.5f, 1.2f);
            col.isTrigger = true;

            var exitTrigger = exitGO.AddComponent<ShopExitDoorTrigger>();

            // Letrero indicador de salida
            GameObject labelGO = new GameObject("Exit_Sign");
            labelGO.transform.SetParent(exitGO.transform, false);
            labelGO.transform.localPosition = new Vector3(0f, 1.4f, 0f);
            TextMesh tm = labelGO.AddComponent<TextMesh>();
            tm.font = UIFontHelper.GetCozyFont();
            tm.text = "SALIDA\n[Volver a la Villa]";
            tm.characterSize = 0.016f;
            tm.fontSize = 22;
            tm.fontStyle = FontStyle.Bold;
            tm.alignment = TextAlignment.Center;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.95f, 0.85f, 0.65f, 1f);
            MeshRenderer mr = labelGO.GetComponent<MeshRenderer>();
            if (tm.font != null && tm.font.material != null) mr.material = tm.font.material;
            mr.sortingOrder = 20;
        }

        private void SpawnPlayerAndCamera()
        {
            // 1. Spawner de Protagonista
            playerObj = new GameObject("Player");
            playerObj.tag = "Player";
            playerObj.transform.position = new Vector3(0f, -3.2f, 0f);

            var rb = playerObj.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var col = playerObj.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.6f, 0.8f);
            col.offset = new Vector2(0f, 0.4f);

            var sr = playerObj.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;

            var appearance = playerObj.AddComponent<CharacterAppearanceController>();
            string charId = SaveManager.Instance?.SaveData?.selectedPlayerCharacterID;
            CharacterSO charSO = null;
            if (!string.IsNullOrEmpty(charId)) charSO = Resources.Load<CharacterSO>($"Characters/{charId}");
            if (charSO == null)
            {
                var allChars = Resources.LoadAll<CharacterSO>("Characters");
                if (allChars != null && allChars.Length > 0) charSO = allChars[0];
            }
            if (charSO != null)
            {
                appearance.ApplyCharacter(charSO, CharacterOutfit.ChefWhite);
            }
            appearance.CalibrateWorldScale();

            playerObj.AddComponent<PlayerController>();

            // 2. Cámara 2D configurada para la tienda
            GameObject camGO = new GameObject("Main Camera");
            camGO.tag = "MainCamera";
            mainCamera = camGO.AddComponent<Camera>();
            mainCamera.orthographic = true;
            mainCamera.orthographicSize = 6.0f;
            camGO.transform.position = new Vector3(0f, 0f, -10f);

            var camCtrl = camGO.AddComponent<CameraController2D>();
            camCtrl.targetCamera = mainCamera;
            camCtrl.minBounds = new Vector2(-6.0f, -6.0f);
            camCtrl.maxBounds = new Vector2(6.0f, 6.0f);
            camCtrl.SetTarget(playerObj.transform, true);
        }

        private void EnsureUIAndBanner()
        {
            Canvas canvas = FindAnyObjectByType<Canvas>();
            if (canvas == null)
            {
                GameObject canvasGO = new GameObject("ShopCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
                canvas = canvasGO.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                var scaler = canvasGO.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
            }

            // Banner superior de nombre de tienda
            GameObject bannerGO = new GameObject("ShopTitleBanner", typeof(RectTransform), typeof(Image));
            bannerGO.transform.SetParent(canvas.transform, false);
            RectTransform brt = bannerGO.GetComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 1f);
            brt.anchorMax = new Vector2(0.5f, 1f);
            brt.pivot = new Vector2(0.5f, 1f);
            brt.sizeDelta = new Vector2(620f, 70f);
            brt.anchoredPosition = new Vector2(0f, -20f);

            Image bImg = bannerGO.GetComponent<Image>();
            Sprite woodSprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
#if UNITY_EDITOR
            if (woodSprite == null) woodSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Panels/ui_wood_panel_9slice.png");
#endif
            if (woodSprite != null)
            {
                bImg.sprite = woodSprite;
                bImg.type = Image.Type.Sliced;
            }
            else
            {
                bImg.color = new Color(0.2f, 0.12f, 0.08f, 0.95f);
            }

            GameObject titleTextGO = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleTextGO.transform.SetParent(bannerGO.transform, false);
            RectTransform trt = titleTextGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;

            Text titleTxt = titleTextGO.GetComponent<Text>();
            titleTxt.text = $"🏪 {shopName.ToUpper()}";
            titleTxt.alignment = TextAnchor.MiddleCenter;
            UIFontHelper.ApplyCozyStyle(titleTxt, 22, new Color(0.98f, 0.94f, 0.85f), true);

            // Botón Salir en esquina superior izquierda
            GameObject exitBtnGO = new GameObject("ExitBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            exitBtnGO.transform.SetParent(canvas.transform, false);
            RectTransform ebrt = exitBtnGO.GetComponent<RectTransform>();
            ebrt.anchorMin = new Vector2(0f, 1f);
            ebrt.anchorMax = new Vector2(0f, 1f);
            ebrt.pivot = new Vector2(0f, 1f);
            ebrt.sizeDelta = new Vector2(170f, 52f);
            ebrt.anchoredPosition = new Vector2(25f, -25f);

            Button exitBtn = exitBtnGO.GetComponent<Button>();
            Image ebImg = exitBtnGO.GetComponent<Image>();
            Sprite btnSprite = Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice");
#if UNITY_EDITOR
            if (btnSprite == null) btnSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Buttons/ui_button_secondary_9slice.png");
#endif
            if (btnSprite != null)
            {
                ebImg.sprite = btnSprite;
                ebImg.type = Image.Type.Sliced;
            }
            else
            {
                ebImg.color = new Color(0.45f, 0.25f, 0.15f, 0.95f);
            }

            GameObject exitTxtGO = new GameObject("Text", typeof(RectTransform), typeof(Text));
            exitTxtGO.transform.SetParent(exitBtnGO.transform, false);
            RectTransform etrt = exitTxtGO.GetComponent<RectTransform>();
            etrt.anchorMin = Vector2.zero;
            etrt.anchorMax = Vector2.one;
            etrt.offsetMin = Vector2.zero;
            etrt.offsetMax = Vector2.zero;
            Text exitTxt = exitTxtGO.GetComponent<Text>();
            exitTxt.text = "⬅ Salir a Villa";
            exitTxt.alignment = TextAnchor.MiddleCenter;
            exitTxt.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(exitTxt, 16, Color.white, true);

            UIFontHelper.SetupButton(exitBtn);
            exitBtn.onClick.AddListener(() =>
            {
                ShopTransitionManager.ExitShop();
            });

            // Asegurar VendorUI en el canvas para compras
            EnsureVendorUI(canvas);
        }

        private void EnsureVendorUI(Canvas canvas)
        {
            if (VendorUI.Instance == null)
            {
                GameObject vModal = new GameObject("VendorModal_Runtime", typeof(RectTransform), typeof(Image), typeof(VendorUI));
                vModal.transform.SetParent(canvas.transform, false);
                RectTransform vRT = vModal.GetComponent<RectTransform>();
                vRT.anchorMin = new Vector2(0.5f, 0.5f);
                vRT.anchorMax = new Vector2(0.5f, 0.5f);
                vRT.sizeDelta = new Vector2(700, 520);

                Image img = vModal.GetComponent<Image>();
                img.color = new Color(0.12f, 0.1f, 0.15f, 0.96f);

                vModal.SetActive(false);
            }
        }

        public void OpenTrade()
        {
            NPCSO npcData = Resources.Load<NPCSO>($"NPC/{npcID}");
            if (npcData == null)
            {
                var allNPCs = Resources.LoadAll<NPCSO>("NPC");
                if (allNPCs != null && allNPCs.Length > 0)
                {
                    npcData = System.Array.Find(allNPCs, n => n.npcID == npcID) ?? allNPCs[0];
                }
            }

            if (VendorUI.Instance == null || npcData == null) return;

            if (merchantNpc == null || merchantNpc.npcData != npcData)
            {
                merchantNpc = FindAnyObjectByType<NPCController>();
            }

            if (merchantNpc != null)
            {
                VendorUI.Instance.OpenForNPC(merchantNpc);
            }
        }
    }

    /// <summary>
    /// Interacción al tocar el mostrador principal
    /// </summary>
    public class ShopCounterInteraction : MonoBehaviour, IInteractable
    {
        public ShopInteriorController controller;
        public string InteractionPrompt => "🏪 Atender en Mostrador\n[Tocar para Comprar]";
        public bool CanInteract => true;

        public void Interact()
        {
            controller?.OpenTrade();
        }
    }

    /// <summary>
    /// Disparador en la puerta de salida para regresar a la villa exterior
    /// </summary>
    public class ShopExitDoorTrigger : MonoBehaviour, IInteractable
    {
        public string InteractionPrompt => "🚪 Salir a la Villa\n[Tocar]";
        public bool CanInteract => true;

        public void Interact()
        {
            ShopTransitionManager.ExitShop();
        }

        private void OnTriggerEnter2D(Collider2D col)
        {
            if (col != null && col.CompareTag("Player"))
            {
                Interact();
            }
        }
    }
}
