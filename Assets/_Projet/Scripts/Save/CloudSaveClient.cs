using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Network.Transport;

namespace VillaDelChef.Save
{
    /// <summary>Resultado de una petición HTTP al servidor propio.</summary>
    public sealed class CloudHttpResult
    {
        public bool Ok;
        public long StatusCode;
        public string Data = "";
        public string ErrorCode = "";
        public string ErrorDetail = "";
    }

    /// <summary>
    /// Cliente HTTP del guardado en la nube: pases de invitado/Google y endpoints /api/v1/save.
    /// Todo es asíncrono y con timeout; nunca bloquea el juego ni toca el archivo local.
    /// </summary>
    public sealed class CloudSaveClient : MonoBehaviour
    {
        public const string PreferenciaAccess = "VDC_CloudAccess";
        public const string PreferenciaRefresh = "VDC_CloudRefresh";
        private const int TimeoutSegundos = 10;

        /// <summary>Proveedor de URL base, reemplazable en pruebas.</summary>
        public static Func<string> ResolveUrlBase = () => BackendConfig.UrlBase;

        /// <summary>
        /// Punto de entrada para el SDK nativo de Google Sign-In: debe devolver un id_token
        /// firmado para el client ID web configurado en el servidor. Sin SDK, queda en null.
        /// </summary>
        public static Func<Task<string>> GoogleIdTokenProvider;

        /// <summary>Avisos cortos al jugador cuando un envío falla.</summary>
        public static event Action<string> Aviso;

        /// <summary>Transporte de pruebas EditMode; null usa UnityWebRequest.</summary>
        public Func<string, string, string, Task<CloudHttpResult>> EnviarHttpOverride;

        private string _pase = "";

        [Serializable]
        private sealed class BodyEquipo { public string device_id = ""; }
        [Serializable]
        private sealed class BodyRefresco { public string refresh = ""; }
        [Serializable]
        private sealed class BodyGoogle { public string id_token = ""; public string device_id = ""; }
        [Serializable]
        private sealed class BodyCorreo { public string email = ""; public string password = ""; public string device_id = ""; public bool crear; }
        [Serializable]
        private sealed class BodySubida
        {
            public int base_revision;
            public int save_version;
            public int level;
            public int day;
            public string client_updated_at = "";
            public string data_gzip_b64 = "";
        }
        [Serializable]
        private sealed class VersionSave { public int saveVersion; }

        public static void Notificar(string mensaje)
        {
            if (string.IsNullOrEmpty(mensaje)) return;
            try
            {
                Action<string> handler = Aviso;
                if (handler != null) handler(mensaje);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CloudSaveClient] Aviso falló: " + ex.Message);
            }
        }

        public static string ObtenerUrlBase()
        {
            string url = ResolveUrlBase != null ? ResolveUrlBase() : BackendConfig.UrlBase;
            return BackendConfig.Normalizar(url);
        }

        private void Awake()
        {
            _pase = PlayerPrefs.GetString(PreferenciaAccess, "");
        }

        public static void BorrarSesion()
        {
            PlayerPrefs.DeleteKey(PreferenciaAccess);
            PlayerPrefs.DeleteKey(PreferenciaRefresh);
            PlayerPrefs.Save();
        }

        private void GuardarTokens(string json)
        {
            CloudTokenDto tokens;
            try { tokens = JsonUtility.FromJson<CloudTokenDto>(json); }
            catch (ArgumentException) { return; }
            if (tokens == null || string.IsNullOrEmpty(tokens.access)) return;

            _pase = tokens.access;
            PlayerPrefs.SetString(PreferenciaAccess, tokens.access);
            if (!string.IsNullOrEmpty(tokens.refresh))
                PlayerPrefs.SetString(PreferenciaRefresh, tokens.refresh);
            PlayerPrefs.Save();
        }

