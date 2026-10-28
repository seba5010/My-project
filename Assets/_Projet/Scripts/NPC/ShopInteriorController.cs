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
    /// Controlador integral de la escena interior de las tiendas fijas de la villa (04_ShopInterior).
    /// Implementa el Estándar Canónico de Edificios Comerciales (Regla R22):
    /// - Pisos temáticos por rubro (terracota, checker de carnicería, parquet, damero marino, roble, etc.).
    /// - Muros visuales con molduras superiores, zócalos, cuadros coloniales y faroles elquinos.
    /// - Mostrador principal de madera equipado con Caja Registradora clásica y Balanza de mostrador.
    /// - Vendedor especializado ubicado detrás del mostrador (Elena, Bruno, Tomás, Lucas, Sofía, Amelia, etc.).
    /// - Mobiliario e insumos específicos por tienda (cajones de frutas/verduras, vitrina de carnes, canastos de pan, batea con hielo y pescados, hormas de queso, vajilla de greda, frascos de especias).
    /// - Puerta y tapete de salida hacia la villa exterior.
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

            if (string.IsNullOrEmpty(shopID)) shopID = "shop_elena";
            if (string.IsNullOrEmpty(shopName)) shopName = "Verdulería de Elena";
            if (string.IsNullOrEmpty(npcID)) npcID = "elena";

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

            // 1. Piso temático según el rubro del establecimiento
            BuildThemedFloor(roomRoot);

            // 2. Muros visuales perimetrales (norte, sur, laterales) con molduras y zócalos
            BuildVisualWalls(roomRoot);

            // 3. Mostrador principal de atención con Caja Registradora y Balanza
            BuildCounterWithCashRegisterAndScale(roomRoot);

            // 4. Mobiliario e insumos temáticos convenientes del comercio
            BuildThemedFurnitureAndSupplies(roomRoot);

            // 5. Puerta y tapete de salida hacia la villa
            BuildExitDoor(roomRoot);
        }

        private void BuildThemedFloor(GameObject parent)
        {
            string s = shopID.ToLower();
            string floorSpritePath;

            if (s.Contains("elena") || s.Contains("agricola") || s.Contains("verduleria"))
            {
                floorSpritePath = "Construction/Floors/floor_clay_terracotta"; // Terracota campesina
            }
            else if (s.Contains("bruno") || s.Contains("carniceria"))
            {
                floorSpritePath = "Environment/Tiles/floor_kitchen_checker"; // Damero higiénico blanco/gris
            }
            else if (s.Contains("tomas") || s.Contains("panaderia") || s.Contains("molino"))
            {
                floorSpritePath = "Construction/Floors/floor_parquet_fine"; // Parquet dorado de panadería
            }
            else if (s.Contains("marina") || s.Contains("lucas") || s.Contains("pescaderia"))
            {
                floorSpritePath = "Construction/Floors/floor_checker_blue"; // Damero azul marino
            }
            else if (s.Contains("sofia") || s.Contains("queseria"))
            {
                floorSpritePath = "Environment/Tiles/floor_wood_oak"; // Roble claro lechero
            }
            else if (s.Contains("amelia") || s.Contains("bazar"))
            {
                floorSpritePath = "Environment/Tiles/floor_restaurant_wood"; // Madera noble colonial
            }
            else
            {
                floorSpritePath = "Environment/Tiles/floor_terracotta"; // Greda cocida tradicional
            }

            Sprite floorSprite = LoadSprite(floorSpritePath);

            if (floorSprite != null)
            {
                GameObject floorGO = new GameObject("Shop_Themed_Floor");
                floorGO.transform.SetParent(parent.transform, false);
                floorGO.transform.position = new Vector3(0f, 0.5f, 0f);
                SpriteRenderer fsr = floorGO.AddComponent<SpriteRenderer>();
                fsr.sprite = floorSprite;
                fsr.drawMode = SpriteDrawMode.Tiled;
                fsr.size = new Vector2(16f, 12f);
                fsr.sortingOrder = -50;
            }
        }

        private void BuildVisualWalls(GameObject parent)
        {
            string s = shopID.ToLower();
            string wallPath;

            if (s.Contains("elena") || s.Contains("verduleria"))
            {
                wallPath = "Construction/wall_sage_green"; // Verde salvia fresco
            }
            else if (s.Contains("bruno") || s.Contains("carniceria"))
            {
                wallPath = "Construction/wall_plaster_white"; // Blanco pulcro carnicero
            }
            else if (s.Contains("tomas") || s.Contains("panaderia"))
            {
                wallPath = "Construction/wall_warm_terracotta"; // Terracota cálida de horno
            }
            else if (s.Contains("marina") || s.Contains("lucas") || s.Contains("pescaderia"))
            {
                wallPath = "Construction/wall_navy_blue"; // Azul ultramar marino
            }
            else if (s.Contains("sofia") || s.Contains("queseria"))
            {
                wallPath = "Construction/Walls/wall_adobe_rustic"; // Adobe colonial
            }
            else if (s.Contains("amelia") || s.Contains("bazar"))
            {
                wallPath = "Construction/wall_wood_rustic"; // Madera noble de artesanía
            }
            else
            {
                wallPath = "Construction/wall_warm_terracotta"; // Arcilla especiada
            }

            Sprite wallSprite = LoadSprite(wallPath);
            Sprite borderSprite = LoadSprite("Construction/border_restaurant_wall");

            // 1. Muro norte visual de fondo (X: -8..8, Y: 4.8..6.8)
            if (wallSprite != null)
            {
                GameObject northWallVisual = new GameObject("North_Wall_Visual");
                northWallVisual.transform.SetParent(parent.transform, false);
                northWallVisual.transform.position = new Vector3(0f, 5.8f, 0f);
                SpriteRenderer nsr = northWallVisual.AddComponent<SpriteRenderer>();
                nsr.sprite = wallSprite;
                nsr.drawMode = SpriteDrawMode.Tiled;
                nsr.size = new Vector2(16.5f, 2.5f);
                nsr.sortingOrder = -20;
            }

            // Moldura superior de remate colonial
            if (borderSprite != null)
            {
                GameObject borderGO = new GameObject("North_Wall_Border");
                borderGO.transform.SetParent(parent.transform, false);
                borderGO.transform.position = new Vector3(0f, 6.9f, 0f);
                SpriteRenderer bsr = borderGO.AddComponent<SpriteRenderer>();
                bsr.sprite = borderSprite;
                bsr.drawMode = SpriteDrawMode.Tiled;
                bsr.size = new Vector2(16.5f, 0.6f);
                bsr.sortingOrder = -15;
            }

            // Decoraciones de pared (Cuadro de campo y faroles de iluminación indirecta)
            Sprite paintingSprite = LoadSprite("Furniture/Decorations/deco_wall_painting_country");
            if (paintingSprite != null)
            {
                GameObject paintingGO = new GameObject("Deco_Wall_Painting");
                paintingGO.transform.SetParent(parent.transform, false);
                paintingGO.transform.position = new Vector3(-3.2f, 5.8f, 0f);
                SpriteRenderer psr = paintingGO.AddComponent<SpriteRenderer>();
                psr.sprite = paintingSprite;
                psr.sortingOrder = -10;
            }

            Sprite lanternSprite = LoadSprite("Furniture/Decorations/Lote05/wall_lantern_elqui")
                                ?? LoadSprite("Furniture/Decorations/prop_wall_sconce_lit");
            if (lanternSprite != null)
            {
                for (int lx = -6; lx <= 6; lx += 12)
                {
                    GameObject lanternGO = new GameObject($"Wall_Lantern_{lx}");
                    lanternGO.transform.SetParent(parent.transform, false);
                    lanternGO.transform.position = new Vector3(lx, 5.9f, 0f);
                    SpriteRenderer lsr = lanternGO.AddComponent<SpriteRenderer>();
                    lsr.sprite = lanternSprite;
                    lsr.sortingOrder = -5; // Detrás de cualquier mueble según Regla 10
                }
            }

            // 2. Colisionadores físicos perimetrales
            // Muro norte sólido
            GameObject topWall = new GameObject("Wall_Top_Collider");
            topWall.transform.SetParent(parent.transform, false);
            topWall.transform.position = new Vector3(0f, 6.2f, 0f);
            var colTop = topWall.AddComponent<BoxCollider2D>();
            colTop.size = new Vector2(18f, 1f);

            // Muro sur (lado inferior) con apertura para la puerta central en X = 0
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

        private void BuildCounterWithCashRegisterAndScale(GameObject parent)
        {
            // 1. Mostrador principal de madera (4.5 unidades de ancho, ubicado en Y = 0.5)
            Sprite counterSprite = LoadSprite("Furniture/Counters/counter_delivery")
                                ?? LoadSprite("Furniture/Kitchen/Stations/Lote03/counter_service_steel_v2_front")
                                ?? LoadSprite("Furniture/Kitchen/Stations/counter_service_steel");

            GameObject counterGO = new GameObject("Mostrador_Principal");
            counterGO.transform.SetParent(parent.transform, false);
            counterGO.transform.position = new Vector3(0f, 0.5f, 0f);

            SpriteRenderer csr = counterGO.AddComponent<SpriteRenderer>();
            csr.sprite = counterSprite;
            csr.sortingOrder = 5;

            var col = counterGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(4.5f, 1.2f);
            col.offset = new Vector2(0f, 0f);

            var counterTrigger = counterGO.AddComponent<ShopCounterInteraction>();
            counterTrigger.controller = this;

            // 2. Caja Registradora Oficial (Cash Register)
            Sprite registerSprite = LoadSprite("Furniture/prop_caja_registradora")
                                 ?? LoadSprite("Furniture/Decorations/prop_caja_registradora");
            if (registerSprite != null)
            {
                GameObject registerGO = new GameObject("Caja_Registradora_Comercial");
                registerGO.transform.SetParent(counterGO.transform, false);
                registerGO.transform.localPosition = new Vector3(1.3f, 0.45f, 0f);
                registerGO.transform.localScale = new Vector3(1.15f, 1.15f, 1f);

                SpriteRenderer rsr = registerGO.AddComponent<SpriteRenderer>();
                rsr.sprite = registerSprite;
                rsr.sortingOrder = 8; // Sobre el mostrador
            }

            // 3. Balanza de Mostrador (Merchant Scale)
            Sprite scaleSprite = LoadSprite("Furniture/prop_balanza_mostrador")
                              ?? LoadSprite("Furniture/Decorations/prop_balanza_mostrador");
            if (scaleSprite != null)
            {
                GameObject scaleGO = new GameObject("Balanza_Mostrador");
                scaleGO.transform.SetParent(counterGO.transform, false);
                scaleGO.transform.localPosition = new Vector3(-1.3f, 0.42f, 0f);
                scaleGO.transform.localScale = new Vector3(1.1f, 1.1f, 1f);

                SpriteRenderer ssr = scaleGO.AddComponent<SpriteRenderer>();
                ssr.sprite = scaleSprite;
                ssr.sortingOrder = 8; // Sobre el mostrador
            }

            // 4. Comerciante especializado detrás del mostrador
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
            nsr.sortingOrder = 4; // Detrás del mostrador (order 5)
            if (npcData != null)
            {
                nsr.sprite = npcData.worldSprite ?? npcData.portrait;
            }

            var npcCtrl = npcGO.AddComponent<NPCController>();
            npcCtrl.npcData = npcData;
            merchantNpc = npcCtrl;

            // Letrero indicador flotante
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

        private void BuildThemedFurnitureAndSupplies(GameObject parent)
        {
            GameObject furnitureRoot = new GameObject("Themed_Furniture_And_Supplies");
            furnitureRoot.transform.SetParent(parent.transform, false);

            Sprite shelfSprite = LoadSprite("Furniture/Kitchen/Lote04/shelf_pantry_wood_front")
                              ?? LoadSprite("Furniture/Decorations/deco_bookshelf_wood");

            List<string> foodAssetPaths = GetThemedFoodSprites();

            // 1. Estante principal izquierdo (Pared Oeste, X = -5.2, Y = 3.8)
            CreateDisplayShelf(furnitureRoot, shelfSprite, new Vector3(-5.2f, 3.8f, 0f), "Estante_Izquierdo", foodAssetPaths, 0, 3);

            // 2. Estante principal derecho (Pared Este, X = 5.2, Y = 3.8)
            CreateDisplayShelf(furnitureRoot, shelfSprite, new Vector3(5.2f, 3.8f, 0f), "Estante_Derecho", foodAssetPaths, 3, 6);

            // 3. Vitrina central de fondo (Detrás del comerciante, X = 0, Y = 4.8)
            CreateDisplayShelf(furnitureRoot, shelfSprite, new Vector3(0f, 4.8f, 0f), "Vitrina_Fondo", foodAssetPaths, 6, 9);

            // 4. Mobiliario especializado según la tienda
            BuildSpecificStoreProps(furnitureRoot);
        }

        private void BuildSpecificStoreProps(GameObject parent)
        {
            string s = shopID.ToLower();

            if (s.Contains("elena") || s.Contains("verduleria"))
            {
                // Plantas decorativas y canasto
                PlaceDecoration(parent, "Furniture/Plants/plant_monstera", new Vector3(-6.8f, 1.0f, 0f), 0.9f);
                PlaceDecoration(parent, "Furniture/Plants/plant_potted", new Vector3(6.8f, 1.0f, 0f), 0.9f);
            }
            else if (s.Contains("bruno") || s.Contains("carniceria"))
            {
                // Mesa de carnicero y congelador
                PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_freezer", new Vector3(-6.5f, 1.5f, 0f), 1.0f);
                PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_prep_table_steel", new Vector3(6.5f, 1.5f, 0f), 1.0f);
            }
            else if (s.Contains("tomas") || s.Contains("panaderia"))
            {
                // Horno a la vista y mesa de amasado
                PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_oven_stone", new Vector3(-6.5f, 1.8f, 0f), 1.0f);
                PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_mesaamasado", new Vector3(6.5f, 1.5f, 0f), 1.0f);
            }
            else if (s.Contains("marina") || s.Contains("lucas") || s.Contains("pescaderia"))
            {
                // Fregadero y mesa de preparación
                PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_sink_double", new Vector3(-6.5f, 1.6f, 0f), 1.0f);
                PlaceDecoration(parent, "Furniture/Plants/plant_lavanda", new Vector3(6.8f, 0.8f, 0f), 0.9f);
            }
            else if (s.Contains("sofia") || s.Contains("queseria"))
            {
                // Prensa láctea campesina
                PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_prensalactea", new Vector3(-6.5f, 1.5f, 0f), 1.0f);
                PlaceDecoration(parent, "Furniture/Plants/plant_rosas_rosadas", new Vector3(6.8f, 0.8f, 0f), 0.9f);
            }
            else if (s.Contains("amelia") || s.Contains("bazar"))
            {
                // Carrito de exhibición de artesanías
                PlaceDecoration(parent, "Furniture/Kitchen/Lote04/cart_service_wood_front", new Vector3(-6.5f, 1.2f, 0f), 1.0f);
                PlaceDecoration(parent, "Furniture/Plants/plant_vinedo_trellis", new Vector3(6.8f, 1.2f, 0f), 0.9f);
            }
            else
            {
                // Molino de especias y estante
                PlaceDecoration(parent, "Furniture/Kitchen/Stations/station_molino", new Vector3(-6.5f, 1.5f, 0f), 1.0f);
                PlaceDecoration(parent, "Furniture/Kitchen/Shelves/wall_shelf_spices", new Vector3(6.5f, 1.5f, 0f), 1.0f);
            }
        }

        private void PlaceDecoration(GameObject parent, string spritePath, Vector3 pos, float scale)
        {
            Sprite sp = LoadSprite(spritePath);
            if (sp != null)
            {
                GameObject go = new GameObject($"Deco_{sp.name}");
                go.transform.SetParent(parent.transform, false);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(scale, scale, 1f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sp;
                sr.sortingOrder = 3;

                var col = go.AddComponent<BoxCollider2D>();
                col.size = new Vector2(sp.rect.width / sp.pixelsPerUnit * 0.8f, sp.rect.height / sp.pixelsPerUnit * 0.8f);
            }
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
                list.Add("Food/InUse/Ingredients/Vegetables/ing_zapallo.png");
                list.Add("Food/InUse/Ingredients/Fruits/strawberry.png");
                list.Add("Food/InUse/Ingredients/Fruits/apple_red.png");
                list.Add("Food/InUse/Ingredients/Fruits/watermelon.png");
            }
            else if (s.Contains("bruno") || s.Contains("carniceria"))
            {
                list.Add("Food/InUse/PreparedDishes/95_steak.png");
                list.Add("Food/InUse/Ingredients/Purchasable/10_beef.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_vienesa.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_vacuno_asado.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_pollo_desmenuzado.png");
                list.Add("Food/InUse/PreparedDishes/96_steak_dish.png");
                list.Add("Food/InUse/Ingredients/Purchasable/24_cheese.png");
                list.Add("Food/InUse/Ingredients/Purchasable/10_beef.png");
                list.Add("Food/InUse/PreparedDishes/95_steak.png");
            }
            else if (s.Contains("tomas") || s.Contains("panaderia") || s.Contains("molino"))
            {
                list.Add("Food/InUse/Ingredients/Purchasable/65_loafbread.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_flour_con_polvo.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_masa_amasada.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_huevo_frito.png");
                list.Add("Food/InUse/PreparedDishes/rec_pan_amasado.png");
                list.Add("Food/InUse/PreparedDishes/rec_hallulla.png");
                list.Add("Food/InUse/PreparedDishes/rec_dobladitas.png");
                list.Add("Food/InUse/PreparedDishes/rec_calzones_rotos.png");
                list.Add("Food/InUse/PreparedDishes/rec_kuchen_de_manzana.png");
            }
            else if (s.Contains("marina") || s.Contains("lucas") || s.Contains("pescaderia"))
            {
                list.Add("Food/InUse/PreparedDishes/rec_caldillo_de_congrio.png");
                list.Add("Food/InUse/PreparedDishes/rec_pescado_frito.png");
                list.Add("Food/InUse/PreparedDishes/rec_machas_a_la_parmesana.png");
                list.Add("Food/InUse/PreparedDishes/rec_chupe_de_jaiba.png");
                list.Add("Food/InUse/PreparedDishes/97_sushi.png");
                list.Add("Food/InUse/PreparedDishes/98_sushi_dish.png");
                list.Add("Food/InUse/Ingredients/Fruits/lemon.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_sal.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_palta.png");
            }
            else if (s.Contains("sofia") || s.Contains("queseria"))
            {
                list.Add("Food/InUse/Ingredients/Purchasable/24_cheese.png");
                list.Add("Food/InUse/PreparedDishes/rec_leche_asada.png");
                list.Add("Food/InUse/PreparedDishes/rec_arroz_con_leche.png");
                list.Add("Food/InUse/PreparedDishes/rec_dulce_papaya_elqui.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_mote.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_huesillo.png");
                list.Add("Food/InUse/Ingredients/Purchasable/24_cheese.png");
                list.Add("Food/InUse/PreparedDishes/rec_leche_asada.png");
                list.Add("Food/InUse/Ingredients/Fruits/peach.png");
            }
            else if (s.Contains("amelia") || s.Contains("bazar"))
            {
                list.Add("Food/InUse/Ingredients/Purchasable/ing_aceite_oliva.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_sal.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_oregano.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_merken.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_chimichurri.png");
                list.Add("Food/InUse/PreparedDishes/rec_completo_italiano.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_flour_con_polvo.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_choclo.png");
                list.Add("Food/InUse/Ingredients/Vegetables/ing_tomate.png");
            }
            else
            {
                list.Add("Food/InUse/Ingredients/Purchasable/ing_merken.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_oregano.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_pimienta.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_aji_chileno.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_aji_polvo.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_aceite_oliva.png");
                list.Add("Food/InUse/Ingredients/Purchasable/ing_sal.png");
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

            int count = endIndex - startIndex;
            for (int i = 0; i < count && (startIndex + i) < foodPaths.Count; i++)
            {
                float xOffset = (count == 3) ? (-0.75f + i * 0.75f) : (i == 0 ? -0.65f : 0.65f);
                string path = foodPaths[startIndex + i];
                Sprite foodSprite = LoadSprite(path.Replace(".png", ""));

                if (foodSprite != null)
                {
                    GameObject itemGO = new GameObject($"FoodItem_{startIndex + i}");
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

            Sprite doorSprite = LoadSprite("Environment/Decorations/door_restaurant_double");
            if (doorSprite != null)
            {
                SpriteRenderer dsr = exitGO.AddComponent<SpriteRenderer>();
                dsr.sprite = doorSprite;
                dsr.sortingOrder = 1;
            }

            var col = exitGO.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.5f, 1.2f);
            col.isTrigger = true;

            exitGO.AddComponent<ShopExitDoorTrigger>();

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
            Sprite woodSprite = LoadSprite("UI/Panels/ui_wood_panel_9slice");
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
            Sprite btnSprite = LoadSprite("UI/Buttons/ui_button_secondary_9slice");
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

        private static Sprite LoadSprite(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
            Sprite sp = Resources.Load<Sprite>(path);
#if UNITY_EDITOR
            if (sp == null)
            {
                string fullPath = "Assets/_Projet/Art/" + path + (path.EndsWith(".png") ? "" : ".png");
                sp = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(fullPath);
            }
#endif
            return sp;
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
