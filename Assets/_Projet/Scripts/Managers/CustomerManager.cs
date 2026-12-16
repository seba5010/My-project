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
            if (availableCustomerTypes == null || availableCustomerTypes.Count == 0)
            {
                availableCustomerTypes = new List<CustomerSO>(Resources.LoadAll<CustomerSO>("Customers"));
            }

            if (availableFriends == null || availableFriends.Count == 0)
            {
                availableFriends = new List<CharacterSO>(Resources.LoadAll<CharacterSO>("Characters"));
            }

            if (ObjectPoolManager.Instance != null && customerPrefab != null)
            {
                ObjectPoolManager.Instance.Prewarm("Customers", customerPrefab, 8);
            }

            GameEvents.OnCustomerLeft += HandleCustomerLeft;
            GameEvents.OnCustomerServed += HandleCustomerServed;

            if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingStateChanged += HandleOperatingStateChanged;
                if (RestaurantOperatingManager.Instance.IsOpen) openedAt = Time.time;
            }

            spawnRoutine = StartCoroutine(SpawnLoop());
        }

        private void Update()
        {
            // Fallback si el manager de operación se crea después que este componente.
            if (float.IsNegativeInfinity(openedAt) && RestaurantOperatingManager.Instance != null &&
                RestaurantOperatingManager.Instance.IsOpen)
            {
                openedAt = Time.time;
            }
        }

        private void HandleOperatingStateChanged(bool isOpen)
        {
            if (!isOpen) return;

            // Al reabrir, reiniciar la espera para que un temporizador residual no
            // dispare una llegada inmediata.
            openedAt = Time.time;
            if (spawnRoutine != null) StopCoroutine(spawnRoutine);
            spawnRoutine = StartCoroutine(SpawnLoop());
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
            activeCustomers.Clear();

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
        }

        private void OnDestroy()
        {
            GameEvents.OnCustomerLeft -= HandleCustomerLeft;
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            if (RestaurantOperatingManager.Instance != null)
                RestaurantOperatingManager.Instance.OnOperatingStateChanged -= HandleOperatingStateChanged;
            if (spawnRoutine != null) StopCoroutine(spawnRoutine);
            ReleaseAllActiveCustomersToPool();
            if (Instance == this) Instance = null;
        }

        private void HandleCustomerServed(object customerObj, bool satisfied)
        {
            if (satisfied && Save.SaveManager.Instance != null && Save.SaveManager.Instance.SaveData != null)
            {
                Save.SaveManager.Instance.SaveData.customersServedTotal++;
                Save.SaveManager.Instance.SaveGame();

                if (Save.SaveManager.Instance.SaveData.customersServedTotal >= helperIntroCustomersRequired &&
                    !Save.SaveManager.Instance.SaveData.helperIntroTriggered)
                {
                    UI.HelperIntroDialogUI.ShowIfAvailable();
                }
            }
        }

        /// <summary>
        /// Comprueba si un personaje Friend específico se encuentra actualmente en el restaurante como cliente activo.
        /// Previene asignarlo como ayudante mientras aún está en una mesa (Sección 56-57).
        /// </summary>
        public bool IsFriendCurrentlyCustomer(string charID)
        {
            if (string.IsNullOrEmpty(charID)) return false;
            foreach (var active in activeCustomers)
            {
                if (active != null && active.gameObject.activeInHierarchy && active.characterAppearance != null &&
                    string.Equals(active.characterAppearance.characterID, charID, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private IEnumerator SpawnLoop()
        {
            yield return new WaitForSeconds(Mathf.Max(0.1f, openGraceSeconds));

            while (true)
            {
                int currentRep = (EconomyManager.Instance != null) ? EconomyManager.Instance.Reputation : 10;
                float repMultiplier = Mathf.Clamp(1f - (currentRep * 0.004f), 0.55f, 1.15f);
                float frenzyMult = FrenzyManager.CustomerSpawnIntervalMultiplier;
                float clockInflow = (WorldClockManager.Instance != null) ? WorldClockManager.Instance.GetInflowMultiplier() : 1.0f;
                float clockWaitFactor = Mathf.Clamp(1f / Mathf.Max(0.1f, clockInflow), 0.5f, 2.5f);
                float waitTime = Random.Range(minSpawnInterval, maxSpawnInterval) * repMultiplier * frenzyMult * clockWaitFactor;
                yield return new WaitForSeconds(waitTime);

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

                if (isOpen && ActiveCustomerCount < maxSimultaneousCustomers && HasAvailableTables())
                {
                    // Durante los primeros segundos no se admiten grupos: primero se
                    // estabiliza el flujo con comensales individuales.
                    float partyChance = inOpeningRamp ? 0f : (FrenzyManager.IsFrenzyActive ? 0.60f : 0.35f);
                    if (Random.value < partyChance && HasAvailableTableForParty(2))
                    {
                        int pSize = Random.value < 0.65f ? 2 : (Random.value < 0.70f ? 3 : 4);
                        if (!TrySpawnCustomerParty(pSize)) SpawnCustomer();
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

        public CharacterSO SelectEligibleFriendAppearance()
        {
            var eligible = GetEligibleFriends();
            return eligible.Count > 0 ? eligible[Random.Range(0, eligible.Count)] : null;
        }

        private List<CharacterSO> GetEligibleFriends()
        {
            if (availableFriends == null || availableFriends.Count == 0)
            {
                availableFriends = new List<CharacterSO>(Resources.LoadAll<CharacterSO>("Characters"));
            }

            var eligible = new List<CharacterSO>();
            if (availableFriends == null || availableFriends.Count == 0) return eligible;

            string playerID = (Save.SaveManager.Instance != null && Save.SaveManager.Instance.SaveData != null)
                ? Save.SaveManager.Instance.SaveData.selectedPlayerCharacterID : "";
            string helperID = (Save.SaveManager.Instance != null && Save.SaveManager.Instance.SaveData != null)
                ? Save.SaveManager.Instance.SaveData.selectedHelperCharacterID : "";

            var identities = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var c in availableFriends)
            {
                if (c == null || string.IsNullOrEmpty(c.characterID)) continue;
                if (!c.canAppearAsCustomer) continue;
                // A generic mold controller does not provide this Friend's appearance.
                if (!c.HasValidWalkAndIdle() || c.GetAnimator(CharacterOutfit.Normal, false) == null) continue;
                if (string.Equals(c.characterID, playerID, System.StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(c.characterID, helperID, System.StringComparison.OrdinalIgnoreCase)) continue;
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

        private bool CanAdmitCustomers(int count)
        {
            if (admittingCustomers || count < 1 || RestaurantOperatingManager.Instance == null ||
                !RestaurantOperatingManager.Instance.IsOpen || count > maxSimultaneousCustomers - ActiveCustomerCount)
                return false;
            return count == 1 ? HasAvailableTables() : HasAvailableTableForParty(count);
        }

        private bool EnsureCustomerTypes()
        {
            if (availableCustomerTypes == null || availableCustomerTypes.Count == 0)
                availableCustomerTypes = new List<CustomerSO>(Resources.LoadAll<CustomerSO>("Customers"));
            return availableCustomerTypes.Count > 0;
        }

        private CustomerController InstantiateCustomer(CustomerSO selectedType, CharacterSO selectedFriend, bool asPartyMember)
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
                controller.Setup(selectedType, selectedFriend, entranceGridPos, exitGridPos, asPartyMember);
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
            var friends = GetEligibleFriends();
            if (friends.Count < partySize) return false;

            var selectedFriends = new List<CharacterSO>();
            var selectedTypes = new List<CustomerSO>();
            for (int i = 0; i < partySize; i++)
            {
                int index = Random.Range(0, friends.Count);
                selectedFriends.Add(friends[index]);
                friends.RemoveAt(index);
                var type = SelectCustomerType();
                if (type == null) return false;
                selectedTypes.Add(type);
            }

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
                activeCustomers.Remove(c);
            }
        }

        private CustomerSO SelectCustomerType()
        {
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
    }
}
