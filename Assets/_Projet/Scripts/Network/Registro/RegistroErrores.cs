using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using VillaDelChef.Network.Contenido;
using VillaDelChef.Network.Transport;
using VillaDelChef.Save;
using VillaDelChef.Social;

namespace VillaDelChef.Network.Registro
{
    /// <summary>
    /// Junta los errores del juego y los cierres forzados y los manda al servidor. Todo se guarda en
    /// una carpeta propia (nunca en la partida), limpio de datos personales. No corre en el editor.
    /// </summary>
    public sealed class RegistroErrores : MonoBehaviour
    {
        public const string PreferenciaActivo = "VDC_ErrorReports";
        public const string PreferenciaInstalacion = "VDC_ErrorReportsId";
        public const string Explicacion = "Si algo falla se manda el error, lo que pasaba justo antes y datos del equipo. Sin nombres ni chats.";
        private const float CadaDisco = 5f;
        private const float CadaNombres = 10f;
        private const float CadaEnvio = 60f;
        private const int MaxPendientes = 100;

        private sealed class Linea
        {
            public string Cruda;
            public string Limpia;
        }

        private struct Pendiente
        {
            public string Mensaje;
            public string Pila;
            public Linea[] Previas;
        }

        private static RegistroErrores _instancia;
        private static string _carpetaPruebas;

        private readonly object _candado = new object();
        private readonly object _candadoDisco = new object();
        private readonly Queue<Linea> _recientes = new Queue<Linea>();
        private readonly Queue<Pendiente> _pendientes = new Queue<Pendiente>();
        private readonly Dictionary<string, string> _huellas = new Dictionary<string, string>();
        private readonly HashSet<string> _privados = new HashSet<string>();

        private ColaRegistro _cola = new ColaRegistro();
        private MarcaSesion _marca = new MarcaSesion();
        private bool _lineasCambiaron;
        private bool _colaCambio;
        private bool _enviando;
        private bool _puedeEnviar;
        private long _turnoMarca;
        private long _marcaEscrita;
        private float _proximoDisco;
        private float _proximosNombres;
        private float _proximoEnvio;

        public static string Carpeta
        {
            get
            {
                if (_carpetaPruebas != null) return _carpetaPruebas;
                string qa = Argumento("-qaDir");
                return Path.Combine(string.IsNullOrEmpty(qa) ? Application.persistentDataPath : qa, "Registro");
            }
        }

        private static string RutaCola => Path.Combine(Carpeta, "cola.json");
        private static string RutaMarca => Path.Combine(Carpeta, "sesion.json");

        /// <summary>Las pruebas usan una carpeta temporal; null vuelve a la del juego.</summary>
        public static void UsarCarpetaParaPruebas(string carpeta) => _carpetaPruebas = carpeta;

        /// <summary>Interruptor de Ajustes. Apagado borra lo pendiente.</summary>
        public static bool Activo
        {
            get => PlayerPrefs.GetInt(PreferenciaActivo, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(PreferenciaActivo, value ? 1 : 0);
                PlayerPrefs.Save();
                if (!value) Borrar();
                else if (_instancia != null) _instancia.AbrirMarca();
            }
        }

        /// <summary>Id al azar de esta instalación; no sale del equipo ni del jugador.</summary>
        public static string IdInstalacion
        {
            get
            {
                string id = PlayerPrefs.GetString(PreferenciaInstalacion, "");
                if (id.Length > 0) return id;
                id = Guid.NewGuid().ToString("N");
                PlayerPrefs.SetString(PreferenciaInstalacion, id);
                PlayerPrefs.Save();
                return id;
            }
        }

        private static void Borrar()
        {
            var r = _instancia;
            if (r != null)
            {
                lock (r._candado)
                {
                    r._recientes.Clear();
                    r._pendientes.Clear();
                }
                r._cola = new ColaRegistro();
                r._huellas.Clear();
                r._lineasCambiaron = r._colaCambio = false;
                lock (r._candadoDisco)
                {
                    r._marcaEscrita = ++r._turnoMarca;
                    BorrarArchivos();
                }
            }
            else BorrarArchivos();
        }

