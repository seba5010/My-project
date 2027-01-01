using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.UI
{
    /// <summary>App del Banco Patito (ficticio): saldo por depositar, tarjeta CTM y movimientos.</summary>
    public sealed partial class PhoneUIController
    {
        private static readonly Color BankBg = new Color(0.12f, 0.24f, 0.36f, 1f);
        private static readonly Color BankTitle = new Color(1f, 0.88f, 0.52f, 1f);
        private static readonly Color BankText = new Color(0.94f, 0.96f, 0.98f, 1f);
        private static readonly Color DebitHolderNavy = new Color(0.06f, 0.12f, 0.28f, 1f);

        private static bool CardUnlocked =>
            ProgressionManager.Instance != null && ProgressionManager.Instance.CurrentLevel >= RestaurantPayments.CardUnlockLevel;

        public void ShowBank()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Banco, RestaurantPayments.BankName.ToUpperInvariant());
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

            RectTransform header = AddCard("BankHeader", 118, BankBg);
            VerticalLayoutGroup vlg = header.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 2;
            vlg.padding = new RectOffset(24, 24, 10, 10);
            AjustarTarjetaAlContenido(header, 118f);
            Text bankKicker = AddLabel(header, "Por depositar", 15, TextAnchor.MiddleLeft, BankText, false, 22);
            bankKicker.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement bankKickerLe = bankKicker.GetComponent<LayoutElement>();
            if (bankKickerLe != null) bankKickerLe.preferredHeight = -1f;
            Text bankAmount = AddLabel(header, ChileanCurrency.Format(save != null ? save.bankPending : 0), 28, TextAnchor.MiddleLeft, BankTitle, true, 38);
            bankAmount.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement bankAmountLe = bankAmount.GetComponent<LayoutElement>();
            if (bankAmountLe != null) bankAmountLe.preferredHeight = -1f;
            Text bankHint = AddLabel(header, "Llega a tu caja al cerrar el restaurante.", 15, TextAnchor.MiddleLeft, BankText, false, 22);
            bankHint.verticalOverflow = VerticalWrapMode.Overflow;
            LayoutElement bankHintLe = bankHint.GetComponent<LayoutElement>();
            if (bankHintLe != null) bankHintLe.preferredHeight = -1f;

            RectTransform logoRt = NewUIObject("BankLogo", header).GetComponent<RectTransform>();
            LayoutElement logoLe = logoRt.gameObject.AddComponent<LayoutElement>();
            logoLe.ignoreLayout = true;
            logoRt.anchorMin = new Vector2(1f, 0.5f);
            logoRt.anchorMax = new Vector2(1f, 0.5f);
            logoRt.pivot = new Vector2(1f, 0.5f);
            logoRt.anchoredPosition = new Vector2(-24f, 0f);
            logoRt.sizeDelta = new Vector2(72f, 72f);
            Image logoImg = logoRt.gameObject.AddComponent<Image>();
            Sprite logoSprite = Resources.Load<Sprite>("UI/Phone/logo_banco_patito");
            logoImg.sprite = logoSprite;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;
            logoImg.enabled = logoSprite != null;

            BuildTarjetaCtmBlock(save);
            BuildPresupuestoBlock(save);
            if (save != null) BuildSavings(save);
            BuildSucursalP2Block(save);
            BuildUtilityBills(save);
            CreateButton("TRANSFERIR PLATA A UN AMIGO", EmeraldGreen, ShowTransferencias, 48);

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
                    hlg.padding = new RectOffset(24, 24, 6, 6);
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

        /// <summary>Cuenta de ahorro y tarjeta de débito: escribir el monto y guardar o sacar.</summary>
        private void BuildSavings(SaveData save)
        {
            const float spacing = 4f;
            const float verticalPadding = 24f; // 10 arriba + 14 abajo
            float contentHeight = 24f + 188f + 22f + 38f + 24f + 22f + 22f;
            const int children = 7;
            float cardHeight = verticalPadding + contentHeight + (children - 1) * spacing;

            RectTransform card = AddCard("BankSavings", cardHeight, new Color(0.13f, 0.34f, 0.26f, 1f));
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(24, 24, 10, 14);
            AjustarTarjetaAlContenido(card, cardHeight);
            AddLabel(card, "Tu débito y ahorro", 16, TextAnchor.MiddleLeft, BankTitle, true, 24);
            BuildBankCardVisual(card, save, "UI/Phone/tarjeta_debito", CardDarkGreen, "DÉBITO", false, "TarjetaDebitoVisual", DebitHolderNavy);
            AddLabel(card, "Tienes guardado", 15, TextAnchor.MiddleLeft, BankText, false, 22);
            AddLabel(card, ChileanCurrency.Format(save.bankSavings), 28, TextAnchor.MiddleLeft, BankTitle, true, 38);
            int hoy = BancoAhorro.InteresDe(save.bankInterestBase), manana = BancoAhorro.InteresDe(save.bankSavings);
            AddLabel(card, save.bankSavings == 0 ? "Guarda plata y gana 1 % por cada día que trabajes."
                : hoy > 0 ? $"Hoy ganas {ChileanCurrency.Format(hoy)} al cerrar, si atiendes a alguien."
                : $"Desde mañana ganas {ChileanCurrency.Format(manana)} por día trabajado.", 15, TextAnchor.MiddleLeft, BankText, false, 24);
            AddLabel(card, $"Gana interés hasta {ChileanCurrency.Format(BancoAhorro.MaximoQueGana)}.", 15, TextAnchor.MiddleLeft, BankText, false, 22);
            AddLabel(card, "Débito: tu plata. CTM: plata prestada.", 15, TextAnchor.MiddleLeft, BankText, false, 22);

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
            if (input.placeholder is Text placeholderText)
            {
                placeholderText.fontSize = input.textComponent.fontSize;
                placeholderText.alignment = TextAnchor.MiddleCenter;
            }
            if (savingsAmount > 0) input.text = savingsAmount.ToString();
            input.onValueChanged.AddListener(t => savingsAmount = int.TryParse(t, out int n) && n > 0 ? n : 0);

            RectTransform quick = SavingsRow("BankQuick", 46);
            foreach (int step in new[] { 10000, 50000 })
            {
                int add = step;
                CreateSmallPillButton(quick, "+" + ChileanCurrency.Format(add), () => input.text = (savingsAmount + add).ToString(), WarmAmber, 42f, true, true);
            }
            CreateSmallPillButton(quick, "Borrar", () => input.text = "", WarmAmber, 42f, true, true);

            RectTransform actions = SavingsRow("BankActions", 54);
            CreateSmallPillButton(actions, "GUARDAR", () => MoveSavings(true), EmeraldGreen, 50f, true, true);
            CreateSmallPillButton(actions, "SACAR", () => MoveSavings(false), WarmAmber, 50f, true, true);
        }

        /// <summary>Resumen de solo lectura de ahorro a plazo y préstamo del segundo piso del banco.</summary>
        private void BuildSucursalP2Block(SaveData save)
        {
            if (save == null) return;

            // Con la ciudad cerrada no se puede ir a la sucursal: no se promete algo que no existe.
            bool tieneAlgo = DepositoPlazo.Cantidad > 0 || PrestamoSucursal.Cantidad > 0;
            if (!tieneAlgo && !VillaDelChef.Core.CityAccessConfig.IsCityAccessAllowed(out _)) return;

            int invertido = DepositoPlazo.TotalInvertido;
            int diasVence = DepositoPlazo.ProximoVencimientoDias;
            string lineaPlazo;
            if (invertido > 0)
            {
                string diasTxt = diasVence == 1 ? "1 día" : $"{diasVence} días";
                lineaPlazo = $"Ahorro a plazo: {ChileanCurrency.Format(invertido)} (vence en {diasTxt}).";
            }
            else
            {
                lineaPlazo = "Ahorro a plazo: sin depósitos activos.";
            }

            string lineaPrestamo;
            var sucursal = PrestamoSucursal.Prestamos;
            if (sucursal.Count > 0)
            {
                var p = sucursal[0];
                int idxCuota = System.Math.Min(p.cuotas, p.pagadas + 1);
                long cuota = PrestamoSucursal.CuotaNumero(p, idxCuota);
                lineaPrestamo = p.vencidas > 0
                    ? $"Préstamo local: atraso de {ChileanCurrency.Format(PrestamoSucursal.MontoAtraso(0))}."
                    : $"Préstamo local: cuota de {ChileanCurrency.Format((int)System.Math.Min(int.MaxValue, cuota))} ({p.pagadas}/{p.cuotas}).";
            }
            else
            {
                lineaPrestamo = "Préstamo local: sin préstamo activo.";
            }

            RectTransform card = AddCard("BankSucursalP2", 122f, new Color(0.11f, 0.21f, 0.34f, 1f));
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4f;
            vlg.padding = new RectOffset(24, 24, 10, 10);

            AddLabel(card, "Sucursal · Piso 2", 16, TextAnchor.MiddleLeft, BankTitle, true, 24);
            AddLabel(card, lineaPlazo, 15, TextAnchor.MiddleLeft, BankText, false, 22);
            AddLabel(card, lineaPrestamo, 15, TextAnchor.MiddleLeft, BankText, false, 22);
            AddLabel(card, "Pasa al segundo piso del Banco Patito.", 15, TextAnchor.MiddleLeft, BankTitle, true, 22);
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

        /// <summary>Cuentas de luz, agua y gas del restaurante.</summary>
        private void BuildUtilityBills(SaveData save)
        {
            bool tutorialListo = save != null && save.tutorialCompleted;
            bool hayBoleta = tutorialListo && CuentasDelMes.HayPorPagar;
            int recargo = hayBoleta ? CuentasDelMes.RecargoActual : 0;
            int cargos = hayBoleta ? CuentasDelMes.CargosPendientes : 0;
            float alto = !tutorialListo ? 90f : !hayBoleta ? 120f : 320f;
            if (hayBoleta && recargo > 0) alto += 24f;
            if (hayBoleta && cargos > 0) alto += 56f;
            if (hayBoleta && CuentasDelMes.SinLuz) alto += 120f;
            if (hayBoleta && CuentasDelMes.SinAgua) alto += 24f;

            RectTransform card = AddCard("BankBills", alto, new Color(0.16f, 0.27f, 0.37f, 1f));
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(24, 24, 10, 10);
            AjustarTarjetaAlContenido(card, alto);
            AddLabel(card, "Luz, agua y gas", 15, TextAnchor.MiddleLeft, BankText, false, 22);

            if (!tutorialListo)
            {
                AddLabel(card, "Tus cuentas empiezan cuando termines el tutorial.", 15, TextAnchor.MiddleLeft, BankText, false, 44);
                return;
            }

            if (!hayBoleta)
            {
                int faltan = CuentasDelMes.DiasParaProximaBoleta;
                string dias = faltan == 1 ? "1 día de trabajo" : $"{faltan} días de trabajo";
                AddLabel(card, $"Llevas {ChileanCurrency.Format(CuentasDelMes.LlevasGastado)} en este período.\nLa boleta llega en {dias}.", 15, TextAnchor.MiddleLeft, BankText, false, 48);
                AddLabel(card, "Luz: al día. Agua: al día.", 15, TextAnchor.MiddleLeft, BankText, false, 24);
                return;
            }

            AddLabel(card, ChileanCurrency.Format(CuentasDelMes.Total), 28, TextAnchor.MiddleLeft, BankTitle, true, 38);
            foreach (CuentaDeCasa cuenta in new[] { CuentaDeCasa.Luz, CuentaDeCasa.Agua, CuentaDeCasa.Gas })
            {
                string mayor = CuentasDelMes.NombreGasto(CuentasDelMes.MayorGasto(cuenta));
                AddLabel(card,
                    $"{CuentasDelMes.Empresa(cuenta)}: {ChileanCurrency.Format(CuentasDelMes.TotalDe(cuenta))}\nLo que más gastó: {mayor}",
                    15, TextAnchor.MiddleLeft, BankText, false, 46);
            }
            if (recargo > 0)
                AddLabel(card, $"Incluye recargo por atraso: {ChileanCurrency.Format(recargo)}", 15, TextAnchor.MiddleLeft, new Color(1f, 0.72f, 0.65f, 1f), false, 24);
            if (CuentasDelMes.CargoReposicionLuz > 0)
                AddLabel(card, $"Cargo por reponer la luz: {ChileanCurrency.Format(CuentasDelMes.CargoReposicionLuz)}", 15, TextAnchor.MiddleLeft, new Color(1f, 0.72f, 0.65f, 1f), false, 24);
            if (CuentasDelMes.CargoParcheCurita > 0)
                AddLabel(card, $"Parche curita de Don Voltio: {ChileanCurrency.Format(CuentasDelMes.CargoParcheCurita)}", 15, TextAnchor.MiddleLeft, new Color(1f, 0.72f, 0.65f, 1f), false, 24);
            if (CuentasDelMes.CargoReposicionAgua > 0)
                AddLabel(card, $"Cargo por reponer el agua: {ChileanCurrency.Format(CuentasDelMes.CargoReposicionAgua)}", 15, TextAnchor.MiddleLeft, new Color(1f, 0.72f, 0.65f, 1f), false, 24);

            if (!CuentasDelMes.SinLuz)
                AddLabel(card, $"Días para corte de luz: {CuentasDelMes.DiasParaCorteLuz}. Días para corte de agua: {CuentasDelMes.DiasParaCorteAgua}.", 15, TextAnchor.MiddleLeft, BankText, false, 24);
            string estadoLuz = CuentasDelMes.SinLuz ? "Luz: cortada." : CuentasDelMes.AvisoCorte ? "Luz: la cortan mañana si no pagas." : "Luz: con deuda, pero todavía activa.";
            string estadoAgua = CuentasDelMes.SinAgua ? "Agua: cortada. Puedes usar el bidón." : CuentasDelMes.AvisoCorteAgua ? "Agua: la cortan mañana si no pagas." : "Agua: al día por ahora.";
            AddLabel(card, estadoLuz + "\n" + estadoAgua, 15, TextAnchor.MiddleLeft, BankText, false, 46);
            if (CuentasDelMes.SinAgua)
                AddLabel(card, "Sin agua: el fregadero demora el doble y cobra $200 por lavado. Cocinar no se bloquea.", 15, TextAnchor.MiddleLeft, new Color(1f, 0.90f, 0.72f, 1f), false, 44);
            AddLabel(card, "Para salir del problema: paga la cuenta, abona la mitad, o pide ayuda si no te alcanza.", 15, TextAnchor.MiddleLeft, BankText, false, 44);

            if (CuentasDelMes.AvisoCorte)
                SetStatus("Mañana cortan la luz si no pagas la boleta.");
            if (CuentasDelMes.AvisoCorteAgua)
                SetStatus("Mañana cortan el agua si no pagas la boleta.");
            if (CuentasDelMes.SinLuz)
            {
                var aviso = SavingsRow("AvisoSinLuz", 58);
                AddLabel(aviso, $"Sin luz. Abona {ChileanCurrency.Format(CuentasDelMes.Mitad)} y el resto pasa a la próxima boleta.",
                    16, TextAnchor.MiddleLeft, BankTitle, true, 56);
                var mitad = SavingsRow("AbonoLuz", 54);
                CreateSmallPillButton(mitad, "MITAD CAJA", () => PayUtilityBills(false, true), EmeraldGreen, 50f, true, true);
                CreateSmallPillButton(mitad, "MITAD DÉBITO", () => PayUtilityBills(true, true), CardDarkGreen, 50f, true, true);
                if (BancoAhorro.Saldo < CuentasDelMes.Mitad && EconomyManager.Instance != null &&
                    EconomyManager.Instance.Coins < CuentasDelMes.Mitad)
                {
                    bool prestamo = CuentasDelMes.PuedePedirGenerador;
                    var ayuda = SavingsRow("AyudaLuz", 54);
                    CreateSmallPillButton(ayuda, prestamo ? "PEDIR GENERADOR POR UN DÍA" : "PEDIR UN DÍA DE PLAZO", () =>
                    {
                        if (!(prestamo ? CuentasDelMes.PedirGenerador() : CuentasDelMes.SolicitarProrroga())) return;
                        ShowBank();
                        SetStatus("Hay luz por un día de trabajo. La deuda sigue pendiente.");
                    }, EmeraldGreen, 50f, true, true);
                }
            }
            RectTransform actions = SavingsRow("BankBillsActions", 54);
            CreateSmallPillButton(actions, "PAGAR CON CAJA", () => PayUtilityBills(false), EmeraldGreen, 50f, true, true);
            CreateSmallPillButton(actions, "CON DÉBITO", () => PayUtilityBills(true), CardDarkGreen, 50f, true, true);
        }

        private void PayUtilityBills(bool conDebito, bool parcial = false)
        {
            int monto = parcial ? CuentasDelMes.Mitad : CuentasDelMes.Total;
            if (parcial ? CuentasDelMes.PagarMitad(conDebito) : CuentasDelMes.Pagar(conDebito))
            {
                ShowBank();
                string origen = conDebito ? " con débito" : "";
                SetStatus($"Pagaste {ChileanCurrency.Format(monto)} de luz, agua y gas{origen}.");
            }
            else
            {
                SetStatus(conDebito
                    ? "No te alcanza la plata en tu débito para pagar las cuentas."
                    : "No te alcanza la plata en la caja para pagar las cuentas.");
            }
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
            hlg.padding = new RectOffset(24, 24, 8, 8);
            Text label = AddLabel(row, $"N° {receipt.number:0000} · {receipt.customer}\nDía {receipt.day} · {(receipt.card ? RestaurantPayments.TipoDeTarjeta(receipt) : "Efectivo")}",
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
