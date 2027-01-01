using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Network.Transport;
using VillaDelChef.Progression;
using VillaDelChef.Social;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Ventana de transferencia de plata entre amigos, dentro del Banco Patito.
    /// Se entra con el botón del banco y reutiliza sus tarjetas, campos y botones.
    /// Sin servidor muestra un aviso y el resto del juego sigue sin internet.
    /// El envío se confirma en dos pasos; si se corta la conexión, la intención
    /// queda guardada con su client_id para reintentar sin descontar dos veces.
    /// </summary>
    public sealed partial class PhoneUIController
    {
        private long _transferenciaDestinoId;
        private string _transferenciaDestinoNombre = "";
        private int _transferenciaMonto;
        private string _transferenciaClientId = "";
        private bool _transferenciaConfirmando;
        private bool _transferenciaEnviando;
        private bool _transferenciaCargando;
        private bool _transferenciaDatosCargados;
        private bool _transferenciaFalloCarga;

        public void ShowTransferencias()
        {
            if (screenContent == null) EnsureUIBuilt();
            BeginScreen(View.Banco, "TRANSFERIR PLATA");

            int caja = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int nivel = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : 1;

            RectTransform header = AddCard("TransferenciasTitulo", 150, BankBg);
            VerticalLayoutGroup hvlg = header.gameObject.AddComponent<VerticalLayoutGroup>();
            hvlg.childAlignment = TextAnchor.MiddleLeft;
            hvlg.childControlWidth = hvlg.childControlHeight = hvlg.childForceExpandWidth = true;
            hvlg.childForceExpandHeight = false;
            hvlg.spacing = 2;
            hvlg.padding = new RectOffset(24, 24, 10, 10);
            AddLabel(header, "Plata en tu caja", 16, TextAnchor.MiddleLeft, BankText, false, 24);
            AddLabel(header, ChileanCurrency.Format(caja), 28, TextAnchor.MiddleLeft, BankTitle, true, 40);
            AddLabel(header, $"Mínimo {ChileanCurrency.Format(SocialClient.TransferenciaMinima)} · Máximo {ChileanCurrency.Format(SocialClient.TransferenciaMaxima)} por envío", 16, TextAnchor.MiddleLeft, BankText, false, 24);
            AddLabel(header, $"Hasta {ChileanCurrency.Format(SocialClient.TransferenciaMaximaDia)} por día. Quédate con {ChileanCurrency.Format(SocialClient.TransferenciaSaldoMinimo)}.", 16, TextAnchor.MiddleLeft, BankText, false, 24);

            if (!SocialClient.HayServidorDisponible)
            {
                RectTransform offCard = AddCard("TransferenciasOffline", 110, CardBgLight);
                CrearColumnaTarjeta(offCard, 22, 16, 6);
                AjustarTarjetaAlContenido(offCard, 110f);
                AddLabel(offCard, "Transferir necesita conexión con el servidor. Puedes seguir jugando sin internet con normalidad.", 16, TextAnchor.MiddleLeft, DarkText, false, 52);
                CreateButton("Volver al banco", SageLight, ShowBank, 48);
                FinishExpansionsScreen();
                return;
            }

            SuscribirEventosSociales();
            SocialClient cliente = SocialClient.Instance;
            cliente.Conectar();
            // Tras un fallo se espera al botón de reintentar: recargar solo dejaba la pantalla transparente.
            if (!_transferenciaDatosCargados && !_transferenciaCargando && !_transferenciaFalloCarga)
                _ = RefrescarTransferenciasUIAsync();

            ConstruirEnvioSinConfirmar(cliente);

            if (nivel < SocialClient.TransferenciaNivelMinimo)
            {
                AddInfoText($"Desde el nivel {SocialClient.TransferenciaNivelMinimo} puedes transferir plata a un amigo.", 72);
            }
            else
            {
                ConstruirSelectorDestino(cliente);
                ConstruirMontoTransferencia(cliente, caja, nivel);
            }

            ConstruirHistorialTransferencias(cliente);
            CreateButton("Volver al banco", SageLight, ShowBank, 48);
            FinishExpansionsScreen();
        }

        private bool EstaEnTransferencias() =>
            currentView == View.Banco && screenContent != null && screenContent.Find("TransferenciasTitulo") != null;

        private async Task RefrescarTransferenciasUIAsync()
        {
            if (_transferenciaCargando) return;
            _transferenciaCargando = true;
            // Sin servidor todo responde al instante: se espera un cuadro para no dibujar la pantalla dos veces.
            await Task.Yield();
            if (this == null) return;
            SocialClient cliente = SocialClient.Instance;
            if (cliente.MiPerfil == null) await cliente.CargarPerfilAsync();
            var res = await cliente.CargarTransferenciasAsync();
            _transferenciaCargando = false;
            _transferenciaDatosCargados = res.Ok;
            _transferenciaFalloCarga = !res.Ok;
            if (res.Ok && !_socialDatosCargados && !_socialCargandoAmigos)
                await RefrescarAmigosAsync();
            if (this == null) return;
            if (EstaEnTransferencias()) ShowTransferencias();
        }

        private void ConstruirEnvioSinConfirmar(SocialClient cliente)
        {
            if (!cliente.LeerIntencionTransferencia(out string clientId, out long destinoId, out int monto)) return;

            string nombre = "ese amigo";
            SocialProfile amigo = cliente.Amigos.Find(a => a != null && a.user_id == destinoId);
            if (amigo != null && !string.IsNullOrWhiteSpace(amigo.name)) nombre = amigo.name;

            RectTransform card = AddCard("TransferenciaPendiente", 150, new Color(1f, 0.94f, 0.86f, 1f));
            CrearColumnaTarjeta(card, 22, 16, 6);
            AjustarTarjetaAlContenido(card, 150f);
            AddLabel(card, "Envío sin confirmar", 16, TextAnchor.MiddleLeft, DarkText, true, 24);
            AddUserLabel(card, $"Quedan por enviar {ChileanCurrency.Format(monto)} a {nombre}.", 16, TextAnchor.MiddleLeft, DarkText, false, 24);
            RectTransform fila = CrearFilaEnPadre(card, "TransferenciaReintentoFila", 46);
            CreateSmallPillButton(fila, _transferenciaEnviando ? "ENVIANDO..." : "REINTENTAR ENVÍO",
                () => { if (!_transferenciaEnviando) _ = ReintentarEnvioPendienteAsync(clientId, destinoId, monto); },
                EmeraldGreen, 44f);
        }

        private void ConstruirSelectorDestino(SocialClient cliente)
        {
            AddLabel(AddCard("DestinoTitulo", 36, Color.clear), "ELIGE UN AMIGO", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 32);

            if (cliente.Amigos.Count == 0)
            {
                AddInfoText(_transferenciaCargando || _socialCargandoAmigos
                    ? "Cargando tus amigos..."
                    : "Todavía no tienes amigos aceptados. Agrega uno en Multijugador.", 72);
                return;
            }

            var ordenados = new List<SocialProfile>(cliente.Amigos);
            ordenados.Sort((a, b) => string.Compare(
                a != null ? a.name : "", b != null ? b.name : "", StringComparison.CurrentCultureIgnoreCase));
            for (int i = 0; i < ordenados.Count; i++)
            {
                SocialProfile amigo = ordenados[i];
                if (amigo == null || amigo.user_id <= 0) continue;
                long destinoId = amigo.user_id;
                string nombre = string.IsNullOrWhiteSpace(amigo.name) ? "Chef" : amigo.name;
                bool elegido = destinoId == _transferenciaDestinoId;

                RectTransform card = AddCard("Destino_" + destinoId, 76, CardBgLight);
                HorizontalLayoutGroup hlg = card.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = true;
                hlg.spacing = 10;
                hlg.padding = new RectOffset(14, 14, 10, 10);
                AjustarTarjetaAlContenido(card, 76f);

                Text nameTxt = AddUserLabel(card, nombre, 17, TextAnchor.MiddleLeft, DarkText, true, 28);
                ObtenerOLayoutElement(nameTxt.gameObject).flexibleWidth = 1f;
                CreateSmallPillButton(card, elegido ? "ELEGIDO" : "ELEGIR", () =>
                {
                    if (_transferenciaDestinoId == destinoId) return;
                    _transferenciaDestinoId = destinoId;
                    _transferenciaDestinoNombre = nombre;
                    _transferenciaConfirmando = false;
                    // Un envío nuevo lleva un identificador nuevo del teléfono.
                    _transferenciaClientId = "";
                    ShowTransferencias();
                }, elegido ? EmeraldGreen : SageLight, 44f, elegido);
            }

            RectTransform fila = CrearFilaSocial("TransferenciaActualizarFila", 46);
            CreateSmallPillButton(fila, "ACTUALIZAR", () =>
            {
                _transferenciaDatosCargados = false;
                _transferenciaFalloCarga = false;
                EsperaServidor.Forzar();
                ShowTransferencias();
            }, WarmAmber, 44f);
        }

        private void ConstruirMontoTransferencia(SocialClient cliente, int caja, int nivel)
        {
            RectTransform card = AddCard("TransferenciaMontoCard", 132, new Color(0.13f, 0.34f, 0.26f, 1f));
            VerticalLayoutGroup vlg = card.gameObject.AddComponent<VerticalLayoutGroup>();
            vlg.childAlignment = TextAnchor.MiddleLeft;
            vlg.childControlWidth = vlg.childControlHeight = vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;
            vlg.spacing = 4;
            vlg.padding = new RectOffset(24, 24, 10, 14);
            AddLabel(card, "¿Cuánto quieres enviar?", 16, TextAnchor.MiddleLeft, BankTitle, true, 24);
            string destinoTxt = _transferenciaDestinoId > 0
                ? "Para: " + _transferenciaDestinoNombre
                : "Elige primero un amigo arriba.";
            AddUserLabel(card, destinoTxt, 16, TextAnchor.MiddleLeft, BankText, false, 24);
            AddLabel(card, _transferenciaMonto > 0
                ? $"Te quedarían {ChileanCurrency.Format(caja - _transferenciaMonto)}."
                : $"Debes quedarte con al menos {ChileanCurrency.Format(SocialClient.TransferenciaSaldoMinimo)}.", 16, TextAnchor.MiddleLeft, BankText, false, 24);
            AddLabel(card, "La plata del juego no se compra con dinero real.", 16, TextAnchor.MiddleLeft, BankText, false, 24);

            RectTransform row = AddCard("TransferenciaMontoFila", 56, Color.clear);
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
            if (_transferenciaMonto > 0) input.text = _transferenciaMonto.ToString();
            input.onValueChanged.AddListener(t =>
            {
                int nuevo = int.TryParse(t, out int n) && n > 0 ? n : 0;
                if (nuevo != _transferenciaMonto)
                {
                    _transferenciaMonto = nuevo;
                    _transferenciaClientId = "";
                    _transferenciaConfirmando = false;
                }
            });

            RectTransform quick = SavingsRow("TransferenciaQuick", 46);
            foreach (int step in new[] { 1000, 5000, 10000 })
            {
                int add = step;
                CreateSmallPillButton(quick, "+" + ChileanCurrency.Format(add),
                    () => input.text = (_transferenciaMonto + add).ToString(), WarmAmber, 42f, true, true);
            }
            CreateSmallPillButton(quick, "BORRAR", () => input.text = "", WarmAmber, 42f, true, true);

            if (_transferenciaConfirmando && _transferenciaDestinoId > 0 && _transferenciaMonto > 0)
                ConstruirConfirmacionTransferencia(caja);
            else
                CreateButton(_transferenciaEnviando ? "ENVIANDO..." : "REVISAR ENVÍO", EmeraldGreen, () => RevisarEnvioTransferencia(cliente, caja, nivel), 52);
        }

        private void ConstruirConfirmacionTransferencia(int caja)
        {
            RectTransform card = AddCard("TransferenciaResumen", 110, ScreenCreamColor);
            CrearColumnaTarjeta(card, 22, 16, 6);
            AjustarTarjetaAlContenido(card, 110f);
            AddUserLabel(card, $"Enviarás {ChileanCurrency.Format(_transferenciaMonto)} a {_transferenciaDestinoNombre}.", 17, TextAnchor.MiddleLeft, DarkText, true, 26);
            AddLabel(card, $"Te quedarán {ChileanCurrency.Format(caja - _transferenciaMonto)} en tu caja.", 16, TextAnchor.MiddleLeft, DarkText, false, 24);
            AddLabel(card, "Si se corta la conexión podrás reintentar sin pagar dos veces.", 16, TextAnchor.MiddleLeft, MutedText, false, 24);

            CreateButton(_transferenciaEnviando ? "ENVIANDO..." : "CONFIRMAR ENVÍO", EmeraldGreen,
                () => { if (!_transferenciaEnviando) _ = ConfirmarEnvioTransferenciaAsync(); }, 52);
            CreateButton("Volver a revisar", SageLight, () =>
            {
                _transferenciaConfirmando = false;
                ShowTransferencias();
            }, 48);
        }

        private void RevisarEnvioTransferencia(SocialClient cliente, int caja, int nivel)
        {
            if (_transferenciaEnviando) return;
            if (_transferenciaDestinoId <= 0)
            {
                SetStatus("Elige un amigo primero.");
                return;
            }
            string error = SocialClient.ValidarEnvioLocal(nivel, caja, _transferenciaMonto, EnviadoHoyTransferencias(cliente));
            if (!string.IsNullOrEmpty(error))
            {
                SetStatus(error);
                return;
            }
            _transferenciaConfirmando = true;
            ShowTransferencias();
        }

        private async Task ConfirmarEnvioTransferenciaAsync()
        {
            if (_transferenciaEnviando || _transferenciaDestinoId <= 0 || _transferenciaMonto <= 0) return;
            SocialClient cliente = SocialClient.Instance;
            if (cliente.LeerIntencionTransferencia(out _, out _, out _))
            {
                _transferenciaConfirmando = false;
                SetStatus("Tienes un envío pendiente por confirmar. Reintenta o descarta el anterior primero.");
                ShowTransferencias();
                return;
            }
            // El monto pudo cambiar al escribir: se revalida antes de confirmar.
            int caja = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            int nivel = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : 1;
            string error = SocialClient.ValidarEnvioLocal(nivel, caja, _transferenciaMonto, EnviadoHoyTransferencias(cliente));
            if (!string.IsNullOrEmpty(error))
            {
                _transferenciaConfirmando = false;
                SetStatus(error);
                ShowTransferencias();
                return;
            }
            if (string.IsNullOrEmpty(_transferenciaClientId))
                _transferenciaClientId = Guid.NewGuid().ToString("N");
            cliente.GuardarIntencionTransferencia(_transferenciaClientId, _transferenciaDestinoId, _transferenciaMonto);
            await EnviarConIntencionAsync(cliente, _transferenciaClientId, _transferenciaDestinoId, _transferenciaMonto);
        }

        private async Task ReintentarEnvioPendienteAsync(string clientId, long destinoId, int monto)
        {
            if (_transferenciaEnviando) return;
            SocialClient cliente = SocialClient.Instance;
            await EnviarConIntencionAsync(cliente, clientId, destinoId, monto);
        }

        private async Task EnviarConIntencionAsync(SocialClient cliente, string clientId, long destinoId, int monto)
        {
            _transferenciaEnviando = true;
            SetStatus("Enviando transferencia...");
            var res = await cliente.EnviarTransferenciaAsync(destinoId, monto, clientId);
            if (this == null) return;
            _transferenciaEnviando = false;

            if (res.Ok && res.Data != null)
            {
                if (_transferenciaClientId == clientId) _transferenciaClientId = "";
                if (monto == _transferenciaMonto) _transferenciaMonto = 0;
                _transferenciaConfirmando = false;
                _transferenciaDatosCargados = true;
                _transferenciaFalloCarga = false;
                SetStatus("Transferencia enviada.");
                ShowTransferencias();
                return;
            }

            bool ambiguo = res.StatusCode == 0 || res.StatusCode >= 500 ||
                res.ErrorCode == "sin_conexion" || res.ErrorCode == "red" || res.ErrorCode == "sin_servidor";
            if (!ambiguo)
            {
                if (_transferenciaClientId == clientId) _transferenciaClientId = "";
                _transferenciaConfirmando = false;
            }
            SetStatus(ambiguo
                ? "No se pudo confirmar. Pulsa REINTENTAR ENVÍO: no se descontará dos veces."
                : !string.IsNullOrEmpty(res.ErrorDetail) ? res.ErrorDetail : "No se pudo enviar la plata.");
            if (EstaEnTransferencias()) ShowTransferencias();
        }

        private int EnviadoHoyTransferencias(SocialClient cliente)
        {
            long miId = cliente.MiPerfil != null ? cliente.MiPerfil.user_id : 0;
            if (miId <= 0) return 0;
            int total = 0;
            DateTime today = DateTime.UtcNow.Date;
            for (int i = 0; i < cliente.Transferencias.Count; i++)
            {
                SocialTransferencia t = cliente.Transferencias[i];
                if (t == null || t.from_user_id != miId) continue;
                if (DateTimeOffset.TryParse(t.created_at, CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out DateTimeOffset creada)
                    && creada.UtcDateTime.Date == today)
                    total += t.amount;
            }
            return total;
        }

        private void ConstruirHistorialTransferencias(SocialClient cliente)
        {
            AddLabel(AddCard("TransferenciasHistorialTitulo", 36, Color.clear), "HISTORIAL", 16, TextAnchor.MiddleLeft, GoldenTitle, true, 32);

            if (_transferenciaFalloCarga && cliente.Transferencias.Count == 0)
            {
                AddInfoText(EsperaServidor.Mensaje + ".", 64);
                CreateButton("REINTENTAR", WarmAmber, () =>
                {
                    _transferenciaDatosCargados = false;
                    _transferenciaFalloCarga = false;
                    EsperaServidor.Forzar();
                    ShowTransferencias();
                }, 48);
                return;
            }

            if (cliente.Transferencias.Count == 0)
            {
                AddInfoText(_transferenciaDatosCargados ? "Todavía no tienes transferencias." : "Cargando tu historial...", 64);
                return;
            }

            long miId = cliente.MiPerfil != null ? cliente.MiPerfil.user_id : 0;
            for (int i = 0; i < cliente.Transferencias.Count; i++)
            {
                SocialTransferencia t = cliente.Transferencias[i];
                if (t == null) continue;
                bool enviada = miId > 0 && t.from_user_id == miId;
                string otro = enviada ? t.to_name : t.from_name;
                if (string.IsNullOrWhiteSpace(otro)) otro = "un amigo";
                string accion = t.estado == "devuelta"
                    ? (enviada ? "Devuelta a " : "Devuelta de ")
                    : enviada ? "Enviada a " : "Recibida de ";
                string estadoTxt = t.estado == "recibida" ? "Recibida"
                    : t.estado == "devuelta" ? "Devuelta" : "Pendiente";
                bool suma = !enviada || t.estado == "devuelta";

                RectTransform row = AddCard("TransferenciaHist_" + t.id, 68, new Color(1f, 0.975f, 0.93f, 1f));
                HorizontalLayoutGroup hlg = row.gameObject.AddComponent<HorizontalLayoutGroup>();
                hlg.childAlignment = TextAnchor.MiddleLeft;
                hlg.childControlWidth = hlg.childControlHeight = true;
                hlg.childForceExpandWidth = false;
                hlg.childForceExpandHeight = true;
                hlg.spacing = 8;
                hlg.padding = new RectOffset(24, 24, 6, 6);
                Text label = AddUserLabel(row, accion + otro + " · " + estadoTxt, 16, TextAnchor.MiddleLeft, DarkText, false, 30);
                ObtenerOLayoutElement(label.gameObject).flexibleWidth = 1f;
                AddLabel(row, (suma ? "+" : "−") + ChileanCurrency.Format(t.amount), 16, TextAnchor.MiddleRight,
                    suma ? new Color(0.13f, 0.42f, 0.18f, 1f) : MutedText, true, 30);
            }
        }
    }
}
