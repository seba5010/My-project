using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Inicializador de la Pizarra de Comandas (OrderBoard).
    /// RuntimeInitializeOnLoadMethod que instancia el prefab OrderBoardCanvas si existe en la escena,
    /// o crea uno programático básico si no existe.
    /// </summary>
    public class OrderBoardInitializer : MonoBehaviour
    {
        private const string ORDER_BOARD_PREFAB_PATH = "UI/OrderBoardCanvas";
        private const string ORDER_CARD_PREFAB_PATH = "UI/OrderCard";
        private const string NARRATIVE_BUBBLE_PREFAB_PATH = "UI/NarrativeBubble";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneListener()
        {
            SceneManager.sceneLoaded -= InitializeOrderBoard;
            SceneManager.sceneLoaded += InitializeOrderBoard;
        }

        private static void InitializeOrderBoard(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "02_Restaurant" && scene.name != "Restaurant") return;

            // El servicio debe estar listo antes de crear la interfaz, incluso sin prefab.
            EnsureComponentsInitialized();

            // Verificar si ya existe un OrderBoardUI en la escena
            var existingBoard = FindAnyObjectByType<OrderBoardUI>();
            if (existingBoard != null)
            {
                Debug.Log("[OrderBoardInitializer] OrderBoardUI ya existe en la escena.");
                return;
            }

            // Intentar cargar prefab desde Resources
            GameObject prefab = Resources.Load<GameObject>(ORDER_BOARD_PREFAB_PATH);
            
            if (prefab != null)
            {
                InstantiateFromPrefab(prefab);
            }
            else
            {
                CreateProgrammaticOrderBoard();
            }
        }

        private static void InstantiateFromPrefab(GameObject prefab)
        {
            GameObject instance = Instantiate(prefab);
            instance.name = "OrderBoardCanvas";
            
            // Asegurar que persista en la escena
            if (Application.isPlaying)
                DontDestroyOnLoad(instance);
            
            var boardUI = instance.GetComponent<OrderBoardUI>();
            if (boardUI == null)
            {
                boardUI = instance.AddComponent<OrderBoardUI>();
            }

            Debug.Log("[OrderBoardInitializer] OrderBoardCanvas instanciado desde prefab.");
        }

        private static void CreateProgrammaticOrderBoard()
        {
            GameObject canvasGO = new GameObject("OrderBoardCanvas");
            if (Application.isPlaying)
                DontDestroyOnLoad(canvasGO);

            // Canvas
            var canvas = canvasGO.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 200; // Encima de HUD pero debajo de teléfono/modales

            var scaler = canvasGO.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;

            // Nace oculto: el raycaster se activa solo al abrir el tablero (sección 4.6.1).
            canvasGO.AddComponent<GraphicRaycaster>().enabled = false;

            // SafeAreaFitter para responsive
            if (canvasGO.GetComponent<SafeAreaFitter>() == null)
                canvasGO.AddComponent<SafeAreaFitter>();

            // Panel raíz
            GameObject panelRoot = new GameObject("PanelRoot");
            panelRoot.transform.SetParent(canvasGO.transform, false);
            var panelRect = panelRoot.AddComponent<RectTransform>();
            panelRect.anchorMin = Vector2.zero;
            panelRect.anchorMax = Vector2.one;
            panelRect.offsetMin = new Vector2(20, 20);
            panelRect.offsetMax = new Vector2(-20, -20);

            // Fondo semitransparente
            var panelImage = panelRoot.AddComponent<Image>();
            panelImage.color = new Color(0.07f, 0.035f, 0.016f, 0.35f); // ColorOverlayDark
            panelImage.raycastTarget = true;

            // Desactivar inicialmente para NO bloquear raycasts a la UI del juego (HUD)
            panelRoot.SetActive(false);

            // Panel principal de la pizarra (centrado, ancho máximo)
            GameObject boardPanel = new GameObject("OrderBoardPanel");
            boardPanel.transform.SetParent(panelRoot.transform, false);
            var boardRect = boardPanel.AddComponent<RectTransform>();
            boardRect.anchorMin = new Vector2(0.5f, 0.5f);
            boardRect.anchorMax = new Vector2(0.5f, 0.5f);
            boardRect.pivot = new Vector2(0.5f, 0.5f);
            boardRect.sizeDelta = new Vector2(520, 720); // 16:9 horizontal, funciona en 20:9 vertical

            var boardImage = boardPanel.AddComponent<Image>();
            boardImage.color = new Color(0.98f, 0.95f, 0.88f, 0.98f); // Pergamino
            boardImage.type = Image.Type.Sliced;
            var boardSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            if (boardSprite != null) boardImage.sprite = boardSprite;

            // CanvasGroup para animaciones
            var canvasGroup = boardPanel.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;

            // Layout vertical
            var vlg = boardPanel.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 12;
            vlg.padding = new RectOffset(16, 16, 16, 16);

            // --- HEADER ---
            GameObject header = CreateHeader(boardPanel.transform);
            
            // --- CONTENIDO (ScrollView) ---
            GameObject scrollView = CreateScrollView(boardPanel.transform);
            
            // --- FOOTER (contador) ---
            GameObject footer = CreateFooter(boardPanel.transform);

            // Agregar OrderBoardUI
            var boardUI = canvasGO.AddComponent<OrderBoardUI>();
            boardUI.backdropRoot = panelRoot;
            boardUI.panelRoot = boardPanel;

            // Al tocar el fondo semitransparente fuera de la pizarra, cerrar
            var backdropBtn = panelRoot.AddComponent<Button>();
            backdropBtn.targetGraphic = panelImage;
            backdropBtn.onClick.AddListener(boardUI.Close);
            boardUI.contentContainer = scrollView.transform.Find("Viewport/Content") as RectTransform;
            boardUI.scrollRect = scrollView.GetComponent<ScrollRect>();
            boardUI.panelCanvasGroup = canvasGroup;
            boardUI.closeButton = (header.transform.Find("CloseButton") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
            boardUI.titleText = (header.transform.Find("TitleText") is var transformRef2 && transformRef2 != null ? transformRef2.GetComponent<Text>() : null);
            boardUI.ordersCountText = (footer.transform.Find("OrdersCountText") is var transformRef3 && transformRef3 != null ? transformRef3.GetComponent<Text>() : null);

            // Cargar prefab de tarjeta
            GameObject cardPrefab = Resources.Load<GameObject>(ORDER_CARD_PREFAB_PATH);
            if (cardPrefab != null)
            {
                boardUI.orderCardPrefab = cardPrefab;
            }
            else
            {
                boardUI.orderCardPrefab = CreateProgrammaticOrderCardPrefab();
            }

            Debug.Log("[OrderBoardInitializer] OrderBoardCanvas creado programáticamente.");
        }

        private static GameObject CreateHeader(Transform parent)
        {
            GameObject header = new GameObject("Header");
            header.transform.SetParent(parent, false);
            var headerRect = header.AddComponent<RectTransform>();
            headerRect.sizeDelta = new Vector2(0, 50);
            var headerLayout = header.AddComponent<LayoutElement>();
            headerLayout.minHeight = 50f;
            headerLayout.preferredHeight = 50f;
            headerLayout.flexibleHeight = 0f;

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
            closeRect.sizeDelta = new Vector2(48, 48);
            var closeLayout = closeBtnGO.AddComponent<LayoutElement>();
            closeLayout.minWidth = 48f;
            closeLayout.preferredWidth = 48f;
            closeLayout.minHeight = 48f;
            closeLayout.preferredHeight = 48f;
            closeLayout.flexibleWidth = 0f;

            var closeImg = closeBtnGO.AddComponent<Image>();
            closeImg.color = UIDesignTheme.ColorWoodBase;
            var closeSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            if (closeSprite != null) closeImg.sprite = closeSprite;

            var closeBtn = closeBtnGO.AddComponent<Button>();
            closeBtn.targetGraphic = closeImg;
            UIFontHelper.SetupButton(closeBtn, 1.05f, 0.95f);

            GameObject closeIconGO = new GameObject("Icon");
            closeIconGO.transform.SetParent(closeBtnGO.transform, false);
            var closeIconRect = closeIconGO.AddComponent<RectTransform>();
            closeIconRect.anchorMin = Vector2.zero;
            closeIconRect.anchorMax = Vector2.one;
            closeIconRect.offsetMin = Vector2.zero;
            closeIconRect.offsetMax = Vector2.zero;

            var closeIconText = closeIconGO.AddComponent<Text>();
            closeIconText.text = "✕";
            closeIconText.font = UIFontHelper.GetCozyFont();
            closeIconText.fontSize = 20;
            closeIconText.fontStyle = FontStyle.Bold;
            closeIconText.alignment = TextAnchor.MiddleCenter;
            closeIconText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(closeIconText, 20, UIDesignTheme.ColorTextDark, true);
            closeBtn.transform.SetAsLastSibling();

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
            scrollRect.offsetMax = new Vector2(0, -50); // Espacio para footer
            var scrollLayout = scrollViewGO.AddComponent<LayoutElement>();
            scrollLayout.minHeight = 120f;
            scrollLayout.flexibleHeight = 1f;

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
            viewportImage.raycastTarget = true; // Raycast target para que ScrollRect reciba drag en áreas vacías del viewport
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
            var footerLayout = footer.AddComponent<LayoutElement>();
            footerLayout.minHeight = 36f;
            footerLayout.preferredHeight = 36f;
            footerLayout.flexibleHeight = 0f;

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

        private static GameObject CreateProgrammaticOrderCardPrefab()
        {
            GameObject cardGO = new GameObject("OrderCard_Prefab");
            cardGO.SetActive(false); // Prefab inactivo
            if (Application.isPlaying)
                DontDestroyOnLoad(cardGO);

            var cardRect = cardGO.AddComponent<RectTransform>();
            cardRect.sizeDelta = new Vector2(480, 120);

            var cardImage = cardGO.AddComponent<Image>();
            cardImage.color = Color.white;
            cardImage.type = Image.Type.Sliced;
            var cardSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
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

            // Columna izquierda: Info mesa + cliente
            GameObject leftCol = new GameObject("LeftColumn");
            leftCol.transform.SetParent(cardGO.transform, false);
            var leftRect = leftCol.AddComponent<RectTransform>();
            var leftVlg = leftCol.AddComponent<VerticalLayoutGroup>();
            leftVlg.childAlignment = TextAnchor.MiddleLeft;
            leftVlg.childControlWidth = true;
            leftVlg.childControlHeight = true;
            leftVlg.childForceExpandWidth = true;
            leftVlg.childForceExpandHeight = false;
            leftVlg.spacing = 4;
            var leftLayout = leftCol.AddComponent<LayoutElement>();
            leftLayout.flexibleWidth = 0.4f;
            leftLayout.minWidth = 96;
            leftLayout.preferredWidth = 112;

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

            // Columna centro: Sprite plato + receta
            GameObject centerCol = new GameObject("CenterColumn");
            centerCol.transform.SetParent(cardGO.transform, false);
            var centerRect = centerCol.AddComponent<RectTransform>();
            var centerVlg = centerCol.AddComponent<VerticalLayoutGroup>();
            centerVlg.childAlignment = TextAnchor.MiddleCenter;
            centerVlg.childControlWidth = true;
            centerVlg.childControlHeight = true;
            centerVlg.childForceExpandWidth = false;
            centerVlg.childForceExpandHeight = false;
            centerVlg.spacing = 4;
            var centerLayout = centerCol.AddComponent<LayoutElement>();
            centerLayout.minWidth = 180;
            centerLayout.preferredWidth = 240;
            centerLayout.flexibleWidth = 1f;

            // Sprite plato
            GameObject dishGO = new GameObject("DishSpriteImage");
            dishGO.transform.SetParent(centerCol.transform, false);
            var dishRect = dishGO.AddComponent<RectTransform>();
            dishRect.sizeDelta = new Vector2(52, 52);
            var dishImage = dishGO.AddComponent<Image>();
            dishImage.preserveAspect = true;
            dishImage.raycastTarget = false;
            dishImage.enabled = false;
            var dishLayout = dishGO.AddComponent<LayoutElement>();
            dishLayout.minWidth = 52;
            dishLayout.minHeight = 52;
            dishLayout.preferredWidth = 52;
            dishLayout.preferredHeight = 52;

            // Receta
            GameObject recipeGO = new GameObject("RecipeNameText");
            recipeGO.transform.SetParent(centerCol.transform, false);
            var recipeText = recipeGO.AddComponent<Text>();
            recipeText.text = "Completo Italiano";
            recipeText.font = UIFontHelper.GetCozyFont();
            recipeText.fontSize = 14;
            recipeText.alignment = TextAnchor.MiddleCenter;
            recipeText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(recipeText, 14, UIDesignTheme.ColorTextDark, true);
            recipeText.horizontalOverflow = HorizontalWrapMode.Wrap;
            recipeText.verticalOverflow = VerticalWrapMode.Overflow;
            recipeText.resizeTextForBestFit = true;
            recipeText.resizeTextMinSize = 14;
            recipeText.resizeTextMaxSize = UIFontHelper.ScaleFontSize(14, 14);
            var recipeLayout = recipeGO.AddComponent<LayoutElement>();
            recipeLayout.minHeight = 36f;
            recipeLayout.preferredHeight = 44f;
            recipeLayout.flexibleWidth = 1f;

            // Columna derecha: Estado + Timer + Prioridad + Botón Ver mesa
            GameObject rightCol = new GameObject("RightColumn");
            rightCol.transform.SetParent(cardGO.transform, false);
            var rightRect = rightCol.AddComponent<RectTransform>();
            var rightVlg = rightCol.AddComponent<VerticalLayoutGroup>();
            rightVlg.childAlignment = TextAnchor.UpperRight;
            rightVlg.childControlWidth = true;
            rightVlg.childControlHeight = true;
            rightVlg.childForceExpandWidth = false;
            rightVlg.childForceExpandHeight = false;
            rightVlg.spacing = 3;
            var rightLayout = rightCol.AddComponent<LayoutElement>();
            rightLayout.minWidth = 130;
            rightLayout.preferredWidth = 130;

            // Fila de estado: Indicador + Texto
            GameObject statusRowGO = new GameObject("StatusRow");
            statusRowGO.transform.SetParent(rightCol.transform, false);
            var statusRowHlg = statusRowGO.AddComponent<HorizontalLayoutGroup>();
            statusRowHlg.childAlignment = TextAnchor.MiddleRight;
            statusRowHlg.childControlWidth = false;
            statusRowHlg.childControlHeight = false;
            statusRowHlg.childForceExpandWidth = false;
            statusRowHlg.childForceExpandHeight = false;
            statusRowHlg.spacing = 6;
            var statusRowLayout = statusRowGO.AddComponent<LayoutElement>();
            statusRowLayout.preferredHeight = 18;
            statusRowLayout.minHeight = 18;

            // Indicador estado (pequeño círculo)
            GameObject stateIndicatorGO = new GameObject("StateColorIndicator");
            stateIndicatorGO.transform.SetParent(statusRowGO.transform, false);
            var stateIndRect = stateIndicatorGO.AddComponent<RectTransform>();
            stateIndRect.sizeDelta = new Vector2(10, 10);
            var stateIndImage = stateIndicatorGO.AddComponent<Image>();
            stateIndImage.color = UIDesignTheme.ColorSuccess;
            stateIndImage.raycastTarget = false;
            var circleSprite = Resources.Load<Sprite>("UI/Icons/ui_circle_white");
            if (circleSprite != null) stateIndImage.sprite = circleSprite;

            // Estado texto
            GameObject stateGO = new GameObject("StateText");
            stateGO.transform.SetParent(statusRowGO.transform, false);
            var stateRect = stateGO.AddComponent<RectTransform>();
            stateRect.sizeDelta = new Vector2(90, 18);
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
            var timerRect = timerGO.AddComponent<RectTransform>();
            timerRect.sizeDelta = new Vector2(110, 20);
            var timerText = timerGO.AddComponent<Text>();
            timerText.text = "02:30";
            timerText.font = UIFontHelper.GetModernFont();
            timerText.fontSize = 15;
            timerText.fontStyle = FontStyle.Bold;
            timerText.alignment = TextAnchor.MiddleRight;
            timerText.color = UIDesignTheme.ColorWarning;
            UIFontHelper.ApplyCozyStyle(timerText, 15, UIDesignTheme.ColorWarning, true);

            // Prioridad (opcional, pequeño)
            GameObject priorityGO = new GameObject("PriorityText");
            priorityGO.transform.SetParent(rightCol.transform, false);
            var priorityRect = priorityGO.AddComponent<RectTransform>();
            priorityRect.sizeDelta = new Vector2(110, 14);
            var priorityText = priorityGO.AddComponent<Text>();
            priorityText.text = "Pri: 850";
            priorityText.font = UIFontHelper.GetModernFont();
            priorityText.fontSize = 14;
            priorityText.alignment = TextAnchor.MiddleRight;
            priorityText.color = new Color(0.4f, 0.3f, 0.2f, 1f);
            UIFontHelper.ApplyCozyStyle(priorityText, 14, new Color(0.4f, 0.3f, 0.2f, 1f), false);

            // Botón Ver mesa
            GameObject btnGO = new GameObject("ViewTableButton");
            btnGO.transform.SetParent(rightCol.transform, false);
            var btnRect = btnGO.AddComponent<RectTransform>();
            btnRect.sizeDelta = new Vector2(120, 44);
            var btnLayout = btnGO.AddComponent<LayoutElement>();
            btnLayout.preferredWidth = 120;
            btnLayout.preferredHeight = 44;
            btnLayout.minHeight = 44;

            var btnImg = btnGO.AddComponent<Image>();
            btnImg.color = UIDesignTheme.ColorAccentWarm;
            var btnSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice");
            if (btnSprite != null) btnImg.sprite = btnSprite;
            var btn = btnGO.AddComponent<Button>();
            btn.targetGraphic = btnImg;
            UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

            GameObject btnTextGO = new GameObject("Label");
            btnTextGO.transform.SetParent(btnGO.transform, false);
            var btnTextRect = btnTextGO.AddComponent<RectTransform>();
            btnTextRect.anchorMin = Vector2.zero;
            btnTextRect.anchorMax = Vector2.one;
            btnTextRect.offsetMin = Vector2.zero;
            btnTextRect.offsetMax = Vector2.zero;

            var btnText = btnTextGO.AddComponent<Text>();
            btnText.text = "Ver mesa";
            btnText.font = UIFontHelper.GetCozyFont();
            btnText.fontSize = 14;
            btnText.fontStyle = FontStyle.Bold;
            btnText.alignment = TextAnchor.MiddleCenter;
            btnText.color = UIDesignTheme.ColorTextDark;
            UIFontHelper.ApplyCozyStyle(btnText, 14, UIDesignTheme.ColorTextDark, true);

            // Agregar componente OrderCardUI
            var cardUI = cardGO.AddComponent<OrderCardUI>();
            cardUI.tableNumberText = tableText;
            cardUI.customerNameText = customerText;
            cardUI.dishSpriteImage = dishImage;
            cardUI.recipeNameText = recipeText;
            cardUI.stateText = stateText;
            cardUI.patienceTimeText = timerText;
            cardUI.stateColorIndicator = stateIndImage;
            cardUI.priorityText = priorityText;
            cardUI.viewTableButton = btn;

            return cardGO;
        }

        private static void EnsureComponentsInitialized()
        {
            // Asegurar OrderBoardService
            var service = OrderBoardService.Instance;
            if (service == null)
            {
                service = new GameObject("OrderBoardService").AddComponent<OrderBoardService>();
            }
            service.enabled = true;
            service.Initialize();

            // Asegurar NarrativeBubbleUI
            if (NarrativeBubbleUI.Instance == null)
            {
                GameObject bubbleGO = new GameObject("NarrativeBubbleUI");
                bubbleGO.AddComponent<NarrativeBubbleUI>();
                if (Application.isPlaying)
                    DontDestroyOnLoad(bubbleGO);
            }
        }
    }
}
