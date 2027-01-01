using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.UI.Casino;
using VillaDelChef.UI.Multiplayer;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VillaDelChef.UI
{
    /// <summary>
    /// Atención con ejecutivos en el segundo piso del Banco Patito: Ahorro a Plazo y Préstamo para el local.
    /// Misma estética que TiendaTacosUI, con paleta azul y oro del banco.
    /// </summary>
    public sealed class EjecutivosBancoUI : MonoBehaviour
    {
        public static EjecutivosBancoUI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private static readonly Color AzulFondo = new Color(0.08f, 0.16f, 0.28f, 1f);
        private static readonly Color AzulPanel = new Color(0.11f, 0.22f, 0.37f, 1f);
        private static readonly Color AzulTarjeta = new Color(0.15f, 0.29f, 0.47f, 1f);
        private static readonly Color AzulTarjetaActiva = new Color(0.20f, 0.41f, 0.64f, 1f);
        private static readonly Color OroBanco = new Color(1f, 0.84f, 0.36f, 1f);
        private static readonly Color TextoClaro = new Color(0.96f, 0.97f, 0.99f, 1f);
        private static readonly Color RojoAviso = new Color(1f, 0.68f, 0.62f, 1f);
        private static readonly Color VerdeOk = new Color(0.54f, 0.92f, 0.60f, 1f);

        private enum Pestania
        {
            AhorroPlazo = 0,
            Prestamo = 1
        }

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private GameObject _panelPrincipal;
        private GameObject _panelAhorro;
        private GameObject _panelPrestamo;
        private GameObject _panelConfirmar;

        private Button _btnTabAhorro;
        private Button _btnTabPrestamo;
        private Text _txtSaldos;
        private Text _txtAviso;

        // Pestaña Ahorro a Plazo
        private Text _txtMontoPlazo;
        private Button _btnOrigenCaja;
        private Button _btnOrigenAhorro;
        private readonly Button[] _btnsPlazoDias = new Button[3];
        private readonly Text[] _txtsPlazoDias = new Text[3];
        private Text _txtTotalPlazo;
        private Button _btnAbrirPlazo;
        private Text _txtBtnAbrirPlazo;
        private readonly GameObject[] _filasDeposito = new GameObject[DepositoPlazo.MaxDepositos];
        private readonly Text[] _txtsDeposito = new Text[DepositoPlazo.MaxDepositos];
        private readonly Button[] _btnsRomper = new Button[DepositoPlazo.MaxDepositos];

        // Pestaña Préstamo
        private Text _txtMontoPrestamo;
        private readonly Button[] _btnsPlazoCuotas = new Button[3];
        private readonly Text[] _txtsPlazoCuotas = new Text[3];
        private Text _txtTotalPrestamo;
        private Button _btnPedirPrestamo;
        private Text _txtBtnPedirPrestamo;
        private GameObject _filaPrestamoActivo;
        private Text _txtPrestamoActivo;
        private Text _txtSinPrestamo;
        private Button _btnPagoCaja;
        private Button _btnPagoDebito;
        private Button _btnPagarAtraso;
        private Button _btnPagarTodo;

        // Confirmación
        private Text _txtConfirmar;
        private Button _btnConfirmarSi;
        private Action _accionConfirmar;

        // Estado
        private Pestania _pestaniaActual = Pestania.AhorroPlazo;
        private int _montoPlazo = 50000;
        private int _diasPlazo = 7;
        private bool _pagarPlazoConAhorro;
        private int _montoPrestamo = 100000;
        private int _cuotasPrestamo = 14;
        private bool _pagarPrestamoConDebito;
        private bool _procesandoAccion;
        private bool _cerrando;

        public static EjecutivosBancoUI Abrir()
        {
            if (Activa != null) return Activa;
            var ui = new GameObject("EjecutivosBancoUI_Root").AddComponent<EjecutivosBancoUI>();
            Activa = ui;
            ui.Inicializar();
            return ui;
        }

        private void Inicializar()
        {
            ConstruirUI();
            CambiarPestania(Pestania.AhorroPlazo);
            EscapeRouter.Register(this, Cerrar);
        }

        private void ConstruirUI()
        {
            _canvas = CasinoUICommon.CrearCanvasCasino("EjecutivosBanco_Canvas", out _safeRoot);
            transform.SetParent(_canvas.transform, false);

            // Bloqueador exterior: tocar afuera cierra la ventana (o cancela confirmación)
            var bloqueadorImg = new GameObject("Bloqueador", typeof(RectTransform), typeof(Image), typeof(Button)).GetComponent<Image>();
            bloqueadorImg.transform.SetParent(_safeRoot, false);
            Junta3UI.Estirar(bloqueadorImg.rectTransform);
            bloqueadorImg.color = new Color(0.03f, 0.05f, 0.10f, 0.86f);
            bloqueadorImg.raycastTarget = true;
            var bloqueadorBtn = bloqueadorImg.GetComponent<Button>();
            bloqueadorBtn.transition = Selectable.Transition.None;
            bloqueadorBtn.navigation = new Navigation { mode = Navigation.Mode.None };
            bloqueadorBtn.onClick.AddListener(AlTocarAfuera);

            var panel = CasinoUICommon.CrearPanel("PanelEjecutivosBanco", _safeRoot, null, AzulFondo, Vector2.zero, new Vector2(1260f, 880f));
            panel.raycastTarget = true;
            _panelPrincipal = panel.gameObject;

            var interior = CasinoUICommon.CrearPanel("MarcoInterior", panel.rectTransform, null, AzulPanel, Vector2.zero, new Vector2(1236f, 856f));
            interior.raycastTarget = false;

            AsegurarTextoMinimo(Junta3UI.Texto("TituloBancoP2", interior.rectTransform, "BANCO PATITO — PISO 2 · EJECUTIVOS",
                34, OroBanco, new Vector2(0f, 386f), new Vector2(1060f, 48f)));

            _txtSaldos = AsegurarTextoMinimo(Junta3UI.Texto("SaldosBancoP2", interior.rectTransform, "",
                22, TextoClaro, new Vector2(0f, 340f), new Vector2(1140f, 34f)));

            // Pestañas grandes
            _btnTabAhorro = CrearBotonNav("TabAhorroPlazo", interior.rectTransform, "AHORRO A PLAZO", "primary",
                new Vector2(-220f, 282f), new Vector2(410f, 58f), () => CambiarPestania(Pestania.AhorroPlazo));
            _btnTabPrestamo = CrearBotonNav("TabPrestamo", interior.rectTransform, "PRÉSTAMO", "primary",
                new Vector2(220f, 282f), new Vector2(410f, 58f), () => CambiarPestania(Pestania.Prestamo));

            ConstruirPestaniaAhorro(interior.rectTransform);
            ConstruirPestaniaPrestamo(interior.rectTransform);

            _txtAviso = AsegurarTextoMinimo(Junta3UI.Texto("AvisoBancoP2", interior.rectTransform, "",
                20, OroBanco, new Vector2(0f, -396f), new Vector2(1140f, 38f)));

            ConstruirPanelConfirmar();
            var btnCerrar = CasinoUICommon.CrearBotonCerrar(_safeRoot, Cerrar);
            btnCerrar.transform.SetAsLastSibling();
        }

        private void ConstruirPestaniaAhorro(RectTransform padre)
        {
            _panelAhorro = new GameObject("PestaniaAhorro", typeof(RectTransform)).GetComponent<RectTransform>().gameObject;
            var rt = (RectTransform)_panelAhorro.transform;
            rt.SetParent(padre, false);
            Junta3UI.Estirar(rt);

            AsegurarTextoMinimo(Junta3UI.Texto("SubAhorro", rt,
                "Elige cuánto guardar y por cuántos días trabajados. Al vencer, todo pasa a tu ahorro.",
                18, TextoClaro, new Vector2(0f, 224f), new Vector2(1120f, 30f)));

            // Selector de monto
            CrearBotonNav("BtnPlazoMenos10k", rt, "-$10.000", "danger", new Vector2(-410f, 168f), new Vector2(148f, 52f), () => CambiarMontoPlazo(-10000));
            CrearBotonNav("BtnPlazoMenos1k", rt, "-$1.000", "danger", new Vector2(-248f, 168f), new Vector2(140f, 52f), () => CambiarMontoPlazo(-1000));
            _txtMontoPlazo = AsegurarTextoMinimo(Junta3UI.Texto("TxtMontoPlazo", rt, "$50.000", 30, OroBanco, new Vector2(0f, 168f), new Vector2(310f, 52f)));
            CrearBotonNav("BtnPlazoMas1k", rt, "+$1.000", "success", new Vector2(248f, 168f), new Vector2(140f, 52f), () => CambiarMontoPlazo(1000));
            CrearBotonNav("BtnPlazoMas10k", rt, "+$10.000", "success", new Vector2(410f, 168f), new Vector2(148f, 52f), () => CambiarMontoPlazo(10000));

            // Origen del dinero (nunca mezcla)
            _btnOrigenCaja = CrearBotonNav("BtnOrigenCaja", rt, "PAGAR DESDE CAJA", "primary", new Vector2(-175f, 108f), new Vector2(320f, 44f), () => ElegirOrigenPlazo(false));
            _btnOrigenAhorro = CrearBotonNav("BtnOrigenAhorro", rt, "PAGAR DESDE AHORRO", "primary", new Vector2(175f, 108f), new Vector2(320f, 44f), () => ElegirOrigenPlazo(true));

            // 3 tarjetas de plazo en pesos
            for (int i = 0; i < DepositoPlazo.PlazosValidos.Length; i++)
            {
                int dias = DepositoPlazo.PlazosValidos[i];
                float x = (i - 1) * 370f;
                var btn = CrearBotonNav("BtnPlazoDias_" + dias, rt, "", "primary", new Vector2(x, 22f), new Vector2(344f, 108f), () => ElegirDiasPlazo(dias));
                _btnsPlazoDias[i] = btn;
                var txt = btn.GetComponentInChildren<Text>();
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                _txtsPlazoDias[i] = AsegurarTextoMinimo(txt);
            }

            _txtTotalPlazo = AsegurarTextoMinimo(Junta3UI.Texto("TxtTotalPlazo", rt, "", 28, OroBanco, new Vector2(0f, -58f), new Vector2(1080f, 38f)));
            _btnAbrirPlazo = CrearBotonNav("BtnAbrirPlazo", rt, "GUARDAR A PLAZO", "success", new Vector2(0f, -112f), new Vector2(560f, 56f), SolicitarAbrirPlazo);
            _txtBtnAbrirPlazo = AsegurarTextoMinimo(_btnAbrirPlazo.GetComponentInChildren<Text>());

            // Lista inferior de depósitos activos
            AsegurarTextoMinimo(Junta3UI.Texto("TitActivosPlazo", rt, "TUS AHORROS A PLAZO ACTIVOS",
                20, OroBanco, new Vector2(0f, -166f), new Vector2(960f, 28f)));

            for (int i = 0; i < DepositoPlazo.MaxDepositos; i++)
            {
                int idx = i;
                float y = -208f - i * 54f;
                var fila = CasinoUICommon.CrearPanel("FilaDeposito_" + i, rt, null, AzulTarjeta, new Vector2(0f, y), new Vector2(1100f, 48f));
                _filasDeposito[i] = fila.gameObject;

                var txt = AsegurarTextoMinimo(Junta3UI.Texto("TxtDep_" + i, fila.rectTransform, "", 19, TextoClaro, new Vector2(-120f, 0f), new Vector2(820f, 40f)));
                txt.alignment = TextAnchor.MiddleLeft;
                _txtsDeposito[i] = txt;

                _btnsRomper[i] = CrearBotonNav("BtnRomper_" + i, fila.rectTransform, "ROMPER", "danger", new Vector2(430f, 0f), new Vector2(200f, 38f), () => SolicitarRomperPlazo(idx));
            }
        }

        private void ConstruirPestaniaPrestamo(RectTransform padre)
        {
            _panelPrestamo = new GameObject("PestaniaPrestamo", typeof(RectTransform)).GetComponent<RectTransform>().gameObject;
            var rt = (RectTransform)_panelPrestamo.transform;
            rt.SetParent(padre, false);
            Junta3UI.Estirar(rt);

            AsegurarTextoMinimo(Junta3UI.Texto("SubPrestamo", rt,
                "Préstamo grande para el local (desde nivel 5). Se descuenta una cuota por día trabajado.",
                18, TextoClaro, new Vector2(0f, 224f), new Vector2(1120f, 30f)));

            // Selector de monto
            CrearBotonNav("BtnPrestMenos50k", rt, "-$50.000", "danger", new Vector2(-415f, 168f), new Vector2(150f, 52f), () => CambiarMontoPrestamo(-50000));
            CrearBotonNav("BtnPrestMenos10k", rt, "-$10.000", "danger", new Vector2(-250f, 168f), new Vector2(150f, 52f), () => CambiarMontoPrestamo(-10000));
            _txtMontoPrestamo = AsegurarTextoMinimo(Junta3UI.Texto("TxtMontoPrestamo", rt, "$100.000", 30, OroBanco, new Vector2(0f, 168f), new Vector2(310f, 52f)));
            CrearBotonNav("BtnPrestMas10k", rt, "+$10.000", "success", new Vector2(250f, 168f), new Vector2(150f, 52f), () => CambiarMontoPrestamo(10000));
            CrearBotonNav("BtnPrestMas50k", rt, "+$50.000", "success", new Vector2(415f, 168f), new Vector2(150f, 52f), () => CambiarMontoPrestamo(50000));

            // 3 tarjetas de cuotas en pesos
            for (int i = 0; i < PrestamoSucursal.PlazosValidos.Length; i++)
            {
                int cuotas = PrestamoSucursal.PlazosValidos[i];
                float x = (i - 1) * 370f;
                var btn = CrearBotonNav("BtnCuotas_" + cuotas, rt, "", "primary", new Vector2(x, 62f), new Vector2(344f, 118f), () => ElegirCuotasPrestamo(cuotas));
                _btnsPlazoCuotas[i] = btn;
                var txt = btn.GetComponentInChildren<Text>();
                txt.horizontalOverflow = HorizontalWrapMode.Wrap;
                _txtsPlazoCuotas[i] = AsegurarTextoMinimo(txt);
            }

            _txtTotalPrestamo = AsegurarTextoMinimo(Junta3UI.Texto("TxtTotalPrestamo", rt, "", 27, OroBanco, new Vector2(0f, -24f), new Vector2(1100f, 38f)));
            _btnPedirPrestamo = CrearBotonNav("BtnPedirPrestamo", rt, "PEDIR PRÉSTAMO", "success", new Vector2(0f, -80f), new Vector2(560f, 56f), SolicitarPedirPrestamo);
            _txtBtnPedirPrestamo = AsegurarTextoMinimo(_btnPedirPrestamo.GetComponentInChildren<Text>());

            // Sección inferior de préstamo activo
            AsegurarTextoMinimo(Junta3UI.Texto("TitPrestamoActivo", rt, "TU PRÉSTAMO DEL LOCAL",
                20, OroBanco, new Vector2(0f, -142f), new Vector2(960f, 28f)));

            _txtSinPrestamo = AsegurarTextoMinimo(Junta3UI.Texto("TxtSinPrestamo", rt, "No tienes ningún préstamo activo.",
                20, TextoClaro, new Vector2(0f, -205f), new Vector2(900f, 40f)));

            var fila = CasinoUICommon.CrearPanel("FilaPrestamoActivo", rt, null, AzulTarjeta, new Vector2(0f, -238f), new Vector2(1120f, 152f));
            _filaPrestamoActivo = fila.gameObject;

            _txtPrestamoActivo = AsegurarTextoMinimo(Junta3UI.Texto("TxtPrestamoActivo", fila.rectTransform, "",
                20, TextoClaro, new Vector2(0f, 40f), new Vector2(1060f, 64f)));
            _txtPrestamoActivo.horizontalOverflow = HorizontalWrapMode.Wrap;

            _btnPagoCaja = CrearBotonNav("BtnPagoCaja", fila.rectTransform, "USAR CAJA", "primary", new Vector2(-360f, -34f), new Vector2(210f, 48f), () => ElegirOrigenPagoPrestamo(false));
            _btnPagoDebito = CrearBotonNav("BtnPagoDebito", fila.rectTransform, "USAR DÉBITO", "primary", new Vector2(-130f, -34f), new Vector2(210f, 48f), () => ElegirOrigenPagoPrestamo(true));
            _btnPagarAtraso = CrearBotonNav("BtnPagarAtraso", fila.rectTransform, "PAGAR ATRASO", "danger", new Vector2(130f, -34f), new Vector2(240f, 48f), SolicitarPagarAtraso);
            _btnPagarTodo = CrearBotonNav("BtnPagarTodo", fila.rectTransform, "PAGAR TODO", "success", new Vector2(390f, -34f), new Vector2(240f, 48f), SolicitarPagarTodo);
        }

        private void ConstruirPanelConfirmar()
        {
            var p = CasinoUICommon.CrearPanel("PanelConfirmarBancoP2", _safeRoot, null, AzulFondo, Vector2.zero, new Vector2(760f, 360f));
            p.raycastTarget = true;
            _panelConfirmar = p.gameObject;
            _panelConfirmar.SetActive(false);

            var marco = CasinoUICommon.CrearPanel("MarcoConfBancoP2", p.rectTransform, null, AzulPanel, Vector2.zero, new Vector2(736f, 336f));
            marco.raycastTarget = false;

            AsegurarTextoMinimo(Junta3UI.Texto("TituloConfBancoP2", marco.rectTransform, "CONFIRMAR OPERACIÓN",
                30, OroBanco, new Vector2(0f, 112f), new Vector2(680f, 44f)));

            _txtConfirmar = AsegurarTextoMinimo(Junta3UI.Texto("MsgConfBancoP2", marco.rectTransform, "",
                22, TextoClaro, new Vector2(0f, 12f), new Vector2(660f, 128f)));
            _txtConfirmar.horizontalOverflow = HorizontalWrapMode.Wrap;

            _btnConfirmarSi = CrearBotonNav("BtnSiBancoP2", marco.rectTransform, "CONFIRMAR", "success",
                new Vector2(-150f, -104f), new Vector2(250f, 64f), ConfirmarOperacion);
            CrearBotonNav("BtnNoBancoP2", marco.rectTransform, "CANCELAR", "danger",
                new Vector2(150f, -104f), new Vector2(250f, 64f), CancelarConfirmacion);
        }

        private void CambiarPestania(Pestania nueva)
        {
            _pestaniaActual = nueva;
            if (_panelAhorro != null) _panelAhorro.SetActive(nueva == Pestania.AhorroPlazo);
            if (_panelPrestamo != null) _panelPrestamo.SetActive(nueva == Pestania.Prestamo);
            Refrescar();
            SeleccionarPorDefecto();
        }

        private void CambiarMontoPlazo(int delta)
        {
            _montoPlazo = Mathf.Clamp(_montoPlazo + delta, DepositoPlazo.MontoMinimo, DepositoPlazo.TopeTotal);
            Refrescar();
        }

        private void ElegirOrigenPlazo(bool conAhorro)
        {
            _pagarPlazoConAhorro = conAhorro;
            Refrescar();
        }

        private void ElegirDiasPlazo(int dias)
        {
            _diasPlazo = dias;
            Refrescar();
        }

        private void CambiarMontoPrestamo(int delta)
        {
            int maxCupo = Math.Max(PrestamoSucursal.PrestamoMinimo, PrestamoSucursal.CupoActual);
            _montoPrestamo = Mathf.Clamp(_montoPrestamo + delta, PrestamoSucursal.PrestamoMinimo, maxCupo);
            Refrescar();
        }

        private void ElegirCuotasPrestamo(int cuotas)
        {
            _cuotasPrestamo = cuotas;
            Refrescar();
        }

        private void ElegirOrigenPagoPrestamo(bool conDebito)
        {
            _pagarPrestamoConDebito = conDebito;
            Refrescar();
        }

        public void Refrescar()
        {
            int caja = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int ahorro = BancoAhorro.Saldo;
            if (_txtSaldos != null)
            {
                _txtSaldos.text = _pestaniaActual == Pestania.AhorroPlazo
                    ? $"Caja: {ChileanCurrency.Format(caja)}  ·  Ahorro: {ChileanCurrency.Format(ahorro)}  ·  A plazo: {ChileanCurrency.Format(DepositoPlazo.TotalInvertido)}/{ChileanCurrency.Format(DepositoPlazo.TopeTotal)}"
                    : $"Caja: {ChileanCurrency.Format(caja)}  ·  Ahorro: {ChileanCurrency.Format(ahorro)}  ·  Cupo local: {ChileanCurrency.Format(PrestamoSucursal.CupoActual)}";
            }

            ColorearBoton(_btnTabAhorro, _pestaniaActual == Pestania.AhorroPlazo ? AzulTarjetaActiva : AzulTarjeta);
            ColorearBoton(_btnTabPrestamo, _pestaniaActual == Pestania.Prestamo ? AzulTarjetaActiva : AzulTarjeta);

            if (_pestaniaActual == Pestania.AhorroPlazo) RefrescarAhorro();
            else RefrescarPrestamo();
        }

        private void RefrescarAhorro()
        {
            if (_txtMontoPlazo != null) _txtMontoPlazo.text = ChileanCurrency.Format(_montoPlazo);

            ColorearBoton(_btnOrigenCaja, !_pagarPlazoConAhorro ? AzulTarjetaActiva : AzulTarjeta);
            ColorearBoton(_btnOrigenAhorro, _pagarPlazoConAhorro ? AzulTarjetaActiva : AzulTarjeta);

            for (int i = 0; i < DepositoPlazo.PlazosValidos.Length; i++)
            {
                int dias = DepositoPlazo.PlazosValidos[i];
                var sim = DepositoPlazo.Simular(_montoPlazo, dias);
                if (_txtsPlazoDias[i] != null)
                {
                    _txtsPlazoDias[i].text = $"{dias} DÍAS\nGanas +{ChileanCurrency.Format((int)sim.ganancia)}\nTotal: {ChileanCurrency.Format((int)sim.total)}";
                }
                ColorearBoton(_btnsPlazoDias[i], _diasPlazo == dias ? AzulTarjetaActiva : AzulTarjeta);
            }

            var simActual = DepositoPlazo.Simular(_montoPlazo, _diasPlazo);
            if (_txtTotalPlazo != null)
            {
                _txtTotalPlazo.text = $"Total al vencer: {ChileanCurrency.Format((int)simActual.total)} (ganas {ChileanCurrency.Format((int)simActual.ganancia)})";
            }
            if (_txtBtnAbrirPlazo != null)
            {
                _txtBtnAbrirPlazo.text = $"GUARDAR {ChileanCurrency.Format(_montoPlazo)} POR {_diasPlazo} DÍAS";
            }

            var lista = DepositoPlazo.Depositos;
            for (int i = 0; i < DepositoPlazo.MaxDepositos; i++)
            {
                bool existe = i < lista.Count;
                if (_filasDeposito[i] != null) _filasDeposito[i].SetActive(existe);
                if (!existe) continue;

                var d = lista[i];
                string faltan = d.diasFaltan == 1 ? "1 día" : $"{d.diasFaltan} días";
                if (_txtsDeposito[i] != null)
                {
                    _txtsDeposito[i].text = $"{ChileanCurrency.Format(d.monto)} · Faltan {faltan} · Ganas +{ChileanCurrency.Format(d.interes)}";
                }
                if (_btnsRomper[i] != null) _btnsRomper[i].interactable = true;
            }
        }

        private void RefrescarPrestamo()
        {
            if (_txtMontoPrestamo != null) _txtMontoPrestamo.text = ChileanCurrency.Format(_montoPrestamo);

            for (int i = 0; i < PrestamoSucursal.PlazosValidos.Length; i++)
            {
                int cuotas = PrestamoSucursal.PlazosValidos[i];
                var sim = PrestamoSucursal.Simular(_montoPrestamo, cuotas);
                if (_txtsPlazoCuotas[i] != null)
                {
                    _txtsPlazoCuotas[i].text = $"{cuotas} CUOTAS\n{ChileanCurrency.Format((int)sim.cuota)} / día\nTotal: {ChileanCurrency.Format((int)sim.total)}";
                }
                ColorearBoton(_btnsPlazoCuotas[i], _cuotasPrestamo == cuotas ? AzulTarjetaActiva : AzulTarjeta);
            }

            var simActual = PrestamoSucursal.Simular(_montoPrestamo, _cuotasPrestamo);
            if (_txtTotalPrestamo != null)
            {
                _txtTotalPrestamo.text = $"Total a devolver: {ChileanCurrency.Format((int)simActual.total)} (comisión {ChileanCurrency.Format((int)simActual.comision)})";
            }
            if (_txtBtnPedirPrestamo != null)
            {
                _txtBtnPedirPrestamo.text = $"PEDIR {ChileanCurrency.Format(_montoPrestamo)} EN {_cuotasPrestamo} CUOTAS";
            }

            var lista = PrestamoSucursal.Prestamos;
            bool tiene = lista.Count > 0;
            if (_txtSinPrestamo != null) _txtSinPrestamo.gameObject.SetActive(!tiene);
            if (_filaPrestamoActivo != null) _filaPrestamoActivo.SetActive(tiene);

            if (tiene)
            {
                var p = lista[0];
                int atraso = PrestamoSucursal.MontoAtraso(0);
                int todo = PrestamoSucursal.MontoPagarTodo(0);
                int proxIdx = Math.Min(p.cuotas, p.pagadas + 1);
                long proxCuota = PrestamoSucursal.CuotaNumero(p, proxIdx);

                if (_txtPrestamoActivo != null)
                {
                    string detalleAtraso = p.vencidas > 0
                        ? $" · Atrasado: {ChileanCurrency.Format(atraso)} (incluye recargo)"
                        : " · Al día";
                    _txtPrestamoActivo.text =
                        $"Pedido: {ChileanCurrency.Format(p.capital)} · Cuotas: {p.pagadas}/{p.cuotas} · Cuota: {ChileanCurrency.Format((int)proxCuota)}{detalleAtraso}";
                }

                ColorearBoton(_btnPagoCaja, !_pagarPrestamoConDebito ? AzulTarjetaActiva : AzulTarjeta);
                ColorearBoton(_btnPagoDebito, _pagarPrestamoConDebito ? AzulTarjetaActiva : AzulTarjeta);

                if (_btnPagarAtraso != null)
                {
                    _btnPagarAtraso.gameObject.SetActive(p.vencidas > 0);
                    var tAtraso = _btnPagarAtraso.GetComponentInChildren<Text>();
                    if (tAtraso != null) tAtraso.text = $"PAGAR ATRASO ({ChileanCurrency.Format(atraso)})";
                }
                if (_btnPagarTodo != null)
                {
                    var tTodo = _btnPagarTodo.GetComponentInChildren<Text>();
                    if (tTodo != null) tTodo.text = $"PAGAR TODO ({ChileanCurrency.Format(todo)})";
                }
            }
        }

        private void SolicitarAbrirPlazo()
        {
            if (_procesandoAccion || (_panelConfirmar != null && _panelConfirmar.activeSelf)) return;

            if (!DepositoPlazo.PuedeAbrir(_montoPlazo, _diasPlazo, _pagarPlazoConAhorro, out string motivo))
            {
                MostrarAviso(motivo, true);
                CasinoUICommon.TocarSonido(0.6f);
                return;
            }

            var sim = DepositoPlazo.Simular(_montoPlazo, _diasPlazo);
            string origen = _pagarPlazoConAhorro ? "tu ahorro" : "tu caja";
            int monto = _montoPlazo;
            int dias = _diasPlazo;
            bool conAhorro = _pagarPlazoConAhorro;

            AbrirConfirmacion(
                $"Vas a guardar {ChileanCurrency.Format(monto)} desde {origen} por {dias} días trabajados. Al vencer recibes {ChileanCurrency.Format((int)sim.total)}. Si lo rompes antes, vuelve solo tu monto sin ganancia.",
                () =>
                {
                    if (DepositoPlazo.Abrir(monto, dias, conAhorro, out string msg))
                    {
                        CasinoUICommon.TocarMoneda();
                        MostrarAviso(msg, false);
                    }
                    else
                    {
                        CasinoUICommon.TocarSonido(0.6f);
                        MostrarAviso(msg, true);
                    }
                });
        }

        private void SolicitarRomperPlazo(int indice)
        {
            if (_procesandoAccion || (_panelConfirmar != null && _panelConfirmar.activeSelf)) return;
            var lista = DepositoPlazo.Depositos;
            if (indice < 0 || indice >= lista.Count) return;

            var d = lista[indice];
            AbrirConfirmacion(
                $"Si rompes este ahorro a plazo antes de tiempo, recibes tus {ChileanCurrency.Format(d.monto)} en tu ahorro sin los {ChileanCurrency.Format(d.interes)} de ganancia.",
                () =>
                {
                    if (DepositoPlazo.Romper(indice, out string msg))
                    {
                        CasinoUICommon.TocarSonido(0.9f);
                        MostrarAviso(msg, false);
                    }
                    else
                    {
                        CasinoUICommon.TocarSonido(0.6f);
                        MostrarAviso(msg, true);
                    }
                });
        }

        private void SolicitarPedirPrestamo()
        {
            if (_procesandoAccion || (_panelConfirmar != null && _panelConfirmar.activeSelf)) return;

            if (!PrestamoSucursal.PuedePedir(_montoPrestamo, _cuotasPrestamo, out string motivo))
            {
                MostrarAviso(motivo, true);
                CasinoUICommon.TocarSonido(0.6f);
                return;
            }

            var sim = PrestamoSucursal.Simular(_montoPrestamo, _cuotasPrestamo);
            int monto = _montoPrestamo;
            int cuotas = _cuotasPrestamo;

            AbrirConfirmacion(
                $"Recibes {ChileanCurrency.Format(monto)} en tu caja. Pagas {cuotas} cuotas de {ChileanCurrency.Format((int)sim.cuota)} por día trabajado (comisión total {ChileanCurrency.Format((int)sim.comision)}). Si te atrasas, sube 3 % esa cuota.",
                () =>
                {
                    if (PrestamoSucursal.Pedir(monto, cuotas, out string msg))
                    {
                        CasinoUICommon.TocarMoneda();
                        MostrarAviso(msg, false);
                    }
                    else
                    {
                        CasinoUICommon.TocarSonido(0.6f);
                        MostrarAviso(msg, true);
                    }
                });
        }

        private void SolicitarPagarAtraso()
        {
            if (_procesandoAccion || (_panelConfirmar != null && _panelConfirmar.activeSelf)) return;
            int monto = PrestamoSucursal.MontoAtraso(0);
            if (monto <= 0) return;

            bool debito = _pagarPrestamoConDebito;
            string origen = debito ? "tu ahorro (débito)" : "tu caja";

            AbrirConfirmacion(
                $"Vas a pagar {ChileanCurrency.Format(monto)} de cuotas atrasadas y recargos desde {origen}.",
                () =>
                {
                    if (PrestamoSucursal.PagarAtraso(0, debito))
                    {
                        CasinoUICommon.TocarMoneda();
                        MostrarAviso($"Pagaste {ChileanCurrency.Format(monto)} de atraso.", false);
                    }
                    else
                    {
                        CasinoUICommon.TocarSonido(0.6f);
                        MostrarAviso(debito ? "No te alcanza en tu ahorro." : "No te alcanza en la caja.", true);
                    }
                });
        }

        private void SolicitarPagarTodo()
        {
            if (_procesandoAccion || (_panelConfirmar != null && _panelConfirmar.activeSelf)) return;
            int monto = PrestamoSucursal.MontoPagarTodo(0);
            if (monto <= 0) return;

            bool debito = _pagarPrestamoConDebito;
            string origen = debito ? "tu ahorro (débito)" : "tu caja";

            AbrirConfirmacion(
                $"Vas a pagar {ChileanCurrency.Format(monto)} desde {origen} para cerrar el préstamo. Se perdona la comisión de las cuotas futuras.",
                () =>
                {
                    if (PrestamoSucursal.PagarTodo(0, debito))
                    {
                        CasinoUICommon.TocarMoneda();
                        MostrarAviso($"Pagaste {ChileanCurrency.Format(monto)} y cerraste tu préstamo.", false);
                    }
                    else
                    {
                        CasinoUICommon.TocarSonido(0.6f);
                        MostrarAviso(debito ? "No te alcanza en tu ahorro." : "No te alcanza en la caja.", true);
                    }
                });
        }

        private void AbrirConfirmacion(string texto, Action accion)
        {
            _accionConfirmar = accion;
            if (_txtConfirmar != null) _txtConfirmar.text = texto;
            if (_panelConfirmar != null)
            {
                _panelConfirmar.SetActive(true);
                _panelConfirmar.transform.SetAsLastSibling();
            }
            if (_btnConfirmarSi != null && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(_btnConfirmarSi.gameObject);
            CasinoUICommon.TocarSonido(1f);
        }

        private void ConfirmarOperacion()
        {
            if (_procesandoAccion || _accionConfirmar == null) return;
            _procesandoAccion = true;
            Action ejecutar = _accionConfirmar;
            _accionConfirmar = null;
            if (_panelConfirmar != null) _panelConfirmar.SetActive(false);

            try
            {
                ejecutar.Invoke();
            }
            finally
            {
                _procesandoAccion = false;
                Refrescar();
                SeleccionarPorDefecto();
            }
        }

        private void CancelarConfirmacion()
        {
            _accionConfirmar = null;
            if (_panelConfirmar != null) _panelConfirmar.SetActive(false);
            SeleccionarPorDefecto();
        }

        private void AlTocarAfuera()
        {
            if (_panelConfirmar != null && _panelConfirmar.activeSelf)
                CancelarConfirmacion();
            else
                Cerrar();
        }

        private void MostrarAviso(string mensaje, bool esError)
        {
            if (_txtAviso == null) return;
            _txtAviso.text = mensaje ?? string.Empty;
            _txtAviso.color = esError ? RojoAviso : VerdeOk;
        }

        private void SeleccionarPorDefecto()
        {
            if (EventSystem.current == null) return;
            GameObject target = _pestaniaActual == Pestania.AhorroPlazo
                ? (_btnAbrirPlazo != null ? _btnAbrirPlazo.gameObject : null)
                : (_btnPedirPrestamo != null ? _btnPedirPrestamo.gameObject : null);
            if (target != null && target.activeInHierarchy)
                EventSystem.current.SetSelectedGameObject(target);
        }

        private void Update()
        {
            if (_cerrando) return;

            GameObject modalActivo = (_panelConfirmar != null && _panelConfirmar.activeSelf) ? _panelConfirmar : _panelPrincipal;
            UIInputFocusGuard.EnsureModalSelection(modalActivo);
            UIInputFocusGuard.HandleDpadNavigation(modalActivo);

            if (!PauseMenuUI.IsPaused && !EscapeRouter.WasConsumedThisFrame && EscapeRouter.IsBackOrEscapePressedThisFrame())
            {
                EscapeRouter.ConsumeEscape();
                if (_panelConfirmar != null && _panelConfirmar.activeSelf)
                    CancelarConfirmacion();
                else
                    Cerrar();
                return;
            }

#if ENABLE_INPUT_SYSTEM
            var pad = Gamepad.current;
            if (pad != null && pad.buttonEast.wasPressedThisFrame)
            {
                if (_panelConfirmar != null && _panelConfirmar.activeSelf)
                    CancelarConfirmacion();
                else
                    Cerrar();
            }
#endif
        }

        public void Cerrar()
        {
            if (_cerrando) return;
            _cerrando = true;
            EscapeRouter.Unregister(this);
            if (Activa == this) Activa = null;
            if (_canvas != null) CasinoUICommon.Quitar(_canvas.gameObject);
            else CasinoUICommon.Quitar(gameObject);
        }

        private void OnDestroy()
        {
            if (Activa == this) Activa = null;
            EscapeRouter.Unregister(this);
        }

        private static Button CrearBotonNav(string nombre, Transform padre, string texto, string estilo, Vector2 pos, Vector2 tam, UnityEngine.Events.UnityAction onClick)
        {
            var btn = Junta3UI.Boton(nombre, padre, texto, estilo, pos, tam, onClick);
            btn.navigation = new Navigation { mode = Navigation.Mode.Automatic };
            var txt = btn.GetComponentInChildren<Text>();
            if (txt != null) AsegurarTextoMinimo(txt);
            return btn;
        }

        private static void ColorearBoton(Button btn, Color color)
        {
            if (btn == null) return;
            var img = btn.GetComponent<Image>();
            if (img != null) img.color = color;
        }

        private static Text AsegurarTextoMinimo(Text txt)
        {
            if (txt == null) return null;
            if (txt.fontSize < 14) txt.fontSize = 14;
            txt.resizeTextMinSize = Math.Max(14, txt.resizeTextMinSize);
            return txt;
        }
    }
}
