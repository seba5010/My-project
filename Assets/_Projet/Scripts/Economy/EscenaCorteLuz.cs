using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Economy
{
    public sealed class EscenaCorteLuz : MonoBehaviour
    {
        private Image fondo, tecnico, cartel;
        private Text mensaje;
        private Button saltar;
        private bool corte;
        private float inicio;
        private int cuadro = -1;
        private bool mostrandoDecision;
        internal static bool PermitirEnQa;   // el recorrido de QA paga por código, salvo en el paso de Don Voltio
        private bool mostrandoResultado;
        private float tiempoAntes = 1f;
        private bool pausaAplicada;
        private GameObject panelDecision;
        private Text textoDecision;
        private Button btnCaja;
        private Button btnDebito;
        private Button btnPelear;
        private Button btnCortar;
        private Text estadoTexto;

        private void Start()
        {
            corte = CuentasDelMes.SinLuz;
            if (corte) Mostrar();
        }

        private void Mostrar()
        {
            if (fondo == null) CrearUI();
            inicio = Time.unscaledTime;
            cuadro = -1;
            mensaje.text = corte ? "Cortaron la luz. Entra al Banco desde el teléfono para recuperarla." : "¡Volvió la luz!";
            mensaje.enabled = cartel.enabled = true;
            saltar.gameObject.SetActive(!mostrandoDecision);
            if (panelDecision != null) panelDecision.SetActive(false);
        }

        private void CrearUI()
        {
            var root = new GameObject("Suministro", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 2;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            fondo = Junta3UI.Imagen("Penumbra", root.transform, null, Color.clear, Vector2.zero, Vector2.zero);
            Junta3UI.Estirar(fondo.rectTransform);
            tecnico = Junta3UI.Imagen("Electricista", root.transform, null, Color.white, Vector2.zero, new Vector2(470, 370));
            tecnico.preserveAspect = true;
            cartel = Junta3UI.Imagen("Cartel", root.transform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"),
                Color.white, new Vector2(0, -206), new Vector2(980, 92));
            cartel.type = Image.Type.Sliced;
            mensaje = Junta3UI.Texto("Aviso", cartel.transform, "", 28, new Color(0.20f, 0.12f, 0.08f), Vector2.zero, new Vector2(900, 74));
            mensaje.raycastTarget = false;
            saltar = Junta3UI.Boton("Omitir", root.transform, "Saltar", "secondary", new Vector2(0, -280), new Vector2(180, 58), Terminar);
            saltar.targetGraphic.raycastTarget = true;
            CrearPanelDecision(root.transform);
        }

        private void CrearPanelDecision(Transform root)
        {
            panelDecision = new GameObject("DecisionCorte", typeof(RectTransform), typeof(Image));
            panelDecision.transform.SetParent(root, false);
            var panelImg = panelDecision.GetComponent<Image>();
            panelImg.sprite = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            panelImg.type = Image.Type.Sliced;
            panelImg.color = Color.white;
            var prt = (RectTransform)panelDecision.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.anchoredPosition = new Vector2(0f, -120f);
            prt.sizeDelta = new Vector2(980f, 360f);

            textoDecision = Junta3UI.Texto("Texto", prt, "", 24, new Color(0.20f, 0.12f, 0.08f), new Vector2(0f, 116f), new Vector2(900f, 96f));
            textoDecision.raycastTarget = false;
            estadoTexto = Junta3UI.Texto("Estado", prt, "", 20, new Color(0.42f, 0.12f, 0.08f), new Vector2(0f, 62f), new Vector2(900f, 32f));
            estadoTexto.raycastTarget = false;

            btnCaja = Junta3UI.Boton("PagarCaja", prt, "Pagar con caja", "success", new Vector2(-220f, 6f), new Vector2(360f, 58f), PagarConCaja);
            btnDebito = Junta3UI.Boton("PagarDebito", prt, "Pagar con débito", "primary", new Vector2(220f, 6f), new Vector2(360f, 58f), PagarConDebito);
            btnPelear = Junta3UI.Boton("Pelear", prt, "Pelear por 3 días más", "danger", new Vector2(-220f, -72f), new Vector2(360f, 58f), Pelear);
            btnCortar = Junta3UI.Boton("Cortar", prt, "Que la corte", "secondary", new Vector2(220f, -72f), new Vector2(360f, 58f), CortarAhora);

            ConfigNav(btnCaja, btnDebito, btnPelear, btnCortar);
            panelDecision.SetActive(false);
        }

        private static void ConfigNav(Button caja, Button debito, Button pelear, Button cortar)
        {
            SetNav(caja, debito, pelear, cortar);
            SetNav(debito, caja, cortar, pelear);
            SetNav(pelear, cortar, caja, debito);
            SetNav(cortar, pelear, debito, caja);
        }

        private static void SetNav(Button b, Button left, Button up, Button down)
        {
            if (b == null) return;
            var nav = b.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnLeft = left;
            nav.selectOnRight = left;
            nav.selectOnUp = up;
            nav.selectOnDown = down;
            b.navigation = nav;
        }

        private void Update()
        {
            if (mostrandoDecision && !PauseMenuUI.IsPaused && Time.timeScale != 0f)
                Time.timeScale = 0f;

            if (!mostrandoDecision && !mostrandoResultado && CuentasDelMes.DebeMostrarVisitaCorte() && PuedeMostrarAhora())
            {
                AbrirDecision();
            }

            if (corte != CuentasDelMes.SinLuz && !mostrandoDecision && !Junta3UI.Abierta)
            {
                corte = !corte;
                Mostrar();
            }
            if (fondo == null || !mensaje.enabled) return;
            if (mostrandoDecision) return;
            float t = Time.unscaledTime - inicio;
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current?.spaceKey.wasPressedThisFrame == true ||
                UnityEngine.InputSystem.Gamepad.current?.buttonSouth.wasPressedThisFrame == true) t = 6f;
#endif
            if (t >= 6f) { Terminar(); return; }
            int siguiente = corte ? (int)(t * 8 / 6) : 8 + (int)(t * 4 / 6);
            if (siguiente == cuadro) return;
            cuadro = siguiente;
            tecnico.sprite = Resources.Load<Sprite>("Cinematicas/Electricista/electricista_" + cuadro);
            tecnico.enabled = tecnico.sprite != null;
            fondo.color = new Color(0.03f, 0.05f, 0.13f, (corte ? cuadro >= 5 : cuadro < 10) ? 0.72f : 0.42f);
        }

        private bool PuedeMostrarAhora()
        {
            if (PauseMenuUI.IsPaused) return false;
            if (Junta3UI.Abierta) return false;
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
            if (Core.QaLaunchOptions.Arg("-qaNuevos") == "1" && !PermitirEnQa) return false;
#endif
            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Exclude);
            if (phone != null && phone.BlocksWorldInput) return false;
            return true;
        }

        private void AbrirDecision()
        {
            if (fondo == null) CrearUI();
            mostrandoDecision = true;
            mostrandoResultado = false;
            tiempoAntes = Time.timeScale;
            Time.timeScale = 0f;
            pausaAplicada = true;
            corte = true;
            inicio = Time.unscaledTime;
            cuadro = -1;
            mensaje.enabled = cartel.enabled = false;
            saltar.gameObject.SetActive(false);
            panelDecision.SetActive(true);
            ActualizarDecision();
            AlFrente(true);
            fondo.color = new Color(0.03f, 0.05f, 0.13f, 0.72f);
            tecnico.sprite = Resources.Load<Sprite>("Cinematicas/Electricista/electricista_4");
            tecnico.enabled = tecnico.sprite != null;
            SeleccionarInicial();
        }

        // La penumbra va debajo del HUD; la conversación con Don Voltio, encima y sin dejar tocar lo de atrás.
        private void AlFrente(bool si)
        {
            if (fondo == null) return;
            fondo.canvas.sortingOrder = si ? 860 : 2;
            fondo.raycastTarget = si;
            tecnico.rectTransform.anchoredPosition = si ? new Vector2(0f, 190f) : Vector2.zero;
        }

        private void ActualizarDecision()
        {
            string frase = HistoriaDonVoltio.FraseVisita();
            int total = CuentasDelMes.Total;
            textoDecision.text = HistoriaDonVoltio.Nombre + ": \"" + frase + "\"\nTotal a pagar: " + ChileanCurrency.Format(total) + ".";
            bool puedePelear = CuentasDelMes.PuedePelearPorLuz() && CuentasDelMes.TieneLaminasDonVoltio();
            btnPelear.gameObject.SetActive(puedePelear);
            ActualizarTextoBoton(btnCaja, "Pagar con caja");
            ActualizarTextoBoton(btnDebito, "Pagar con débito");
            ActualizarTextoBoton(btnPelear, "Pelear por 3 días más");
            ActualizarTextoBoton(btnCortar, "Que la corte");
            estadoTexto.text = puedePelear ? "Si pierdes la pelea, la luz se corta igual y se suma un cargo por el arreglo." : "Puedes pagar ahora o dejar que la corte.";
            ConfigNav(btnCaja, btnDebito, btnPelear.gameObject.activeSelf ? btnPelear : btnCortar, btnCortar);
            SetNav(btnCortar, btnPelear.gameObject.activeSelf ? btnPelear : btnDebito, btnDebito, btnCaja);
        }

        private static void ActualizarTextoBoton(Button boton, string texto)
        {
            if (boton == null) return;
            var t = boton.GetComponentInChildren<Text>();
            if (t != null) t.text = texto;
        }

        private void SeleccionarInicial()
        {
            if (EventSystem.current == null) return;
            GameObject objetivo = btnCaja != null ? btnCaja.gameObject : null;
            if (objetivo != null) EventSystem.current.SetSelectedGameObject(objetivo);
        }

        private void PagarConCaja()
        {
            if (!mostrandoDecision) return;
            if (CuentasDelMes.Pagar(false))
            {
                HistoriaDonVoltio.RegistrarVisita(HistoriaDonVoltio.ResultadoPago);
                CuentasDelMes.MarcarVisitaCorteResuelta();
                estadoTexto.text = "Pagaste la cuenta. Don Voltio se va tranquilo.";
                CerrarDecisionYMostrarSalida(false);
            }
            else
            {
                estadoTexto.text = "No te alcanza la plata en la caja.";
            }
        }

        private void PagarConDebito()
        {
            if (!mostrandoDecision) return;
            if (CuentasDelMes.Pagar(true))
            {
                HistoriaDonVoltio.RegistrarVisita(HistoriaDonVoltio.ResultadoPago);
                CuentasDelMes.MarcarVisitaCorteResuelta();
                estadoTexto.text = "Pagaste con débito. Don Voltio se va tranquilo.";
                CerrarDecisionYMostrarSalida(false);
            }
            else
            {
                estadoTexto.text = "No te alcanza la plata en tu débito.";
            }
        }

        private void CortarAhora()
        {
            if (!mostrandoDecision) return;
            CuentasDelMes.RegistrarCorteLuzSinPelea();
            HistoriaDonVoltio.RegistrarVisita(HistoriaDonVoltio.ResultadoCorto);
            estadoTexto.text = "Don Voltio corta la luz. Después puedes pagar en el Banco.";
            CerrarDecisionYMostrarSalida(true);
        }

        private void Pelear()
        {
            if (!mostrandoDecision) return;
            if (!CuentasDelMes.PuedePelearPorLuz() || !CuentasDelMes.TieneLaminasDonVoltio()) return;
            CerrarDecision();
            var ui = Junta3UI.PelearContra(HistoriaDonVoltio.PersonajePelea, HistoriaDonVoltio.Nombre, 1, gano =>
            {
                if (gano)
                {
                    CuentasDelMes.GanarPeleaLuz();
                    HistoriaDonVoltio.RegistrarVisita(HistoriaDonVoltio.ResultadoGanoPelea);
                    HUDController.NotifyPlayer("Le ganaste a Don Voltio. Tienes 3 días más de luz, pero la deuda sigue.", 6f);
                }
                else
                {
                    CuentasDelMes.RegistrarPerdidaPeleaLuz();
                    HistoriaDonVoltio.RegistrarVisita(HistoriaDonVoltio.ResultadoPerdioPelea);
                    HUDController.NotifyPlayer("Don Voltio cortó la luz. Se sumó un cargo por el arreglo.", 6f);
                }
            });
            if (ui == null)
            {
                // Si no se pudo abrir la pelea, no bloqueamos al jugador.
                CuentasDelMes.RegistrarCorteLuzSinPelea();
                HistoriaDonVoltio.RegistrarVisita(HistoriaDonVoltio.ResultadoCorto);
                HUDController.NotifyPlayer("Don Voltio no pudo pelear ahora. La luz quedó cortada.", 5f);
            }
        }

        private void CerrarDecisionYMostrarSalida(bool luzCortada)
        {
            mostrandoDecision = false;
            AlFrente(false);
            panelDecision.SetActive(false);
            RestaurarTiempo();
            corte = luzCortada || CuentasDelMes.SinLuz;
            mostrandoResultado = true;
            Mostrar();
        }

        private void CerrarDecision()
        {
            mostrandoDecision = false;
            corte = false; // si pierde la pelea, al volver se ve el corte y queda la penumbra
            AlFrente(false);
            if (panelDecision != null) panelDecision.SetActive(false);
            RestaurarTiempo();
            if (fondo != null)
            {
                mensaje.enabled = cartel.enabled = false;
                saltar.gameObject.SetActive(false);
                fondo.color = Color.clear;
                tecnico.enabled = false;
            }
        }

        private void RestaurarTiempo()
        {
            if (!pausaAplicada) return;
            pausaAplicada = false;
            if (!PauseMenuUI.IsPaused) Time.timeScale = tiempoAntes;
        }

        private void Terminar()
        {
            if (mostrandoDecision) return;
            if (tecnico != null) tecnico.enabled = false;
            if (mensaje != null) mensaje.enabled = false;
            if (cartel != null) cartel.enabled = false;
            if (saltar != null) saltar.gameObject.SetActive(false);
            if (fondo != null) fondo.color = corte ? new Color(0.03f, 0.05f, 0.13f, 0.48f) : Color.clear;
            mostrandoResultado = false;
        }

        private void OnDisable()
        {
            RestaurarTiempo();
        }
    }
}
