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
        [Range(3, 5)] public int initialAmbientCharacters = 4;
        [Range(4, 8)] public int maxAmbientCharacters = 6;
        public float spawnIntervalMin = 5.0f;
        public float spawnIntervalMax = 10.0f;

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

        public int ActiveCount => activeActors.Count;
        public int PoolCount => actorPool.Count;
        public HashSet<string> ActiveFriendIDs => activeFriendIDs;

        public void InitializeSpawner()
        {
            if (ambientContainer == null)
            {
                var go = new GameObject("AmbientCharacters_Container", typeof(RectTransform));
                go.transform.SetParent(transform, false);
                ambientContainer = go.GetComponent<RectTransform>();
            }

            LoadAvailableFriends();
            InitializeDefaultPathsIfEmpty();
            PrewarmPool(8);
        }

        private void Start()
        {
            InitializeSpawner();
            SpawnInitialCharactersImmediately();

            if (spawnLoopCoroutine != null) StopCoroutine(spawnLoopCoroutine);
            spawnLoopCoroutine = StartCoroutine(SpawnLoopRoutine());
        }

        private void LoadAvailableFriends()
        {
            availableFriends.Clear();
            var all = Resources.LoadAll<CharacterSO>("Characters");
            foreach (var ch in all)
            {
                if (ch != null && (ch.normalPreview != null || ch.GetPreviewSprite(CharacterOutfit.Normal, false) != null))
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

            // Ruta 1: Plaza Principal (Cruza adoquines inferiores frente al cartel de bienvenida)
            var p1 = new AmbientPath { pathName = "Plaza_Boulevard", defaultSpeed = 50f };
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-750f, -340f)));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-300f, -350f)));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(0f, -360f), 1.5f, AmbientAction.Think));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(350f, -350f), 1.0f, AmbientAction.Celebrate));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(750f, -340f)));
            predefinedPaths.Add(p1);

            // Ruta 2: Frente al Restaurante y Cocina Abierta
            var p2 = new AmbientPath { pathName = "Restaurant_Front", defaultSpeed = 55f };
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(700f, -220f)));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(200f, -225f), 2.0f, AmbientAction.Idle));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-120f, -220f), 1.8f, AmbientAction.Think));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-450f, -230f)));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-720f, -250f)));
            predefinedPaths.Add(p2);

            // Ruta 3: Puestos del Mercado (Panadería / Carnicería / Verdulería)
            var p3 = new AmbientPath { pathName = "Market_Street", defaultSpeed = 48f };
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(680f, -60f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(440f, -110f), 2.2f, AmbientAction.Idle));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(280f, -180f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(80f, -270f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-500f, -360f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-750f, -370f)));
            predefinedPaths.Add(p3);

            // Ruta 4: Sendero lateral del Huerto hacia la Fuente
            var p4 = new AmbientPath { pathName = "Garden_To_Fountain", defaultSpeed = 52f };
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(-680f, -270f)));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(-250f, -300f)));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(120f, -340f)));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(380f, -370f), 2.0f, AmbientAction.Celebrate));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(720f, -360f)));
            predefinedPaths.Add(p4);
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

        private void SpawnInitialCharactersImmediately()
        {
            int toSpawn = Mathf.Min(initialAmbientCharacters, availableFriends.Count);
            for (int i = 0; i < toSpawn; i++)
            {
                // Escoger un friend no activo
                var candidates = GetAvailableCandidates();
                if (candidates.Count == 0) break;

                CharacterSO chosen = candidates[Random.Range(0, candidates.Count)];
                AmbientPath path = predefinedPaths[i % predefinedPaths.Count];

                // Distribuir en diferentes waypoints para que no salgan todos amontonados
                int startWpIndex = (path.Count > 2) ? 1 : 0;
                SpawnActorOnPath(chosen, path, startWpIndex);
            }
        }

        private IEnumerator SpawnLoopRoutine()
        {
            while (true)
            {
                float delay = Random.Range(spawnIntervalMin, spawnIntervalMax);
                yield return new WaitForSeconds(delay);

                if (activeActors.Count < maxAmbientCharacters)
                {
                    TrySpawnAmbientCharacter();
                }
            }
        }

        private List<CharacterSO> GetAvailableCandidates()
        {
            var candidates = new List<CharacterSO>();
            foreach (var f in availableFriends)
            {
                if (f != null && !activeFriendIDs.Contains(f.characterID))
                {
                    candidates.Add(f);
                }
            }
            return candidates;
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

        public bool TrySpawnAmbientCharacter()
        {
            if (availableFriends.Count == 0 || predefinedPaths.Count == 0) return false;

            var candidates = GetAvailableCandidates();
            if (candidates.Count == 0) return false;

            CharacterSO chosenFriend = candidates[Random.Range(0, candidates.Count)];
            AmbientPath chosenPath = predefinedPaths[Random.Range(0, predefinedPaths.Count)];

            SpawnActorOnPath(chosenFriend, chosenPath, 0);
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