        private static void BorrarArchivos()
        {
            try
            {
                if (File.Exists(RutaCola)) File.Delete(RutaCola);
                if (File.Exists(RutaMarca)) File.Delete(RutaMarca);
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Arrancar()
        {
            if (Application.isEditor || Application.isBatchMode || _instancia != null) return;
            var go = new GameObject("RegistroErrores");
            DontDestroyOnLoad(go);
            _instancia = go.AddComponent<RegistroErrores>();
            _instancia.Iniciar();
        }

        private static string Argumento(string nombre)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, nombre);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        }

        private void Iniciar()
        {
            _puedeEnviar = Argumento("-qaDir").Length == 0 || Argumento("-servidor").Length > 0;
            if (Activo)
            {
                _cola = Leer<ColaRegistro>(RutaCola) ?? new ColaRegistro();
                var anterior = Leer<MarcaSesion>(RutaMarca);
                if (RegistroLogica.FueCierreForzado(anterior))
                {
                    var cierre = NuevoInforme(RegistroLogica.MensajeCierre, "en la escena " + anterior.scene);
                    cierre.scene = anterior.scene;
                    cierre.client_version = anterior.client_version;
                    cierre.previous_log = string.Join("\n", anterior.lineas);
                    // La sesión y el día de ahora no dicen nada del cierre anterior.
                    cierre.session_minutes = cierre.memory_mb = 0;
                    Encolar(cierre);
                }
                AbrirMarca();
            }
            Application.logMessageReceivedThreaded += AlRegistrar;
            Application.lowMemory += AlFaltarMemoria;
            SceneManager.activeSceneChanged += AlCambiarEscena;
        }

        private void Start() => Enviar();

        private void OnDestroy()
        {
            Application.logMessageReceivedThreaded -= AlRegistrar;
            Application.lowMemory -= AlFaltarMemoria;
            SceneManager.activeSceneChanged -= AlCambiarEscena;
            if (_instancia == this) _instancia = null;
        }

        /// <summary>Llega desde cualquier hilo: aquí solo se anota, sin tocar Unity ni escribir errores.</summary>
        private void AlRegistrar(string mensaje, string pila, LogType tipo)
        {
            if (mensaje == null) return;
            var linea = new Linea { Cruda = DateTime.Now.ToString("HH:mm:ss") + " " + tipo + ": " + RegistroLogica.Cortar(mensaje, RegistroLogica.MaxLinea) };
            lock (_candado)
            {
                bool error = tipo == LogType.Error || tipo == LogType.Exception || tipo == LogType.Assert;
                if (error && _pendientes.Count < MaxPendientes && !RegistroLogica.EsRuidoDeRed(mensaje))
                {
                    var todas = _recientes.ToArray();
                    var previas = new Linea[Math.Min(todas.Length, RegistroLogica.LineasPrevias)];
                    Array.Copy(todas, todas.Length - previas.Length, previas, 0, previas.Length);
                    _pendientes.Enqueue(new Pendiente { Mensaje = mensaje, Pila = pila ?? "", Previas = previas });
                }
                _recientes.Enqueue(linea);
                while (_recientes.Count > RegistroLogica.MaxLineas) _recientes.Dequeue();
                _lineasCambiaron = true;
            }
        }

        private void Update()
        {
            if (!Activo) return;
            float ahora = Time.realtimeSinceStartup;
            if (ahora >= _proximosNombres)
            {
                _proximosNombres = ahora + CadaNombres;
                RecordarPrivados();
            }
            ProcesarPendientes();
            if (ahora >= _proximoDisco)
            {
                _proximoDisco = ahora + CadaDisco;
                if (_colaCambio) GuardarCola();
                if (_lineasCambiaron) GuardarMarca(true);
            }
            if (ahora >= _proximoEnvio) Enviar();
        }

