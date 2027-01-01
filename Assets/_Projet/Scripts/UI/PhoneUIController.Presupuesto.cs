using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Save;

namespace VillaDelChef.UI
{
    /// <summary>Bloque informativo "LO QUE VIENE" en la app del Banco Patito.</summary>
    public sealed partial class PhoneUIController
    {
        private static readonly Color PresupuestoFreeGreen = new Color(0.50f, 0.92f, 0.56f, 1f);

        private void BuildPresupuestoBlock(SaveData save)
        {
            if (save == null || !save.tutorialCompleted) return;

            int estimado = Presupuesto.EstimadoProximaBoleta;
            int dias = CuentasDelMes.DiasParaProximaBoleta;
            int boleta = CuentasDelMes.Total;
            int cuotas = Presupuesto.CuotasProximos7Dias;
            int libre = Presupuesto.LibreParaGastar;
            ExpansionSO meta = Presupuesto.MetaActual;
            bool masDeUnaMeta = Presupuesto.TieneMasDeUnaMeta;
            string consejo = Presupuesto.Consejo();

            float contentHeight = 24f; // título
            int children = 1;

            contentHeight += 24f; // luz, agua y gas estimado
            children++;

            if (boleta > 0)
            {
                contentHeight += 22f;
                children++;
            }

            if (cuotas > 0)
            {
                contentHeight += 22f;
                children++;
            }

            contentHeight += 2f; // línea fina
            children++;

            contentHeight += 28f; // te queda libre
            children++;

            if (meta != null)
            {
                contentHeight += 24f + 18f + 22f; // meta + barra (16 + margen) + te faltan
                children += 3;
            }

            if (!string.IsNullOrEmpty(consejo))
            {
                contentHeight += 40f;
                children++;
            }

            const float paddingVertical = 24f;
            const float spacing = 6f;
            float blockHeight = paddingVertical + contentHeight + Mathf.Max(0, children - 1) * spacing;

            RectTransform block = AddCard("BankPresupuesto", blockHeight, new Color(0.11f, 0.21f, 0.33f, 1f));
            VerticalLayoutGroup vlg = block.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.UpperLeft;
            vlg.childControlWidth = vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = spacing;
            vlg.padding = new RectOffset(24, 24, 12, 12);
            AjustarTarjetaAlContenido(block, blockHeight);

            AddLabel(block, "LO QUE VIENE", 16, TextAnchor.MiddleLeft, BankTitle, true, 24f);

            string diasTxt = dias == 1 ? "en 1 día" : $"en {dias} días";
            string estimadoTxt = estimado <= 0 ? "recién empieza" : $"{ChileanCurrency.Format(estimado)} aprox.";
            AddPresupuestoRow(block, $"Luz, agua y gas ({diasTxt})", estimadoTxt, BankText, 15, false, 24f);

            if (boleta > 0)
                AddPresupuestoRow(block, "Boleta por pagar", ChileanCurrency.Format(boleta), CardSoftRedText, 15, false, 22f);

            if (cuotas > 0)
            {
                string etiquetaCuotas = PrestamoSucursal.Cantidad > 0
                    ? "Cuotas préstamos, próximos 7 días"
                    : "Cuotas CTM, próximos 7 días";
                AddPresupuestoRow(block, etiquetaCuotas, ChileanCurrency.Format(cuotas), CardSoftRedText, 15, false, 22f);
            }

            AddPresupuestoDivider(block);

            Color libreColor = libre > 0 ? PresupuestoFreeGreen : CardSoftRedText;
            AddPresupuestoRow(block, "Te queda libre", ChileanCurrency.Format(libre), libreColor, 18, true, 28f);

            if (meta != null)
            {
                string nombreMeta = string.IsNullOrEmpty(meta.displayName) ? meta.expansionID : meta.displayName;
                AddPresupuestoRow(block, $"Tu meta: {nombreMeta}", ChileanCurrency.Format(meta.costGold), BankTitle, 15, true, 24f);
                AddPresupuestoProgressBar(block, Presupuesto.ProgresoMeta);

                int falta = Presupuesto.FaltaParaMeta;
                int ahorro = BancoAhorro.Saldo;
                string faltaTxt;
                if (falta == 0)
                    faltaTxt = ahorro > 0 && libre < meta.costGold ? "Ya te alcanza (con tu ahorro)" : "Ya te alcanza";
                else
                    faltaTxt = ahorro > 0
                        ? $"Te faltan {ChileanCurrency.Format(falta)} (contando tu ahorro)"
                        : $"Te faltan {ChileanCurrency.Format(falta)}";
                Text faltaLabel = AddLabel(block, faltaTxt, 15, TextAnchor.MiddleLeft, falta == 0 ? PresupuestoFreeGreen : BankText, true, 22f);
                faltaLabel.verticalOverflow = VerticalWrapMode.Overflow;
                LayoutElement faltaLe = faltaLabel.GetComponent<LayoutElement>();
                if (faltaLe != null) faltaLe.preferredHeight = -1f;

                if (masDeUnaMeta)
                {
                    RectTransform btnRow = SavingsRow("PresupuestoMetaBtnRow", 48f);
                    CreateSmallPillButton(btnRow, "CAMBIAR META", () =>
                    {
                        Presupuesto.MetaSiguiente();
                        ShowBank();
                    }, WarmAmber, 44f, true, true);
                }
            }

            if (!string.IsNullOrEmpty(consejo))
            {
                Text consejoTxt = AddLabel(block, consejo, 15, TextAnchor.MiddleLeft, BankText, false, 40f);
                consejoTxt.horizontalOverflow = HorizontalWrapMode.Wrap;
                consejoTxt.resizeTextForBestFit = true;
                consejoTxt.resizeTextMinSize = 14;
                consejoTxt.resizeTextMaxSize = 15;
            }
        }

