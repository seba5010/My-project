using UnityEngine;
using UnityEditor;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Editor script para crear los prefabs de OrderBoard y NarrativeBubble.
    /// Ejecutar desde Unity: Tools > Villa del Chef > Create OrderBoard Prefabs
    /// </summary>
    public class CreateOrderBoardPrefabs
    {
        private const string PREFABS_PATH = "Assets/_Projet/Prefabs/UI/";

        [MenuItem("Tools/Villa del Chef/Create OrderBoard Prefabs")]
        public static void CreatePrefabs()
        {
            EnsurePrefabsFolder();

            CreateOrderBoardCanvasPrefab();
            CreateOrderCardPrefab();
            CreateNarrativeBubblePrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CreateOrderBoardPrefabs] Prefabs creados exitosamente en " + PREFABS_PATH);
        }

        private static void EnsurePrefabsFolder()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Projet/Prefabs"))
            {
                AssetDatabase.CreateFolder("Assets/_Projet", "Prefabs");
            }
            if (!AssetDatabase.IsValidFolder("Assets/_Projet/Prefabs/UI"))
            {
                AssetDatabase.CreateFolder("Assets/_Projet/Prefabs", "UI");
            }
        }

        private static void CreateOrderBoardCanvasPrefab()
        {
            GameObject canvasGO = new GameObject("OrderBoardCanvas");
            
            // Canvas
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200;

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGO.AddComponent<GraphicRaycaster>();
            canvasGO.AddComponent<SafeAreaFitter>();

            // Panel raíz
            GameObject panelRoot = new GameObject("PanelRoot");
            panelRoot.transform.SetParent(canvasGO.transform, false);
            var panelRect = panelRoot.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = new Vector2(20, 20);
            panelRect.offsetMax = new Vector2(-20, -20);

            var panelImage = panelRoot.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.035f, 0.016f, 0.35f);
            panelImage.raycastTarget = true;

            // Panel principal
            GameObject boardPanel = new GameObject("OrderBoardPanel");
            boardPanel.transform.SetParent(panelRoot.transform, false);
            var boardRect = boardPanel.AddComponent<RectTransform>();
            boardRect.anchorMin = new Vector2(0.5f, 0.5f);
            boardRect.anchorMax = new Vector2(0.5f, 0.5f);
            boardRect.pivot = new Vector2(0.5f, 0.5f);
            boardRect.sizeDelta = new Vector2(520, 720);

            var boardImage = boardPanel.AddComponent<Image>();
            boardImage.color = new Color(0.98f, 0.95f, 0.88f, 0.98f);
            boardImage.type = Image.Type.Sliced;
            var boardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Phone/ui_phone_card_9slice.png");
            if (boardSprite != null) boardImage.sprite = boardSprite;

            var canvasGroup = boardPanel.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;

            var vlg = boardPanel.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 12;
            vlg.padding = new RectOffset(16, 16, 16, 16);

            // Header
            GameObject header = CreateHeader(boardPanel.transform);
            
            // ScrollView
            GameObject scrollView = CreateScrollView(boardPanel.transform);
            
            // Footer
            GameObject footer = CreateFooter(boardPanel.transform);

            // OrderBoardUI component
            var boardUI = canvasGO.AddComponent<OrderBoardUI>();
            boardUI.panelRoot = boardPanel;
            boardUI.contentContainer = scrollView.transform.Find("Viewport/Content") as RectTransform;
            boardUI.scrollRect = scrollView.GetComponent<ScrollRect>();
            boardUI.panelCanvasGroup = canvasGroup;
            boardUI.closeButton = header.transform.Find("CloseButton")?.GetComponent<Button>();
            boardUI.titleText = header.transform.Find("TitleText")?.GetComponent<Text>();
            boardUI.ordersCountText = footer.transform.Find("OrdersCountText")?.GetComponent<Text>();

            // Save prefab
            string prefabPath = PREFABS_PATH + "OrderBoardCanvas.prefab";
            PrefabUtility.SaveAsPrefabAsset(canvasGO, prefabPath);
            UnityEngine.Object.DestroyImmediate(canvasGO);
        }

        private static GameObject CreateHeader(Transform parent)
        {
            GameObject header = new GameObject("Header");
            header.transform.SetParent(parent, false);
            var headerRect = header.AddComponent<RectTransform>();
            headerRect.sizeDelta = new Vector2(0, 50);

            var hlg = header.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleCenter;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 10;

            // Título
            GameObject titleGO = new GameObject("TitleText");
            titleGO.transform.SetParent(header.transform, false);
            var titleText = titleGO.AddComponent<Text>();
            titleText.text = "PIZARRA DE COMANDAS";
            titleText.font = UIFontHelper.GetCozyFont();
            titleText.fontSize = 22;
            titleText.fontStyle = FontStyle.Bold;
            titleText.alignment = TextAnchor.MiddleCenter;
            titleText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(titleText, 22, UIDesignTheme.ColorTextDark, true);

            var titleLayout = titleGO.AddComponent<LayoutElement>();
            titleLayout.flexibleWidth = 1;

            // Botón cerrar
            GameObject closeBtnGO = new GameObject("CloseButton");
            closeBtnGO.transform.SetParent(header.transform, false);
            var closeRect = closeBtnGO.AddComponent<RectTransform>();
            closeRect.sizeDelta = new Vector2(44, 44);

            var closeImg = closeBtnGO.AddComponent<Image>();
            closeImg.color = UIDesignTheme.ColorWoodBase;
            var closeSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Phone/ui_phone_card_9slice.png");
            if (closeSprite != null) closeImg.sprite = closeSprite;

            var closeBtn = closeBtnGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            UIFontHelper.SetupButton(closeBtn, 1.05f, 0.95f);

            GameObject closeIconGO = new GameObject("Icon");
            closeIconGO.transform.SetParent(closeBtnGO.transform, false);
            var closeIconText = closeIconGO.AddComponent<Text>();
            closeIconText.text = "✕";
            closeIconText.font = UIFontHelper.GetCozyFont();
            closeIconText.fontSize = 20;
            closeIconText.fontStyle = FontStyle.Bold;
            closeIconText.alignment = TextAnchor.MiddleCenter;
            closeIconText.color = Color.white;
            UIFontHelper.ApplyCozyStyle(closeIconText, 20, Color.white, true);
            var closeIconRect = closeIconGO.GetComponent<RectTransform>();
            closeIconRect.sizeDelta = new Vector2(44, 44);

            return header;
        }

        private static GameObject CreateScrollView(Transform parent)
        {
            GameObject scrollViewGO = new GameObject("ScrollView");
            scrollViewGO.transform.SetParent(parent, false);
            var scrollRect = scrollViewGO.AddComponent<RectTransform>();
            scrollRect.anchorMin = new Vector2(0, 0);
            scrollRect.anchorMax = new Vector2(1, 1);
            scrollRect.offsetMin = new Vector2(0, 0);
            scrollRect.offsetMax = new Vector2(0, -50);

            var scrollViewImage = scrollViewGO.AddComponent<Image>();
            scrollViewImage.color = Color.clear;
            scrollViewImage.raycastTarget = false;

            var scrollRectComp = scrollViewGO.AddComponent<ScrollRect>();
            scrollRectComp.horizontal = false;
            scrollRectComp.vertical = true;
            scrollRectComp.movementType = ScrollRect.MovementType.Clamped;
            scrollRectComp.scrollSensitivity = 40f;

            // Viewport
            GameObject viewportGO = new GameObject("Viewport");
            viewportGO.transform.SetParent(scrollViewGO.transform, false);
            var viewportRect = viewportGO.AddComponent<RectTransform>();
            viewportRect.anchorMin = Vector2.zero;
            viewportRect.anchorMax = Vector2.one;
            viewportRect.offsetMin = Vector2.zero;
            viewportRect.offsetMax = Vector2.zero;

            var viewportImage = viewportGO.AddComponent<Image>();
            viewportImage.color = Color.clear;
            viewportImage.raycastTarget = false;
            viewportGO.AddComponent<RectMask2D>();

            // Content
            GameObject contentGO = new GameObject("Content");
            contentGO.transform.SetParent(viewportGO.transform, false);
            var contentRect = contentGO.AddComponent<RectTransform>();
            contentRect.anchorMin = new Vector2(0, 1);
            contentRect.anchorMax = new Vector2(1, 1);
            contentRect.pivot = new Vector2(0.5f, 1f);
            contentRect.offsetMin = Vector2.zero;
            contentRect.offsetMax = Vector2.zero;

            var contentVlg = contentGO.AddComponent<VerticalLayoutGroup>();
            contentVlg.childAlignment = TextAnchor.UpperCenter;
            contentVlg.childControlWidth = true;
            contentVlg.childControlHeight = true;
            contentVlg.childForceExpandWidth = true;
            contentVlg.childForceExpandHeight = false;
            contentVlg.spacing = 10;
            contentVlg.padding = new RectOffset(8, 8, 8, 16);

            var csf = contentGO.AddComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            scrollRectComp.content = contentRect;
            scrollRectComp.viewport = viewportRect;

            return scrollViewGO;
        }

        private static GameObject CreateFooter(Transform parent)
        {
            GameObject footer = new GameObject("Footer");
            footer.transform.SetParent(parent, false);
            var footerRect = footer.AddComponent<RectTransform>();
            footerRect.sizeDelta = new Vector2(0, 40);

            GameObject countGO = new GameObject("OrdersCountText");
            countGO.transform.SetParent(footer.transform, false);
            var countRect = countGO.AddComponent<RectTransform>();
            countRect.anchorMin = Vector2.zero;
            countRect.anchorMax = Vector2.one;
            countRect.offsetMin = Vector2.zero;
            countRect.offsetMax = Vector2.zero;

            var countText = countGO.AddComponent<Text>();
            countText.text = "Sin comandas pendientes";
            countText.font = UIFontHelper.GetModernFont();
            countText.fontSize = 14;
            countText.alignment = TextAnchor.MiddleCenter;
            countText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(countText, 14, UIDesignTheme.ColorTextDark, false);

            return footer;
        }

        private static void CreateOrderCardPrefab()
        {
            GameObject cardGO = new GameObject("OrderCard");
            
            var cardRect = cardGO.AddComponent<RectTransform>();
            cardRect.sizeDelta = new Vector2(480, 120);

            var cardImage = cardGO.AddComponent<Image>();
            cardImage.color = Color.white;
            cardImage.type = Image.Type.Sliced;
            var cardSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Phone/ui_phone_card_9slice.png");
            if (cardSprite != null) cardImage.sprite = cardSprite;

            var cardLayout = cardGO.AddComponent<LayoutElement>();
            cardLayout.minHeight = 120;
            cardLayout.preferredHeight = 120;
            cardLayout.flexibleWidth = 1;

            var cardHlg = cardGO.AddComponent<HorizontalLayoutGroup>();
            cardHlg.childAlignment = TextAnchor.MiddleLeft;
            cardHlg.childControlWidth = true;
            cardHlg.childControlHeight = true;
            cardHlg.childForceExpandWidth = false;
            cardHlg.childForceExpandHeight = true;
            cardHlg.spacing = 12;
            cardHlg.padding = new RectOffset(12, 12, 10, 10);

            // Columna izquierda
            GameObject leftCol = CreateLeftColumn(cardGO.transform);
            
            // Columna centro
            GameObject centerCol = CreateCenterColumn(cardGO.transform);
            
            // Columna derecha
            GameObject rightCol = CreateRightColumn(cardGO.transform);

            // OrderCardUI component
            var cardUI = cardGO.AddComponent<OrderCardUI>();
            cardUI.tableNumberText = leftCol.transform.Find("TableNumberText")?.GetComponent<Text>();
            cardUI.customerNameText = leftCol.transform.Find("CustomerNameText")?.GetComponent<Text>();
            cardUI.dishSpriteImage = centerCol.transform.Find("DishSpriteImage")?.GetComponent<Image>();
            cardUI.recipeNameText = centerCol.transform.Find("RecipeNameText")?.GetComponent<Text>();
            cardUI.stateText = rightCol.transform.Find("StateText")?.GetComponent<Text>();
            cardUI.patienceTimeText = rightCol.transform.Find("PatienceTimeText")?.GetComponent<Text>();
            cardUI.stateColorIndicator = rightCol.transform.Find("StateColorIndicator")?.GetComponent<Image>();
            cardUI.priorityText = rightCol.transform.Find("PriorityText")?.GetComponent<Text>();
            cardUI.viewTableButton = rightCol.transform.Find("ViewTableButton")?.GetComponent<Button>();

            // Save prefab
            string prefabPath = PREFABS_PATH + "OrderCard.prefab";
            PrefabUtility.SaveAsPrefabAsset(cardGO, prefabPath);
            UnityEngine.Object.DestroyImmediate(cardGO);
        }

        private static GameObject CreateLeftColumn(Transform parent)
        {
            GameObject leftCol = new GameObject("LeftColumn");
            leftCol.transform.SetParent(parent, false);
            var leftVlg = leftCol.AddComponent<VerticalLayoutGroup>();
            leftVlg.childAlignment = TextAnchor.MiddleLeft;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;
            leftVlg.childForceExpandWidth = true;
            leftVlg.childForceExpandHeight = false;
            leftVlg.spacing = 4;
            var leftLayout = leftCol.AddComponent<LayoutElement>();
            leftLayout.flexibleWidth = 1;
            leftLayout.minWidth = 200;

            // Mesa
            GameObject tableGO = new GameObject("TableNumberText");
            tableGO.transform.SetParent(leftCol.transform, false);
            var tableText = tableGO.AddComponent<Text>();
            tableText.text = "Mesa 1";
            tableText.font = UIFontHelper.GetCozyFont();
            tableText.fontSize = 16;
            tableText.fontStyle = FontStyle.Bold;
            tableText.alignment = TextAnchor.MiddleLeft;
            tableText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(tableText, 16, UIDesignTheme.ColorTextDark, true);

            // Cliente
            GameObject customerGO = new GameObject("CustomerNameText");
            customerGO.transform.SetParent(leftCol.transform, false);
            var customerText = customerGO.AddComponent<Text>();
            customerText.text = "Comensal";
            customerText.font = UIFontHelper.GetModernFont();
            customerText.fontSize = 14;
            customerText.alignment = TextAnchor.MiddleLeft;
            customerText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(customerText, 14, UIDesignTheme.ColorTextDark, false);

            return leftCol;
        }

        private static GameObject CreateCenterColumn(Transform parent)
        {
            GameObject centerCol = new GameObject("CenterColumn");
            centerCol.transform.SetParent(parent, false);
            var centerVlg = centerCol.AddComponent<VerticalLayoutGroup>();
            centerVlg.childAlignment = TextAnchor.MiddleCenter;
            centerVlg.childControlWidth = true;
            centerVlg.childControlHeight = true;
            centerVlg.childForceExpandWidth = false;
            centerVlg.childForceExpandHeight = false;
            centerVlg.spacing = 4;
            var centerLayout = centerCol.AddComponent<LayoutElement>();
            centerLayout.minWidth = 100;
            centerLayout.preferredWidth = 100;

            // Sprite plato
            GameObject dishGO = new GameObject("DishSpriteImage");
            dishGO.transform.SetParent(centerCol.transform, false);
            var dishRect = dishGO.AddComponent<RectTransform>();
            dishRect.sizeDelta = new Vector2(64, 64);
            var dishImage = dishGO.AddComponent<Image>();
            dishImage.preserveAspect = true;
            dishImage.raycastTarget = false;
            var dishLayout = dishGO.AddComponent<LayoutElement>();
            dishLayout.minWidth = 64;
            dishLayout.minHeight = 64;
            dishLayout.preferredWidth = 64;
            dishLayout.preferredHeight = 64;

            // Receta
            GameObject recipeGO = new GameObject("RecipeNameText");
            recipeGO.transform.SetParent(centerCol.transform, false);
            var recipeText = recipeGO.AddComponent<Text>();
            recipeText.text = "Completo Italiano";
            recipeText.font = UIFontHelper.GetCozyFont();
            recipeText.fontSize = 13;
            recipeText.alignment = TextAnchor.MiddleCenter;
            recipeText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(recipeText, 13, UIDesignTheme.ColorTextDark, true);
            recipeText.resizeTextForBestFit = true;
            recipeText.resizeTextMinSize = 10;
            recipeText.resizeTextMaxSize = 14;

            return centerCol;
        }

        private static GameObject CreateRightColumn(Transform parent)
        {
            GameObject rightCol = new GameObject("RightColumn");
            rightCol.transform.SetParent(parent, false);
            var rightVlg = rightCol.AddComponent<VerticalLayoutGroup>();
            rightVlg.childAlignment = TextAnchor.MiddleRight;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandWidth = false;
            rightVlg.childForceExpandHeight = true;
            rightVlg.spacing = 6;
            var rightLayout = rightCol.AddComponent<LayoutElement>();
            rightLayout.minWidth = 140;
            rightLayout.preferredWidth = 140;

            // Indicador estado
            GameObject stateIndicatorGO = new GameObject("StateColorIndicator");
            stateIndicatorGO.transform.SetParent(rightCol.transform, false);
            var stateIndRect = stateIndicatorGO.AddComponent<RectTransform>();
            stateIndRect.sizeDelta = new Vector2(12, 12);
            var stateIndImage = stateIndicatorGO.AddComponent<Image>();
            stateIndImage.color = UIDesignTheme.ColorSuccess;
            var circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/ui_circle_white.png");
            if (circleSprite != null) stateIndImage.sprite = circleSprite;

            // Estado texto
            GameObject stateGO = new GameObject("StateText");
            stateGO.transform.SetParent(rightCol.transform, false);
            var stateText = stateGO.AddComponent<Text>();
            stateText.text = "Pendiente";
            stateText.font = UIFontHelper.GetCozyFont();
            stateText.fontSize = 14;
            stateText.fontStyle = FontStyle.Bold;
            stateText.alignment = TextAnchor.MiddleRight;
            stateText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(stateText, 14, UIDesignTheme.ColorTextDark, true);

            // Timer paciencia
            GameObject timerGO = new GameObject("PatienceTimeText");
            timerGO.transform.SetParent(rightCol.transform, false);
            var timerText = timerGO.AddComponent<Text>();
            timerText.text = "02:30";
            timerText.font = UIFontHelper.GetModernFont();
            timerText.fontSize = 16;
            timerText.fontStyle = FontStyle.Bold;
            timerText.alignment = TextAnchor.MiddleRight;
            timerText.color = UIDesignTheme.ColorWarning;
            UIFontHelper.ApplyCozyStyle(timerText, 16, UIDesignTheme.ColorWarning, true);

            // Prioridad
            GameObject priorityGO = new GameObject("PriorityText");
            priorityGO.transform.SetParent(rightCol.transform, false);
            var priorityText = priorityGO.AddComponent<Text>();
            priorityText.text = "Pri: 850";
            priorityText.font = UIFontHelper.GetModernFont();
            priorityText.fontSize = 11;
            priorityText.alignment = TextAnchor.MiddleRight;
            priorityText.color = new Color(0.4f, 0.3f, 0.2f, 1f);
            UIFontHelper.ApplyCozyStyle(priorityText, 11, new Color(0.4f, 0.3f, 0.2f, 1f), false);

            // Botón Ver mesa
            GameObject btnGO = new GameObject("ViewTableButton");
            btnGO.transform.SetParent(rightCol.transform, false);
            var btnRect = btnGO.AddComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(120, 44);
            var btnImg = btnGO.AddComponent<Image>();
            btnImg.color = UIDesignTheme.ColorAccentWarm;
            var btnSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Phone/ui_phone_card_9slice.png");
            if (btnSprite != null) btnImg.sprite = btnSprite;
            var btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

            GameObject btnTextGO = new GameObject("Label");
            btnTextGO.transform.SetParent(btnGO.transform, false);
            var btnText = btnTextGO.AddComponent<Text>();
            btnText.text = "Ver mesa";
            btnText.font = UIFontHelper.GetCozyFont();
            btnText.fontSize = 14;
            btnText.fontStyle = FontStyle.Bold;
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = Color.white;
            UIFontHelper.ApplyCozyStyle(btnText, 14, Color.white, true);
            var btnTextRect = btnTextGO.GetComponent<RectTransform>();
            btnTextRect.sizeDelta = new Vector2(120, 44);

            return rightCol;
        }

        private static void CreateNarrativeBubblePrefab()
        {
            GameObject bubbleGO = new GameObject("NarrativeBubble");
            
            // Background
            var bg = bubbleGO.AddComponent<SpriteRenderer>();
            bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/HUD/bubble_thought_customer.png");
            if (bg.sprite == null) 
                bg.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Phone/ui_chat_bubble_in_9slice.png");
            bg.color = new Color(0.98f, 0.95f, 0.88f, 0.95f);
            bg.sortingOrder = 30;

            // TextMesh
            GameObject textGO = new GameObject("NarrativeText");
            textGO.transform.SetParent(bubbleGO.transform, false);
            var textMesh = textGO.AddComponent<TextMesh>();
            textMesh.font = UIFontHelper.GetCozyFont();
            textMesh.fontSize = 28;
            textMesh.characterSize = 0.055f;
            textMesh.fontStyle = FontStyle.Normal;
            textMesh.alignment = TextAlignment.Center;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.color = new Color(0.12f, 0.08f, 0.04f, 1f);
            textMesh.richText = true;
            textMesh.lineSpacing = 1.15f;

            var meshRenderer = textGO.GetComponent<MeshRenderer>();
            meshRenderer.sortingOrder = 31;

            // Icono
            GameObject iconGO = new GameObject("NarrativeIcon");
            iconGO.transform.SetParent(bubbleGO.transform, false);
            var iconRenderer = iconGO.AddComponent<SpriteRenderer>();
            iconRenderer.sortingOrder = 32;
            iconRenderer.enabled = false;

            // CanvasGroup para fade
            var canvasGroup = bubbleGO.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;

            // Save prefab
            string prefabPath = PREFABS_PATH + "NarrativeBubble.prefab";
            PrefabUtility.SaveAsPrefabAsset(bubbleGO, prefabPath);
            UnityEngine.Object.DestroyImmediate(bubbleGO);
        }
    }
}
