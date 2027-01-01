using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.URBAN;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Aplicación TAXI del teléfono: llamada a la central de radiotaxi (24 horas),
    /// buscador de destinos de GuiaCiudad, confirmación de tarifa fija ($3.000) y
    /// despacho del taxi amarillo por la red vial.
    /// </summary>
    public sealed partial class PhoneUIController
    {
        private string _taxiSearchQuery = string.Empty;
        private GuiaCiudad.DestinoCiudad _taxiDestinoSeleccionado;
        private bool _taxiLlamadaContestada;
        private Coroutine _taxiCallCoroutine;
        private RectTransform _taxiDestinosListContainer;
        private Text _taxiEmptyListLabel;

        private void ResetearEstadoTaxi()
        {
            if (_taxiCallCoroutine != null)
            {
                StopCoroutine(_taxiCallCoroutine);
                _taxiCallCoroutine = null;
            }
            _taxiLlamadaContestada = false;
            _taxiDestinoSeleccionado = null;
            _taxiDestinosListContainer = null;
            _taxiEmptyListLabel = null;
        }

        public void ShowTaxi()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Taxi, "TAXI");

            string sceneName = SceneManager.GetActiveScene().name;
            if (GuiaCiudad.EsEscenaInterior(sceneName))
            {
                AddInfoText("Sal a la calle para pedir un taxi.", 76);
                CreateButton("Volver", SageLight, ShowHome, 46);
                return;
            }

            if (!FastTravelStop.IsUnlockedByTutorial())
            {
                AddInfoText(FastTravelStop.TutorialLockedMessage, 76);
                CreateButton("Volver", SageLight, ShowHome, 46);
                return;
            }

            foreach (string tipo in new[] { "bicicleta", "scooter" })
            {
                if (!BicicletaCiudad.Disponible(tipo)) continue;
                string precio = BicicletaCiudad.Comprado(tipo) ? "Elegir" : ChileanCurrency.Format(BicicletaCiudad.Precio(tipo));
                CreateButton(tipo.ToUpperInvariant() + " · " + precio, SageLight, () =>
                    SetStatus(BicicletaCiudad.Comprar(tipo) ? "Elegido. Súbete en la ciudad con B o el botón." : "No alcanza la plata."), 52);
            }

            if (EconomyManager.Instance != null && !EconomyManager.Instance.HasCoins(ChileEconomyPrices.TarifaTaxiClp))
            {
                AddInfoText($"No te alcanza la plata. El taxi cuesta {ChileanCurrency.Format(ChileEconomyPrices.TarifaTaxiClp)}.", 84);
                CreateButton("Volver", SageLight, ShowHome, 46);
                return;
            }

            if (TraficoCiudad.Instance != null && TraficoCiudad.Instance.HayTaxiEnCamino)
            {
                AddInfoText("Ya hay un taxi en camino o esperándote afuera.", 76);
                CreateButton("Volver", SageLight, ShowHome, 46);
                return;
            }

            if (!_taxiLlamadaContestada)
            {
                RectTransform callCard = AddCard("TaxiCallCard", 120, ScreenCreamColor);
                VerticalLayoutGroup cvlg = callCard.gameObject.AddComponent<VerticalLayoutGroup>();
                cvlg.padding = new RectOffset(14, 14, 12, 12);
                cvlg.spacing = 8f;
                cvlg.childAlignment = TextAnchor.MiddleCenter;
                cvlg.childControlWidth = true;
                cvlg.childForceExpandWidth = true;

                Text callLabel = AddLabel(callCard, "Llamando a la central...", 18, TextAnchor.MiddleCenter, GoldenTitle, true, 36);
                callLabel.name = "TaxiCallStatus";

                if (_taxiCallCoroutine != null)
                    StopCoroutine(_taxiCallCoroutine);
                _taxiCallCoroutine = StartCoroutine(SecuenciaLlamadaTaxiCoroutine(callLabel));

                CreateButton("Cancelar", SageLight, () =>
                {
                    if (_taxiCallCoroutine != null)
                    {
                        StopCoroutine(_taxiCallCoroutine);
                        _taxiCallCoroutine = null;
                    }
                    _taxiLlamadaContestada = false;
                    _taxiDestinoSeleccionado = null;
                    ShowHome();
                }, 46);
                return;
            }

            RenderizarPantallaRadiotaxi();
        }

        private IEnumerator SecuenciaLlamadaTaxiCoroutine(Text callLabel)
        {
            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayTouchPop(0.6f, 1.15f);
            yield return new WaitForSecondsRealtime(0.45f);

            if (AudioManager.Instance != null)
                AudioManager.Instance.PlayTouchPop(0.6f, 1.15f);
            yield return new WaitForSecondsRealtime(0.45f);

            _taxiLlamadaContestada = true;
            _taxiCallCoroutine = null;
            if (opened && currentView == View.Taxi)
                ShowTaxi();
        }

        private void RenderizarPantallaRadiotaxi()
        {
            GuiaCiudad.AsegurarInicializado();

            RectTransform opCard = AddCard("TaxiOperatorCard", 84, SageLight);
            VerticalLayoutGroup ovlg = opCard.gameObject.AddComponent<VerticalLayoutGroup>();
            ovlg.padding = new RectOffset(12, 12, 10, 10);
            ovlg.childControlWidth = true;
            ovlg.childForceExpandWidth = true;
            AddLabel(opCard, "Radiotaxi, buenas, ¿a dónde lo llevamos?", 17, TextAnchor.MiddleCenter, DarkText, true, 56);

            if (_taxiDestinoSeleccionado != null)
            {
                RectTransform confirmCard = AddCard("TaxiConfirmCard", 190, ScreenCreamColor);
                VerticalLayoutGroup vlg = confirmCard.gameObject.AddComponent<VerticalLayoutGroup>();
                vlg.padding = new RectOffset(14, 14, 12, 12);
                vlg.spacing = 8f;
                vlg.childControlWidth = true;
                vlg.childForceExpandWidth = true;

                AddLabel(confirmCard, _taxiDestinoSeleccionado.Nombre, 18, TextAnchor.MiddleCenter, DarkText, true, 34);
                AddLabel(confirmCard, $"Son {ChileanCurrency.Format(ChileEconomyPrices.TarifaTaxiClp)}", 17, TextAnchor.MiddleCenter, GoldenTitle, true, 30);

                CreateButton("PEDIR TAXI", EmeraldGreen, () =>
                {
                    GuiaCiudad.DestinoCiudad dest = _taxiDestinoSeleccionado;
                    _taxiDestinoSeleccionado = null;
                    _taxiLlamadaContestada = false;

                    TraficoCiudad trafico = TraficoCiudad.EnsureInstalled();
                    if (trafico.PedirTaxi(dest))
                    {
                        ForceClosePhone();
                        if (HUDController.Instance != null)
                            HUDController.Instance.ShowNotification($"Taxi en camino hacia {dest.Nombre}.", 3f);
                    }
                    else
                    {
                        SetStatus("No hay taxis disponibles en este momento.");
                    }
                }, 46);

                CreateButton("CANCELAR", SageLight, () =>
                {
                    _taxiDestinoSeleccionado = null;
                    ShowTaxi();
                }, 44);
                return;
            }

            // Buscador simple de destinos
            RectTransform searchCard = AddCard("TaxiSearchCard", 48, ScreenCreamColor);
            HorizontalLayoutGroup hlg = searchCard.gameObject.AddComponent<HorizontalLayoutGroup>();
            hlg.padding = new RectOffset(8, 8, 4, 4);
            hlg.spacing = 6;
            hlg.childControlWidth = true;
            hlg.childForceExpandWidth = false;
            hlg.childControlHeight = true;
            hlg.childForceExpandHeight = true;

            RectTransform inputObj = NewUIObject("TaxiSearchInput", searchCard).GetComponent<RectTransform>();
            inputObj.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Image bg = inputObj.gameObject.AddComponent<Image>();
            bg.sprite = cardSprite;
            bg.color = Color.white;

            InputField input = inputObj.gameObject.AddComponent<InputField>();
            Text txt = AddFullText(inputObj, _taxiSearchQuery, 15, TextAnchor.MiddleLeft, DarkText);
            txt.rectTransform.offsetMin = new Vector2(10, 0);
            txt.rectTransform.offsetMax = new Vector2(-10, 0);
            Text hint = AddFullText(inputObj, "Buscar destino...", 14, TextAnchor.MiddleLeft, MutedText);
            hint.rectTransform.offsetMin = new Vector2(10, 0);
            hint.rectTransform.offsetMax = new Vector2(-10, 0);
            input.textComponent = txt;
            input.placeholder = hint;
            input.text = _taxiSearchQuery;
            input.onValueChanged.AddListener(val =>
            {
                string next = val != null ? val.Trim() : string.Empty;
                if (!string.Equals(next, _taxiSearchQuery, StringComparison.Ordinal))
                {
                    _taxiSearchQuery = next;
                    RefrescarListaDestinosTaxi();
                }
            });

            RectTransform filterBtn = NewUIObject("TaxiSearchBtn", searchCard).GetComponent<RectTransform>();
            LayoutElement fble = filterBtn.gameObject.AddComponent<LayoutElement>();
            fble.minWidth = fble.preferredWidth = 80f;
            Image fbImg = filterBtn.gameObject.AddComponent<Image>();
            fbImg.color = EmeraldGreen;
            Button fBtn = filterBtn.gameObject.AddComponent<Button>();
            fBtn.targetGraphic = fbImg;
            ApplyButtonColors(fBtn);
            fBtn.onClick.AddListener(() =>
            {
                _taxiSearchQuery = input.text != null ? input.text.Trim() : string.Empty;
                RefrescarListaDestinosTaxi();
            });
            AddFullText(filterBtn, "Buscar", 14, TextAnchor.MiddleCenter, Color.white, true).raycastTarget = false;

            RectTransform listGo = NewUIObject("TaxiDestinosList", screenContent).GetComponent<RectTransform>();
            VerticalLayoutGroup lvlg = listGo.gameObject.AddComponent<VerticalLayoutGroup>();
            lvlg.spacing = 6f;
            lvlg.childControlWidth = true;
            lvlg.childForceExpandWidth = true;
            lvlg.childControlHeight = true;
            lvlg.childForceExpandHeight = false;
            _taxiDestinosListContainer = listGo;

            RefrescarListaDestinosTaxi();

            CreateButton("Cancelar", SageLight, () =>
            {
                _taxiLlamadaContestada = false;
                _taxiDestinoSeleccionado = null;
                ShowHome();
            }, 44);
        }

        private void RefrescarListaDestinosTaxi()
        {
            if (_taxiDestinosListContainer == null) return;
            for (int i = _taxiDestinosListContainer.childCount - 1; i >= 0; i--)
                RemoveUIObject(_taxiDestinosListContainer.GetChild(i).gameObject);

            string q = GuiaCiudad.SinTildes(_taxiSearchQuery);
            var destinos = GuiaCiudad.Destinos;
            int mostrados = 0;
            for (int i = 0; i < destinos.Count; i++)
            {
                GuiaCiudad.DestinoCiudad d = destinos[i];
                if (!TraficoCiudad.EsDestinoDentroDeCiudad(d)) continue;
                if (!string.IsNullOrEmpty(q) &&
                    !GuiaCiudad.SinTildes(d.Nombre).Contains(q) &&
                    !GuiaCiudad.SinTildes(d.TipoLegible).Contains(q))
                    continue;

                mostrados++;
                GuiaCiudad.DestinoCiudad capturado = d;
                CreateDestinoTaxiButton(_taxiDestinosListContainer, $"{d.Nombre} ({d.TipoLegible})", () =>
                {
                    _taxiDestinoSeleccionado = capturado;
                    ShowTaxi();
                });
            }

            if (mostrados == 0)
            {
                RectTransform emptyCard = NewUIObject("TaxiEmptyCard", _taxiDestinosListContainer).GetComponent<RectTransform>();
                LayoutElement le = emptyCard.gameObject.AddComponent<LayoutElement>();
                le.minHeight = le.preferredHeight = 56f;
                Image cImg = emptyCard.gameObject.AddComponent<Image>();
                ApplySprite(cImg, cardSprite, ScreenCreamColor);
                AddFullText(emptyCard, "No se encontraron lugares con ese nombre.", 15, TextAnchor.MiddleCenter, MutedText);
            }

            pendingScreenLayout = true;
        }

        private void CreateDestinoTaxiButton(RectTransform parent, string caption, UnityEngine.Events.UnityAction action)
        {
            RectTransform btnObj = NewUIObject("Btn_" + caption, parent).GetComponent<RectTransform>();
            LayoutElement le = btnObj.gameObject.AddComponent<LayoutElement>();
            le.minHeight = le.preferredHeight = 46f;
            Image img = btnObj.gameObject.AddComponent<Image>();
            img.color = CardBgLight;
            ApplyButtonFrame(btnObj.gameObject, false);
            Button b = btnObj.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            ApplyButtonColors(b);
            b.onClick.AddListener(action);
            Text t = AddFullText(btnObj, caption, 15, TextAnchor.MiddleCenter, DarkText, true);
            t.raycastTarget = false;
        }
    }
}
