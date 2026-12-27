using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    public class CustomerManager : MonoBehaviour
    {
        public static CustomerManager Instance { get; private set; }

        [Header("Customer Archetypes")]
        public List<CustomerSO> availableCustomerTypes = new List<CustomerSO>();
        public GameObject customerPrefab;

        [Header("Friends Cast (Social Integration)")]
        public List<CharacterSO> availableFriends = new List<CharacterSO>();

        [Header("Spawn Positions (Grid Coordinates)")]
        [Tooltip("Umbral interior de Entrance_DoubleDoors dentro del comedor de 02_Restaurant (R1C / R37).")]
        public Vector2Int entranceGridPos = new Vector2Int(16, 15);
        [Tooltip("Punto interior de retiro y despawn en el umbral de Entrance_DoubleDoors (R1C / R37).")]
        public Vector2Int exitGridPos = new Vector2Int(16, 15);

        [Header("Spawning Dynamics")]
        public float minSpawnInterval = 8f;
        public float maxSpawnInterval = 18f;
        public int maxSimultaneousCustomers = 5;

        [Header("Opening Ramp (UAT-017)")]
        [Tooltip("Espera mínima tras abrir antes de admitir al primer comensal.")]
        [SerializeField] private float openGraceSeconds = 3f;
        [Tooltip("Ventana inicial con llegadas controladas para evitar una oleada al abrir.")]
        [SerializeField] private float firstServiceWindowSeconds = 30f;
        [Tooltip("Tope de comensales simultáneos durante la ventana inicial; no reemplaza al tope global.")]
        [SerializeField] private int maxCustomersDuringFirstWindow = 2;

        public List<CustomerController> activeCustomers = new List<CustomerController>();
        private Coroutine spawnRoutine;
        private bool admittingCustomers;
        private float openedAt = float.NegativeInfinity;

        public int ActiveCustomerCount
        {
            get
            {
                int count = 0;
                foreach (var customer in activeCustomers)
                    if (customer != null && customer.gameObject.activeInHierarchy) count++;
                return count;
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            // Migración R1C / R37: clientes aparecen y se van en el umbral interior de Entrance_DoubleDoors (16, 15), dentro del edificio.
            if (entranceGridPos == new Vector2Int(0, 15) || entranceGridPos == Vector2Int.zero || entranceGridPos == new Vector2Int(16, 20) || entranceGridPos == new Vector2Int(16, 16))
            {
                entranceGridPos = new Vector2Int(16, 15);
            }
            if (exitGridPos == new Vector2Int(0, 15) || exitGridPos == Vector2Int.zero || exitGridPos == new Vector2Int(16, 20) || exitGridPos == new Vector2Int(16, 16))
            {
                exitGridPos = new Vector2Int(16, 15);
            }

            // En 05_Vicuna o 04_ShopInterior no se generan comensales de mesa (solo en el restaurante).
            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            if (string.Equals(activeScene, VillaDelChef.NPC.ShopTransitionManager.CitySceneName, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(activeScene, VillaDelChef.NPC.ShopTransitionManager.ShopInteriorSceneName, System.StringComparison.OrdinalIgnoreCase))
            {
                return;
            }
            if (VillaDelChef.Restaurant.ReviewService.Instance == null)
                new GameObject("ReviewService").AddComponent<VillaDelChef.Restaurant.ReviewService>();

            if (availableCustomerTypes == null || availableCustomerTypes.Count == 0)
            {
                availableCustomerTypes = new List<CustomerSO>(Resources.LoadAll<CustomerSO>("Customers"));
            }

            // Carga perezosa: si availableFriends no fue asignado manualmente, se resuelve bajo demanda desde CharacterCatalog.

            if (ObjectPoolManager.Instance != null && customerPrefab != null)
            {
                ObjectPoolManager.Instance.Prewarm("Customers", customerPrefab, 8);
            }

            GameEvents.OnCustomerLeft += HandleCustomerLeft;
            GameEvents.OnCustomerServed += HandleCustomerServed;

            if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingStateChanged += HandleOperatingStateChanged;
                RestaurantOperatingManager.Instance.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
                if (RestaurantOperatingManager.Instance.IsOpen) openedAt = Time.time;
            }

            hasStarted = true;
            restoreRoutine = StartCoroutine(RestoreWaitingDiners());
            spawnRoutine = StartCoroutine(SpawnLoop());
        }

        private bool hasStarted;
        private bool restoredDiners;
        private Coroutine restoreRoutine;
        public bool IsRestoringWaitingDiners { get; private set; }

        private void OnDisable()
        {
            // Desactivar el GameObject detiene la corrutina. Deshabilitar solo el componente no.
            if (!gameObject.activeInHierarchy)
            {
                IsRestoringWaitingDiners = false;
                restoreRoutine = null;
            }
        }

        public void PopulateWaitingDiners(Save.SaveData data)
        {
            if (data == null) return;
            // El arranque puede guardar mientras BuildManager todavía enlaza las sillas.
            // Si no había comensales pendientes por restaurar, no congelar la persistencia.
            if (!restoredDiners)
            {
                if (data.waitingDiners == null || data.waitingDiners.Count == 0)
                {
                    restoredDiners = true;
                }
                else
                {
                    return;
                }
            }
            data.waitingDiners = new List<Save.WaitingDinerSaveEntry>();
            foreach (var diner in activeCustomers)
            {
                if (diner == null || !diner.isActiveAndEnabled) continue;
                var entry = diner.CaptureWaitingDiner();
                if (entry != null) data.waitingDiners.Add(entry);
            }
        }

        private IEnumerator RestoreWaitingDiners()
        {
            IsRestoringWaitingDiners = true;
            try
            {
                yield return null;
                var build = BuildManager.Instance;
                var save = Save.SaveManager.ExistingInstance;
                int waitFrames = 0;
                while ((build == null || save == null) && waitFrames < 30)
                {
                    waitFrames++;
                    yield return null;
                    build = BuildManager.Instance;
                    save = Save.SaveManager.ExistingInstance;
                }

                var entries = save?.CurrentSave?.waitingDiners;
                if (build == null)
                {
                    if (entries == null || entries.Count == 0)
                    {
                        restoredDiners = true;
                    }
                    yield break;
                }

                while (build != null && !build.FurnitureLayoutInitialized) yield return null;
                if (build == null) yield break;

                save = Save.SaveManager.ExistingInstance;
                RestoreDinersAtTables(build, save);
                restoredDiners = true;
            }
            finally
            {
                IsRestoringWaitingDiners = false;
                restoreRoutine = null;
            }
            RestaurantOperatingManager.Instance?.ReevaluateOperatingState();
        }

        private void RestoreDinersAtTables(BuildManager build, Save.SaveManager save)
        {
            var entries = save?.CurrentSave?.waitingDiners;
            if (entries != null)
            {
                var excluded = GetExcludedDinerIdentities(save.CurrentSave);
                var resumed = new HashSet<string>();
                foreach (var entry in entries)
                {
                    if (entry == null || entry.patience <= 0) continue;
                    if (excluded.Contains(entry.characterID) || IsFriendCurrentlyCustomer(entry.characterID)) continue;
                    var table = build.activeFurniture.Find(o => o is Table &&
                        o.gridPosition == new Vector2Int(entry.tableX, entry.tableY)) as Table;
                    if (table == null || !table.HasAvailableChair()) continue;
                    var chair = table.chairs.Find(c => c != null && !c.isOccupied &&
                        c.gridPosition == new Vector2Int(entry.chairX, entry.chairY));
                    var type = availableCustomerTypes.Find(c => c != null && c.customerID == entry.customerID);
                    var friend = availableFriends != null
                        ? availableFriends.Find(c => c != null &&
                            (string.Equals(c.characterID, entry.characterID, System.StringComparison.OrdinalIgnoreCase) ||
                             string.Equals(c.name, entry.characterID, System.StringComparison.OrdinalIgnoreCase)))
                        : null;
                    if (friend == null)
                    {
                        friend = VillaDelChef.Characters.CharacterCatalog.Load(entry.characterID);
                    }
                    var recipe = RecipeManager.Instance != null ? RecipeManager.Instance.GetRecipeByID(entry.recipeID) : null;
                    if (chair == null || type == null || !IsEligibleCustomerAppearance(friend) || recipe == null) continue;
                    // Revalidar con la identidad canónica resuelta: un save antiguo puede
                    // traer el nombre del asset en vez del characterID.
                    if (IsFriendCurrentlyCustomer(friend.characterID)) continue;
                    var diner = InstantiateCustomer(type, friend, false, resuming: true);
                    if (diner == null) continue;
                    diner.ResumeWaiting(entry, table, chair, recipe);
                    if (!string.IsNullOrEmpty(entry.episodeOrderID)) resumed.Add(entry.episodeOrderID);
                }

                // Una mesa, silla o receta ausente tambi?n deja la comanda sin cliente.
                var stories = StoryEpisodes.StoryEpisodeService.Instance;
                if (stories != null)
                {
                    foreach (var entry in entries)
                        if (entry != null && !string.IsNullOrEmpty(entry.episodeOrderID) && !resumed.Contains(entry.episodeOrderID))
                            stories.DiscardUnrestoredOrder(entry.episodeOrderID, entry.episodeStoryID);
                }
            }

            ConvertOrphanedEatingTablesToDirty(build);
        }

        private void ConvertOrphanedEatingTablesToDirty(BuildManager build)
        {
            if (build == null || build.activeFurniture == null) return;
            foreach (var obj in build.activeFurniture)
            {
                if (!(obj is Table table) || table.IsBeingDestroyed || !table.gameObject.activeInHierarchy) continue;
                if (table.tableState != TableState.Eating) continue;
                if (table.currentCustomer != null || table.currentParty != null) continue;
                if (HasActiveCustomerAtTable(table)) continue;

                table.MarkDirty();
            }
        }

        private bool HasActiveCustomerAtTable(Table table)
        {
            if (table == null) return false;
            foreach (var customer in activeCustomers)
            {
                if (customer == null || !customer.isActiveAndEnabled) continue;
                if (customer.assignedTable == table) return true;
                if (customer.assignedChair != null && customer.assignedChair.attachedTable == table) return true;
            }
            return false;
        }

        private void Update()
        {
            if (restoredDiners && !float.IsNegativeInfinity(openedAt)) return;

            if (hasStarted && !restoredDiners && !IsRestoringWaitingDiners && restoreRoutine == null &&
                BuildManager.Instance != null && Save.SaveManager.ExistingInstance != null)
            {
                restoreRoutine = StartCoroutine(RestoreWaitingDiners());
            }
            // Fallback si el manager de operación se crea después que este componente.
            if (float.IsNegativeInfinity(openedAt) && RestaurantOperatingManager.Instance != null &&
                RestaurantOperatingManager.Instance.IsOpen)
            {
                openedAt = Time.time;
            }
        }

        private void HandleOperatingStateChanged(bool isOpen)
        {
            if (!isOpen)
            {
                if (ActiveCustomerCount == 0)
                {
                    TrimUnusedCharacterCache(force: true);
                }
                return;
            }

            // Al reabrir, reiniciar la espera para que un temporizador residual no
            // dispare una llegada inmediata.
            openedAt = Time.time;
            if (restoreRoutine != null)
            {
                StopCoroutine(restoreRoutine);
                restoreRoutine = null;
            }
            // StopCoroutine no garantiza ejecutar el finally del iterador:
            // liberar el flag para que Update() relance la restauración si
            // todavía no se restauraron los comensales guardados.
            IsRestoringWaitingDiners = false;
            if (spawnRoutine != null) StopCoroutine(spawnRoutine);
            spawnRoutine = StartCoroutine(SpawnLoop());
        }

        private void HandleOperatingPhaseChanged(RestaurantOperatingState phase)
        {
            if (phase == RestaurantOperatingState.Closed)
            {
                TrimUnusedCharacterCache(force: true);
            }
        }

        [Header("Progression Thresholds")]
        [SerializeField] private int helperIntroCustomersRequired = 3;
        public int HelperIntroCustomersRequired => helperIntroCustomersRequired;

        /// <summary>
        /// D20: Devuelve todos los comensales activos al ObjectPoolManager (DontDestroyOnLoad)
        /// al abandonar 02_Restaurant para evitar clientes fantasma en 05_Vicuna o 04_ShopInterior.
        /// </summary>
        public void ReleaseAllActiveCustomersToPool()
        {
            if (activeCustomers == null || activeCustomers.Count == 0) return;

            var snapshot = new List<CustomerController>(activeCustomers);
            var releasedIds = new List<string>(snapshot.Count);
            for (int i = 0; i < snapshot.Count; i++)
            {
                string id = GetCustomerCharacterId(snapshot[i]);
                if (!string.IsNullOrEmpty(id)) releasedIds.Add(id);
            }
            activeCustomers.Clear();

            // Liberar reservas de grupos antes de despawnear miembros para no dejar mesas
            // reservadas/sucias bloqueadas por un party controller huérfano.
            var releasedParties = new HashSet<CustomerPartyController>();
            for (int i = 0; i < snapshot.Count; i++)
            {
                CustomerController customer = snapshot[i];
                if (customer == null) continue;
                var party = customer.partyController;
                if (party != null && releasedParties.Add(party))
                {
                    var partyTable = party.targetTable;
                    if (partyTable != null)
                        partyTable.CancelPartyReservation(party);
                    if (party.gameObject != null)
                        Destroy(party.gameObject);
                }
            }

            for (int i = 0; i < snapshot.Count; i++)
            {
                CustomerController customer = snapshot[i];
                if (customer == null) continue;

                if (ObjectPoolManager.Instance != null)
                {
                    ObjectPoolManager.Instance.Despawn(customer.gameObject);
                }
                else
                {
                    customer.gameObject.SetActive(false);
                }
            }

            if (!RuntimeLifecycle.IsQuitting && releasedIds.Count > 0)
            {
                HashSet<string> protectedIds = CollectProtectedCharacterIds();
                for (int i = 0; i < releasedIds.Count; i++)
                {
                    string id = releasedIds[i];
                    if (!protectedIds.Contains(id))
                    {
                        VillaDelChef.Characters.CharacterCatalog.Release(id);
                    }
                }
                VillaDelChef.Characters.CharacterCatalog.TrimUnused(protectedIds, force: false);
            }
        }

        private void OnDestroy()
        {
            GameEvents.OnCustomerLeft -= HandleCustomerLeft;
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingStateChanged -= HandleOperatingStateChanged;
                RestaurantOperatingManager.Instance.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
            }
            if (restoreRoutine != null)
            {
                StopCoroutine(restoreRoutine);
                restoreRoutine = null;
            }
            if (spawnRoutine != null) StopCoroutine(spawnRoutine);
            // Al salir de PlayMode no hay una escena destino: devolver los comensales
            // al pool persistente reparentaría objetos dentro de la jerarquía que
            // Unity está destruyendo.
            if (!RuntimeLifecycle.IsQuitting) ReleaseAllActiveCustomersToPool();
            if (Instance == this) Instance = null;
        }

        private void HandleCustomerServed(object customerObj, bool satisfied)
        {
            if (!satisfied) return;
            var manager = Save.SaveManager.Instance;
            if (manager == null || manager.SaveData == null) return;

            var saveData = manager.SaveData;
            saveData.customersServedTotal++;
            var hired = UI.HelperIntroDialogUI.HasHiredHelper(saveData);
            if (hired && !saveData.helperIntroTriggered)
            {
                saveData.helperIntroTriggered = true;
                saveData.helperSelectionSkipped = false;
                manager.SaveGame();
                return;
            }

            bool invite = !hired && !saveData.helperIntroTriggered &&
                          saveData.customersServedTotal >= helperIntroCustomersRequired;
            manager.MarkDirty();
            if (invite && saveData.customersServedTotal == helperIntroCustomersRequired)
                manager.SaveGame();
            else
                manager.RequestSaveSoon("cliente_atendido");

            if (invite) UI.HelperIntroDialogUI.ShowIfAvailable();
        }

        /// <summary>
        /// Comprueba si un personaje Friend específico se encuentra actualmente en el restaurante como cliente activo.
        /// Previene asignarlo como ayudante mientras aún está en una mesa (Sección 56-57).
        /// </summary>
        public bool IsFriendCurrentlyCustomer(string charID)
        {
            if (string.IsNullOrWhiteSpace(charID)) return false;
            string identity = charID.Trim();
            foreach (var active in activeCustomers)
            {
                if (active == null || !active.gameObject.activeInHierarchy || active.characterAppearance == null) continue;
                CharacterSO appearance = active.characterAppearance;
                // Saves antiguos pueden referirse al Friend por nombre de asset en vez de characterID.
                if (string.Equals(appearance.characterID, identity, System.StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(appearance.name, identity, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Durante el tutorial solo llega el primer cliente; tras cobrarle (ComprarIngredientes y
        /// ExplainQuestsAndFinish) no llegan nuevos clientes hasta terminar el tutorial.
        /// </summary>
        public static bool ShouldSpawnCustomerInTutorial(TutorialManager tm)
        {
            return tm != null && tm.isTutorialActive && tm.currentStep < TutorialStep.ComprarIngredientes;
        }

        private IEnumerator SpawnLoop()
        {
            yield return new WaitForSeconds(TutorialManager.IsTutorialInProgress ? 0.5f : Mathf.Max(0.1f, openGraceSeconds));

            while (true)
            {
                if (TutorialManager.IsTutorialInProgress)
                {
                    yield return new WaitForSeconds(0.25f);
                    while (TutorialManager.IsAwaitingAcknowledge) yield return null;

                    bool tutorialOpen = RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen;
                    if (ShouldSpawnCustomerInTutorial(TutorialManager.Instance) && tutorialOpen && Time.time - openedAt >= 2f && ActiveCustomerCount < SpawnLimit && HasAvailableTables())
                    {
                        SpawnCustomer();
                    }
                    continue;
                }

                int currentRep = (EconomyManager.Instance != null) ? EconomyManager.Instance.Reputation : 10;
                float repMultiplier = Mathf.Clamp(1f - (currentRep * 0.004f), 0.55f, 1.15f);
                float frenzyMult = FrenzyManager.CustomerSpawnIntervalMultiplier;
                float clockInflow = (WorldClockManager.Instance != null) ? WorldClockManager.Instance.GetInflowMultiplier() : 1.0f;
                float clockWaitFactor = Mathf.Clamp(1f / Mathf.Max(0.1f, clockInflow), 0.5f, 2.5f);
                float waitTime = Random.Range(minSpawnInterval, maxSpawnInterval) * repMultiplier * frenzyMult * clockWaitFactor;
                yield return new WaitForSeconds(waitTime);
                // Pausa de lectura del tutorial: no llegan clientes nuevos mientras el cartel espera Siguiente.
                while (VillaDelChef.Managers.TutorialManager.IsAwaitingAcknowledge) yield return null;

                bool isOpen = RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen;
                if (!isOpen && RestaurantOperatingManager.Instance == null)
                {
                    Debug.LogWarning("[CustomerManager] RestaurantOperatingManager.Instance no encontrado. El restaurante permanece cerrado por seguridad.");
                }
                bool inOpeningRamp = Time.time - openedAt < firstServiceWindowSeconds;
                if (isOpen && inOpeningRamp && ActiveCustomerCount >= maxCustomersDuringFirstWindow)
                {
                    continue;
                }

                if (isOpen && ActiveCustomerCount < SpawnLimit && HasAvailableTables())
                {
                    // Durante los primeros segundos no se admiten grupos: primero se
                    // estabiliza el flujo con comensales individuales.
                    float partyChance = (inOpeningRamp || TutorialManager.IsTutorialInProgress) ? 0f : (FrenzyManager.IsFrenzyActive ? 0.60f : 0.35f);
                    if (Random.value < partyChance)
                    {
                        int pSize = SelectPartySize();
                        // Solo se admite el grupo si existe una mesa libre compatible con su tamaño
                        // (GDD §9: mesa de menor capacidad que quepa al grupo; grupos de 5+ solo en mesas largas).
                        if (HasAvailableTableForParty(pSize) && TrySpawnCustomerParty(pSize))
                        {
                            // Grupo admitido con mesa compatible asignada.
                        }
                        else
                        {
                            SpawnCustomer();
                        }
                    }
                    else
                    {
                        SpawnCustomer();
                    }
                }
            }
        }

        private bool HasAvailableTables()
        {
            if (BuildManager.Instance == null) return false;
            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table t = obj as Table;
                if (t != null && t.HasAvailableChair()) return true;
            }
            return false;
        }

        public bool HasAvailableTableForParty(int minSize)
        {
            return CustomerPartyController.FindBestTableForParty(minSize) != null;
        }

        /// <summary>
        /// Elige el tamaño de una mesa de grupo (2-8 comensales) con una distribución
        /// sesgada hacia mesas pequeñas, incluyendo grupos de 5+ que requieren mesas largas
        /// (CustomerPartyController.PartyType.Pareja .. Grupo8).
        /// </summary>
        private int SelectPartySize()
        {
            float r = Random.value;
            if (r < 0.40f) return 2;   // 40% parejas
            if (r < 0.60f) return 3;   // 20% tríos
            if (r < 0.75f) return 4;   // 15% grupos de 4
            if (r < 0.85f) return 5;   // 10% grupos de 5
            if (r < 0.92f) return 6;   //  7% grupos de 6
            if (r < 0.97f) return 7;   //  5% grupos de 7
            return 8;                  //  3% grupos de 8
        }

        public CharacterSO SelectEligibleFriendAppearance()
        {
            if (availableFriends != null && availableFriends.Count > 0)
            {
                var eligible = GetEligibleFriends();
                return eligible.Count > 0 ? eligible[Random.Range(0, eligible.Count)] : null;
            }

            var candidateIds = GetEligibleFriendIds();
            while (candidateIds.Count > 0)
            {
                int idx = Random.Range(0, candidateIds.Count);
                string id = candidateIds[idx];
                candidateIds.RemoveAt(idx);

                CharacterSO ch = VillaDelChef.Characters.CharacterCatalog.Load(id);
                if (IsEligibleCustomerAppearance(ch) && !IsFriendCurrentlyCustomer(ch.characterID))
                {
                    return ch;
                }
            }
            return null;
        }

        // Las llegadas y la carga de comandas deben excluir las mismas identidades.
        private static HashSet<string> GetExcludedDinerIdentities(Save.SaveData save)
        {
            var ids = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            if (save == null) return ids;
            ids.Add(save.selectedPlayerCharacterID);
            AddIdentity(CharacterSO.ResolveByID(save.selectedPlayerCharacterID));
            AddIdentity(save.ResolveHelper());
            return ids;

            void AddIdentity(CharacterSO character)
            {
                if (character == null) return;
                ids.Add(character.characterID);
                ids.Add(character.name);
            }
        }

        /// <summary>
        /// Un comensal solo puede ser un Friend con apariencia propia de calle (rnormal):
        /// no se admiten moldes genéricos, NPC comerciantes, el mono de escena ni fichas
        /// sin caminata/reposo válidos. Se comparte entre llegadas y restauración de guardado.
        /// </summary>
        internal static bool IsEligibleCustomerAppearance(CharacterSO character)
        {
            if (character == null || string.IsNullOrEmpty(character.characterID)) return false;
            if (!character.canAppearAsCustomer) return false;
            // A generic mold controller does not provide this Friend's appearance.
            if (!character.HasValidWalkAndIdle()) return false;
            return character.GetAnimator(CharacterOutfit.Normal, false) != null;
        }

        private List<string> GetEligibleFriendIds()
        {
            var ids = VillaDelChef.Characters.CharacterCatalog.GetIds(VillaDelChef.Characters.CharacterFilter.Customer);
            var eligibleIds = new List<string>(ids.Count);
            if (ids.Count == 0) return eligibleIds;

            var manager = Save.SaveManager.Instance;
            var excluded = GetExcludedDinerIdentities(manager != null ? manager.CurrentSave : null);
            var seen = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id)) continue;
                if (excluded.Contains(id)) continue;
                if (IsFriendCurrentlyCustomer(id) || !seen.Add(id)) continue;
                eligibleIds.Add(id);
            }
            return eligibleIds;
        }

        private List<CharacterSO> GetEligibleFriends()
        {
            var eligible = new List<CharacterSO>();
            var manager = Save.SaveManager.Instance;
            var excluded = GetExcludedDinerIdentities(manager != null ? manager.CurrentSave : null);
            var identities = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

            if (availableFriends != null && availableFriends.Count > 0)
            {
                foreach (var c in availableFriends)
                {
                    if (!IsEligibleCustomerAppearance(c)) continue;
                    if (VillaDelChef.Characters.TemporarilyDisabledCharacters.IsDisabled(c.characterID)) continue;
                    if (excluded.Contains(c.characterID)) continue;
                    if (IsFriendCurrentlyCustomer(c.characterID) || !identities.Add(c.characterID)) continue;
                    eligible.Add(c);
                }
                return eligible;
            }

            foreach (var id in GetEligibleFriendIds())
            {
                var c = VillaDelChef.Characters.CharacterCatalog.Load(id);
                if (!IsEligibleCustomerAppearance(c)) continue;
                if (excluded.Contains(c.characterID)) continue;
                if (IsFriendCurrentlyCustomer(c.characterID) || !identities.Add(c.characterID)) continue;
                eligible.Add(c);
            }
            return eligible;
        }

        public CustomerController CreateSingleCustomerInstance(bool asPartyMember = false)
        {
            // A party must be admitted through TrySpawnCustomerParty, never as orphan members.
            if (asPartyMember || !CanAdmitCustomers(1) || !EnsureCustomerTypes()) return null;
            CharacterSO friend = SelectEligibleFriendAppearance();
            CustomerSO type = SelectCustomerType();
            if (friend == null || type == null) return null;

            admittingCustomers = true;
            try
            {
                CustomerController customer = InstantiateCustomer(type, friend, false);
                if (customer != null) GameEvents.TriggerCustomerArrived(customer);
                return customer;
            }
            finally { admittingCustomers = false; }
        }

        private int SpawnLimit
        {
            get
            {
                if (TutorialManager.IsTutorialInProgress) return 1;
                var progression = Progression.ProgressionManager.Instance;
                int level = progression != null ? progression.CurrentLevel : 1;
                return level <= 2 ? Mathf.Min(2, maxSimultaneousCustomers) : maxSimultaneousCustomers;
            }
        }

        private bool CanAdmitCustomers(int count)
        {
            if (admittingCustomers || count < 1 || RestaurantOperatingManager.Instance == null ||
                !RestaurantOperatingManager.Instance.IsOpen || count > SpawnLimit - ActiveCustomerCount)
                return false;
            return count == 1 ? HasAvailableTables() : HasAvailableTableForParty(count);
        }

        private bool EnsureCustomerTypes()
        {
            if (availableCustomerTypes == null || availableCustomerTypes.Count == 0)
                availableCustomerTypes = new List<CustomerSO>(Resources.LoadAll<CustomerSO>("Customers"));
            return availableCustomerTypes.Count > 0;
        }

        private CustomerController InstantiateCustomer(CustomerSO selectedType, CharacterSO selectedFriend, bool asPartyMember, bool resuming = false)
        {
            Vector3 spawnPos = GridManager.Instance != null ? GridManager.Instance.GridToWorld(entranceGridPos) : (Vector3)(Vector2)entranceGridPos;
            GameObject cObj = null;

            // No consultar un pool sin plantilla: esa ruta emite una advertencia por
            // cada llegada y nunca puede producir una instancia valida.
            if (ObjectPoolManager.Instance != null &&
                ObjectPoolManager.Instance.CanSpawn("Customers", customerPrefab))
            {
                cObj = ObjectPoolManager.Instance.Spawn("Customers", spawnPos, Quaternion.identity, customerPrefab);
            }
            
            if (cObj == null && customerPrefab != null)
            {
                cObj = Instantiate(customerPrefab, spawnPos, Quaternion.identity);
            }

            // F02: Fallback dinámico funcional si el prefab es nulo o el pool devuelve null
            if (cObj == null)
            {
                string namePrefix = (selectedFriend != null) ? selectedFriend.displayName : selectedType.customerTitle;
                cObj = new GameObject("Customer_" + namePrefix);
                cObj.transform.position = spawnPos;
                SpriteRenderer sr = cObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;
                CircleCollider2D col = cObj.AddComponent<CircleCollider2D>();
                col.radius = 0.35f;
            }

            CustomerController controller = cObj.GetComponent<CustomerController>();
            if (controller == null)
            {
                controller = cObj.AddComponent<CustomerController>();
            }

            activeCustomers.Add(controller);
            // F07: Pasar asPartyMember para suprimir CustomerLifecycleRoutine individual
            try
            {
                controller.Setup(selectedType, selectedFriend, entranceGridPos, exitGridPos, asPartyMember, resuming);
            }
            catch
            {
                activeCustomers.Remove(controller);
                controller.DespawnCustomer();
                throw;
            }
            return controller;
        }

        public void SpawnCustomer()
        {
            CreateSingleCustomerInstance(asPartyMember: false);
        }

        public void SpawnCustomerParty(int partySize)
        {
            TrySpawnCustomerParty(partySize);
        }

        public bool TrySpawnCustomerParty(int partySize)
        {
            if (partySize < CustomerPartyController.MinPartySize ||
                partySize > CustomerPartyController.MaxPartySize ||
                !CanAdmitCustomers(partySize) ||
                !EnsureCustomerTypes()) return false;
            var selectedFriends = new List<CharacterSO>();

            if (availableFriends != null && availableFriends.Count > 0)
            {
                var friends = GetEligibleFriends();
                if (friends.Count < partySize) return false;

                // AFINIDAD_ROMANCE: para grupos de 2, priorizar parejas Enamorados o Pareja
                // (afinidad >= 90) para que cenan juntas. Se elige el par con mayor afinidad.
                int enamoredIdxA = -1, enamoredIdxB = -1;
                if (partySize == 2 && friends.Count >= 2 && VillaDelChef.Save.CharacterAffinityService.Instance != null)
                {
                    var affinity = VillaDelChef.Save.CharacterAffinityService.Instance;
                    int bestScore = int.MinValue;
                    for (int i = 0; i < friends.Count; i++)
                    {
                        var fa = friends[i];
                        if (fa == null || string.IsNullOrEmpty(fa.characterID)) continue;
                        for (int j = i + 1; j < friends.Count; j++)
                        {
                            var fb = friends[j];
                            if (fb == null || string.IsNullOrEmpty(fb.characterID)) continue;
                            int score = affinity.GetAffinity(fa.characterID, fb.characterID);
                            // Stage Enamorados (90..99) o Pareja (100).
                            if (score >= 90 && score > bestScore)
                            {
                                bestScore = score;
                                enamoredIdxA = i;
                                enamoredIdxB = j;
                            }
                        }
                    }
                }

                if (enamoredIdxA >= 0 && enamoredIdxB >= 0)
                {
                    selectedFriends.Add(friends[enamoredIdxA]);
                    selectedFriends.Add(friends[enamoredIdxB]);
                    // Remover el índice mayor primero para no invalidar el menor.
                    if (enamoredIdxB > enamoredIdxA)
                    {
                        friends.RemoveAt(enamoredIdxB);
                        friends.RemoveAt(enamoredIdxA);
                    }
                    else
                    {
                        friends.RemoveAt(enamoredIdxA);
                        friends.RemoveAt(enamoredIdxB);
                    }
                }

                for (int i = selectedFriends.Count; i < partySize; i++)
                {
                    int index = Random.Range(0, friends.Count);
                    selectedFriends.Add(friends[index]);
                    friends.RemoveAt(index);
                }
            }
            else
            {
                var candidateIds = GetEligibleFriendIds();
                if (candidateIds.Count < partySize) return false;

                if (partySize == 2 && candidateIds.Count >= 2 && VillaDelChef.Save.CharacterAffinityService.Instance != null)
                {
                    var affinity = VillaDelChef.Save.CharacterAffinityService.Instance;
                    int bestScore = int.MinValue;
                    string bestA = null, bestB = null;
                    for (int i = 0; i < candidateIds.Count; i++)
                    {
                        for (int j = i + 1; j < candidateIds.Count; j++)
                        {
                            int score = affinity.GetAffinity(candidateIds[i], candidateIds[j]);
                            if (score >= 90 && score > bestScore)
                            {
                                bestScore = score;
                                bestA = candidateIds[i];
                                bestB = candidateIds[j];
                            }
                        }
                    }

                    if (bestA != null && bestB != null)
                    {
                        var fa = VillaDelChef.Characters.CharacterCatalog.Load(bestA);
                        var fb = VillaDelChef.Characters.CharacterCatalog.Load(bestB);
                        if (IsEligibleCustomerAppearance(fa) && IsEligibleCustomerAppearance(fb) &&
                            !IsFriendCurrentlyCustomer(fa.characterID) && !IsFriendCurrentlyCustomer(fb.characterID))
                        {
                            selectedFriends.Add(fa);
                            selectedFriends.Add(fb);
                            candidateIds.Remove(bestA);
                            candidateIds.Remove(bestB);
                        }
                    }
                }

                while (selectedFriends.Count < partySize && candidateIds.Count > 0)
                {
                    int index = Random.Range(0, candidateIds.Count);
                    string id = candidateIds[index];
                    candidateIds.RemoveAt(index);

                    var ch = VillaDelChef.Characters.CharacterCatalog.Load(id);
                    if (IsEligibleCustomerAppearance(ch) && !IsFriendCurrentlyCustomer(ch.characterID))
                    {
                        selectedFriends.Add(ch);
                    }
                }

                if (selectedFriends.Count < partySize) return false;
            }

            var selectedTypes = SelectPartyTypes(selectedFriends);
            if (selectedTypes.Count != partySize) return false;

            admittingCustomers = true;
            GameObject partyObj = null;
            var partyMembers = new List<CustomerController>();
            bool admitted = false;
            try
            {
                partyObj = new GameObject($"CustomerParty_Size{partySize}");
                var partyCtrl = partyObj.AddComponent<CustomerPartyController>();
                for (int i = 0; i < partySize; i++)
                {
                    var member = InstantiateCustomer(selectedTypes[i], selectedFriends[i], true);
                    if (member == null) return false;
                    partyMembers.Add(member);
                }
                partyCtrl.Setup((PartyType)partySize, partyMembers);
                admitted = true;
                // Publish only after every identity is registered: listeners cannot admit a partial group.
                foreach (var member in partyMembers) GameEvents.TriggerCustomerArrived(member);
                return true;
            }
            finally
            {
                if (!admitted)
                {
                    foreach (var member in partyMembers)
                    {
                        activeCustomers.Remove(member);
                        if (member != null) member.DespawnCustomer();
                    }
                    if (partyObj != null) Destroy(partyObj);
                }
                admittingCustomers = false;
            }
        }

        private void HandleCustomerLeft(object customerObj)
        {
            CustomerController c = customerObj as CustomerController;
            if (c != null)
            {
                string releasedId = GetCustomerCharacterId(c);
                activeCustomers.Remove(c);
                ReleaseCustomerCharacterIfUnused(releasedId);
            }
        }

        public void NotifyCustomerRemoved(CustomerController customer, string releasedCharacterId)
        {
            if (customer != null)
            {
                activeCustomers.Remove(customer);
            }
            ReleaseCustomerCharacterIfUnused(releasedCharacterId);
        }

        public void ReleaseCustomerCharacterIfUnused(string characterId, bool forceTrim = false)
        {
            HashSet<string> protectedIds = CollectProtectedCharacterIds();
            if (!string.IsNullOrWhiteSpace(characterId))
            {
                string normalized = characterId.Trim();
                if (!protectedIds.Contains(normalized))
                {
                    VillaDelChef.Characters.CharacterCatalog.Release(normalized);
                }
            }
            VillaDelChef.Characters.CharacterCatalog.TrimUnused(protectedIds, force: forceTrim);
        }

        public bool TrimUnusedCharacterCache(bool force = false)
        {
            HashSet<string> protectedIds = CollectProtectedCharacterIds();
            return VillaDelChef.Characters.CharacterCatalog.TrimUnused(protectedIds, force: force);
        }

        public HashSet<string> CollectProtectedCharacterIds()
        {
            var protectedIds = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

            if (activeCustomers != null)
            {
                for (int i = 0; i < activeCustomers.Count; i++)
                {
                    CustomerController active = activeCustomers[i];
                    if (active == null || !active.gameObject.activeInHierarchy) continue;
                    AddCharacterIdentity(protectedIds, active.characterAppearance);
                }
            }

            var saveManager = Save.SaveManager.Instance;
            Save.SaveData save = saveManager != null ? saveManager.CurrentSave : null;
            if (save != null)
            {
                if (!string.IsNullOrWhiteSpace(save.selectedPlayerCharacterID))
                {
                    protectedIds.Add(save.selectedPlayerCharacterID.Trim());
                }
                if (!string.IsNullOrWhiteSpace(save.selectedHelperCharacterID))
                {
                    protectedIds.Add(save.selectedHelperCharacterID.Trim());
                }
            }

            var player = VillaDelChef.Characters.PlayerController.Instance;
            if (player != null)
            {
                var playerAppearance = player.GetComponent<VillaDelChef.Characters.CharacterAppearanceController>();
                if (playerAppearance != null)
                {
                    AddCharacterIdentity(protectedIds, playerAppearance.CurrentCharacter);
                }
            }

            var workerManager = WorkerManager.Instance;
            if (workerManager != null && workerManager.activeWorkers != null)
            {
                for (int i = 0; i < workerManager.activeWorkers.Count; i++)
                {
                    var worker = workerManager.activeWorkers[i];
                    if (worker == null || !worker.isActiveAndEnabled) continue;

                    var workerAppearance = worker.GetComponent<VillaDelChef.Characters.CharacterAppearanceController>();
                    if (workerAppearance != null)
                    {
                        AddCharacterIdentity(protectedIds, workerAppearance.CurrentCharacter);
                    }

                    if (worker.workerData != null && !string.IsNullOrWhiteSpace(worker.workerData.workerID))
                    {
                        string workerId = worker.workerData.workerID.Trim();
                        const string WorkerPrefix = "worker_";
                        if (workerId.StartsWith(WorkerPrefix, System.StringComparison.OrdinalIgnoreCase))
                        {
                            string charId = workerId.Substring(WorkerPrefix.Length).Trim();
                            if (!string.IsNullOrEmpty(charId)) protectedIds.Add(charId);
                        }
                    }
                }
            }

            return protectedIds;
        }

        private static string GetCustomerCharacterId(CustomerController customer)
        {
            if (customer == null || customer.characterAppearance == null) return null;
            return !string.IsNullOrWhiteSpace(customer.characterAppearance.characterID)
                ? customer.characterAppearance.characterID.Trim()
                : customer.characterAppearance.name;
        }

        private static void AddCharacterIdentity(HashSet<string> ids, CharacterSO character)
        {
            if (ids == null || character == null) return;
            if (!string.IsNullOrWhiteSpace(character.characterID)) ids.Add(character.characterID.Trim());
            if (!string.IsNullOrWhiteSpace(character.name)) ids.Add(character.name.Trim());
        }

        private List<CustomerSO> SelectPartyTypes(List<CharacterSO> selectedFriends)
        {
            // Incluye también a quienes ya se eligieron por afinidad.
            var types = new List<CustomerSO>(selectedFriends.Count);
            foreach (var friend in selectedFriends)
            {
                if (friend == null) break;
                var type = SelectCustomerType();
                if (type == null) break;
                types.Add(type);
            }
            return types;
        }

        private CustomerSO SelectCustomerType()
        {
            if (availableCustomerTypes == null || availableCustomerTypes.Count == 0) return null;
            int currentLevel = (Progression.ProgressionManager.Instance != null) ? Progression.ProgressionManager.Instance.CurrentLevel : 1;
            int currentRep = (EconomyManager.Instance != null) ? EconomyManager.Instance.Reputation : 10;

            List<CustomerSO> eligible = new List<CustomerSO>();
            foreach (var c in availableCustomerTypes)
            {
                if (c != null && c.unlockLevel <= currentLevel)
                {
                    eligible.Add(c);
                }
            }

            if (eligible.Count == 0) return availableCustomerTypes[0];

            // Preferencia leve de llegada: si suena música con género conocido, los
            // tipos cuyos gustos coinciden pesan un poco más. Sin música o sin género
            // el comportamiento es idéntico al anterior.
            bool musicPlaying = MusicTasteTipPolicy.IsRadioPlaybackEffective(out string playingGenre);

            // Weight calculation
            List<float> weights = new List<float>();
            foreach (var c in eligible)
            {
                float w = 10f; // Base weight
                switch (c.archetype)
                {
                    case CustomerArchetype.Normal:
                        w = 25f;
                        break;
                    case CustomerArchetype.Impaciente:
                        w = 15f;
                        break;
                    case CustomerArchetype.Generoso:
                        w = 15f;
                        break;
                    case CustomerArchetype.Turista:
                        w = Mathf.Clamp(currentRep * 0.3f, 5f, 20f);
                        break;
                    case CustomerArchetype.CriticoGastronomico:
                        // Only spawns with decent reputation
                        w = (currentRep >= 35) ? Mathf.Clamp((currentRep - 30) * 0.2f, 2f, 10f) : 0f;
                        break;
                    case CustomerArchetype.VIP:
                    case CustomerArchetype.Celebridad:
                        // Prestige customers appear when reputation is high
                        w = (currentRep >= 50) ? Mathf.Clamp((currentRep - 45) * 0.25f, 3f, 12f) : 0f;
                        break;
                    default:
                        w = 10f;
                        break;
                }
                if (musicPlaying)
                {
                    w = ApplyMusicPreferenceWeight(w, playingGenre, c);
                }
                weights.Add(w);
            }

            // Weighted random selection
            float totalWeight = 0f;
            foreach (var w in weights) totalWeight += w;
            if (totalWeight <= 0f) return eligible[Random.Range(0, eligible.Count)];

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;
            for (int i = 0; i < eligible.Count; i++)
            {
                cumulative += weights[i];
                if (roll <= cumulative)
                {
                    return eligible[i];
                }
            }

            return eligible[0];
        }

        /// <summary>
        /// Ajusta el peso de un tipo de cliente según sus gustos musicales. Solo se
        /// invoca cuando hay música audible con género conocido; multiplica por
        /// <see cref="MusicTasteTipPolicy.ArrivalGenreWeightMultiplier"/> si el género
        /// coincide. No filtra tipos ni modifica el tope de clientes por nivel
        /// (SpawnLimit/CanAdmitCustomers siguen siendo los únicos límites).
        /// </summary>
        private static float ApplyMusicPreferenceWeight(float baseWeight, string playingGenre, CustomerSO customer)
        {
            if (baseWeight <= 0f || customer == null || string.IsNullOrEmpty(playingGenre)) return baseWeight;

            string[] preferredGenres = MusicTasteTipPolicy.ResolveGenres(null, customer);
            if (preferredGenres == null || preferredGenres.Length == 0) return baseWeight;

            return MusicTasteTipPolicy.IsGenreCompatible(playingGenre, preferredGenres)
                ? baseWeight * MusicTasteTipPolicy.ArrivalGenreWeightMultiplier
                : baseWeight;
        }
    }
}
