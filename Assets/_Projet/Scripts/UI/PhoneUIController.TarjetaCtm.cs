using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.UI
{
    /// <summary>Bloque y pantallas de la Tarjeta de Crédito CTM dentro de la app del Banco Patito.</summary>
    public sealed partial class PhoneUIController
    {
        private static readonly Color CardMidnightBlue = new Color(0.08f, 0.14f, 0.28f, 1f);
        private static readonly Color CardDarkGreen = new Color(0.08f, 0.27f, 0.16f, 1f);
        private static readonly Color CardSoftRed = new Color(0.80f, 0.22f, 0.20f, 1f);
        private static readonly Color CardSoftRedText = new Color(1f, 0.72f, 0.65f, 1f);

        private static readonly string[] DuckQuotes =
        {
            "Pedir es fácil, devolver es de patitos responsables.",
            "Cuac. Eso significa que leas la comisión.",
            "El patito no duerme, pero tampoco cobra de más."
        };

        private int tarjetaAmount = TarjetaCtm.PrestamoMinimo;
        private int tarjetaCuotas = 6;
        private bool tarjetaConfirmando;
        private int cuotasConfirmandoIndice = -1;
        private bool cuotasConfirmandoDebito;
        private string frasePatitoPedir;
        private string frasePatitoCuotas;

        private Text tarjetaPreviewText;
        private Button tarjetaPedirBtn;
        private Text tarjetaPedirBtnText;

        private static string PickDuckQuote() => DuckQuotes[Random.Range(0, DuckQuotes.Length)];

        private static string ResolveCardHolderName(SaveData save)
        {
            string charId = save != null ? save.selectedPlayerCharacterID : null;
            if (string.IsNullOrEmpty(charId)) charId = "alex";
            CharacterSO playerSO = Resources.Load<CharacterSO>("Characters/" + charId);
            string name = playerSO != null && !string.IsNullOrWhiteSpace(playerSO.displayName)
                ? playerSO.displayName
                : (save != null && !string.IsNullOrWhiteSpace(save.playerName) ? save.playerName : "CHEF");
            return name.Trim().ToUpperInvariant();
        }

        private void BuildTarjetaCtmBlock(SaveData save)
        {
            bool activa = TarjetaCtm.Activa;
            bool tutorialListo = save != null && save.tutorialCompleted;
            int prestamosCount = TarjetaCtm.CantidadPrestamos;
            int deuda = TarjetaCtm.Deuda;

            const float spacing = 6f;
            const float verticalPadding = 24f;
            float contentHeight = 24f + 188f + 22f; // título + visual + subtítulo
            int children = 3;

            if (activa)
            {
                contentHeight += 26f; // Disponible
                children++;
                if (save != null && save.creditPenaltyDays > 0)
                {
                    contentHeight += 22f; // Cupo a la mitad
                    children++;
                }
                if (deuda > 0)
                {
                    contentHeight += 24f; // Debes
                    children++;
                }
            }
            else
            {
                contentHeight += 40f; // Aviso nivel 3 / tutorial
                children++;
            }

            float blockHeight = verticalPadding + contentHeight + (children - 1) * spacing;

            RectTransform block = AddCard("BankTarjetaCtm", blockHeight, new Color(0.11f, 0.19f, 0.31f, 1f));
            VerticalLayoutGroup vlg = block.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(24, 24, 12, 12);

            AddLabel(block, "Tarjeta CTM", 16, TextAnchor.MiddleLeft, BankTitle, true, 24);
            BuildBankCardVisual(block, save, "UI/Phone/tarjeta_ctm", CardMidnightBlue, "CTM", !activa, "TarjetaCtmVisual");
            AddLabel(block, "CTM: Crédito Tranquilo Mensual.", 15, TextAnchor.MiddleCenter, BankText, false, 22);

            if (!activa)
            {
                string msg = !tutorialListo && TarjetaCtm.NivelActual >= RestaurantPayments.CardUnlockLevel
                    ? "Tu tarjeta CTM se activa al terminar el tutorial."
                    : $"Tu tarjeta CTM llega en el nivel {RestaurantPayments.CardUnlockLevel}.";
                AddLabel(block, msg, 15, TextAnchor.MiddleCenter, BankTitle, true, 40);
                return;
            }

            AddLabel(block,
                $"Disponible {ChileanCurrency.Format(TarjetaCtm.CupoDisponible)} de {ChileanCurrency.Format(TarjetaCtm.CupoActual)}",
                16, TextAnchor.MiddleCenter, BankText, true, 26);

            if (save != null && save.creditPenaltyDays > 0)
            {
                int diasCastigo = save.creditPenaltyDays;
                string sufijo = diasCastigo == 1 ? "1 día más" : $"{diasCastigo} días más";
                AddLabel(block, $"Cupo a la mitad por {sufijo}.", 15, TextAnchor.MiddleCenter, CardSoftRedText, true, 22);
            }

            if (deuda > 0)
            {
                AddLabel(block, $"Debes {ChileanCurrency.Format(deuda)}", 16, TextAnchor.MiddleCenter, CardSoftRedText, true, 24);
            }

            RectTransform pedirRow = SavingsRow("TarjetaPedirRow", 50f);
            CreateSmallPillButton(pedirRow, "PEDIR PLATA", () =>
            {
                frasePatitoPedir = PickDuckQuote();
                tarjetaConfirmando = false;
                if (tarjetaAmount < TarjetaCtm.PrestamoMinimo) tarjetaAmount = TarjetaCtm.PrestamoMinimo;
                ShowTarjetaPedir();
            }, EmeraldGreen, 46f, true, true);

            if (prestamosCount > 0)
            {
                RectTransform cuotasRow = SavingsRow("TarjetaCuotasRow", 50f);
                CreateSmallPillButton(cuotasRow, "MIS CUOTAS", () =>
                {
                    frasePatitoCuotas = PickDuckQuote();
                    cuotasConfirmandoIndice = -1;
                    cuotasConfirmandoDebito = false;
                    ShowTarjetaCuotas();
                }, WarmAmber, 46f, true, true);
            }
        }

        private void BuildBankCardVisual(RectTransform parent, SaveData save, string resourcePath,
            Color fallbackBg, string fallbackCode, bool dimmed, string boxName, Color? spriteHolderColor = null)
        {
            // Contenedor centrado de la tarjeta (proporción 640x400 -> 300x188)
            RectTransform cardRow = NewUIObject("TarjetaVisualRow", parent).GetComponent<RectTransform>();
            LayoutElement rowLe = cardRow.gameObject.AddComponent<LayoutElement>();
            rowLe.minHeight = 188f;
            rowLe.preferredHeight = 188f;

            RectTransform cardBox = NewUIObject(boxName, cardRow).GetComponent<RectTransform>();
            cardBox.anchorMin = cardBox.anchorMax = new Vector2(0.5f, 0.5f);
            cardBox.pivot = new Vector2(0.5f, 0.5f);
            cardBox.sizeDelta = new Vector2(300f, 188f);

            Sprite cardSpriteRes = Resources.Load<Sprite>(resourcePath);

            Image boxBg = cardBox.gameObject.AddComponent<Image>();
            boxBg.color = cardSpriteRes != null ? Color.clear : fallbackBg;
            boxBg.raycastTarget = false;

            if (dimmed)
            {
                CanvasGroup dim = cardBox.gameObject.AddComponent<CanvasGroup>();
                dim.alpha = 0.55f;
            }

            RectTransform artRt = NewUIObject("TarjetaSprite", cardBox).GetComponent<RectTransform>();
            artRt.anchorMin = Vector2.zero;
            artRt.anchorMax = Vector2.one;
            artRt.offsetMin = artRt.offsetMax = Vector2.zero;
            Image artImg = artRt.gameObject.AddComponent<Image>();
            artImg.raycastTarget = false;
            if (cardSpriteRes != null)
            {
                artImg.sprite = cardSpriteRes;
                artImg.preserveAspect = true;
            }
            else
            {
                artImg.enabled = false;
                Text logoTxt = AddFullText(cardBox, fallbackCode, 34, TextAnchor.MiddleCenter, BankTitle, true);
                logoTxt.raycastTarget = false;
            }

            // Nombre del jugador en mayúsculas en el espacio liso de la tarjeta (300x188: x=19, y=13, w=155, h=18)
            RectTransform holderRt = NewUIObject("TarjetaHolder", cardBox).GetComponent<RectTransform>();
            holderRt.anchorMin = Vector2.zero;
            holderRt.anchorMax = Vector2.zero;
            holderRt.pivot = Vector2.zero;
            holderRt.anchoredPosition = new Vector2(19f, 13f);
            holderRt.sizeDelta = new Vector2(155f, 18f);
            Text holderTxt = holderRt.gameObject.AddComponent<Text>();
            holderTxt.font = uiFont;
            holderTxt.text = ResolveCardHolderName(save);
            holderTxt.fontSize = 15;
            holderTxt.alignment = TextAnchor.MiddleLeft;
            holderTxt.color = cardSpriteRes != null && spriteHolderColor.HasValue ? spriteHolderColor.Value : BankText;
            holderTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
            holderTxt.verticalOverflow = VerticalWrapMode.Truncate;
            holderTxt.resizeTextForBestFit = true;
            holderTxt.resizeTextMinSize = 11;
            holderTxt.resizeTextMaxSize = 15;
            holderTxt.raycastTarget = false;
            AddTextShadow(holderTxt, new Color(0f, 0f, 0f, 0.65f), new Vector2(1f, -1f));

            // Número de tarjeta sobre la imagen, escalado según el rectángulo real de preserveAspect
            Vector2 boxSize = artRt.rect.width > 0f && artRt.rect.height > 0f ? artRt.rect.size : cardBox.sizeDelta;
            float srcW = cardSpriteRes != null && cardSpriteRes.rect.width > 0f ? cardSpriteRes.rect.width : 640f;
            float srcH = cardSpriteRes != null && cardSpriteRes.rect.height > 0f ? cardSpriteRes.rect.height : 400f;
            float scale = Mathf.Min(boxSize.x / srcW, boxSize.y / srcH);
            float offsetX = (boxSize.x - srcW * scale) * 0.5f;
            float offsetY = (boxSize.y - srcH * scale) * 0.5f;

            RectTransform numberRt = NewUIObject("TarjetaNumero", cardBox).GetComponent<RectTransform>();
            numberRt.anchorMin = Vector2.zero;
            numberRt.anchorMax = Vector2.one;
            numberRt.offsetMin = Vector2.zero;
            numberRt.offsetMax = Vector2.zero;

            bool isDebit = !string.IsNullOrEmpty(resourcePath) &&
                resourcePath.IndexOf("debito", System.StringComparison.OrdinalIgnoreCase) >= 0;
            string cardNumber = isDebit ? NumeroTarjeta.Debito(save) : NumeroTarjeta.Ctm(save);
            string digitsPath = isDebit ? "UI/Phone/numeros_debito" : "UI/Phone/numeros_ctm";
            Texture2D digitsTex = Resources.Load<Texture2D>(digitsPath);

            if (digitsTex != null && !string.IsNullOrEmpty(cardNumber) && cardNumber.Length == NumeroTarjeta.Largo)
            {
                for (int i = 0; i < NumeroTarjeta.Largo; i++)
                {
                    int digit = cardNumber[i] - '0';
                    if (digit < 0 || digit > 9) digit = 0;
                    float px = 42f + i * 24f + (i / 4) * 16f;
                    const float py = 294f;
                    const float pw = 24f;
                    const float ph = 32f;

                    RectTransform digitRt = NewUIObject("Digito_" + i, numberRt).GetComponent<RectTransform>();
                    digitRt.anchorMin = new Vector2(0f, 1f);
                    digitRt.anchorMax = new Vector2(0f, 1f);
                    digitRt.pivot = new Vector2(0f, 1f);
                    digitRt.anchoredPosition = new Vector2(offsetX + px * scale, -(offsetY + py * scale));
                    digitRt.sizeDelta = new Vector2(pw * scale, ph * scale);

                    RawImage raw = digitRt.gameObject.AddComponent<RawImage>();
                    raw.texture = digitsTex;
                    raw.uvRect = new Rect(digit * 0.1f, 0f, 0.1f, 1f);
                    raw.raycastTarget = false;
                }
            }
            else
            {
                RectTransform fallbackRt = NewUIObject("TarjetaNumeroTexto", numberRt).GetComponent<RectTransform>();
                fallbackRt.anchorMin = new Vector2(0f, 1f);
                fallbackRt.anchorMax = new Vector2(0f, 1f);
                fallbackRt.pivot = new Vector2(0f, 1f);
                fallbackRt.anchoredPosition = new Vector2(offsetX + 42f * scale, -(offsetY + 294f * scale));
                fallbackRt.sizeDelta = new Vector2((16f * 24f + 3f * 16f) * scale, 32f * scale);
                Text fallbackTxt = fallbackRt.gameObject.AddComponent<Text>();
                fallbackTxt.font = uiFont;
                fallbackTxt.text = NumeroTarjeta.EnGrupos(cardNumber);
                fallbackTxt.fontSize = 15;
                fallbackTxt.alignment = TextAnchor.MiddleLeft;
                fallbackTxt.color = cardSpriteRes != null && spriteHolderColor.HasValue ? spriteHolderColor.Value : BankText;
                fallbackTxt.resizeTextForBestFit = true;
                fallbackTxt.resizeTextMinSize = 11;
                fallbackTxt.resizeTextMaxSize = 15;
                fallbackTxt.raycastTarget = false;
            }
        }

        public void ShowTarjetaPedir()
        {
            if (screenContent == null) EnsureUIBuilt();
            if (string.IsNullOrEmpty(frasePatitoPedir)) frasePatitoPedir = PickDuckQuote();
            BeginScreen(View.TarjetaPedir, "PEDIR PLATA");

            AddInfoText($"Cupo disponible: {ChileanCurrency.Format(TarjetaCtm.CupoDisponible)} de {ChileanCurrency.Format(TarjetaCtm.CupoActual)}", 48);

            // Monto (igual al del ahorro)
            RectTransform row = AddCard("TarjetaAmount", 56, Color.clear);
            InputField input = AddInputField(row, "¿Cuánto quieres pedir?");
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
            if (tarjetaAmount > 0) input.text = tarjetaAmount.ToString();
            input.onValueChanged.AddListener(t =>
            {
                tarjetaAmount = int.TryParse(t, out int n) && n > 0 ? n : 0;
                tarjetaConfirmando = false;
                RefreshTarjetaPedirPreview();
            });

            RectTransform quick1 = SavingsRow("TarjetaQuick1", 46f);
            CreateSmallPillButton(quick1, "+10.000", () =>
            {
                tarjetaAmount += 10000;
                input.text = tarjetaAmount.ToString();
            }, WarmAmber, 42f, true, true);
            CreateSmallPillButton(quick1, "+50.000", () =>
            {
                tarjetaAmount += 50000;
                input.text = tarjetaAmount.ToString();
            }, WarmAmber, 42f, true, true);

            RectTransform quick2 = SavingsRow("TarjetaQuick2", 46f);
            CreateSmallPillButton(quick2, "Todo el cupo", () =>
            {
                tarjetaAmount = TarjetaCtm.CupoDisponible;
                input.text = tarjetaAmount > 0 ? tarjetaAmount.ToString() : "";
            }, EmeraldGreen, 42f, true, true);
            CreateSmallPillButton(quick2, "Borrar", () =>
            {
                tarjetaAmount = 0;
                input.text = "";
            }, WarmAmber, 42f, true, true);

            // Plazos: 3, 6 o 12 cuotas
            AddLabel(screenContent, "Elige en cuántas cuotas devolver:", 16, TextAnchor.MiddleLeft, DarkText, true, 26);
            RectTransform termRow = SavingsRow("TarjetaPlazos", 56f);
            foreach (int plazo in TarjetaCtm.PlazosValidos)
            {
                int captured = plazo;
                bool selected = tarjetaCuotas == captured;
                CreateSmallPillButton(termRow, $"{captured} cuotas", () =>
                {
                    if (tarjetaCuotas != captured)
                    {
                        tarjetaCuotas = captured;
                        tarjetaConfirmando = false;
                        ShowTarjetaPedir();
                    }
                }, selected ? EmeraldGreen : SageLight, 50f, selected, true);
            }

            // Recuadro de vista previa
            RectTransform previewCard = AddCard("TarjetaPreview", 164f, BankBg);
            VerticalLayoutGroup pvlg = previewCard.gameObject.AddComponent<VerticalLayoutGroup>();
            pvlg.childAlignment = TextAnchor.MiddleLeft;
            pvlg.childControlWidth = pvlg.childControlHeight = true;
            pvlg.childForceExpandWidth = true;
            pvlg.childForceExpandHeight = false;
            pvlg.padding = new RectOffset(24, 24, 12, 12);
            tarjetaPreviewText = AddLabel(previewCard, "", 16, TextAnchor.MiddleLeft, BankText, false, 140f);
            tarjetaPreviewText.horizontalOverflow = HorizontalWrapMode.Wrap;
            tarjetaPreviewText.verticalOverflow = VerticalWrapMode.Truncate;
            tarjetaPreviewText.resizeTextForBestFit = true;
            tarjetaPreviewText.resizeTextMinSize = 14;
            tarjetaPreviewText.resizeTextMaxSize = 16;

            // Tarjeta informativa de atrasos antes de firmar
            RectTransform rulesCard = AddCard("TarjetaReglasMora", 162f, new Color(0.97f, 0.94f, 0.87f, 1f));
            VerticalLayoutGroup rvlg = rulesCard.gameObject.AddComponent<VerticalLayoutGroup>();
            rvlg.childAlignment = TextAnchor.UpperLeft;
            rvlg.childControlWidth = rvlg.childControlHeight = true;
            rvlg.childForceExpandWidth = true;
            rvlg.childForceExpandHeight = false;
            rvlg.spacing = 2;
            rvlg.padding = new RectOffset(24, 24, 10, 10);
            AddLabel(rulesCard, "Si no pagas a tiempo", 15, TextAnchor.MiddleLeft, DarkText, true, 22);
            AddLabel(rulesCard, "Día 1: recargo de 5 %.", 15, TextAnchor.MiddleLeft, MutedText, false, 20);
            AddLabel(rulesCard, "Día 2: sube 2 % por día.", 15, TextAnchor.MiddleLeft, MutedText, false, 20);
            AddLabel(rulesCard, "Día 3: los clientes solo pagan en efectivo.", 15, TextAnchor.MiddleLeft, MutedText, false, 20);
            AddLabel(rulesCard, "Día 5: baja tu reputación y tu cupo.", 15, TextAnchor.MiddleLeft, MutedText, false, 20);
            AddLabel(rulesCard, "Nunca pierdes tu cocina.", 15, TextAnchor.MiddleLeft, EmeraldGreen, true, 22);

            // Botón PEDIR con doble toque
            RectTransform actionCard = AddCard("ActionBtn_PEDIR", 56f);
            Image actionImg = actionCard.GetComponent<Image>();
            Color actionBg = EmeraldGreen;
            actionImg.color = actionBg;
            ApplyButtonFrame(actionCard.gameObject, true);
            tarjetaPedirBtn = actionCard.gameObject.AddComponent<Button>();
            tarjetaPedirBtn.targetGraphic = actionImg;
            ApplyButtonColors(tarjetaPedirBtn);
            tarjetaPedirBtn.onClick.AddListener(OnPedirPlataClicked);
            actionCard.gameObject.AddComponent<JuicyButton>().Configure(1.04f, 0.96f, true);
            tarjetaPedirBtnText = AddFullText(actionCard, "PEDIR", 18, TextAnchor.MiddleCenter, Color.white, true);
            tarjetaPedirBtnText.raycastTarget = false;

            RefreshTarjetaPedirPreview();
            AddDuckQuoteFooter(frasePatitoPedir);
            FinishExpansionsScreen();
        }

        private void RefreshTarjetaPedirPreview()
        {
            if (tarjetaPreviewText == null) return;
            bool puede = TarjetaCtm.PuedePedir(tarjetaAmount, tarjetaCuotas, out string motivo);
            if (!puede)
            {
                tarjetaPreviewText.text = motivo;
                tarjetaPreviewText.color = CardSoftRedText;
                if (tarjetaPedirBtn != null) tarjetaPedirBtn.interactable = false;
                if (tarjetaPedirBtnText != null) tarjetaPedirBtnText.text = "PEDIR";
                return;
            }

            SimulacionPrestamo sim = TarjetaCtm.Simular(tarjetaAmount, tarjetaCuotas);
            string cuotaTexto = sim.cuota == sim.ultimaCuota
                ? ChileanCurrency.Format((int)sim.cuota)
                : $"{ChileanCurrency.Format((int)sim.cuota)} (última {ChileanCurrency.Format((int)sim.ultimaCuota)})";

            tarjetaPreviewText.text =
                $"Recibes: {ChileanCurrency.Format(tarjetaAmount)}\n" +
                $"Comisión: {ChileanCurrency.Format((int)sim.comision)}\n" +
                $"Cuota por día trabajado: {cuotaTexto}\n" +
                $"Total a pagar: {ChileanCurrency.Format((int)sim.total)}\n" +
                "Se cobra sola al cerrar cada día que trabajes.";
            tarjetaPreviewText.color = BankText;
            if (tarjetaPedirBtn != null) tarjetaPedirBtn.interactable = true;
            if (tarjetaPedirBtnText != null)
                tarjetaPedirBtnText.text = tarjetaConfirmando ? "SÍ, QUIERO LA PLATA" : "PEDIR";
        }

        private void OnPedirPlataClicked()
        {
            if (!TarjetaCtm.PuedePedir(tarjetaAmount, tarjetaCuotas, out string motivo))
            {
                SetStatus(motivo);
                RefreshTarjetaPedirPreview();
                return;
            }

            if (!tarjetaConfirmando)
            {
                tarjetaConfirmando = true;
                RefreshTarjetaPedirPreview();
                return;
            }

            if (TarjetaCtm.Pedir(tarjetaAmount, tarjetaCuotas, out string mensaje))
            {
                tarjetaConfirmando = false;
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
                ShowBank();
                SetStatus(mensaje);
            }
            else
            {
                tarjetaConfirmando = false;
                RefreshTarjetaPedirPreview();
                SetStatus(mensaje);
            }
        }

        public void ShowTarjetaCuotas()
        {
            if (screenContent == null) EnsureUIBuilt();
            if (string.IsNullOrEmpty(frasePatitoCuotas)) frasePatitoCuotas = PickDuckQuote();
            BeginScreen(View.TarjetaCuotas, "MIS CUOTAS");

            var prestamos = TarjetaCtm.Prestamos;
            if (prestamos.Count == 0)
            {
                AddInfoText("No tienes préstamos activos. Tu cupo está libre.", 80);
                AddDuckQuoteFooter(frasePatitoCuotas);
                FinishExpansionsScreen();
                return;
            }

            if (TarjetaCtm.TieneAtraso || TarjetaCtm.NivelMora > 0)
            {
                AddMoraBanner();
            }

            for (int i = 0; i < prestamos.Count; i++)
            {
                int idx = i;
                CreditLoanSaveEntry p = prestamos[idx];
                bool hayAtraso = p.vencidas > 0 || p.recargo > 0;
                const float spacing = 6f;
                const float verticalPadding = 28f; // 14 arriba + 14 abajo
                float contentHeight = 24f + 22f + 14f + 22f; // pediste + pagadas + barra + próxima
                int children = 4;
                if (hayAtraso)
                {
                    contentHeight += 24f; // atraso
                    children++;
                }
                float alto = verticalPadding + contentHeight + (children - 1) * spacing;

                RectTransform card = AddCard("PrestamoCard_" + idx, alto, new Color(0.99f, 0.97f, 0.92f, 1f));
                VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.childAlignment = TextAnchor.UpperLeft;
                vlg.childControlWidth = vlg.childControlHeight = true;
                vlg.childForceExpandWidth = true;
                vlg.childForceExpandHeight = false;
                vlg.spacing = spacing;
                vlg.padding = new RectOffset(24, 24, 14, 14);

                AddLabel(card, $"Pediste {ChileanCurrency.Format(p.capital)} el día {p.diaPedido}", 16, TextAnchor.MiddleLeft, DarkText, true, 24);
                AddLabel(card, $"Pagadas {p.pagadas} de {p.cuotas} cuotas", 15, TextAnchor.MiddleLeft, MutedText, false, 22);
                float progreso = p.cuotas > 0 ? (float)p.pagadas / p.cuotas : 0f;
                AddProgressBar(card, progreso, EmeraldGreen, 14f, new Color(0.85f, 0.80f, 0.70f, 1f));

                int proxima = (int)Mathf.Min(int.MaxValue, TarjetaCtm.CuotaNumero(p, p.pagadas + 1));
                AddLabel(card, $"Próxima cuota: {ChileanCurrency.Format(proxima)}", 15, TextAnchor.MiddleLeft, DarkText, true, 22);

                if (hayAtraso)
                {
                    string cuotasTxt = p.vencidas == 1 ? "1 cuota" : $"{p.vencidas} cuotas";
                    AddLabel(card,
                        $"Atraso: {cuotasTxt} · Recargo: {ChileanCurrency.Format(p.recargo)}",
                        15, TextAnchor.MiddleLeft, CardSoftRed, true, 24);

                    if (p.vencidas > 0)
                    {
                        int montoAtraso = TarjetaCtm.MontoAtraso(idx);
                        AddCuotasActionTitle($"Ponte al día: {ChileanCurrency.Format(montoAtraso)}", CardSoftRed);
                        RectTransform atrasoRow = SavingsRow("AtrasoRow_" + idx, 48f);
                        CreateSmallPillButton(atrasoRow, "PAGAR CON CAJA", () => PagarAtrasoClick(idx, montoAtraso, false), CardSoftRed, 44f, true, true);
                        CreateSmallPillButton(atrasoRow, "CON DÉBITO", () => PagarAtrasoClick(idx, montoAtraso, true), CardDarkGreen, 44f, true, true);
                    }
                }

                int montoTodo = TarjetaCtm.MontoPagarTodo(idx);
                AddCuotasActionTitle($"Pagar todo y cerrar el préstamo: {ChileanCurrency.Format(montoTodo)}", DarkText);
                bool confirmandoCaja = cuotasConfirmandoIndice == idx && !cuotasConfirmandoDebito;
                bool confirmandoDebito = cuotasConfirmandoIndice == idx && cuotasConfirmandoDebito;
                RectTransform todoRow = SavingsRow("TodoRow_" + idx, 48f);
                CreateSmallPillButton(todoRow, confirmandoCaja ? "CONFIRMAR CAJA" : "PAGAR CON CAJA",
                    () => PagarTodoClick(idx, montoTodo, false),
                    confirmandoCaja ? WarmAmber : EmeraldGreen, 44f, true, true);
                CreateSmallPillButton(todoRow, confirmandoDebito ? "CONFIRMAR DÉBITO" : "CON DÉBITO",
                    () => PagarTodoClick(idx, montoTodo, true),
                    confirmandoDebito ? WarmAmber : CardDarkGreen, 44f, true, true);
            }

            AddDuckQuoteFooter(frasePatitoCuotas);
            FinishExpansionsScreen();
        }

        private void AddCuotasActionTitle(string title, Color color)
        {
            RectTransform row = AddCard("CuotasActionTitle", 24f, Color.clear);
            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = hlg.childForceExpandHeight = true;
            hlg.padding = new RectOffset(8, 8, 0, 0);
            AddLabel(row, title, 15, TextAnchor.MiddleLeft, color, true, 24f);
        }

        private void AddMoraBanner()
        {
            int dias = TarjetaCtm.MayorDiasMora;
            int nivel = TarjetaCtm.NivelMora;
            string diasAtraso = dias == 1 ? "1 día de atraso" : $"{dias} días de atraso";
            string texto;
            if (nivel >= 4)
            {
                texto = $"Llevas {diasAtraso}. Estás en la lista negra del Patito: bajó tu reputación y tus clientes solo pagan en efectivo. Al ponerte al día tu cupo queda a la mitad por 7 días, pero nunca pierdes tu cocina.";
            }
            else if (nivel == 3)
            {
                int faltan = Mathf.Max(1, 5 - dias);
                string faltanTxt = faltan == 1 ? "1 día más" : $"{faltan} días más";
                texto = $"Llevas {diasAtraso}. Tus clientes solo pueden pagarte en efectivo. Si pasan {faltanTxt}, baja tu reputación y tu cupo.";
            }
            else if (nivel == 2)
            {
                texto = $"Llevas {diasAtraso}. Tu deuda sube 2 % por cada día trabajado. Si pasa 1 día más, tus clientes solo podrán pagarte en efectivo.";
            }
            else
            {
                texto = $"Llevas {diasAtraso}. Tienes un recargo de 5 % y no puedes pedir más plata. Si pasa 1 día más, empieza el interés diario de 2 %.";
            }

            RectTransform banner = AddCard("TarjetaMoraBanner", 112f, new Color(0.35f, 0.11f, 0.11f, 1f));
            VerticalLayoutGroup vlg = banner.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(24, 24, 10, 10);
            Text msg = AddLabel(banner, texto, 15, TextAnchor.MiddleLeft, BankText, true, 92f);
            msg.resizeTextForBestFit = true;
            msg.resizeTextMinSize = 14;
            msg.resizeTextMaxSize = 15;
        }

        private void PagarAtrasoClick(int idx, int montoAtraso, bool conDebito)
        {
            if (TarjetaCtm.PagarAtraso(idx, conDebito))
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
                cuotasConfirmandoIndice = -1;
                cuotasConfirmandoDebito = false;
                ShowTarjetaCuotas();
                string origen = conDebito ? " con débito" : "";
                SetStatus($"Pagaste el atraso de {ChileanCurrency.Format(montoAtraso)}{origen}.");
            }
            else
            {
                SetStatus(conDebito
                    ? "No te alcanza la plata en tu débito para pagar el atraso."
                    : "No te alcanza la plata en la caja para pagar el atraso.");
            }
        }

        private void PagarTodoClick(int idx, int montoTodo, bool conDebito)
        {
            if (cuotasConfirmandoIndice != idx || cuotasConfirmandoDebito != conDebito)
            {
                cuotasConfirmandoIndice = idx;
                cuotasConfirmandoDebito = conDebito;
                ShowTarjetaCuotas();
                return;
            }
            if (TarjetaCtm.PagarTodo(idx, conDebito))
            {
                if (AudioManager.Instance != null) AudioManager.Instance.PlayCoin();
                cuotasConfirmandoIndice = -1;
                cuotasConfirmandoDebito = false;
                ShowTarjetaCuotas();
                string origen = conDebito ? " con débito" : "";
                SetStatus($"Pagaste el préstamo completo por {ChileanCurrency.Format(montoTodo)}{origen}.");
            }
            else
            {
                cuotasConfirmandoIndice = -1;
                cuotasConfirmandoDebito = false;
                ShowTarjetaCuotas();
                SetStatus(conDebito
                    ? "No te alcanza la plata en tu débito para pagar todo."
                    : "No te alcanza la plata en la caja para pagar todo.");
            }
        }

        private void AddDuckQuoteFooter(string quote)
        {
            if (string.IsNullOrEmpty(quote)) return;
            RectTransform card = AddCard("DuckQuoteFooter", 54f, new Color(0.95f, 0.92f, 0.85f, 1f));
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleCenter;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.padding = new RectOffset(24, 24, 6, 6);
            Text txt = AddLabel(card, quote, 15, TextAnchor.MiddleCenter, MutedText, false, 40f);
            txt.fontStyle = FontStyle.Italic;
        }
    }
}
