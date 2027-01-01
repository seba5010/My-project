using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Environment;

namespace VillaDelChef.URBAN
{
    public enum VistaVehiculo
    {
        Lado = 0,
        LadoIzq = 1,
        Frente = 2,
        Atras = 3
    }

    /// <summary>
    /// Controla un vehículo urbano sobre la red vial de Vicuña:
    /// aceleración/frenado suave, detección de obstáculos (otros vehículos, jugador y peatones)
    /// sin atropellar ni empujar, cambio de vista en esquinas, animación de ruedas por distancia
    /// recorrida, sortingOrder por Y y variante nocturna con focos.
    /// </summary>
    public sealed class VehiculoCiudad : MonoBehaviour
    {
        public static readonly string[] IdsValidos =
        {
            "taxi",
            "colectivo",
            "colectivo_rural",
            "auto_blanco",
            "auto_gris",
            "auto_rojo",
            "camioneta_azul",
            "micro",
            "bus_costa",
            "bus_norte"
        };

        private static readonly string[] NombreVista = { "lado", "lado_izq", "frente", "atras" };

        /// <summary>Lista viva de vehículos activos para consultas sin FindObjects ni asignaciones.</summary>
        public static readonly List<VehiculoCiudad> Activos = new List<VehiculoCiudad>(16);

        private static readonly Dictionary<string, Sprite> _spriteCache = new Dictionary<string, Sprite>(128);
        private static readonly Dictionary<string, bool> _idValidoCache = new Dictionary<string, bool>(16);
        private static readonly RaycastHit2D[] _castBuffer = new RaycastHit2D[12];

        [Header("Identidad y Movimiento")]
        [SerializeField] private string vehiculoId = "auto_blanco";
        [SerializeField] private float velocidadMaxima = 6.5f;
        [SerializeField] private float aceleracion = 5.5f;
        [SerializeField] private float frenado = 10f;
        [SerializeField] private float cuadrosPorUnidad = 2.2f;
        [SerializeField] private float distanciaFrenadoVehiculo = 5.4f;
        [SerializeField] private float distanciaFrenadoPeaton = 3.2f;

        private SpriteRenderer _sr;
        private Transform _visualTransform;
        private BoxCollider2D _triggerCollider;
        private readonly List<Vector2> _ruta = new List<Vector2>(24);
        private int _indiceWaypoint;
        private float _velocidadActual;
        private float _distanciaRecorrida;
        private Vector2 _direccionActual = Vector2.right;
        private VistaVehiculo _vistaActual = VistaVehiculo.Lado;
        private bool _detenidoPorServicio;
        private bool _rutaTerminada;
        private bool _tieneSprites;
        private bool _estacionadoEnParadero;
        private Vector2 _desvioSuave;
        private static int _ultimoTurno;
        private readonly int _turno = ++_ultimoTurno;
        private float _tiempoDetenidoPorVehiculo;
        private bool _detenidoSoloPorVehiculo;

        public string VehiculoId => vehiculoId;
        public float VelocidadActual => _velocidadActual;
        public Vector2 DireccionActual => _direccionActual;
        public bool RutaTerminada => _rutaTerminada;
        public bool EstaDetenido => _velocidadActual <= 0.02f;
        public bool DetenidoPorServicio => _detenidoPorServicio;
        public bool EstacionadoEnParadero => _estacionadoEnParadero;
        public float TiempoDetenidoPorVehiculo => _tiempoDetenidoPorVehiculo;
        public bool DetenidoSoloPorVehiculo => _detenidoSoloPorVehiculo;

        // Datos opcionales de rol en tráfico
        public bool EsColectivo => string.Equals(vehiculoId, "colectivo", StringComparison.Ordinal);
        public bool EsTaxi => string.Equals(vehiculoId, "taxi", StringComparison.Ordinal);
        public int LineaColectivo { get; set; }
        public int IndiceDestinoColectivo { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Activos.Clear();
            _spriteCache.Clear();
            _idValidoCache.Clear();
        }

        public static void VaciarCacheSprites() => _spriteCache.Clear();

