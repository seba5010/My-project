using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Save;

namespace VillaDelChef.Social
{
    /// <summary>
    /// Transferencias de plata del juego entre amigos (POST/GET transfers).
    /// El teléfono genera el client_id al confirmar y guarda la intención antes
    /// de enviar: si se corta la conexión, reintentar usa el mismo identificador
    /// y el servidor devuelve la misma transferencia, sin descontar dos veces.
    /// La plata aplicada en este equipo se marca en PlayerPrefs (sin tocar el
    /// formato del guardado) para no cobrar ni devolver dos veces.
    /// </summary>
    public sealed partial class SocialClient
    {
        public const int TransferenciaMinima = 1000;
        public const int TransferenciaMaxima = 50000;
        public const int TransferenciaMaximaDia = 100000;
        public const int TransferenciaSaldoMinimo = 10000;
        public const int TransferenciaNivelMinimo = 5;

        public const string ClaveIntencionTransferencia = "VDC_TransferenciaPendiente";
        public const string ClaveAplicadasTransferencias = "VDC_TransferenciasAplicadas";

        public event Action<SocialTransferencia> TransferenciaRecibida;

        public readonly List<SocialTransferencia> Transferencias = new List<SocialTransferencia>();

        private bool _sincronizandoTransferencias;

        /// <summary>Validación local previa; vacío si el envío se puede intentar.</summary>
        public static string ValidarEnvioLocal(int nivel, int caja, int monto, int enviadoHoy)
        {
            if (nivel < TransferenciaNivelMinimo) return "Necesitas nivel 5 para transferir.";
            if (monto < TransferenciaMinima) return "El mínimo es $1.000.";
            if (monto > TransferenciaMaxima) return "El máximo por envío es $50.000.";
            if (enviadoHoy + monto > TransferenciaMaximaDia) return "Hoy ya llegaste a $100.000.";
            if (caja - monto < TransferenciaSaldoMinimo) return "Debes quedarte con al menos $10.000.";
            return "";
        }

        public async Task<SocialHttpResult<SocialTransferencia>> EnviarTransferenciaAsync(long toUserId, int amount, string clientId)
        {
            int caja = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            var body = new SocialSendTransferBody
            {
                to_user_id = toUserId,
                amount = amount,
                client_id = clientId ?? "",
                balance = caja
            };
            var res = await EnviarHttpAsync<SocialTransferencia>("POST", "transfers", JsonUtility.ToJson(body));
            if (res.Ok && res.Data != null && res.Data.id > 0)
            {
                InsertarOActualizarTransferencia(res.Data);
                bool aplicado = AplicarDebitoEnvio(res.Data);
                // La intención solo se descarta cuando el descuento local quedó
                // aplicado (o ya estaba marcado); si no, se puede reintentar.
                if (aplicado || YaAplicoTransferencia(res.Data.client_id, "debito"))
                    LimpiarIntencionTransferencia(clientId);
            }
            else if (EsFalloDefinitivo(res) && !string.IsNullOrEmpty(clientId))
            {
                // El servidor rechazó el envío y no quedó ninguna transferencia:
                // la intención se descarta. Si el fallo es ambiguo (sin conexión),
                // la intención queda guardada para reintentar con el mismo id.
                LimpiarIntencionTransferencia(clientId);
            }
            return res;
        }

        public async Task<SocialHttpResult<SocialTransferenciasPage>> CargarTransferenciasAsync()
        {
            var res = await EnviarHttpAsync<SocialTransferenciasPage>("GET", "transfers", null);
            if (!res.Ok || res.Data == null) return res;

            Transferencias.Clear();
            if (res.Data.transfers != null) Transferencias.AddRange(res.Data.transfers);
            long miId = MiPerfil != null ? MiPerfil.user_id : 0;
            if (miId <= 0) return res;

            // Al conectarse: cobrar lo pendiente y devolver lo devuelto, una vez.
            var snapshot = new List<SocialTransferencia>(Transferencias);
            for (int i = 0; i < snapshot.Count; i++)
            {
                SocialTransferencia t = snapshot[i];
                if (t == null) continue;
                if (t.to_user_id == miId && t.estado == "pendiente")
                    await RecibirTransferenciaAsync(t.id);
                else if (t.to_user_id == miId && t.estado == "recibida" && YaAplicoTransferencia(t.client_id, "cobrando"))
                    AplicarCreditoRecepcion(t);   // se cobró desde este equipo y se cortó la respuesta
                else if (t.from_user_id == miId && t.estado != "devuelta"
                         && LeerIntencionTransferencia(out string pendiente, out _, out _) && pendiente == t.client_id)
                {
                    // El envío sí llegó al servidor, pero este equipo nunca supo: falta descontarlo.
                    if (AplicarDebitoEnvio(t) || YaAplicoTransferencia(t.client_id, "debito"))
                        LimpiarIntencionTransferencia(t.client_id);
                }
                else if (t.from_user_id == miId && t.estado == "devuelta")
                    AplicarDevolucion(t);
            }
            return res;
        }

