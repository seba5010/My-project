using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Utilities;
using VillaDelChef.Workers;

namespace VillaDelChef.Workers
{
    public enum WorkerState
    {
        Idle,
        WalkingToCounter,
        PickingDish,
        DeliveringToTable,
        SearchingDirtyTable,
        WalkingToDirtyTable,
        Cleaning,
        ReturningDish,
        WaitingCounterSpace,
        ReturningToIdle,
        WalkingToTakeOrder,
        TakingOrder
    }

    public class WorkerController : MonoBehaviour
    {
        private static readonly WaitForSeconds Wait1000ms = new WaitForSeconds(1.0f);
        private static readonly WaitForSeconds Wait800ms = new WaitForSeconds(0.8f);
        private static readonly WaitForSeconds Wait300ms = new WaitForSeconds(0.3f);

        /// <summary>
        /// Cuando es false (por defecto, UAT-008 / VDC-L4-07), el ayudante no muestra
        /// globos ni textos flotantes sobre su cabeza; los avisos relevantes van al HUD del jugador.
        /// </summary>
        public static bool ShowHelperBubbles = false;

        [Header("Worker Profile")]
        public WorkerSO workerData;
        public WorkerState currentState = WorkerState.Idle;

        [Header("Policy & Behavior")]
        public WorkerPolicySO workerPolicy;
        private Dictionary<string, float> _policyWeights = new Dictionary<string, float>();

        [Header("Block Reason Tracking")]
        public BlockReason currentBlockReason = BlockReason.None;
        public string currentBlockContext = "";
        private WorkerBlockSnapshot _lastBlockSnapshot;

        [Header("Positions")]
        public Vector2Int idleGridPos = new Vector2Int(0, 0);
        public Transform carrySocket;

        [Header("Carrying State")]
        public DishInstance carryingDish;

        [Header("Cleaning Settings")]
        public float cleanDuration = 1.8f;

        [Header("Visuals")]
        public SpriteRenderer characterRenderer;
        private Animator animator;
        // Evita reintentar GetComponentInChildren cada frame cuando no existe renderer.
        // Si el renderer cacheado se destruye, la comparación de nulo de Unity
        // reabre la búsqueda (el flag solo queda fijado tras una búsqueda fallida).
        private bool characterRendererLookupExhausted;

        private float moveSpeed = 3.2f;
        private Vector2 _lastCardinalDirection = Vector2.down;
        private IEnumerator activeTaskRoutine;
        private Rigidbody2D navigationBody;
        // Instrucción de espera reutilizable: `new WaitForFixedUpdate()` por paso físico generaba
        // basura en cada frame de cada ayudante caminando (QA_RENDIMIENTO_FRAME).
        private static readonly WaitForFixedUpdate _waitForFixedUpdate = new WaitForFixedUpdate();
        private readonly MovementStuckTracker _stuckTracker = new MovementStuckTracker();
        private DishInstance currentlyReservedDish;
        internal bool OwnsDishReservation(DishInstance dish) => dish != null && currentlyReservedDish == dish;
        private Table currentlyReservedTable;
        private Table currentlyReservedDeliveryTable;
        private CustomerController currentlyTargetedCustomer;
        private Table.DinerOrderInfo currentlyReservedDinerOrder;
        private bool kitchenControlled;
        private float nextAutonomousProductionTime;
        private const float ThinkInterval = 0.4f;
        private float thinkDelay = ThinkInterval;
        public bool IsAvailableForKitchenCommand => !aburridoPorSueldo && !kitchenControlled && currentState == WorkerState.Idle && activeTaskRoutine == null && carryingDish == null;
        public void SetKitchenControl(bool controlled) => kitchenControlled = controlled;

        /// <summary>
        /// L3-07i: el ayudante solo recibe el multiplicador de movimiento del milagro activo
        /// cuando dicho milagro es "Servicio Impecable" (miracleID contiene "servicio_impecable").
        /// </summary>
        public static float GetMiracleMoveSpeedMultiplier(MiracleManager miracleManager)
        {
            if (miracleManager == null) return 1f;
            MiracleSO active = miracleManager.GetActiveMiracle();
            if (active == null || string.IsNullOrEmpty(active.miracleID)) return 1f;
            if (active.miracleID.IndexOf("servicio_impecable", System.StringComparison.OrdinalIgnoreCase) < 0) return 1f;
            return miracleManager.GetActiveMultiplier("movespeed");
        }

        /// <summary>Velocidad de movimiento efectiva actual del ayudante (base × Frenesí × milagro permitido).</summary>
        public float GetEffectiveMoveSpeed()
        {
            float miracleMultiplier = MiracleManager.Instance != null
                ? GetMiracleMoveSpeedMultiplier(MiracleManager.Instance)
                : 1f;
            return moveSpeed * VillaDelChef.Managers.FrenzyManager.WorkerSpeedMultiplier * miracleMultiplier;
        }

        /// <summary>
        /// Aplica una política de comportamiento al ayudante.
        /// </summary>
        public void ApplyPolicy(WorkerPolicySO policy)
        {
            workerPolicy = policy;
            if (policy != null)
            {
                _policyWeights = policy.GetNormalizedWeights();
                Debug.Log($"[WorkerController] Política aplicada a {(workerData != null ? workerData.workerID : null)}: {policy.policyName}");
            }
            else
            {
                _policyWeights.Clear();
                Debug.Log($"[WorkerController] Política limpiada para {(workerData != null ? workerData.workerID : null)}");
            }
            currentBlockReason = BlockReason.None;
            currentBlockContext = "";
        }

        /// <summary>
        /// Reporta una razón de bloqueo para UI/debug.
        /// </summary>
        public void ReportBlockReason(BlockReason reason, string context = "")
        {
            bool hasChanged = _lastBlockSnapshot.reason != reason || _lastBlockSnapshot.context != context;
            currentBlockReason = reason;
            currentBlockContext = context;
            
            // Log solo si es crítico o cambió
            if (reason != BlockReason.None && (reason.IsCritical() || hasChanged))
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.Log($"[WorkerController] {(workerData != null ? workerData.workerID : null)} en estado {currentState} bloqueado: {reason.GetDetailedText(context)} | Destino: {context} | Acción: Espera / Recálculo de ruta");
#endif
            }
            _lastBlockSnapshot = new WorkerBlockSnapshot(reason, context);
        }

        /// <summary>
        /// Obtiene el texto legible de la razón de bloqueo actual.
        /// </summary>
        public string GetBlockReasonText()
        {
            return currentBlockReason.GetDetailedText(currentBlockContext);
        }

        /// <summary>
        /// Obtiene el color para UI según la razón de bloqueo actual.
        /// </summary>
        public Color GetBlockReasonColor()
        {
            return currentBlockReason.GetBlockReasonColor();
        }

        /// <summary>
        /// Verifica si el bloqueo actual es crítico.
        /// </summary>
        public bool IsBlockedCritically()
        {
            return currentBlockReason.IsCritical();
        }

        private void Awake()
        {
            if (characterRenderer == null) characterRenderer = GetComponentInChildren<SpriteRenderer>();
            if (animator == null) animator = GetComponent<Animator>();
            VillaDelChef.Characters.CharacterContactShadow.Ensure(gameObject, characterRenderer);
            if (GetComponent<KitchenActor>() == null) gameObject.AddComponent<KitchenActor>();
            EnsureNavigationPhysics();
            navigationBody = GetComponent<Rigidbody2D>();
        }