        private void Awake()
        {
            SpriteRenderer rootSr = GetComponent<SpriteRenderer>();
            if (rootSr != null) rootSr.enabled = false;

            Transform visualChild = transform.Find("Visual");
            if (visualChild == null)
            {
                var visualGo = new GameObject("Visual");
                visualGo.transform.SetParent(transform, false);
                visualChild = visualGo.transform;
            }
            _visualTransform = visualChild;

            _sr = _visualTransform.GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = _visualTransform.gameObject.AddComponent<SpriteRenderer>();
            _sr.enabled = false;
            _sr.spriteSortPoint = SpriteSortPoint.Pivot;

            if (DayNightVisualController.SharedUnlitSpriteMaterial != null)
                _sr.sharedMaterial = DayNightVisualController.SharedUnlitSpriteMaterial;

            _triggerCollider = GetComponent<BoxCollider2D>();
            if (_triggerCollider == null) _triggerCollider = gameObject.AddComponent<BoxCollider2D>();
            _triggerCollider.isTrigger = true;
            _triggerCollider.size = new Vector2(2.2f, 1.4f);
            _triggerCollider.offset = new Vector2(0f, 0.5f);
        }

        private void OnEnable()
        {
            if (!Activos.Contains(this))
                Activos.Add(this);
        }

        private void OnDisable()
        {
            Activos.Remove(this);
        }

        /// <summary>
        /// Verifica si existen los sprites mínimos en Resources/Vehiculos para este ID.
        /// Si falta el dibujo, devuelve false para no mostrar nunca un cuadro blanco.
        /// </summary>
        public static bool TieneSpritesValidos(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (_idValidoCache.TryGetValue(id, out bool cached))
                return cached;

            bool ok = CargarSpriteCacheado(id, VistaVehiculo.Lado, 0, false) != null
                   || CargarSpriteCacheado(id, VistaVehiculo.LadoIzq, 0, false) != null
                   || CargarSpriteCacheado(id, VistaVehiculo.Frente, 0, false) != null
                   || CargarSpriteCacheado(id, VistaVehiculo.Atras, 0, false) != null;
            _idValidoCache[id] = ok;
            return ok;
        }

        public static int CantidadCuadrosParaVista(VistaVehiculo vista)
        {
            return (vista == VistaVehiculo.Lado || vista == VistaVehiculo.LadoIzq) ? 4 : 2;
        }

        public static VistaVehiculo ResolverVista(Vector2 direccion)
        {
            if (Mathf.Abs(direccion.x) >= Mathf.Abs(direccion.y))
                return direccion.x >= 0f ? VistaVehiculo.Lado : VistaVehiculo.LadoIzq;
            return direccion.y >= 0f ? VistaVehiculo.Atras : VistaVehiculo.Frente;
        }

        public static bool TienePrioridadEnCruce(int miId, int otroId, float tiempoDetenidoPorVehiculo)
        {
            return tiempoDetenidoPorVehiculo > 2.5f && miId < otroId;
        }

        public void Configurar(string id, IReadOnlyList<Vector2> ruta, float velMax = 6.5f)
        {
            vehiculoId = string.IsNullOrEmpty(id) ? "auto_blanco" : id;
            velocidadMaxima = Mathf.Max(1f, velMax);
            _tieneSprites = TieneSpritesValidos(vehiculoId);
            _detenidoPorServicio = false;
            _velocidadActual = 0f;
            _distanciaRecorrida = 0f;
            _tiempoDetenidoPorVehiculo = 0f;
            _detenidoSoloPorVehiculo = false;

            _ruta.Clear();
            if (ruta != null)
            {
                for (int i = 0; i < ruta.Count; i++)
                    _ruta.Add(ruta[i]);
            }

            if (_ruta.Count > 0)
            {
                transform.position = new Vector3(_ruta[0].x, _ruta[0].y, 0f);
                _indiceWaypoint = _ruta.Count > 1 ? 1 : 0;
                _rutaTerminada = _ruta.Count <= 1;
                if (_ruta.Count > 1)
                    _direccionActual = (_ruta[1] - _ruta[0]).normalized;
            }
            else
            {
                _indiceWaypoint = 0;
                _rutaTerminada = true;
            }

            _vistaActual = ResolverVista(_direccionActual);
            ActualizarVisual(true);
        }

