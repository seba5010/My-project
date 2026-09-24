using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Spawner de personajes ambientales para el Living Main Menu (Fase 7.UI).
    /// Controla la población ambiental (3–6 Friends en trajes casuales rnormal)
    /// mediante rutas peatonales con waypoints y Object Pooling para rendimiento óptimo en móvil.
    /// </summary>
    public class AmbientCharacterSpawner : MonoBehaviour
    {
        [Header("Spawn Settings")]
        [Range(1, 4)] public int minActiveCharacters = 3;
        [Range(3, 7)] public int maxActiveCharacters = 5;
        public float minSpawnDelay = 4.0f;
        public float maxSpawnDelay = 8.0f;

        [Header("Hierarchy & Pooling")]
        public RectTransform ambientContainer;
        public GameObject actorPrefab;

        [Header("Paths Definition")]
        public List<AmbientPath> predefinedPaths = new List<AmbientPath>();

        private List<CharacterSO> availableFriends = new List<CharacterSO>();
        private HashSet<string> activeFriendIDs = new HashSet<string>();
        private List<AmbientCharacterActor> activeActors = new List<AmbientCharacterActor>();
        private Queue<AmbientCharacterActor> actorPool = new Queue<AmbientCharacterActor>();
        private Coroutine spawnLoopCoroutine;

        private void Start()
        {
            if (ambientContainer == null)
            {
                var go = new GameObject("AmbientCharacters_Container", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                ambientContainer = go.GetComponent<RectTransform>();
            }

            LoadAvailableFriends();
            InitializeDefaultPathsIfEmpty();
            PrewarmPool(maxActiveCharacters);

            if (spawnLoopCoroutine != null) StopCoroutine(spawnLoopCoroutine);
            spawnLoopCoroutine = StartCoroutine(SpawnLoopRoutine());
        }

        private void LoadAvailableFriends()
        {
            availableFriends.Clear();
            var all = Resources.LoadAll<CharacterSO>("Characters");
            foreach (var ch in all)
            {
                if (ch != null && (ch.normalPreview != null || (ch.normalWalkSprites != null && ch.normalWalkSprites.Length > 0)))
                {
                    availableFriends.Add(ch);
                }
            }

            if (availableFriends.Count == 0)
            {
                Debug.LogWarning("[AmbientCharacterSpawner] No se encontraron CharacterSO con rnormal en Resources/Characters.");
            }
        }

        private void InitializeDefaultPathsIfEmpty()
        {
            if (predefinedPaths != null && predefinedPaths.Count > 0) return;

            // Ruta 1: Plaza Principal (Izquierda a Derecha con pausa en el centro)
            var p1 = new AmbientPath { pathName = "Plaza_Izquierda_Derecha", defaultSpeed = 55f };
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-600f, -220f)));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-150f, -200f), 1.5f, AmbientAction.Think));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(250f, -240f), 1.0f, AmbientAction.Celebrate));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(650f, -220f)));
            predefinedPaths.Add(p1);

            // Ruta 2: Frente al Restaurante (Derecha a Izquierda)
            var p2 = new AmbientPath { pathName = "Restaurante_Derecha_Izquierda", defaultSpeed = 60f };
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(650f, -320f)));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(100f, -330f), 2.0f, AmbientAction.Idle));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-300f, -310f), 1.2f, AmbientAction.Think));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-650f, -320f)));
            predefinedPaths.Add(p2);

            // Ruta 3: Bulevar Superior / Mercado (Izquierda a Derecha en profundidad)
            var p3 = new AmbientPath { pathName = "Bulevar_Superior", defaultSpeed = 48f };
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-550f, 40f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(0f, 60f), 2.2f, AmbientAction.Idle));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(550f, 40f)));
            predefinedPaths.Add(p3);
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

            // Fallback procedural garantizado si no hay prefab
            var actorGO = new GameObject("AmbientActor", typeof(RectTransform), typeof(UnityEngine.UI.Image), typeof(AmbientCharacterActor));
            actorGO.transform.SetParent(ambientContainer, false);
            var rt = actorGO.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(72f, 72f);
            var img = actorGO.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;

            var actor = actorGO.GetComponent<AmbientCharacterActor>();
            actor.characterImage = img;
            return actor;
        }

        private IEnumerator SpawnLoopRoutine()
        {
            // Spawn inicial de personajes mínimos
            for (int i = 0; i < minActiveCharacters; i++)
            {
                TrySpawnAmbientCharacter();
                yield return new WaitForSeconds(1.2f);
            }

            while (true)
            {
                float delay = Random.Range(minSpawnDelay, maxSpawnDelay);
                yield return new WaitForSeconds(delay);

                if (activeActors.Count < maxActiveCharacters)
                {
                    TrySpawnAmbientCharacter();
                }
            }
        }

        public bool TrySpawnAmbientCharacter()
        {
            if (availableFriends.Count == 0 || predefinedPaths.Count == 0) return false;

            // Seleccionar un Friend que NO esté activo en este momento (0 duplicación)
            var candidates = new List<CharacterSO>();
            foreach (var f in availableFriends)
            {
                if (!activeFriendIDs.Contains(f.characterID))
                {
                    candidates.Add(f);
                }
            }

            if (candidates.Count == 0) return false;

            CharacterSO chosenFriend = candidates[Random.Range(0, candidates.Count)];
            AmbientPath chosenPath = predefinedPaths[Random.Range(0, predefinedPaths.Count)];

            AmbientCharacterActor actor = actorPool.Count > 0 ? actorPool.Dequeue() : CreateNewActor();
            actor.gameObject.SetActive(true);

            activeFriendIDs.Add(chosenFriend.characterID);
            activeActors.Add(actor);

            actor.Initialize(chosenFriend, chosenPath, OnActorRouteFinished);
            return true;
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
    }
}
