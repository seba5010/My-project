using System;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Core;
using VillaDelChef.Network.Transport;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.Social
{
    /// <summary>
    /// Envía estadísticas anónimas de progreso a /api/v1/stats usando el pase existente del jugador.
    /// Nunca crea un pase por su cuenta, nunca envía si el usuario apagó la opción y nunca bloquea el juego.
    /// </summary>
    public sealed class EstadisticasClient : MonoBehaviour
    {
        public const string ShareActivityPrefsKey = "VDC_ShareActivity";
        public const float IntervaloEnvioSegundos = 60f;
        public const float MaxEsperaFalloSegundos = 600f;

        [Serializable]
        public sealed class StatsPayload
        {
            public long play_seconds;
            public long money_earned;
            public long money_spent;
            public long money_now;
            public int level;
            public int xp;
            public int day;
            public int customers_served;
            public int dishes_cooked;
            public int vs_cpu_wins;
            public int vs_cpu_losses;
            public int vs_cpu_draws;
            public string character_id = "";
            public string helper_character_id = "";
            public string chef_outfit = "";
            public string client_version = "";
            public string platform = "";
            public string session_id = "";
        }

        private static readonly string SessionGuid = Guid.NewGuid().ToString("N");
        private static EstadisticasClient _instance;

        public static Func<string> ResolveUrlBase = () => BackendConfig.UrlBase;

        public Func<string, string, string, Task<SocialHttpResult<string>>> EnviarHttpOverride;
        public Func<string, Task<string>> PedirPaseOverride;

        public static EstadisticasClient ExistingInstance => _instance;
        public static string SessionId => SessionGuid;

        public static bool CompartirActividadHabilitado
        {
            get => PlayerPrefs.GetInt(ShareActivityPrefsKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(ShareActivityPrefsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public bool EnvioEnCurso => _envioEnCurso;
        public int FallosConsecutivos { get; private set; }
        public float ProximaEsperaSegundos { get; private set; } = IntervaloEnvioSegundos;

        private bool _envioEnCurso;
        private float _acumuladoJuego;
        private double _siguienteIntentoPermitidoUnscaled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            if (!Application.isPlaying || RuntimeLifecycle.IsQuitting) return;
            EnsureInstance();
        }

        public static EstadisticasClient EnsureInstance()
        {
            if (_instance != null) return _instance;
            _instance = FindAnyObjectByType<EstadisticasClient>(FindObjectsInactive.Include);
            if (_instance == null)
            {
                var go = new GameObject("EstadisticasClient");
                _instance = go.AddComponent<EstadisticasClient>();
                if (Application.isPlaying) DontDestroyOnLoad(go);
            }
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            _instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying || Time.timeScale <= 0f) return;
            _acumuladoJuego += Time.unscaledDeltaTime;
            if (_acumuladoJuego < IntervaloEnvioSegundos) return;
            _acumuladoJuego = 0f;
            _ = EnviarSiCorrespondeAsync();
        }

        public void NotificarFinDeVs()
        {
            _ = EnviarSiCorrespondeAsync();
        }

        public void NotificarReanudacionDesdePausa()
        {
            _ = EnviarSiCorrespondeAsync();
        }

        public static string ObtenerUrlBase()
        {
            string url = ResolveUrlBase != null ? ResolveUrlBase() : BackendConfig.UrlBase;
            return BackendConfig.Normalizar(url);
        }

        /// <summary>
        /// Comprueba si el jugador ya usó el juego en línea sin crear un device_id nuevo.
        /// </summary>
        public static bool TienePaseOPerfilGuardado()
        {
            if (!string.IsNullOrEmpty(PlayerPrefs.GetString(BackendConfig.PreferenciaEquipo, "")))
                return true;
            var social = SocialClient.ExistingInstance;
            return social != null && social.MiPerfil != null;
        }

        public static StatsPayload ConstruirPayload(SaveData save)
        {
            if (save == null) return null;
            int level = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : Mathf.Max(1, save.level);
            int xp = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentExperience : Mathf.Max(0, save.experience);
            long moneyNow = VillaDelChef.Economy.EconomyManager.Instance != null
                ? VillaDelChef.Economy.EconomyManager.Instance.Coins
                : Math.Max(0, save.coins);

            return new StatsPayload
            {
                play_seconds = Math.Max(0L, save.playSeconds),
                money_earned = Math.Max(0L, save.totalMoneyEarned),
                money_spent = Math.Max(0L, save.totalMoneySpent),
                money_now = moneyNow,
                level = Math.Max(1, level),
                xp = Math.Max(0, xp),
                day = Math.Max(1, save.currentDay),
                customers_served = Math.Max(0, Math.Max(save.customersServedStats, save.customersServedTotal)),
                dishes_cooked = Math.Max(0, save.dishesCookedTotal),
                vs_cpu_wins = Math.Max(0, save.vsCpuWins),
                vs_cpu_losses = Math.Max(0, save.vsCpuLosses),
                vs_cpu_draws = Math.Max(0, save.vsCpuDraws),
                character_id = save.selectedPlayerCharacterID ?? "",
                helper_character_id = save.selectedHelperCharacterID ?? "",
                chef_outfit = save.selectedChefOutfit.ToString(),
                client_version = Application.version ?? "",
                platform = Application.platform.ToString(),
                session_id = SessionGuid
            };
        }

        public bool PuedeIntentarEnvio(double ahoraUnscaled)
        {
            if (_envioEnCurso) return false;
            if (!CompartirActividadHabilitado) return false;
            if (string.IsNullOrEmpty(ObtenerUrlBase())) return false;
            if (!TienePaseOPerfilGuardado() && PedirPaseOverride == null) return false;
            if (ahoraUnscaled < _siguienteIntentoPermitidoUnscaled) return false;
            if (EnviarHttpOverride == null && !EsperaServidor.PuedeIntentar) return false;
            return true;
        }

        public Task<bool> EnviarSiCorrespondeAsync() => EnviarSiCorrespondeAsync(Time.unscaledTimeAsDouble);

        public async Task<bool> EnviarSiCorrespondeAsync(double ahoraUnscaled)
        {
            if (!PuedeIntentarEnvio(ahoraUnscaled)) return false;

            var saveMgr = SaveManager.ExistingInstance ?? SaveManager.Instance;
            SaveData save = saveMgr != null ? saveMgr.CurrentSave : null;
            if (save == null) return false;

            string urlBase = ObtenerUrlBase();
            string json = JsonUtility.ToJson(ConstruirPayload(save));

            _envioEnCurso = true;
            try
            {
                string token = PedirPaseOverride != null
                    ? await PedirPaseOverride(urlBase)
                    : await OnlineRelayTransport.PedirPaseAsync(urlBase);

                if (string.IsNullOrEmpty(token))
                {
                    RegistrarFallo(ahoraUnscaled);
                    return false;
                }

                SocialHttpResult<string> res = EnviarHttpOverride != null
                    ? await EnviarHttpOverride(urlBase + "/api/v1/stats", token, json)
                    : await EnviarPostAsync(urlBase + "/api/v1/stats", token, json);

                if (res != null && res.Ok)
                {
                    FallosConsecutivos = 0;
                    ProximaEsperaSegundos = IntervaloEnvioSegundos;
                    _siguienteIntentoPermitidoUnscaled = ahoraUnscaled + IntervaloEnvioSegundos;
                    return true;
                }

                if (res != null && res.StatusCode == 401) OnlineRelayTransport.OlvidarPase();
                RegistrarFallo(ahoraUnscaled);
                return false;
            }
            catch (Exception)
            {
                RegistrarFallo(ahoraUnscaled);
                return false;
            }
            finally
            {
                _envioEnCurso = false;
            }
        }

        private void RegistrarFallo(double ahoraUnscaled)
        {
            FallosConsecutivos++;
            float espera = IntervaloEnvioSegundos * Mathf.Pow(2f, Mathf.Min(10, FallosConsecutivos - 1));
            ProximaEsperaSegundos = Mathf.Min(MaxEsperaFalloSegundos, espera);
            _siguienteIntentoPermitidoUnscaled = ahoraUnscaled + ProximaEsperaSegundos;
        }

        private static async Task<SocialHttpResult<string>> EnviarPostAsync(string url, string token, string cuerpoJson)
        {
            using (var pedido = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                pedido.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(cuerpoJson));
                pedido.downloadHandler = new DownloadHandlerBuffer();
                pedido.SetRequestHeader("Content-Type", "application/json");
                pedido.SetRequestHeader("Authorization", "Bearer " + token);
                pedido.timeout = 10;

                var espera = new TaskCompletionSource<bool>();
                pedido.SendWebRequest().completed += _ => espera.TrySetResult(true);
                await espera.Task;
                EsperaServidor.Registrar(pedido.responseCode);

                bool ok = pedido.result == UnityWebRequest.Result.Success
                    && pedido.responseCode >= 200 && pedido.responseCode < 300;
                return new SocialHttpResult<string>
                {
                    Ok = ok,
                    StatusCode = pedido.responseCode
                };
            }
        }
    }
}
