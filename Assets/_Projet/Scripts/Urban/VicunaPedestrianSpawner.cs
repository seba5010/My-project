using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Core;
using VillaDelChef.Characters;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Spawns and animates ambient townspeople and pedestrians across the streets and plaza of Vicuña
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
        
        private readonly List<GameObject> _activePedestrians = new List<GameObject>();
        private float _spawnTimer = 0f;
        private List<CharacterSO> _availableCharacters = new List<CharacterSO>();
        
        private void Awake()
        {
            LoadCharacters();
            InitializeDefaultWaypoints();
        }
        
        private void LoadCharacters()
        {
            // Load user friends / NPCs from Resources
            CharacterSO[] characters = Resources.LoadAll<CharacterSO>("Characters");
            if (characters != null && characters.Length > 0)
            {
                foreach (CharacterSO character in characters)
                {
                    if (character != null && character.HasValidWalkAndIdle())
                        _availableCharacters.Add(character);
                }
            }
        }
        
        private void InitializeDefaultWaypoints()
        {
            if (sidewalkWaypointsNorth.Count == 0)
            {
                // Calle Gabriela Mistral pedestrian path
                sidewalkWaypointsNorth.Add(new Vector3(20f, 29.5f, 0f));
                sidewalkWaypointsNorth.Add(new Vector3(32f, 29.5f, 0f));
                sidewalkWaypointsNorth.Add(new Vector3(44f, 29.5f, 0f));
                sidewalkWaypointsNorth.Add(new Vector3(58f, 29.5f, 0f));
            }
            
            if (sidewalkWaypointsWest.Count == 0)
            {
                // Calle San Martín pedestrian path
                sidewalkWaypointsWest.Add(new Vector3(24.5f, 32f, 0f));
                sidewalkWaypointsWest.Add(new Vector3(24.5f, 20f, 0f));
                sidewalkWaypointsWest.Add(new Vector3(24.5f, 10f, 0f));
                sidewalkWaypointsWest.Add(new Vector3(24.5f, -2f, 0f));
            }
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
            if (_availableCharacters.Count == 0) return;

            bool isWestRoute = Random.value > 0.5f;
            List<Vector3> route = isWestRoute ? sidewalkWaypointsWest : sidewalkWaypointsNorth;
            if (route.Count < 2) return;
            
            bool reverse = Random.value > 0.5f;
            Vector3 startPos = reverse ? route[route.Count - 1] : route[0];
            
            GameObject ped = new GameObject($"Pedestrian_{_activePedestrians.Count + 1}");
            ped.transform.parent = transform;
            ped.transform.position = startPos;
            
            SpriteRenderer sr = ped.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20;
            
            // Use calibrated movement frames only; portraits belong to UI.
            CharacterSO character = _availableCharacters[Random.Range(0, _availableCharacters.Count)];
            PedestrianWalker walker = ped.AddComponent<PedestrianWalker>();
            walker.SetCharacter(character);
            walker.speed = walkSpeed + Random.Range(-0.3f, 0.3f);
            walker.waypoints = new List<Vector3>(route);
            if (reverse) walker.waypoints.Reverse();
            
            _activePedestrians.Add(ped);
        }
    }
    
    /// <summary>
    /// Moves a pedestrian along waypoints and simulates natural walking
    /// </summary>
    public class PedestrianWalker : MonoBehaviour
    {
        public float speed = 1.6f;
        public List<Vector3> waypoints;
        private int _currentIndex = 0;
        private SpriteRenderer _sr;
        private readonly Dictionary<CharacterDirection, Sprite[]> _walkFrames = new Dictionary<CharacterDirection, Sprite[]>();
        private float _animationTime;
        private float _worldScale = 1f;
        private CharacterDirection _direction = CharacterDirection.Down;

        public void SetCharacter(CharacterSO character)
        {
            _walkFrames.Clear();
            _animationTime = 0f;
            if (character == null) return;
            foreach (CharacterDirection direction in new[] { CharacterDirection.Down, CharacterDirection.Up, CharacterDirection.Left, CharacterDirection.Right })
            {
                Sprite[] frames = character.GetActionFrames(CharacterAction.Walk, direction);
                if (frames != null && frames.Length > 0) _walkFrames[direction] = frames;
            }
            // One scale per actor preserves the original frame proportions during walking.
            Sprite[] idle = character.GetActionFrames(CharacterAction.Idle, CharacterDirection.Down);
            if (idle != null && idle.Length > 0 && idle[0] != null)
            {
                Sprite reference = idle[0];
                _worldScale = CharacterAppearanceController.TargetWorldHeight * reference.pixelsPerUnit / reference.rect.height;
            }
            transform.localScale = new Vector3(_worldScale, _worldScale, 1f);
            ApplyWalkFrame(CharacterDirection.Down);
        }

        private void ApplyWalkFrame(CharacterDirection direction)
        {
            if (_sr == null) return;
            if (direction != _direction) _animationTime = 0f;
            _direction = direction;
            if (_walkFrames.TryGetValue(direction, out Sprite[] frames))
            {
                _sr.sprite = frames[Mathf.FloorToInt(_animationTime * 8f) % frames.Length];
                _sr.flipX = false;
            }
        }
        
        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
        }
        
        private void Update()
        {
            if (waypoints == null || waypoints.Count == 0) return;
            
            Vector3 target = waypoints[_currentIndex];
            Vector3 dir = (target - transform.position);
            float dist = dir.magnitude;
            
            if (dist > 0.05f)
            {
                transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
                
                _animationTime += Time.deltaTime;
                CharacterDirection facing = Mathf.Abs(dir.x) > Mathf.Abs(dir.y)
                    ? (dir.x < 0f ? CharacterDirection.Left : CharacterDirection.Right)
                    : (dir.y < 0f ? CharacterDirection.Down : CharacterDirection.Up);
                ApplyWalkFrame(facing);
            }
            else
            {
                _currentIndex++;
                if (_currentIndex >= waypoints.Count)
                {
                    Destroy(gameObject);
                }
            }
        }
    }
}
