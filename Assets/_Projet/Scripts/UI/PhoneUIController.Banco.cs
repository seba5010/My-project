using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.UI
{
    /// <summary>App del Banco 5010 (ficticio): saldo por depositar y movimientos de tarjeta.</summary>
    public sealed partial class PhoneUIController
    {
        private static readonly Color BankBg = new Color(0.12f, 0.24f, 0.36f, 1f);
        private static readonly Color BankTitle = new Color(1f, 0.88f, 0.52f, 1f);
        private static readonly Color BankText = new Color(0.94f, 0.96f, 0.98f, 1f);

        private static bool CardUnlocked =>
            ProgressionManager.Instance != null && ProgressionManager.Instance.CurrentLevel >= RestaurantPayments.CardUnlockLevel;

        public void ShowBank()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Banco, "BANCO 5010");
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

            RectTransform header = AddCard("BankHeader", 118, BankBg);
            VerticalLayoutGroup vlg = header.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;
            vlg.padding = new RectOffset(16, 16, 10, 10);
            AddLabel(header, "Por depositar", 15, TextAnchor.MiddleLeft, BankText, false, 22);
            AddLabel(header, ChileanCurrency.Format(save != null ? save.bankPending : 0), 28, TextAnchor.MiddleLeft, BankTitle, true, 38);
            AddLabel(header, "Llega a tu caja al cerrar el restaurante.", 15, TextAnchor.MiddleLeft, BankText, false, 22);

            if (save != null) BuildSavings(save);

            if (!CardUnlocked)
                AddInfoText($"Tus clientes podrán pagar con tarjeta desde el nivel {RestaurantPayments.CardUnlockLevel}. Por ahora pagan en efectivo: ¡cóbralo rápido y gana un extra!", 90);
            else
                AddInfoText("Comisión del banco: 2% de cada pago con tarjeta.", 44);

            if (save != null)
            {
                CreateButton($"Ver boletas ({save.receipts.Count})", EmeraldGreen, ShowReceipts, 48);
                foreach (BankMovementSaveEntry move in save.bankMovements)
                {
                    if (move == null) continue;
                    RectTransform row = AddCard("BankMovement", 52, new Color(1f, 0.975f, 0.93f, 1f));
                    HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                    hlg.childAlignment = TextAnchor.MiddleLeft;
                    hlg.childControlWidth = hlg.childControlHeight = true;
                    hlg.childForceExpandWidth = false;
                    hlg.childForceExpandHeight = true;
                    hlg.spacing = 8;
                    hlg.padding = new RectOffset(14, 14, 6, 6);
                    Text label = AddLabel(row, $"Día {move.day} · {move.label}", 15, TextAnchor.MiddleLeft, DarkText, false, 30);
                    LayoutElement grow = label.GetComponent<LayoutElement>();
                    if (grow == null) grow = label.gameObject.AddComponent<LayoutElement>();
                    grow.flexibleWidth = 1f;
                    string sign = move.amount < 0 ? "−" : "+";
                    AddLabel(row, sign + ChileanCurrency.Format(Mathf.Abs(move.amount)), 16, TextAnchor.MiddleRight,
                        move.amount < 0 ? MutedText : new Color(0.13f, 0.42f, 0.18f, 1f), true, 30);
                }
            }
            FinishExpansionsScreen();
        }

        private int savingsAmount;

        /// <summary>Cuenta de ahorro: escribir el monto y guardar o sacar.</summary>
        private void BuildSavings(SaveData save)
        {
            RectTransform card = AddCard("BankSavings", 140, new Color(0.13f, 0.34f, 0.26f, 1f));
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;
            vlg.padding = new RectOffset(16, 16, 10, 10);
            AddLabel(card, "Tu ahorro", 15, TextAnchor.MiddleLeft, BankText, false, 22);
            AddLabel(card, ChileanCurrency.Format(save.bankSavings), 28, TextAnchor.MiddleLeft, BankTitle, true, 38);
            int hoy = BancoAhorro.InteresDe(save.bankInterestBase), manana = BancoAhorro.InteresDe(save.bankSavings);
            AddLabel(card, save.bankSavings == 0 ? "Guarda plata y gana 1 % por cada día que trabajes."
                : hoy > 0 ? $"Hoy ganas {ChileanCurrency.Format(hoy)} al cerrar, si atiendes a alguien."
                : $"Desde mañana ganas {ChileanCurrency.Format(manana)} por día trabajado.", 15, TextAnchor.MiddleLeft, BankText, false, 24);
            AddLabel(card, $"Gana interés hasta {ChileanCurrency.Format(BancoAhorro.MaximoQueGana)}.", 15, TextAnchor.MiddleLeft, BankText, false, 22);

            RectTransform row = AddCard("BankAmount", 56, Color.clear);
            InputField input = AddInputField(row, "¿Cuánto? Escribe el monto");
            RectTransform box = (RectTransform)input.transform;
            box.anchorMax = Vector2.one;
            box.offsetMin = new Vector2(0f, 3f);
            box.offsetMax = new Vector2(0f, -3f);
            input.contentType = InputField.ContentType.IntegerNumber;
            input.characterLimit = 9;
            input.textComponent.fontSize = UIFontHelper.ScaleFontSize(22, 18);
            input.textComponent.alignment = TextAnchor.MiddleCenter;
            if (savingsAmount > 0) input.text = savingsAmount.ToString();
            input.onValueChanged.AddListener(t => savingsAmount = int.TryParse(t, out int n) && n > 0 ? n : 0);

            RectTransform quick = SavingsRow("BankQuick", 46);
            foreach (int step in new[] { 10000, 50000 })
            {
                int add = step;
                CreateSmallPillButton(quick, "+" + ChileanCurrency.Format(add), () => input.text = (savingsAmount + add).ToString(), WarmAmber, 42f);
            }
            CreateSmallPillButton(quick, "Borrar", () => input.text = "", WarmAmber, 42f);

            RectTransform actions = SavingsRow("BankActions", 54);
            CreateSmallPillButton(actions, "GUARDAR", () => MoveSavings(true), EmeraldGreen, 50f);
            CreateSmallPillButton(actions, "SACAR", () => MoveSavings(false), WarmAmber, 50f);
        }

        private RectTransform SavingsRow(string name, float height)
        {
            RectTransform row = AddCard(name, height, Color.clear);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = true;
            hlg.spacing = 8;
            return row;
        }

        private void MoveSavings(bool deposit)
        {
            int amount = savingsAmount;
            string message;
            bool done = false;
            if (amount <= 0) message = "Escribe cuánta plata quieres mover.";
            else if (deposit)
            {
                done = BancoAhorro.Guardar(amount);
                message = done ? $"Guardaste {ChileanCurrency.Format(amount)}." : "No tienes tanta plata en la caja.";
            }
            else
            {
                done = BancoAhorro.Retirar(amount);
                message = done ? $"Sacaste {ChileanCurrency.Format(amount)}." : "No tienes tanto en tu ahorro.";
            }
            if (done) { savingsAmount = 0; ShowBank(); }
            SetStatus(message);
        }

        /// <summary>Historial de boletas: a mano (efectivo) y digitales (tarjeta).</summary>
        public void ShowReceipts()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Boletas, "BOLETAS");
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null || save.receipts.Count == 0)
                AddInfoText("Aquí se guardan las boletas de tus clientes. Abre el restaurante y atiende al primero.", 90);
            else
                foreach (ReceiptSaveEntry receipt in save.receipts)
                    if (receipt != null) BuildReceiptRow(receipt);
            FinishExpansionsScreen();
        }

        private void BuildReceiptRow(ReceiptSaveEntry receipt)
        {
            RectTransform row = AddCard("ReceiptRow", 72, receipt.card ? new Color(0.92f, 0.96f, 1f) : new Color(1f, 0.975f, 0.93f));
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = hlg.childForceExpandHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.spacing = 8;
            hlg.padding = new RectOffset(16, 16, 8, 8);
            Text label = AddLabel(row, $"N° {receipt.number:0000} · {receipt.customer}\nDía {receipt.day} · {(receipt.card ? "Tarjeta" : "Efectivo")}",
                15, TextAnchor.MiddleLeft, DarkText, false, 52);
            label.GetComponent<LayoutElement>().flexibleWidth = 1f;
            AddLabel(row, ChileanCurrency.Format(receipt.total), 18, TextAnchor.MiddleRight, new Color(0.13f, 0.42f, 0.18f), true, 52);
            Button open = row.gameObject.AddComponent<Button>();
            open.targetGraphic = row.GetComponent<Image>();
            ApplyButtonColors(open);
            open.onClick.AddListener(() => ShowReceipt(receipt));
        }

        private void ShowReceipt(ReceiptSaveEntry receipt)
        {
            BeginScreen(View.Boleta, receipt.card ? "BOLETA DIGITAL" : "BOLETA A MANO");
            RectTransform holder = AddCard("ReceiptHolder", ReceiptPaperUI.Height + 12f, Color.clear);
            RectTransform paper = ReceiptPaperUI.Build(holder, receipt);
            paper.GetComponent<Image>().raycastTarget = false;
            float room = PanelWidth - 72f;
            if (room < ReceiptPaperUI.Width) paper.localScale = Vector3.one * (room / ReceiptPaperUI.Width);
            FinishExpansionsScreen();
        }
    }
}