        public async Task<SocialHttpResult<SocialTransferenciaCobro>> RecibirTransferenciaAsync(long transferId)
        {
            int caja = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            var body = new SocialReceiveTransferBody { balance = caja };
            SocialTransferencia fila = Transferencias.Find(x => x != null && x.id == transferId);
            if (fila != null) MarcarTransferenciaAplicada(fila.client_id, "cobrando");
            var res = await EnviarHttpAsync<SocialTransferenciaCobro>(
                "POST", $"transfers/{transferId}/receive", JsonUtility.ToJson(body));
            if (res.Ok && res.Data != null && res.Data.transfer != null)
            {
                InsertarOActualizarTransferencia(res.Data.transfer);
                if (res.Data.acreditado) AplicarCreditoRecepcion(res.Data.transfer);
            }
            return res;
        }

        public async Task SincronizarTransferenciasAsync()
        {
            if (_sincronizandoTransferencias) return;
            _sincronizandoTransferencias = true;
            try { await CargarTransferenciasAsync(); }
            catch (Exception) { }
            finally { _sincronizandoTransferencias = false; }
        }

        private async Task CobrarEnSegundoPlanoAsync(long transferId)
        {
            try { await RecibirTransferenciaAsync(transferId); }
            catch (Exception) { }
        }

        /// <summary>Aviso del servidor: transferencia nueva, cobrada o devuelta.</summary>
        private void ProcesarAvisoTransferencia(SocialTransferencia t)
        {
            if (t == null || t.id <= 0) return;
            InsertarOActualizarTransferencia(t);
            InvocarSeguro(TransferenciaRecibida, t, nameof(TransferenciaRecibida));

            long miId = MiPerfil != null ? MiPerfil.user_id : 0;
            if (miId <= 0) return;
            if (t.to_user_id == miId && t.estado == "pendiente")
                _ = CobrarEnSegundoPlanoAsync(t.id);
            else if (t.from_user_id == miId && t.estado == "devuelta")
                AplicarDevolucion(t);
        }

        private void InsertarOActualizarTransferencia(SocialTransferencia t)
        {
            if (t == null || t.id <= 0) return;
            int idx = Transferencias.FindIndex(x => x != null && x.id == t.id);
            if (idx >= 0) Transferencias[idx] = t;
            else Transferencias.Insert(0, t);
        }

        private static bool EsFalloDefinitivo(SocialHttpResult<SocialTransferencia> res) =>
            res != null && !res.Ok && res.StatusCode >= 400 && res.StatusCode < 500;

        // ---------- Plata local: aplicar una sola vez por transferencia ----------

        private bool AplicarDebitoEnvio(SocialTransferencia t)
        {
            if (t == null || t.amount <= 0 || YaAplicoTransferencia(t.client_id, "debito")) return false;
            EconomyManager caja = EconomyManager.Instance;
            if (caja == null || !caja.SpendCoins(t.amount)) return false;
            RestaurantPayments.AnotarMovimiento("Transferencia a " + NombreParaMovimiento(t.to_name), -t.amount);
            MarcarTransferenciaAplicada(t.client_id, "debito");
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("transferencia_enviada");
            return true;
        }

        private bool AplicarCreditoRecepcion(SocialTransferencia t)
        {
            if (t == null || t.amount <= 0 || YaAplicoTransferencia(t.client_id, "credito")) return false;
            EconomyManager caja = EconomyManager.Instance;
            if (caja == null) return false;
            caja.SettleDeferredIncome(t.amount);
            RestaurantPayments.AnotarMovimiento("Transferencia de " + NombreParaMovimiento(t.from_name), t.amount);
            MarcarTransferenciaAplicada(t.client_id, "credito");
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("transferencia_recibida");
            return true;
        }