        private void ProcesarPendientes()
        {
            while (true)
            {
                Pendiente p;
                lock (_candado)
                {
                    if (_pendientes.Count == 0) return;
                    p = _pendientes.Dequeue();
                }
                // Un error que se repite en cada cuadro solo suma al contador.
                string cruda = p.Mensaje + "\n" + p.Pila;
                if (_huellas.TryGetValue(cruda, out string huella) && _cola.Sumar(huella, 1))
                {
                    _colaCambio = true;
                    continue;
                }
                var informe = NuevoInforme(p.Mensaje, p.Pila);
                var previas = new StringBuilder();
                foreach (var linea in p.Previas) previas.Append(Limpia(linea)).Append('\n');
                informe.previous_log = previas.ToString().TrimEnd('\n');
                if (_huellas.Count < 200) _huellas[cruda] = RegistroLogica.Huella(informe.message, informe.stack);
                Encolar(informe);
            }
        }

        private void Encolar(Informe informe)
        {
            _colaCambio = true;
            if (_cola.Agregar(informe)) GuardarCola();
        }

        private Informe NuevoInforme(string mensaje, string pila)
        {
            var save = SaveManager.ExistingInstance != null ? SaveManager.ExistingInstance.CurrentSave : null;
            long memoria = Profiler.GetTotalAllocatedMemoryLong();
            if (memoria <= 0) memoria = GC.GetTotalMemory(false);
            return new Informe
            {
                message = RegistroLogica.Cortar(RegistroLogica.Limpiar(mensaje, _privados), RegistroLogica.MaxMensaje),
                stack = RegistroLogica.Cortar(RegistroLogica.Limpiar(pila, _privados), RegistroLogica.MaxPila),
                scene = SceneManager.GetActiveScene().name ?? "",
                client_version = Application.version,
                platform = Application.platform.ToString(),
                device_model = RegistroLogica.Cortar(SystemInfo.deviceModel, 128),
                os = RegistroLogica.Cortar(SystemInfo.operatingSystem, 128),
                ts = DateTime.UtcNow.ToString("o"),
                install_id = IdInstalacion,
                ram_mb = SystemInfo.systemMemorySize,
                memory_mb = (int)(memoria / (1024 * 1024)),
                resolution = Screen.width + "x" + Screen.height,
                session_minutes = (int)(Time.realtimeSinceStartup / 60f),
                game_day = save != null ? Mathf.Max(0, save.currentDay) : 0,
                level = save != null ? Mathf.Max(0, save.level) : 0
            };
        }

        private void RecordarPrivados()
        {
            var social = SocialClient.ExistingInstance;
            if (social == null) return;
            if (social.MiPerfil != null) _privados.Add(social.MiPerfil.name);
            foreach (var amigo in social.Amigos)
            {
                if (amigo == null) continue;
                _privados.Add(amigo.name);
                if (amigo.HasLastMessage) _privados.Add(amigo.last_message.text);
            }
        }

        private string Limpia(Linea linea) =>
            linea.Limpia ?? (linea.Limpia = RegistroLogica.Cortar(RegistroLogica.Limpiar(linea.Cruda, _privados), RegistroLogica.MaxLinea));

        private void AlFaltarMemoria()
        {
            if (!Activo) return;
            var informe = NuevoInforme("El equipo avisó que queda poca memoria", "en la escena " + SceneManager.GetActiveScene().name);
            Linea[] lineas;
            lock (_candado) lineas = _recientes.ToArray();
            var previas = new StringBuilder();
            for (int i = Math.Max(0, lineas.Length - RegistroLogica.LineasPrevias); i < lineas.Length; i++)
                previas.Append(Limpia(lineas[i])).Append('\n');
            informe.previous_log = previas.ToString().TrimEnd('\n');
            Encolar(informe);
        }

        private void AlCambiarEscena(Scene antes, Scene despues)
        {
            _marca.scene = despues.name;
            if (Activo) GuardarMarca(true);
        }

        private void AbrirMarca()
        {
            _marca = new MarcaSesion
            {
                abierta = true,
                primer_plano = true,
                scene = SceneManager.GetActiveScene().name ?? "",
                client_version = Application.version
            };
            GuardarMarca(false);
        }

