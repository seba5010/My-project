using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI
{
    public class QuestUI : MonoBehaviour
    {
        private static QuestUI _instance;
        public static QuestUI Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = Object.FindAnyObjectByType<QuestUI>(FindObjectsInactive.Include);
                }
                return _instance;
            }
            private set => _instance = value;
        }

        [Header("UI Root")]
        public GameObject panelRoot;
        public Transform questListContainer;
        public Button closeButton;
        public Text emptyMessageText;

        [Header("Attitude Selector (Fase 4)")]
        [Tooltip("Fila de actitud narrativa (Pragmático/Curioso/Acogedor). Se crea en runtime si falta.")]
        public RectTransform attitudeRow;

        private readonly Button[] attitudeButtons = new Button[3];
        private readonly Text[] attitudeButtonLabels = new Text[3];

        private static readonly string[] AttitudeNames = { "Pragmático", "Curioso", "Acogedor" };
        private static readonly NarrativeAttitude[] AttitudeValues =
        {
            NarrativeAttitude.Pragmatico,
            NarrativeAttitude.Curioso,
            NarrativeAttitude.Acogedor
        };

        private static readonly Dictionary<string, string> MerchantNameCache = new Dictionary<string, string>();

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

            GameEvents.OnQuestProgressMade += HandleQuestProgressMade;
            GameEvents.OnQuestCompleted += HandleQuestCompleted;
            GameEvents.OnQuestReadyToClaim += HandleQuestReadyToClaim;
            QuestManager.OnQuestsChanged -= HandleQuestsChanged;
            QuestManager.OnQuestsChanged += HandleQuestsChanged;
        }

        private void OnDisable()
        {
            EscapeRouter.Unregister(this);
        }

        private void OnDestroy()
        {
            EscapeRouter.Unregister(this);
            GameEvents.OnQuestProgressMade -= HandleQuestProgressMade;
            GameEvents.OnQuestCompleted -= HandleQuestCompleted;
            GameEvents.OnQuestReadyToClaim -= HandleQuestReadyToClaim;
            QuestManager.OnQuestsChanged -= HandleQuestsChanged;
            if (_instance == this) _instance = null;
        }

        private void HandleQuestProgressMade(QuestType type, string target, int amount)
        {
            if (IsOpen())
            {
                RefreshQuests();
            }
        }

        private void HandleQuestCompleted(QuestSO quest)
        {
            if (IsOpen())
            {
                RefreshQuests();
            }
        }

        private void HandleQuestReadyToClaim(QuestSO quest)
        {
            if (IsOpen())
            {
                RefreshQuests();
            }
        }

        private void HandleQuestsChanged()
        {
            if (IsOpen())
            {
                RefreshQuests();
            }
        }

        public void EnsureLayoutIntegrity()
        {
            if (panelRoot == null)
            {
                if (closeButton != null) closeButton.gameObject.SetActive(false);
                return;
            }
            Transform root = panelRoot.transform;

            // 0. Reubicar el panel en la esquina superior derecha (Regla Canónica 14 de AGENTS.md)
            // Anclado a (1, 1) con pivot (1, 1), ancho compacto 440 px y altura 560 px
            // dejando el 80% central de la pantalla completamente despejado para el restaurante.
            RectTransform rootRt = root.GetComponent<RectTransform>();
            if (rootRt != null)
            {
                rootRt.anchorMin = new Vector2(1f, 1f);
                rootRt.anchorMax = new Vector2(1f, 1f);
                rootRt.pivot = new Vector2(1f, 1f);
                rootRt.sizeDelta = new Vector2(440f, 560f);
                rootRt.anchoredPosition = new Vector2(-16f, -80f);
            }

            // 1. Close Button top-right anchor
            if (closeButton == null)
            {
                closeButton = (root.Find("CloseBtn") is var transformRef && transformRef != null ? transformRef.GetComponent<Button>() : null);
            }

            if (closeButton == null && panelRoot.activeInHierarchy)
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
                        img.sprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var spriteRef && spriteRef != null ? spriteRef
                                  : Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger"));
                    }
                    if (img.sprite != null) img.type = Image.Type.Sliced;
                    else img.enabled = false;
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

                UIFontHelper.SetupButton(closeButton, 1.10f, 0.90f);
                if (txt != null)
                {
                    txt.text = "✕";
                    UIFontHelper.ApplyCozyStyle(txt, 22, Color.white, true);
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
                    tRt.sizeDelta = new Vector2(360f, 44f);
                    tRt.anchoredPosition = new Vector2(-18f, -36f);
                }
                Text titleText = titleTr.GetComponent<Text>();
                if (titleText != null)
                {
                    titleText.alignment = TextAnchor.MiddleCenter;
                    UIFontHelper.ApplyCozyStyle(titleText, 24, new Color(1f, 0.90f, 0.40f), true);
                }
            }

            // 2b. Ajuste del scroll para dejar espacio a la fila de actitud (Fase 4).
            // El panel original deja el scroll hasta 84% de alto; se baja a 76% por código
            // (sin editar la escena) para intercalar la fila bajo el título.
            Transform questScrollTr = root.Find("QuestScroll");
            if (questScrollTr != null)
            {
                RectTransform qsRT = questScrollTr.GetComponent<RectTransform>();
                if (qsRT != null && qsRT.anchorMax.y > 0.76f)
                {
                    qsRT.anchorMax = new Vector2(qsRT.anchorMax.x, 0.76f);
                }
            }

            // 2c. Fila de actitud narrativa del jugador
            EnsureAttitudeSelector(root);

            // 3. Empty message center
            if (emptyMessageText != null)
            {
                RectTransform emRt = emptyMessageText.rectTransform;
                emRt.anchorMin = new Vector2(0.5f, 0.5f);
                emRt.anchorMax = new Vector2(0.5f, 0.5f);
                emRt.pivot = new Vector2(0.5f, 0.5f);
                emRt.sizeDelta = new Vector2(360f, 80f);
                emRt.anchoredPosition = Vector2.zero;
                emptyMessageText.alignment = TextAnchor.MiddleCenter;
            }

            // 4. Ensure ScrollRect, Viewport, and ContentSizeFitter
            if (questListContainer != null)
            {
                UIScrollHelper.EnsureScrollRectSetup(questListContainer, isGrid: false);
            }
        }

        private void Update()
        {
            if (IsOpen() && EscapeRouter.TryConsume(EscapePriority.Panel))
            {
                Close();
            }
        }

        public bool IsOpen()
        {
            // Panel hijo: el estado real lo dicta panelRoot, no el contenedor.
            if (panelRoot != null) return panelRoot.activeInHierarchy;
            return gameObject.activeInHierarchy;
        }

        public void Open()
        {
            gameObject.SetActive(true);
            if (panelRoot != null) panelRoot.SetActive(true);
            EnsureLayoutIntegrity();
            EscapeRouter.Register(this, Close);
            RefreshAttitudeSelector();
            RefreshQuests();
        }

        public void Close()
        {
            EscapeRouter.Unregister(this);
            if (panelRoot != null) panelRoot.SetActive(false);
            else gameObject.SetActive(false);
        }

        public void Toggle()
        {
            if (IsOpen()) Close();
            else Open();
        }

        public void RefreshQuests()
        {
            if (questListContainer == null || QuestManager.Instance == null) return;

            foreach (Transform child in questListContainer)
            {
                Destroy(child.gameObject);
            }

            int populated = 0;
            foreach (var aq in QuestManager.Instance.activeQuests)
            {
                if (aq == null || aq.questData == null) continue;
                CreateQuestCard(aq);
                populated++;
            }

            if (emptyMessageText != null)
            {
                emptyMessageText.gameObject.SetActive(populated == 0);
            }
        }

        private void CreateQuestCard(ActiveQuest aq)
        {
            GameObject cardGO = new GameObject($"Quest_{aq.questData.title}");
            cardGO.transform.SetParent(questListContainer, false);

            RectTransform rt = cardGO.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(392, 140);

            bool readyToClaim = QuestManager.Instance != null && QuestManager.Instance.IsReadyToClaim(aq);
            Image bg = cardGO.AddComponent<Image>();
            bg.color = aq.isCompleted
                ? new Color(0.15f, 0.28f, 0.20f, 0.95f)
                : readyToClaim
                    ? new Color(0.30f, 0.24f, 0.10f, 0.97f)
                    : new Color(0.18f, 0.20f, 0.26f, 0.95f);

            // Icon
            GameObject iconGO = new GameObject("Icon");
            iconGO.transform.SetParent(cardGO.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.sizeDelta = new Vector2(48, 48);
            iconRT.anchoredPosition = new Vector2(-155f, 0f);
            Image iconImg = iconGO.AddComponent<Image>();
            Sprite icon = aq.questData.icon;
            if (icon == null && aq.questData.questType == QuestType.CollectIngredients && !string.IsNullOrEmpty(aq.questData.targetID))
            {
                IngredientSO canonical = Resources.Load<IngredientSO>("Ingredients/" + aq.questData.targetID);
                if (canonical != null) icon = canonical.icon;
            }
            iconImg.sprite = icon;
            iconImg.enabled = icon != null; // R27: nunca placeholder blanco

            // Title
            GameObject titleGO = new GameObject("Title");
            titleGO.transform.SetParent(cardGO.transform, false);
            RectTransform titleRT = titleGO.AddComponent<RectTransform>();
            titleRT.sizeDelta = new Vector2(190, 28);
            titleRT.anchoredPosition = new Vector2(-20f, 40f);
            Text titleText = titleGO.AddComponent<Text>();
            titleText.text = aq.questData.title;
            Color titleColor = aq.isCompleted
                ? new Color(0.4f, 1f, 0.4f)
                : readyToClaim ? new Color(1f, 0.82f, 0.28f) : Color.white;
            UIFontHelper.ApplyCozyStyle(titleText, 16, titleColor, true);
            titleText.alignment = TextAnchor.MiddleLeft;
            titleText.horizontalOverflow = HorizontalWrapMode.Wrap;
            titleText.raycastTarget = false;

            // Description & Reward
            GameObject descGO = new GameObject("Description");
            descGO.transform.SetParent(cardGO.transform, false);
            RectTransform descRT = descGO.AddComponent<RectTransform>();
            descRT.sizeDelta = new Vector2(290, 64);
            descRT.anchoredPosition = new Vector2(10f, -18f);
            Text descText = descGO.AddComponent<Text>();
            string merchantLine = "";
            if (!string.IsNullOrEmpty(aq.questData.merchantID) && QuestManager.Instance != null)
            {
                string merchantName = GetMerchantDisplayName(aq.questData.merchantID);
                int chapter = QuestManager.Instance.GetMerchantStoryChapter(aq.questData.parentArcID);
                string relSign = aq.relationshipChange > 0 ? "+" : "";
                merchantLine = $"\n<color=#9FD8FF>{merchantName} · Relación {relSign}{aq.relationshipChange} · Historia {chapter}/3</color>";
            }
            descText.text = $"{QuestManager.GetObjectiveText(aq.questData)}{merchantLine}\n<color=#FFD700>Recompensa: +{Economy.ChileanCurrency.Format(aq.questData.rewardCoins)}  +{aq.questData.rewardXP} XP</color>";
            UIFontHelper.ApplyCozyStyle(descText, 14, new Color(0.85f, 0.85f, 0.9f), true);
            descText.alignment = TextAnchor.UpperLeft;
            descText.supportRichText = true;
            descText.horizontalOverflow = HorizontalWrapMode.Wrap;
            descText.verticalOverflow = VerticalWrapMode.Truncate;
            descText.raycastTarget = false;

            // Progress / Status Badge
            GameObject statusGO = new GameObject("StatusBadge");
            statusGO.transform.SetParent(cardGO.transform, false);
            RectTransform statusRT = statusGO.AddComponent<RectTransform>();
            statusRT.sizeDelta = new Vector2(86, 28);
            statusRT.anchoredPosition = new Vector2(132f, 40f);

            Image statusBg = statusGO.AddComponent<Image>();
            statusBg.color = aq.isCompleted
                ? new Color(0.2f, 0.7f, 0.3f)
                : readyToClaim ? new Color(0.86f, 0.56f, 0.10f) : new Color(0.25f, 0.45f, 0.75f);

            GameObject statusTextGO = new GameObject("Text");
            statusTextGO.transform.SetParent(statusGO.transform, false);
            RectTransform stRT = statusTextGO.AddComponent<RectTransform>();
            stRT.anchorMin = Vector2.zero;
            stRT.anchorMax = Vector2.one;
            stRT.offsetMin = Vector2.zero;
            stRT.offsetMax = Vector2.zero;
            Text stText = statusTextGO.AddComponent<Text>();
            int requiredAmount = Mathf.Max(1, aq.questData.requiredAmount);
            int shownProgress = Mathf.Clamp(aq.currentProgress, 0, requiredAmount);
            stText.text = aq.isCompleted
                ? "HECHA"
                : readyToClaim ? "COBRAR" : $"{shownProgress}/{requiredAmount}";
            UIFontHelper.ApplyCozyStyle(stText, 14, Color.white, true);
            stText.alignment = TextAnchor.MiddleCenter;
            stText.raycastTarget = false;

            if (readyToClaim)
            {
                Button claimButton = cardGO.AddComponent<Button>();
                claimButton.targetGraphic = bg;
                bool claimTriggered = false;
                claimButton.onClick.AddListener(() =>
                {
                    if (claimTriggered) return;
                    QuestManager manager = QuestManager.Instance;
                    if (manager == null || !manager.IsReadyToClaim(aq)) return;
                    claimTriggered = true;
                    claimButton.interactable = false;
                    manager.CompleteQuest(aq);
                    RefreshQuests();
                });
                UIFontHelper.SetupButton(claimButton, 1.02f, 0.97f);
            }
        }

        /// <summary>
        /// Nombre para mostrar de un comerciante (CharacterSO en Resources, con caché).
        /// </summary>
        private static string GetMerchantDisplayName(string merchantID)
        {
            if (string.IsNullOrEmpty(merchantID)) return "";

            string key = merchantID.ToLowerInvariant();
            if (MerchantNameCache.TryGetValue(key, out string cached) && !string.IsNullOrEmpty(cached))
            {
                return cached;
            }

            string displayName;
            var so = Resources.Load<CharacterSO>($"Characters/{key}");
            if (so != null && !string.IsNullOrEmpty(so.displayName))
            {
                displayName = so.displayName;
            }
            else
            {
                displayName = char.ToUpperInvariant(key[0]) + key.Substring(1).ToLowerInvariant();
            }

            MerchantNameCache[key] = displayName;
            return displayName;
        }

        /// <summary>
        /// Crea (una sola vez) la fila de selección de actitud narrativa bajo el título.
        /// Fase 4: el jugador elige su voz (Pragmático/Curioso/Acogedor); la elección
        /// afecta el diálogo de todos los comerciantes y se persiste con la partida.
        /// </summary>
        private void EnsureAttitudeSelector(Transform root)
        {
            if (attitudeRow == null)
            {
                Transform existing = root.Find("AttitudeRow");
                if (existing != null) attitudeRow = existing.GetComponent<RectTransform>();
            }

            if (attitudeRow == null)
            {
                GameObject rowObj = new GameObject("AttitudeRow", typeof(RectTransform));
                rowObj.transform.SetParent(root, false);
                attitudeRow = rowObj.GetComponent<RectTransform>();
            }

            if (attitudeRow == null) return;

            attitudeRow.anchorMin = new Vector2(0.5f, 1f);
            attitudeRow.anchorMax = new Vector2(0.5f, 1f);
            attitudeRow.pivot = new Vector2(0.5f, 1f);
            attitudeRow.sizeDelta = new Vector2(408f, 34f); // C100-P0-05: era 570 px, desbordaba el panel de 440 px
            attitudeRow.anchoredPosition = new Vector2(0f, -84f);

            if (attitudeRow.childCount == 0)
            {
                for (int i = 0; i < AttitudeValues.Length; i++)
                {
                    int index = i;
                    GameObject btnObj = new GameObject($"Attitude_{AttitudeValues[i]}", typeof(RectTransform), typeof(Image), typeof(Button));
                    btnObj.transform.SetParent(attitudeRow, false);

                    RectTransform brt = btnObj.GetComponent<RectTransform>();
                    brt.anchorMin = new Vector2(0f, 0.5f);
                    brt.anchorMax = new Vector2(0f, 0.5f);
                    brt.pivot = new Vector2(0f, 0.5f);
                    brt.sizeDelta = new Vector2(130f, 34f); // C100-P0-05: era 182 px; 3×130+2×8=406 px ≤ 408 px de fila
                    brt.anchoredPosition = new Vector2(index * 138f, 0f); // gap 8 px entre botones

                    Image bimg = btnObj.GetComponent<Image>();
                    bimg.color = new Color(0.25f, 0.30f, 0.40f, 0.95f);

                    Button btn = btnObj.GetComponent<Button>();
                    UIFontHelper.SetupButton(btn, 1.05f, 0.95f);
                    btn.onClick.AddListener(() =>
                    {
                        if (DialogueManager.Instance != null)
                        {
                            DialogueManager.Instance.SetPlayerAttitude(AttitudeValues[index]);
                        }
                        RefreshAttitudeSelector();
                    });

                    GameObject txtObj = new GameObject("Text", typeof(RectTransform), typeof(Text));
                    txtObj.transform.SetParent(btnObj.transform, false);
                    Text txt = txtObj.GetComponent<Text>();
                    UIFontHelper.ApplyCozyStyle(txt, 14, Color.white, true);
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.raycastTarget = false;
                    txt.text = AttitudeNames[index];
                    txtObj.GetComponent<RectTransform>().sizeDelta = brt.sizeDelta;

                    attitudeButtons[index] = btn;
                    attitudeButtonLabels[index] = txt;
                }
            }

            RefreshAttitudeSelector();
        }

        /// <summary>
        /// Resalta la actitud activa del jugador en la fila de selección.
        /// </summary>
        private void RefreshAttitudeSelector()
        {
            NarrativeAttitude current = DialogueManager.Instance != null
                ? DialogueManager.Instance.GetPlayerAttitude()
                : NarrativeAttitude.Pragmatico;

            for (int i = 0; i < attitudeButtons.Length; i++)
            {
                if (attitudeButtons[i] == null) continue;

                bool isActive = AttitudeValues[i] == current;

                Image img = attitudeButtons[i].GetComponent<Image>();
                if (img != null)
                {
                    img.color = isActive
                        ? new Color(0.85f, 0.62f, 0.20f, 1f)
                        : new Color(0.25f, 0.30f, 0.40f, 0.95f);
                }

                if (attitudeButtonLabels[i] != null)
                {
                    attitudeButtonLabels[i].fontStyle = isActive ? FontStyle.Bold : FontStyle.Normal;
                }
            }
        }
    }
}
