using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.Customers
{
    public enum CustomerState
    {
        Entering,
        FindingTable,
        WalkingToTable,
        DecidingOrder,
        WaitingForFood,
        Eating,
        Paying,
        Leaving
    }

    public class CustomerController : MonoBehaviour, IPoolable
    {
        [Header("Data")]
        public CustomerSO customerData;
        public CustomerState currentState = CustomerState.Entering;

        [Header("Target Info")]
        public Table assignedTable;
        public Chair assignedChair;
        public RecipeSO orderedDish;
        public RecipeSO orderedRecipe { get => orderedDish; set => orderedDish = value; }
        public DishInstance personalDish;
        public Vector2Int exitGridPos;

        [Header("Timers & Patience")]
        public float currentPatience = 60f;
        public float maxPatience = 60f;
        public float eatingDuration = 6f;

        [Header("Visual Components")]
        public SpriteRenderer characterRenderer;
        public GameObject orderBubble;
        public SpriteRenderer orderIconRenderer;
        public GameObject patienceBar;

        [Header("Social Identity (Friends Integration)")]
        public CharacterSO characterAppearance;
        public Characters.CharacterAppearanceController appearanceController;
        private Animator animator;

        [Header("Party Membership")]
        public bool isPartyMember = false;
        public CustomerPartyController partyController;
        public bool isParty => isPartyMember || partyController != null;

        private List<Vector2Int> currentPath;
        private int currentPathIndex = 0;
        private float moveSpeed = 2.5f;

        public void OnSpawnFromPool()
        {
            currentState = CustomerState.Entering;
            assignedTable = null;
            assignedChair = null;
            orderedDish = null;
            currentPath = null;
            // F23: Limpiar estado de grupo al salir del pool
            isPartyMember = false;
            partyController = null;
            transform.SetParent(null);

            if (characterRenderer != null) characterRenderer.color = Color.white;
            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            if (animator != null && animator.enabled)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("IsThinking", false);
            }
            CalibrateScale();
        }

        public void OnReturnToPool()
        {
            StopAllCoroutines();
            if (assignedTable != null)
            {
                assignedTable.CancelCustomerReservation(this);
            }
            ReleaseTableReference();
            orderedDish = null;
            currentPath = null;

            // F23: Resetear pertenencia grupal y desvincular del transform de grupo
            isPartyMember = false;
            partyController = null;
            transform.SetParent(null);

            if (orderBubble != null) orderBubble.SetActive(false);
            if (patienceBar != null) patienceBar.SetActive(false);
            if (animator != null && animator.enabled)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetBool("IsThinking", false);
                animator.SetBool("IsCooking", false);
                animator.SetBool("IsCarrying", false);
                animator.ResetTrigger("Pickup");
                animator.ResetTrigger("Serve");
                animator.ResetTrigger("Celebrate");
            }
            if (appearanceController != null)
            {
                appearanceController.ResetAppearance();
            }
            if (characterRenderer != null)
            {
                characterRenderer.sprite = null;
            }
            characterAppearance = null;
            transform.localScale = Vector3.one;
        }

        public void ReleaseTableReference()
        {
            if (assignedChair != null)
            {
                assignedChair.SetOccupied(false);
                assignedChair = null;
            }
            if (assignedTable != null)
            {
                if (assignedTable.currentCustomer == this)
                {
                    assignedTable.currentCustomer = null;
                }
                assignedTable = null;
            }
        }

        public void Setup(CustomerSO behaviorData, CharacterSO friendAppearance, Vector2Int spawnGrid, Vector2Int exitGrid, bool asParty = false)
        {
            customerData = behaviorData;
            characterAppearance = friendAppearance;
            exitGridPos = exitGrid;
            isPartyMember = asParty;

            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();

            // Configuración visual: Si existe Friend real, usar vestuario Normal (rnormal + movimientos_rnormal)
            if (characterAppearance != null)
            {
                if (appearanceController == null)
                {
                    appearanceController = GetComponent<Characters.CharacterAppearanceController>() 
                        ?? gameObject.AddComponent<Characters.CharacterAppearanceController>();
                }
                appearanceController.ApplyCharacter(characterAppearance, ScriptableObjects.CharacterOutfit.Normal, allowCrossOutfitFallback: false);
                if (animator == null) animator = GetComponent<Animator>();
            }
            else
            {
                // Fallback técnico procedural legacy
                if (animator != null) animator.enabled = false;
                if (customerData != null && customerData.characterSprite != null && characterRenderer != null)
                {
                    characterRenderer.sprite = customerData.characterSprite;
                }
            }

            // Calibrar escala universal canónica (1.20 unidades de mundo)
            CalibrateScale();

            moveSpeed = customerData != null ? customerData.movementSpeed : 2.5f;
            maxPatience = customerData != null ? customerData.basePatienceSeconds : 60f;
            currentPatience = maxPatience;
            eatingDuration = 6f;

            transform.position = GridManager.Instance != null ? GridManager.Instance.GridToWorld(spawnGrid) : (Vector3)(Vector2)spawnGrid;
            currentState = CustomerState.Entering;

            // F07: Si es miembro de un grupo, el CustomerPartyController gestiona la mesa y sillas; no arranca el ciclo solitario
            if (!isPartyMember)
            {
                StartCoroutine(CustomerLifecycleRoutine());
            }
        }

        public void Setup(CustomerSO data, Vector2Int spawnGrid, Vector2Int exitGrid)
        {
            Setup(data, null, spawnGrid, exitGrid, false);
        }

        private IEnumerator CustomerLifecycleRoutine()
        {
            yield return new WaitForSeconds(0.2f);

            // 1. Find Table
            currentState = CustomerState.FindingTable;
            Table foundTable = FindAvailableTable();
            if (foundTable == null)
            {
                // No tables available -> Leave
                yield return StartCoroutine(WalkToRoutine(exitGridPos, null));
                GameEvents.TriggerCustomerLeft(this);
                DespawnCustomer();
                yield break;
            }

            assignedTable = foundTable;
            assignedChair = foundTable.GetFirstAvailableChair();
            if (assignedChair != null) assignedChair.SetOccupied(true);
            assignedTable.ReserveForCustomer(this);

            // 2. Walk to Table
            currentState = CustomerState.WalkingToTable;
            Vector2Int chairGrid = assignedChair != null ? assignedChair.gridPosition : assignedTable.gridPosition;
            bool reachedChair = false;
            yield return StartCoroutine(WalkToRoutine(chairGrid, success => reachedChair = success));

            if (!reachedChair)
            {
                // REGLA CRÍTICA FASE 7.0.2: Si no hay camino a la mesa, NUNCA teletransportar.
                // Liberación atómica de la reserva antes de anular referencias locales.
                Debug.LogWarning($"[CustomerController] No se pudo alcanzar la mesa en {chairGrid}. Cancelando reserva de mesa de forma segura.");
                Table failedTable = assignedTable;
                Chair failedChair = assignedChair;

                if (failedTable != null)
                {
                    failedTable.CancelCustomerReservation(this);
                }
                else if (failedChair != null)
                {
                    failedChair.SetOccupied(false);
                }

                assignedTable = null;
                assignedChair = null;

                yield return StartCoroutine(WalkToRoutine(exitGridPos, null));
                GameEvents.TriggerCustomerLeft(this);
                DespawnCustomer();
                yield break;
            }

            // Snap to chair position SOLO si se alcanzó la silla exitosamente
            if (assignedChair != null)
            {
                transform.position = assignedChair.GetSitPosition();
            }
            assignedTable.CustomerSeated(this);

            yield return StartCoroutine(OrderAndEatRoutine(isParty: false));
        }

        public void AssignPartySeat(Table table, Chair chair)
        {
            isPartyMember = true;
            assignedTable = table;
            assignedChair = chair;
            currentState = CustomerState.WalkingToTable;
            StartCoroutine(PartySeatRoutine(chair));
        }

        private IEnumerator PartySeatRoutine(Chair chair)
        {
            Vector2Int chairGrid = chair != null ? chair.gridPosition : assignedTable.gridPosition;
            bool reached = false;
            yield return StartCoroutine(WalkToRoutine(chairGrid, success => reached = success));

            if (!reached)
            {
                if (partyController != null) partyController.DisbandPartyAndLeave();
                yield break;
            }

            if (assignedChair != null)
            {
                transform.position = assignedChair.GetSitPosition();
            }

            yield return StartCoroutine(OrderAndEatRoutine(isParty: true));
        }

        private IEnumerator OrderAndEatRoutine(bool isParty)
        {
            // 3. Deciding Order
            currentState = CustomerState.DecidingOrder;
            yield return new WaitForSeconds(2.5f);

            orderedDish = SelectDishFromMenu();
            if (orderedDish == null)
            {
                orderedDish = RecipeManager.Instance != null ? RecipeManager.Instance.GetRandomUnlockedRecipe() : null;
            }

            if (orderedDish == null)
            {
                yield return StartCoroutine(LeaveRestaurantRoutine());
                yield break;
            }

            if (assignedTable != null)
            {
                assignedTable.RegisterDinerOrder(this, orderedDish);
            }

            // 4. Waiting for Food
            currentState = CustomerState.WaitingForFood;
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", true);
            if (orderBubble != null) orderBubble.SetActive(true);
            if (orderIconRenderer != null && orderedDish != null)
            {
                orderIconRenderer.sprite = orderedDish.icon;
            }
            GameEvents.TriggerCustomerOrdered(this);

            // Patience countdown
            while (currentState == CustomerState.WaitingForFood)
            {
                currentPatience -= Time.deltaTime;
                if (currentPatience <= 0f)
                {
                    if (assignedTable != null)
                    {
                        assignedTable.RemoveDinerOrder(this);
                    }
                    if (orderBubble != null) orderBubble.SetActive(false);
                    if (animator != null && animator.enabled) animator.SetBool("IsThinking", false);
                    int repPenalty = (customerData != null) ? customerData.reputationPenalty : 2;
                    if (EconomyManager.Instance != null)
                    {
                        EconomyManager.Instance.ModifyReputation(-repPenalty);
                    }
                    FloatingTextManager.Instance?.ShowReputation(-repPenalty, transform.position + Vector3.up * 0.4f);
                    FloatingTextManager.Instance?.ShowWarning("¡Paciencia agotada!", transform.position + Vector3.up * 0.7f);

                    GameEvents.TriggerCustomerServed(this, false);
                    if (isParty && partyController != null) partyController.DisbandPartyAndLeave();
                    else yield return StartCoroutine(LeaveRestaurantRoutine());
                    yield break;
                }
                yield return null;
            }

            // 5. Eating
            currentState = CustomerState.Eating;
            if (animator != null && animator.enabled) animator.SetBool("IsThinking", false);
            if (orderBubble != null) orderBubble.SetActive(false);
            if (isParty && partyController != null) partyController.NotifyMemberServed();

            DishInstance activeDish = personalDish != null ? personalDish : (assignedTable != null ? assignedTable.servedDish : null);
            if (activeDish != null)
            {
                activeDish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.Eating);
            }

            float eatTimer = 0f;
            float nextBiteTimer = 0.4f;
            while (eatTimer < eatingDuration)
            {
                eatTimer += Time.deltaTime;
                nextBiteTimer -= Time.deltaTime;
                if (nextBiteTimer <= 0f)
                {
                    nextBiteTimer = 0.85f;
                    DishInstance biteDish = personalDish != null ? personalDish : (assignedTable != null ? assignedTable.servedDish : null);
                    if (biteDish != null)
                    {
                        biteDish.TriggerBiteJiggle(0.04f, 0.22f);
                    }
                }
                yield return null;
            }

            // 6. Paying
            currentState = CustomerState.Paying;
            int payAmount = orderedDish != null ? orderedDish.sellPrice : 15;
            int tip = 0;

            float satisfactionRatio = currentPatience / maxPatience;
            if (satisfactionRatio > 0.6f && Random.value < (customerData != null ? customerData.tipProbability : 0.5f))
            {
                tip = Mathf.RoundToInt(payAmount * 0.25f * (customerData != null ? customerData.tipMultiplier : 1f));
            }

            if (isParty)
            {
                tip += Mathf.RoundToInt(payAmount * 0.25f); // +25% propina por mesa completa
            }

            // Bono de satisfacción por Aderezo Artesanal / Mayonesa Casera
            DishInstance dishForBonus = personalDish != null ? personalDish : (assignedTable != null ? assignedTable.servedDish : null);
            if (dishForBonus != null && dishForBonus.appliedDressing != null)
            {
                int dressingTip = Mathf.RoundToInt(payAmount * dishForBonus.dressingTipBonus);
                tip += dressingTip;
                FloatingTextManager.Instance?.Show($"+${dressingTip} ¡{dishForBonus.appliedDressing.ingredientName}!", transform.position + Vector3.up * 1.0f, Color.yellow);
            }
            else if (orderedDish != null && orderedDish.requiredIngredients != null)
            {
                bool hasAderezo = false;
                foreach (var req in orderedDish.requiredIngredients)
                {
                    if (req.ingredient != null && req.ingredient.category == IngredientCategory.Aderezo)
                    {
                        hasAderezo = true;
                        break;
                    }
                }
                if (hasAderezo && satisfactionRatio > 0.5f)
                {
                    int aderezoBonus = Mathf.RoundToInt(payAmount * 0.15f);
                    tip += aderezoBonus;
                }
            }

            // Bono de repostería leudada tradicional (Roscas con harina con polvos de hornear)
            if (orderedDish != null && orderedDish.recipeID.Contains("roscas") && satisfactionRatio > 0.5f)
            {
                int roscasBonus = Mathf.RoundToInt(payAmount * 0.20f);
                tip += roscasBonus;
                FloatingTextManager.Instance?.Show($"+${roscasBonus} ¡Roscas Esponjosas!", transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.4f));
            }

            if (satisfactionRatio > 0.6f && animator != null && animator.enabled)
            {
                animator.SetTrigger("Celebrate");
            }

            // Bonificaciones de Maestría Culinaria (5 Estrellas)
            int masteryCoinBonus = 0;
            int masteryXPBonus = 0;
            int masteryTipBonus = 0;
            int masteryRepBonus = 0;

            if (RecipeMasteryManager.Instance != null && orderedDish != null)
            {
                // ★☆☆☆☆ (+5% Monedas y +5% XP)
                masteryCoinBonus = Mathf.RoundToInt(payAmount * RecipeMasteryManager.Instance.GetCoinBonusMultiplier(orderedDish.recipeID));
                masteryXPBonus = Mathf.RoundToInt(orderedDish.experienceReward * RecipeMasteryManager.Instance.GetXPBonusMultiplier(orderedDish.recipeID));

                // ★★★★☆ (+10% Propina y +1 Reputación)
                if (satisfactionRatio > 0.5f)
                {
                    masteryTipBonus = Mathf.RoundToInt(payAmount * RecipeMasteryManager.Instance.GetTipBonusMultiplier(orderedDish.recipeID));
                }
                masteryRepBonus = RecipeMasteryManager.Instance.GetBonusReputation(orderedDish.recipeID);
            }

            payAmount += masteryCoinBonus;
            tip += masteryTipBonus;

            int totalGold = payAmount + tip;
            if (VillaDelChef.Managers.FrenzyManager.IsFrenzyActive)
            {
                totalGold *= VillaDelChef.Managers.FrenzyManager.GoldMultiplier;
            }

            int repReward = (customerData != null) ? customerData.reputationReward : 1;
            repReward += masteryRepBonus;

            if (EconomyManager.Instance != null)
            {
                EconomyManager.Instance.AddCoins(totalGold);
                if (orderedDish != null)
                {
                    EconomyManager.Instance.AddExperience(orderedDish.experienceReward + masteryXPBonus);
                }

                EconomyManager.Instance.ModifyReputation(repReward);

                if (customerData != null && customerData.bonusXP > 0)
                {
                    EconomyManager.Instance.AddExperience(customerData.bonusXP);
                }
            }

            // Acreditación Canónica de Maestría Culinaria: Solo ante servicio efectivamente pagado
            if (RecipeMasteryManager.Instance != null && orderedDish != null)
            {
                RecipeMasteryManager.Instance.RecordSuccessfulServing(orderedDish.recipeID);
            }

            FloatingTextManager.Instance?.ShowGold(totalGold, transform.position + Vector3.up * 0.4f);
            FloatingTextManager.Instance?.ShowReputation(repReward, transform.position + Vector3.up * 0.7f);

            GameEvents.TriggerCustomerServed(this, true);
            GameEvents.TriggerQuestProgressMade(QuestType.ServeCustomers, "", 1);

            // 7. Leaving
            // LeaveRestaurantRoutine must observe Paying before changing state to mark the table dirty.
            if (isParty && partyController != null)
            {
                partyController.NotifyMemberFinishedEating(this);
            }
            yield return StartCoroutine(LeaveRestaurantRoutine());
        }

        private RecipeSO SelectDishFromMenu()
        {
            // 1. Prioridad Culinaria: Platos que el jugador ya preparó/cocinó en el restaurante (Mostrador de Entrega)
            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes != null && DeliveryCounter.Instance.readyDishes.Count > 0)
            {
                List<RecipeSO> counterRecipes = new List<RecipeSO>();
                foreach (var dish in DeliveryCounter.Instance.readyDishes)
                {
                    if (dish != null && dish.recipeData != null && !dish.isReserved)
                    {
                        if (!counterRecipes.Contains(dish.recipeData))
                        {
                            counterRecipes.Add(dish.recipeData);
                        }
                    }
                }

                // 70% de probabilidad de pedir uno de los platos frescos recién preparados por el chef
                if (counterRecipes.Count > 0 && Random.value < 0.70f)
                {
                    return counterRecipes[Random.Range(0, counterRecipes.Count)];
                }
            }

            // 2. Preferencias del comensal (SOLO si están desbloqueadas en el menú activo del jugador)
            if (customerData != null && customerData.preferredFoods != null && customerData.preferredFoods.Count > 0)
            {
                List<RecipeSO> validPreferences = new List<RecipeSO>();
                foreach (var pref in customerData.preferredFoods)
                {
                    if (pref != null && RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(pref.recipeID))
                    {
                        validPreferences.Add(pref);
                    }
                }
                if (validPreferences.Count > 0)
                {
                    return validPreferences[Random.Range(0, validPreferences.Count)];
                }
            }

            // 3. Menú desbloqueado del restaurante
            if (RecipeManager.Instance != null)
            {
                var unlockedMenu = RecipeManager.Instance.GetAvailableMenuRecipes();
                if (unlockedMenu != null && unlockedMenu.Count > 0)
                {
                    return unlockedMenu[Random.Range(0, unlockedMenu.Count)];
                }
            }

            // 4. Fallback seguro garantizado
            return RecipeManager.Instance != null ? RecipeManager.Instance.GetRandomUnlockedRecipe() : null;
        }

        public bool ReceiveDish(DishInstance dish)
        {
            if (currentState != CustomerState.WaitingForFood)
            {
                Debug.LogWarning($"[CustomerController] Cliente no está esperando comida (Estado actual: {currentState}).");
                return false;
            }

            if (dish == null || dish.recipeData == null || orderedDish == null)
            {
                Debug.LogWarning("[CustomerController] Intento de entrega con plato o receta nula.");
                return false;
            }

            if (dish.recipeData.recipeID != orderedDish.recipeID)
            {
                Debug.LogWarning($"[CustomerController] Pedido no coincide. Esperado: {orderedDish.recipeID}, Recibido: {dish.recipeData.recipeID}");
                return false;
            }

            personalDish = dish;

            if (assignedTable != null)
            {
                Transform parentT = assignedTable.dishSpot != null ? assignedTable.dishSpot : assignedTable.transform;
                dish.transform.SetParent(parentT);
                Vector3 seatOffset = Vector3.zero;
                if (assignedChair != null)
                {
                    seatOffset = (assignedChair.transform.position - assignedTable.transform.position) * 0.35f;
                }
                Vector3 targetPos = (assignedTable.dishSpot != null ? assignedTable.dishSpot.position : assignedTable.transform.position) + seatOffset + new Vector3(0f, 0.15f, 0f);
                dish.transform.position = targetPos;
                dish.motionAnimator?.RecalibrateOrigin(dish.transform.localPosition);
                dish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.OnTable);
                dish.TriggerServeBounce(0.12f, 0.32f);

                assignedTable.PlaceDish(dish, this);
            }
            currentState = CustomerState.Eating;
            return true;
        }

        public void LeaveRestaurant()
        {
            StopAllCoroutines();
            StartCoroutine(LeaveRestaurantRoutine());
        }

        private IEnumerator LeaveRestaurantRoutine()
        {
            bool hadEaten = (currentState == CustomerState.Paying || currentState == CustomerState.Eating);
            currentState = CustomerState.Leaving;

            if (personalDish != null)
            {
                Destroy(personalDish.gameObject);
                personalDish = null;
            }

            if (assignedTable != null)
            {
                if (isParty || isPartyMember)
                {
                    assignedTable.RemoveDinerOrder(this);
                    if (assignedChair != null)
                    {
                        assignedChair.SetOccupied(false);
                    }
                    if (partyController != null)
                    {
                        partyController.NotifyMemberFinishedEating(this);
                    }
                    // CustomerPartyController gestiona el estado Dirty cuando todos los miembros terminen
                }
                else
                {
                    if (hadEaten)
                    {
                        assignedTable.MarkDirty();
                    }
                    else
                    {
                        assignedTable.CancelCustomerReservation(this);
                    }
                }
                ReleaseTableReference();
            }

            bool reachedExit = false;
            yield return StartCoroutine(WalkToRoutine(exitGridPos, success => reachedExit = success));
            if (!reachedExit)
            {
                Debug.LogWarning("[CustomerController] No se pudo alcanzar la salida transitando. Despawn seguro sin teletransporte visual.");
            }

            GameEvents.TriggerCustomerLeft(this);
            DespawnCustomer();
        }

        public void DespawnCustomer()
        {
            StopAllCoroutines();
            if (ObjectPoolManager.Instance != null)
            {
                ObjectPoolManager.Instance.Despawn("Customers", gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private IEnumerator WalkToRoutine(Vector2Int targetGrid, System.Action<bool> onComplete = null)
        {
            Vector2Int startGrid = GridManager.Instance != null ? GridManager.Instance.WorldToGrid(transform.position) : Vector2Int.zero;
            currentPath = GridPathfinding.FindPath(startGrid, targetGrid);

            if (currentPath == null)
            {
                Debug.LogWarning($"[CustomerController] No se encontró ruta caminable desde {startGrid} hasta {targetGrid}. Deteniendo movimiento sin teletransporte.");
                if (animator != null && animator.enabled) animator.SetFloat("Speed", 0f);
                onComplete?.Invoke(false);
                yield break;
            }

            if (currentPath.Count == 0)
            {
                // F16: Ya se encuentra en el destino o en el punto de interacción alcanzable
                if (animator != null && animator.enabled) animator.SetFloat("Speed", 0f);
                onComplete?.Invoke(true);
                yield break;
            }

            currentPathIndex = 0;
            while (currentPathIndex < currentPath.Count)
            {
                Vector3 targetWorld = GridManager.Instance.GridToWorld(currentPath[currentPathIndex]);
                while (Vector3.Distance(transform.position, targetWorld) > 0.05f)
                {
                    Vector3 moveDir = (targetWorld - transform.position).normalized;
                    transform.position = Vector3.MoveTowards(transform.position, targetWorld, moveSpeed * Time.deltaTime);

                    if (animator != null && animator.enabled)
                    {
                        if (characterRenderer != null && characterRenderer.flipX) characterRenderer.flipX = false;
                        if (moveDir.sqrMagnitude > 0.01f)
                        {
                            float ax = Mathf.Abs(moveDir.x);
                            float ay = Mathf.Abs(moveDir.y);
                            float dirX = (ax >= ay) ? (moveDir.x > 0 ? 1f : -1f) : 0f;
                            float dirY = (ax < ay) ? (moveDir.y > 0 ? 1f : -1f) : 0f;
                            animator.SetFloat("MoveX", dirX);
                            animator.SetFloat("MoveY", dirY);
                            animator.SetFloat("Speed", 1f);
                        }
                    }
                    else if (characterRenderer != null && moveDir.x != 0)
                    {
                        characterRenderer.flipX = moveDir.x < 0;
                    }
                    yield return null;
                }
                currentPathIndex++;
            }

            if (animator != null && animator.enabled)
            {
                animator.SetFloat("Speed", 0f);
            }

            onComplete?.Invoke(true);
        }

        private Table FindAvailableTable()
        {
            if (BuildManager.Instance == null) return null;
            foreach (var gridObj in BuildManager.Instance.activeFurniture)
            {
                Table table = gridObj as Table;
                if (table != null && table.HasAvailableChair())
                {
                    return table;
                }
            }
            return null;
        }

        private void LateUpdate()
        {
            if (characterRenderer != null && characterRenderer.sprite != null)
            {
                CalibrateScale();
            }
        }

        /// <summary>
        /// Calibra dinámicamente la escala del cliente para garantizar que su altura en unidades de mundo coincida
        /// con la escala humana canónica (~1.20 unidades, idéntica a PlayerAvatar_Chef, Worker_Tomas y NPCs).
        /// </summary>
        public void CalibrateScale()
        {
            if (appearanceController != null)
            {
                appearanceController.CalibrateWorldScale();
            }
            else
            {
                if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
                if (characterRenderer != null && characterRenderer.sprite != null)
                {
                    float currentHeight = characterRenderer.sprite.rect.height / characterRenderer.sprite.pixelsPerUnit;
                    if (currentHeight > 0.05f)
                    {
                        float targetHeight = Characters.CharacterAppearanceController.TargetWorldHeight;
                        float desiredScale = targetHeight / currentHeight;
                        if (Mathf.Abs(transform.localScale.y - desiredScale) > desiredScale * 0.04f)
                        {
                            transform.localScale = new Vector3(desiredScale, desiredScale, 1f);
                        }
                    }
                }
            }
        }
    }
}