        private void EnsureNavigationPhysics()
        {
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb == null) rb = gameObject.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            CircleCollider2D feet = GetComponent<CircleCollider2D>();
            if (feet == null) feet = gameObject.AddComponent<CircleCollider2D>();
            float scale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));
            feet.radius = 0.24f / scale;
            feet.offset = new Vector2(0f, -0.16f / scale);
            feet.isTrigger = false;
            IgnoreStaffCollisions(feet);
        }

        private static void IgnoreStaffCollisions(Collider2D own)
        {
            if (own == null || !own.isActiveAndEnabled) return;

            var player = Characters.PlayerController.Instance;
            if (player != null) IgnoreAgainst(own, player);

            var workerManager = WorkerManager.Instance;
            if (workerManager != null && workerManager.activeWorkers != null)
            {
                var workers = workerManager.activeWorkers;
                for (int i = 0; i < workers.Count; i++)
                {
                    var other = workers[i];
                    if (other != null && other.gameObject != own.gameObject)
                        IgnoreAgainst(own, other);
                }
            }
        }

        private static void IgnoreAgainst(Collider2D own, Component other)
        {
            if (other == null) return;
            foreach (var col in other.GetComponentsInChildren<Collider2D>())
            {
                if (col != null && col.isActiveAndEnabled && col != own && !col.isTrigger)
                    Physics2D.IgnoreCollision(own, col, true);
            }
        }

        private void OnDisable()
        {
            ReleaseReservations();
        }

        private void OnDestroy()
        {
            ReleaseReservations();
        }

        public void ReleaseReservations()
        {
            DetenerAsientoAburrido();
            // StopCoroutine no garantiza Dispose. Invalidar primero para que el finally
            // de la tarea detenida no vuelva a liberar las mismas reservas.
            var task = activeTaskRoutine;
            activeTaskRoutine = null;
            if (task != null)
            {
                StopCoroutine(task);
                (task as System.IDisposable)?.Dispose();
            }

            currentState = WorkerState.Idle;
            currentlyTargetedCustomer = null;
            // Si el pedido se abandonó antes del pickup, conservar el plato reservado
            // solo cuando ya no lo necesita otra comanda activa de la misma receta.
            var reservedDish = currentlyReservedDish;
            var reservedOrder = currentlyReservedDinerOrder;
            var reservedDeliveryTable = currentlyReservedDeliveryTable;
            currentlyReservedDish = null;
            currentlyReservedDinerOrder = null;
            currentlyReservedDeliveryTable = null;

            bool orderAbandoned = reservedDish != null && reservedOrder != null &&
                !reservedOrder.isServed &&
                !IsDeliveryOrderStillValid(reservedDeliveryTable, reservedOrder);

            if (reservedDish != null) reservedDish.isReserved = false;
            if (reservedOrder != null) reservedOrder.isDeliveryReserved = false;

            if (orderAbandoned && reservedDish != null && DeliveryCounter.Instance != null &&
                DeliveryCounter.Instance.readyDishes.Contains(reservedDish) &&
                !DeliveryCounter.Instance.IsRecipeStillNeeded(reservedDish.recipeData) &&
                PreservationManager.Instance != null && reservedDish.CanBeStored())
            {
                PreservationManager.Instance.StorePreparedDish(reservedDish, false);
            }
            ReleaseTableReservation();
            var kitchenActor = GetComponent<KitchenActor>();
            if (kitchenActor != null)
            {
                if (kitchenActor.IsBusy || kitchenControlled || kitchenActor.CarriedDish != null)
                {
                    kitchenActor.CancelTask();
                    // CancelTask normalmente transfiere la carga a carryingDish.
                    if (!RuntimeLifecycle.IsQuitting && kitchenActor.CarriedDish != null)
                        kitchenActor.ReturnCarriedDish(DeliveryCounter.Instance);
                }

                // Si una estación quedó reservada por este actor fuera de KitchenActor.Begin, liberarla también.
                for (int i = CookingStation.allActiveStations.Count - 1; i >= 0; i--)
                {
                    var station = CookingStation.allActiveStations[i];
                    if (station != null && station.TaskOwner == kitchenActor)
                    {
                        station.ReleaseTask(kitchenActor);
                    }
                }
            }
            kitchenControlled = false;
            if (carryingDish != null && !RuntimeLifecycle.IsQuitting && !DiscardExpiredDish())
            {
                var dish = carryingDish;
                carryingDish = null;
                dish.isReserved = false;
                var counter = DeliveryCounter.Instance;
                if (counter != null)
                {
                    if (!counter.AddDish(dish)) counter.ForceAddOverflowDish(dish);
                }
                else
                {
                    RefundDishIngredients(dish.recipeData, InventoryManager.Instance);
                    DestroyCarriedDishObject(dish);
                }
            }

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetBool("IsThinking", false);
                animator.SetBool("IsCarrying", carryingDish != null);
                SetWalkVisual(0f);
            }
        }

        private void ReleaseTableReservation()
        {
            if (currentlyReservedTable != null)
            {
                if (currentlyReservedTable.isCleaningReserved && currentlyReservedTable.tableState == TableState.Cleaning)
                    currentlyReservedTable.tableState = TableState.Dirty;
                currentlyReservedTable.isCleaningReserved = false;
                currentlyReservedTable.isOrderTakingReserved = false;
            }
            currentlyReservedTable = null;
        }

        // ------------------------------------------------------------- sueldo: aburrido, sentado, sin tareas

        private bool aburridoPorSueldo;
        private Coroutine rutinaAburrido;
        private IEnumerator rutinaAburridoEnum;
        private Coroutine rutinaExtAburrido;
        private VillaDelChef.Characters.CharacterExtendedAnimationPlayer extAburrido;
        private Chair sillaAburrido;
        private Vector3 posicionPreSentada;
        private bool tienePosicionPreSentada;
        private int indiceFraseAburrido;
        private float proximaFraseAburrido;

        public bool EstaAburrido => aburridoPorSueldo;

        private static readonly string[] FrasesAburrido =
        {
            "Aquí nomás, esperando mi sueldo.",
            "Sin mi paga no trabajo, jefe.",
            "¿Cuándo me paga, chef?",
            "Estoy aburrido esperando mi sueldo."
        };

        /// <summary>Al quedar aburrido deja lo que hacía de forma limpia y va a sentarse.</summary>
        public void SetAburridoPorSueldo(bool aburrido)
        {
            if (aburridoPorSueldo == aburrido) return;
            aburridoPorSueldo = aburrido;
            if (aburrido)
            {
                ReleaseReservations();
                if (Application.isPlaying && isActiveAndEnabled) IniciarRutinaAburrido();
            }
            else
            {
                DetenerAsientoAburrido();
                MostrarGloboSueldo("¡Gracias, jefe! A trabajar.");
            }
        }

        private void IniciarRutinaAburrido()
        {
            if (rutinaAburrido != null || activeTaskRoutine != null) return;
            rutinaAburridoEnum = RutinaAburrido();
            activeTaskRoutine = rutinaAburridoEnum;
            rutinaAburrido = StartCoroutine(rutinaAburridoEnum);
        }

        private void DetenerAsientoAburrido()
        {
            if (rutinaAburrido != null)
            {
                StopCoroutine(rutinaAburrido);
                rutinaAburrido = null;
            }
            if (rutinaExtAburrido != null)
            {
                StopCoroutine(rutinaExtAburrido);
                rutinaExtAburrido = null;
            }
            if (activeTaskRoutine != null && activeTaskRoutine == rutinaAburridoEnum) activeTaskRoutine = null;
            rutinaAburridoEnum = null;
            LevantarseAburrido();
        }

        private IEnumerator RutinaAburrido()
        {
            while (aburridoPorSueldo)
            {
                yield return SentarseAburridoRoutine();
                if (!aburridoPorSueldo) yield break;
                proximaFraseAburrido = Time.time + 18f;
                MostrarFraseAburrido();
                while (aburridoPorSueldo && !SillaNecesitadaPorCliente())
                {
                    yield return Wait1000ms;
                    if (Time.time >= proximaFraseAburrido)
                    {
                        MostrarFraseAburrido();
                        proximaFraseAburrido = Time.time + 18f;
                    }
                }
                LevantarseAburrido();
            }
        }

        private IEnumerator SentarseAburridoRoutine()
        {
            bool seSentó = false;
            Chair silla = BuscarSillaLibre();
            if (silla != null && TryCeldaJuntoA(silla, out Vector2Int juntoA))
            {
                bool llego = false;
                yield return WalkToRoutine(juntoA, r => llego = r);
                if (llego && aburridoPorSueldo)
                {
                    SentarEnSilla(silla);
                    seSentó = true;
                }
            }
            if (!seSentó && aburridoPorSueldo && BuscarRinconLibre(out Vector2Int rincon))
            {
                bool llego = false;
                yield return WalkToRoutine(rincon, r => llego = r);
                if (llego && aburridoPorSueldo) SentarEnRincon();
            }
        }

        private void SentarEnSilla(Chair silla)
        {
            sillaAburrido = silla;
            posicionPreSentada = transform.position;
            tienePosicionPreSentada = true;
            Vector3 destino = silla.GetSitPosition();
            MoverA(destino);
            ReproducirSentado(VillaDelChef.Characters.CharacterExtendedAnimationPlayer.DirectionFromChairRotation(silla.rotationDegrees));
        }

        private void SentarEnRincon()
        {
            sillaAburrido = null;
            tienePosicionPreSentada = false;
            ReproducirSentado(CharacterDirection.Down);
        }

        private void MoverA(Vector3 destino)
        {
            var rb = GetComponent<Rigidbody2D>();
            if (rb != null)
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = new Vector2(destino.x, destino.y);
            }
            transform.position = new Vector3(destino.x, destino.y, transform.position.z);
            SetWalkVisual(0f);
        }

        private void LevantarseAburrido()
        {
            if (rutinaExtAburrido != null)
            {
                StopCoroutine(rutinaExtAburrido);
                rutinaExtAburrido = null;
            }
            if (extAburrido != null)
            {
                extAburrido.StopAndRestoreAnimator();
                extAburrido = null;
            }
            sillaAburrido = null;
            if (tienePosicionPreSentada)
            {
                MoverA(posicionPreSentada);
                tienePosicionPreSentada = false;
            }
            else
            {
                SetWalkVisual(0f);
            }
        }

        private void ReproducirSentado(CharacterDirection direccion)
        {
            var player = GetComponent<VillaDelChef.Characters.CharacterExtendedAnimationPlayer>();
            if (player == null) player = gameObject.AddComponent<VillaDelChef.Characters.CharacterExtendedAnimationPlayer>();
            extAburrido = player;

            var appearance = GetComponent<VillaDelChef.Characters.CharacterAppearanceController>();
            string id = appearance != null && appearance.CurrentCharacter != null
                ? appearance.CurrentCharacter.characterID : "";
            if (string.IsNullOrEmpty(id) && workerData != null && !string.IsNullOrEmpty(workerData.workerID))
                id = workerData.workerID.StartsWith("worker_") ? workerData.workerID.Substring(7) : workerData.workerID;

            var renderer = characterRenderer != null ? characterRenderer : GetComponentInChildren<SpriteRenderer>(true);
            var anim = animator != null ? animator : GetComponent<Animator>();
            player.Bind(id, renderer, anim);
            if (player.IsAvailable && Application.isPlaying)
                rutinaExtAburrido = StartCoroutine(player.PlayOneShot(CharacterExtendedAction.Sit, direccion, true));
            else if (anim != null && anim.enabled && anim.runtimeAnimatorController != null)
                anim.SetFloat("Speed", 0f);
        }

        private Chair BuscarSillaLibre()
        {
            if (GridManager.Instance == null) return null;
            Chair mejor = null;
            float mejorPuntaje = float.MaxValue;
            foreach (var silla in FindObjectsByType<Chair>(FindObjectsInactive.Exclude))
            {
                if (silla == null || !silla.isActiveAndEnabled || silla.isOccupied) continue;
                var mesa = silla.attachedTable;
                float puntaje = Vector3.Distance(transform.position, silla.GetSitPosition());
                if (mesa == null) puntaje -= 1000f;
                else if (mesa.tableState == TableState.Available && !mesa.isReserved && mesa.currentCustomer == null) puntaje -= 100f;
                else continue;
                if (!TryCeldaJuntoA(silla, out _)) continue;
                if (puntaje < mejorPuntaje)
                {
                    mejorPuntaje = puntaje;
                    mejor = silla;
                }
            }
            return mejor;
        }

        private bool TryCeldaJuntoA(Chair silla, out Vector2Int celda)
        {
            celda = Vector2Int.zero;
            if (silla == null || GridManager.Instance == null) return false;
            Vector2Int origen = GridManager.Instance.WorldToGrid(transform.position);
            bool encontrada = false;
            float mejorDistancia = float.MaxValue;
            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            {
                if (dx == 0 && dy == 0) continue;
                var candidata = silla.gridPosition + new Vector2Int(dx, dy);
                if (!GridManager.Instance.IsWalkable(candidata.x, candidata.y)) continue;
                if (GridPathfinding.FindPath(origen, candidata) == null) continue;
                float distancia = Vector2.Distance(origen, candidata);
                if (distancia < mejorDistancia)
                {
                    mejorDistancia = distancia;
                    celda = candidata;
                    encontrada = true;
                }
            }
            return encontrada;
        }

        private bool BuscarRinconLibre(out Vector2Int celda)
        {
            celda = Vector2Int.zero;
            if (GridManager.Instance == null) return false;
            Vector2Int origen = GridManager.Instance.WorldToGrid(transform.position);
            RectInt bounds = GridManager.Instance.kitchenBounds;
            var esquinas = new[]
            {
                new Vector2Int(bounds.xMin, bounds.yMin),
                new Vector2Int(bounds.xMax, bounds.yMin),
                new Vector2Int(bounds.xMin, bounds.yMax),
                new Vector2Int(bounds.xMax, bounds.yMax)
            };
            foreach (var esquina in esquinas)
                if (EsRinconLibre(esquina, origen)) { celda = esquina; return true; }
            for (int y = bounds.yMin; y <= bounds.yMax; y++)
            for (int x = bounds.xMin; x <= bounds.xMax; x++)
            {
                var candidata = new Vector2Int(x, y);
                if (EsRinconLibre(candidata, origen)) { celda = candidata; return true; }
            }
            return false;
        }

        private bool EsRinconLibre(Vector2Int celdaPos, Vector2Int origen)
        {
            var cell = GridManager.Instance.GetCell(celdaPos.x, celdaPos.y);
            if (cell == null || !cell.isWalkable || cell.occupyingObject != null) return false;
            if (!GridManager.Instance.IsWalkable(celdaPos.x, celdaPos.y)) return false;
            return GridPathfinding.FindPath(origen, celdaPos) != null;
        }

        private bool SillaNecesitadaPorCliente()
        {
            if (sillaAburrido == null) return false;
            if (sillaAburrido.isOccupied) return true;
            foreach (var cliente in FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude))
                if (cliente != null && cliente.assignedChair == sillaAburrido) return true;
            return false;
        }

        /// <summary>Frase corta en su globo (burbuja narrativa; si no está, texto flotante).</summary>
        public void MostrarGloboSueldo(string frase)
        {
            if (!Application.isPlaying || string.IsNullOrWhiteSpace(frase)) return;
            var burbuja = VillaDelChef.UI.NarrativeBubbleUI.Instance;
            if (burbuja != null)
            {
                burbuja.ShowNarrativeAtPosition(transform.position + Vector3.up * 1.2f, frase, 4f);
                return;
            }
            var flotante = VillaDelChef.UI.FloatingTextManager.Instance;
            if (flotante != null) flotante.Show(frase, transform.position + Vector3.up * 1.2f, Color.white);
        }

        public void MostrarFraseAburrido()
        {
            string frase = FrasesAburrido[indiceFraseAburrido % FrasesAburrido.Length];
            indiceFraseAburrido++;
            MostrarGloboSueldo(frase);
        }

        /// <summary>Reclamo diario mientras el sueldo está en gracia.</summary>
        public void MostrarReclamoSueldo()
        {
            int dias = VillaDelChef.Economy.SueldoAyudante.DiasAtraso;
            MostrarGloboSueldo(dias >= 2
                ? "Chef, van dos días. Mi sueldo, porfa."
                : "Jefe, ¿me paga hoy? Es mi sueldo.");
        }

        public static void RefundDishIngredients(RecipeSO recipe, InventoryManager inventory)
        {
            if (recipe == null || recipe.requiredIngredients == null || inventory == null) return;
            foreach (var req in recipe.requiredIngredients)
            {
                if (req != null && req.ingredient != null && req.amount > 0)
                    inventory.AddItem(req.ingredient.ingredientID, req.amount);
            }
        }

        private static void DestroyCarriedDishObject(DishInstance dish)
        {
            if (dish == null || dish.gameObject == null) return;
            if (Application.isPlaying) Object.Destroy(dish.gameObject);
            else Object.DestroyImmediate(dish.gameObject);
        }

        private void Start()
        {
            if (workerData != null)
            {
                moveSpeed = workerData.movementSpeed;
                if (characterRenderer != null && workerData.characterSprite != null)
                {
                    if (GetComponent<Characters.CharacterAppearanceController>() == null)
                    {
                        characterRenderer.sprite = workerData.characterSprite;
                    }
                }
            }

            if (animator == null) animator = GetComponent<Animator>();
            // Sólo sincronizar idleGridPos con la posición actual si no fue asignado
            // previamente por WorkerManager.SpawnWorker (valor válido en rango cocina 8..23, 1..6).
            bool idleIsUnset = idleGridPos.x < 8 || idleGridPos.x > 23 || idleGridPos.y < 1 || idleGridPos.y > 6;
            if (idleIsUnset)
            {
                idleGridPos = GridManager.Instance != null ? GridManager.Instance.WorldToGrid(transform.position) : new Vector2Int(16, 4);
            }

            IgnoreStaffCollisions(GetComponent<CircleCollider2D>());
            VillaDelChef.Economy.SueldoAyudante.AplicarEstadoAyudante();
        }

        /// <summary>
        /// En reposo real (sin tarea ni control de cocina) se anula la velocidad residual del
        /// Rigidbody2D dinámico y se fuerza el estado Idle del animador. Sin esto el ayudante
        /// derrapaba al ser empujado y podía quedar reproduciendo el ciclo de caminata parado.
        /// </summary>
        private void Update()
        {
            TickWork(Time.deltaTime);
            if (currentState != WorkerState.Idle || activeTaskRoutine != null || kitchenControlled) return;

            if (navigationBody == null) navigationBody = GetComponent<Rigidbody2D>();
            if (navigationBody != null)
            {
#if UNITY_6000_0_OR_NEWER
                if (navigationBody.linearVelocity.sqrMagnitude > 0.0001f) navigationBody.linearVelocity = Vector2.zero;
#else
                if (navigationBody.velocity.sqrMagnitude > 0.0001f) navigationBody.velocity = Vector2.zero;
#endif
            }

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null && animator.GetFloat("Speed") > 0.01f)
            {
                animator.SetFloat("Speed", 0f);
            }
        }

        private void LateUpdate()
        {
            if (characterRenderer == null && !characterRendererLookupExhausted)
            {
                characterRenderer = GetComponentInChildren<SpriteRenderer>();
                characterRendererLookupExhausted = characterRenderer == null;
            }
            if (characterRenderer != null)
            {
                characterRenderer.sortingOrder = VillaDelChef.Characters.PlayerController.GetDepthSortingOrder(transform.position.y);
            }
        }

        /// <summary>
        /// Centraliza el estado visual de desplazamiento. Con speed 0 el Animator vuelve a Idle
        /// (transición Speed &lt; 0.05 del controlador) en TODAS las salidas de la rutina de ruta.
        /// </summary>
        private void SetWalkVisual(float speed, Vector2 direction = default)
        {
            if (animator == null || !animator.enabled || animator.runtimeAnimatorController == null) return;

            if (speed > 0f)
            {
                // La dirección la resuelve el blend tree MoveX/MoveY; el flip manual se anula.
                if (characterRenderer != null && characterRenderer.flipX) characterRenderer.flipX = false;

                if (direction.sqrMagnitude > 0.01f)
                {
                    _lastCardinalDirection = QuantizeCardinalDirection(direction, _lastCardinalDirection);
                    animator.SetFloat("MoveX", _lastCardinalDirection.x);
                    animator.SetFloat("MoveY", _lastCardinalDirection.y);
                }
            }

            animator.SetFloat("Speed", Mathf.Max(0f, speed));
            animator.SetBool("IsCarrying", carryingDish != null);
        }

        /// <summary>
        /// Convierte una dirección libre en una de las 4 cardinales manteniendo la anterior
        /// cuando ambas componentes están casi empatadas (histéresis). Evita que el blend tree
        /// alterne entre horizontal y vertical en cada frame cerca de un waypoint o al rozar
        /// un obstáculo, que se veía como un ayudante "nervioso" en reposo.
        /// </summary>
        public static Vector2 QuantizeCardinalDirection(Vector2 desired, Vector2 previous, float hysteresis = 0.2f)
        {
            if (desired.sqrMagnitude < 0.0001f) return previous;

            float ax = Mathf.Abs(desired.x);
            float ay = Mathf.Abs(desired.y);
            bool previousIsVertical = Mathf.Abs(previous.y) > Mathf.Abs(previous.x);
            bool newIsVertical = ay > ax;

            if (newIsVertical != previousIsVertical && Mathf.Abs(ay - ax) < hysteresis)
            {
                newIsVertical = previousIsVertical;
            }

            return newIsVertical
                ? new Vector2(0f, desired.y >= 0f ? 1f : -1f)
                : new Vector2(desired.x >= 0f ? 1f : -1f, 0f);
        }

        // Update se reanuda al reactivar el objeto. Start no se repite y Unity
        // detiene las corrutinas al desactivar el GameObject.
        private void TickWork(float deltaTime)
        {
            if (!isActiveAndEnabled || deltaTime <= 0f) return;
            thinkDelay -= deltaTime;
            if (thinkDelay > 0f) return;
            thinkDelay = ThinkInterval;
            bool debeAburrirse = VillaDelChef.Economy.SueldoAyudante.EstaAburrido;
            if (debeAburrirse != aburridoPorSueldo) SetAburridoPorSueldo(debeAburrirse);
            else if (debeAburrirse && rutinaAburrido == null && Application.isPlaying && isActiveAndEnabled) IniciarRutinaAburrido();
            if (kitchenControlled || activeTaskRoutine != null) return;
            if (carryingDish != null) StartTask(ReturnDishRoutine());
            else if (currentState == WorkerState.Idle) CheckForWork();
        }

        public enum WorkerTaskKind
        {
            None,
            DeliverDish,
            CollectStation,
            CollectAppliance,
            MiseEnPlace,
            TakeOrder,
            CleanTable,
            CookOrder,
            AutonomousPrep
        }

        /// <summary>
        /// Decisión pura de prioridad de tareas del ayudante (extraída para pruebas EditMode).
        /// Garantiza que entregar platos listos al cliente tenga prioridad sobre limpiar mesas o preparar.
        /// </summary>
        public static WorkerTaskKind DecideNextTaskKind(
            float deliveryWeight,
            float cookingWeight,
            float cleaningWeight,
            float prepWeight,
            float orderTakingWeight,
            bool canDeliver,
            bool canCollectStation,
            bool canCollectAppliance,
            bool canRunMiseEnPlace,
            bool canTakeOrder,
            bool canClean,
            bool canCook,
            bool canPrep)
        {
            if (deliveryWeight > 0f && canDeliver) return WorkerTaskKind.DeliverDish;
            if ((cookingWeight > 0f || prepWeight > 0f) && canCollectStation) return WorkerTaskKind.CollectStation;
            if ((cookingWeight > 0f || prepWeight > 0f) && canCollectAppliance) return WorkerTaskKind.CollectAppliance;
            if (canRunMiseEnPlace) return WorkerTaskKind.MiseEnPlace;
            if (orderTakingWeight > 0f && canTakeOrder) return WorkerTaskKind.TakeOrder;
            if (cleaningWeight > 0f && canClean) return WorkerTaskKind.CleanTable;
            if (cookingWeight > 0f && canCook) return WorkerTaskKind.CookOrder;
            if (prepWeight > 0f && canPrep) return WorkerTaskKind.AutonomousPrep;
            return WorkerTaskKind.None;
        }

        private void CheckForWork()
        {
            // Durante el tutorial el ayudante no quita el pedido, el plato ni la cuenta al jugador.
            if (TutorialManager.IsTutorialInProgress) return;

            // Sin sueldo pagado se aburre: no toma ninguna tarea hasta que le paguen.
            if (aburridoPorSueldo) return;

            // Reset block reason at start of each check
            ReportBlockReason(BlockReason.None);

            if (RestaurantOperatingManager.Instance != null &&
                (RestaurantOperatingManager.Instance.State == RestaurantOperatingState.Closed ||
                 RestaurantOperatingManager.Instance.IsForcingClosingExits))
            {
                return;
            }

            // Obtener pesos de política (defaults si no hay política)
            float deliveryWeight = _policyWeights.TryGetValue("Delivery", out float dw) ? dw : 0.33f;
            float cookingWeight = _policyWeights.TryGetValue("Cooking", out float cw) ? cw : 0.33f;
            float cleaningWeight = _policyWeights.TryGetValue("Cleaning", out float clw) ? clw : 0.2f;
            float prepWeight = _policyWeights.TryGetValue("Prep", out float pw) ? pw : 0.14f;
            float orderTakingWeight = _policyWeights.TryGetValue("OrderTaking", out float otw) ? otw : 0.35f;

            bool preferReady = (workerPolicy != null ? workerPolicy.preferReadyDishes : true);

            // PRIORITY 1: Entregar platos listos (siempre antes que limpiar o preparar para evitar que se enfríen)
            if (deliveryWeight > 0f)
            {
                if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.readyDishes.Count > 0)
                {
                    if (FindMatchingOrderAndDish(out Table waitingTable, out DishInstance matchingDish, out Table.DinerOrderInfo matchingDiner))
                    {
                        matchingDish.isReserved = true;
                        currentlyReservedDish = matchingDish;
                        currentlyReservedDeliveryTable = waitingTable;
                        if (matchingDiner != null)
                        {
                            matchingDiner.isDeliveryReserved = true;
                            currentlyReservedDinerOrder = matchingDiner;
                        }
                        if (!StartTask(DeliveryTaskRoutine(waitingTable, matchingDish, matchingDiner)))
                        {
                            if (currentlyReservedDinerOrder != null) currentlyReservedDinerOrder.isDeliveryReserved = false;
                            currentlyReservedDinerOrder = null;
                            currentlyReservedDeliveryTable = null;
                            if (currentlyReservedDish != null) currentlyReservedDish.isReserved = false;
                            currentlyReservedDish = null;
                        }
                        return;
                    }
                    else if (preferReady)
                    {
                        ReportBlockReason(BlockReason.NoWaitingOrders, "Platos listos sin orden coincidente");
                    }
                }
                else if (DeliveryCounter.Instance == null)
                {
                    Debug.LogWarning($"[WorkerController] {(workerData != null ? workerData.workerID : null)}: DeliveryCounter.Instance es nulo, reembolsando ingredientes...");
                    ReportBlockReason(BlockReason.NoStationAvailable, "DeliveryCounter no instanciado - reembolso automático");
                    if (VillaDelChef.Economy.EconomyManager.Instance != null)
                    {
                        GameEvents.TriggerCoinsChanged(VillaDelChef.Economy.EconomyManager.Instance.Coins);
                    }
                    if (currentlyReservedDish != null)
                    {
                        currentlyReservedDish.isReserved = false;
                        currentlyReservedDish = null;
                    }
                }
                else if (preferReady)
                {
                    ReportBlockReason(BlockReason.NoWaitingOrders, "Platos listos sin orden coincidente");
                }
            }

            // PRIORITY 2: Recoger resultados de estaciones (peso cookingWeight + prepWeight)
            if (cookingWeight > 0f || prepWeight > 0f)
            {
                CookingStation readyStation = FindStationWithReadyDish();
                if (readyStation != null &&
                    ((readyStation.currentRecipe != null ? readyStation.currentRecipe.outputIngredient : null) != null ||
                     (DeliveryCounter.Instance != null && DeliveryCounter.Instance.HasSpace())))
                {
                    var actor = GetComponent<KitchenActor>();
                    if (actor != null && actor.RequestCollect(readyStation))
                    {
                        return;
                    }
                    else
                    {
                        ReportBlockReason(BlockReason.NoStationAvailable, "Actor no disponible para recoger");
                    }
                }

                // PRIORITY 2b: Recoger resultados de electrodomésticos
                ApplianceWorkstation readyAppliance = FindApplianceWithReadyOutput();
                if (readyAppliance != null)
                {
                    var readyOperation = readyAppliance.CurrentOperation;
                    bool needsCounter = readyOperation != null && readyOperation.IsDish;
                    if (!needsCounter || (DeliveryCounter.Instance != null && DeliveryCounter.Instance.HasSpace()))
                    {
                        var actor = GetComponent<KitchenActor>();
                        if (actor != null && actor.RequestApplianceCollect(readyAppliance))
                        {
                            return;
                        }
                        else
                        {
                            ReportBlockReason(BlockReason.ApplianceBusy, "Actor no disponible para electrodoméstico");
                        }
                    }
                    else
                    {
                        ReportBlockReason(BlockReason.CounterFull, "Mostrador lleno para recoger electrodoméstico");
                    }
                }
            }

            // PRIORITY 2.2: Mise en Place Plan - Ejecutar etapas si hay alguna disponible; si no, continuar con el resto
            if (MiseEnPlacePlanner.Instance != null && MiseEnPlacePlanner.Instance.IsExecuting)
            {
                var plan = MiseEnPlacePlanner.Instance.CurrentPlan;
                if (plan != null && plan.IsValid && plan.preparableStages != null && plan.preparableStages.Count > 0)
                {
                    if (string.IsNullOrEmpty(plan.assignedWorkerId) || plan.assignedWorkerId == (workerData != null ? workerData.workerID : null))
                    {
                        if (TryExecuteNextMiseEnPlaceStage())
                        {
                            return;
                        }
                        ReportBlockReason(BlockReason.MiseEnPlaceBlocked, "Sin etapas ejecutables");
                    }
                }
            }

            // PRIORITY 2.5: Tomar órdenes en mesas listas (peso orderTakingWeight)
            if (orderTakingWeight > 0f)
            {
                if (FindTableNeedingOrderTaking(out Table orderTable, out CustomerController orderCust) &&
                    TryReserveOrderTaking(orderTable, orderCust))
                {
                    if (!StartTask(TakeOrderTaskRoutine(orderTable, orderCust)))
                    {
                        ReleaseTableReservation();
                        currentlyTargetedCustomer = null;
                        currentState = WorkerState.Idle;
                    }
                    return;
                }
            }

            // PRIORITY 3: Limpiar mesa sucia (peso cleaningWeight)
            if (cleaningWeight > 0f)
            {
                Table dirtyTable = FindDirtyTable();
                if (dirtyTable != null)
                {
                    dirtyTable.isCleaningReserved = true;
                    currentlyReservedTable = dirtyTable;
                    if (!StartTask(CleaningTaskRoutine(dirtyTable)))
                    {
                        ReleaseTableReservation();
                        currentState = WorkerState.Idle;
                    }
                    return;
                }
                else
                {
                    ReportBlockReason(BlockReason.NoDirtyTables, "Ninguna mesa sucia encontrada");
                }
            }

            // PRIORITY 4: Cocinar para órdenes en espera (peso cookingWeight)
            if (cookingWeight > 0f)
            {
                if (FindCustomerOrderToCook(out CookingStation stationToCook, out RecipeSO recipeToCook))
                {
                    var actor = GetComponent<KitchenActor>();
                    if (actor != null && actor.RequestCook(stationToCook, recipeToCook))
                    {
                        return;
                    }
                    else
                    {
                        // Verificar por qué falló
                        if (stationToCook != null)
                        {
                            if (InventoryManager.Instance == null)
                                ReportBlockReason(BlockReason.MissingIngredients, "Sin inventario disponible");
                            else if (!InventoryManager.Instance.HasIngredients(recipeToCook.requiredIngredients))
                                ReportBlockReason(BlockReason.MissingIngredients, GetMissingIngredientsText(recipeToCook));
                            else if (stationToCook.currentState != StationState.Idle)
                                ReportBlockReason(BlockReason.NoStationAvailable, $"Estación {(stationToCook.stationData != null ? stationToCook.stationData.stationName : null) ?? stationToCook.name} ocupada");
                            else
                                ReportBlockReason(BlockReason.PathBlocked, $"Sin ruta a {(stationToCook.stationData != null ? stationToCook.stationData.stationName : null) ?? stationToCook.name}");
                        }
                        else
                        {
                            ReportBlockReason(BlockReason.NoStationAvailable, "Sin estación compatible libre");
                        }
                    }
                }
                else
                {
                    ReportBlockReason(BlockReason.NoWaitingOrders, "Sin pedidos cocinables");
                }
            }

            // PRIORITY 5: Producción autónoma (peso prepWeight) - Un paso por ciclo
            if (prepWeight > 0f && Time.time >= nextAutonomousProductionTime)
            {
                nextAutonomousProductionTime = Time.time + 1f;
                List<RecipeSO> waitingRecipes = CollectWaitingRecipes();
                var actor = GetComponent<KitchenActor>();
                if (waitingRecipes.Count > 0 && actor != null &&
                    WorkerProductionPlanner.TryAdvanceWaitingOrders(actor, waitingRecipes))
                {
                    return;
                }
                else if (waitingRecipes.Count > 0)
                {
                    ReportBlockReason(BlockReason.MissingIngredients, "Producción autónoma bloqueada");
                }
            }

            // Si llegamos aquí sin trabajo, reportar estado idle
            if (currentBlockReason == BlockReason.None)
            {
                ReportBlockReason(BlockReason.NoWaitingOrders, "Esperando trabajo");
            }
        }

        /// <summary>
        /// Verifica si existe una orden más urgente que la actual.
        /// </summary>
        private bool HasMoreUrgentOrder(Table currentTable, Table.DinerOrderInfo currentDiner)
        {
            if (BuildManager.Instance == null || DeliveryCounter.Instance == null) return false;

            foreach (var obj in BuildManager.Instance.activeFurniture)
            {
                Table table = obj as Table;
                if (table != null && table.isActiveAndEnabled && (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied || table.tableState == TableState.Eating))
                {
                    if (table.pendingDinerOrders != null)
                    {
                        foreach (var diner in table.pendingDinerOrders)
                        {
                            if (WorkerOrderPriority.IsActionable(diner) && MatchesCustomer(table, diner.customer, diner.recipe))
                            {
                                if (WorkerOrderPriority.Compare(diner, currentDiner) < 0)
                                {
                                    // Verificar si hay plato listo para esta orden más urgente
                                    DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(diner.recipe);
                                    if (readyDish != null && !readyDish.isReserved)
                                        return true;
                                }
                            }
                        }
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Obtiene texto de ingredientes faltantes para una receta.
        /// </summary>
        private string GetMissingIngredientsText(RecipeSO recipe)
        {
            if ((recipe != null ? recipe.requiredIngredients : null) == null || InventoryManager.Instance == null) return "desconocidos";
            var missing = new List<string>();
            foreach (var req in recipe.requiredIngredients)
            {
                if (req?.ingredient == null) continue;
                int have = InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID);
                if (have < req.amount)
                {
                    missing.Add($"{req.ingredient.ingredientName} ({have}/{req.amount})");
                }
            }
            return missing.Count > 0 ? string.Join(", ", missing) : "ninguno";
        }

    /// <summary>
    /// Intenta ejecutar la siguiente etapa del plan de mise en place.
    /// Retorna true si se inició una tarea, false si no hay etapas pendientes o no se pudo ejecutar.
    /// </summary>
    private bool TryExecuteNextMiseEnPlaceStage()
    {
        var planner = MiseEnPlacePlanner.Instance;
        if (planner == null || !planner.IsExecuting) return false;

        var plan = planner.CurrentPlan;
        if (plan == null || !plan.IsValid || plan.preparableStages == null || plan.preparableStages.Count == 0) return false;

        var actor = GetComponent<KitchenActor>();
        if (actor == null || InventoryManager.Instance == null) return false;

        // Buscar la primera etapa que aún no se haya completado (targetAmount > 0)
        foreach (var stage in plan.preparableStages)
        {
            if (stage == null) continue;

            // Verificar si ya se completó el targetAmount para esta etapa
            int currentStock = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount((stage.outputIngredient != null ? stage.outputIngredient.ingredientID : null) ?? "") : 0;
            if (currentStock >= stage.targetAmount) continue;

            // Verificar ingredientes disponibles
            if (!InventoryManager.Instance.HasIngredients(stage.requiredIngredients))
            {
                // Intentar obtener ingredientes faltantes
                if (!TryObtainMissingIngredientsForMiseEnPlace(stage.requiredIngredients))
                {
                    continue; // Saltar esta etapa si no se pueden obtener ingredientes
                }
            }

            // Ejecutar la etapa según su tipo
            if (stage.sourceRecipe != null)
            {
                // Es una RecipeSO - cocinar en estación
                if (ExecuteMiseEnPlaceCookingStage(actor, stage))
                {
                    return true;
                }
            }
            else
            {
                // Es crafting - usar electrodoméstico
                if (ExecuteMiseEnPlaceCraftingStage(actor, stage))
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// Intenta obtener ingredientes faltantes para mise en place usando WorkerProductionPlanner.
    /// </summary>
    private bool TryObtainMissingIngredientsForMiseEnPlace(List<IngredientRequirement> requirements)
    {
        if (requirements == null) return true;
        if (InventoryManager.Instance == null) return false;
        
        var actor = GetComponent<KitchenActor>();
        if (actor == null || InventoryManager.Instance == null) return false;

        foreach (var req in requirements)
        {
            if (req?.ingredient == null) continue;
            int have = InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID);
            if (have >= req.amount) continue;

            // Intentar avanzar órdenes de espera para producir este ingrediente
            var waitingRecipes = CollectWaitingRecipes();
            if (waitingRecipes.Count > 0 && WorkerProductionPlanner.TryAdvanceWaitingOrders(actor, waitingRecipes))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Ejecuta una etapa de cocción para mise en place.
    /// </summary>
    private bool ExecuteMiseEnPlaceCookingStage(KitchenActor actor, PreparableStage stage)
    {
        if (InventoryManager.Instance == null) return false;
        var station = FindFreeStationForRecipe(stage.sourceRecipe);
        if (station == null) return false;

        // Verificar ingredientes una vez más (CookingStation.CommitCooking los descuenta al confirmar)
        if (!InventoryManager.Instance.HasIngredients(stage.requiredIngredients)) return false;

        // Solicitar cocción
        bool requested = actor.RequestCook(station, stage.sourceRecipe);
        if (!requested) return false;

        // La cocción continuará en background; el planificador verificará en el siguiente ciclo
        return true;
    }

    /// <summary>
    /// Ejecuta una etapa de crafting para mise en place.
    /// </summary>
    private bool ExecuteMiseEnPlaceCraftingStage(KitchenActor actor, PreparableStage stage)
    {
        if (InventoryManager.Instance == null) return false;
        var craftRecipe = MiseEnPlacePlanner.Instance.FindCraftRecipeForOutput(stage.outputIngredient);
        if (craftRecipe == null) return false;

        var appliance = FindFreeApplianceForCraft(craftRecipe);
        if (appliance == null) return false;

        var operation = ApplianceWorkstation.FromCraft(craftRecipe);
        if (operation == null) return false;

        // Verificar ingredientes (ApplianceWorkstation.Commit los descuenta al confirmar)
        if (!InventoryManager.Instance.HasIngredients(craftRecipe.requiredIngredients)) return false;

        // Solicitar crafting
        bool requested = actor.RequestAppliance(appliance, operation);
        if (!requested) return false;

        return true;
    }

    /// <summary>
    /// Busca una estación de cocción libre compatible con la receta.
    /// </summary>
    private CookingStation FindFreeStationForRecipe(RecipeSO recipe)
    {
        if (CookingStation.allActiveStations == null) return null;
        foreach (var station in CookingStation.allActiveStations)
        {
            if (station == null || !station.isActiveAndEnabled) continue;
            if (station.currentState == StationState.Idle && station.TaskOwner == null && !station.AwaitingSurface)
            {
                if (station.CanCook(recipe, out _))
                    return station;
            }
        }
        return null;
    }

    /// <summary>
    /// Busca un electrodoméstico libre compatible con la receta de crafting.
    /// </summary>
    private ApplianceWorkstation FindFreeApplianceForCraft(CraftingRecipeSO craft)
    {
        if (ApplianceWorkstation.Active == null) return null;
        foreach (var appliance in ApplianceWorkstation.Active)
        {
            if (appliance == null || !appliance.isActiveAndEnabled || appliance.Object == null) continue;
            if (appliance.State == StationState.Idle && appliance.AcceptsCraft(craft))
                return appliance;
        }
        return null;
    }

        private CookingStation FindStationWithReadyDish()
        {
            if (CookingStation.allActiveStations == null) return null;
            foreach (var st in CookingStation.allActiveStations)
            {
                if (st != null && st.isActiveAndEnabled && st.currentState == StationState.DishReady && st.TaskOwner == null && st.finishedDish != null)
                {
                    return st;
                }
            }
            return null;
        }

        private ApplianceWorkstation FindApplianceWithReadyOutput()
        {
            if (ApplianceWorkstation.Active == null) return null;
            foreach (var ap in ApplianceWorkstation.Active)
            {
                if (ap != null && ap.isActiveAndEnabled && ap.Object != null && ap.Object.isActiveAndEnabled &&
                    ap.State == StationState.DishReady && ap.TaskOwner == null && ap.CurrentOperation != null)
                {
                    return ap;
                }
            }
            return null;
        }

        /// <summary>
        /// Recetas pedidas por comensales que siguen esperando comida (mesas activas y respaldo de CustomerManager).
        /// </summary>
        private List<RecipeSO> CollectWaitingRecipes()
        {
            List<RecipeSO> waitingRecipes = new List<RecipeSO>();
            List<Table.DinerOrderInfo> waitingOrders = new List<Table.DinerOrderInfo>();

            // 1. A través de muebles / mesas activas
            if (BuildManager.Instance != null)
            {
                foreach (var obj in BuildManager.Instance.activeFurniture)
                {
                    Table table = obj as Table;
                    if (table == null || !table.isActiveAndEnabled || (table.tableState != TableState.WaitingFood && table.tableState != TableState.Occupied && table.tableState != TableState.Eating)) continue;

                    if (table.pendingDinerOrders != null && table.pendingDinerOrders.Count > 0)
                    {
                        foreach (var diner in table.pendingDinerOrders)
                        {
                            if (WorkerOrderPriority.IsActionable(diner) && MatchesCustomer(table, diner.customer, diner.recipe))
                                waitingOrders.Add(diner);
                        }
                    }
                    else if (IsDeliveryOrderStillValid(table, null) && MatchesCustomer(table, table.currentCustomer, table.currentOrder))
                    {
                        if (!waitingRecipes.Contains(table.currentOrder)) waitingRecipes.Add(table.currentOrder);
                    }
                }
            }

            // 2. A través de CustomerManager por respaldo
            WorkerOrderPriority.Sort(waitingOrders);
            foreach (var order in waitingOrders)
            {
                if (order != null && order.recipe != null)
                {
                    waitingRecipes.Add(order.recipe);
                }
            }

            if (CustomerManager.Instance != null && CustomerManager.Instance.activeCustomers != null)
            {
                var fallbackCustomers = new List<CustomerController>();
                foreach (var cust in CustomerManager.Instance.activeCustomers)
                {
                    if (cust == null || !cust.isActiveAndEnabled || cust.currentState != CustomerState.WaitingForFood ||
                        cust.orderedDish == null) continue;
                    // El respaldo no debe volver a cocinar un pedido ya reservado para reparto.
                    var table = cust.assignedTable;
                    if (table != null && (!table.isActiveAndEnabled || table.pendingDinerOrders != null &&
                        table.pendingDinerOrders.Exists(o => o != null && o.customer == cust && (o.isDeliveryReserved || o.isServed))))
                        continue;
                    fallbackCustomers.Add(cust);
                }

                fallbackCustomers.Sort((left, right) =>
                {
                    float leftRatio = left.maxPatience > 0f ? left.currentPatience / left.maxPatience : 0f;
                    float rightRatio = right.maxPatience > 0f ? right.currentPatience / right.maxPatience : 0f;
                    return leftRatio.CompareTo(rightRatio);
                });

                foreach (var customer in fallbackCustomers)
                {
                    if (!waitingRecipes.Contains(customer.orderedDish)) waitingRecipes.Add(customer.orderedDish);
                }
            }

            return waitingRecipes;
        }

        private bool FindCustomerOrderToCook(out CookingStation stationToCook, out RecipeSO recipeToCook)
        {
            stationToCook = null;
            recipeToCook = null;

            if (BuildManager.Instance == null || CookingStation.allActiveStations == null || CookingStation.allActiveStations.Count == 0) return false;

            List<RecipeSO> waitingRecipes = CollectWaitingRecipes();
            if (waitingRecipes.Count == 0) return false;

            foreach (var recipe in waitingRecipes)
            {
                if (recipe == null) continue;

                // Un plato en marcha por cada cliente que lo pidió: ni de menos ni de más.
                if (WorkerProductionPlanner.IsOrderCovered(recipe, waitingRecipes)) continue;

                // Buscar una estación libre que pueda cocinar esta receta
                foreach (var st in CookingStation.allActiveStations)
                {
                    if (st != null && st.isActiveAndEnabled && st.currentState == StationState.Idle && st.TaskOwner == null && !st.AwaitingSurface)
                    {
                        if (st.CanCook(recipe, out _))
                        {
                            stationToCook = st;
                            recipeToCook = recipe;
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        private static IEnumerable<Table> EnumerateActiveTables()
        {
            var seen = new HashSet<Table>();
            if (BuildManager.Instance != null && BuildManager.Instance.activeFurniture != null)
            {
                foreach (var obj in BuildManager.Instance.activeFurniture)
                {
                    if (obj is Table table && table != null && table.isActiveAndEnabled && seen.Add(table))
                        yield return table;
                }
            }
            foreach (var table in Table.ActiveTables)
            {
                if (table != null && table.isActiveAndEnabled && seen.Add(table))
                    yield return table;
            }
        }

        private bool FindMatchingOrderAndDish(out Table matchingTable, out DishInstance matchingDish, out Table.DinerOrderInfo matchingDiner)
        {
            matchingTable = null;
            matchingDish = null;
            matchingDiner = null;

            if (DeliveryCounter.Instance == null) return false;

            Table.DinerOrderInfo bestOrder = null;
            Table bestTable = null;
            DishInstance bestDish = null;
            foreach (var table in EnumerateActiveTables())
            {
                if (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied || table.tableState == TableState.Eating)
                {
                    if (table.pendingDinerOrders != null && table.pendingDinerOrders.Count > 0)
                    {
                        foreach (var dinerOrder in table.pendingDinerOrders)
                        {
                            if (WorkerOrderPriority.IsActionable(dinerOrder) && MatchesCustomer(table, dinerOrder.customer, dinerOrder.recipe))
                            {
                                DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(dinerOrder.recipe);
                                if (readyDish != null && !readyDish.isReserved &&
                                    (bestOrder == null || WorkerOrderPriority.Compare(dinerOrder, bestOrder) < 0))
                                {
                                    bestTable = table;
                                    bestDish = readyDish;
                                    bestOrder = dinerOrder;
                                }
                            }
                        }
                    }
                    else if (bestOrder == null && IsDeliveryOrderStillValid(table, null) &&
                             MatchesCustomer(table, table.currentCustomer, table.currentOrder))
                    {
                        DishInstance readyDish = DeliveryCounter.Instance.FindMatchingDish(table.currentOrder);
                        if (readyDish != null && !readyDish.isReserved)
                        {
                            bestTable = table;
                            bestDish = readyDish;
                        }
                    }
                }
            }

            matchingTable = bestTable;
            matchingDish = bestDish;
            matchingDiner = bestOrder;
            return bestDish != null;
        }

        private Table FindDirtyTable()
        {
            foreach (var table in EnumerateActiveTables())
            {
                if ((table.tableState == TableState.Dirty || table.needsCleaning) &&
                    table.tableState != TableState.Cleaning && !table.isCleaningReserved)
                {
                    return table;
                }
            }

            return null;
        }

        private IEnumerator DeliveryTaskRoutine(Table targetTable, DishInstance targetDish, Table.DinerOrderInfo targetDinerOrder = null)
        {
            // 1. Walk to Delivery Counter
            currentState = WorkerState.WalkingToCounter;
            var counter = DeliveryCounter.Instance;
            if (counter == null || targetTable == null) yield break;
            var customer = targetDinerOrder != null ? targetDinerOrder.customer : targetTable.currentCustomer;
            bool OrderValid() => IsDeliveryOrderStillValid(targetTable, targetDinerOrder) &&
                customer != null && (targetDinerOrder != null ? targetDinerOrder.customer : targetTable.currentCustomer) == customer &&
                targetDish != null && targetDish.isCooked && targetDish.IsSafeToServe() &&
                MatchesCustomer(targetTable, customer, targetDish.recipeData) &&
                targetDish.recipeData.recipeID == (targetDinerOrder?.recipe ?? targetTable.currentOrder).recipeID;

            bool reachedCounter = false;
            yield return WalkToTarget(counter, () => counter == DeliveryCounter.Instance && OrderValid() &&
                targetDish.isReserved && counter.readyDishes.Contains(targetDish), success => reachedCounter = success);
            if (!reachedCounter) yield break;

            // 2. Pick up specific matching dish
            currentState = WorkerState.PickingDish;
            carryingDish = counter.TakeReservedDish(targetDish, this);
            if (carryingDish == null) yield break;

            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
            {
                animator.SetTrigger("Pickup");
                animator.SetBool("IsCarrying", true);
            }

            carryingDish.isReserved = false;
            currentlyReservedDish = null; // Handled directly via carryingDish now
            carryingDish.transform.SetParent(carrySocket != null ? carrySocket : transform);
            carryingDish.transform.localPosition = carrySocket != null ? Vector3.zero : new Vector3(0f, 0.4f, 0f);
            carryingDish.SetMotionState(VillaDelChef.Cooking.FoodMotionState.Carried);

            // 3. Deliver to Table
            currentState = WorkerState.DeliveringToTable;
            bool reachedTable = false;
            yield return WalkToTarget(targetTable, () => carryingDish == targetDish && OrderValid(),
                success => reachedTable = success);

            if (!reachedTable)
            {
                if (targetDinerOrder != null) targetDinerOrder.isDeliveryReserved = false;
                currentlyReservedDinerOrder = null;
                currentlyReservedDeliveryTable = null;
                yield return ReturnDishRoutine();
                yield break;
            }

            // Entregar solo al comensal original, nunca a otro pedido de la misma receta.
            if (customer.ReceiveDishFrom(carryingDish, this))
            {
                var deliveredDish = carryingDish;
                carryingDish = null;
                if (targetDinerOrder != null)
                {
                    targetTable.FulfillDinerOrder(targetDinerOrder, deliveredDish);
                    targetDinerOrder.isDeliveryReserved = false;
                }
                currentlyReservedDinerOrder = null;
                currentlyReservedDeliveryTable = null;

                if (animator != null && animator.enabled && animator.runtimeAnimatorController != null)
                {
                    animator.SetTrigger("Serve");
                    animator.SetBool("IsCarrying", false);
                }
                GameEvents.TriggerDishDelivered(deliveredDish, targetTable);
            }

            if (carryingDish != null)
            {
                // Customer despawned, table empty, wrong order, or rejected:
                // Safely return to counter / wait for counter space
                if (currentlyReservedDinerOrder != null) currentlyReservedDinerOrder.isDeliveryReserved = false;
                currentlyReservedDinerOrder = null;
                currentlyReservedDeliveryTable = null;
                Debug.LogWarning("[WorkerController] Cliente no disponible o pedido inválido. Liberando reserva y conservando el plato preparado.");
                if (!TryPreserveCarriedDish())
                    yield return ReturnDishRoutine();
                yield break;
            }

            // 4. Return to Idle spot
            currentState = WorkerState.ReturningToIdle;
            yield return WalkToRoutine(idleGridPos, null);
        }

        public IEnumerator ReturnDishRoutine()
        {
            currentState = WorkerState.ReturningDish;

            const int maxAttempts = 3;
            for (int attempt = 1; carryingDish != null && attempt <= maxAttempts; attempt++)
            {
                if (DiscardExpiredDish()) break;
                DeliveryCounter counter = DeliveryCounter.Instance;
                if (counter == null)
                {
                    // Si no se puede conservar, el finally de la tarea reembolsa los ingredientes.
                    TryPreserveCarriedDish();
                    yield break;
                }

                bool reachedCounter = false;
                yield return WalkToTarget(counter, () => counter == DeliveryCounter.Instance &&
                    carryingDish != null && !carryingDish.IsExpiredForDelivery(), success => reachedCounter = success);
                if (carryingDish == null || DiscardExpiredDish()) yield break;
                if (counter == null || counter != DeliveryCounter.Instance) continue;
                if (!reachedCounter) yield break; // Devolución segura en ReleaseReservations.

                carryingDish.isReserved = false;
                if (counter.AddDish(carryingDish))
                {
                    carryingDish = null;
                    break;
                }

                if (TryPreserveCarriedDish())
                {
                    break;
                }

                if (attempt == maxAttempts)
                {
                    counter.ForceAddOverflowDish(carryingDish);
                    carryingDish = null;
                    break;
                }
                currentState = WorkerState.WaitingCounterSpace;
                yield return Wait1000ms;
                currentState = WorkerState.ReturningDish;
            }

            // Return to Idle spot
            currentState = WorkerState.ReturningToIdle;
            yield return WalkToRoutine(idleGridPos, null);
        }

        private static bool MatchesCustomer(Table table, CustomerController customer, RecipeSO recipe)
        {
            return customer != null && customer.isActiveAndEnabled && customer.assignedTable == table &&
                   customer.orderedDish != null && recipe != null && customer.orderedDish.recipeID == recipe.recipeID;
        }

        private static bool IsDeliveryOrderStillValid(Table table, Table.DinerOrderInfo order)
        {
            if (table == null || !table.isActiveAndEnabled) return false;
            if (order == null)
            {
                return (table.pendingDinerOrders == null || table.pendingDinerOrders.Count == 0) &&
                       table.currentOrder != null && table.servedDish == null &&
                       (table.tableState == TableState.WaitingFood || table.tableState == TableState.Occupied) &&
                       table.currentCustomer != null && table.currentCustomer.currentState == CustomerState.WaitingForFood;
            }
            return !order.isServed && order.isDeliveryReserved && order.recipe != null &&
                   table.pendingDinerOrders != null && table.pendingDinerOrders.Contains(order) &&
                   order.customer != null && order.customer.currentState == CustomerState.WaitingForFood;
        }

        private bool DiscardExpiredDish()
        {
            if (carryingDish == null || !carryingDish.IsExpiredForDelivery()) return false;
            var expired = carryingDish;
            carryingDish = null;
            expired.isReserved = false;
            expired.MarkExpired();
            DestroyCarriedDishObject(expired);
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsCarrying", false);
            if (Save.SaveManager.ExistingInstance != null) Save.SaveManager.ExistingInstance.MarkDirty();
            return true;
        }

        private bool TryPreserveCarriedDish()
        {
            if (carryingDish == null || PreservationManager.Instance == null) return false;
            carryingDish.isReserved = false;
            if (!carryingDish.CanBeStored()) return false;
            // Si otro pedido activo espera esta receta, no esconderla en frío.
            if (DeliveryCounter.Instance != null && DeliveryCounter.Instance.IsRecipeStillNeeded(carryingDish.recipeData))
                return false;
            bool stored = PreservationManager.Instance.StorePreparedDish(carryingDish, false);
            if (!stored) return false;

            carryingDish = null;
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsCarrying", false);
            return true;
        }

        private bool StartTask(IEnumerator task)
        {
            if (task == null) return false;
            if (activeTaskRoutine != null)
            {
                (task as System.IDisposable)?.Dispose();
                return false;
            }

            IEnumerator routine = null;
            routine = RunTaskRoutine(task, () =>
            {
                if (activeTaskRoutine == routine)
                {
                    activeTaskRoutine = null;
                    ReleaseReservations();
                }
            });
            // Registrar antes de arrancar: incluso el primer MoveNext puede terminar la tarea.
            activeTaskRoutine = routine;
            StartCoroutine(activeTaskRoutine);
            return true;
        }

        // Una sola corrutina de Unity controla la tarea, la devolución y cada caminata.
        // Las esperas de Unity se propagan, los iteradores hijos se detienen con el padre.
        public static IEnumerator RunTaskRoutine(IEnumerator task, System.Action onFinished)
        {
            var routines = new Stack<IEnumerator>();
            routines.Push(task);
            try
            {
                while (routines.Count > 0)
                {
                    var routine = routines.Peek();
                    if (!routine.MoveNext())
                        (routines.Pop() as System.IDisposable)?.Dispose();
                    else if (routine.Current is IEnumerator child)
                        routines.Push(child);
                    else
                        yield return routine.Current;
                }
            }
            finally
            {
                try
                {
                    while (routines.Count > 0)
                        (routines.Pop() as System.IDisposable)?.Dispose();
                }
                finally
                {
                    onFinished();
                }
            }
        }

        private IEnumerator CleaningTaskRoutine(Table targetTable)
        {
            currentState = WorkerState.WalkingToDirtyTable;

            bool reached = false;
            yield return WalkToTarget(targetTable, () => targetTable.isCleaningReserved &&
                (targetTable.needsCleaning || targetTable.tableState == TableState.Dirty), success => reached = success);

            if (!reached) yield break;

            // Si la mesa fue limpiada manualmente por el jugador o destruida mientras caminaba:
            if (targetTable == null || !targetTable.isCleaningReserved ||
                (!targetTable.needsCleaning && targetTable.tableState != TableState.Dirty))
            {
                ReleaseTableReservation();
                currentState = WorkerState.ReturningToIdle;
                yield return WalkToRoutine(idleGridPos, null);
                yield break;
            }

            // Cleaning in progress once reached
            targetTable.StartCleaning();
            currentState = WorkerState.Cleaning;
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsThinking", true);
            yield return new WaitForSeconds(cleanDuration);
            if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsThinking", false);

            // El jugador pudo limpiar y recibir a otro cliente durante la espera.
            if (targetTable != null && targetTable.isActiveAndEnabled && targetTable == currentlyReservedTable &&
                targetTable.isCleaningReserved && targetTable.tableState == TableState.Cleaning)
                targetTable.FinishCleaning();
            ReleaseTableReservation();

            // Return to Idle spot
            currentState = WorkerState.ReturningToIdle;
            yield return WalkToRoutine(idleGridPos, null);
        }

        /// <summary>
        /// Notifica a todos los ayudantes activos que el jugador está interactuando con un cliente o mesa,
        /// cancelando de inmediato cualquier desplazamiento o comanda que intentaran tomar.
        /// </summary>
        public static void NotifyPlayerAttending(CustomerController customer, Table table)
        {
            var manager = WorkerManager.Instance;
            if (manager != null && manager.activeWorkers != null)
            {
                var workers = manager.activeWorkers;
                for (int i = 0; i < workers.Count; i++)
                {
                    var worker = workers[i];
                    if (worker != null && worker.isActiveAndEnabled)
                        worker.CancelOrderTakingIfTargeting(table, customer);
                }
                return;
            }

            // Fallback defensivo para contextos sin WorkerManager (p. ej. pruebas aisladas).
            var sceneWorkers = UnityEngine.Object.FindObjectsByType<WorkerController>();
            for (int i = 0; i < sceneWorkers.Length; i++)
            {
                if (sceneWorkers[i] != null)
                    sceneWorkers[i].CancelOrderTakingIfTargeting(table, customer);
            }
        }

        public void CancelOrderTakingIfTargeting(Table table, CustomerController customer)
        {
            if (currentState == WorkerState.WalkingToTakeOrder || currentState == WorkerState.TakingOrder)
            {
                bool matchesTable = (table != null && currentlyReservedTable == table) ||
                                    (customer != null && customer.assignedTable != null && currentlyReservedTable == customer.assignedTable);
                bool matchesCustomer = (customer != null && (currentlyTargetedCustomer == customer ||
                    (currentlyReservedTable != null && (currentlyReservedTable.currentCustomer == customer ||
                    (currentlyReservedTable.currentParty != null && currentlyReservedTable.currentParty.members != null && currentlyReservedTable.currentParty.members.Contains(customer))))));

                if (matchesTable || matchesCustomer)
                {
                    ReleaseReservations();
                    ReportBlockReason(BlockReason.None, "Cedido al usuario/jugador");
                }
            }
        }

        private bool FindTableNeedingOrderTaking(out Table targetTable, out CustomerController targetCustomer)
        {
            targetTable = null;
            targetCustomer = null;

            if (BuildManager.Instance != null && BuildManager.Instance.activeFurniture != null)
            {
                foreach (var item in BuildManager.Instance.activeFurniture)
                {
                    if (item is Table table && table != null && table.isActiveAndEnabled)
                    {
                        // Directiva expresa: si el jugador está viendo o atendiendo a la mesa o cliente, el ayudante no interviene
                        if (!table.isCleaningReserved && !table.isOrderTakingReserved && !table.HasPlayerFocus && table.HasPendingOrderToTake)
                        {
                            var cust = table.GetCustomerWaitingForOrderTaking();
                            if (cust != null && cust.isActiveAndEnabled && cust.assignedTable == table && !cust.HasPlayerFocus)
                            {
                                targetTable = table;
                                targetCustomer = cust;
                                return true;
                            }
                        }
                    }
                }
            }

            // FIX_RENDIMIENTO_MESAS: registro estático de mesas activas mantenido por Table.cs.
            // Si el registro está vacío (p. ej. EditMode), ActiveTables resuelve con FindObjectsByType.
            foreach (var table in Table.ActiveTables)
            {
                if (table != null && table.isActiveAndEnabled && !table.isCleaningReserved && !table.isOrderTakingReserved && !table.HasPlayerFocus && table.HasPendingOrderToTake)
                {
                    var cust = table.GetCustomerWaitingForOrderTaking();
                    if (cust != null && cust.isActiveAndEnabled && cust.assignedTable == table && !cust.HasPlayerFocus)
                    {
                        targetTable = table;
                        targetCustomer = cust;
                        return true;
                    }
                }
            }

            // Sin comandas por tomar: llevar la cuenta a quien ya lleva un rato llamando.
            foreach (var table in Table.ActiveTables)
            {
                if (table == null || !table.isActiveAndEnabled || table.isCleaningReserved || table.isOrderTakingReserved ||
                    table.HasPlayerFocus) continue;
                var payer = table.GetCustomerWaitingForBill();
                if (payer == null || payer.HasPlayerFocus || payer.BillWaited < CustomerController.BillHelperDelaySeconds) continue;
                targetTable = table;
                targetCustomer = payer;
                return true;
            }

            return false;
        }

        private static bool NeedsAttention(CustomerController customer) =>
            customer.currentState == CustomerState.WaitingForOrderTaking || customer.BillRequested;

        public bool TryReserveOrderTaking(Table table, CustomerController customer)
        {
            if (!isActiveAndEnabled || !IsAvailableForKitchenCommand || table == null || !table.isActiveAndEnabled ||
                customer == null || !customer.isActiveAndEnabled ||
                table.isOrderTakingReserved || table.isCleaningReserved || customer.assignedTable != table ||
                !NeedsAttention(customer))
                return false;

            table.isOrderTakingReserved = true;
            currentlyReservedTable = table;
            currentlyTargetedCustomer = customer;
            currentState = WorkerState.WalkingToTakeOrder;
            return true;
        }

        private IEnumerator TakeOrderTaskRoutine(Table targetTable, CustomerController targetCustomer)
        {

            bool reached = false;
            yield return WalkToTarget(targetTable, () => CanTakeOrder(targetTable, targetCustomer),
                success => reached = success);

            if (!reached) yield break;

            if (CanTakeOrder(targetTable, targetCustomer))
            {
                currentState = WorkerState.TakingOrder;
                if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsThinking", true);
                yield return Wait800ms;
                if (animator != null && animator.enabled && animator.runtimeAnimatorController != null) animator.SetBool("IsThinking", false);

                if (CanTakeOrder(targetTable, targetCustomer) && !targetCustomer.DeliverBill(false))
                    targetCustomer.ConfirmOrderTaken(this);
            }
            ReleaseTableReservation();
            currentlyTargetedCustomer = null;

            currentState = WorkerState.ReturningToIdle;
            yield return WalkToRoutine(idleGridPos, null);
        }

        private static bool CanTakeOrder(Table table, CustomerController customer)
        {
            return table != null && table.isActiveAndEnabled && customer != null && customer.isActiveAndEnabled &&
                   customer.assignedTable == table && table.isOrderTakingReserved &&
                   !table.HasPlayerFocus && !customer.HasPlayerFocus && NeedsAttention(customer);
        }

        // La ruta solo conoce coordenadas. Comprobar el destino antes de cada
        // paso evita continuar hacia una casilla vacia o una reserva perdida.
        private IEnumerator WalkToTarget(GridObject target, System.Func<bool> valid, System.Action<bool> onComplete)
        {
            if (target == null) { onComplete(false); yield break; }
            var cell = target.gridPosition;
            var walk = WalkToRoutine(cell, onComplete);
            try
            {
                while (target != null && target.isActiveAndEnabled && target.gridPosition == cell && valid())
                {
                    if (!walk.MoveNext()) yield break;
                    yield return walk.Current;
                }
                SetWalkVisual(0f);
                onComplete(false);
            }
            finally
            {
                (walk as System.IDisposable)?.Dispose();
            }
        }

        private IEnumerator WalkToRoutine(Vector2Int targetGrid, System.Action<bool> onComplete)
        {
            if (GridManager.Instance == null)
            {
                SetWalkVisual(0f);
                onComplete?.Invoke(false);
                yield break;
            }

            EnsureNavigationPhysics();
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb != null) rb.simulated = true;
            _stuckTracker.Reset();

            const int maxReplans = 3;
            int replan = 0;
            while (replan <= maxReplans)
            {
                if (GridManager.Instance == null)
                {
                    SetWalkVisual(0f);
                    onComplete?.Invoke(false);
                    yield break;
                }

                Vector2Int startGrid = GridManager.Instance.WorldToGrid(transform.position);
                List<Vector2Int> path = GridPathfinding.FindPath(startGrid, targetGrid);
                if (path == null)
                {
                    Debug.LogWarning($"[WorkerController] No se encontró ruta transitable desde {startGrid} hasta {targetGrid}. Tarea cancelada sin teletransporte.");
                    ReportBlockReason(BlockReason.PathBlocked, targetGrid.ToString());
                    SetWalkVisual(0f);
                    onComplete?.Invoke(false);
                    yield break;
                }
                if (path.Count == 0)
                {
                    SetWalkVisual(0f);
                    onComplete?.Invoke(true);
                    yield break;
                }

                bool layoutChanged = false;
                bool watchdogRecalculate = false;
                for (int i = 0; i < path.Count; i++)
                {
                    Vector2Int step = path[i];
                    if (!GridManager.Instance.IsWalkable(step.x, step.y))
                    {
                        layoutChanged = true;
                        break;
                    }

                    Vector3 targetWorld = GridManager.Instance.GridToWorld(step);
                    float stalledFor = 0f;
                    float bestDistance = Vector2.Distance(rb != null ? rb.position : (Vector2)transform.position, targetWorld);

                    while ((rb != null ? Vector2.Distance(rb.position, targetWorld) : Vector3.Distance(transform.position, targetWorld)) > 0.08f)
                    {
                        if (!GridManager.Instance.IsWalkable(step.x, step.y))
                        {
                            layoutChanged = true;
                            break;
                        }

                        Vector2 currentPos = rb != null ? rb.position : (Vector2)transform.position;
                        Vector3 moveDir = ((Vector3)targetWorld - (Vector3)currentPos).normalized;
                        float actualSpeed = GetEffectiveMoveSpeed();

                        if (rb != null)
                        {
                            Vector2 next = Vector2.MoveTowards(rb.position, targetWorld, actualSpeed * Time.fixedDeltaTime);
                            rb.MovePosition(next);
                            yield return _waitForFixedUpdate;
                            if (GridManager.Instance == null || rb == null)
                            {
                                SetWalkVisual(0f);
                                onComplete?.Invoke(false);
                                yield break;
                            }

                            float gameDeltaTime = Time.timeScale > 0f ? Time.fixedDeltaTime : 0f;
                            StuckDecision stuckDecision = _stuckTracker.Step(rb.position, gameDeltaTime);
                            if (stuckDecision == StuckDecision.Recalculate)
                            {
                                ReportBlockReason(BlockReason.PathBlocked, $"Sin avance >0.2u en 6s hacia {targetGrid}; recalculando ruta");
                                layoutChanged = true;
                                watchdogRecalculate = true;
                                break;
                            }
                            if (stuckDecision == StuckDecision.GiveUp)
                            {
                                Debug.LogWarning($"[WorkerController] Atasco persistente hacia {targetGrid} tras recálculo; cancelando tarea con ReleaseReservations.");
                                ReportBlockReason(BlockReason.PathBlocked, targetGrid.ToString());
                                SetWalkVisual(0f);
                                onComplete?.Invoke(false);
                                if (activeTaskRoutine == null) ReleaseReservations();
                                yield break;
                            }

                            // Una oscilacion por colisiones no es avance hacia la casilla.
                            float distance = Vector2.Distance(rb.position, targetWorld);
                            stalledFor += Time.fixedDeltaTime;
                            if (bestDistance - distance >= 0.003f)
                            {
                                bestDistance = distance;
                                stalledFor = 0f;
                            }

                            if (stalledFor >= 0.8f)
                            {
                                ReportBlockReason(BlockReason.PathBlocked, $"Obstáculo en casilla {step}");
                                layoutChanged = true;
                                break;
                            }
                        }
                        else
                        {
                            transform.position = Vector3.MoveTowards(transform.position, targetWorld, actualSpeed * Time.deltaTime);
                            yield return null;
                            if (GridManager.Instance == null)
                            {
                                SetWalkVisual(0f);
                                onComplete?.Invoke(false);
                                yield break;
                            }

                            float gameDeltaTime = Time.timeScale > 0f ? Time.deltaTime : 0f;
                            StuckDecision stuckDecision = _stuckTracker.Step(transform.position, gameDeltaTime);
                            if (stuckDecision == StuckDecision.Recalculate)
                            {
                                ReportBlockReason(BlockReason.PathBlocked, $"Sin avance >0.2u en 6s hacia {targetGrid}; recalculando ruta");
                                layoutChanged = true;
                                watchdogRecalculate = true;
                                break;
                            }
                            if (stuckDecision == StuckDecision.GiveUp)
                            {
                                Debug.LogWarning($"[WorkerController] Atasco persistente hacia {targetGrid} tras recálculo; cancelando tarea con ReleaseReservations.");
                                ReportBlockReason(BlockReason.PathBlocked, targetGrid.ToString());
                                SetWalkVisual(0f);
                                onComplete?.Invoke(false);
                                if (activeTaskRoutine == null) ReleaseReservations();
                                yield break;
                            }
                        }

                        SetWalkVisual(1f, moveDir);
                        if ((animator == null || !animator.enabled) && characterRenderer != null)
                        {
                            // Histéresis: no invertir el sprite por diferencias sub-píxel al caminar en vertical.
                            float deltaX = targetWorld.x - transform.position.x;
                            if (Mathf.Abs(deltaX) > 0.05f) characterRenderer.flipX = deltaX < 0f;
                        }
                    }

                    if (layoutChanged) break;
                }

                if (!layoutChanged)
                {
                    SetWalkVisual(0f);
                    onComplete?.Invoke(true);
                    yield break;
                }

                if (!watchdogRecalculate) replan++;
                // Espera temporal para que obstáculos dinámicos (clientes/ayudantes) despejen el paso
                SetWalkVisual(0f);
                yield return Wait300ms;
            }

            Debug.LogWarning($"[WorkerController] Ruta bloqueada permanentemente hasta {targetGrid}; tarea cancelada de forma segura sin teletransporte.");
            ReportBlockReason(BlockReason.PathBlocked, targetGrid.ToString());
            SetWalkVisual(0f);
            onComplete?.Invoke(false);
        }
    }
}

