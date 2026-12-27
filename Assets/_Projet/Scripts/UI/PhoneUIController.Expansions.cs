using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Sección Expansiones del teléfono (partida del dueño 2026-12-24): reemplaza a los
    /// carteles de pie del comedor como canal de compra de Huerto, Terraza, Taller y Mercado.
    /// Usa el mismo cobro canónico de ExpansionManager.UnlockExpansion (validación, doble
    /// confirmación de caja, XP, evento y guardado).
    /// </summary>
    public sealed partial class PhoneUIController
    {
        private static readonly Color ExpansionCardBg = new Color(1f, 0.975f, 0.93f, 1f);
        private static readonly Color ExpansionUnlockedBg = new Color(0.90f, 0.97f, 0.90f, 1f);
        private static readonly Color ExpansionHeaderBg = new Color(0.30f, 0.18f, 0.10f, 1f);
        private static readonly Color ExpansionHeaderText = new Color(1f, 0.88f, 0.52f, 1f);

        /// <summary>Expansiones que se muestran en la sección: vendibles o ya compradas.</summary>
        internal static List<ExpansionSO> GetPhoneExpansions()
        {
            var result = new List<ExpansionSO>();
            var mgr = ExpansionManager.Instance;
            if (mgr == null || mgr.GetAllExpansions() == null) return result;
            foreach (var exp in mgr.GetAllExpansions())
            {
                if (exp == null || string.IsNullOrEmpty(exp.expansionID)) continue;
                if (!mgr.IsExpansionUnlocked(exp.expansionID) && !ExpansionCatalogGate.IsSellable(exp.expansionID)) continue;
                result.Add(exp);
            }
            result.Sort((a, b) => a.costGold.CompareTo(b.costGold));
            return result;
        }

        public static Sprite GetExpansionArt(ExpansionSO exp)
        {
            if (exp == null) return null;
            string id = exp.expansionID ?? string.Empty;
            string suffix = id.StartsWith("exp_") ? id.Substring(4) : id;
            Sprite sign = LoadSprite("Construction/sign_expansion_" + suffix);
            return sign != null ? sign : exp.icon;
        }

        /// <summary>Panel de acceso en la pantalla de inicio, fuera de la grilla 4x4 de apps.</summary>
        private void BuildExpansionsHomeBanner()
        {
            var list = GetPhoneExpansions();
            if (list.Count == 0) return;
            int pending = 0;
            ExpansionSO next = null;
            var mgr = ExpansionManager.Instance;
            foreach (var exp in list)
            {
                if (mgr != null && mgr.IsExpansionUnlocked(exp.expansionID)) continue;
                pending++;
                if (next == null) next = exp;
            }

            RectTransform card = AddCard("ExpansionsBanner", 96, ExpansionHeaderBg);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 10;
            hlg.padding = new RectOffset(12, 12, 8, 8);

            AddExpansionArt(card, next != null ? next : list[0], 92f, 76f);

            RectTransform texts = NewUIObject("BannerTexts", card).GetComponent<RectTransform>();
            texts.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup vlg = texts.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;
            AddLabel(texts, "EXPANSIONES", 19, TextAnchor.MiddleLeft, ExpansionHeaderText, true, 26);
            string sub = pending == 0
                ? "¡Tu casona está completa!"
                : next != null ? $"{ChileanCurrency.Format(next.costGold)} · {next.displayName}" : $"{pending} por construir";
            AddLabel(texts, sub, 15, TextAnchor.MiddleLeft, new Color(0.98f, 0.94f, 0.86f, 1f), false, 22);

            RectTransform btn = NewUIObject("ExpansionsOpenBtn", card).GetComponent<RectTransform>();
            LayoutElement ble = btn.gameObject.AddComponent<LayoutElement>();
            ble.minWidth = 84; ble.preferredWidth = 84; ble.minHeight = 44; ble.preferredHeight = 44;
            Image bimg = btn.gameObject.AddComponent<Image>();
            EnsureTouchHeight(bimg, 44f);
            bimg.color = WarmAmber;
            ApplyButtonFrame(btn.gameObject, true);
            Button b = btn.gameObject.AddComponent<Button>();
            b.targetGraphic = bimg;
            ApplyButtonColors(b);
            b.onClick.AddListener(ShowExpansions);
            AddFullText(btn, "Ver", 16, TextAnchor.MiddleCenter, GetButtonTextColor(WarmAmber), true);
        }

        public void ShowExpansions()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Expansiones, "EXPANSIONES");

            var mgr = ExpansionManager.Instance;
            int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;

            RectTransform header = AddCard("ExpansionsHeader", 104, ExpansionHeaderBg);
            VerticalLayoutGroup hv = header.gameObject.AddComponent<VerticalLayoutGroup>();
            hv.childAlignment = TextAnchor.MiddleLeft;
            hv.childControlWidth = true;
            hv.childControlHeight = true;
            hv.childForceExpandWidth = true;
            hv.childForceExpandHeight = false;
            hv.spacing = 2;
            hv.padding = new RectOffset(16, 16, 10, 10);
            AddLabel(header, "Agranda tu casona", 21, TextAnchor.MiddleLeft, ExpansionHeaderText, true, 28);
            AddLabel(header, "Cada expansión abre una sala nueva del restaurante.", 15, TextAnchor.MiddleLeft, new Color(0.98f, 0.94f, 0.86f, 1f), false, 22);
            AddLabel(header, $"Tu caja: <b>{ChileanCurrency.Format(coins)}</b>", 15, TextAnchor.MiddleLeft, new Color(0.98f, 0.94f, 0.86f, 1f), false, 22);

            var list = GetPhoneExpansions();
            if (list.Count == 0 || mgr == null)
            {
                AddInfoText("Las expansiones aparecerán aquí cuando el restaurante esté listo.", 80);
                FinishExpansionsScreen();
                return;
            }

            foreach (var exp in list) BuildExpansionCard(mgr, exp);
            FinishExpansionsScreen();
        }

        private void FinishExpansionsScreen()
        {
            pendingScreenLayout = true;
            if (closeButton != null) closeButton.SetAsLastSibling();
        }

        private void BuildExpansionCard(ExpansionManager mgr, ExpansionSO exp)
        {
            bool unlocked = mgr.IsExpansionUnlocked(exp.expansionID);
            bool canBuy = mgr.CanUnlockExpansion(exp, out string reason);
            int currentCoins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int coinsAfter = currentCoins - exp.costGold;
            int comprometido = Presupuesto.Comprometido;
            bool showBudgetWarning = !unlocked && canBuy && coinsAfter >= 0 && coinsAfter < comprometido;

            RectTransform card = AddCard("ExpansionCard_" + exp.expansionID, showBudgetWarning ? 224 : 188, unlocked ? ExpansionUnlockedBg : ExpansionCardBg);
            HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 12;
            hlg.padding = new RectOffset(12, 12, 10, 10);

            AddExpansionArt(card, exp, 112f, 96f);

            RectTransform col = NewUIObject("Info", card).GetComponent<RectTransform>();
            col.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            VerticalLayoutGroup vlg = col.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 3;

            string name = string.IsNullOrEmpty(exp.displayName) ? exp.expansionID : exp.displayName;
            FitLabel(AddLabel(col, unlocked ? name + "  ✓" : name, 19, TextAnchor.MiddleLeft, unlocked ? EmeraldGreen : GoldenTitle, true, 26), 19);
            if (!string.IsNullOrEmpty(exp.description))
                FitLabel(AddLabel(col, exp.description, 15, TextAnchor.UpperLeft, MutedText, false, 64), 15);

            string reqLine = unlocked
                ? "Ya es parte de tu restaurante."
                : $"Nivel {exp.requiredRestaurantLevel}" + (exp.requiredMasteryStars > 0 ? $" · {exp.requiredMasteryStars} ★ de maestría" : "") + $" · +{exp.rewardXP} XP";
            AddLabel(col, reqLine, 15, TextAnchor.MiddleLeft, DarkText, false, 22);

            if (unlocked) return;

            if (showBudgetWarning)
            {
                FitLabel(AddLabel(col,
                    $"Después de pagar te quedan {ChileanCurrency.Format(coinsAfter)} y te vienen cuentas por {ChileanCurrency.Format(comprometido)}.",
                    14, TextAnchor.MiddleLeft, new Color(0.72f, 0.24f, 0.08f, 1f), false, 34), 14);
            }

            RectTransform btn = NewUIObject("BuyExpansionBtn", col).GetComponent<RectTransform>();
            LayoutElement ble = btn.gameObject.AddComponent<LayoutElement>();
            ble.minHeight = 44; ble.preferredHeight = 44;
            Image bimg = btn.gameObject.AddComponent<Image>();
            EnsureTouchHeight(bimg, 44f);
            Color bg = canBuy ? EmeraldGreen : new Color(0.62f, 0.58f, 0.52f, 1f);
            bimg.color = bg;
            ApplyButtonFrame(btn.gameObject, canBuy);
            Button b = btn.gameObject.AddComponent<Button>();
            b.targetGraphic = bimg;
            ApplyButtonColors(b);
            b.interactable = canBuy;
            string label = canBuy ? $"Construir · {ChileanCurrency.Format(exp.costGold)}" : $"{ChileanCurrency.Format(exp.costGold)} · {ShortReason(reason)}";
            Text t = AddFullText(btn, label, 15, TextAnchor.MiddleCenter, canBuy ? GetButtonTextColor(bg) : Color.white, true);
            t.raycastTarget = false;
            ExpansionSO captured = exp;
            b.onClick.AddListener(() => OnBuyExpansionClicked(captured, t));
        }

        /// <summary>El texto largo se achica hasta 14 para entrar entero en su espacio.</summary>
        private static void FitLabel(Text text, int size)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 14;
            text.resizeTextMaxSize = size;
        }

        private static string ShortReason(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return "No disponible";
            if (reason.StartsWith("Requiere nivel")) return "Falta nivel";
            if (reason.StartsWith("Saldo insuficiente")) return "Falta dinero";
            if (reason.Contains("maestría")) return "Faltan estrellas";
            return "No disponible";
        }

        private void AddExpansionArt(RectTransform parent, ExpansionSO exp, float width, float height)
        {
            RectTransform frame = NewUIObject("ExpansionArt", parent).GetComponent<RectTransform>();
            LayoutElement le = frame.gameObject.AddComponent<LayoutElement>();
            le.minWidth = width; le.preferredWidth = width; le.minHeight = height; le.preferredHeight = height;
            Image img = frame.gameObject.AddComponent<Image>();
            img.raycastTarget = false;
            img.preserveAspect = true;
            Sprite art = GetExpansionArt(exp);
            img.sprite = art;
            // R27: nunca un cuadro blanco con sprite null.
            img.enabled = art != null;
        }

        private void OnBuyExpansionClicked(ExpansionSO exp, Text label)
        {
            var mgr = ExpansionManager.Instance;
            if (mgr == null || exp == null) return;
            if (mgr.UnlockExpansion(exp))
            {
                var audio = AudioManager.Instance;
                if (audio != null) audio.PlayCoin();
                SetStatus($"¡{exp.displayName} en construcción!");
                ExpansionConstructionSequence.Play(exp);
                ShowExpansions();
                return;
            }
            string warning = mgr.CashConfirmation.Warning;
            if (!string.IsNullOrEmpty(warning))
            {
                SetStatus(mgr.CashConfirmation.Blocked ? warning : warning + " Pulsa otra vez para confirmar.");
                if (label != null && !mgr.CashConfirmation.Blocked) label.text = "Confirmar compra";
            }
            else
            {
                mgr.CanUnlockExpansion(exp, out string reason);
                SetStatus(string.IsNullOrEmpty(reason) ? "No se pudo comprar la expansión." : reason);
            }
        }
    }
}