        private void OnApplicationPause(bool pausado)
        {
            _marca.primer_plano = !pausado;
            if (!Activo) return;
            ProcesarPendientes();
            GuardarMarca(false);
            if (!pausado) return;
            if (_colaCambio) GuardarCola();
            Enviar();
        }

        private void OnApplicationQuit()
        {
            _marca.abierta = false;
            if (!Activo) return;
            ProcesarPendientes();
            if (_colaCambio) GuardarCola();
            GuardarMarca(false);
        }

        private void GuardarMarca(bool enSegundoPlano)
        {
            Linea[] lineas;
            lock (_candado)
            {
                lineas = _recientes.ToArray();
                _lineasCambiaron = false;
            }
            _marca.lineas.Clear();
            for (int i = Math.Max(0, lineas.Length - RegistroLogica.LineasPrevias); i < lineas.Length; i++)
                _marca.lineas.Add(Limpia(lineas[i]));
            string json = JsonUtility.ToJson(_marca);
            string ruta = RutaMarca;
            long turno = ++_turnoMarca;
            Action escribir = () =>
            {
                lock (_candadoDisco)
                {
                    if (turno < _marcaEscrita) return; // ya se escribió una más nueva
                    _marcaEscrita = turno;
                    Escribir(ruta, json);
                }
            };
            if (enSegundoPlano) Task.Run(escribir);
            else escribir();
        }

        private void GuardarCola()
        {
            _colaCambio = false;
            Escribir(RutaCola, JsonUtility.ToJson(_cola));
        }

        /// <summary>Sin avisos: un fallo al escribir no puede generar otro informe.</summary>
        private static void Escribir(string ruta, string texto)
        {
            try { ContenidoLogica.EscribirAtomico(ruta, texto); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static T Leer<T>(string ruta) where T : class
        {
            try { return File.Exists(ruta) ? JsonUtility.FromJson<T>(File.ReadAllText(ruta)) : null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (ArgumentException) { return null; }
        }

        private void Enviar()
        {
            _proximoEnvio = Time.realtimeSinceStartup + CadaEnvio;
            if (_enviando || !_puedeEnviar || !Activo || _cola.errors.Count == 0) return;
            if (!BackendConfig.HayServidor || !EsperaServidor.PuedeIntentar) return;
            var social = SocialClient.ExistingInstance;
            Mandar(_cola.Lote(), social != null ? social.PaseVigente : "");
        }

        private void Mandar(ColaRegistro lote, string pase)
        {
            var pedido = new UnityWebRequest(BackendConfig.UrlBase + "/api/v1/telemetry/errors", UnityWebRequest.kHttpVerbPOST);
            pedido.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(RegistroLogica.ArmarJson(lote)));
            pedido.downloadHandler = new DownloadHandlerBuffer();
            pedido.SetRequestHeader("Content-Type", "application/json");
            if (!string.IsNullOrEmpty(pase)) pedido.SetRequestHeader("Authorization", "Bearer " + pase);
            pedido.timeout = 10;
            pedido.redirectLimit = 0;
            UnityWebRequestAsyncOperation envio;
            try { envio = pedido.SendWebRequest(); }
            catch (InvalidOperationException)
            {
                pedido.Dispose(); // http sin permiso en este equipo
                return;
            }
            _enviando = true;
            var cola = _cola;
            envio.completed += _ =>
            {
                long codigo = pedido.responseCode;
                pedido.Dispose();
                _enviando = false;
                EsperaServidor.Registrar(codigo);
                if (codigo == 401 && !string.IsNullOrEmpty(pase))
                {
                    if (!Activo) return; // el jugador apago los informes: no reenviar sin pase
                    Mandar(lote, ""); // el pase venció: los informes se aceptan sin sesión
                    return;
                }
                // Un 400 no se arregla reintentando: se descarta para no trabar la cola.
                bool listo = (codigo >= 200 && codigo < 300) || codigo == 400 || codigo == 413;
                if (!listo || cola != _cola) return;
                _cola.Confirmar(lote);
                GuardarCola();
            };
        }
    }
}
