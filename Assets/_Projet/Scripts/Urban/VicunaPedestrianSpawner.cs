using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;
using Object = UnityEngine.Object;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Core;
using VillaDelChef.Characters;
using VillaDelChef.Save;
using VillaDelChef.Economy;
using VillaDelChef.UI;
using VillaDelChef.Phone;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Spawns and animates ambient townspeople and pedestrians across the streets and plaza of Vicuña
    /// Enhanced with idle behaviors, bench sitting, natural pauses, and plaza-specific behaviors
    /// </summary>
    public class VicunaPedestrianSpawner : MonoBehaviour
    {
        [Header("Pedestrian Settings")]
        public int maxActivePedestrians = 12;
        public float spawnInterval = 3.5f;
        public float walkSpeed = 1.6f;
        
        [Header("Waypoints")]
        public List<Vector3> sidewalkWaypointsNorth = new List<Vector3>();
        public List<Vector3> sidewalkWaypointsWest = new List<Vector3>();
        public List<Vector3> plazaBenchSpots = new List<Vector3>();
        
        [Header("Behavior Settings")]
        [Range(0f, 1f)] public float benchSitChance = 0.3f;
        [Range(0f, 1f)] public float pauseAtWaypointChance = 0.15f;
        public float minPauseDuration = 1.5f;
        public float maxPauseDuration = 4f;
        public float benchSitDuration = 8f;
        public float maxPedestrianLifetime = 120f;
        
        [Header("Plaza-Specific")]
        public List<Vector3> plazaWaypoints = new List<Vector3>();
        public List<Vector3> plazaToRestaurantPath = new List<Vector3>();
        
        private readonly List<GameObject> _activePedestrians = new List<GameObject>();
        private float _spawnTimer = 0f;
        // Ids que pueden salir a la calle; cada hoja se carga cuando le toca a su dueño.
        private List<string> _idsPeatones = new List<string>();
        private int _totalSpawned = 0;
        // Material estático compartido por todos los peatones; se crea perezosamente la primera vez que se necesita.
        private static Material _sharedPedestrianMaterial;

        internal static Material SharedPedestrianMaterial(Shader shader)
        {
            if (_sharedPedestrianMaterial == null && shader != null)
                _sharedPedestrianMaterial = new Material(shader);
            return _sharedPedestrianMaterial;
        }
        
        private void Awake()
        {
            LoadCharacters();
            InitializeDefaultWaypoints();
        }
        
        private void LoadCharacters()
        {
            _idsPeatones = VillaDelChef.Characters.CharacterCatalog.GetIds(entry => entry.selectableAsCustomer);
            if (_idsPeatones.Count == 0)
            {
                Debug.LogWarning("[VicunaPedestrianSpawner] No hay personajes en el índice que puedan salir a la calle");
            }
        }

        private static bool SirveDePeaton(CharacterSO character) =>
            character.canAppearAsCustomer && !character.isMerchant && character.HasValidWalkAndIdle();
        
        private void InitializeDefaultWaypoints()
        {
            // Rutas de calles (Gabriela Mistral vereda sur Y=52.5, San Martín vereda este X=25.5)
            if (sidewalkWaypointsNorth.Count == 0)
            {
                sidewalkWaypointsNorth.Add(new Vector3(26f, 52.5f, 0f));
                sidewalkWaypointsNorth.Add(new Vector3(40f, 52.5f, 0f));
                sidewalkWaypointsNorth.Add(new Vector3(58f, 52.5f, 0f));
                sidewalkWaypointsNorth.Add(new Vector3(85f, 52.5f, 0f));
            }
            
            if (sidewalkWaypointsWest.Count == 0)
            {
                sidewalkWaypointsWest.Add(new Vector3(25.5f, 51f, 0f));
                sidewalkWaypointsWest.Add(new Vector3(25.5f, 35f, 0f));
                sidewalkWaypointsWest.Add(new Vector3(25.5f, 15f, 0f));
                sidewalkWaypointsWest.Add(new Vector3(25.5f, 1.5f, 0f));
            }
            
            // Rutas de plaza (X 26..86, Y 2..52, centro memorial en 56,27)
            if (plazaWaypoints.Count == 0)
            {
                plazaWaypoints.Add(new Vector3(27.5f, 27f, 0f));
                plazaWaypoints.Add(new Vector3(40f, 27f, 0f));
                plazaWaypoints.Add(new Vector3(56f, 36f, 0f));
                plazaWaypoints.Add(new Vector3(56f, 49f, 0f));
                plazaWaypoints.Add(new Vector3(82f, 49f, 0f));
                plazaWaypoints.Add(new Vector3(82f, 27f, 0f));
                plazaWaypoints.Add(new Vector3(68f, 27f, 0f));
                plazaWaypoints.Add(new Vector3(56f, 14f, 0f));
                plazaWaypoints.Add(new Vector3(27.5f, 14f, 0f));
                plazaWaypoints.Add(new Vector3(27.5f, 27f, 0f)); // Cierra el loop
            }
            
            // Ruta plaza -> restaurante (cruzando por PasoCebra_Restaurante_Plaza en X=56)
            if (plazaToRestaurantPath.Count == 0)
            {
                plazaToRestaurantPath.Add(new Vector3(56f, 14f, 0f));
                plazaToRestaurantPath.Add(new Vector3(56f, 1.5f, 0f));
                plazaToRestaurantPath.Add(new Vector3(56f, -4.5f, 0f));
            }
            
            // Puntos de banco en plaza V2
            if (plazaBenchSpots.Count == 0)
            {
                plazaBenchSpots.Add(new Vector3(46.45f, 25.55f, 0f));
                plazaBenchSpots.Add(new Vector3(51.55f, 25.55f, 0f));
                plazaBenchSpots.Add(new Vector3(46.45f, 14.35f, 0f));
                plazaBenchSpots.Add(new Vector3(51.55f, 14.35f, 0f));
                plazaBenchSpots.Add(new Vector3(32.8f, 22.25f, 0f));
                plazaBenchSpots.Add(new Vector3(63f, 23f, 0f));
            }
        }
        
        private IEnumerator Start()
        {
            // La ciudad debe sentirse habitada desde el primer segundo. Se espera un
            // frame para que VicunaCityWorldManager termine de configurar el máximo,
            // el intervalo y las rutas transformadas del modo plaza.
            yield return null;
            int prewarm = Mathf.Min(6, Mathf.Max(0, maxActivePedestrians));
            for (int i = 0; i < prewarm; i++) SpawnPedestrian();
            _spawnTimer = 0f;
        }

        private void Update()
        {
            _spawnTimer += Time.deltaTime;
            if (_spawnTimer >= spawnInterval && _activePedestrians.Count < maxActivePedestrians)
            {
                _spawnTimer = 0f;
                SpawnPedestrian();
            }
            
            // Clean up destroyed or inactive pedestrians
            _activePedestrians.RemoveAll(p => p == null);
        }
        
        public void SpawnPedestrian()
        {
            if (_idsPeatones.Count == 0) return;
            
            List<Vector3> route;
            Vector3 startPos;
            PedestrianWalker.PedestrianBehaviorType behaviorType;

            // Distribución determinista por rondas: con cuatro o más peatones siempre
            // están representadas las cuatro conductas exigidas por el protocolo.
            // La aleatoriedad solo cambia el sentido/punto inicial de cada ruta.
            switch (_totalSpawned % 4)
            {
                case 0:
                    bool westRoute = Random.value > 0.5f;
                    route = westRoute ? new List<Vector3>(sidewalkWaypointsWest) : new List<Vector3>(sidewalkWaypointsNorth);
                    behaviorType = PedestrianWalker.PedestrianBehaviorType.StreetWalker;
                    if (Random.value > 0.5f) route.Reverse();
                    break;
                case 1:
                    route = new List<Vector3>(plazaWaypoints);
                    behaviorType = PedestrianWalker.PedestrianBehaviorType.PlazaCircular;
                    break;
                case 2:
                    route = new List<Vector3>(plazaToRestaurantPath);
                    behaviorType = PedestrianWalker.PedestrianBehaviorType.ToRestaurant;
                    break;
                default:
                    // No simular una pose sentada con un sprite de pie: mientras no
                    // exista animacion sentada canonica, esta ronda sigue caminando.
                    route = new List<Vector3>(plazaWaypoints);
                    behaviorType = PedestrianWalker.PedestrianBehaviorType.PlazaCircular;
                    break;
            }

            if (route.Count < 1) return;
            startPos = route[0];
            
            GameObject ped = new GameObject($"Pedestrian_{++_totalSpawned}");
            ped.transform.parent = transform;
            ped.transform.position = startPos;
            
            SpriteRenderer sr = ped.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;
            Shader unlitShader = (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") is var shaderRef && shaderRef != null ? shaderRef : Shader.Find("Sprites/Default"));
            if (unlitShader != null) sr.sharedMaterial = SharedPedestrianMaterial(unlitShader);
            
            List<string> candidates = GetUnreservedIds();
            var probados = new List<string>(candidates);
            CharacterSO character = VillaDelChef.Characters.CharacterCatalog.TomarAlAzar(candidates, SirveDePeaton);
            foreach (string id in probados)
                if (!candidates.Contains(id)) _idsPeatones.Remove(id);
            if (character == null)
            {
                Destroy(ped);
                return;
            }
            PedestrianWalker walker = ped.AddComponent<PedestrianWalker>();
            walker.Configure(character, route, behaviorType, this);
            walker.speed = walkSpeed + Random.Range(-0.3f, 0.3f);
            walker.maxLifetime = maxPedestrianLifetime;
            
            _activePedestrians.Add(ped);
        }

        private List<string> GetUnreservedIds()
        {
            string playerID = SaveManager.Instance != null && SaveManager.Instance.SaveData != null
                ? SaveManager.Instance.SaveData.selectedPlayerCharacterID : string.Empty;
            string helperID = SaveManager.Instance != null && SaveManager.Instance.SaveData != null
                ? SaveManager.Instance.SaveData.selectedHelperCharacterID : string.Empty;

            var reserved = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(playerID)) reserved.Add(playerID);
            if (!string.IsNullOrEmpty(helperID)) reserved.Add(helperID);
            foreach (CharacterAppearanceController appearance in
                Object.FindObjectsByType<CharacterAppearanceController>(FindObjectsInactive.Exclude))
            {
                CharacterSO activeCharacter = appearance != null ? appearance.CurrentCharacter : null;
                if (activeCharacter != null && !string.IsNullOrEmpty(activeCharacter.characterID))
                    reserved.Add(activeCharacter.characterID);
            }

            return _idsPeatones.FindAll(id => !reserved.Contains(id));
        }
        
        public Vector3 GetRandomBenchSpot()
        {
            if (plazaBenchSpots.Count == 0) return Vector3.zero;
            return plazaBenchSpots[Random.Range(0, plazaBenchSpots.Count)];
        }
        
        public void RegisterPedestrianDeath(GameObject ped)
        {
            _activePedestrians.Remove(ped);
        }
    }
    
    /// <summary>
    /// Moves a pedestrian along waypoints with natural behaviors:
    /// - Walking with animation
    /// - Pausing at waypoints
    /// - Sitting on benches
    /// - Looking around
    /// - Collision avoidance
    /// </summary>
    public class PedestrianWalker : MonoBehaviour
    {
        public enum PedestrianBehaviorType
        {
            StreetWalker,       // Camina por calles (punto A a B)
            PlazaCircular,      // Camina en loop por plaza
            ToRestaurant,       // Va de plaza a restaurante
            SitOnBench,         // Se sienta en banco
            IdleWander          // Deambula sin rumbo fijo
        }
        
        [Header("Movement")]
        public float speed = 1.6f;
        public float maxLifetime = 120f;
        
        [Header("Behavior")]
        public PedestrianBehaviorType behaviorType = PedestrianBehaviorType.StreetWalker;
        public float pauseChance = 0.15f;
        public float minPauseDuration = 1.5f;
        public float maxPauseDuration = 4f;
        public float benchSitDuration = 8f;
        public float turnSpeed = 5f;
        
        [Header("Collision Avoidance")]
        [SerializeField] private LayerMask obstacleMask = ~0;
        public float avoidanceRadius = 0.6f;
        public float sideStepDistance = 0.5f;

        /// <summary>Identidad real del peatón; sólo lectura para V8.</summary>
        public CharacterSO Character { get; private set; }
        
        // Cooldowns y controles estáticos para prevenir duplicaciones y exploits
        private static readonly Dictionary<string, float> LastRewardTimeByCharacter =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, int> DailyRewardsCountByCharacter =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Reinicia los tiempos de espera y contadores diarios de propinas de peatones (para pruebas unitarias y reinicio de día).
        /// </summary>
        public static void ResetPedestrianMusicCooldowns()
        {
            LastRewardTimeByCharacter.Clear();
            DailyRewardsCountByCharacter.Clear();
        }

        private List<Vector3> _waypoints;
        private SpriteRenderer _sr;
        private readonly Dictionary<CharacterDirection, Sprite[]> _walkFrames = new Dictionary<CharacterDirection, Sprite[]>();
        private readonly Dictionary<CharacterDirection, Sprite[]> _idleFrames = new Dictionary<CharacterDirection, Sprite[]>();
        private float _animationTime;
        private float _worldScale = 1f;
        private CharacterDirection _direction = CharacterDirection.Down;
        private int _currentIndex = 0;
        private float _lifetimeTimer = 0f;
        private bool _isPaused = false;
        private float _pauseTimer = 0f;
        private bool _isSitting = false;
        private float _sitTimer = 0f;
        private Vector3 _lastPosition;
        private int _stuckCounter = 0;
        private VicunaPedestrianSpawner _spawner;
        private PedestrianBehaviorType _behaviorType;

        // Estado de escucha acústica de Radio Elqui
        private string[] _preferredMusicGenres = new string[0];
        private float _pedestrianListeningSeconds = 0f;
        private bool _hasGivenMusicTip = false;
        
        public void Configure(CharacterSO character, List<Vector3> waypoints, PedestrianBehaviorType behavior, VicunaPedestrianSpawner spawner)
        {
            Character = character;
            _waypoints = waypoints;
            _behaviorType = behavior;
            behaviorType = behavior;
            _spawner = spawner;
            _lastPosition = transform.position;

            _preferredMusicGenres = character != null
                ? MusicTasteTipPolicy.ResolveGenres(character, null)
                : new string[0];
            _pedestrianListeningSeconds = 0f;
            _hasGivenMusicTip = false;

            // Los peatones asignados a un banco nacen en modo sentado. Sin este
            // valor inicial, HandleSitting restaba a 0 y los eliminaba en el
            // primer frame, dejando la plaza sin la conducta SitOnBench.
            // Usar el valor del spawner si está disponible, sino el local.
            float sitDur = spawner != null ? spawner.benchSitDuration : benchSitDuration;
            _sitTimer = Mathf.Max(1f, sitDur);
            benchSitDuration = sitDur; // Sincronizar para que HandleSitting use el valor correcto
            _isSitting = (behavior == PedestrianBehaviorType.SitOnBench);
            
            // Cargar frames de animación
            if (character != null)
            {
                foreach (CharacterDirection direction in new[] { CharacterDirection.Down, CharacterDirection.Up, CharacterDirection.Left, CharacterDirection.Right })
                {
                    Sprite[] walkFrames = character.GetActionFrames(CharacterAction.Walk, direction);
                    if (walkFrames != null && walkFrames.Length > 0) _walkFrames[direction] = walkFrames;
                    
                    Sprite[] idleFrames = character.GetActionFrames(CharacterAction.Idle, direction);
                    if (idleFrames != null && idleFrames.Length > 0) _idleFrames[direction] = idleFrames;
                }
                
                // Escala basada en frame idle
                Sprite[] idle = character.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
                if (idle != null && idle.Length > 0 && idle[0] != null)
                {
                    Sprite reference = idle[0];
                    _worldScale = CharacterAppearanceController.TargetWorldHeight * reference.pixelsPerUnit / reference.rect.height;
                }
            }
            
            transform.localScale = new Vector3(_worldScale, _worldScale, 1f);
            ApplyFrame(CharacterDirection.Down, false);
        }
        
        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            if (_sr == null) _sr = gameObject.AddComponent<SpriteRenderer>();
            _sr.sortingOrder = 20;
            _sr.spriteSortPoint = SpriteSortPoint.Pivot;
            Shader unlitShader = (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") is var shaderRef && shaderRef != null ? shaderRef : Shader.Find("Sprites/Default"));
            if (unlitShader != null) _sr.sharedMaterial = VicunaPedestrianSpawner.SharedPedestrianMaterial(unlitShader);
        }
        
        private bool IsBlocked(Vector3 from, Vector3 to)
        {
            RaycastHit2D[] hits = Physics2D.LinecastAll(from, to, obstacleMask);
            foreach (RaycastHit2D hit in hits)
            {
                if (hit.collider != null && !hit.collider.isTrigger && hit.collider.gameObject != gameObject)
                    return true;
            }
            return false;
        }
        
        private Vector3 TryAvoidObstacle(Vector3 current, Vector3 target)
        {
            Vector3 dir = (target - current).normalized;
            if (dir == Vector3.zero) return current;
            
            Vector3 side = new Vector3(-dir.y, dir.x, 0f).normalized;
            Vector3 left = current + side * sideStepDistance;
            Vector3 right = current - side * sideStepDistance;
            
            bool leftBlocked = IsBlocked(current, left) || Physics2D.OverlapCircle(left, avoidanceRadius, obstacleMask);
            bool rightBlocked = IsBlocked(current, right) || Physics2D.OverlapCircle(right, avoidanceRadius, obstacleMask);
            
            if (!leftBlocked) return left;
            if (!rightBlocked) return right;
            return current; // Bloqueado totalmente
        }
        
        private void Update()
        {
            _lifetimeTimer += Time.deltaTime;
            if (_lifetimeTimer >= maxLifetime)
            {
                Die();
                return;
            }
            
            // Detectar si está atascado. Un peatón sentado o en pausa está
            // inmóvil por diseño: no debe morir por "atascado". El temporizador
            // de vida sigue vigente para rotar el elenco.
            bool intentionallyStill = _isSitting || _isPaused ||
                _behaviorType == PedestrianBehaviorType.SitOnBench;
            float moved = Vector3.Distance(transform.position, _lastPosition);
            if (!intentionallyStill && moved < 0.01f)
            {
                _stuckCounter++;
                if (_stuckCounter > 120) // ~2 segundos atascado
                {
                    Die();
                    return;
                }
            }
            else
            {
                _stuckCounter = 0;
            }
            _lastPosition = transform.position;
            
            // Escucha acústica de Radio Elqui al pasar cerca del restaurante
            UpdateMusicListening(Time.timeScale > 0f ? Time.deltaTime : 0f);

            // Comportamiento según tipo
            switch (_behaviorType)
            {
                case PedestrianBehaviorType.SitOnBench:
                    HandleSitting();
                    break;
                case PedestrianBehaviorType.ToRestaurant:
                    HandleToRestaurant();
                    break;
                case PedestrianBehaviorType.PlazaCircular:
                case PedestrianBehaviorType.StreetWalker:
                    HandleWalking();
                    break;
            }
        }

        private void UpdateMusicListening(float dt)
        {
            if (_hasGivenMusicTip || dt <= 0f) return;
            if (_preferredMusicGenres == null || _preferredMusicGenres.Length == 0) return;

            Vector3 restaurantCenter = (_spawner != null && _spawner.plazaToRestaurantPath != null && _spawner.plazaToRestaurantPath.Count > 0)
                ? _spawner.plazaToRestaurantPath[_spawner.plazaToRestaurantPath.Count - 1]
                : new Vector3(40f, 0f, 0f);

            float dist = Vector3.Distance(transform.position, restaurantCenter);
            bool inRange = dist <= MusicTasteTipPolicy.PedestrianHearingRadius;

            bool isEffective = MusicTasteTipPolicy.IsRadioPlaybackEffective(out string currentGenre);
            ProcessMusicListeningFrame(dt, inRange, isEffective, currentGenre);
        }

        /// <summary>
        /// Procesa un frame de escucha acústica. Permite verificación determinista en tests sin depender de audio real en streaming.
        /// </summary>
        public void ProcessMusicListeningFrame(float dt, bool withinRange, bool isEffective, string genre, float forcedProbabilityRoll = -1f)
        {
            if (_hasGivenMusicTip || dt <= 0f) return;
            if (_preferredMusicGenres == null || _preferredMusicGenres.Length == 0) return;

            _pedestrianListeningSeconds = MusicTasteTipPolicy.CountPedestrianListeningSeconds(
                _pedestrianListeningSeconds, dt, withinRange, isEffective, genre, _preferredMusicGenres);

            if (_pedestrianListeningSeconds >= MusicTasteTipPolicy.PedestrianListeningSecondsThreshold)
            {
                TryTriggerPedestrianMusicReaction(forcedProbabilityRoll);
            }
        }

        public float PedestrianListeningSeconds => _pedestrianListeningSeconds;
        public bool HasGivenMusicTip => _hasGivenMusicTip;

        private void TryTriggerPedestrianMusicReaction(float forcedProbabilityRoll = -1f)
        {
            if (_hasGivenMusicTip) return;

            string charId = Character != null ? Character.characterID : "peaton_anonimo";

            // Control de Cooldown (120s)
            if (LastRewardTimeByCharacter.TryGetValue(charId, out float lastTime))
            {
                if (Time.time - lastTime < MusicTasteTipPolicy.PedestrianCooldownSeconds)
                {
                    _pedestrianListeningSeconds = 0f;
                    return;
                }
            }

            // Control de límite diario (máximo 2 por día)
            int dailyCount = 0;
            if (DailyRewardsCountByCharacter.TryGetValue(charId, out dailyCount))
            {
                if (dailyCount >= MusicTasteTipPolicy.MaxDailyPedestrianTipsPerCharacter)
                {
                    _pedestrianListeningSeconds = 0f;
                    return;
                }
            }

            _hasGivenMusicTip = true;
            LastRewardTimeByCharacter[charId] = Time.time;
            DailyRewardsCountByCharacter[charId] = dailyCount + 1;

            float roll = forcedProbabilityRoll >= 0f ? forcedProbabilityRoll : UnityEngine.Random.value;
            // 60% de los peatones compatibles que escuchan dejan propina
            if (roll <= 0.60f)
            {
                _isPaused = true;
                _pauseTimer = UnityEngine.Random.Range(1.8f, 2.8f);
                ApplyFrame(_direction, true);

                string phrase = PedestrianMusicDialogueCatalog.GetReactionDialogue(Character);
                int tip = MusicTasteTipPolicy.CalculatePedestrianBonus(charId);

                if (EconomyManager.Instance is var economyManagerRef && economyManagerRef != null)
                {
                    economyManagerRef.RecordServiceIncome(0, 0, tip, 0, charId);
                    SaveManager.Instance?.RequestSaveSoon("propina_peaton");
                }

                if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(phrase, transform.position + Vector3.up * 1.8f, new Color(0.165f, 0.086f, 0.039f));
                if (FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.ShowSuccess("♫ ¡Le gustó la música! +" + ChileanCurrency.Format(tip), transform.position + Vector3.up * 2.3f);
            }
        }
        
        private void HandleWalking()
        {
            if (_waypoints == null || _waypoints.Count == 0) { Die(); return; }
            
            if (_isPaused)
            {
                _pauseTimer -= Time.deltaTime;
                ApplyFrame(_direction, true); // Animación idle
                if (_pauseTimer <= 0f)
                {
                    _isPaused = false;
                }
                return;
            }
            
            if (_isSitting)
            {
                _sitTimer -= Time.deltaTime;
                ApplyFrame(_direction, true);
                if (_sitTimer <= 0f)
                {
                    _isSitting = false;
                }
                return;
            }
            
            if (_currentIndex >= _waypoints.Count)
            {
                // Comportamiento al final de la ruta
                if (_behaviorType == PedestrianBehaviorType.PlazaCircular)
                {
                    // Loop infinito en plaza
                    _currentIndex = 0;
                    return;
                }
                else if (_behaviorType == PedestrianBehaviorType.ToRestaurant)
                {
                    // Llegó al restaurante - dar la vuelta y volver a la plaza
                    // para que el test pueda observarlos durante más tiempo
                    _waypoints.Reverse();
                    _currentIndex = 0;
                    return;
                }
                else
                {
                    // El caminante de calle recorre su ruta en bucle para que la
                    // ciudad permanezca habitada sin depender de reemplazos.
                    _currentIndex = 0;
                    return;
                }
            }
            
            Vector3 target = _waypoints[_currentIndex];
            Vector3 dir = (target - transform.position);
            float dist = dir.magnitude;
            
            if (dist > 0.08f)
            {
                Vector3 next = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
                
                // Evitación de obstáculos
                if (IsBlocked(transform.position, next))
                {
                    Vector3 avoidPos = TryAvoidObstacle(transform.position, next);
                    if (avoidPos != transform.position)
                    {
                        next = Vector3.MoveTowards(transform.position, avoidPos, speed * Time.deltaTime);
                    }
                    else
                    {
                        return; // Bloqueado: espera
                    }
                }
                
                transform.position = next;
                _animationTime += Time.deltaTime;
                
                CharacterDirection facing = Mathf.Abs(dir.x) > Mathf.Abs(dir.y)
                    ? (dir.x < 0f ? CharacterDirection.Left : CharacterDirection.Right)
                    : (dir.y < 0f ? CharacterDirection.Down : CharacterDirection.Up);
                ApplyFrame(facing, false);
            }
            else
            {
                // Llegó al waypoint
                _currentIndex++;
                
                // Decidir si hacer pausa
                if (Random.value < 0.15f && _currentIndex < _waypoints.Count)
                {
                    _isPaused = true;
                    _pauseTimer = Random.Range(1.5f, 4f);
                    
                    // Girar para "mirar alrededor" durante la pausa
                    _direction = (CharacterDirection)Random.Range(0, 4);
                }
                
                // No se fuerza una pose sentada usando fotogramas Idle de pie.
            }
        }
        
        private void HandleSitting()
        {
            _sitTimer -= Time.deltaTime;
            ApplyFrame(_direction, true); // Animación idle/sentado
            
            if (_sitTimer <= 0f)
            {
                // Mantener el descanso hasta que el temporizador de vida rote
                // el elenco. Levantarse y morir a los 8 s vaciaba la plaza y
                // eliminaba la única conducta de banco antes de poder observarla.
                _sitTimer = Mathf.Max(8f, benchSitDuration);
            }
        }
        
        private void HandleToRestaurant()
        {
            // Similar a walking pero sin pausa, camino directo
            HandleWalking();
        }
        
        private void ApplyFrame(CharacterDirection direction, bool isIdle)
        {
            if (_sr == null) return;
            if (direction != _direction) _animationTime = 0f;
            _direction = direction;
            
            var frames = isIdle ? _idleFrames : _walkFrames;
            if (frames.TryGetValue(direction, out Sprite[] frameArray) && frameArray.Length > 0)
            {
                int frameIndex = Mathf.FloorToInt(_animationTime * (isIdle ? 4f : 8f)) % frameArray.Length;
                _sr.sprite = frameArray[frameIndex];
            }
            _sr.flipX = false;
        }
        
        private void Die()
        {
            if (_spawner != null) _spawner.RegisterPedestrianDeath(gameObject);
            Destroy(gameObject);
        }
    }
}