        public async Task<bool> AsegurarPaseAsync(bool forzar = false)
        {
            string url = ObtenerUrlBase();
            if (string.IsNullOrEmpty(url)) return false;
            if (!forzar && !string.IsNullOrEmpty(_pase)) return true;
            if (!EsperaServidor.PuedeIntentar) return false;

            string refresh = PlayerPrefs.GetString(PreferenciaRefresh, "");
            if (!string.IsNullOrEmpty(refresh))
            {
                var res = await EnviarRawAsync(url, "POST", "/api/v1/auth/refresh",
                    JsonUtility.ToJson(new BodyRefresco { refresh = refresh }), "", false);
                if (res.Ok)
                {
                    GuardarTokens(res.Data);
                    return true;
                }
                if (res.StatusCode == 401 || res.StatusCode == 400)
                {
                    _pase = "";
                    PlayerPrefs.DeleteKey(PreferenciaRefresh);
                    PlayerPrefs.Save();
                }
            }

            if (PlayerPrefs.GetInt("VDC_NubeGoogle", 0) == 1 || !string.IsNullOrEmpty(refresh)) return false;
            var invitado = await EnviarRawAsync(url, "POST", "/api/v1/auth/guest",
                JsonUtility.ToJson(new BodyEquipo { device_id = BackendConfig.IdEquipo }), "", false);
            if (!invitado.Ok) return false;
            GuardarTokens(invitado.Data);
            return true;
        }

        public async Task<bool> EntrarConGoogleAsync(string idToken = null)
        {
            string url = ObtenerUrlBase();
            if (string.IsNullOrEmpty(url)) return false;
            if (string.IsNullOrEmpty(idToken) && GoogleIdTokenProvider != null)
            {
                try { idToken = await GoogleIdTokenProvider(); }
                catch (Exception) { idToken = ""; }
            }
            if (string.IsNullOrEmpty(idToken))
            {
                Notificar("Ingreso con Google no disponible en este equipo.");
                return false;
            }

            var res = await EnviarRawAsync(url, "POST", "/api/v1/auth/google",
                JsonUtility.ToJson(new BodyGoogle { id_token = idToken, device_id = BackendConfig.IdEquipo }), "", false);
            if (res.Ok)
            {
                GuardarTokens(res.Data);
                PlayerPrefs.SetInt("VDC_NubeGoogle", 1);
                PlayerPrefs.Save();
                return true;
            }
            Notificar(res.StatusCode == 409
                ? "Este equipo ya usa otra cuenta de Google."
                : CloudSaveLogic.MensajeFallo(res.StatusCode, res.ErrorCode));
            return false;
        }

        public async Task<bool> EntrarConCorreoAsync(string email, string password, bool crear)
        {
            string url = ObtenerUrlBase();
            if (string.IsNullOrEmpty(url)) return false;
            email = (email ?? "").Trim();
            password = password ?? "";
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                Notificar("Escribe tu correo y tu clave para guardar en la nube.");
                return false;
            }

