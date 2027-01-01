using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.SceneManagement;
using VillaDelChef.Network.Transport;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Network.Contenido
{
    /// <summary>Escenario de pelea descargado, con las rutas de sus dibujos en este equipo.</summary>
    public sealed class EscenarioExtra
    {
        public string Nombre;
        public bool Publico;
        public string RutaDia;
        public string RutaNoche; // null: se usa el de día
    }

    /// <summary>
    /// Escenarios de pelea, novedades e interruptores que publica el servidor. Todo se guarda en
    /// persistentDataPath/Contenido; si algo falla, el juego sigue con lo que tenía y sin avisos.
    /// </summary>
    public sealed class ContenidoRemoto : MonoBehaviour
    {
        [Serializable]
        private class Estado
        {
            public string servidor = "";
            public string etag = "";
            public long consultado;
        }

        [Serializable]
        private class Leidas
        {
            public List<string> codigos = new List<string>();
        }

        public const string MensajeVsCerrado = "Chef VS Chef está cerrado por un rato. Vuelve a intentarlo más tarde.";
        public const string MensajeCiudadCerrada = "La ciudad está cerrada por un rato. Vuelve a intentarlo más tarde.";

        private static ManifiestoContenido _manifiesto;
        private static Estado _estado;
        private static string _carpetaPruebas;
        private static DateTime _ultimoIntento;
        private static ContenidoRemoto _enCurso;
        private static HashSet<string> _leidas;

        public static string Carpeta => _carpetaPruebas ?? Path.Combine(Application.persistentDataPath, "Contenido");
        private static string Imagenes => Path.Combine(Carpeta, "imagenes");
        private static string RutaManifiesto => Path.Combine(Carpeta, "manifiesto.json");
        private static string RutaEstado => Path.Combine(Carpeta, "estado.json");
        private static string RutaLeidas => Path.Combine(Carpeta, "leidas.json");

        /// <summary>Las pruebas usan una carpeta temporal; null vuelve a la del juego.</summary>
        public static void UsarCarpetaParaPruebas(string carpeta)
        {
            _carpetaPruebas = carpeta;
            Olvidar();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Olvidar()
        {
            _manifiesto = null;
            _estado = null;
            _ultimoIntento = default;
            _enCurso = null;
            _leidas = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Enganchar()
        {
            SceneManager.sceneLoaded -= AlCargarEscena;
            SceneManager.sceneLoaded += AlCargarEscena;
            AlCargarEscena(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        private static void AlCargarEscena(Scene escena, LoadSceneMode modo)
        {
            if (!EsMenuORestaurante(escena.name)) return;
            AvisarMantenimiento();
            Revisar();
        }

        public static bool EsMenuORestaurante(string escena) => escena == "01_MainMenu" || escena == "02_Restaurant";

        private static bool EnModoQa() => Array.IndexOf(System.Environment.GetCommandLineArgs(), "-qaDir") >= 0;

        /// <summary>Lo que el dueño escribió en el panel. El aviso se encarga de no repetirlo.</summary>
        private static void AvisarMantenimiento()
        {
            if (!Application.isPlaying || EnModoQa() || Manifiesto == null) return;
            if (Manifiesto.mantenimiento.Length == 0 && AvisoSocialUI.ExistingInstance == null) return;
            var aviso = AvisoSocialUI.EnsureInstalled();
            if (aviso != null) aviso.AvisarServidor(Manifiesto.mantenimiento);
        }

        // ---------- Lo que ven los demás ----------

        /// <summary>Interruptores del servidor. Sin ninguna respuesta guardada valen true.</summary>
        public static bool VsActivo => Manifiesto == null || Manifiesto.vs_activo;
        public static bool CiudadActiva => Manifiesto == null || Manifiesto.ciudad_activa;

        public static bool HayVersionNueva =>
            Manifiesto != null && ContenidoLogica.CompararVersiones(Manifiesto.version_minima, Application.version) > 0;

        private static ManifiestoContenido Manifiesto
        {
            get
            {
                Cargar();
                return _manifiesto;
            }
        }

        public static string[] ClavesEscenarios() => ContenidoLogica.ClavesListas(Manifiesto, Imagenes);

        /// <summary>El escenario de esa clave, o null si aquí no está completo.</summary>
        public static EscenarioExtra Escenario(string clave)
        {
            if (Manifiesto == null) return null;
            foreach (var e in Manifiesto.escenarios)
            {
                if (ContenidoLogica.Clave(e) != clave || !ContenidoLogica.Guardado(Imagenes, e.dia)) continue;
                return new EscenarioExtra
                {
                    Nombre = e.nombre,
                    Publico = e.publico,
                    RutaDia = Path.Combine(Imagenes, ContenidoLogica.NombreArchivo(e.dia)),
                    RutaNoche = ContenidoLogica.Guardado(Imagenes, e.noche) ? Path.Combine(Imagenes, ContenidoLogica.NombreArchivo(e.noche)) : null
                };
            }
            return null;
        }

        public static List<NovedadRemota> Novedades()
        {
            var lista = new List<NovedadRemota>();
            if (Manifiesto != null)
                foreach (var n in Manifiesto.novedades)
                    if (ContenidoLogica.Vigente(n, DateTime.UtcNow)) lista.Add(n);
            return lista;
        }

        public static HashSet<string> NovedadesLeidas()
        {
            // En memoria: el contador del teléfono lo consulta cada segundo.
            if (_leidas == null) _leidas = new HashSet<string>(LeerJson<Leidas>(RutaLeidas)?.codigos ?? new List<string>());
            return new HashSet<string>(_leidas);
        }

        public static int NovedadesSinLeer()
        {
            var novedades = Novedades();
            if (novedades.Count == 0) return 0;
            var leidas = NovedadesLeidas();
            return novedades.FindAll(n => !leidas.Contains(n.codigo)).Count;
        }

        public static void MarcarLeidas(List<NovedadRemota> novedades)
        {
            var codigos = new List<string>();
            foreach (var n in novedades) codigos.Add(n.codigo);
            _leidas = new HashSet<string>(codigos);
            Guardar(RutaLeidas, JsonUtility.ToJson(new Leidas { codigos = codigos }));
        }

        public static Sprite CargarImagen(NovedadRemota n) =>
            n != null && ContenidoLogica.Guardado(Imagenes, n.imagen)
                ? CargarSprite(Path.Combine(Imagenes, ContenidoLogica.NombreArchivo(n.imagen)))
                : null;

        /// <summary>Quien lo pide lo libera con <see cref="Liberar"/>.</summary>
        public static Sprite CargarSprite(string ruta)
        {
            if (string.IsNullOrEmpty(ruta)) return null;
            byte[] datos;
            try { datos = File.ReadAllBytes(ruta); }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            var textura = new Texture2D(2, 2, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            if (!textura.LoadImage(datos, true))
            {
                Destruir(textura);
                return null;
            }
            return Sprite.Create(textura, new Rect(0f, 0f, textura.width, textura.height), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect);
        }

        public static void Liberar(Sprite sprite)
        {
            if (sprite == null) return;
            var textura = sprite.texture;
            Destruir(sprite);
            Destruir(textura);
        }

        private static void Destruir(UnityEngine.Object objeto)
        {
            if (objeto == null) return;
            if (Application.isPlaying) Destroy(objeto);
            else DestroyImmediate(objeto);
        }

        // ---------- Disco ----------

        /// <summary>Guarda una respuesta del servidor. Un manifiesto roto no reemplaza al anterior.</summary>
        public static bool Aplicar(string json, string etag, string servidor)
        {
            if (!ContenidoLogica.Leer(json, out ManifiestoContenido nuevo)) return false;
            Cargar();
            if (!Guardar(RutaManifiesto, json)) return false;
            _manifiesto = nuevo;
            _estado.etag = etag ?? "";
            _estado.servidor = servidor ?? "";
            Guardar(RutaEstado, JsonUtility.ToJson(_estado));
            return true;
        }

        private static void Cargar()
        {
            if (_estado != null) return;
            _estado = LeerJson<Estado>(RutaEstado) ?? new Estado();
            _manifiesto = null;
            // Lo guardado de otro servidor no vale (cambio de dirección).
            string actual = BackendConfig.UrlBase;
            if (_carpetaPruebas == null && actual.Length > 0 && _estado.servidor != actual)
            {
                _estado = new Estado();
                return;
            }
            try
            {
                if (File.Exists(RutaManifiesto) && ContenidoLogica.Leer(File.ReadAllText(RutaManifiesto), out ManifiestoContenido m)) _manifiesto = m;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        private static T LeerJson<T>(string ruta) where T : class
        {
            try { return File.Exists(ruta) ? JsonUtility.FromJson<T>(File.ReadAllText(ruta)) : null; }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (ArgumentException) { return null; }
        }

        private static bool Guardar(string ruta, string texto)
        {
            try
            {
                ContenidoLogica.EscribirAtomico(ruta, texto);
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        // ---------- Red ----------

        /// <param name="forzar">El jugador pidió reintentar: no respeta las esperas.</param>
        public static void Revisar(bool forzar = false, Action alTerminar = null)
        {
            if (!Application.isPlaying || _enCurso != null || !BackendConfig.HayServidor) return;
            if (forzar) EsperaServidor.Forzar();
            else if (!EsperaServidor.PuedeIntentar) return;
            Cargar();
            DateTime ahora = DateTime.UtcNow;
            if (!forzar && (!ContenidoLogica.TocaConsultar(_estado.consultado, ahora) || !ContenidoLogica.TocaConsultar(_ultimoIntento.Ticks, ahora))) return;
            _ultimoIntento = ahora;
            var go = new GameObject("ContenidoRemoto");
            DontDestroyOnLoad(go);
            _enCurso = go.AddComponent<ContenidoRemoto>();
            _enCurso._alTerminar = alTerminar;
            _enCurso.StartCoroutine(_enCurso.Sincronizar(BackendConfig.UrlBase));
        }

        private Action _alTerminar;

        private void OnDestroy()
        {
            if (_enCurso == this) _enCurso = null;
        }

        private IEnumerator Sincronizar(string servidor)
        {
            string url = servidor + "/api/v1/contenido/manifiesto?version=" + Uri.EscapeDataString(Application.version) +
                         "&plataforma=" + (Application.platform == RuntimePlatform.Android ? "android" : "pc");
            bool respondio = false;
            using (var pedido = UnityWebRequest.Get(url))
            {
                pedido.timeout = 8;
                pedido.redirectLimit = 0;
                if (_manifiesto != null && !string.IsNullOrEmpty(_estado.etag)) pedido.SetRequestHeader("If-None-Match", _estado.etag);
                var envio = Enviar(pedido);
                if (envio != null)
                {
                    yield return envio;
                    EsperaServidor.Registrar(pedido.responseCode);
                    if (pedido.responseCode == 304) respondio = _manifiesto != null;
                    else if (pedido.result == UnityWebRequest.Result.Success && pedido.responseCode == 200)
                        respondio = Aplicar(pedido.downloadHandler.text, pedido.GetResponseHeader("ETag"), servidor);
                    if (respondio && EsMenuORestaurante(SceneManager.GetActiveScene().name)) AvisarMantenimiento();
                }
            }

            if (respondio)
            {
                bool completo = true;
                var plan = ContenidoLogica.Planificar(_manifiesto);
                // Primero se hace espacio; con una pelea abierta se deja para otra vez.
                if (!Junta3UI.Abierta) ContenidoLogica.Limpiar(Imagenes, plan);
                foreach (var p in plan)
                {
                    if (ContenidoLogica.Guardado(Imagenes, p.Archivo)) continue;
                    if (!EsperaServidor.PuedeIntentar) { completo = false; break; }
                    if (!ContenidoLogica.ResolverUrl(servidor, p.Archivo.url, out string direccion)) continue;
                    string destino = Path.Combine(Imagenes, ContenidoLogica.NombreArchivo(p.Archivo));
                    string tmp = destino + ".tmp";
                    bool bajado = false;
                    using (var pedido = new UnityWebRequest(direccion, UnityWebRequest.kHttpVerbGET))
                    {
                        var envio = PrepararDescarga(pedido, tmp) ? Enviar(pedido) : null;
                        if (envio != null)
                        {
                            while (!envio.isDone)
                            {
                                if (pedido.downloadedBytes > (ulong)p.Archivo.bytes) pedido.Abort();
                                yield return null;
                            }
                            EsperaServidor.Registrar(pedido.responseCode);
                            bajado = pedido.result == UnityWebRequest.Result.Success && pedido.responseCode == 200;
                        }
                    }

                    bool bueno = false;
                    if (bajado)
                    {
                        ArchivoPlanificado actual = p;
                        var revision = Task.Run(() => ContenidoLogica.ValidarDescarga(tmp, actual.Archivo, actual.EsEscenario));
                        while (!revision.IsCompleted) yield return null;
                        bueno = revision.Status == TaskStatus.RanToCompletion && revision.Result;
                    }
                    if (!Terminar(tmp, destino, bueno)) completo = false;
                }

                // El plazo solo se cuenta cuando todo quedó al día.
                if (completo)
                {
                    _estado.consultado = DateTime.UtcNow.Ticks;
                    _estado.servidor = servidor;
                    Guardar(RutaEstado, JsonUtility.ToJson(_estado));
                }
            }
            var alTerminar = _alTerminar;
            _enCurso = null;
            alTerminar?.Invoke();
            Destroy(gameObject);
        }

        /// <summary>Null si Unity no deja salir el pedido (por ejemplo, http sin permiso).</summary>
        private static UnityWebRequestAsyncOperation Enviar(UnityWebRequest pedido)
        {
            try { return pedido.SendWebRequest(); }
            catch (InvalidOperationException) { return null; }
        }

        private static bool PrepararDescarga(UnityWebRequest pedido, string tmp)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(tmp));
                pedido.downloadHandler = new DownloadHandlerFile(tmp) { removeFileOnAbort = true };
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException || ex is ArgumentException) { return false; }
            pedido.timeout = 90;
            pedido.redirectLimit = 0;
            return true;
        }

        private static bool Terminar(string tmp, string destino, bool bueno)
        {
            try
            {
                if (bueno) ContenidoLogica.Reemplazar(tmp, destino);
                else if (File.Exists(tmp)) File.Delete(tmp);
                return bueno;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }
}