        public void AsignarRuta(IReadOnlyList<Vector2> ruta)
        {
            _tiempoDetenidoPorVehiculo = 0f;
            _detenidoSoloPorVehiculo = false;
            _ruta.Clear();
            if (ruta != null)
            {
                for (int i = 0; i < ruta.Count; i++)
                    _ruta.Add(ruta[i]);
            }
            _indiceWaypoint = _ruta.Count > 1 ? 1 : 0;
            _rutaTerminada = _ruta.Count <= 1;
            if (_ruta.Count > 1)
                _direccionActual = (_ruta[1] - _ruta[0]).normalized;
        }

        public void EstablecerDetencionServicio(bool detener)
        {
            _detenidoPorServicio = detener;
        }

        public void EstablecerEstacionadoEnParadero(bool estacionado)
        {
            _estacionadoEnParadero = estacionado;
            if (estacionado)
            {
                _velocidadActual = 0f;
                _rutaTerminada = true;
            }
        }

        public void ForzarDireccionVisual(Vector2 dir)
        {
            if (dir.sqrMagnitude > 0.001f)
            {
                _direccionActual = dir.normalized;
                ActualizarVisual(true);
            }
        }

        private void Update()
        {
            if (!_tieneSprites)
            {
                if (_sr != null && _sr.enabled) _sr.enabled = false;
                return;
            }

            if (_estacionadoEnParadero)
            {
                ActualizarVisual(false);
                return;
            }

            SimularPaso(Time.deltaTime);
            ActualizarVisual(false);
        }

        /// <summary>Avanza un paso de movimiento y frenado (usado en Update y en pruebas rápidas).</summary>
        public void SimularPaso(float dt)
        {
            if (dt <= 0f || _estacionadoEnParadero) return;

            bool peatonOJugador = HayPeatonOJugadorAdelante();
            float distAdelanteSq = float.MaxValue;
            VehiculoCiudad vehiculoAdelante = peatonOJugador ? null : BuscarVehiculoAdelante(out distAdelanteSq);
            bool frenarPorVehiculo = false;

            if (!peatonOJugador && vehiculoAdelante != null)
            {
                _detenidoSoloPorVehiculo = true;
                _tiempoDetenidoPorVehiculo += dt;
                // La prioridad solo rige en cruces; detrás de otro auto en la misma pista siempre se espera.
                bool esCruce = Mathf.Abs(Vector2.Dot(_direccionActual, vehiculoAdelante._direccionActual)) < 0.7f;
                frenarPorVehiculo = !esCruce || !TienePrioridadEnCruce(_turno, vehiculoAdelante._turno, _tiempoDetenidoPorVehiculo);

                // Si está muy cerca en la misma dirección, detener en seco para no encimarse.
                if (frenarPorVehiculo && !esCruce && distAdelanteSq < 3.0f * 3.0f)
                    _velocidadActual = 0f;
            }
            else
            {
                _detenidoSoloPorVehiculo = false;
                _tiempoDetenidoPorVehiculo = 0f;
            }

            bool debeFrenar = _detenidoPorServicio || _rutaTerminada || peatonOJugador || frenarPorVehiculo;
            float objetivoVel = debeFrenar ? 0f : velocidadMaxima;
            float tasa = objetivoVel > _velocidadActual ? aceleracion : frenado;
            _velocidadActual = Mathf.MoveTowards(_velocidadActual, objetivoVel, tasa * dt);

            if (_velocidadActual > 0.001f && !_rutaTerminada && _indiceWaypoint < _ruta.Count)
            {
                float paso = _velocidadActual * dt;
                Vector2 pos = transform.position;
                Vector2 desvioObj = ParaderosCiudad.DesvioLateralSiEnParadero(pos, _direccionActual);
                Vector2 nuevoDesvio = Vector2.MoveTowards(_desvioSuave, desvioObj, 4.5f * dt);
                Vector2 deltaDesvio = nuevoDesvio - _desvioSuave;
                _desvioSuave = nuevoDesvio;

                Vector2 target = _ruta[_indiceWaypoint] + _desvioSuave;
                Vector2 delta = target - pos;
                float dist = delta.magnitude;

                if (dist <= paso + 0.05f)
                {
                    pos = target;
                    _distanciaRecorrida += dist;
                    _indiceWaypoint++;
                    if (_indiceWaypoint >= _ruta.Count)
                    {
                        _rutaTerminada = true;
                        _velocidadActual = 0f;
                    }
                    else
                    {
                        Vector2 siguienteDir = (_ruta[_indiceWaypoint] - pos).normalized;
                        if (siguienteDir.sqrMagnitude > 0.01f)
                            _direccionActual = siguienteDir;
                    }
                }
                else
                {
                    Vector2 dir = delta / dist;
                    _direccionActual = dir;
                    pos += dir * paso + deltaDesvio;
                    _distanciaRecorrida += paso;
                }

                transform.position = new Vector3(pos.x, pos.y, 0f);
            }
        }