            var res = await EnviarRawAsync(url, "POST", "/api/v1/auth/email",
                JsonUtility.ToJson(new BodyCorreo { email = email, password = password, device_id = BackendConfig.IdEquipo, crear = crear }), "", false);
            if (res.Ok)
            {
                GuardarTokens(res.Data);
                PlayerPrefs.SetInt("VDC_NubeGoogle", 1);
                PlayerPrefs.Save();
                return true;
            }
            Notificar(CloudSaveLogic.MensajeFallo(res.StatusCode, res.ErrorCode));
            return false;
        }

        public Task<CloudHttpResult> ObtenerPartidaAsync() =>
            EnviarAutenticadoAsync("GET", "/api/v1/save", null);

        public Task<CloudHttpResult> ObtenerMetaAsync() =>
            EnviarAutenticadoAsync("GET", "/api/v1/save/meta", null);

        public Task<CloudHttpResult> ObtenerHistorialAsync() =>
            EnviarAutenticadoAsync("GET", "/api/v1/save/history", null);

        public async Task<CloudHttpResult> SubirPartidaAsync(string json, int baseRevision)
        {
            var stats = CloudSaveLogic.CrearSnapshot(json, null);
            int version = SaveManager.CURRENT_SAVE_VERSION;
            try
            {
                var v = JsonUtility.FromJson<VersionSave>(json);
                if (v != null && v.saveVersion > 0) version = v.saveVersion;
            }
            catch (ArgumentException) { }

            var body = new BodySubida
            {
                base_revision = baseRevision,
                save_version = version,
                level = stats.Level,
                day = stats.Day,
                client_updated_at = DateTimeOffset.UtcNow.ToString("o"),
                data_gzip_b64 = CloudSaveLogic.CodificarGzipBase64(json)
            };
            return await EnviarAutenticadoAsync("PUT", "/api/v1/save", JsonUtility.ToJson(body));
        }

        public static CloudSaveMetaDto ParseMeta(CloudHttpResult res)
        {
            if (res == null || string.IsNullOrEmpty(res.Data)) return null;
            try
            {
                if (res.Ok) return JsonUtility.FromJson<CloudSaveMetaDto>(res.Data);
                var err = JsonUtility.FromJson<CloudErrorDto>(res.Data);
                return err != null ? err.meta : null;
            }
            catch (ArgumentException) { return null; }
        }

        private async Task<CloudHttpResult> EnviarAutenticadoAsync(string metodo, string ruta, string cuerpoJson)
        {
            string url = ObtenerUrlBase();
            if (string.IsNullOrEmpty(url)) return new CloudHttpResult { ErrorCode = "sin_servidor" };
            if (!await AsegurarPaseAsync(false))
                return new CloudHttpResult { ErrorCode = "sin_conexion" };

            var res = await EnviarRawAsync(url, metodo, ruta, cuerpoJson, _pase, true);
            if (res.StatusCode == 401 && await AsegurarPaseAsync(true))
                res = await EnviarRawAsync(url, metodo, ruta, cuerpoJson, _pase, true);
            return res;
        }

        private async Task<CloudHttpResult> EnviarRawAsync(string urlBase, string metodo, string ruta,
            string cuerpoJson, string pase, bool registrarEspera)
        {
            if (EnviarHttpOverride != null)
                return await EnviarHttpOverride(metodo, ruta, cuerpoJson);

            if (!EsperaServidor.PuedeIntentar)
                return new CloudHttpResult { ErrorCode = "sin_conexion" };

            string url = ruta.StartsWith("/", StringComparison.Ordinal) ? urlBase + ruta : urlBase + "/" + ruta;
            using (var pedido = new UnityWebRequest(url, metodo))
            {
                if (cuerpoJson != null)
                {
                    pedido.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpoJson));
                    pedido.SetRequestHeader("Content-Type", "application/json");
                }
                pedido.downloadHandler = new DownloadHandlerBuffer();
                if (!string.IsNullOrEmpty(pase))
                    pedido.SetRequestHeader("Authorization", "Bearer " + pase);
                pedido.timeout = TimeoutSegundos;
                pedido.redirectLimit = 0;

                try
                {
                    var espera = new TaskCompletionSource<bool>();
                    pedido.SendWebRequest().completed += _ => espera.TrySetResult(true);
                    await espera.Task;
                }
                catch (Exception ex)
                {
                    if (registrarEspera) EsperaServidor.Registrar(0);
                    return new CloudHttpResult { ErrorCode = "sin_conexion", ErrorDetail = ex.Message };
                }

                long codigo = pedido.responseCode;
                if (registrarEspera) EsperaServidor.Registrar(codigo);
                string texto = pedido.downloadHandler != null ? pedido.downloadHandler.text : "";
                bool ok = pedido.result == UnityWebRequest.Result.Success && codigo >= 200 && codigo < 300;
                var salida = new CloudHttpResult { Ok = ok, StatusCode = codigo, Data = texto };
                if (!ok && !string.IsNullOrEmpty(texto))
                {
                    try
                    {
                        var err = JsonUtility.FromJson<CloudErrorDto>(texto);
                        if (err != null && !string.IsNullOrEmpty(err.error))
                        {
                            salida.ErrorCode = err.error;
                            salida.ErrorDetail = err.detail ?? "";
                        }
                        else
                        {
                            var nested = JsonUtility.FromJson<CloudNestedErrorDto>(texto);
                            if (nested != null && nested.error != null)
                            {
                                salida.ErrorCode = nested.error.code ?? "";
                                salida.ErrorDetail = nested.error.detail ?? "";
                            }
                        }
                    }
                    catch (ArgumentException) { }
                }
                return salida;
            }
        }
    }
}
