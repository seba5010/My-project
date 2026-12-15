using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Spawner de personajes ambientales para el Living Main Menu (Fases 7.UI.C.1F + 7.UI.C.2 + 7.UI.F).
    /// Controla la población ambiental (3–5 Friends en trajes casuales rnormal)
    /// mediante rutas peatonales con waypoints (Transit vs Stop), detección y evasión de obstáculos
    /// (fuente de agua, monumentos, kioscos) y ordenamiento de profundidad Y-sorting.
    /// </summary>
    public class AmbientCharacterSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [Tooltip("Activa la aparición y paseo de personajes ambientales en la plaza del Living Main Menu.")]
        public bool enableAmbientSpawning = true;
        [Range(3, 5)] public int initialAmbientCharacters = 4;
        [Range(3, 6)] public int maxAmbientCharacters = 5;
        public float spawnIntervalMin = 6.0f;
        public float spawnIntervalMax = 12.0f;
        public float minSpawnSpacing = 120f;

        [Header("Hierarchy & Pooling")]
        public RectTransform ambientContainer;
        public GameObject actorPrefab;

        [Header("Obstacle Zones (Forbidden Walking Areas)")]
        public List<AmbientObstacleZone> obstacleZones = new List<AmbientObstacleZone>();

        [Header("Paths Definition (Curated & Obstacle-Aware)")]
        public List<AmbientPath> predefinedPaths = new List<AmbientPath>();

        [Header("Debug")]
        public bool debugAmbientCharacters = false;
        public bool drawGizmosInEditor = true;

        private List<CharacterSO> availableFriends = new List<CharacterSO>();
        private HashSet<string> activeFriendIDs = new HashSet<string>();
        private List<AmbientCharacterActor> activeActors = new List<AmbientCharacterActor>();
        private Queue<AmbientCharacterActor> actorPool = new Queue<AmbientCharacterActor>();
        private Coroutine spawnLoopCoroutine;

        public int ActiveCount => activeActors.Count;
        public int PoolCount => actorPool.Count;
        public HashSet<string> ActiveFriendIDs => activeFriendIDs;
        public IReadOnlyList<CharacterSO> AvailableFriends => availableFriends;
        public IReadOnlyList<AmbientCharacterActor> ActiveActors => activeActors;

        public void InitializeSpawner()
        {
            if (ambientContainer == null)
            {
                var go = new GameObject("AmbientCharacters_Container", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                ambientContainer = go.GetComponent<RectTransform>();
            }

            if (ambientContainer != null)
            {
                ambientContainer.gameObject.SetActive(true);
                if (ambientContainer.parent != null)
                {
                    ambientContainer.parent.gameObject.SetActive(true);
                }
            }

            if (initialAmbientCharacters <= 0) initialAmbientCharacters = 4;
            if (maxAmbientCharacters <= 0) maxAmbientCharacters = 5;

            InitializeDefaultObstaclesIfEmpty();
            InitializeDefaultPathsIfEmpty();
            ValidateAllPathsAgainstObstacles();
            LoadAvailableFriends();
            PrewarmPool(8);
        }

        private void Start()
        {
            if (!enableAmbientSpawning)
            {
                if (ambientContainer != null) ambientContainer.gameObject.SetActive(false);
                return;
            }

            if (ambientContainer != null)
            {
                ambientContainer.gameObject.SetActive(true);
                if (ambientContainer.parent != null)
                {
                    ambientContainer.parent.gameObject.SetActive(true);
                }
            }

            InitializeSpawner();
            SpawnInitialCharactersImmediately();

            if (spawnLoopCoroutine != null) StopCoroutine(spawnLoopCoroutine);
            spawnLoopCoroutine = StartCoroutine(SpawnLoopRoutine());
        }

        public void InitializeDefaultObstaclesIfEmpty(bool forceReset = false)
        {
            if (!forceReset && obstacleZones != null && obstacleZones.Count > 0)
            {
                // Verificar si los obstáculos tienen límites antiguos desalineados
                bool hasOldBounds = false;
                foreach (var obs in obstacleZones)
                {
                    if (obs != null && obs.bounds.yMin < -500f && obs.bounds.xMin < 200f)
                    {
                        hasOldBounds = true;
                        break;
                    }
                }
                if (!hasOldBounds) return;
            }
            if (obstacleZones == null) obstacleZones = new List<AmbientObstacleZone>();
            obstacleZones.Clear();

            // 1. Fuente Memorial Gabriela Mistral (Pileta circular con agua y rostro pétreo reclinado en sector lateral/inferior derecho)
            // X: [480, 960], Y: [-540, -180]
            obstacleZones.Add(new AmbientObstacleZone("Fountain_Water_And_Statue", new Rect(480f, -540f, 480f, 360f)));

            // 2. Kiosco Cocina Chilena (Lateral Izquierdo)
            // X: [-960, -580], Y: [-320, 100]
            obstacleZones.Add(new AmbientObstacleZone("Left_Kiosk_Cocina_Chilena", new Rect(-960f, -320f, 380f, 420f)));

            // 3. Puesto de Mercado / Mote con Huesillos (Lateral Derecho Fondo)
            // X: [650, 960], Y: [-200, 150]
            obstacleZones.Add(new AmbientObstacleZone("Right_Kiosk_Market", new Rect(650f, -200f, 310f, 350f)));

            // 4. Monumento Central Mistral (Pedestal con busto en fondo plaza)
            // X: [-100, 100], Y: [-100, 100]
            obstacleZones.Add(new AmbientObstacleZone("Central_Mistral_Bust", new Rect(-100f, -100f, 200f, 200f)));
        }

        public void InitializeDefaultPathsIfEmpty(bool forceReset = false)
        {
            if (!forceReset && predefinedPaths != null && predefinedPaths.Count > 0)
            {
                // Verificar si las rutas existentes tienen coordenadas obsoletas (ocultas tras la UI o en el fondo Y < -350)
                bool hasOutdatedCoords = false;
                foreach (var p in predefinedPaths)
                {
                    if (p != null && p.waypoints != null)
                    {
                        foreach (var wp in p.waypoints)
                        {
                            if (wp != null && wp.position.y < -350f)
                            {
                                hasOutdatedCoords = true;
                                break;
                            }
                        }
                    }
                }
                if (!hasOutdatedCoords) return;
            }
            if (predefinedPaths == null) predefinedPaths = new List<AmbientPath>();
            predefinedPaths.Clear();

            // Ruta 1: Central Plaza Left-to-Right (Paseo abierto por el adoquinado soleado de la plaza central)
            var p1 = new AmbientPath { pathName = "Front_Promenade_LtoR", defaultSpeed = 48f, maxConcurrentActors = 2 };
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-540f, -220f), AmbientWaypointType.Transit));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-340f, -210f), AmbientWaypointType.Transit));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-140f, -230f), AmbientWaypointType.Stop, 1.4f, AmbientAction.Idle)); // Mirador hacia el centro de la plaza
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(80f, -220f), AmbientWaypointType.Transit));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(280f, -240f), AmbientWaypointType.Stop, 1.2f, AmbientAction.Idle)); // Mirador hacia la fuente
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(440f, -260f), AmbientWaypointType.Transit));
            predefinedPaths.Add(p1);

            // Ruta 2: Central Plaza Right-to-Left (Paseo frontal en sentido inverso)
            var p2 = new AmbientPath { pathName = "Front_Promenade_RtoL", defaultSpeed = 46f, maxConcurrentActors = 2 };
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(440f, -260f), AmbientWaypointType.Transit));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(280f, -240f), AmbientWaypointType.Transit));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(80f, -220f), AmbientWaypointType.Stop, 1.1f, AmbientAction.Idle));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-140f, -230f), AmbientWaypointType.Transit));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-340f, -210f), AmbientWaypointType.Stop, 1.0f, AmbientAction.Idle));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-540f, -220f), AmbientWaypointType.Transit));
            predefinedPaths.Add(p2);

            // Ruta 3: Mistral Garden Walk (Paseo medio en el sector ajardinado frente a los bancos y monumento)
            var p3 = new AmbientPath { pathName = "Cocina_Chilena_To_Plaza", defaultSpeed = 48f, maxConcurrentActors = 2 };
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-360f, -140f), AmbientWaypointType.Transit));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-200f, -130f), AmbientWaypointType.Stop, 1.5f, AmbientAction.Idle));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-120f, -150f), AmbientWaypointType.Transit));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(120f, -140f), AmbientWaypointType.Transit));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(260f, -150f), AmbientWaypointType.Stop, 1.2f, AmbientAction.Idle));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(400f, -160f), AmbientWaypointType.Transit));
            predefinedPaths.Add(p3);

            // Ruta 4: Front Plaza Stroll (Paseo despejado sobre el sector frontal superior al botón de inicio)
            var p4 = new AmbientPath { pathName = "Central_Plaza_Stroll", defaultSpeed = 50f, maxConcurrentActors = 2 };
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(-520f, -300f), AmbientWaypointType.Transit));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(-300f, -290f), AmbientWaypointType.Transit));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(-80f, -310f), AmbientWaypointType.Stop, 1.2f, AmbientAction.Idle));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(140f, -290f), AmbientWaypointType.Transit));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(340f, -310f), AmbientWaypointType.Stop, 1.0f, AmbientAction.Idle));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(440f, -300f), AmbientWaypointType.Transit));
            predefinedPaths.Add(p4);
        }

        public void ValidateAllPathsAgainstObstacles()
        {
            if (predefinedPaths == null || obstacleZones == null) return;

            foreach (var path in predefinedPaths)
            {
                if (path == null) continue;
                if (!path.ValidateRouteAgainstObstacles(obstacleZones, out string error))
                {
                    Debug.LogError($"[AmbientCharacterSpawner] RUTA INVÁLIDA: {error}");
                }
            }
        }

        private void LoadAvailableFriends()
        {
            availableFriends.Clear();
            var all = Resources.LoadAll<CharacterSO>("Characters");
            foreach (var ch in all)
            {
                if (ch == null || ch.characterID == "juan") continue;

                // Tarea A y B: Personajes elegibles para ambientación (canónicos 64 o personalizados verificados)
                if (ch.IsAmbientEligible)
                {
                    availableFriends.Add(ch);
                }
                else
                {
                    Debug.Log($"[AmbientCharacterSpawner] '{ch.characterID}' omitido del Main Menu: frames insuficientes o no elegible.");
                }
            }

            if (availableFriends.Count == 0)
            {
                Debug.LogWarning("[AmbientCharacterSpawner] No se encontraron CharacterSO elegibles en Resources/Characters.");
            }
        }

        private void PrewarmPool(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var actor = CreateNewActor();
                actor.DeactivateAndReset();
                actorPool.Enqueue(actor);
            }
        }

        private AmbientCharacterActor CreateNewActor()
        {
            if (actorPrefab != null)
            {
                var go = Instantiate(actorPrefab, ambientContainer);
                return go.GetComponent<AmbientCharacterActor>();
            }

            var actorGO = new GameObject("AmbientActor", typeof(RectTransform), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
            actorGO.transform.SetParent(ambientContainer, false);
            var rt = actorGO.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(166f, 125f);

            var actor = actorGO.GetComponent<AmbientCharacterActor>();
            return actor;
        }

        private void SpawnInitialCharactersImmediately()
        {
            int toSpawn = Mathf.Min(initialAmbientCharacters, availableFriends.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                var candidates = GetAvailableCandidates();
                if (candidates.Count == 0) break;

                CharacterSO chosen = candidates[Random.Range(0, candidates.Count)];
                AmbientPath path = predefinedPaths[i % predefinedPaths.Count];

                // Distribuir en diferentes waypoints para que salgan distribuidos con vida en la plaza
                int startWpIndex = (path.Count > 3) ? (i % 3) : 0;
                SpawnActorOnPath(chosen, path, startWpIndex);
            }
        }

        private IEnumerator SpawnLoopRoutine()
        {
            while (true)
            {
                // Si la población activa cae por debajo de la cuota inicial (ej. un personaje terminó su recorrido),
                // reabastecer rápidamente para que la plaza nunca quede vacía.
                if (activeActors.Count < initialAmbientCharacters)
                {
                    TrySpawnAmbientCharacter();
                    yield return new WaitForSeconds(Random.Range(1.2f, 2.5f));
                }
                else
                {
                    float delay = Random.Range(spawnIntervalMin, spawnIntervalMax);
                    yield return new WaitForSeconds(delay);

                    if (activeActors.Count < maxAmbientCharacters)
                    {
                        TrySpawnAmbientCharacter();
                    }
                }
            }
        }

        private List<CharacterSO> GetAvailableCandidates()
        {
            var candidates = new List<CharacterSO>();
            foreach (var f in availableFriends)
            {
                if (f != null && !activeFriendIDs.Contains(f.characterID) && f.IsAmbientEligible)
                {
                    candidates.Add(f);
                }
            }
            return candidates;
        }

        public bool TrySpawnAmbientCharacter()
        {
            if (availableFriends.Count == 0 || predefinedPaths.Count == 0) return false;

            var candidates = GetAvailableCandidates();
            if (candidates.Count == 0) return false;

            // Buscar una ruta válida que no supere su capacidad ni tenga el punto de spawn ocupado
            List<AmbientPath> viablePaths = new List<AmbientPath>();
            foreach (var path in predefinedPaths)
            {
                if (path == null || path.Count < 2) continue;

                // Contar cuántos actores están en esta ruta y verificar si el spawn está libre
                int actorsOnPath = 0;
                Vector2 spawnPos = path.GetWaypoint(0).position;
                bool spawnBlocked = false;

                foreach (var a in activeActors)
                {
                    if (a == null || !a.IsActive) continue;

                    if (a.AssignedPath == path)
                    {
                        actorsOnPath++;
                    }

                    // Comprobar cercanía al spawn (distancia mínima de separación)
                    if (Vector2.Distance(a.AnchoredPosition, spawnPos) < minSpawnSpacing)
                    {
                        spawnBlocked = true;
                    }
                }

                if (!spawnBlocked && actorsOnPath < path.maxConcurrentActors)
                {
                    viablePaths.Add(path);
                }
            }

            if (viablePaths.Count == 0) return false;

            CharacterSO chosenFriend = candidates[Random.Range(0, candidates.Count)];
            AmbientPath chosenPath = viablePaths[Random.Range(0, viablePaths.Count)];

            SpawnActorOnPath(chosenFriend, chosenPath, 0);
            return true;
        }

        private AmbientCharacterActor SpawnActorOnPath(CharacterSO friend, AmbientPath path, int startWpIndex = 0)
        {
            AmbientCharacterActor actor = actorPool.Count > 0 ? actorPool.Dequeue() : CreateNewActor();
            actor.gameObject.SetActive(true);

            activeFriendIDs.Add(friend.characterID);
            activeActors.Add(actor);

            actor.Initialize(friend, path, OnActorRouteFinished, startWpIndex);
            return actor;
        }

        private void OnActorRouteFinished(AmbientCharacterActor actor)
        {
            if (actor == null) return;

            if (actor.AssignedCharacter != null)
            {
                activeFriendIDs.Remove(actor.AssignedCharacter.characterID);
            }

            activeActors.Remove(actor);
            actor.DeactivateAndReset();
            actorPool.Enqueue(actor);
        }

        private void LateUpdate()
        {
            // SIBLING Y-SORTING RIGUROSO (Fase 7.UI.C.2 / Sección 45)
            // Personajes con menor Y (más cercanos a la cámara / primer plano) se dibujan encima de los lejanos.
            // Para UI de Unity, mayor siblingIndex = se renderiza por encima.
            // Ordenar por Y descendente: mayor Y (fondo) -> menor índice (0); menor Y (frente) -> mayor índice.
            if (activeActors == null || activeActors.Count <= 1 || ambientContainer == null) return;

            activeActors.Sort((a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;
                return b.AnchoredPosition.y.CompareTo(a.AnchoredPosition.y);
            });

            for (int i = 0; i < activeActors.Count; i++)
            {
                if (activeActors[i] != null && activeActors[i].transform.parent == ambientContainer)
                {
                    activeActors[i].transform.SetSiblingIndex(i);
                }
            }
        }

        private void OnDisable()
        {
            if (spawnLoopCoroutine != null)
            {
                StopCoroutine(spawnLoopCoroutine);
                spawnLoopCoroutine = null;
            }

            foreach (var a in activeActors)
            {
                if (a != null) a.DeactivateAndReset();
            }
            activeActors.Clear();
            activeFriendIDs.Clear();
        }

        private void OnDrawGizmos()
        {
            if (!drawGizmosInEditor) return;

            // Dibujar zonas de obstáculos en rojo
            if (obstacleZones != null)
            {
                Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
                foreach (var obs in obstacleZones)
                {
                    if (obs == null) continue;
                    Vector3 center = new Vector3(obs.bounds.center.x, obs.bounds.center.y, 0f);
                    Vector3 size = new Vector3(obs.bounds.width, obs.bounds.height, 0f);
                    Gizmos.DrawWireCube(center, size);
                }
            }

            // Dibujar rutas peatonales
            if (predefinedPaths != null)
            {
                for (int pIdx = 0; pIdx < predefinedPaths.Count; pIdx++)
                {
                    var path = predefinedPaths[pIdx];
                    if (path == null || path.waypoints == null) continue;

                    Color routeColor = Color.cyan;
                    if (pIdx == 1) routeColor = Color.yellow;
                    else if (pIdx == 2) routeColor = Color.green;
                    else if (pIdx == 3) routeColor = Color.magenta;

                    for (int i = 0; i < path.waypoints.Count; i++)
                    {
                        var wp = path.waypoints[i];
                        if (wp == null) continue;

                        Vector3 pos = new Vector3(wp.position.x, wp.position.y, 0f);

                        // Transit = Esfera Verde; Stop = Cubo Amarillo
                        if (wp.shouldPause)
                        {
                            Gizmos.color = Color.yellow;
                            Gizmos.DrawCube(pos, Vector3.one * 14f);
                        }
                        else
                        {
                            Gizmos.color = Color.green;
                            Gizmos.DrawSphere(pos, 6f);
                        }

                        // Línea hacia el siguiente waypoint
                        if (i < path.waypoints.Count - 1)
                        {
                            var nextWp = path.waypoints[i + 1];
                            if (nextWp != null)
                            {
                                Gizmos.color = routeColor;
                                Gizmos.DrawLine(pos, new Vector3(nextWp.position.x, nextWp.position.y, 0f));
                            }
                        }
                    }
                }
            }
        }

        private void OnGUI()
        {
            if (!debugAmbientCharacters) return;

            GUILayout.BeginArea(new Rect(10, 10, 460, 320), GUI.skin.box);
            GUILayout.Label("<b>[AMBIENT SYSTEM TELEMETRY - FASE 7.UI.C.1F / 7.UI.C.2]</b>");
            GUILayout.Label($"Actores Activos: {activeActors.Count} / {maxAmbientCharacters} (Pool: {actorPool.Count})");
            GUILayout.Label($"Friends Elegibles: {availableFriends.Count}");
            GUILayout.Label($"Zonas de Obstáculo: {obstacleZones.Count} | Rutas Predefinidas: {predefinedPaths.Count}");
            GUILayout.Space(4);

            for (int i = 0; i < activeActors.Count; i++)
            {
                var a = activeActors[i];
                if (a == null || a.AssignedCharacter == null) continue;
                string id = a.AssignedCharacter.characterID;
                string action = a.CurrentAction.ToString();
                string dir = a.CurrentDirection.ToString();
                string state = a.CurrentAnimationState.ToString();
                float h = a.CalculatedVisualHeight;
                float s = a.CurrentDepthScale;
                Vector2 pos = a.AnchoredPosition;
                GUILayout.Label($"#{i + 1}: <b>{id}</b> | {action}({dir}) [{state}] | H:{h:F0}px (x{s:F2}) | Pos:({pos.x:F0},{pos.y:F0})");
            }

            GUILayout.EndArea();
        }
    }
}