        private void LateUpdate()
        {
            if (_sr != null && _sr.enabled)
            {
                float wheelY = _visualTransform != null ? _visualTransform.position.y : transform.position.y;
                _sr.sortingOrder = PlayerController.GetDepthSortingOrder(wheelY);
            }
        }

        private VehiculoCiudad BuscarVehiculoAdelante(out float mejorDistSq)
        {
            Vector2 pos = transform.position;
            Vector2 dir = _direccionActual.sqrMagnitude > 0.01f ? _direccionActual.normalized : Vector2.right;

            float maxVehSq = distanciaFrenadoVehiculo * distanciaFrenadoVehiculo;
            VehiculoCiudad masCercano = null;
            mejorDistSq = maxVehSq;

            for (int i = 0; i < Activos.Count; i++)
            {
                VehiculoCiudad otro = Activos[i];
                if (otro == null || otro == this || !otro.gameObject.activeInHierarchy || otro.EstacionadoEnParadero) continue;

                Vector2 diff = (Vector2)otro.transform.position - pos;
                float d2 = diff.sqrMagnitude;
                if (d2 > mejorDistSq) continue;

                Vector2 otraDir = otro._direccionActual.sqrMagnitude > 0.01f ? otro._direccionActual.normalized : Vector2.right;
                float dotDir = Vector2.Dot(dir, otraDir);
                float lateral = Mathf.Abs(diff.x * (-dir.y) + diff.y * dir.x);

                // Ignorar vehículos que vienen en sentido contrario por la otra pista
                if (dotDir < -0.5f && lateral > 1.0f) continue;

                float adelante = Vector2.Dot(diff, dir);
                bool mismoCarril = adelante > 0.05f && lateral < 2.1f;
                bool muyCercaEnEsquina = d2 < 2.8f * 2.8f && adelante >= -0.25f && dotDir >= -0.5f;
                if (mismoCarril || muyCercaEnEsquina)
                {
                    mejorDistSq = d2;
                    masCercano = otro;
                }
            }

            return masCercano;
        }

        private bool HayPeatonOJugadorAdelante()
        {
            Vector2 pos = transform.position;
            Vector2 dir = _direccionActual.sqrMagnitude > 0.01f ? _direccionActual.normalized : Vector2.right;

            // 1. Jugador en la pista delante (nunca atropellar ni empujar)
            PlayerController player = PlayerController.Instance;
            if (player != null)
            {
                Vector2 diffP = (Vector2)player.transform.position - pos;
                if (diffP.sqrMagnitude <= distanciaFrenadoPeaton * distanciaFrenadoPeaton)
                {
                    float adelante = Vector2.Dot(diffP, dir);
                    float lateral = Mathf.Abs(diffP.x * (-dir.y) + diffP.y * dir.x);
                    if (adelante > 0.1f && lateral < 1.25f)
                        return true;
                }
            }

            // 2. Peatones u otros obstáculos sólidos en la pista
            int hits = Physics2D.CircleCastNonAlloc(pos + dir * 0.6f, 0.55f, dir, _castBuffer, distanciaFrenadoPeaton);
            for (int i = 0; i < hits; i++)
            {
                Collider2D col = _castBuffer[i].collider;
                if (col == null || col == _triggerCollider) continue;
                if (col.GetComponent<PedestrianWalker>() != null || (!col.isTrigger && col.GetComponent<PlayerController>() != null))
                    return true;
            }

            return false;
        }