        private void AddPresupuestoRow(RectTransform parent, string leftText, string rightText, Color rightColor, int fontSize, bool bold, float height)
        {
            RectTransform row = NewUIObject("PresupuestoRow", parent).GetComponent<RectTransform>();
            LayoutElement le = row.gameObject.AddComponent<LayoutElement>();
            le.minHeight = height;
            le.preferredHeight = -1f;

            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = hlg.childControlHeight = true;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = true;
            hlg.spacing = 8;

            Text left = AddLabel(row, leftText, fontSize, TextAnchor.MiddleLeft, BankText, bold, height);
            LayoutElement leftLe = left.GetComponent<LayoutElement>();
            if (leftLe == null) leftLe = left.gameObject.AddComponent<LayoutElement>();
            leftLe.flexibleWidth = 1f;
            leftLe.minWidth = 0f;
            leftLe.preferredHeight = -1f;
            left.verticalOverflow = VerticalWrapMode.Overflow;
            left.resizeTextForBestFit = true;
            left.resizeTextMinSize = 14;
            left.resizeTextMaxSize = left.fontSize;

            Text right = AddLabel(row, rightText, fontSize, TextAnchor.MiddleRight, rightColor, bold, height);
            LayoutElement rightLe = right.GetComponent<LayoutElement>();
            if (rightLe == null) rightLe = right.gameObject.AddComponent<LayoutElement>();
            rightLe.flexibleWidth = 0f;
            rightLe.minWidth = 72f;
            rightLe.preferredHeight = -1f;
            right.horizontalOverflow = HorizontalWrapMode.Overflow;
            right.verticalOverflow = VerticalWrapMode.Overflow;
            right.resizeTextForBestFit = true;
            right.resizeTextMinSize = 14;
            right.resizeTextMaxSize = right.fontSize;
        }

        private static void AddPresupuestoDivider(RectTransform parent)
        {
            RectTransform div = NewUIObject("PresupuestoDivider", parent).GetComponent<RectTransform>();
            LayoutElement le = div.gameObject.AddComponent<LayoutElement>();
            le.minHeight = 2f;
            le.preferredHeight = 2f;
            Image img = div.gameObject.AddComponent<Image>();
            img.color = new Color(1f, 1f, 1f, 0.24f);
            img.raycastTarget = false;
        }

        private void AddPresupuestoProgressBar(RectTransform parent, float progress)
        {
            float clamped = Mathf.Clamp01(progress);
            int pct = Mathf.RoundToInt(clamped * 100f);

            RectTransform row = NewUIObject("PresupuestoProgressBar", parent).GetComponent<RectTransform>();
            LayoutElement rowLe = row.gameObject.AddComponent<LayoutElement>();
            rowLe.minHeight = 18f;
            rowLe.preferredHeight = 18f;

            HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.childAlignment = TextAnchor.MiddleLeft;
            hlg.childControlWidth = true;
            hlg.childControlHeight = false;
            hlg.childForceExpandWidth = false;
            hlg.childForceExpandHeight = false;
            hlg.spacing = 8f;

            RectTransform track = NewUIObject("PresupuestoBarTrack", row).GetComponent<RectTransform>();
            LayoutElement trackLe = track.gameObject.AddComponent<LayoutElement>();
            trackLe.flexibleWidth = 1f;
            trackLe.minHeight = 16f;
            trackLe.preferredHeight = 16f;
            track.sizeDelta = new Vector2(0f, 16f);
            Image trackImg = track.gameObject.AddComponent<Image>();
            trackImg.color = new Color(1f, 1f, 1f, 0.18f);
            trackImg.raycastTarget = false;

            RectTransform fill = NewUIObject("PresupuestoBarFill", track).GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = new Vector2(clamped, 1f);
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            Image fillImg = fill.gameObject.AddComponent<Image>();
            fillImg.color = PresupuestoFreeGreen;
            fillImg.raycastTarget = false;

            RectTransform pctRt = NewUIObject("PresupuestoBarPct", row).GetComponent<RectTransform>();
            LayoutElement pctLe = pctRt.gameObject.AddComponent<LayoutElement>();
            pctLe.minWidth = 44f;
            pctLe.preferredWidth = 44f;
            pctLe.minHeight = 18f;
            pctLe.preferredHeight = 18f;
            pctRt.sizeDelta = new Vector2(44f, 18f);
            Text pctTxt = pctRt.gameObject.AddComponent<Text>();
            pctTxt.font = uiFont;
            pctTxt.text = $"{pct}%";
            pctTxt.fontSize = UIFontHelper.ScaleFontSize(14, 14);
            pctTxt.alignment = TextAnchor.MiddleRight;
            pctTxt.color = clamped >= 1f ? PresupuestoFreeGreen : BankText;
            pctTxt.horizontalOverflow = HorizontalWrapMode.Overflow;
            pctTxt.verticalOverflow = VerticalWrapMode.Truncate;
            pctTxt.raycastTarget = false;
        }
    }
}
