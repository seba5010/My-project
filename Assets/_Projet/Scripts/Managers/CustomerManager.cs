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
        public Vector2Int entranceGridPos = new Vector2Int(0, 15);
        public Vector2Int exitGridPos = new Vector2Int(0, 15);

        [Header("Spawning Dynamics")]
        public float minSpawnInterval = 8f;
        public float maxSpawnInterval = 18f;
        public int maxSimultaneousCustomers = 5;

        public List<CustomerController> activeCustomers = new List<CustomerController>();
        private Coroutine spawnRoutine;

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
            spawnRoutine = StartCoroutine(SpawnLoop());
        }

        [Header("Progression Thresholds")]
        [SerializeField] private int helperIntroCustomersRequired = 3;
        public int HelperIntroCustomersRequired => helperIntroCustomersRequired;

        private void OnDestroy()
        {
            GameEvents.OnCustomerLeft -= HandleCustomerLeft;
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            if (spawnRoutine != null) StopCoroutine(spawnRoutine);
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
                if (active != null && active.characterAppearance != null &&
                    active.characterAppearance.characterID.Equals(charID, System.StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
            return false;
        }

        private IEnumerator SpawnLoop()
        {
            yield return new WaitForSeconds(3f); // Initial delay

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
                if (isOpen && activeCustomers.Count < maxSimultaneousCustomers && HasAvailableTables())
                {
                    // Probabilidad de grupo (Customer Party)
                    float partyChance = FrenzyManager.IsFrenzyActive ? 0.60f : 0.35f;
                    if (Random.value < partyChance && HasAvailableTableForParty(2))
                    {
                        int pSize = Random.value < 0.65f ? 2 : (Random.value < 0.70f ? 3 : 4);
                        SpawnCustomerParty(pSize);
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
            if (BuildManager.Instance == null) return false;
            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table t = obj as Table;
                if (t != null && t.CanAccommodateParty(minSize)) return true;
            }
            return false;
        }

        public CharacterSO SelectEligibleFriendAppearance()
        {
            if (availableFriends == null || availableFriends.Count == 0)
            {
                availableFriends = new List<CharacterSO>(Resources.LoadAll<CharacterSO>("Characters"));
            }

            if (availableFriends == null || availableFriends.Count == 0) return null;

            string playerID = (Save.SaveManager.Instance != null && Save.SaveManager.Instance.SaveData != null)
                ? Save.SaveManager.Instance.SaveData.selectedPlayerCharacterID : "";
            string helperID = (Save.SaveManager.Instance != null && Save.SaveManager.Instance.SaveData != null)
                ? Save.SaveManager.Instance.SaveData.selectedHelperCharacterID : "";

            List<CharacterSO> eligible = new List<CharacterSO>();
            foreach (var c in availableFriends)
            {
                if (c == null) continue;
                if (!c.canAppearAsCustomer) continue;
                // A generic mold controller does not provide this Friend's appearance.
                if (!c.HasValidWalkAndIdle() || c.GetAnimator(CharacterOutfit.Normal, false) == null) continue;
                if (!string.IsNullOrEmpty(playerID) && c.characterID.Equals(playerID, System.StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(helperID) && c.characterID.Equals(helperID, System.StringComparison.OrdinalIgnoreCase)) continue;
                eligible.Add(c);
            }

            if (eligible.Count == 0) return null;

            // Priorizar personajes que no se encuentren actualmente dentro del restaurante
            List<CharacterSO> notInRestaurant = new List<CharacterSO>();
            foreach (var c in eligible)
            {
                bool isInside = false;
                foreach (var active in activeCustomers)
                {
                    if (active != null && active.characterAppearance != null &&
                        active.characterAppearance.characterID.Equals(c.characterID, System.StringComparison.OrdinalIgnoreCase))
                    {
                        isInside = true;
                        break;
                    }
                }
                if (!isInside) notInRestaurant.Add(c);
            }

            if (notInRestaurant.Count == 0)
            {
                return null;
            }

            return notInRestaurant[Random.Range(0, notInRestaurant.Count)];
        }

        public CustomerController CreateSingleCustomerInstance(bool asPartyMember = false)
        {
            if (availableCustomerTypes == null || availableCustomerTypes.Count == 0)
            {
                availableCustomerTypes = new List<CustomerSO>(Resources.LoadAll<CustomerSO>("Customers"));
                if (availableCustomerTypes.Count == 0) return null;
            }

            CustomerSO selectedType = SelectCustomerType();
            if (selectedType == null) return null;

            CharacterSO selectedFriend = SelectEligibleFriendAppearance();

            Vector3 spawnPos = GridManager.Instance != null ? GridManager.Instance.GridToWorld(entranceGridPos) : (Vector3)(Vector2)entranceGridPos;
            GameObject cObj = null;

            if (ObjectPoolManager.Instance != null)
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
            controller.Setup(selectedType, selectedFriend, entranceGridPos, exitGridPos, asPartyMember);
            GameEvents.TriggerCustomerArrived(controller);
            return controller;
        }

        public void SpawnCustomer()
        {
            CreateSingleCustomerInstance(asPartyMember: false);
        }

        public void SpawnCustomerParty(int partySize)
        {
            GameObject partyObj = new GameObject($"CustomerParty_Size{partySize}");
            var partyCtrl = partyObj.AddComponent<Customers.CustomerPartyController>();

            List<CustomerController> partyMembers = new List<CustomerController>();
            for (int i = 0; i < partySize; i++)
            {
                // F07: Los miembros del party se crean explícitamente con asPartyMember = true
                CustomerController c = CreateSingleCustomerInstance(asPartyMember: true);
                if (c != null)
                {
                    partyMembers.Add(c);
                }
            }

            if (partyMembers.Count > 0)
            {
                Customers.PartyType pType = partySize == 2 ? Customers.PartyType.Pareja : (partySize == 3 ? Customers.PartyType.Familia : Customers.PartyType.GrupoAmigos);
                partyCtrl.Setup(pType, partyMembers);
            }
            else
            {
                Destroy(partyObj);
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