        private void ActualizarVisual(bool forzar)
        {
            if (_sr == null) return;

            VistaVehiculo nuevaVista = ResolverVista(_direccionActual);
            _vistaActual = nuevaVista;

            int totalCuadros = CantidadCuadrosParaVista(_vistaActual);
            int cuadro = Mathf.FloorToInt(_distanciaRecorrida * cuadrosPorUnidad) % totalCuadros;
            if (cuadro < 0) cuadro = 0;

            float hora = DayPhaseSchedule.GetCurrentHour();
            bool esNoche = DayPhaseSchedule.AreLightsOn(hora);

            Sprite sprite = null;
            if (esNoche)
            {
                sprite = CargarSpriteCacheado(vehiculoId, _vistaActual, cuadro, true);
                if (sprite == null && cuadro != 0)
                    sprite = CargarSpriteCacheado(vehiculoId, _vistaActual, 0, true);
            }
            bool usandoSpriteNoche = sprite != null;
            if (sprite == null)
                sprite = CargarSpriteCacheado(vehiculoId, _vistaActual, cuadro, false);

            // Fallback a cuadro 0 o vista Lado si falta un frame intermedio
            if (sprite == null && cuadro != 0)
                sprite = CargarSpriteCacheado(vehiculoId, _vistaActual, 0, false);
            if (sprite == null && _vistaActual != VistaVehiculo.Lado)
                sprite = CargarSpriteCacheado(vehiculoId, VistaVehiculo.Lado, 0, false);

            if (sprite == null)
            {
                _sr.enabled = false;
                return;
            }

            if (_sr.sprite != sprite || forzar)
                _sr.sprite = sprite;

            if (!_sr.enabled)
                _sr.enabled = true;

            Vector3 localOffset = (_vistaActual == VistaVehiculo.Lado || _vistaActual == VistaVehiculo.LadoIzq)
                ? new Vector3(0f, -0.85f, 0f)
                : Vector3.zero;
            if (_visualTransform != null && _visualTransform.localPosition != localOffset)
                _visualTransform.localPosition = localOffset;

            if (_triggerCollider != null)
            {
                Bounds b = sprite.bounds;
                _triggerCollider.size = new Vector2(Mathf.Max(0.8f, b.size.x), Mathf.Max(0.8f, b.size.y));
                _triggerCollider.offset = (Vector2)localOffset + (Vector2)b.center;
            }

            _sr.color = usandoSpriteNoche ? Color.white : CalcularTinteHorario(hora);
        }

        private static Color CalcularTinteHorario(float hora)
        {
            DayNightVisualController dnv = DayNightVisualController.Instance;
            if (dnv != null)
            {
                dnv.EvaluatePalette(hora, out _, out Color tint);
                return tint;
            }

            DayPhase phase = DayPhaseSchedule.GetPhase(hora);
            switch (phase)
            {
                case DayPhase.Dawn: return new Color(0.90f, 0.82f, 0.96f, 1f);
                case DayPhase.Sunset: return new Color(1f, 0.82f, 0.66f, 1f);
                case DayPhase.Night: return new Color(0.52f, 0.60f, 0.88f, 1f);
                case DayPhase.DeepNight: return new Color(0.44f, 0.52f, 0.82f, 1f);
                default: return Color.white;
            }
        }

        private static Sprite CargarSpriteCacheado(string id, VistaVehiculo vista, int cuadro, bool noche)
        {
            string vName = NombreVista[(int)vista];
            string key = noche
                ? $"Vehiculos/{id}_{vName}_{cuadro}_night"
                : $"Vehiculos/{id}_{vName}_{cuadro}";

            if (_spriteCache.TryGetValue(key, out Sprite cached))
                return cached;

            Sprite loaded = Resources.Load<Sprite>(key);
            _spriteCache[key] = loaded;
            return loaded;
        }
    }
}
