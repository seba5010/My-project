using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Cooking;
using VillaDelChef.Farming;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Indicador animado y flotante que señala al jugador el objetivo exacto del tutorial en el mundo del juego.
    /// Resuelve la falta de orientación visual guiando con flecha rebotante y texto contextual.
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

            // Sprite de la flecha
            GameObject arrowObj = new GameObject("ArrowSprite");
            arrowObj.transform.SetParent(indicatorRoot.transform, false);
            arrowRenderer = arrowObj.AddComponent<SpriteRenderer>();
            arrowRenderer.sortingOrder = 120; // Sobre todos los muebles y personajes

            // Cargar sprite de flecha dorada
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
                // Fallback procedimental
                Texture2D tex = new Texture2D(16, 24, TextureFormat.RGBA32, false);
                tex.filterMode = FilterMode.Point;
                for (int x = 0; x < 16; x++)
                    for (int y = 0; y < 24; y++)
                        tex.SetPixel(x, y, new Color(1f, 0.85f, 0.2f, 1f));
                tex.Apply();
                arrowRenderer.sprite = generatedArrow = Sprite.Create(tex, new Rect(0, 0, 16, 24), new Vector2(0.5f, 0f), 32f);
            }

            // Etiqueta flotante "¡Toca Aquí!"
            GameObject labelObj = new GameObject("ArrowLabel");
            labelObj.transform.SetParent(indicatorRoot.transform, false);
            labelObj.transform.localPosition = new Vector3(0f, 0.9f, 0f);

            labelTextMesh = labelObj.AddComponent<TextMesh>();
            labelTextMesh.text = DefaultLabel;
            labelTextMesh.fontSize = 32;
            // TextMesh multiplica characterSize por el tamaño de la fuente. 0.08
            // generaba letras de varios metros que cubrían todo el Game View.
            labelTextMesh.characterSize = 0.020f; labelTextMesh.fontStyle = FontStyle.Bold;
            labelTextMesh.alignment = TextAlignment.Center;
            labelTextMesh.anchor = TextAnchor.MiddleCenter;
            labelTextMesh.color = new Color(1f, 0.90f, 0.20f, 1f);

            var mr = labelObj.GetComponent<MeshRenderer>();
            if (mr != null) mr.sortingOrder = 121;
        }

        private bool guidingService;
        private bool guidingPhone;
        private bool focusedCameraOnTarget;
        private float nextServiceCheck;
        private RectTransform statusArrow;
        private Vector2 statusArrowBasePos;
        private RectTransform pulseHighlight;
        private UnityEngine.UI.Image pulseHighlightImage;

        public RectTransform ActiveUIArrow =>
            (statusArrow != null && statusArrow.gameObject.activeInHierarchy) ? statusArrow : null;

        public RectTransform ActiveUIPulseHighlight =>
            (pulseHighlight != null && pulseHighlight.gameObject.activeInHierarchy) ? pulseHighlight : null;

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

        private readonly OrderedTableCache tableCache = new OrderedTableCache();
        private void RefreshServiceTarget()
        {
            nextServiceCheck = Time.unscaledTime + 0.25f;
            var operating = RestaurantOperatingManager.Instance;
            var hud = HUDController.Instance;
            bool closed = operating == null ||
                operating.State == RestaurantOperatingState.Closed ||
                operating.State == RestaurantOperatingState.Closing;
            if (closed && hud != null && hud.openCloseButton != null && hud.openCloseButton.gameObject.activeInHierarchy)
            {
                PointToUITransform(hud.openCloseButton.transform, new Vector2(0.5f, 0f), new Vector2(0f, -20f), new Vector3(0f, 0f, 180f));
                return;
            }
            if (statusArrow != null) statusArrow.gameObject.SetActive(false);
            if (pulseHighlight != null) pulseHighlight.gameObject.SetActive(false);
            Table pending = null;
            Table waiting = null;
            var tables = tableCache.GetTables();
            for (int i = 0; i < tables.Count; ++i)
            {
                var table = tables[i];
                if (table == null || !table.isActiveAndEnabled) continue;
                if (KitchenActor.TryFindReadyOrder(table, DeliveryCounter.Instance, out _, out _))
                {
                    if (currentTarget != table.transform) PointToTransform(table.transform, "¡SERVIR!");
                    else labelTextMesh.text = "¡SERVIR!";
                    return;
                }
                if (pending == null && table.HasPendingOrderToTake) pending = table;
                if (waiting == null && table.tableState == TableState.WaitingFood && table.HasUnservedOrders())
                    waiting = table;
            }
            if (pending != null)
            {
                if (currentTarget != pending.transform) PointToTransform(pending.transform, "¡TOMAR PEDIDO!");
                else labelTextMesh.text = "¡TOMAR PEDIDO!";
                return;
            }
            CookingStation readyStation = FindStationInState(StationState.DishReady, requireDish: true);
            if (readyStation != null)
            {
                if (currentTarget != readyStation.transform) PointToTransform(readyStation.transform, "¡RETIRAR PLATO!", 1.8f);
                else labelTextMesh.text = "¡RETIRAR PLATO!";
                return;
            }
            if (waiting != null)
            {
                CookingStation burntStation = FindStationInState(StationState.Burnt, requireDish: false);
                if (burntStation != null)
                {
                    if (currentTarget != burntStation.transform) PointToTransform(burntStation.transform, "¡LIMPIAR!", 1.8f);
                    else labelTextMesh.text = "¡LIMPIAR!";
                    return;
                }
                if (currentTarget != waiting.transform) PointToTransform(waiting.transform, "ESPERA SU PLATO");
                else labelTextMesh.text = "ESPERA SU PLATO";
                return;
            }
            currentTarget = null;
            indicatorRoot.SetActive(false);
            ResumeCameraFollowingIfFocused();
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
            nextServiceCheck = Time.unscaledTime + 0.25f;
            if (VillaDelChef.Managers.QuestManager.IsCropsExpansionUnlocked())
            {
                Hide();
                return;
            }

            var tm = TutorialManager.Instance;
            if (tm == null || !tm.isTutorialActive || tm.currentStep != TutorialStep.HarvestFirstCrop)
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
                    Transform shopTile = FindPhoneShopTile(phone);
                    if (shopTile != null)
                    {
                        PointToUITransform(shopTile, new Vector2(0.5f, 1f), new Vector2(0f, 8f), Vector3.zero);
                        return;
                    }

                    if (statusArrow != null) statusArrow.gameObject.SetActive(false);
                    if (pulseHighlight != null) pulseHighlight.gameObject.SetActive(false);
                    if (indicatorRoot != null) indicatorRoot.SetActive(false);
                    currentTarget = null;
                    hasManualTarget = false;
                    ResumeCameraFollowingIfFocused();
                    return;
                }

                RectTransform tab = phone.PhoneTab;
                if (tab != null && tab.gameObject.activeInHierarchy)
                {
                    PointToUITransform(tab, new Vector2(0.5f, 1f), new Vector2(0f, 20f), Vector3.zero);
                    return;
                }
            }

            if (statusArrow != null) statusArrow.gameObject.SetActive(false);
            if (pulseHighlight != null) pulseHighlight.gameObject.SetActive(false);
            if (indicatorRoot != null) indicatorRoot.SetActive(false);
            currentTarget = null;
            hasManualTarget = false;
            ResumeCameraFollowingIfFocused();
        }

        private void PointToUITransform(Transform target, Vector2 anchor, Vector2 anchoredPosition, Vector3 eulerRotation)
        {
            if (target == null) return;
            if (statusArrow == null)
            {
                GameObject pointer = new GameObject("TutorialOpenArrow", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                statusArrow = pointer.GetComponent<RectTransform>();
                UnityEngine.UI.LayoutElement layoutElement = pointer.AddComponent<UnityEngine.UI.LayoutElement>();
                layoutElement.ignoreLayout = true;
                var icon = pointer.GetComponent<UnityEngine.UI.Image>();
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
                GameObject pulseObj = new GameObject("TutorialPulseHighlight", typeof(RectTransform), typeof(UnityEngine.UI.Image));
                pulseHighlight = pulseObj.GetComponent<RectTransform>();
                UnityEngine.UI.LayoutElement pulseLayout = pulseObj.AddComponent<UnityEngine.UI.LayoutElement>();
                pulseLayout.ignoreLayout = true;
                pulseHighlightImage = pulseObj.GetComponent<UnityEngine.UI.Image>();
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

            if (indicatorRoot != null) indicatorRoot.SetActive(false);
            currentTarget = null;
            hasManualTarget = false;
            ResumeCameraFollowingIfFocused();
        }

        private static readonly System.Collections.Generic.List<UnityEngine.UI.Button> phoneButtons =
            new System.Collections.Generic.List<UnityEngine.UI.Button>();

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
                    float arrowPulse = 1.05f + Mathf.Sin(t * 8f) * 0.10f;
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

            Vector3 targetPos = Vector3.zero;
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
                float bounce = Mathf.Sin(Time.time * 5.5f) * 0.18f;
                indicatorRoot.transform.position = targetPos + new Vector3(0f, baseHeight + bounce, 0f);
            }

            // Efecto de pulso en la escala
            float scalePulse = 1.05f + Mathf.Sin(Time.time * 8f) * 0.08f;
            indicatorRoot.transform.localScale = new Vector3(scalePulse, scalePulse, 1f);
        }

        public void PointToTransform(Transform target, string label = null, float height = 1.6f)
        {
            if (target == null) return;
            currentTarget = target;
            hasManualTarget = false;
            baseHeight = height;

            if (labelTextMesh != null) labelTextMesh.text = string.IsNullOrEmpty(label) ? DefaultLabel : label;
            if (indicatorRoot != null) indicatorRoot.SetActive(true);

            // Centrar la cámara en el objetivo para que el jugador lo vea de inmediato
            if (VillaDelChef.PlayerInput.CameraController2D.Instance != null)
            {
                VillaDelChef.PlayerInput.CameraController2D.Instance.FocusOn(target.position);
                focusedCameraOnTarget = true;
            }
            else
            {
                focusedCameraOnTarget = false;
            }
        }

        public void PointToPosition(Vector3 pos, string label = null, float height = 1.6f)
        {
            currentTarget = null;
            manualTargetPosition = pos;
            hasManualTarget = true;
            baseHeight = height;

            if (labelTextMesh != null) labelTextMesh.text = string.IsNullOrEmpty(label) ? DefaultLabel : label;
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
            if (statusArrow != null) statusArrow.gameObject.SetActive(false);
            if (pulseHighlight != null) pulseHighlight.gameObject.SetActive(false);
            currentTarget = null;
            hasManualTarget = false;
            if (indicatorRoot != null) indicatorRoot.SetActive(false);
            ResumeCameraFollowingIfFocused();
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

        /// <summary>
        /// Busca automáticamente el objeto objetivo en el mundo según la etapa del tutorial.
        /// </summary>
        public void UpdateTargetForStep(VillaDelChef.Managers.TutorialStep step)
        {
            Hide();
            switch (step)
            {
                case VillaDelChef.Managers.TutorialStep.HarvestFirstCrop:
                    // Buscar la primera parcela de cultivo con cultivo o la primera en escena
                    if (!VillaDelChef.Managers.QuestManager.IsCropsExpansionUnlocked())
                    {
                        guidingPhone = true;
                        RefreshPhoneTarget();
                        return;
                    }
                    CropPlot targetPlot = null;
                    if (VillaDelChef.Managers.FarmingManager.Instance != null &&
                        VillaDelChef.Managers.FarmingManager.Instance.activePlots != null &&
                        VillaDelChef.Managers.FarmingManager.Instance.activePlots.Count > 0)
                    {
                        targetPlot = (VillaDelChef.Managers.FarmingManager.Instance.activePlots.Find(p => p != null && p.plantedCrop != null) is var cropPlotRef && cropPlotRef != null ? cropPlotRef
                                  : VillaDelChef.Managers.FarmingManager.Instance.activePlots.Find(p => p != null));
                    }
                    if (targetPlot == null)
                    {
                        var plots = FindObjectsByType<CropPlot>(FindObjectsInactive.Include);
                        targetPlot = (System.Linq.Enumerable.FirstOrDefault(plots, p => p != null && p.plantedCrop != null) is var cropPlotRef2 && cropPlotRef2 != null ? cropPlotRef2
                                  : System.Linq.Enumerable.FirstOrDefault(plots, p => p != null));
                    }
                    if (targetPlot != null)
                    {
                        PointToTransform(targetPlot.transform, "¡COSECHA!", 1.4f);
                    }
                    else
                    {
                        Hide();
                    }
                    break;

                case VillaDelChef.Managers.TutorialStep.CookFirstDish:
                    // Buscar la Cocina a Gas (CookingStation de tipo Cocina)
                    var stations = FindObjectsByType<CookingStation>();
                    CookingStation stove = null;
                    foreach (var s in stations)
                    {
                        if (s != null && s.stationType == StationType.Cocina)
                        {
                            stove = s;
                            break;
                        }
                    }
                    if (stove == null && stations.Length > 0) stove = stations[0];

                    if (stove != null)
                    {
                        PointToTransform(stove.transform, "¡A COCINAR!", 1.8f);
                    }
                    else
                    {
                        Hide();
                    }
                    break;

                case VillaDelChef.Managers.TutorialStep.ServeCustomer:
                    guidingService = true;
                    RefreshServiceTarget();
                    break;

                case VillaDelChef.Managers.TutorialStep.ExplainMarketAndFarming:
                case VillaDelChef.Managers.TutorialStep.ExplainQuestsAndFinish:
                case VillaDelChef.Managers.TutorialStep.Completed:
                default:
                    Hide();
                    break;
            }
        }
    }
}
