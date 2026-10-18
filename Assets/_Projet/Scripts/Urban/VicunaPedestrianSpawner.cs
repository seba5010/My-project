using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;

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
                _availableCharacters.AddRange(characters);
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
            bool isWestRoute = Random.value > 0.5f;
            List<Vector3> route = isWestRoute ? sidewalkWaypointsWest : sidewalkWaypointsNorth;
            if (route.Count < 2) return;
            
            bool reverse = Random.value > 0.5f;
            Vector3 startPos = reverse ? route[route.Count - 1] : route[0];
            Vector3 targetPos = reverse ? route[0] : route[route.Count - 1];
            
            GameObject ped = new GameObject($"Pedestrian_{_activePedestrians.Count + 1}");
            ped.transform.parent = transform;
            ped.transform.position = startPos;
            
            SpriteRenderer sr = ped.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 20;
            
            // Select random character avatar
            if (_availableCharacters.Count > 0)
            {
                CharacterSO charSO = _availableCharacters[Random.Range(0, _availableCharacters.Count)];
                if (charSO != null)
                {
                    if (charSO.normalPreview != null)
                        sr.sprite = charSO.normalPreview;
                    else if (charSO.portrait != null)
                        sr.sprite = charSO.portrait;
                    else if (charSO.normalMovementSprites != null && charSO.normalMovementSprites.Length > 0)
                        sr.sprite = charSO.normalMovementSprites[0];
                }
            }
            
            if (sr.sprite == null)
            {
                // Fallback default NPC sprite
                Sprite fallback = Resources.Load<Sprite>("Characters/npc_default") 
                    ?? Resources.Load<Sprite>("Art/Characters/Friends/Sofia/rnormal");
                if (fallback != null) sr.sprite = fallback;
            }
            
            PedestrianWalker walker = ped.AddComponent<PedestrianWalker>();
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
        private float _bobTimer = 0f;
        private Vector3 _baseScale = Vector3.one;
        
        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _baseScale = transform.localScale;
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
                
                // Flip X towards walking direction
                if (_sr != null && Mathf.Abs(dir.x) > 0.01f)
                {
                    _sr.flipX = dir.x < 0f;
                }
                
                // Walking bob animation
                _bobTimer += Time.deltaTime * speed * 7f;
                float bobY = Mathf.Sin(_bobTimer) * 0.04f;
                transform.localScale = new Vector3(_baseScale.x, _baseScale.y + bobY, _baseScale.z);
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
