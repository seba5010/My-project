using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class InventoryUI : MonoBehaviour
    {
        private static InventoryUI _instance;
        public static InventoryUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Transform itemsContainer;
        public Button closeButton;
        public Text emptyMessageText;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            EnsureLayoutIntegrity();

            if (closeButton != null)
            {
                closeButton.onClick.RemoveListener(Close);
                closeButton.onClick.AddListener(Close);
            }

            GameEvents.OnInventoryUpdated += (id, count) =>
            {
                if (IsOpen())
                {
                    RefreshInventory();
                }
            };
        }

        public void EnsureLayoutIntegrity()
        {
            Transform root = panelRoot != null ? panelRoot.transform : transform;

            // 1. Close Button top-right anchor
            if (closeButton == null)
            {
                closeButton = root.Find("CloseBtn")?.GetComponent<Button>();
            }

            if (closeButton == null)
            {
                GameObject closeBtnObj = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button));
                closeBtnObj.transform.SetParent(root, false);
                closeButton = closeBtnObj.GetComponent<Button>();
                closeButton.onClick.AddListener(Close);
            }

            if (closeButton != null)
            {
                RectTransform closeRt = closeButton.GetComponent<RectTransform>();
                if (closeRt != null)
                {
                    closeRt.anchorMin = new Vector2(1f, 1f);
                    closeRt.anchorMax = new Vector2(1f, 1f);
                    closeRt.pivot = new Vector2(1f, 1f);
                    closeRt.sizeDelta = new Vector2(46f, 46f);
                    closeRt.anchoredPosition = new Vector2(-14f, -14f);
                }

                Image img = closeButton.GetComponent<Image>();
                if (img != null)
                {
                    if (img.sprite == null)
                    {
                        img.sprite = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice")
                                  ?? Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger");
                    }
                    if (img.sprite != null) img.type = Image.Type.Sliced;
                    img.color = new Color(0.92f, 0.25f, 0.25f, 1f);
                }

                Text txt = closeButton.GetComponentInChildren<Text>();
                if (txt == null)
                {
                    GameObject tObj = new GameObject("Text", typeof(RectTransform), typeof(Text), typeof(Shadow));
                    tObj.transform.SetParent(closeButton.transform, false);
                    RectTransform trt = tObj.GetComponent<RectTransform>();
                    trt.anchorMin = Vector2.zero;
                    trt.anchorMax = Vector2.one;
                    trt.offsetMin = Vector2.zero;
                    trt.offsetMax = Vector2.zero;
                    txt = tObj.GetComponent<Text>();
                    Shadow sh = tObj.GetComponent<Shadow>();
                    sh.effectColor = new Color(0.12f, 0.06f, 0.02f, 0.85f);
                    sh.effectDistance = new Vector2(1.5f, -1.5f);
                }

                if (txt != null)
                {
                    txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf") ?? Resources.GetBuiltinResource<Font>("Arial.ttf");
                    txt.text = "X";
                    txt.fontSize = 22;
                    txt.fontStyle = FontStyle.Bold;
                    txt.color = Color.white;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                }
            }

            // 2. Title top-center
            Transform titleTr = root.Find("Title");
            if (titleTr != null)
            {
                RectTransform tRt = titleTr.GetComponent<RectTransform>();
                if (tRt != null)
                {
                    tRt.anchorMin = new Vector2(0.5f, 1f);
                    tRt.anchorMax = new Vector2(0.5f, 1f);
                    tRt.pivot = new Vector2(0.5f, 1f);
                    tRt.sizeDelta = new Vector2(500f, 44f);
                    tRt.anchoredPosition = new Vector2(0f, -36f);
                }
                Text titleText = titleTr.GetComponent<Text>();
                if (titleText != null)
                {
                    titleText.alignment = TextAnchor.MiddleCenter;
                }
            }

            // 3. Empty message center
            if (emptyMessageText != null)
            {
                RectTransform emRt = emptyMessageText.rectTransform;
                emRt.anchorMin = new Vector2(0.5f, 0.5f);
                emRt.anchorMax = new Vector2(0.5f, 0.5f);
                emRt.pivot = new Vector2(0.5f, 0.5f);
                emRt.anchoredPosition = Vector2.zero;
                emptyMessageText.alignment = TextAnchor.MiddleCenter;
            }

            // 4. Inventory Scroll
            Transform scrollTr = root.Find("InventoryScroll");
            if (scrollTr != null)
            {
                RectTransform sRT = scrollTr.GetComponent<RectTransform>();
                if (sRT != null)
                {
                    sRT.anchorMin = new Vector2(0.05f, 0.05f);
                    sRT.anchorMax = new Vector2(0.95f, 0.84f);
                    sRT.offsetMin = Vector2.zero;
                    sRT.offsetMax = Vector2.zero;
                }
            }

            // 5. Ensure ScrollRect, Viewport, and ContentSizeFitter
            if (itemsContainer != null)
            {
                UIScrollHelper.EnsureScrollRectSetup(itemsContainer, isGrid: true, columns: 4);
            }
        }

        public bool IsOpen()
        {
            return (panelRoot != null && panelRoot.activeSelf) || gameObject.activeSelf;
        }

        public void Open()
        {
            EnsureLayoutIntegrity();
            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);
            RefreshInventory();
        }

        public void Close()
        {
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen()) Close();
            else Open();
        }

        public void RefreshInventory()
        {
            if (itemsContainer == null) return;

            foreach (Transform child in itemsContainer)
            {
                Destroy(child.gameObject);
            }

            // Load all known ingredients
            IngredientSO[] allIngredients = Resources.LoadAll<IngredientSO>("Ingredients");
            int populatedCount = 0;

            if (InventoryManager.Instance != null && allIngredients != null)
            {
                foreach (var ing in allIngredients)
                {
                    if (ing == null) continue;
                    int count = InventoryManager.Instance.GetItemCount(ing.ingredientID);
                    if (count > 0)
                    {
                        CreateItemCard(ing, count);
                        populatedCount++;
                    }
                }
            }

            if (emptyMessageText != null)
            {
                emptyMessageText.gameObject.SetActive(populatedCount == 0);
            }
        }

        private void CreateItemCard(IngredientSO ing, int count)
        {
            GameObject cardGO = new GameObject($"Slot_{ing.ingredientName}");
            cardGO.transform.SetParent(itemsContainer, false);

            RectTransform rt = cardGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(140, 150);

            Image bg = cardGO.AddComponent<Image>();
            bg.color = new Color(0.18f, 0.20f, 0.25f, 0.95f);

            // Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.sizeDelta = new Vector2(64, 64);
            iconRT.anchoredPosition = new Vector2(0f, 25f);
            Image iconImg = iconGO.AddComponent<Image>();
            if (ing.icon != null) iconImg.sprite = ing.icon;

            // Name
            GameObject nameGO = new GameObject("Name");
            nameGO.transform.SetParent(cardGO.transform, false);
            RectTransform nameRT = nameGO.AddComponent<RectTransform>();
            nameRT.sizeDelta = new Vector2(130, 30);
            nameRT.anchoredPosition = new Vector2(0f, -25f);
            Text nameText = nameGO.AddComponent<Text>();
            nameText.text = ing.ingredientName;
            nameText.fontSize = 15;
            nameText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            nameText.alignment = TextAnchor.MiddleCenter;
            nameText.color = Color.white;

            // Count badge
            GameObject badgeGO = new GameObject("CountBadge");
            badgeGO.transform.SetParent(cardGO.transform, false);
            RectTransform badgeRT = badgeGO.AddComponent<RectTransform>();
            badgeRT.sizeDelta = new Vector2(120, 25);
            badgeRT.anchoredPosition = new Vector2(0f, -55f);
            Text countText = badgeGO.AddComponent<Text>();
            countText.text = $"x{count}";
            countText.fontSize = 18;
            countText.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            countText.alignment = TextAnchor.MiddleCenter;
            countText.color = new Color(1f, 0.85f, 0.2f);
        }
    }
}
