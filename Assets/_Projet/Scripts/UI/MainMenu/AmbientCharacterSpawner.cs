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

        [Header("Debug")]
        public bool debugAmbientCharacters = false;

        private List<CharacterSO> availableFriends = new List<CharacterSO>();
        private HashSet<string> activeFriendIDs = new HashSet<string>();
        private List<AmbientCharacterActor> activeActors = new List<AmbientCharacterActor>();
        private Queue<AmbientCharacterActor> actorPool = new Queue<AmbientCharacterActor>();
        private Coroutine spawnLoopCoroutine;

        public int ActiveCount => activeActors.Count;
        public int PoolCount => actorPool.Count;
        public HashSet<string> ActiveFriendIDs => activeFriendIDs;
        public IReadOnlyList<CharacterSO> AvailableFriends => availableFriends;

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
                if (ch == null) continue;

                // Tarea A y B: Solo personajes con 64 frames canónicos de movimientos_rnormal
                if (ch.HasCanonicalMovementSprites)
                {
                    availableFriends.Add(ch);
                }
                else
                {
                    Debug.LogWarning($"[AmbientCharacterSpawner] '{ch.characterID}' excluido del Main Menu: no cuenta con los 64 frames canónicos de movimientos_rnormal.");
                }
            }

            if (availableFriends.Count == 0)
            {
                Debug.LogWarning("[AmbientCharacterSpawner] No se encontraron CharacterSO con 64 frames canónicos en Resources/Characters.");
            }
        }

        private void InitializeDefaultPathsIfEmpty()
        {
            if (predefinedPaths != null && predefinedPaths.Count > 0) return;

            // Ruta 1: Plaza Boulevard (Paseo Central frente a la estatua y entre la estatua y la fuente)
            var p1 = new AmbientPath { pathName = "Plaza_Boulevard", defaultSpeed = 50f };
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-620f, -265f)));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-320f, -275f)));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(-40f, -285f), 1.5f, AmbientAction.Think));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(200f, -255f)));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(500f, -155f), 1.0f, AmbientAction.Celebrate));
            p1.waypoints.Add(new AmbientWaypoint(new Vector2(670f, -135f)));
            predefinedPaths.Add(p1);

            // Ruta 2: Frente al Kiosco de Cocina Chilena hacia la plaza
            var p2 = new AmbientPath { pathName = "Cocina_Chilena_Walk", defaultSpeed = 52f };
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-640f, -135f)));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-545f, -210f), 2.0f, AmbientAction.Think));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-395f, -285f)));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(-170f, -320f), 1.5f, AmbientAction.Idle));
            p2.waypoints.Add(new AmbientWaypoint(new Vector2(15f, -375f)));
            predefinedPaths.Add(p2);

            // Ruta 3: Paseo Frontal por los adoquines frente a la Fuente
            var p3 = new AmbientPath { pathName = "Fountain_Promenade", defaultSpeed = 48f };
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-510f, -415f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(-170f, -435f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(125f, -450f), 1.8f, AmbientAction.Celebrate));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(425f, -450f)));
            p3.waypoints.Add(new AmbientWaypoint(new Vector2(670f, -435f)));
            predefinedPaths.Add(p3);

            // Ruta 4: Puesto Mote con Huesillos hacia la Plaza Central (rodeando la fuente por detrás)
            var p4 = new AmbientPath { pathName = "Market_To_Plaza", defaultSpeed = 50f };
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(630f, -135f)));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(500f, -165f)));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(220f, -230f), 1.5f, AmbientAction.Think));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(-95f, -265f)));
            p4.waypoints.Add(new AmbientWaypoint(new Vector2(-470f, -340f)));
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

            // Tarea D: Contenedor base con RectTransform fijo y pivot inferior centrado (0.5, 0)
            var actorGO = new GameObject("AmbientActor", typeof(RectTransform), typeof(AmbientSpriteAnimator), typeof(AmbientCharacterActor));
            actorGO.transform.SetParent(ambientContainer, false);
            var rt = actorGO.GetComponent<RectTransform>();
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(166f, 125f);

            var imgGO = new GameObject("CharacterImage", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            imgGO.transform.SetParent(actorGO.transform, false);
            var imgRt = imgGO.GetComponent<RectTransform>();
            imgRt.pivot = new Vector2(0.5f, 0f);
            imgRt.anchorMin = new Vector2(0.5f, 0f);
            imgRt.anchorMax = new Vector2(0.5f, 0f);
            imgRt.anchoredPosition = Vector2.zero;
            imgRt.sizeDelta = new Vector2(166f, 125f);

            var img = imgGO.GetComponent<UnityEngine.UI.Image>();
            img.raycastTarget = false;

            var spriteAnim = actorGO.GetComponent<AmbientSpriteAnimator>();
            spriteAnim.SetTargetImage(img);

            var actor = actorGO.GetComponent<AmbientCharacterActor>();
            actor.characterImage = img;
            actor.spriteAnimator = spriteAnim;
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
                if (f != null && !activeFriendIDs.Contains(f.characterID) && f.HasCanonicalMovementSprites)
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

        private void OnGUI()
        {
            if (!debugAmbientCharacters) return;

            GUILayout.BeginArea(new Rect(10, 10, 380, 260), GUI.skin.box);
            GUILayout.Label("<b>[AMBIENT SYSTEM DEBUG]</b>");
            GUILayout.Label($"Actores Activos: {activeActors.Count} / {maxAmbientCharacters} (Pool: {actorPool.Count})");
            GUILayout.Label($"Friends Disponibles con 64 frames: {availableFriends.Count}");
            GUILayout.Space(4);

            for (int i = 0; i < activeActors.Count; i++)
            {
                var a = activeActors[i];
                if (a == null || a.AssignedCharacter == null) continue;
                string id = a.AssignedCharacter.characterID;
                string state = a.CurrentAnimationState.ToString();
                string dir = a.LastFacingDirection.ToString();
                float h = a.CalculatedVisualHeight;
                float s = a.CurrentDepthScale;
                Vector2 pos = a.AnchoredPosition;
                GUILayout.Label($"#{i + 1}: <b>{id}</b> | {state} ({dir}) | H:{h:F0}px (x{s:F2}) | Pos:({pos.x:F0},{pos.y:F0})");
            }

            GUILayout.EndArea();
        }
    }
}
