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
    [DefaultExecutionOrder(100)] // Despues del ajuste del panel en MainMenuVisualController.LateUpdate.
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

        // Solo los ya cargados; los demás esperan como id hasta que les toque salir.
        private List<CharacterSO> availableFriends = new List<CharacterSO>();
        private readonly List<string> idsDisponibles = new List<string>();
        private HashSet<string> activeFriendIDs = new HashSet<string>();
        private List<AmbientCharacterActor> activeActors = new List<AmbientCharacterActor>();
        private Queue<AmbientCharacterActor> actorPool = new Queue<AmbientCharacterActor>();
        private Coroutine spawnLoopCoroutine;

        public int ActiveCount => activeActors.Count;
        public int PoolCount => actorPool.Count;
        public HashSet<string> ActiveFriendIDs => activeFriendIDs;
        public IReadOnlyList<CharacterSO> AvailableFriends { get { CargarTodos(); return availableFriends; } }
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

            presentation = GetComponent<MainMenuVisualController>();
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
                    if (obs != null && obs.bounds.yMin < -500f && obs.bounds.xMin > 200f)
                    {
                        hasOldBounds = true;
                        break;
                    }
                }
                if (!hasOldBounds) return;
            }
            if (obstacleZones == null) obstacleZones = new List<AmbientObstacleZone>();
            obstacleZones.Clear();

            // Plano de referencia centrado sobre VillaBackground (1920 x 1080).
            obstacleZones.Add(new AmbientObstacleZone("Fountain_Water_And_Statue", new Rect(-80, -540, 1040, 330)));
            obstacleZones.Add(new AmbientObstacleZone("Left_Kiosk_Cocina_Chilena", new Rect(-960, -320, 380, 420)));
            obstacleZones.Add(new AmbientObstacleZone("Right_Kiosk_Market", new Rect(650, -200, 310, 350)));
            obstacleZones.Add(new AmbientObstacleZone("Central_Mistral_Bust", new Rect(-180, -210, 360, 310)));
        }

        public void InitializeDefaultPathsIfEmpty(bool forceReset = false)
        {
            if (!forceReset && predefinedPaths != null && predefinedPaths.Count > 0) return;
            predefinedPaths ??= new List<AmbientPath>();
            predefinedPaths.Clear();
            AddPromenade("Front_Promenade_LtoR", -242, -540, -130);
            AddPromenade("Front_Promenade_RtoL", -306, -136, -548);
            AddPromenade("Cocina_Chilena_To_Plaza", -274, -544, -132);
            AddPromenade("Central_Plaza_Stroll", -338, -144, -550);
        }

        private void AddPromenade(string name, float ground, float start, float end)
        {
            var path = new AmbientPath { pathName = name, defaultSpeed = 46f, maxConcurrentActors = 1 };
            for (int i = 0; i <= 4; i++)
            {
                var feet = new Vector2(Mathf.Lerp(start, end, i / 4f), ground);
                path.waypoints.Add(i == 2
                    ? new AmbientWaypoint(feet, AmbientWaypointType.Stop, 1.2f, AmbientAction.Idle)
                    : new AmbientWaypoint(feet, AmbientWaypointType.Transit));
            }
            predefinedPaths.Add(path);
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
            idsDisponibles.Clear();
            var ids = VillaDelChef.Characters.CharacterCatalog.GetIds(VillaDelChef.Characters.CharacterFilter.All);
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id) || string.Equals(id, "juan", System.StringComparison.OrdinalIgnoreCase)) continue;
                if (VillaDelChef.Characters.TemporarilyDisabledCharacters.IsDisabled(id)) continue;
                idsDisponibles.Add(id);
            }

            if (idsDisponibles.Count == 0)
            {
                Debug.LogWarning("[AmbientCharacterSpawner] No se encontraron personajes en el índice.");
            }
        }

        // Tarea A y B: Personajes elegibles para ambientación (canónicos 64 o personalizados verificados)
        private static bool SirveParaElMenu(CharacterSO ch) =>
            ch != null && ch.characterID != "juan" && AmbientCharacterActor.HasMenuFrames(ch);

        private void CargarTodos()
        {
            for (int i = idsDisponibles.Count - 1; i >= 0; i--)
            {
                var ch = VillaDelChef.Characters.CharacterCatalog.Load(idsDisponibles[i]);
                if (!SirveParaElMenu(ch)) idsDisponibles.RemoveAt(i);
                else if (!availableFriends.Contains(ch)) availableFriends.Add(ch);
            }
        }

        private CharacterSO ElegirCandidato()
        {
            var libres = idsDisponibles.FindAll(id => !activeFriendIDs.Contains(id));
            int antes = libres.Count;
            var probados = new List<string>(libres);
            var elegido = VillaDelChef.Characters.CharacterCatalog.TomarAlAzar(libres, SirveParaElMenu);
            if (libres.Count < antes)
            {
                foreach (var id in probados)
                {
                    if (libres.Contains(id)) continue;
                    idsDisponibles.Remove(id);
                    Debug.Log($"[AmbientCharacterSpawner] '{id}' omitido del Main Menu: frames insuficientes o no elegible.");
                }
            }
            if (elegido != null && !availableFriends.Contains(elegido)) availableFriends.Add(elegido);
            return elegido;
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
            int toSpawn = Mathf.Min(initialAmbientCharacters, idsDisponibles.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                CharacterSO chosen = ElegirCandidato();
                if (chosen == null) break;

                AmbientPath path = predefinedPaths[i % predefinedPaths.Count];

                // Distribuir en diferentes waypoints para que salgan distribuidos con vida en la plaza
                int startWpIndex = path.Count >= 5 && i >= 2 ? i - 1 : 0;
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

        public bool TrySpawnAmbientCharacter()
        {
            if (idsDisponibles.Count == 0 || predefinedPaths.Count == 0) return false;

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

            CharacterSO chosenFriend = ElegirCandidato();
            if (chosenFriend == null) return false;
            AmbientPath chosenPath = viablePaths[Random.Range(0, viablePaths.Count)];

            SpawnActorOnPath(chosenFriend, chosenPath, 0);
            return true;
        }

        private AmbientCharacterActor SpawnActorOnPath(CharacterSO friend, AmbientPath path, int startWpIndex = 0)
        {
            AmbientCharacterActor actor = actorPool.Count > 0 ? actorPool.Dequeue() : CreateNewActor();
            _ = actor.VisibilityGroup;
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

        private MainMenuVisualController presentation;
        private readonly Vector3[] corners = new Vector3[4];

        private Rect InParentSpace(RectTransform target)
        {
            target.GetWorldCorners(corners);
            Vector2 min = ambientContainer.parent.InverseTransformPoint(corners[0]);
            Vector2 max = ambientContainer.parent.InverseTransformPoint(corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private void LateUpdate() => RefreshPresentation();

        public void RefreshPresentation()
        {
            if (ambientContainer == null || activeActors.Count == 0) return;
            if (presentation != null && presentation.villaBackgroundImage != null &&
                ambientContainer.parent is RectTransform viewport)
            {
                // Seguir EnvelopeParent, zoom y paralaje sin variar la escala entre actores.
                var background = InParentSpace(presentation.villaBackgroundImage.rectTransform);
                ambientContainer.localPosition = background.center;
                ambientContainer.localScale = Vector3.one * (background.height / 1080f);
                var panel = presentation.menuButtonsPanel;
                bool hasPanel = panel != null && panel.gameObject.activeInHierarchy;
                Rect buttons = hasPanel ? InParentSpace(panel) : default;
                foreach (var actor in activeActors)
                {
                    if (actor == null) continue;
                    Rect frame = InParentSpace(actor.characterImage.rectTransform);
                    bool visible = viewport.rect.Contains(frame.min) && viewport.rect.Contains(frame.max)
                        && !(hasPanel && buttons.Overlaps(frame));
                    var group = actor.VisibilityGroup;
                    float alpha = visible ? 1f : 0f;
                    if (group.alpha != alpha) group.alpha = alpha;
                }
            }

            // Un solo responsable del orden de dibujo, incluso al reciclar actores.
            for (int i = 1; i < activeActors.Count; i++)
            {
                if (CompareDepth(activeActors[i - 1], activeActors[i]) <= 0) continue;
                activeActors.Sort(depthComparison);
                break;
            }

            for (int i = 0; i < activeActors.Count; i++)
            {
                if (activeActors[i] != null && activeActors[i].transform.parent == ambientContainer)
                {
                    var actorTransform = activeActors[i].transform;
                    if (actorTransform.GetSiblingIndex() != i) actorTransform.SetSiblingIndex(i);
                }
            }
        }

        private static readonly System.Comparison<AmbientCharacterActor> depthComparison = CompareDepth;

        private static int CompareDepth(AmbientCharacterActor a, AmbientCharacterActor b)
        {
            if (a == null) return b == null ? 0 : 1;
            if (b == null) return -1;
            return b.AnchoredPosition.y.CompareTo(a.AnchoredPosition.y);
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
