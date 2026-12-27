using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Farming;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Menú modal de selección y siembra de cultivos para las parcelas del huerto (Farming).
    /// Permite al jugador visualizar todos los cultivos disponibles, tiempos de crecimiento,
    /// rendimiento de cosecha y costo de semillas, seleccionando qué plantar en cada parcela.
    /// </summary>
    public class CropSelectionUI : MonoBehaviour
    {
        private static CropSelectionUI _instance;
        public static CropSelectionUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<CropSelectionUI>(FindObjectsInactive.Include);
                    if (_instance == null)
                    {
                        Canvas canvas = UICanvasHelper.FindInterfaceCanvas();
                        if (canvas != null)
                        {
                            GameObject modalGO = new GameObject("CropSelectionModal_Auto", typeof(RectTransform), typeof(CropSelectionUI));
                            modalGO.transform.SetParent(canvas.transform, false);
                            _instance = modalGO.GetComponent<CropSelectionUI>();
                            _instance.EnsureLayoutIntegrity();
                        }
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root & Controls")]
        public GameObject panelRoot;
        public Text titleText;
        public Text subtitleText;
        public Button closeButton;
        public Transform cropsContainer;

        private CropPlot targetPlot;
        private List<CropSO> cachedCrops = new List<CropSO>();

        public bool IsOpen => (panelRoot != null ? panelRoot : gameObject).activeInHierarchy;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
                closeButton.transform.SetAsLastSibling();
            }
            Close();
        }

        private void Update()
        {
            if (!IsOpen) return;
            if (EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                Close();
            }
        }

        public void EnsureLayoutIntegrity()
        {
            if (panelRoot == null)
            {
                panelRoot = gameObject;
            }

            RectTransform rootRT = panelRoot.GetComponent<RectTransform>();
            if (rootRT == null) rootRT = panelRoot.AddComponent<RectTransform>();
            rootRT.anchorMin = new Vector2(0.5f, 0.5f);
            rootRT.anchorMax = new Vector2(0.5f, 0.5f);
            rootRT.pivot = new Vector2(0.5f, 0.5f);
            rootRT.sizeDelta = new Vector2(760f, 540f);

            Image bg = panelRoot.GetComponent<Image>();
            if (bg == null) bg = panelRoot.AddComponent<Image>();
            bg.color = new Color(0.12f, 0.15f, 0.18f, 0.98f);

            // 1. Close Button top-right
            if (closeButton == null)
            {
                Transform closeT = panelRoot.transform.Find("CloseBtn");
                if (closeT != null) closeButton = closeT.GetComponent<Button>();
            }

            if (closeButton == null)
            {
                GameObject closeObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                closeObj.transform.SetParent(panelRoot.transform, false);
                closeButton = closeObj.GetComponent<Button>();

                RectTransform cRT = closeObj.GetComponent<RectTransform>();
                cRT.anchorMin = new Vector2(1f, 1f);
                cRT.anchorMax = new Vector2(1f, 1f);
                cRT.pivot = new Vector2(1f, 1f);
                cRT.sizeDelta = new Vector2(48f, 48f);
                cRT.anchoredPosition = new Vector2(-12f, -12f);

                Image cImg = closeObj.GetComponent<Image>();
                Sprite dangerSp = (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var dangerRef && dangerRef != null
                    ? dangerRef
                    : Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger"));
                if (dangerSp != null)
                {
                    cImg.sprite = dangerSp;
                    cImg.type = Image.Type.Sliced;
                }
                else
                {
                    cImg.enabled = false;
                }
                cImg.color = new Color(0.92f, 0.25f, 0.25f, 1f);
                UIFontHelper.SetupButton(closeButton, 1.10f, 0.90f);

                GameObject cTxtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                cTxtObj.transform.SetParent(closeObj.transform, false);
                Text cTxt = cTxtObj.GetComponent<Text>();
                cTxt.text = "✕";
                UIFontHelper.ApplyCozyStyle(cTxt, 22, Color.white, true);
                cTxt.alignment = TextAnchor.MiddleCenter;
                cTxt.raycastTarget = false;

                RectTransform ctRT = cTxtObj.GetComponent<RectTransform>();
                ctRT.anchorMin = Vector2.zero;
                ctRT.anchorMax = Vector2.one;
                ctRT.sizeDelta = Vector2.zero;

                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
                closeButton.transform.SetAsLastSibling();
            }

            // 2. Title top-center
            if (titleText == null)
            {
                Transform tT = panelRoot.transform.Find("Title");
                if (tT != null) titleText = tT.GetComponent<Text>();
            }

            if (titleText == null)
            {
                GameObject titleObj = new GameObject("Title", typeof(RectTransform), typeof(Text));
                titleObj.transform.SetParent(panelRoot.transform, false);
                titleText = titleObj.GetComponent<Text>();
                titleText.text = "🌱 Huerto del Valle: ¿Qué deseas cultivar?";
                UIFontHelper.ApplyCozyStyle(titleText, 22, new Color(1f, 0.90f, 0.40f), true);
                titleText.alignment = TextAnchor.MiddleCenter;

                RectTransform tRT = titleObj.GetComponent<RectTransform>();
                tRT.anchorMin = new Vector2(0.5f, 1f);
                tRT.anchorMax = new Vector2(0.5f, 1f);
                tRT.pivot = new Vector2(0.5f, 1f);
                tRT.sizeDelta = new Vector2(600f, 36f);
                tRT.anchoredPosition = new Vector2(0f, -22f);
            }

            // 3. Subtitle
            if (subtitleText == null)
            {
                Transform stT = panelRoot.transform.Find("Subtitle");
                if (stT != null) subtitleText = stT.GetComponent<Text>();
            }

            if (subtitleText == null)
            {
                GameObject subObj = new GameObject("Subtitle", typeof(RectTransform), typeof(Text));
                subObj.transform.SetParent(panelRoot.transform, false);
                subtitleText = subObj.GetComponent<Text>();
                subtitleText.text = "Selecciona una semilla para plantar en esta parcela y cosechar insumos frescos.";
                UIFontHelper.ApplyCozyStyle(subtitleText, 14, new Color(0.85f, 0.88f, 0.92f), true);
                subtitleText.alignment = TextAnchor.MiddleCenter;

                RectTransform sRT = subObj.GetComponent<RectTransform>();
                sRT.anchorMin = new Vector2(0.5f, 1f);
                sRT.anchorMax = new Vector2(0.5f, 1f);
                sRT.pivot = new Vector2(0.5f, 1f);
                sRT.sizeDelta = new Vector2(650f, 28f);
                sRT.anchoredPosition = new Vector2(0f, -54f);
            }

            // 4. ScrollView & Container
            if (cropsContainer == null)
            {
                Transform scrollT = panelRoot.transform.Find("CropsScroll");
                if (scrollT != null)
                {
                    Transform contentT = (scrollT.Find("Viewport/Content") is var transformRef && transformRef != null ? transformRef : scrollT.Find("Content"));
                    if (contentT != null) cropsContainer = contentT;
                }
            }

            if (cropsContainer == null)
            {
                GameObject scrollObj = new GameObject("CropsScroll", typeof(RectTransform), typeof(ScrollRect), typeof(Image), typeof(Mask));
                scrollObj.transform.SetParent(panelRoot.transform, false);

                RectTransform scRT = scrollObj.GetComponent<RectTransform>();
                scRT.anchorMin = new Vector2(0.04f, 0.04f);
                scRT.anchorMax = new Vector2(0.96f, 0.82f);
                scRT.offsetMin = Vector2.zero;
                scRT.offsetMax = Vector2.zero;

                Image scImg = scrollObj.GetComponent<Image>();
                scImg.color = new Color(0.08f, 0.10f, 0.12f, 0.60f);

                Mask mask = scrollObj.GetComponent<Mask>();
                mask.showMaskGraphic = false;

                ScrollRect sr = scrollObj.GetComponent<ScrollRect>();
                sr.horizontal = false;
                sr.vertical = true;

                GameObject contentObj = new GameObject("Content", typeof(RectTransform), typeof(GridLayoutGroup), typeof(ContentSizeFitter));
                contentObj.transform.SetParent(scrollObj.transform, false);
                cropsContainer = contentObj.transform;

                RectTransform cRT = contentObj.GetComponent<RectTransform>();
                cRT.anchorMin = new Vector2(0f, 1f);
                cRT.anchorMax = new Vector2(1f, 1f);
                cRT.pivot = new Vector2(0.5f, 1f);
                cRT.sizeDelta = new Vector2(0f, 600f);

                GridLayoutGroup glg = contentObj.GetComponent<GridLayoutGroup>();
                glg.cellSize = new Vector2(160f, 228f);
                glg.spacing = new Vector2(14f, 14f);
                glg.padding = new RectOffset(12, 12, 12, 12);
                glg.childAlignment = TextAnchor.UpperCenter;

                ContentSizeFitter csf = contentObj.GetComponent<ContentSizeFitter>();
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

                sr.content = cRT;
            }

            if (closeButton != null)
            {
                closeButton.transform.SetAsLastSibling();
            }
        }

        public void OpenForPlot(CropPlot plot)
        {
            if (plot == null) return;

            EnsureLayoutIntegrity();
            targetPlot = plot;

            if (FarmingManager.Instance != null && FarmingManager.Instance.allCrops.Count > 0)
            {
                cachedCrops = new List<CropSO>(FarmingManager.Instance.allCrops);
            }
            else
            {
                cachedCrops = new List<CropSO>(Resources.LoadAll<CropSO>("Crops"));
            }

            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);

            PopulateCropCards();
            if (closeButton != null) closeButton.transform.SetAsLastSibling();
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayButtonClick();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
            targetPlot = null;
        }

        private void PopulateCropCards()
        {
            if (cropsContainer == null) return;

            // Clear old cards
            for (int i = cropsContainer.childCount - 1; i >= 0; i--)
            {
                Destroy(cropsContainer.GetChild(i).gameObject);
            }

            int playerLevel = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : 1;
            int playerGold = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 999;

            foreach (var crop in cachedCrops)
            {
                if (crop == null) continue;

                bool isUnlocked = playerLevel >= crop.unlockLevel;
                bool canAfford = playerGold >= crop.seedCost;

                GameObject cardObj = new GameObject($"Card_{crop.cropID}", typeof(RectTransform), typeof(Image));
                cardObj.transform.SetParent(cropsContainer, false);

                Image cardImg = cardObj.GetComponent<Image>();
                cardImg.color = isUnlocked ? new Color(0.18f, 0.22f, 0.28f, 0.95f) : new Color(0.12f, 0.14f, 0.16f, 0.85f);

                // 1. Icon Container
                GameObject iconObj = new GameObject("CropIcon", typeof(RectTransform), typeof(Image));
                iconObj.transform.SetParent(cardObj.transform, false);
                RectTransform iconRT = iconObj.GetComponent<RectTransform>();
                iconRT.anchorMin = new Vector2(0.5f, 1f);
                iconRT.anchorMax = new Vector2(0.5f, 1f);
                iconRT.pivot = new Vector2(0.5f, 1f);
                iconRT.sizeDelta = new Vector2(56f, 56f);
                iconRT.anchoredPosition = new Vector2(0f, -10f);

                Image iconImg = iconObj.GetComponent<Image>();
                Sprite iconSp = (crop.seedIcon != null ? crop.seedIcon : crop.readyStageSprite);
                if (iconSp == null && crop.harvestIngredient != null) iconSp = crop.harvestIngredient.icon;
                if (iconSp != null) iconImg.sprite = iconSp;
                iconImg.enabled = iconSp != null;
                iconImg.preserveAspect = true;
                iconImg.color = isUnlocked ? Color.white : new Color(0.5f, 0.5f, 0.5f, 0.7f);
                iconImg.raycastTarget = false;

                // 2. Crop Name Text
                GameObject nameObj = new GameObject("NameText", typeof(RectTransform), typeof(Text));
                nameObj.transform.SetParent(cardObj.transform, false);
                RectTransform nameRT = nameObj.GetComponent<RectTransform>();
                nameRT.anchorMin = new Vector2(0f, 1f);
                nameRT.anchorMax = new Vector2(1f, 1f);
                nameRT.pivot = new Vector2(0.5f, 1f);
                nameRT.sizeDelta = new Vector2(0f, 32f);
                nameRT.anchoredPosition = new Vector2(0f, -70f);

                Text nameTxt = nameObj.GetComponent<Text>();
                nameTxt.text = crop.cropName;
                UIFontHelper.ApplyCozyStyle(nameTxt, 14, isUnlocked ? new Color(1f, 0.92f, 0.65f) : Color.gray, true);
                nameTxt.alignment = TextAnchor.MiddleCenter;
                nameTxt.raycastTarget = false;

                // 3. Info Text (Harvest + Growth Time)
                GameObject infoObj = new GameObject("InfoText", typeof(RectTransform), typeof(Text));
                infoObj.transform.SetParent(cardObj.transform, false);
                RectTransform infoRT = infoObj.GetComponent<RectTransform>();
                infoRT.anchorMin = new Vector2(0f, 1f);
                infoRT.anchorMax = new Vector2(1f, 1f);
                infoRT.pivot = new Vector2(0.5f, 1f);
                infoRT.sizeDelta = new Vector2(0f, 40f);
                infoRT.anchoredPosition = new Vector2(0f, -104f);

                Text infoTxt = infoObj.GetComponent<Text>();
                string ingName = crop.harvestIngredient != null ? crop.harvestIngredient.ingredientName : "Cosecha";
                infoTxt.text = $"🌾 x{crop.harvestAmount} {ingName}\n⏱ {crop.totalGrowthTimeSeconds:0}s";
                UIFontHelper.ApplyCozyStyle(infoTxt, 14, new Color(0.80f, 0.88f, 0.95f), true);
                infoTxt.alignment = TextAnchor.MiddleCenter;
                infoTxt.raycastTarget = false;

                // 4. Cost Text
                GameObject costObj = new GameObject("CostText", typeof(RectTransform), typeof(Text));
                costObj.transform.SetParent(cardObj.transform, false);
                RectTransform costRT = costObj.GetComponent<RectTransform>();
                costRT.anchorMin = new Vector2(0f, 1f);
                costRT.anchorMax = new Vector2(1f, 1f);
                costRT.pivot = new Vector2(0.5f, 1f);
                costRT.sizeDelta = new Vector2(0f, 24f);
                costRT.anchoredPosition = new Vector2(0f, -146f);

                Text costTxt = costObj.GetComponent<Text>();
                costTxt.text = isUnlocked ? (crop.seedCost > 0 ? $"{ChileanCurrency.Format(crop.seedCost)} CLP" : "🌱 Gratis") : $"🔒 Nivel {crop.unlockLevel}";
                Color costCol = isUnlocked ? (canAfford ? new Color(1f, 0.84f, 0.2f) : Color.red) : Color.gray;
                UIFontHelper.ApplyCozyStyle(costTxt, 14, costCol, true);
                costTxt.alignment = TextAnchor.MiddleCenter;
                costTxt.raycastTarget = false;

                // 5. Plant Button
                GameObject btnObj = new GameObject("PlantButton", typeof(RectTransform), typeof(Image), typeof(Button));
                btnObj.transform.SetParent(cardObj.transform, false);
                RectTransform btnRT = btnObj.GetComponent<RectTransform>();
                btnRT.anchorMin = new Vector2(0.5f, 0f);
                btnRT.anchorMax = new Vector2(0.5f, 0f);
                btnRT.pivot = new Vector2(0.5f, 0f);
                btnRT.sizeDelta = new Vector2(136f, 44f);
                btnRT.anchoredPosition = new Vector2(0f, 8f);

                Image btnImg = btnObj.GetComponent<Image>();
                Button btn = btnObj.GetComponent<Button>();

                if (!isUnlocked)
                {
                    btnImg.color = new Color(0.3f, 0.3f, 0.35f, 0.6f);
                    btn.interactable = false;
                }
                else if (!canAfford)
                {
                    btnImg.color = new Color(0.5f, 0.2f, 0.2f, 0.8f);
                    btn.interactable = false;
                }
                else
                {
                    btnImg.color = UIDesignTheme.ColorSuccess;
                    btn.interactable = true;
                }

                UIFontHelper.SetupButton(btn, 1.05f, 0.95f);

                GameObject btnTxtObj = new GameObject("BtnText", typeof(RectTransform), typeof(Text));
                btnTxtObj.transform.SetParent(btnObj.transform, false);
                RectTransform btRT = btnTxtObj.GetComponent<RectTransform>();
                btRT.anchorMin = Vector2.zero;
                btRT.anchorMax = Vector2.one;
                btRT.sizeDelta = Vector2.zero;

                Text btnTxt = btnTxtObj.GetComponent<Text>();
                btnTxt.text = isUnlocked ? "🌱 Sembrar" : "Bloqueado";
                UIFontHelper.ApplyCozyStyle(btnTxt, 14, Color.white, true);
                btnTxt.alignment = TextAnchor.MiddleCenter;
                btnTxt.raycastTarget = false;

                // Click event
                var selectedCrop = crop;
                btn.onClick.AddListener(() =>
                {
                    OnPlantCropClicked(selectedCrop);
                });
            }
        }

        private void OnPlantCropClicked(CropSO crop)
        {
            if (targetPlot == null || crop == null) return;

            if (ProgressionManager.Instance != null && ProgressionManager.Instance.CurrentLevel < crop.unlockLevel)
            {
                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"¡Desbloqueas {crop.cropName} en el Nivel {crop.unlockLevel}!", targetPlot.transform.position + Vector3.up * 0.5f, Color.yellow);
                return;
            }

            // Sembrar en la parcela objetivo (CropPlot.Plant valida y cobra seedCost una sola vez).
            // F7 (L4_12): se eliminó PlayHarvest() de aquí porque sonaba a cosecha y se
            // sumaba al pop de siembra. CropPlot.Plant() emite el único SFX (touch_pop).
            if (!targetPlot.Plant(crop))
            {
                return;
            }
            if (FloatingTextManager.Instance is var floatingTextManagerRef3 && floatingTextManagerRef3 != null) floatingTextManagerRef3.Show($"🌱 ¡Sembraste {crop.cropName}!", targetPlot.transform.position + Vector3.up * 0.5f, Color.green);

            Close();
        }
    }
}
