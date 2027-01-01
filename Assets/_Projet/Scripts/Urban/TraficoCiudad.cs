using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Environment;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Administra la reserva de vehículos en la ciudad (hasta 6 en PC, 4 en celular, incluyendo
    /// colectivos y taxi), los colectivos negros de Línea 1 y Línea 2 (06:00–22:00), el despacho del
    /// taxi amarillo (24 horas) y el aviso contextual sin botones fijos en el HUD.
    /// Sin asignaciones por cuadro ni FindObjects en Update.
    /// </summary>
    public sealed class TraficoCiudad : MonoBehaviour
    {
        public static TraficoCiudad Instance { get; private set; }

        public const int MaxVehiculosPC = 6;
        public const int MaxVehiculosMovil = 4;
        public const float HoraInicioColectivo = 6f;
        public const float HoraFinColectivo = 22f;
        public const float TiempoEsperaTaxiSegundos = 30f;

        public readonly struct ParaderoLineaInfo
        {
            public readonly string StopId;
            public readonly string Nombre;
            public readonly Vector2 PosicionFallback;

            public ParaderoLineaInfo(string stopId, string nombre, Vector2 posicionFallback)
            {
                StopId = stopId;
                Nombre = nombre;
                PosicionFallback = posicionFallback;
            }
        }

        // Líneas fijas de colectivos negros usando los paraderos canónicos existentes
        // Línea 1 llega hasta la vereda de afuera del terminal sobre Arturo Prat (no entra).
        public static readonly ParaderoLineaInfo[] Linea1Paraderos =
        {
            new ParaderoLineaInfo("paradero_plaza", "Plaza Gabriela Mistral", new Vector2(88.25f, 14f)),
            new ParaderoLineaInfo("paradero_terminal", "Terminal de Buses (vereda Prat)", new Vector2(86f, -25f)),
            new ParaderoLineaInfo("paradero_hospital", "Hospital San Juan de Dios de Vicuña", new Vector2(72f, 180f))
        };

        public static readonly ParaderoLineaInfo[] Linea2Paraderos =
        {
            new ParaderoLineaInfo("paradero_plaza", "Plaza Gabriela Mistral", new Vector2(88.25f, 14f)),
            new ParaderoLineaInfo("paradero_restaurante", "Restaurante Villa del Chef", new Vector2(56f, -4.5f)),
            new ParaderoLineaInfo("paradero_subida_mirador", "Subida al Mirador", new Vector2(194.5f, 186f))
        };

        private static readonly string[] IdsAmbiente =
        {
            "auto_blanco",
            "auto_gris",
            "auto_rojo",
            "camioneta_azul",
            "micro",
            "bus_costa",
            "bus_norte"
        };

        public static IReadOnlyList<string> IdsTraficoAmbiente => IdsAmbiente;

        private readonly List<VehiculoCiudad> _pool = new List<VehiculoCiudad>(MaxVehiculosPC);
        private readonly List<VehiculoCiudad> _activos = new List<VehiculoCiudad>(MaxVehiculosPC);
        private readonly List<string> _idsAmbienteDisponibles = new List<string>(8);
        private readonly List<Vector2> _rutaBuffer = new List<Vector2>(24);
        private readonly Dictionary<string, FastTravelStop> _paraderosCacheados =
            new Dictionary<string, FastTravelStop>(StringComparer.OrdinalIgnoreCase);

        private float _nextSpawnCheckTime;
        private int _lineaColectivoCursor;
        private int _indiceVehiculoCursor;

        // Estado del taxi pedido por teléfono
        private VehiculoCiudad _taxiActivo;
        private GuiaCiudad.DestinoCiudad _taxiDestino;
        private bool _taxiEsperando;
        private float _taxiEsperaRestante;
        private bool _taxiBocinazoEmitido;
        private float _taxiTiempoEnCamino;
        private Vector2 _taxiPuntoRecogida;

        // Estado del colectivo detenido por el jugador
        private VehiculoCiudad _colectivoDetenido;
        private bool _menuColectivoAbierto;

        // UI contextual flotante (solo visible cuando aplica)
        private Canvas _uiCanvas;
        private GameObject _promptPanel;
        private Text _promptText;
        private Button _promptButton;
        private GameObject _colectivoMenuPanel;
        private RectTransform _colectivoMenuList;
        private Text _colectivoMenuTitle;
        private int _estadoPromptActual; // 0=ninguno, 1=parar colectivo, 2=subir taxi
        private VehiculoCiudad _colectivoCercano;
        private TipoEntrada? _ultimoTipoEntradaPrompt;
        private string _textoPromptColectivo;
        private string _textoPromptTaxi;

        public bool HayTaxiEnCamino => _taxiActivo != null && _taxiActivo.gameObject.activeInHierarchy;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterSceneHook()
        {
            SceneManager.sceneLoaded -= OnStaticSceneLoaded;
            SceneManager.sceneLoaded += OnStaticSceneLoaded;
        }

        public static bool DebeInstalarEnEscena(string nombreEscena)
        {
            return CiudadSecciones.EsEscenaCiudad(nombreEscena);
        }

        private static void OnStaticSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (DebeInstalarEnEscena(scene.name))
                EnsureInstalledInScene(scene);
        }

        public static TraficoCiudad EnsureInstalled()
        {
            Scene target = ResolverEscenaCiudadCargada();
            return EnsureInstalledInScene(target);
        }

        private static Scene ResolverEscenaCiudadCargada()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene s = SceneManager.GetSceneAt(i);
                if (s.IsValid() && s.isLoaded && DebeInstalarEnEscena(s.name))
                    return s;
            }
            return SceneManager.GetActiveScene();
        }

        private static TraficoCiudad EnsureInstalledInScene(Scene targetScene)
        {
            if (Instance != null)
            {
                MoverAEscenaCiudad(Instance.gameObject, targetScene);
                return Instance;
            }

            var existing = FindAnyObjectByType<TraficoCiudad>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                MoverAEscenaCiudad(existing.gameObject, targetScene);
                return existing;
            }

            var go = new GameObject("[TraficoCiudad]");
            MoverAEscenaCiudad(go, targetScene);
            Instance = go.AddComponent<TraficoCiudad>();
            return Instance;
        }

        private static void MoverAEscenaCiudad(GameObject go, Scene targetScene)
        {
            if (go == null || !targetScene.IsValid() || !targetScene.isLoaded) return;
            if (DebeInstalarEnEscena(targetScene.name) && go.scene != targetScene)
                SceneManager.MoveGameObjectToScene(go, targetScene);
        }

        public static bool EsDestinoDentroDeCiudad(GuiaCiudad.DestinoCiudad destino)
        {
            return destino != null && ViajeCiudad.EstaDentroDeLimitesCentro(destino.PuertaMundo);
        }

        public static int MaxVehiculosPermitido(bool esMovil) => esMovil ? MaxVehiculosMovil : MaxVehiculosPC;

        public static bool ColectivoDisponibleEnHora(float hora)
        {
            float h = Mathf.Repeat(hora, 24f);
            return h >= HoraInicioColectivo && h < HoraFinColectivo;
        }

        public static int ObjetivoVehiculosAmbiente(float hora, int maxTotal)
        {
            if (maxTotal <= 0) return 0;
            return DayPhaseSchedule.AreLightsOn(hora) ? Mathf.Max(1, maxTotal / 2) : maxTotal;
        }

        public static ParaderoLineaInfo[] ObtenerParaderosLinea(int linea)
        {
            return linea == 2 ? Linea2Paraderos : Linea1Paraderos;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            InicializarPool();
            RefrescarParaderosCacheados();
            ConstruirUIContextual();
        }

        private void OnEnable()
        {
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDisable()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RefrescarParaderosCacheados();
        }

        private void InicializarPool()
        {
            _idsAmbienteDisponibles.Clear();
            for (int i = 0; i < IdsAmbiente.Length; i++)
            {
                if (VehiculoCiudad.TieneSpritesValidos(IdsAmbiente[i]))
                    _idsAmbienteDisponibles.Add(IdsAmbiente[i]);
            }

            for (int i = 0; i < MaxVehiculosPC; i++)
            {
                var go = new GameObject($"VehiculoPool_{i:00}");
                go.transform.SetParent(transform, false);
                go.SetActive(false);
                var veh = go.AddComponent<VehiculoCiudad>();
                _pool.Add(veh);
            }
        }

        public void RefrescarParaderosCacheados()
        {
            _paraderosCacheados.Clear();
            FastTravelStop[] stops = FindObjectsByType<FastTravelStop>(FindObjectsInactive.Include);
            for (int i = 0; i < stops.Length; i++)
            {
                if (stops[i] != null && !string.IsNullOrEmpty(stops[i].stopId))
                    _paraderosCacheados[stops[i].stopId] = stops[i];
            }
        }

        public Vector2 ResolverPosicionParadero(ParaderoLineaInfo info)
        {
            // La parada de la plaza para colectivos es siempre la de Arturo Prat.
            if (string.Equals(info.StopId, "paradero_plaza", StringComparison.OrdinalIgnoreCase))
                return ParaderosCiudad.PuntoColectivosPosicion;

            if (_paraderosCacheados.TryGetValue(info.StopId, out FastTravelStop stop) && stop != null)
            {
                Vector2 pos = stop.ArrivalPosition;
                if (ViajeCiudad.EstaDentroDeLimitesCentro(pos))
                    return pos;
            }
            return info.PosicionFallback;
        }

        public static bool EsParadaActual(Vector2 posicionJugador, Vector2 posicionParada, float radioCasillas = 15f)
        {
            return (posicionJugador - posicionParada).sqrMagnitude < radioCasillas * radioCasillas;
        }

        private VehiculoCiudad ObtenerDelPool()
        {
            for (int i = 0; i < _pool.Count; i++)
            {
                if (!_pool[i].gameObject.activeSelf)
                {
                    _pool[i].gameObject.SetActive(true);
                    _activos.Add(_pool[i]);
                    return _pool[i];
                }
            }
            return null;
        }

        private void DevolverAlPool(VehiculoCiudad veh)
        {
            if (veh == null) return;
            veh.EstablecerDetencionServicio(false);
            veh.gameObject.SetActive(false);
            _activos.Remove(veh);
            if (_taxiActivo == veh)
            {
                _taxiActivo = null;
                _taxiDestino = null;
                _taxiEsperando = false;
                _taxiBocinazoEmitido = false;
            }
            if (_colectivoDetenido == veh)
            {
                _colectivoDetenido = null;
                CerrarMenuColectivo();
            }
        }

        private void Update()
        {
            ProcesarAtrasColectivo();
            ActualizarVehiculosActivos();
            ActualizarTaxi();
            ActualizarColectivoDetenido();
            ActualizarPromptContextual();

            if (Time.unscaledTime >= _nextSpawnCheckTime)
            {
                _nextSpawnCheckTime = Time.unscaledTime + 1.25f;
                MantenerTraficoYColectivos();
            }
        }

        private void ActualizarVehiculosActivos()
        {
            CiudadSeccionLoader loader = CiudadSeccionLoader.Instance;
            Camera cam = MainCameraCache.Get();
            Vector2 camPos = cam != null ? (Vector2)cam.transform.position : Vector2.zero;

            for (int i = _activos.Count - 1; i >= 0; i--)
            {
                VehiculoCiudad v = _activos[i];
                if (v == null || !v.gameObject.activeSelf)
                {
                    _activos.RemoveAt(i);
                    continue;
                }

                Vector2 pos = v.transform.position;

                // Si lleva más de 12 s detenido por vehículos y está fuera de la vista de la cámara, volver al pool (salvo el taxi pedido)
                if (v != _taxiActivo && v.TiempoDetenidoPorVehiculo > 12f && !EstaEnVistaCamara(pos, cam))
                {
                    DevolverAlPool(v);
                    continue;
                }

                // Si salió de las secciones cargadas y está lejos de la cámara, guardar en pool
                if (v != _taxiActivo && loader != null && loader.LoadedSections.Count > 0)
                {
                    CiudadSecciones.SeccionInfo sec = CiudadSecciones.SeccionEn(pos);
                    bool enSeccionCargada = sec != null && ContieneSeccion(loader.LoadedSections, sec.Id);
                    if (!enSeccionCargada && (pos - camPos).sqrMagnitude > 45f * 45f)
                    {
                        DevolverAlPool(v);
                        continue;
                    }
                }

                if (v.RutaTerminada)
                {
                    if (v.EsColectivo)
                    {
                        AvanzarRutaColectivo(v);
                    }
                    else if (v != _taxiActivo)
                    {
                        DevolverAlPool(v);
                    }
                }
            }
        }

        private static bool EstaEnVistaCamara(Vector2 pos, Camera cam)
        {
            if (cam == null) return false;
            if (cam.orthographic)
            {
                float halfH = cam.orthographicSize + 2f;
                float halfW = halfH * Mathf.Max(0.5f, cam.aspect);
                Vector2 camPos = cam.transform.position;
                return Mathf.Abs(pos.x - camPos.x) <= halfW && Mathf.Abs(pos.y - camPos.y) <= halfH;
            }
            Vector3 vp = cam.WorldToViewportPoint(new Vector3(pos.x, pos.y, 0f));
            return vp.z > 0f && vp.x >= -0.05f && vp.x <= 1.05f && vp.y >= -0.05f && vp.y <= 1.05f;
        }

        private static bool ContieneSeccion(IReadOnlyCollection<string> cargadas, string id)
        {
            foreach (string s in cargadas)
            {
                if (string.Equals(s, id, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }

        private void MantenerTraficoYColectivos()
        {
            int maxTotal = MaxVehiculosPermitido(MobileTouchControlsUI.IsMobilePlatform());
            float hora = DayPhaseSchedule.GetCurrentHour();

            // 1. Colectivo negro obligatorio entre 06:00 y 22:00
            if (ColectivoDisponibleEnHora(hora) && VehiculoCiudad.TieneSpritesValidos("colectivo"))
            {
                bool hayColectivo = false;
                for (int i = 0; i < _activos.Count; i++)
                {
                    if (_activos[i].EsColectivo)
                    {
                        hayColectivo = true;
                        break;
                    }
                }

                if (!hayColectivo && _activos.Count < maxTotal)
                    SpawnearColectivo();
            }

            // 2. Autos ambientales (menos de noche)
            int objetivo = ObjetivoVehiculosAmbiente(hora, maxTotal);
            if (_activos.Count < objetivo && _idsAmbienteDisponibles.Count > 0)
                SpawnearVehiculoAmbiente();
        }

        private void SpawnearColectivo()
        {
            int linea = (_lineaColectivoCursor % 2) + 1;
            _lineaColectivoCursor++;
            ParaderoLineaInfo[] paraderos = ObtenerParaderosLinea(linea);

            // Los colectivos que rondan parten y terminan su vuelta en el punto de colectivos de la plaza.
            Vector2 origen = ParaderosCiudad.PuntoColectivosPosicion;
            for (int i = 0; i < _activos.Count; i++)
            {
                if (_activos[i] != null && ((Vector2)_activos[i].transform.position - origen).sqrMagnitude < 36f)
                    return;
            }
            int destIdx = paraderos.Length > 1 ? 1 : 0;
            Vector2 dest = ResolverPosicionParadero(paraderos[destIdx]);
            RedVialCiudad.CalcularRuta(origen, dest, _rutaBuffer);
            if (_rutaBuffer.Count < 2) return;

            VehiculoCiudad col = ObtenerDelPool();
            if (col == null) return;

            col.LineaColectivo = linea;
            col.IndiceDestinoColectivo = destIdx;
            col.Configurar("colectivo", _rutaBuffer, 5.5f);
        }

        private void AvanzarRutaColectivo(VehiculoCiudad col)
        {
            ParaderoLineaInfo[] paraderos = ObtenerParaderosLinea(col.LineaColectivo);
            col.IndiceDestinoColectivo = (col.IndiceDestinoColectivo + 1) % paraderos.Length;
            Vector2 siguiente = col.IndiceDestinoColectivo == 0
                ? ParaderosCiudad.PuntoColectivosPosicion
                : ResolverPosicionParadero(paraderos[col.IndiceDestinoColectivo]);
            RedVialCiudad.CalcularRuta(col.transform.position, siguiente, _rutaBuffer);
            if (_rutaBuffer.Count >= 2)
                col.AsignarRuta(_rutaBuffer);
            else
                DevolverAlPool(col);
        }

        private void SpawnearVehiculoAmbiente()
        {
            string id = _idsAmbienteDisponibles[_indiceVehiculoCursor % _idsAmbienteDisponibles.Count];
            _indiceVehiculoCursor++;

            Vector2 origen = ResolverSpawnFueraDeCamara(out bool valido);
            if (!valido) return;

            var vx = RedVialCiudad.EjesVerticalesOrdenados;
            var hy = RedVialCiudad.EjesHorizontalesOrdenados;
            Vector2 destino = new Vector2(
                vx[UnityEngine.Random.Range(0, vx.Count)],
                hy[UnityEngine.Random.Range(0, hy.Count)]);

            RedVialCiudad.CalcularRuta(origen, destino, _rutaBuffer);
            if (_rutaBuffer.Count < 2) return;

            VehiculoCiudad v = ObtenerDelPool();
            if (v == null) return;
            v.LineaColectivo = 0;
            v.Configurar(id, _rutaBuffer, 6.5f);
        }

        private Vector2 ResolverSpawnFueraDeCamara(out bool valido)
        {
            valido = false;
            PlayerController player = PlayerController.Instance;
            Vector2 playerPos = player != null ? (Vector2)player.transform.position : new Vector2(56f, -5.6f);
            Camera cam = MainCameraCache.Get();
            Vector2 camPos = cam != null ? (Vector2)cam.transform.position : playerPos;

            float minDistCam = cam != null && cam.orthographic ? cam.orthographicSize * cam.aspect + 6f : 22f;
            float minDistCamSq = minDistCam * minDistCam;
            const float minDistJugadorSq = 14f * 14f;

            var vx = RedVialCiudad.EjesVerticalesOrdenados;
            var hy = RedVialCiudad.EjesHorizontalesOrdenados;
            CiudadSeccionLoader loader = CiudadSeccionLoader.Instance;

            for (int intento = 0; intento < 16; intento++)
            {
                Vector2 cand = new Vector2(
                    vx[UnityEngine.Random.Range(0, vx.Count)],
                    hy[UnityEngine.Random.Range(0, hy.Count)]);

                if ((cand - playerPos).sqrMagnitude < minDistJugadorSq) continue;
                if ((cand - camPos).sqrMagnitude < minDistCamSq) continue;
                if (ParaderosCiudad.EstaEnZonaParadero(cand)) continue;

                if (loader != null && loader.LoadedSections.Count > 0)
                {
                    CiudadSecciones.SeccionInfo sec = CiudadSecciones.SeccionEn(cand);
                    if (sec == null || !ContieneSeccion(loader.LoadedSections, sec.Id))
                        continue;
                }

                Vector2 spawnPos = RedVialCiudad.PuntoDePistaMasCercano(cand);
                if (EstaEnVistaCamara(spawnPos, cam)) continue;

                // Verificar que no haya otro vehículo cerca al aparecer
                bool ocupado = false;
                for (int i = 0; i < _activos.Count; i++)
                {
                    if (((Vector2)_activos[i].transform.position - spawnPos).sqrMagnitude < 64f)
                    {
                        ocupado = true;
                        break;
                    }
                }
                if (ocupado) continue;

                valido = true;
                return spawnPos;
            }

            return Vector2.zero;
        }

        // =====================================================================
        // TAXI AMARILLO (24 HORAS, LLAMADO POR TELÉFONO)
        // =====================================================================

        public bool PedirTaxi(GuiaCiudad.DestinoCiudad destino)
        {
            if (destino == null || HayTaxiEnCamino) return false;
            if (!VehiculoCiudad.TieneSpritesValidos("taxi"))
            {
                // Si aún no hay sprites del taxi, no mostrar cuadro blanco ni bloquear.
                return false;
            }

            PlayerController player = PlayerController.Instance;
            Vector2 playerPos = player != null ? (Vector2)player.transform.position : new Vector2(56f, -5.6f);
            Vector2 puntoRecogida = RedVialCiudad.PuntoDePistaMasCercano(playerPos);

            // El taxi pedido por teléfono sale desde el punto de taxis de la plaza (Gabriela Mistral x ~79)
            Vector2 spawn = ParaderosCiudad.PuntoTaxisPosicion;
            RedVialCiudad.CalcularRuta(spawn, puntoRecogida, _rutaBuffer);
            if (_rutaBuffer.Count < 2) return false;

            float largoRuta = 0f;
            for (int i = 1; i < _rutaBuffer.Count; i++)
                largoRuta += Vector2.Distance(_rutaBuffer[i - 1], _rutaBuffer[i]);

            float tiempoObjetivo = UnityEngine.Random.Range(5.5f, 9.0f);
            float vel = Mathf.Clamp(largoRuta / tiempoObjetivo, 5.5f, 12f);

            VehiculoCiudad taxi = ObtenerDelPool();
            if (taxi == null)
            {
                // Liberar un auto ambiental si el pool estaba lleno
                for (int i = 0; i < _activos.Count; i++)
                {
                    if (!_activos[i].EsColectivo && !_activos[i].EsTaxi)
                    {
                        DevolverAlPool(_activos[i]);
                        taxi = ObtenerDelPool();
                        break;
                    }
                }
            }
            if (taxi == null) return false;

            taxi.LineaColectivo = 0;
            taxi.Configurar("taxi", _rutaBuffer, vel);
            _taxiActivo = taxi;
            _taxiDestino = destino;
            _taxiEsperando = false;
            _taxiEsperaRestante = TiempoEsperaTaxiSegundos;
            _taxiBocinazoEmitido = false;
            _taxiTiempoEnCamino = 0f;
            _taxiPuntoRecogida = puntoRecogida;
            return true;
        }

        private static Vector2 ElegirSpawnTaxi(Vector2 puntoRecogida)
        {
            var vx = RedVialCiudad.EjesVerticalesOrdenados;
            var hy = RedVialCiudad.EjesHorizontalesOrdenados;
            Vector2 mejor = new Vector2(vx[0], hy[0]);
            float mejorDiff = float.MaxValue;

            for (int ix = 0; ix < vx.Count; ix++)
            {
                for (int iy = 0; iy < hy.Count; iy++)
                {
                    Vector2 c = new Vector2(vx[ix], hy[iy]);
                    float d = Vector2.Distance(c, puntoRecogida);
                    if (d < 28f || d > 75f) continue;
                    float diff = Mathf.Abs(d - 48f);
                    if (diff < mejorDiff)
                    {
                        mejorDiff = diff;
                        mejor = c;
                    }
                }
            }
            return mejor;
        }

        private void ActualizarTaxi()
        {
            if (_taxiActivo == null) return;

            if (!_taxiEsperando)
            {
                if (_taxiActivo.RutaTerminada)
                {
                    _taxiEsperando = true;
                    _taxiEsperaRestante = TiempoEsperaTaxiSegundos;
                    if (!_taxiBocinazoEmitido)
                    {
                        _taxiBocinazoEmitido = true;
                        if (AudioManager.Instance != null)
                            AudioManager.Instance.PlayTouchPop(0.85f, 0.72f);
                    }
                    return;
                }

                _taxiTiempoEnCamino += Time.deltaTime;
                if (_taxiTiempoEnCamino >= 40f)
                {
                    Camera cam = MainCameraCache.Get();
                    if (!EstaEnVistaCamara(_taxiPuntoRecogida, cam))
                    {
                        RedVialCiudad.PuntoDePistaMasCercano(_taxiPuntoRecogida, Vector2.zero, out Vector2 dirPista);
                        Vector2 puntoEnPista = RedVialCiudad.PuntoDePistaMasCercano(_taxiPuntoRecogida, dirPista, out _);
                        _taxiActivo.AsignarRuta(new[] { puntoEnPista });
                        _taxiActivo.transform.position = new Vector3(puntoEnPista.x, puntoEnPista.y, 0f);
                        _taxiActivo.ForzarDireccionVisual(dirPista);
                        _taxiEsperando = true;
                        _taxiEsperaRestante = TiempoEsperaTaxiSegundos;
                        if (!_taxiBocinazoEmitido)
                        {
                            _taxiBocinazoEmitido = true;
                            if (AudioManager.Instance != null)
                                AudioManager.Instance.PlayTouchPop(0.85f, 0.72f);
                        }
                    }
                    else
                    {
                        DevolverAlPool(_taxiActivo);
                        if (HUDController.Instance != null)
                            HUDController.Instance.ShowNotification("El taxi no pudo llegar por el tráfico. Puedes volver a llamarlo.", 4f);
                    }
                }
            }
            else if (_taxiEsperando)
            {
                _taxiEsperaRestante -= Time.deltaTime;
                if (_taxiEsperaRestante <= 0f)
                {
                    // Se va sin cobrar
                    DevolverAlPool(_taxiActivo);
                }
            }
        }

        private void SubirAlTaxi()
        {
            if (_taxiActivo == null || !_taxiEsperando || _taxiDestino == null) return;
            GuiaCiudad.DestinoCiudad dest = _taxiDestino;
            VehiculoCiudad taxi = _taxiActivo;

            if (ViajeCiudad.IniciarViaje(dest.Nombre, dest.PuertaMundo, ChileEconomyPrices.TarifaTaxiClp, onComplete: () =>
            {
                if (taxi != null) DevolverAlPool(taxi);
            }))
            {
                DevolverAlPool(taxi);
            }
        }

        // =====================================================================
        // COLECTIVOS NEGROS Y MENÚ DE DESTINOS
        // =====================================================================

        private void ActualizarColectivoDetenido()
        {
            if (_colectivoDetenido == null) return;
            PlayerController player = PlayerController.Instance;
            if (player == null ||
                ((Vector2)player.transform.position - (Vector2)_colectivoDetenido.transform.position).sqrMagnitude > 7.5f * 7.5f)
            {
                _colectivoDetenido.EstablecerDetencionServicio(false);
                _colectivoDetenido = null;
                CerrarMenuColectivo();
            }
        }

        private void HacerPararColectivo(VehiculoCiudad col)
        {
            if (col == null) return;
            _colectivoDetenido = col;
            col.EstablecerDetencionServicio(true);
            AbrirMenuColectivo(col.LineaColectivo);
        }

        private void ActualizarPromptContextual()
        {
            if (_promptPanel == null) return;

            if (ViajeCiudad.ViajeEnCurso || _menuColectivoAbierto || UIInputFocusGuard.BlocksWorldMovementAndCamera)
            {
                if (_promptPanel.activeSelf) _promptPanel.SetActive(false);
                _estadoPromptActual = 0;
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null)
            {
                if (_promptPanel.activeSelf) _promptPanel.SetActive(false);
                _estadoPromptActual = 0;
                return;
            }

            Vector2 pPos = player.transform.position;

            // 1. Prioridad: Taxi esperando al jugador
            if (_taxiActivo != null && _taxiEsperando &&
                ((Vector2)_taxiActivo.transform.position - pPos).sqrMagnitude <= 4.5f * 4.5f)
            {
                MostrarPrompt(2);
                if (SePulsoAccionPrompt())
                    EjecutarAccionPromptActual();
                return;
            }

            // 2. Colectivo negro cercano cuando el jugador está junto a la calle
            VehiculoCiudad mejorCol = null;
            float mejorDistSq = 5.0f * 5.0f;
            for (int i = 0; i < _activos.Count; i++)
            {
                VehiculoCiudad v = _activos[i];
                if (!v.EsColectivo) continue;
                float d2 = ((Vector2)v.transform.position - pPos).sqrMagnitude;
                if (d2 <= mejorDistSq)
                {
                    mejorDistSq = d2;
                    mejorCol = v;
                }
            }

            if (mejorCol != null)
            {
                _colectivoCercano = mejorCol;
                MostrarPrompt(1);
                if (SePulsoAccionPrompt())
                    EjecutarAccionPromptActual();
                return;
            }

            if (_promptPanel.activeSelf) _promptPanel.SetActive(false);
            _estadoPromptActual = 0;
        }

        private bool RecalcularTextosPromptSiNecesario()
        {
            TipoEntrada tipo = EntradaActual.Tipo;
            if (_ultimoTipoEntradaPrompt.HasValue && _ultimoTipoEntradaPrompt.Value == tipo && _textoPromptColectivo != null)
                return false;

            _ultimoTipoEntradaPrompt = tipo;
            string sufijo = tipo == TipoEntrada.Mando
                ? " [A]"
                : tipo == TipoEntrada.Pantalla ? " [Tocar]" : " [E]";
            _textoPromptColectivo = $"Hacer parar el coleto ({ChileanCurrency.Format(ChileEconomyPrices.TarifaColectivoClp)}){sufijo}";
            _textoPromptTaxi = $"Subir al taxi ({ChileanCurrency.Format(ChileEconomyPrices.TarifaTaxiClp)}){sufijo}";
            return true;
        }

        private void MostrarPrompt(int estado)
        {
            if (!_promptPanel.activeSelf) _promptPanel.SetActive(true);
            bool cambioTipo = RecalcularTextosPromptSiNecesario();
            if (_estadoPromptActual != estado || cambioTipo)
            {
                _estadoPromptActual = estado;
                _promptText.text = estado == 2 ? _textoPromptTaxi : _textoPromptColectivo;
            }
        }

        private void EjecutarAccionPromptActual()
        {
            if (_estadoPromptActual == 2) SubirAlTaxi();
            else if (_estadoPromptActual == 1 && _colectivoCercano != null) HacerPararColectivo(_colectivoCercano);
        }

        private static bool SePulsoAccionPrompt()
        {
            bool pulsado = Input.GetKeyDown(KeyCode.E);
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current?.eKey.wasPressedThisFrame == true)
                pulsado = true;
            if (UnityEngine.InputSystem.Gamepad.current?.buttonSouth.wasPressedThisFrame == true)
                pulsado = true;
#endif
            return pulsado;
        }

        private void ConstruirUIContextual()
        {
            var canvasGo = new GameObject("TraficoContextualCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _uiCanvas = canvasGo.GetComponent<Canvas>();
            _uiCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _uiCanvas.sortingOrder = 120;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice")
                ?? Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice");
            Sprite woodFrame = Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice")
                ?? Resources.Load<Sprite>("VillaDelChef/UIEnhancement/Panels/frame_wood_9slice");

            // Aviso contextual inferior centrado (no es botón fijo del HUD: solo aparece al lado del vehículo)
            _promptPanel = new GameObject("TransportePromptPanel", typeof(RectTransform), typeof(Image), typeof(Button));
            _promptPanel.transform.SetParent(canvasGo.transform, false);
            var prt = _promptPanel.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 0f);
            prt.anchorMax = new Vector2(0.5f, 0f);
            prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0f, 130f);
            prt.sizeDelta = new Vector2(480f, 58f);

            var pImg = _promptPanel.GetComponent<Image>();
            if (parchment != null)
            {
                pImg.sprite = parchment;
                pImg.type = Image.Type.Sliced;
            }
            pImg.color = new Color(1.0f, 0.96f, 0.86f, 0.98f);
            AgregarMarcoMadera(_promptPanel.transform, woodFrame);

            _promptButton = _promptPanel.GetComponent<Button>();
            _promptButton.targetGraphic = pImg;
            _promptButton.onClick.AddListener(EjecutarAccionPromptActual);

            var txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(_promptPanel.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(18f, 6f);
            trt.offsetMax = new Vector2(-18f, -6f);
            _promptText = txtGo.GetComponent<Text>();
            _promptText.font = UIFontHelper.GetCozyFont();
            _promptText.fontSize = 18;
            _promptText.fontStyle = FontStyle.Bold;
            _promptText.color = new Color(0.14f, 0.09f, 0.04f, 1f);
            _promptText.alignment = TextAnchor.MiddleCenter;
            _promptText.raycastTarget = false;
            _promptPanel.SetActive(false);

            // Menú compacto de destinos del colectivo
            _colectivoMenuPanel = new GameObject("ColectivoMenuPanel", typeof(RectTransform), typeof(Image));
            _colectivoMenuPanel.transform.SetParent(canvasGo.transform, false);
            var mrt = _colectivoMenuPanel.GetComponent<RectTransform>();
            mrt.anchorMin = new Vector2(0.5f, 0.5f);
            mrt.anchorMax = new Vector2(0.5f, 0.5f);
            mrt.pivot = new Vector2(0.5f, 0.5f);
            mrt.sizeDelta = new Vector2(440f, 340f);

            var mImg = _colectivoMenuPanel.GetComponent<Image>();
            if (parchment != null)
            {
                mImg.sprite = parchment;
                mImg.type = Image.Type.Sliced;
            }
            mImg.color = new Color(0.98f, 0.95f, 0.86f, 0.99f);
            AgregarMarcoMadera(_colectivoMenuPanel.transform, woodFrame);

            var vlg = _colectivoMenuPanel.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(20, 20, 20, 18);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var titleGo = new GameObject("Title", typeof(RectTransform), typeof(Text));
            titleGo.transform.SetParent(_colectivoMenuPanel.transform, false);
            titleGo.AddComponent<LayoutElement>().minHeight = 38f;
            _colectivoMenuTitle = titleGo.GetComponent<Text>();
            _colectivoMenuTitle.font = UIFontHelper.GetCozyFont();
            _colectivoMenuTitle.fontSize = 20;
            _colectivoMenuTitle.fontStyle = FontStyle.Bold;
            _colectivoMenuTitle.color = new Color(0.14f, 0.09f, 0.04f, 1f);
            _colectivoMenuTitle.alignment = TextAnchor.MiddleCenter;
            _colectivoMenuTitle.raycastTarget = false;

            var listGo = new GameObject("DestinosList", typeof(RectTransform));
            listGo.transform.SetParent(_colectivoMenuPanel.transform, false);
            _colectivoMenuList = listGo.GetComponent<RectTransform>();
            var lvlg = listGo.AddComponent<VerticalLayoutGroup>();
            lvlg.spacing = 8f;
            lvlg.childControlWidth = true;
            lvlg.childControlHeight = true;
            lvlg.childForceExpandWidth = true;
            lvlg.childForceExpandHeight = false;

            CrearBotonCerrarMenu(_colectivoMenuPanel.transform, () =>
            {
                if (_colectivoDetenido != null)
                {
                    _colectivoDetenido.EstablecerDetencionServicio(false);
                    _colectivoDetenido = null;
                }
                CerrarMenuColectivo();
            });

            _colectivoMenuPanel.SetActive(false);
        }

        private static void AgregarMarcoMadera(Transform parent, Sprite woodFrame)
        {
            if (woodFrame == null) return;
            var borderObj = new GameObject("WoodBorder", typeof(RectTransform), typeof(Image));
            borderObj.transform.SetParent(parent, false);
            var le = borderObj.AddComponent<LayoutElement>();
            le.ignoreLayout = true;
            var brt = borderObj.GetComponent<RectTransform>();
            brt.anchorMin = Vector2.zero;
            brt.anchorMax = Vector2.one;
            brt.offsetMin = new Vector2(-3f, -3f);
            brt.offsetMax = new Vector2(3f, 3f);
            var bImg = borderObj.GetComponent<Image>();
            bImg.sprite = woodFrame;
            bImg.type = Image.Type.Sliced;
            bImg.fillCenter = false;
            bImg.pixelsPerUnitMultiplier = 2.5f;
            bImg.color = new Color(0.55f, 0.34f, 0.16f, 0.98f);
            bImg.raycastTarget = false;
            borderObj.transform.SetAsFirstSibling();
        }

        private static void CrearBotonCerrarMenu(Transform parent, Action onClose)
        {
            var closeGo = new GameObject("CloseBtn", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            closeGo.transform.SetParent(parent, false);
            closeGo.GetComponent<LayoutElement>().ignoreLayout = true;
            var crt = closeGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(1f, 1f);
            crt.anchorMax = new Vector2(1f, 1f);
            crt.pivot = new Vector2(1f, 1f);
            crt.sizeDelta = new Vector2(44f, 44f);
            crt.anchoredPosition = new Vector2(-10f, -10f);

            var img = closeGo.GetComponent<Image>();
            Sprite danger = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice")
                ?? Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger");
            if (danger != null)
            {
                img.sprite = danger;
                img.type = Image.Type.Sliced;
            }
            img.color = new Color(0.88f, 0.24f, 0.20f, 1f);

            var btn = closeGo.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClose?.Invoke());

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(closeGo.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
            var txt = txtGo.GetComponent<Text>();
            txt.font = UIFontHelper.GetCozyFont();
            txt.text = "✕";
            txt.fontSize = 20;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
            closeGo.transform.SetAsLastSibling();
        }

        public void AbrirMenuColectivoParaLinea(int linea)
        {
            _colectivoDetenido = null;
            AbrirMenuColectivo(linea == 2 ? 2 : 1);
        }

        private void AbrirMenuColectivo(int linea)
        {
            if (_colectivoMenuPanel == null) return;
            _menuColectivoAbierto = true;
            _colectivoMenuTitle.text = $"Coleto Línea {linea} · {ChileanCurrency.Format(ChileEconomyPrices.TarifaColectivoClp)}";

            for (int i = _colectivoMenuList.childCount - 1; i >= 0; i--)
                Destroy(_colectivoMenuList.GetChild(i).gameObject);

            PlayerController player = PlayerController.Instance;
            Vector2 posJugador = player != null ? (Vector2)player.transform.position : Vector2.zero;

            ParaderoLineaInfo[] paraderos = ObtenerParaderosLinea(linea);
            for (int i = 0; i < paraderos.Length; i++)
            {
                ParaderoLineaInfo p = paraderos[i];
                Vector2 posDestino = ResolverPosicionParadero(p);
                if (player != null && EsParadaActual(posJugador, posDestino))
                    continue;
                CrearBotonMenuColectivo(_colectivoMenuList, p.Nombre, new Color(0.16f, 0.45f, 0.25f, 1f), () =>
                {
                    VehiculoCiudad col = _colectivoDetenido;
                    CerrarMenuColectivo();
                    if (col != null)
                    {
                        col.EstablecerDetencionServicio(false);
                        _colectivoDetenido = null;
                    }
                    ViajeCiudad.IniciarViaje(p.Nombre, posDestino, ChileEconomyPrices.TarifaColectivoClp);
                }, Color.white);
            }

            _colectivoMenuPanel.SetActive(true);
            EscapeRouter.Register(this, () =>
            {
                if (_colectivoDetenido != null)
                {
                    _colectivoDetenido.EstablecerDetencionServicio(false);
                    _colectivoDetenido = null;
                }
                CerrarMenuColectivo();
            });
            UIInputFocusGuard.EnsureModalSelection(_colectivoMenuPanel);
        }

        public bool MenuColectivoAbierto => _menuColectivoAbierto && _colectivoMenuPanel != null && _colectivoMenuPanel.activeInHierarchy;

        /// <summary>Atrás hace lo mismo que la X: suelta el colectivo detenido y cierra la lista.</summary>
        public bool ProcesarAtrasColectivo(bool? pulsado = null)
        {
            if (!MenuColectivoAbierto || UIInputFocusGuard.IsPhoneBlockingWorld || !UIInputFocusGuard.TomarAtras(pulsado)) return false;
            if (_colectivoDetenido != null)
            {
                _colectivoDetenido.EstablecerDetencionServicio(false);
                _colectivoDetenido = null;
            }
            CerrarMenuColectivo();
            return true;
        }

        private void CerrarMenuColectivo()
        {
            if (!_menuColectivoAbierto) return;
            _menuColectivoAbierto = false;
            EscapeRouter.Unregister(this);
            if (_colectivoMenuPanel != null)
                _colectivoMenuPanel.SetActive(false);
        }

        private static void CrearBotonMenuColectivo(Transform parent, string label, Color bg, Action onClick, Color? textColor = null)
        {
            var go = new GameObject("Btn_" + label, typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
            go.transform.SetParent(parent, false);
            var le = go.GetComponent<LayoutElement>();
            le.minHeight = 46f;
            le.preferredHeight = 46f;

            var img = go.GetComponent<Image>();
            Sprite btnSprite = Resources.Load<Sprite>("UI/Phone/ui_phone_card_9slice")
                ?? Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (btnSprite != null)
            {
                img.sprite = btnSprite;
                img.type = Image.Type.Sliced;
            }
            img.color = bg;

            var btn = go.GetComponent<Button>();
            btn.targetGraphic = img;
            btn.onClick.AddListener(() => onClick?.Invoke());

            var txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(go.transform, false);
            var trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(12f, 4f);
            trt.offsetMax = new Vector2(-12f, -4f);

            var txt = txtGo.GetComponent<Text>();
            txt.font = UIFontHelper.GetCozyFont();
            txt.fontSize = 18;
            txt.fontStyle = FontStyle.Bold;
            txt.color = textColor ?? new Color(0.14f, 0.09f, 0.04f, 1f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = label;
            txt.raycastTarget = false;
        }
    }
}