        private bool AplicarDevolucion(SocialTransferencia t)
        {
            if (t == null || t.amount <= 0 || YaAplicoTransferencia(t.client_id, "devolucion")) return false;
            // Solo vuelve la plata que este equipo descontó: en un teléfono nuevo no se devuelve dos veces.
            if (!YaAplicoTransferencia(t.client_id, "debito")) return false;
            EconomyManager caja = EconomyManager.Instance;
            if (caja == null) return false;
            caja.SettleDeferredIncome(t.amount);
            RestaurantPayments.AnotarMovimiento("Devolución de transferencia", t.amount);
            MarcarTransferenciaAplicada(t.client_id, "devolucion");
            if (SaveManager.Instance != null) SaveManager.Instance.RequestSaveSoon("transferencia_devuelta");
            return true;
        }

        private static string NombreParaMovimiento(string nombre)
        {
            string limpio = (nombre ?? "").Replace("<", "").Replace(">", "").Trim();
            return string.IsNullOrEmpty(limpio) ? "un amigo" : limpio;
        }

        public static bool YaAplicoTransferencia(string clientId, string tipo)
        {
            if (string.IsNullOrEmpty(clientId)) return false;
            string marca = clientId + ":" + (tipo ?? "");
            string guardado = PlayerPrefs.GetString(ClaveAplicadasTransferencias, "");
            string[] partes = guardado.Split(';');
            for (int i = 0; i < partes.Length; i++)
                if (partes[i] == marca) return true;
            return false;
        }

        /// <summary>Marca aplicada y devuelve true solo la primera vez.</summary>
        public static bool MarcarTransferenciaAplicada(string clientId, string tipo)
        {
            if (string.IsNullOrEmpty(clientId)) return false;
            if (YaAplicoTransferencia(clientId, tipo)) return false;
            string marca = clientId + ":" + (tipo ?? "");
            var partes = new List<string>();
            string guardado = PlayerPrefs.GetString(ClaveAplicadasTransferencias, "");
            if (!string.IsNullOrEmpty(guardado)) partes.AddRange(guardado.Split(';'));
            partes.Add(marca);
            const int maximo = 200;
            if (partes.Count > maximo) partes.RemoveRange(0, partes.Count - maximo);
            PlayerPrefs.SetString(ClaveAplicadasTransferencias, string.Join(";", partes));
            PlayerPrefs.Save();
            return true;
        }

        // ---------- Intención de envío pendiente (reintento tras corte) ----------

        public void GuardarIntencionTransferencia(string clientId, long toUserId, int amount)
        {
            if (string.IsNullOrEmpty(clientId) || toUserId <= 0 || amount <= 0) return;
            PlayerPrefs.SetString(ClaveIntencionTransferencia, clientId + "|" + toUserId + "|" + amount);
            PlayerPrefs.Save();
        }

        public bool LeerIntencionTransferencia(out string clientId, out long toUserId, out int amount)
        {
            clientId = "";
            toUserId = 0;
            amount = 0;
            string guardado = PlayerPrefs.GetString(ClaveIntencionTransferencia, "");
            if (string.IsNullOrEmpty(guardado)) return false;
            string[] partes = guardado.Split('|');
            if (partes.Length != 3) return false;
            if (!long.TryParse(partes[1], out toUserId) || !int.TryParse(partes[2], out amount)) return false;
            clientId = partes[0];
            return !string.IsNullOrEmpty(clientId) && toUserId > 0 && amount > 0;
        }

        public bool LimpiarIntencionTransferencia(string clientId)
        {
            string guardado = PlayerPrefs.GetString(ClaveIntencionTransferencia, "");
            if (string.IsNullOrEmpty(guardado)) return false;
            if (!string.IsNullOrEmpty(clientId) && !guardado.StartsWith(clientId + "|", StringComparison.Ordinal))
                return false;
            PlayerPrefs.DeleteKey(ClaveIntencionTransferencia);
            PlayerPrefs.Save();
            return true;
        }

        public void LimpiarTransferenciasLocales()
        {
            Transferencias.Clear();
            PlayerPrefs.DeleteKey(ClaveIntencionTransferencia);
            PlayerPrefs.DeleteKey(ClaveAplicadasTransferencias);
            PlayerPrefs.Save();
        }
    }
}
