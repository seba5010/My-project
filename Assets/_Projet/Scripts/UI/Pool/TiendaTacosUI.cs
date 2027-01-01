using System;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Pool;
using VillaDelChef.UI.Casino;
using VillaDelChef.UI.Multiplayer;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VillaDelChef.UI.Pool
{
    /// <summary>
    /// Tienda de tacos propios en Tienda El Cachivache (San Martín 472).
    /// Misma estética que las pantallas del casino (CasinoUICommon).
    /// Tres tacos con la misma física; solo cambian el dibujo y ahorran el arriendo diario ($5.000).
    /// </summary>
    public sealed class TiendaTacosUI : MonoBehaviour
    {
        public static TiendaTacosUI Activa { get; private set; }
        public static bool Abierta => Activa != null;

        private Canvas _canvas;
        private RectTransform _safeRoot;
        private Text _txtSaldo;
        private Text _txtAviso;

        private readonly Text[] _txtEstadoTaco = new Text[3];
        private readonly Button[] _btnsAccion = new Button[3];
        private readonly Text[] _txtBtnAccion = new Text[3];

        private GameObject _panelConfirmar;
        private Text _txtConfirmar;
        private string _tacoPendienteId;
        private bool _cerrando;

        public static TiendaTacosUI Abrir()
        {
            if (Activa != null) return Activa;
            var ui = new GameObject("TiendaTacosUI_Root").AddComponent<TiendaTacosUI>();
            Activa = ui;
            ui.Inicializar();
            return ui;
        }

        private void Inicializar()
        {
            ConstruirUI();
            Refrescar();
            EscapeRouter.Register(this, Cerrar);
        }

        private void ConstruirUI()
        {
            _canvas = CasinoUICommon.CrearCanvasCasino("TiendaTacos_Canvas", out _safeRoot);
            transform.SetParent(_canvas.transform, false);

            var bloqueador = new GameObject("Bloqueador", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bloqueador.transform.SetParent(_safeRoot, false);
            Junta3UI.Estirar(bloqueador.rectTransform);
            bloqueador.color = new Color(0.06f, 0.04f, 0.03f, 0.85f);
            bloqueador.raycastTarget = true;

            var panel = PoolUI.CrearPanelCrema("PanelTiendaTacos", _safeRoot, new Vector2(1140f, 820f));
            panel.raycastTarget = true;

            Junta3UI.Texto("TituloTienda", panel.rectTransform, "TACOS DE POOL — EL CACHIVACHE", 38, UIDesignTheme.ColorTextDark, new Vector2(0f, 345f), new Vector2(960f, 56f));
            Junta3UI.Texto("NotaIguales", panel.rectTransform,
                "Los tres juegan igual: solo cambia el dibujo y te ahorran el arriendo de $5.000 por día.",
                22, UIDesignTheme.ColorWoodBase, new Vector2(0f, 290f), new Vector2(1020f, 44f));

            _txtSaldo = Junta3UI.Texto("SaldoJugador", panel.rectTransform, "", 24, UIDesignTheme.ColorTextDark, new Vector2(0f, 240f), new Vector2(700f, 36f));

            var catalogo = PoolCuenta.CatalogoTacos;
            for (int i = 0; i < catalogo.Length; i++)
            {
                int idx = i;
                var info = catalogo[i];
                float y = 115f - i * 155f;

                var fila = CasinoUICommon.CrearMarco("FilaTaco_" + info.Id, panel.rectTransform, "UI/Casino/caja_madera_9slice",
                    "UI/Panels/ui_wood_panel_9slice", UIDesignTheme.ColorWoodBase, new Vector2(0f, y), new Vector2(1020f, 136f));

                var spTaco = CasinoUICommon.CargarOpcional("UI/Pool/" + info.Id)
                             ?? CasinoUICommon.CargarOpcional("UI/Pool/" + PoolCuenta.TacoArrendadoId);
                var imgTaco = Junta3UI.Imagen("Dibujo_" + info.Id, fila.rectTransform, spTaco, Color.white, new Vector2(-240f, -20f), new Vector2(440f, 18f));
                imgTaco.preserveAspect = true;
                imgTaco.enabled = spTaco != null;

                var txtNombre = Junta3UI.Texto("Nombre_" + info.Id, fila.rectTransform,
                    $"{info.Nombre} — {ChileanCurrency.Format(info.Precio)}", 26, UIDesignTheme.ColorTextLight,
                    new Vector2(-210f, 28f), new Vector2(520f, 40f));
                txtNombre.alignment = TextAnchor.MiddleLeft;

                _txtEstadoTaco[i] = Junta3UI.Texto("Estado_" + info.Id, fila.rectTransform, "", 20, new Color(1f, 0.88f, 0.55f),
                    new Vector2(170f, 26f), new Vector2(260f, 36f));

                _btnsAccion[i] = Junta3UI.Boton("Btn_" + info.Id, fila.rectTransform, "COMPRAR", "success",
                    new Vector2(360f, -4f), new Vector2(230f, 68f), () => AlPulsarTaco(idx));
                _txtBtnAccion[i] = _btnsAccion[i].GetComponentInChildren<Text>();
            }

            _txtAviso = Junta3UI.Texto("AvisoTienda", panel.rectTransform, "", 22, UIDesignTheme.ColorDanger, new Vector2(0f, -330f), new Vector2(960f, 40f));

            ConstruirPanelConfirmar();
            CasinoUICommon.CrearBotonCerrar(_safeRoot, Cerrar);
        }

        private void ConstruirPanelConfirmar()
        {
            var p = PoolUI.CrearPanelCrema("PanelConfirmarTaco", _safeRoot, new Vector2(680f, 340f));
            p.raycastTarget = true;
            _panelConfirmar = p.gameObject;
            _panelConfirmar.SetActive(false);

            Junta3UI.Texto("TituloConf", p.rectTransform, "CONFIRMAR COMPRA", 34, UIDesignTheme.ColorTextDark, new Vector2(0f, 95f), new Vector2(600f, 48f));
            _txtConfirmar = Junta3UI.Texto("MsgConf", p.rectTransform, "", 24, UIDesignTheme.ColorWoodBase, new Vector2(0f, 15f), new Vector2(580f, 80f));
            _txtConfirmar.horizontalOverflow = HorizontalWrapMode.Wrap;

            Junta3UI.Boton("BtnSiComprar", p.rectTransform, "CONFIRMAR", "success", new Vector2(-145f, -95f), new Vector2(240f, 68f), ConfirmarCompra);
            Junta3UI.Boton("BtnNoComprar", p.rectTransform, "CANCELAR", "danger", new Vector2(145f, -95f), new Vector2(240f, 68f), CancelarConfirmacion);
        }

        public void Refrescar()
        {
            var cuenta = PoolCuenta.Actual;
            string activo = cuenta.TacoActivoId();

            if (_txtSaldo != null)
            {
                int coins = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
                _txtSaldo.text = $"Tu plata: {ChileanCurrency.Format(coins)}";
            }

            var catalogo = PoolCuenta.CatalogoTacos;
            for (int i = 0; i < catalogo.Length; i++)
            {
                var info = catalogo[i];
                bool comprado = cuenta.TieneTaco(info.Id);
                bool enUso = string.Equals(activo, info.Id, StringComparison.OrdinalIgnoreCase);

                if (_txtEstadoTaco[i] != null)
                    _txtEstadoTaco[i].text = enUso ? "En uso" : (comprado ? "Comprado" : "Disponible");

                if (_txtBtnAccion[i] != null)
                    _txtBtnAccion[i].text = enUso ? "EN USO" : (comprado ? "ELEGIR" : "COMPRAR");

                if (_btnsAccion[i] != null)
                    _btnsAccion[i].interactable = !enUso;
            }
        }

        public void AlPulsarTaco(int indice)
        {
            var catalogo = PoolCuenta.CatalogoTacos;
            if (indice < 0 || indice >= catalogo.Length) return;

            var info = catalogo[indice];
            var cuenta = PoolCuenta.Actual;

            if (cuenta.TieneTaco(info.Id))
            {
                cuenta.ElegirTaco(info.Id);
                if (_txtAviso != null) _txtAviso.text = $"Elegiste {info.Nombre}.";
                CasinoUICommon.TocarSonido(1.1f);
                Refrescar();
                return;
            }

            _tacoPendienteId = info.Id;
            if (_txtConfirmar != null)
                _txtConfirmar.text = $"¿Comprar {info.Nombre} por {ChileanCurrency.Format(info.Precio)}?";
            if (_panelConfirmar != null)
                _panelConfirmar.SetActive(true);
            CasinoUICommon.TocarSonido(1f);
        }

        public void ConfirmarCompra()
        {
            if (_panelConfirmar != null) _panelConfirmar.SetActive(false);
            if (string.IsNullOrEmpty(_tacoPendienteId)) return;

            string id = _tacoPendienteId;
            _tacoPendienteId = null;

            bool ok = PoolCuenta.Actual.ComprarTaco(id, EconomyManager.Instance, out string error);
            if (!ok)
            {
                if (_txtAviso != null) _txtAviso.text = error;
                CasinoUICommon.TocarSonido(0.6f);
                return;
            }

            CasinoUICommon.TocarMoneda();
            if (PoolCuenta.TryObtenerInfoTaco(id, out var info) && _txtAviso != null)
                _txtAviso.text = $"¡Compraste {info.Nombre}!";
            Refrescar();
        }

        private void CancelarConfirmacion()
        {
            _tacoPendienteId = null;
            if (_panelConfirmar != null) _panelConfirmar.SetActive(false);
        }

        private void Update()
        {
            if (_cerrando) return;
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
    }
}
