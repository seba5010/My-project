using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Indicador animado y flotante que señala al jugador el objetivo exacto del tutorial.
    /// No bloquea toques y centra la cámara solo cuando cambia el objetivo.
    /// </summary>
    public class TutorialTargetIndicator : MonoBehaviour
    {
        public static TutorialTargetIndicator Instance { get; private set; }

        private Transform currentTarget;
        private Vector3 manualTargetPosition;
        private bool hasManualTarget;
        private SpriteRenderer arrowRenderer;
        private Sprite generatedArrow;
        private static string DefaultLabel => MobileTouchControlsUI.IsMobilePlatform() ? "¡TOCA AQUÍ!" : "¡CLIC / E!";
        private TextMesh labelTextMesh;
        private readonly TextMesh[] labelOutlines = new TextMesh[4];
        private GameObject indicatorRoot;
        private float baseHeight = 1.6f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            BuildIndicatorVisuals();
            Hide();
        }

        private void BuildIndicatorVisuals()
        {
            indicatorRoot = new GameObject("TargetArrow_Root");
            indicatorRoot.transform.SetParent(transform, false);

            GameObject arrowObj = new GameObject("ArrowSprite");
            arrowObj.transform.SetParent(indicatorRoot.transform, false);
            arrowRenderer = arrowObj.AddComponent<SpriteRenderer>();
            arrowRenderer.sortingOrder = KitchenStationView.HudSortingOrder + 10;

            var hud = HUDController.Instance != null ? HUDController.Instance : FindAnyObjectByType<HUDController>();
            Sprite arrowSprite = hud != null && hud.tutorialPointer != null
                ? hud.tutorialPointer : Resources.Load<Sprite>("UI/tutorial_pointer_arrow");
#if UNITY_EDITOR
            if (arrowSprite == null)
            {
                arrowSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/UI/Icons/tutorial_pointer_arrow.png");
            }
#endif
            if (arrowSprite != null)
            {
                arrowRenderer.sprite = arrowSprite;
            }
            else
            {
                Texture2D tex = new Texture2D(16, 24, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                for (int x = 0; x < 16; x++)
                    for (int y = 0; y < 24; y++)
                        tex.SetPixel(x, y, new Color(1f, 0.85f, 0.2f, 1f));
                tex.Apply();
                arrowRenderer.sprite = generatedArrow = Sprite.Create(tex, new Rect(0, 0, 16, 24), new Vector2(0.5f, 0f), 32f);
            }

            GameObject labelObj = new GameObject("ArrowLabel");
            labelObj.transform.SetParent(indicatorRoot.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 1.15f, 0f);

            Font labelFont = UIFontHelper.GetCozyFont();
            if (labelFont == null) labelFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelTextMesh = labelObj.AddComponent<TextMesh>();
            labelTextMesh.font = labelFont;
            labelTextMesh.text = DefaultLabel;
            labelTextMesh.fontSize = 48;
            labelTextMesh.characterSize = 0.077f;
            labelTextMesh.fontStyle = FontStyle.Normal;
            labelTextMesh.alignment = TextAlignment.Center;
            labelTextMesh.anchor = TextAnchor.MiddleCenter;
            labelTextMesh.color = new Color(1f, 0.92f, 0.24f, 1f);

            var mr = labelObj.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                if (labelFont != null) mr.sharedMaterial = labelFont.material;
                mr.sortingOrder = KitchenStationView.HudSortingOrder + 12;
            }

            Vector3[] outlineOffsets =
            {
                new Vector3(-0.024f, -0.024f, 0.01f),
                new Vector3(0.024f, -0.024f, 0.01f),
                new Vector3(-0.024f, 0.024f, 0.01f),
                new Vector3(0.024f, 0.024f, 0.01f)
            };
            Color outlineColor = new Color(0.08f, 0.04f, 0.02f, 0.96f);
            for (int i = 0; i < labelOutlines.Length; i++)
            {
                GameObject outGO = new GameObject("Outline_" + i);
                outGO.transform.SetParent(labelObj.transform, false);
                outGO.transform.localPosition = outlineOffsets[i];
                var outTM = outGO.AddComponent<TextMesh>();
                outTM.font = labelFont;
                outTM.text = DefaultLabel;
                outTM.fontSize = 48;
                outTM.characterSize = 0.077f;
                outTM.fontStyle = FontStyle.Normal;
                outTM.alignment = TextAlignment.Center;
                outTM.anchor = TextAnchor.MiddleCenter;
                outTM.color = outlineColor;
                var outMR = outGO.GetComponent<MeshRenderer>();
                if (outMR != null)
                {
                    if (labelFont != null) outMR.sharedMaterial = labelFont.material;
                    outMR.sortingOrder = KitchenStationView.HudSortingOrder + 11;
                }
                labelOutlines[i] = outTM;
            }
        }

        private bool guidingService;
        private bool guidingPhone;
        private bool focusedCameraOnTarget;
        private float nextServiceCheck;
        private float boostArrowUntil;
        private RectTransform statusArrow;
        private Vector2 statusArrowBasePos;
        private RectTransform pulseHighlight;
        private Image pulseHighlightImage;

        public RectTransform ActiveUIArrow =>
            (statusArrow != null && statusArrow.gameObject.activeInHierarchy) ? statusArrow : null;

        public RectTransform ActiveUIPulseHighlight =>
            (pulseHighlight != null && pulseHighlight.gameObject.activeInHierarchy) ? pulseHighlight : null;

        /// <summary>Re-centra la cámara en el objetivo actual y agranda la flecha 1 segundo.</summary>
        public void PulseAndRefocus()
        {
            boostArrowUntil = Time.unscaledTime + 1f;
            if (TryGetActiveWorldTargetPosition(out Vector3 pos) &&
                VillaDelChef.PlayerInput.CameraController2D.Instance != null)
            {
                VillaDelChef.PlayerInput.CameraController2D.Instance.FocusOn(pos);
                focusedCameraOnTarget = true;
            }
        }

        private void ResumeCameraFollowingIfFocused()
        {
            if (!focusedCameraOnTarget) return;
            focusedCameraOnTarget = false;
            var cam = VillaDelChef.PlayerInput.CameraController2D.Instance;
            if (cam != null)
            {
                cam.ResumeFollowing();
            }
        }

        private void RefreshServiceTarget()
        {
            nextServiceCheck = Time.unscaledTime + 0.2f;
            var tm = TutorialManager.Instance;
            if (tm == null || !tm.isTutorialActive)
            {
                Hide();
                return;
            }

            TutorialStep step = tm.currentStep;
            var operating = RestaurantOperatingManager.Instance;
            var hud = HUDController.Instance;
            bool closed = operating == null ||
                operating.State == RestaurantOperatingState.Closed ||
                operating.State == RestaurantOperatingState.Closing;

            if (step == TutorialStep.AbrirRestaurante || closed)
            {
                if (hud != null && hud.openCloseButton != null && hud.openCloseButton.gameObject.activeInHierarchy)
                {
                    PointToUITransform(hud.openCloseButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, -34f), new Vector3(0f, 0f, 180f));
                    return;
                }
            }

            ClearUIArrows();

            CustomerController activeCustomer = FindActiveTutorialCustomer();

            if (step == TutorialStep.TomarPedido)
            {
                if (activeCustomer != null)
                {
                    string lbl = activeCustomer.currentState == CustomerState.WaitingForOrderTaking
                        ? "¡TOMAR PEDIDO!" : "CLIENTE";
                    PointToTransform(activeCustomer.transform, lbl, 1.7f);
                    return;
                }
                ClearWorldTarget();
                return;
            }

            if (step == TutorialStep.CookFirstDish)
            {
                CookingStation station = FindCookingStationForTutorial();
                if (station != null)
                {
                    PointToTransform(station.transform, "¡COCINAR!", 1.8f);
                    return;
                }
                ClearWorldTarget();
                return;
            }

            if (step == TutorialStep.RetirarPlato)
            {
                CookingStation readyStation = FindStationInState(StationState.DishReady, requireDish: true);
                if (readyStation != null)
                {
                    if (HasStationVisibleControls(readyStation)) { ClearWorldTarget(); return; }
                    PointToTransform(readyStation.transform, "¡RETIRAR PLATO!", 1.8f);
                    return;
                }
                CookingStation burntStation = FindStationInState(StationState.Burnt, requireDish: false);
                if (burntStation != null)
                {
                    if (HasStationVisibleControls(burntStation)) { ClearWorldTarget(); return; }
                    PointToTransform(burntStation.transform, "¡LIMPIAR!", 1.8f);
                    return;
                }
                CookingStation prepStation = FindStationInState(StationState.Preparing, requireDish: true)
                    ?? FindStationInState(StationState.Cooking, requireDish: true);
                if (prepStation != null)
                {
                    if (HasStationVisibleControls(prepStation)) { ClearWorldTarget(); return; }
                    string lbl = prepStation.State == StationState.Preparing ? "¡TOCA LOS PASOS!" : "COCINANDO…";
                    PointToTransform(prepStation.transform, lbl, 1.8f);
                    return;
                }
                ClearWorldTarget();
                return;
            }

            if (step == TutorialStep.ServeCustomer)
            {
                if (activeCustomer != null)
                {
                    PointToTransform(activeCustomer.transform, "¡SERVIR!", 1.7f);
                    return;
                }
                ClearWorldTarget();
                return;
            }

            if (step == TutorialStep.CobrarCuenta)
            {
                if (activeCustomer != null && activeCustomer.BillRequested)
                {
                    PointToTransform(activeCustomer.transform, "¡COBRAR!", 1.7f);
                    return;
                }
                ClearWorldTarget();
                return;
            }

            ClearWorldTarget();
        }

        private static CustomerController FindActiveTutorialCustomer()
        {
            var cm = CustomerManager.Instance;
            if (cm == null || cm.activeCustomers == null) return null;
            for (int i = 0; i < cm.activeCustomers.Count; i++)
            {
                var c = cm.activeCustomers[i];
                if (c != null && c.isActiveAndEnabled && c.currentState != CustomerState.Leaving)
                    return c;
            }
            return null;
        }

        private static CookingStation FindCookingStationForTutorial()
        {
            var stations = CookingStation.allActiveStations;
            if (stations == null) return null;
            for (int i = 0; i < stations.Count; i++)
            {
                var s = stations[i];
                if (s != null && s.isActiveAndEnabled && s.stationType == StationType.Cocina)
                    return s;
            }
            return stations.Count > 0 ? stations[0] : null;
        }

        private static CookingStation FindStationInState(StationState state, bool requireDish)
        {
            var stations = CookingStation.allActiveStations;
            if (stations == null) return null;
            for (int i = 0; i < stations.Count; i++)
            {
                var station = stations[i];
                if (station == null || !station.isActiveAndEnabled || station.State != state) continue;
                if (requireDish && !TutorialManager.ProducesDish(station.DisplayRecipe)) continue;
                return station;
            }
            return null;
        }

        private void RefreshPhoneTarget()
        {
            nextServiceCheck = Time.unscaledTime + 0.2f;
            var tm = TutorialManager.Instance;
            if (tm == null || !tm.isTutorialActive || tm.currentStep != TutorialStep.ComprarIngredientes)
            {
                Hide();
                return;
            }

            if (tm.TryCompletePhonePurchaseStepFromStock())
            {
                Hide();
                return;
            }

            PhoneUIController phone = PhoneUIController.Instance;
            if (phone != null && phone.isActiveAndEnabled)
            {
                if (phone.BlocksWorldInput)
                {
                    if (phone.CurrentView == PhoneUIController.View.Tienda)
                    {
                        Transform shopTarget = FindShopActionTarget(phone);
                        if (shopTarget != null)
                        {
                            PointToUITransform(shopTarget, new Vector2(0.5f, 1f), new Vector2(0f, 8f), Vector3.zero);
                            return;
                        }
                    }
                    else
                    {
                        Transform shopTile = FindPhoneShopTile(phone);
                        if (shopTile != null)
                        {
                            PointToUITransform(shopTile, new Vector2(0.5f, 1f), new Vector2(0f, 8f), Vector3.zero);
                            return;
                        }
                    }

                    ClearUIArrows();
                    ClearWorldTarget();
                    return;
                }

                RectTransform tab = phone.PhoneTab;
                if (tab != null && tab.gameObject.activeInHierarchy)
                {
                    PointToUITransform(tab, new Vector2(0.5f, 1f), new Vector2(0f, 20f), Vector3.zero);
                    return;
                }
            }

            ClearUIArrows();
            ClearWorldTarget();
        }

        private Transform FindShopActionTarget(PhoneUIController phone)
        {
            if (phone == null || phone.PhoneTab == null || phone.PhoneTab.parent == null) return null;
            Transform root = phone.PhoneTab.parent;
            root.GetComponentsInChildren(false, phoneButtons);

            Transform selectedCard = null;
            Transform directBtn = null;
            Transform buyBtn = null;
            Transform firstProduct = null;

            foreach (var button in phoneButtons)
            {
                if (button == null || !button.gameObject.activeInHierarchy) continue;
                string n = button.gameObject.name;
                if (n.StartsWith("PillBtn_Directo")) directBtn = button.transform;
                else if (n.StartsWith("PillBtn_Comprar")) buyBtn = button.transform;
                else if (firstProduct == null && n.StartsWith("ProdCard_")) firstProduct = button.transform;
                if (selectedCard == null && button.transform.parent != null && button.transform.parent.name == "BtnRow")
                    selectedCard = button.transform.parent;
            }
            phoneButtons.Clear();

            if (buyBtn != null)
            {
                if (phone.CurrentDeliveryMode != PhoneDeliveryMode.Directo && directBtn != null)
                    return directBtn;
                return buyBtn;
            }
            return firstProduct;
        }

        private void ClearUIArrows()
        {
            if (statusArrow != null) statusArrow.gameObject.SetActive(false);
            if (pulseHighlight != null) pulseHighlight.gameObject.SetActive(false);
        }

        private void ClearWorldTarget()
        {
            currentTarget = null;
            hasManualTarget = false;
            if (indicatorRoot != null) indicatorRoot.SetActive(false);
            ResumeCameraFollowingIfFocused();
        }

        private void PointToUITransform(Transform target, Vector2 anchor, Vector2 anchoredPosition, Vector3 eulerRotation)
        {
            if (target == null) return;
            if (statusArrow == null)
            {
                GameObject pointer = new GameObject("TutorialOpenArrow", typeof(RectTransform), typeof(Image));
                statusArrow = pointer.GetComponent<RectTransform>();
                LayoutElement layoutElement = pointer.AddComponent<LayoutElement>();
                layoutElement.ignoreLayout = true;
                var icon = pointer.GetComponent<Image>();
                icon.sprite = arrowRenderer != null ? arrowRenderer.sprite : null;
                icon.raycastTarget = false;
                statusArrow.sizeDelta = new Vector2(32, 40);
            }
            if (statusArrow.parent != target) statusArrow.SetParent(target, false);
            statusArrow.anchorMin = statusArrow.anchorMax = anchor;
            statusArrowBasePos = anchoredPosition;
            statusArrow.anchoredPosition = anchoredPosition;
            statusArrow.localRotation = Quaternion.Euler(eulerRotation);
            statusArrow.localScale = Vector3.one;
            statusArrow.gameObject.SetActive(true);

            if (pulseHighlight == null)
            {
                GameObject pulseObj = new GameObject("TutorialPulseHighlight", typeof(RectTransform), typeof(Image));
                pulseHighlight = pulseObj.GetComponent<RectTransform>();
                LayoutElement pulseLayout = pulseObj.AddComponent<LayoutElement>();
                pulseLayout.ignoreLayout = true;
                pulseHighlightImage = pulseObj.GetComponent<Image>();
                pulseHighlightImage.raycastTarget = false;
                pulseHighlightImage.color = new Color(1f, 0.85f, 0.2f, 0.28f);
            }
            if (pulseHighlight.parent != target) pulseHighlight.SetParent(target, false);
            pulseHighlight.anchorMin = Vector2.zero;
            pulseHighlight.anchorMax = Vector2.one;
            pulseHighlight.offsetMin = new Vector2(-4f, -4f);
            pulseHighlight.offsetMax = new Vector2(4f, 4f);
            pulseHighlight.localScale = Vector3.one;
            pulseHighlight.gameObject.SetActive(true);

            ClearWorldTarget();
        }

        private static readonly System.Collections.Generic.List<Button> phoneButtons =
            new System.Collections.Generic.List<Button>();

        public static Transform FindPhoneShopTileFromTab(RectTransform phoneTab)
        {
            if (phoneTab == null) return null;
            Transform canvasTransform = phoneTab.parent;
            if (canvasTransform == null) return null;
            canvasTransform.GetComponentsInChildren(false, phoneButtons);
            Transform tile = null;
            foreach (var button in phoneButtons)
            {
                if (button == null || !button.gameObject.activeInHierarchy || button.gameObject.name != "Tile_Tienda") continue;
                tile = button.transform;
                break;
            }
            phoneButtons.Clear();
            return tile;
        }

        private Transform shopTileCache;
        private Transform FindPhoneShopTile(PhoneUIController phone)
        {
            if (phone == null) return null;
            var tab = phone.PhoneTab;
            if (tab == null || tab.parent == null) return null;
            if (shopTileCache == null || !shopTileCache.gameObject.activeInHierarchy ||
                !shopTileCache.IsChildOf(tab.parent))
                shopTileCache = FindPhoneShopTileFromTab(tab);
            return shopTileCache;
        }

        private void Update()
        {
            if (guidingService && Time.unscaledTime >= nextServiceCheck) RefreshServiceTarget();
            if (guidingPhone && Time.unscaledTime >= nextServiceCheck) RefreshPhoneTarget();
            bool boosted = Time.unscaledTime < boostArrowUntil;
            float boostMult = boosted ? 1.45f : 1f;

            if (statusArrow != null && statusArrow.gameObject.activeSelf)
            {
                if (statusArrow.parent == null || !statusArrow.parent.gameObject.activeInHierarchy)
                {
                    statusArrow.gameObject.SetActive(false);
                }
                else
                {
                    float t = Time.unscaledTime;
                    float bounce = Mathf.Sin(t * 5.5f) * 6f;
                    statusArrow.anchoredPosition = statusArrowBasePos + new Vector2(0f, bounce);
                    float arrowPulse = (1.05f + Mathf.Sin(t * 8f) * 0.10f) * boostMult;
                    statusArrow.localScale = new Vector3(arrowPulse, arrowPulse, 1f);
                }
            }
            if (pulseHighlight != null && pulseHighlight.gameObject.activeSelf)
            {
                if (pulseHighlight.parent == null || !pulseHighlight.parent.gameObject.activeInHierarchy)
                {
                    pulseHighlight.gameObject.SetActive(false);
                }
                else
                {
                    float t = Time.unscaledTime;
                    float wave = 0.5f + 0.5f * Mathf.Sin(t * 6f);
                    if (pulseHighlightImage != null)
                    {
                        pulseHighlightImage.color = new Color(1f, 0.85f, 0.2f, 0.18f + wave * 0.22f);
                    }
                    float highlightScale = 1f + wave * 0.06f;
                    pulseHighlight.localScale = new Vector3(highlightScale, highlightScale, 1f);
                }
            }
            if (indicatorRoot == null || !indicatorRoot.activeSelf) return;

            Vector3 targetPos;
            if (currentTarget != null)
            {
                if (!currentTarget.gameObject.activeInHierarchy)
                {
                    if (guidingService) RefreshServiceTarget();
                    else Hide();
                    return;
                }
                targetPos = currentTarget.position;
            }
            else if (hasManualTarget)
            {
                targetPos = manualTargetPosition;
            }
            else
            {
                Hide();
                return;
            }

            Camera cam = VillaDelChef.Core.MainCameraCache.Get();
            bool isOffScreen = false;
            if (cam != null)
            {
                Vector3 vp = cam.WorldToViewportPoint(targetPos);
                isOffScreen = vp.x < 0.08f || vp.x > 0.92f || vp.y < 0.12f || vp.y > 0.88f || vp.z < 0;
                if (isOffScreen)
                {
                    float cx = Mathf.Clamp(vp.x, 0.08f, 0.92f);
                    float cy = Mathf.Clamp(vp.y, 0.14f, 0.84f);
                    Vector3 edgePos = cam.ViewportToWorldPoint(new Vector3(cx, cy, 10f));
                    edgePos.z = 0f;
                    indicatorRoot.transform.position = edgePos;
                    Vector2 dir = ((Vector2)targetPos - (Vector2)edgePos).normalized;
                    float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg - 90f;
                    indicatorRoot.transform.rotation = Quaternion.Euler(0, 0, angle);
                }
            }

            if (!isOffScreen)
            {
                indicatorRoot.transform.rotation = Quaternion.identity;
                float bounce = Mathf.Sin(Time.time * 5.5f) * 0.16f;
                float effectiveHeight = ResolveEffectiveHeight(targetPos);
                float arrowH = arrowRenderer != null && arrowRenderer.sprite != null ? arrowRenderer.sprite.bounds.size.y : 0.75f;
                Vector3 abovePos = targetPos + new Vector3(0f, effectiveHeight + bounce, 0f);

                if (ShouldPlaceAtCustomerSide(cam, targetPos, abovePos, arrowH))
                {
                    float sideDir = (cam != null && cam.WorldToViewportPoint(targetPos).x > 0.72f) ? -1f : 1f;
                    indicatorRoot.transform.position = targetPos + new Vector3(sideDir * (1.15f + bounce * 0.35f), 0.95f, 0f);
                    if (arrowRenderer != null)
                        arrowRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, sideDir < 0f ? 90f : -90f);
                    if (labelTextMesh != null)
                    {
                        SetLabelAlignment(sideDir > 0f ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight,
                            sideDir > 0f ? TextAlignment.Left : TextAlignment.Right);
                        labelTextMesh.transform.localPosition = new Vector3(sideDir * (arrowH + 0.16f), 0f, 0f);
                    }
                }
                else
                {
                    indicatorRoot.transform.position = abovePos;
                    if (arrowRenderer != null) arrowRenderer.transform.localRotation = Quaternion.identity;
                    if (labelTextMesh != null)
                    {
                        SetLabelAlignment(TextAnchor.MiddleCenter, TextAlignment.Center);
                        labelTextMesh.transform.localPosition = new Vector3(0f, arrowH + 0.16f, 0f);
                    }
                }
            }
            else if (arrowRenderer != null)
            {
                arrowRenderer.transform.localRotation = Quaternion.identity;
                if (labelTextMesh != null) SetLabelAlignment(TextAnchor.MiddleCenter, TextAlignment.Center);
            }

            if (labelTextMesh != null)
            {
                float zoomScale = (cam != null && cam.orthographic)
                    ? Mathf.Clamp(cam.orthographicSize / 5.5f, 1f, 2.2f)
                    : 1f;
                if (MobileTouchControlsUI.IsMobilePlatform()) zoomScale *= 1.1f;
                labelTextMesh.transform.localScale = Vector3.one * zoomScale;
                labelTextMesh.transform.rotation = Quaternion.identity;
                UpdateLabelVisibilityInScreen(cam);
            }

            float scalePulse = (1.05f + Mathf.Sin(Time.time * 8f) * 0.08f) * boostMult;
            indicatorRoot.transform.localScale = new Vector3(scalePulse, scalePulse, 1f);
        }

        private static bool HasStationVisibleControls(CookingStation station)
        {
            if (station == null) return false;
            var view = station.GetComponent<KitchenStationView>();
            return view != null && view.HasVisibleControls;
        }

        private float ResolveEffectiveHeight(Vector3 targetPos)
        {
            if (currentTarget == null) return baseHeight;
            var customer = currentTarget.GetComponent<CustomerController>() ?? currentTarget.GetComponentInParent<CustomerController>();
            if (customer == null) return baseHeight;

            float topY = targetPos.y + baseHeight + 1.15f;
            if (customer.orderBubble != null && customer.orderBubble.activeInHierarchy)
            {
                foreach (var r in customer.orderBubble.GetComponentsInChildren<Renderer>(false))
                {
                    if (r != null && r.enabled) topY = Mathf.Max(topY, r.bounds.max.y + 0.28f);
                }
            }
            if (customer.customerNameText != null && customer.customerNameText.gameObject.activeInHierarchy)
            {
                var mr = customer.customerNameText.GetComponent<MeshRenderer>();
                if (mr != null && mr.enabled) topY = Mathf.Max(topY, mr.bounds.max.y + 0.28f);
            }
            return Mathf.Max(baseHeight, topY - targetPos.y);
        }

        private static bool ShouldPlaceAtCustomerSide(Camera cam, Vector3 targetPos, Vector3 abovePos, float arrowH)
        {
            if (cam == null) return false;
            Vector3 topScreen = cam.WorldToScreenPoint(abovePos + Vector3.up * (arrowH + 0.65f));
            if (topScreen.z < 0f) return false;
            float maxTop = Screen.height - RestaurantHUDPresentation.HeaderPixels - 12f;
            if (topScreen.y > maxTop) return true;

            if (TutorialUI.IsPanelShowing && TutorialUI.Instance != null && TutorialUI.Instance.panelRoot != null)
            {
                var panelRT = TutorialUI.Instance.panelRoot.GetComponent<RectTransform>();
                if (panelRT != null)
                {
                    Canvas tutCanvas = TutorialUI.Instance.tutorialCanvas;
                    Camera uiCam = tutCanvas != null && tutCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? tutCanvas.worldCamera : null;
                    Vector3[] corners = new Vector3[4];
                    panelRT.GetWorldCorners(corners);
                    Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                    Vector2 max = new Vector2(float.MinValue, float.MinValue);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 p = uiCam != null ? RectTransformUtility.WorldToScreenPoint(uiCam, corners[i]) : (Vector2)corners[i];
                        min = Vector2.Min(min, p);
                        max = Vector2.Max(max, p);
                    }
                    Vector3 baseScreen = cam.WorldToScreenPoint(abovePos);
                    Rect panelRect = Rect.MinMaxRect(min.x - 20f, min.y - 16f, max.x + 20f, max.y + 16f);
                    if (panelRect.Contains(new Vector2(topScreen.x, topScreen.y)) ||
                        panelRect.Contains(new Vector2(baseScreen.x, baseScreen.y)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private void SetLabelAlignment(TextAnchor anchor, TextAlignment alignment)
        {
            if (labelTextMesh != null)
            {
                labelTextMesh.anchor = anchor;
                labelTextMesh.alignment = alignment;
            }
            for (int i = 0; i < labelOutlines.Length; i++)
            {
                if (labelOutlines[i] != null)
                {
                    labelOutlines[i].anchor = anchor;
                    labelOutlines[i].alignment = alignment;
                }
            }
        }

        private void UpdateLabelVisibilityInScreen(Camera cam)
        {
            if (labelTextMesh == null) return;
            if (cam == null)
            {
                labelTextMesh.gameObject.SetActive(true);
                return;
            }
            var mr = labelTextMesh.GetComponent<MeshRenderer>();
            if (mr == null)
            {
                labelTextMesh.gameObject.SetActive(true);
                return;
            }
            bool wasActive = labelTextMesh.gameObject.activeSelf;
            if (!wasActive) labelTextMesh.gameObject.SetActive(true);
            Bounds b = mr.bounds;
            Vector3 sMin = cam.WorldToScreenPoint(b.min);
            Vector3 sMax = cam.WorldToScreenPoint(b.max);
            float maxTop = Screen.height - RestaurantHUDPresentation.HeaderPixels - 6f;
            bool fits = sMin.z >= 0f && sMax.z >= 0f &&
                sMin.x >= 6f && sMax.x <= Screen.width - 6f &&
                sMin.y >= 6f && sMax.y <= maxTop;

            if (fits && TutorialUI.IsPanelShowing && TutorialUI.Instance != null && TutorialUI.Instance.panelRoot != null)
            {
                var panelRT = TutorialUI.Instance.panelRoot.GetComponent<RectTransform>();
                if (panelRT != null)
                {
                    Canvas tutCanvas = TutorialUI.Instance.tutorialCanvas;
                    Camera uiCam = tutCanvas != null && tutCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? tutCanvas.worldCamera : null;
                    Vector3[] corners = new Vector3[4];
                    panelRT.GetWorldCorners(corners);
                    Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
                    Vector2 max = new Vector2(float.MinValue, float.MinValue);
                    for (int i = 0; i < 4; i++)
                    {
                        Vector2 p = uiCam != null ? RectTransformUtility.WorldToScreenPoint(uiCam, corners[i]) : (Vector2)corners[i];
                        min = Vector2.Min(min, p);
                        max = Vector2.Max(max, p);
                    }
                    Rect panelRect = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
                    Rect labelRect = Rect.MinMaxRect(sMin.x, sMin.y, sMax.x, sMax.y);
                    if (panelRect.Overlaps(labelRect)) fits = false;
                }
            }

            if (labelTextMesh.gameObject.activeSelf != fits)
                labelTextMesh.gameObject.SetActive(fits);
        }

        private void SetLabelText(string text)
        {
            string resolved = string.IsNullOrEmpty(text) ? DefaultLabel : text;
            if (labelTextMesh != null) labelTextMesh.text = resolved;
            for (int i = 0; i < labelOutlines.Length; i++)
            {
                if (labelOutlines[i] != null) labelOutlines[i].text = resolved;
            }
        }

        public void PointToTransform(Transform target, string label = null, float height = 1.6f)
        {
            if (target == null) return;
            bool targetChanged = currentTarget != target;
            currentTarget = target;
            hasManualTarget = false;
            baseHeight = height;

            SetLabelText(label);
            if (indicatorRoot != null) indicatorRoot.SetActive(true);

            // Solo enfocar cámara cuando cambia el objetivo; vuelve a seguir al jugador al caminar.
            if (targetChanged && VillaDelChef.PlayerInput.CameraController2D.Instance != null)
            {
                VillaDelChef.PlayerInput.CameraController2D.Instance.FocusOn(target.position);
                focusedCameraOnTarget = true;
            }
        }

        public void PointToPosition(Vector3 pos, string label = null, float height = 1.6f)
        {
            currentTarget = null;
            manualTargetPosition = pos;
            hasManualTarget = true;
            baseHeight = height;

            SetLabelText(label);
            if (indicatorRoot != null) indicatorRoot.SetActive(true);
        }

        public bool HasActiveTarget =>
            (indicatorRoot != null && indicatorRoot.activeSelf &&
             ((currentTarget != null && currentTarget.gameObject.activeInHierarchy) || hasManualTarget)) ||
            (statusArrow != null && statusArrow.gameObject.activeInHierarchy &&
             statusArrow.parent != null && statusArrow.parent.gameObject.activeInHierarchy);

        public bool TryGetActiveWorldTargetPosition(out Vector3 worldPos)
        {
            if (indicatorRoot != null && indicatorRoot.activeSelf)
            {
                if (currentTarget != null && currentTarget.gameObject.activeInHierarchy)
                {
                    worldPos = currentTarget.position;
                    return true;
                }
                if (hasManualTarget)
                {
                    worldPos = manualTargetPosition;
                    return true;
                }
            }
            worldPos = Vector3.zero;
            return false;
        }

        public bool TryGetActiveUITarget(out RectTransform uiTarget)
        {
            if (statusArrow != null && statusArrow.gameObject.activeInHierarchy &&
                statusArrow.parent is RectTransform targetRT && targetRT.gameObject.activeInHierarchy)
            {
                uiTarget = targetRT;
                return true;
            }
            uiTarget = null;
            return false;
        }

        public void Hide()
        {
            guidingService = false;
            guidingPhone = false;
            ClearUIArrows();
            ClearWorldTarget();
        }

        private void OnDestroy()
        {
            if (generatedArrow != null)
            {
                var texture = generatedArrow.texture;
                if (Application.isPlaying) { Destroy(generatedArrow); Destroy(texture); }
                else { DestroyImmediate(generatedArrow); DestroyImmediate(texture); }
            }
            ResumeCameraFollowingIfFocused();
            if (statusArrow != null)
            {
                if (Application.isPlaying) Destroy(statusArrow.gameObject);
                else DestroyImmediate(statusArrow.gameObject);
            }
            if (pulseHighlight != null)
            {
                if (Application.isPlaying) Destroy(pulseHighlight.gameObject);
                else DestroyImmediate(pulseHighlight.gameObject);
            }
            if (Instance == this) Instance = null;
        }

        /// <summary>Actualiza la flecha guía según el paso actual del tutorial.</summary>
        public void UpdateTargetForStep(TutorialStep step)
        {
            Hide();
            switch (step)
            {
                case TutorialStep.AbrirRestaurante:
                case TutorialStep.TomarPedido:
                case TutorialStep.CookFirstDish:
                case TutorialStep.RetirarPlato:
                case TutorialStep.ServeCustomer:
                case TutorialStep.CobrarCuenta:
                    guidingService = true;
                    RefreshServiceTarget();
                    break;

                case TutorialStep.ComprarIngredientes:
                    guidingPhone = true;
                    RefreshPhoneTarget();
                    break;

                default:
                    Hide();
                    break;
            }
        }
    }
}
