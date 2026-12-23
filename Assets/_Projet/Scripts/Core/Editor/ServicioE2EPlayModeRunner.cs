#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;
using static VillaDelChef.EditorTools.RestaurantPlayModeBatch;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// SERVICIO_E2E (L4-12): runner PlayMode real del ciclo de servicio en 02_Restaurant.
    ///
    /// Corre en tres sesiones de PlayMode consecutivas (el lote re-entra solo mientras
    /// la fase previa termine en PASS):
    ///   Fase 0: escenarios 1-4 (ciclo completo, mesa sucia, grupo, paciencia) y
    ///           preparación del guardado a mitad de servicio (escenario 5).
    ///   Fase 1: verificación de la carga del escenario 5, escenarios 6-7 y
    ///           servicio del cliente restaurado.
    ///   Fase 2: segunda carga del mismo snapshot (idempotencia: sin duplicados,
    ///           sin doble recalentado y sin doble cobro).
    ///
    /// Lanzamiento en batch:
    ///   Unity.exe -batchmode -quit -projectPath &lt;proyecto&gt;
    ///     -executeMethod VillaDelChef.EditorTools.ServicioE2EPlayModeRunner.RunFromBatch
    /// Informe: Reports/L4_12/LANZ/servicio_e2e_playmode.txt
    /// </summary>
    public static class ServicioE2EPlayModeRunner
    {
        // Claves persistidas entre sesiones de PlayMode (UnityEditor.SessionState).
        private const string SnapshotKey = "VDC.Service.Snapshot";
        private const string ExpectedPrefix = "VDC.Service.E2E.";
        private const string ExpCoinsKey = ExpectedPrefix + "Coins";
        private const string ExpCounterKey = ExpectedPrefix + "CounterDishes";
        private const string ExpReheatKey = ExpectedPrefix + "CounterReheat";
        private const string ExpRecipeKey = ExpectedPrefix + "Recipe";
        private const string ExpWaitingKey = ExpectedPrefix + "WaitingDiners";
        private const string ExpDirtyXKey = ExpectedPrefix + "DirtyX";
        private const string ExpDirtyYKey = ExpectedPrefix + "DirtyY";
        private const string ExpDirtySlotsKey = ExpectedPrefix + "DirtySlots";

        private static CustomerController watchedCustomer;
        private static bool watchedPaid;
        private static bool watchedSatisfied;
        private static WorkerController helper;
        private static readonly List<int> earnedAmounts = new List<int>();
        private static readonly List<CoinSource> earnedSources = new List<CoinSource>();
        private static readonly List<object> leftCustomers = new List<object>();
        // Eventos de servicio observados durante la entrega de un grupo: el plato
        // puede ir a un miembro distinto del previsto y su pago debe registrarse
        // aunque el runner todavía no lo estuviera observando.
        private static readonly List<object> partyServedCustomers = new List<object>();
        private static readonly List<bool> partyServedSatisfaction = new List<bool>();
        private static bool partyWatchActive;
        private static readonly List<CustomerController> patienceProtected = new List<CustomerController>();
        private static bool patienceWatchdogHooked;

        [MenuItem("Tools/Villa del Chef/QA/Servicio E2E (PlayMode)")]
        public static void RunFromBatch() => Launch(true);

        internal static void Unsubscribe()
        {
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnCustomerLeft -= HandleCustomerLeft;
            EconomyManager.OnCoinsEarned -= HandleCoinsEarned;
            partyWatchActive = false;
            watchedCustomer = null;
            helper = null;
            ClearPatienceProtection();
        }

        internal static string Status()
        {
            string customer = "sin cliente";
            if (watchedCustomer != null && watchedCustomer.gameObject.activeInHierarchy)
            {
                customer = "cliente=" + watchedCustomer.currentState;
            }
            return "fase=" + Phase + ", " + customer + ", pagoObservado=" + watchedPaid;
        }

        private static void Subscribe()
        {
            Unsubscribe();
            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnCustomerLeft += HandleCustomerLeft;
            EconomyManager.OnCoinsEarned += HandleCoinsEarned;
        }

        private static void HandleCustomerServed(object customer, bool satisfied)
        {
            if (partyWatchActive)
            {
                partyServedCustomers.Add(customer);
                partyServedSatisfaction.Add(satisfied);
            }
            if (!ReferenceEquals(customer, watchedCustomer)) return;
            watchedPaid = true;
            watchedSatisfied = satisfied;
        }

        private static void HandleCustomerLeft(object customer)
        {
            leftCustomers.Add(customer);
        }

        private static void HandleCoinsEarned(int amount, CoinSource source)
        {
            earnedAmounts.Add(amount);
            earnedSources.Add(source);
        }

        // =====================================================================
        // Entrada
        // =====================================================================

        internal static IEnumerator Run()
        {
            return RunNested(RunRoot());
        }

        /// <summary>
        /// Ejecuta iteradores anidados. A diferencia de las corrutinas de Unity, el lote
        /// llama MoveNext sobre el iterador raíz y no interpreta un IEnumerator devuelto
        /// por yield, así que se apila explícitamente.
        /// </summary>
        private static IEnumerator RunNested(IEnumerator root)
        {
            var stack = new Stack<IEnumerator>();
            stack.Push(root);
            while (stack.Count > 0)
            {
                IEnumerator top = stack.Peek();
                if (!top.MoveNext())
                {
                    stack.Pop();
                    continue;
                }
                if (top.Current is IEnumerator nested)
                {
                    stack.Push(nested);
                    continue;
                }
                yield return top.Current;
            }
        }

        private static IEnumerator RunRoot()
        {
            int firstFrame = Time.frameCount;
            while (Time.frameCount < firstFrame + 3 || Missing().Any()) yield return null;

            Subscribe();
            PrepareSession();

            switch (Phase)
            {
                case 0:
                    yield return RunPhase0();
                    break;
                case 1:
                    yield return RunPhase1();
                    break;
                default:
                    yield return RunPhase2();
                    break;
            }
        }

        private static void PrepareSession()
        {
            Time.timeScale = 1f;
            Check(SceneManager.GetActiveScene().name == "02_Restaurant", "escena 02_Restaurant activa");

            var tutorial = TutorialManager.Instance;
            if (tutorial != null && tutorial.isTutorialActive) tutorial.SkipTutorial();

            // En las cargas del escenario 5 el restaurante arranca cerrado (política de
            // sesión) y se reabre DESPUÉS de verificar el snapshot restaurado: abrirlo
            // antes dispara un guardado que podría recapturar el estado a medio restaurar.
            var operating = RestaurantOperatingManager.Instance;
            if (Phase == 0 && operating != null && !operating.IsOpen) operating.OpenRestaurant();

            StopAutomaticSpawning();

            var customers = CustomerManager.Instance;
            if (customers != null) customers.maxSimultaneousCustomers = 8;
        }

        private static void EnsureRestaurantOpen()
        {
            var operating = RestaurantOperatingManager.Instance;
            if (operating != null && !operating.IsOpen) operating.OpenRestaurant();
            StopAutomaticSpawning();
        }

        /// <summary>
        /// El runner controla cuándo entra cada comensal; se detiene el bucle automático
        /// de aparición (la lógica del juego no cambia, solo se pausa el spawner).
        /// </summary>
        private static void StopAutomaticSpawning()
        {
            var manager = CustomerManager.Instance;
            if (manager == null) return;
            FieldInfo field = typeof(CustomerManager).GetField("spawnRoutine", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) return;
            if (field.GetValue(manager) is Coroutine routine) manager.StopCoroutine(routine);
            field.SetValue(manager, null);
        }

        // =====================================================================
        // Fases
        // =====================================================================

        private static IEnumerator RunPhase0()
        {
            Begin("Fase 0: partida nueva en memoria");
            Check(SaveManager.InMemoryFirstSession, "sesión en memoria (no toca el guardado real)");
            Check(SaveManager.ExistingInstance != null && SaveManager.ExistingInstance.CurrentSave != null, "partida en memoria disponible");

            yield return Scenario1_FullCustomerCycle();
            yield return Scenario2_DirtyTableBlockAndCleaning();
            yield return Scenario3_PartyService();
            yield return Scenario4_PatienceTimeout();
            yield return Scenario5_PrepareSnapshot();
        }

        private static IEnumerator RunPhase1()
        {
            yield return VerifySnapshotLoad("Esc5 carga 1", true);
            yield return Scenario6_ThreeSimultaneous();
            yield return Scenario7_BuildDuringService();
        }

        private static IEnumerator RunPhase2()
        {
            yield return VerifySnapshotLoad("Esc5 carga 2", false);
        }

        // =====================================================================
        // Escenario 1: ciclo completo de un cliente
        // =====================================================================

        private static IEnumerator Scenario1_FullCustomerCycle()
        {
            Begin("Esc1: ciclo completo de un cliente");
            CustomerController customer = null;
            yield return SpawnSingle(c => customer = c, "Esc1");
            Table table = customer.assignedTable;

            yield return TakeOrder(customer, "Esc1");
            yield return MakePatient(customer);
            RecipeSO recipe = customer.orderedDish;
            Check(recipe != null, "receta del pedido de Esc1");

            yield return CookForCustomer(customer, "Esc1");
            yield return ServeAndWaitPayment(customer, table, "Esc1");
            yield return WaitCustomerGone(customer, "Esc1");

            Begin("Esc1: mesa sucia persistente");
            Check(table != null, "la mesa del servicio sigue existiendo");
            Check(table.needsCleaning && table.tableState == TableState.Dirty, "la mesa queda sucia después del pago");
            Check(DirtySlotCount(table) > 0 || table.HasAnyActiveServingVisuals(), "el plato sucio queda en la mesa");
            Check(!table.HasAvailableChair(), "la mesa sucia no ofrece sillas");

            Begin("Esc1: limpieza del jugador");
            table.Interact();
            Check(!table.needsCleaning && table.tableState == TableState.Available, "limpiada, la mesa vuelve a estar disponible");
            Check(table.HasAvailableChair(), "sillas disponibles tras limpiar");
        }

        // =====================================================================
        // Escenario 2: mesa sucia bloquea, limpia jugador y ayudante (R19)
        // =====================================================================

        private static IEnumerator Scenario2_DirtyTableBlockAndCleaning()
        {
            Begin("Esc2: mesa sucia bloquea clientes");
            Table dirtyTable = AllTables().FirstOrDefault();
            Check(dirtyTable != null, "hay una mesa de servicio");
            dirtyTable.MarkDirty();
            yield return null;
            Check(!dirtyTable.HasAvailableChair(), "la mesa sucia no admite clientes");
            Check(!dirtyTable.CanAccommodateParty(1), "la mesa sucia no admite grupos");
            Check(dirtyTable.BlocksBuilding, "la mesa sucia bloquea construcción");

            // Con todas las demás mesas temporalmente reservadas, la sucia es la única
            // candidata: no debe admitirse ningún cliente nuevo.
            var others = AllTables().Where(t => t != dirtyTable).ToList();
            var previousReserved = new List<bool>();
            foreach (Table other in others)
            {
                previousReserved.Add(other.isReserved);
                other.isReserved = true;
            }
            var manager = CustomerManager.Instance;
            int activeBefore = manager.ActiveCustomerCount;
            manager.SpawnCustomer();
            yield return null;
            Check(manager.ActiveCustomerCount == activeBefore, "la mesa sucia bloquea la admisión de clientes");
            for (int i = 0; i < others.Count; i++)
            {
                if (others[i] != null) others[i].isReserved = previousReserved[i];
            }

            Begin("Esc2: limpieza del jugador");
            dirtyTable.Interact();
            Check(dirtyTable.tableState == TableState.Available && !dirtyTable.needsCleaning, "el jugador limpia la mesa");

            Begin("Esc2: limpieza del ayudante");
            dirtyTable.MarkDirty();
            yield return null;
            SpawnHelper();
            yield return WaitFor(
                () => dirtyTable == null || (!dirtyTable.needsCleaning &&
                                            dirtyTable.tableState != TableState.Dirty &&
                                            dirtyTable.tableState != TableState.Cleaning),
                "el ayudante limpia la mesa",
                75f);
            Check(dirtyTable != null && dirtyTable.tableState == TableState.Available, "la mesa queda disponible tras el ayudante");
            foreach (Table table in AllTables())
            {
                Check(!table.isCleaningReserved && !table.isOrderTakingReserved, "sin reservas huérfanas en " + table.name);
            }

            Begin("Esc2: R19 ReleaseReservations");
            FieldInfo reservedField = typeof(WorkerController).GetField("currentlyReservedTable", BindingFlags.Instance | BindingFlags.NonPublic);
            Check(reservedField != null, "campo de reserva del ayudante localizado");
            Table probe = AllTables().First();
            probe.isCleaningReserved = true;
            probe.isOrderTakingReserved = true;
            reservedField.SetValue(helper, probe);
            helper.ReleaseReservations();
            Check(!probe.isCleaningReserved && !probe.isOrderTakingReserved, "ReleaseReservations limpia ambas reservas de mesa");
            Check(!helper.GetComponent<KitchenActor>().IsBusy, "ReleaseReservations cancela la tarea de cocina");
            DespawnHelper();
        }

        // =====================================================================
        // Escenario 3: grupo de 2 a 4 comensales
        // =====================================================================

        private static IEnumerator Scenario3_PartyService()
        {
            Begin("Esc3: llegada del grupo");
            leftCustomers.Clear();
            var manager = CustomerManager.Instance;
            int before = manager.activeCustomers.Count;
            Check(manager.TrySpawnCustomerParty(2), "grupo de 2 admitido");
            yield return WaitFrames(2);

            CustomerPartyController party = manager.activeCustomers
                .Skip(before)
                .Where(c => c != null && c.partyController != null)
                .Select(c => c.partyController)
                .FirstOrDefault();
            Check(party != null, "controlador del grupo creado");

            yield return WaitFor(() => party == null || party.targetTable != null, "mesa reservada para el grupo", 20f);
            Check(party != null && party.targetTable != null, "el grupo tiene mesa");
            Table table = party.targetTable;
            Check(party.members.Count >= 2, "dos miembros en el grupo");
            // Copia de la lista y del tamaño: CustomerPartyController se destruye unos
            // segundos después de cerrar el servicio, así que leer party.members cuando
            // los comensales ya se fueron podía dar MissingReferenceException.
            int partyMemberCount = party.members.Count;
            var partyMembers = new List<CustomerController>(party.members);

            foreach (CustomerController member in partyMembers)
            {
                CustomerController m = member;
                yield return WaitFor(() => !CustomerAlive(m) || m.currentState == CustomerState.WaitingForOrderTaking, "miembro sentado", 45f);
                Check(CustomerAlive(m), "miembro activo del grupo");
            }

            for (int i = 0; i < partyMembers.Count; i++)
            {
                CustomerController m = partyMembers[i];
                if (!CustomerAlive(m)) continue;
                yield return TakeOrder(m, "Esc3 miembro " + (i + 1));
                yield return MakePatient(m);
            }

            // 1) Cocinar TODOS los platos del grupo antes de servir. El juego arma el
            // servicio por mesa: al pedir la entrega, el plato va al primer comensal
            // cuyo pedido pendiente coincida con un plato listo (no necesariamente el
            // miembro que el runner tiene en la mano).
            for (int i = 0; i < partyMembers.Count; i++)
            {
                CustomerController m = partyMembers[i];
                if (!CustomerAlive(m)) continue;
                yield return CookForCustomer(m, "Esc3 miembro " + (i + 1));
            }

            // 2) Servir un plato por miembro. Cada comensal empieza a comer al recibir
            // el suyo (ReceiveDish -> Eating); no espera a que todo el grupo esté
            // servido. Se audita al receptor real de cada entrega para no depender
            // del orden en que la mesa reparte los platos.
            var auditedMembers = new List<CustomerController>();
            for (int i = 0; i < partyMemberCount; i++)
            {
                yield return ServePartyDishAndWaitPayment(partyMembers, auditedMembers, table, "Esc3 servicio " + (i + 1));
            }
            Check(partyMembers.All(m => !CustomerAlive(m) || ContainsReference(auditedMembers, m)),
                "todos los miembros vivos del grupo fueron servidos y auditados");

            Begin("Esc3: cierre del grupo");
            yield return WaitFor(() => table == null || table.needsCleaning, "la mesa queda sucia al terminar el grupo", 30f);
            Check(table != null && table.needsCleaning, "mesa sucia tras el grupo");
            Check(DirtySlotCount(table) >= partyMemberCount, "un plato sucio por comensal del grupo");

            foreach (CustomerController member in partyMembers)
            {
                CustomerController m = member;
                yield return WaitFor(() => !CustomerAlive(m), "miembro retirado", 60f);
                Check(HasLeft(m), "el miembro publicó su salida");
            }
            ClearPatienceProtection();
        }

        // =====================================================================
        // Escenario 4: paciencia agotada
        // =====================================================================

        private static IEnumerator Scenario4_PatienceTimeout()
        {
            Begin("Esc4: cliente impaciente");
            CustomerController customer = null;
            yield return SpawnSingle(c => customer = c, "Esc4");
            Table table = customer.assignedTable;
            yield return TakeOrder(customer, "Esc4");
            Check(customer.orderedDish != null, "receta del impaciente");
            yield return CookForCustomer(customer, "Esc4");
            // CookForCustomer pudo reasignar la receta si no era preparable.
            RecipeSO recipe = customer.orderedDish;
            Check(recipe != null, "receta final del impaciente");

            int coinsBefore = EconomyManager.Instance.Coins;
            int storedBefore = CountStoredForRecipe(recipe);
            watchedCustomer = customer;
            watchedPaid = false;
            watchedSatisfied = true;

            Begin("Esc4: abandono por paciencia");
            customer.currentPatience = 0.01f;
            yield return WaitFor(() => watchedPaid, "evento de servicio del impaciente", 15f);
            Check(!watchedSatisfied, "el impaciente no cuenta como atendido");
            Check(EconomyManager.Instance.Coins == coinsBefore, "el impaciente no paga");

            yield return WaitCustomerGone(customer, "Esc4");

            Begin("Esc4: mesa liberada");
            Check(table != null && !table.needsCleaning && table.tableState == TableState.Available, "la mesa se libera limpia");
            Check(table.HasAvailableChair(), "la mesa vuelve a admitir clientes");

            Begin("Esc4: plato no huérfano");
            bool onCounter = DeliveryCounter.Instance != null && DeliveryCounter.Instance.FindMatchingDish(recipe) != null;
            Check(onCounter || CountStoredForRecipe(recipe) > storedBefore, "el plato cocinado sigue disponible para otra orden");
        }

        // =====================================================================
        // Escenario 5: guardar/cargar a mitad de servicio
        // =====================================================================

        private static IEnumerator Scenario5_PrepareSnapshot()
        {
            Begin("Esc5: preparación del guardado a mitad de servicio");
            SaveManager save = SaveManager.ExistingInstance;
            Check(save != null && save.CurrentSave != null, "partida en memoria disponible");

            CustomerController waiting = null;
            yield return SpawnSingle(c => waiting = c, "Esc5");
            yield return TakeOrder(waiting, "Esc5");
            yield return MakePatient(waiting);
            Check(waiting.orderedDish != null, "receta del cliente en espera");

            yield return CookForCustomer(waiting, "Esc5");
            // CookForCustomer pudo reasignar la receta si no era preparable.
            RecipeSO recipe = waiting.orderedDish;
            Check(recipe != null, "receta final del cliente en espera");
            DishInstance counterDish = DeliveryCounter.Instance.FindMatchingDish(recipe);
            Check(counterDish != null, "plato en el mostrador antes de guardar");

            Table dirtyTable = AllTables().FirstOrDefault(t => t.needsCleaning && t.HasAnyActiveServingVisuals());
            Check(dirtyTable != null, "mesa sucia con plato para el guardado");

            Begin("Esc5: guardar");
            yield return WaitFor(() => CustomerManager.Instance.ActiveCustomerCount == 1, "solo el cliente en espera queda activo", 60f);
            Check(save.SaveGame(), "partida guardada en memoria");

            int dirtySlots = DirtySlotCount(dirtyTable);
            Check(dirtySlots > 0, "la mesa sucia conserva platos antes de guardar");

            SessionState.SetString(SnapshotKey, JsonUtility.ToJson(save.CurrentSave));
            SessionState.SetInt(ExpCoinsKey, EconomyManager.Instance.Coins);
            SessionState.SetInt(ExpCounterKey, DeliveryCounter.Instance.readyDishes.Count);
            SessionState.SetInt(ExpReheatKey, counterDish.reheatCount);
            SessionState.SetString(ExpRecipeKey, recipe.recipeID);
            SessionState.SetInt(ExpWaitingKey, 1);
            SessionState.SetInt(ExpDirtyXKey, dirtyTable.gridPosition.x);
            SessionState.SetInt(ExpDirtyYKey, dirtyTable.gridPosition.y);
            SessionState.SetInt(ExpDirtySlotsKey, dirtySlots);
            Check(SessionState.GetString(SnapshotKey, "").Length > 0, "snapshot escrito para la siguiente fase");
        }

        private static IEnumerator VerifySnapshotLoad(string label, bool serveRestored)
        {
            Begin(label + ": dinero");
            Check(SaveManager.ExistingInstance != null && SaveManager.ExistingInstance.CurrentSave != null, "partida cargada desde el snapshot");
            int expectedCoins = SessionState.GetInt(ExpCoinsKey, -1);
            Check(expectedCoins >= 0, "expectativas del snapshot presentes");
            Check(EconomyManager.Instance.Coins == expectedCoins, "saldo restaurado sin cobro doble");

            Begin(label + ": mostrador");
            string recipeID = SessionState.GetString(ExpRecipeKey, "");
            Check(!string.IsNullOrEmpty(recipeID), "receta esperada registrada");
            var counter = DeliveryCounter.Instance;
            Check(counter != null, "mostrador disponible");
            yield return WaitFor(() => counter.readyDishes.Any(d => d != null && d.recipeData != null && d.recipeData.recipeID == recipeID),
                "plato restaurado en el mostrador", 10f);
            int ofRecipe = counter.readyDishes.Count(d => d != null && d.recipeData != null && d.recipeData.recipeID == recipeID);
            Check(ofRecipe == 1, "un único plato de la receta en el mostrador (sin duplicados)");
            DishInstance restoredDish = counter.readyDishes.FirstOrDefault(d => d != null && d.recipeData != null && d.recipeData.recipeID == recipeID);
            Check(restoredDish != null && restoredDish.reheatCount == SessionState.GetInt(ExpReheatKey, -1), "el plato no se recalentó al cargar");
            Check(counter.readyDishes.Count == SessionState.GetInt(ExpCounterKey, -1), "cantidad total de platos del mostrador conservada");

            Begin(label + ": cliente en espera");
            yield return WaitFor(() => CustomerManager.Instance.activeCustomers
                    .Any(c => c != null && c.currentState == CustomerState.WaitingForFood),
                "cliente en espera restaurado", 15f);
            CustomerController waiting = CustomerManager.Instance.activeCustomers
                .FirstOrDefault(c => c != null && c.currentState == CustomerState.WaitingForFood);
            Check(waiting != null, "cliente sentado esperando su plato restaurado");
            Check(waiting.orderedDish != null && waiting.orderedDish.recipeID == recipeID, "el cliente espera la misma receta");
            var restoredTable = waiting.assignedTable;
            Check(restoredTable != null && restoredTable.pendingDinerOrders.Count == 1 &&
                  KitchenActor.TryFindReadyOrder(restoredTable, counter, out var order, out var ready) &&
                  order.customer == waiting && ready == restoredDish,
                  "comanda única del cliente vinculada al plato restaurado");
            int activeNow = CustomerManager.Instance.activeCustomers.Count(c => c != null);
            Check(activeNow == SessionState.GetInt(ExpWaitingKey, -1), "sin clientes duplicados tras la carga");

            Begin(label + ": mesa sucia");
            Table dirty = FindTableAt(SessionState.GetInt(ExpDirtyXKey, -999), SessionState.GetInt(ExpDirtyYKey, -999));
            Check(dirty != null, "mesa sucia restaurada en su posición");
            Check(dirty != restoredTable, "la mesa sucia es distinta de la mesa con pedido");
            Check(dirty.needsCleaning && dirty.tableState == TableState.Dirty, "la mesa sigue sucia tras cargar");
            Check(DirtySlotCount(dirty) == SessionState.GetInt(ExpDirtySlotsKey, -1), "platos sucios conservados sin duplicar");

            if (!serveRestored) yield break;

            Begin(label + ": limpieza de la mesa restaurada");
            dirty.Interact();
            Check(dirty.tableState == TableState.Available && !dirty.needsCleaning, "mesa limpia tras interactuar");

            Begin(label + ": servir al cliente restaurado");
            yield return ServeAndWaitPayment(waiting, waiting.assignedTable, label);
            yield return WaitCustomerGone(waiting, label);
            Check(restoredTable.needsCleaning && restoredTable.tableState == TableState.Dirty &&
                  DirtySlotCount(restoredTable) == 1, "tras el pago queda un solo plato sucio");
            Check(counter.readyDishes.Count == SessionState.GetInt(ExpCounterKey, -1) - 1,
                  "el mostrador descontó solo el plato servido");
            CleanAllTables();
        }

        // =====================================================================
        // Escenario 6: varios clientes a la vez
        // =====================================================================

        private static IEnumerator Scenario6_ThreeSimultaneous()
        {
            Begin("Esc6: tres clientes simultáneos");
            EnsureRestaurantOpen();
            CleanAllTables();
            var trio = new List<CustomerController>();
            var usedTables = new List<Table>();
            for (int i = 0; i < 3; i++)
            {
                CustomerController spawned = null;
                yield return SpawnSingle(c => spawned = c, "Esc6 cliente " + (i + 1), usedTables);
                Check(spawned != null && spawned.assignedTable != null, "cliente " + (i + 1) + " sentado");
                Check(!usedTables.Contains(spawned.assignedTable), "mesa única para el cliente " + (i + 1));
                usedTables.Add(spawned.assignedTable);
                trio.Add(spawned);
            }

            for (int i = 0; i < trio.Count; i++)
            {
                CustomerController m = trio[i];
                yield return TakeOrder(m, "Esc6 cliente " + (i + 1));
                // MakePatient espera a que OrderAndEatRoutine termine de recalcular
                // la paciencia al entrar en WaitingForFood (ver MakePatient).
                yield return MakePatient(m);
            }

            for (int i = 0; i < trio.Count; i++)
            {
                CustomerController m = trio[i];
                // Reaplica margen: los clientes siguientes siguen esperando mientras
                // se cocina/entrega/cobra a los anteriores (servicio secuencial).
                yield return MakePatient(m);
                Check(m != null && m.orderedDish != null, "pedido vigente del cliente " + (i + 1) + " | " + DescribeCustomer(m, m != null ? m.assignedTable : null));
                yield return CookForCustomer(m, "Esc6 cliente " + (i + 1));
                yield return ServeAndWaitPayment(m, m.assignedTable, "Esc6 cliente " + (i + 1));
                // personalDish se consume en el pago (antes del evento): se lee con el
                // cliente aún vivo y se tolera que ya se haya retirado.
                Check(!CustomerAlive(m) || m.personalDish == null, "plato consumido del cliente " + (i + 1));
            }

            foreach (CustomerController m in trio)
            {
                CustomerController customer = m;
                yield return WaitCustomerGone(customer, "Esc6");
            }
            ClearPatienceProtection();
            CleanAllTables();
        }

        // =====================================================================
        // Escenario 7: construcción durante el servicio
        // =====================================================================

        private static IEnumerator Scenario7_BuildDuringService()
        {
            Begin("Esc7: construcción durante el servicio");
            EnsureRestaurantOpen();
            CustomerController customer = null;
            yield return SpawnSingle(c => customer = c, "Esc7");
            Table table = customer.assignedTable;
            var build = BuildManager.Instance;
            Check(build != null, "BuildManager disponible");
            Check(table.playerMovable, "la mesa es movible por el jugador");

            Begin("Esc7: vender mesa ocupada");
            int coinsBefore = EconomyManager.Instance.Coins;
            build.SellObject(table);
            yield return null;
            Check(table != null && table.gameObject.activeInHierarchy, "la mesa ocupada no se vendió");
            Check(EconomyManager.Instance.Coins == coinsBefore, "sin reembolso por una mesa ocupada");
            Check(customer != null && customer.assignedTable == table, "el cliente conserva su mesa");

            Begin("Esc7: mover mesa ocupada");
            build.StartMovingObject(table);
            yield return null;
            Check(table.gameObject.activeInHierarchy && table.gameObject.activeSelf, "la mesa no entró en movimiento");
            Check(!build.isBuildMode, "no se activó el modo construcción");

            yield return TakeOrder(customer, "Esc7");
            yield return MakePatient(customer);
            yield return CookForCustomer(customer, "Esc7");
            yield return ServeAndWaitPayment(customer, table, "Esc7");
            yield return WaitCustomerGone(customer, "Esc7");

            Begin("Esc7: vender mesa con plato sucio");
            Check(table.needsCleaning, "mesa con plato sucio");
            coinsBefore = EconomyManager.Instance.Coins;
            build.SellObject(table);
            yield return null;
            Check(table != null && table.gameObject.activeInHierarchy, "la mesa sucia no se vendió");
            Check(EconomyManager.Instance.Coins == coinsBefore, "sin reembolso por una mesa sucia");
            table.Interact();
            Check(table.tableState == TableState.Available, "mesa lista tras limpiar");
        }

        // =====================================================================
        // Servicio compartido
        // =====================================================================

        private static IEnumerator SpawnSingle(Action<CustomerController> result, string stage, List<Table> excludedTables = null)
        {
            Begin(stage + ": llegada");
            var manager = CustomerManager.Instance;
            Check(manager != null, "CustomerManager disponible");

            // Bloquea temporalmente las mesas ya usadas por otros comensales para que
            // este cliente ocupe una mesa distinta (se restaura al asignarse la silla).
            var blocked = new List<Table>();
            if (excludedTables != null && excludedTables.Count > 0)
            {
                foreach (Table candidate in AllTables())
                {
                    if (candidate == null || !excludedTables.Contains(candidate) || candidate.isReserved) continue;
                    blocked.Add(candidate);
                    candidate.isReserved = true;
                }
            }

            int before = manager.activeCustomers.Count;
            manager.SpawnCustomer();
            yield return WaitFor(() => manager.activeCustomers.Count > before, "aparición del cliente", 10f);
            CustomerController customer = manager.activeCustomers[manager.activeCustomers.Count - 1];

            yield return WaitFor(() => !CustomerAlive(customer) || customer.assignedTable != null, "asignación de mesa al cliente", 15f);
            foreach (Table blockedTable in blocked)
            {
                if (blockedTable != null) blockedTable.isReserved = false;
            }

            if (result != null) result(customer);
            Check(CustomerAlive(customer), "cliente activo en escena");
            yield return WaitFor(() => !CustomerAlive(customer) || customer.currentState == CustomerState.WaitingForOrderTaking, "cliente sentado esperando comanda", 45f);
            Check(CustomerAlive(customer) && customer.assignedTable != null, "cliente sentado con mesa");
        }

        private static IEnumerator TakeOrder(CustomerController customer, string stage)
        {
            Begin(stage + ": comanda");
            if (CustomerAlive(customer) && customer.currentState == CustomerState.WaitingForOrderTaking)
            {
                Check(customer.ConfirmOrderTaken(null), "comanda tomada por el jugador");
            }
            yield return WaitFor(() => !CustomerAlive(customer) || customer.currentState == CustomerState.WaitingForFood, "pedido en espera de comida", 15f);
            Check(CustomerAlive(customer) && customer.orderedDish != null, "receta pedida registrada");
        }

        /// <summary>
        /// Asegura ingredientes y una estación capaz de cocinar el pedido. Si el azar
        /// eligió una receta no preparable con la cocina/insumos actuales, se reasigna
        /// a otra receta del menú que sí lo sea (el objetivo del E2E es el servicio).
        /// </summary>
        private static IEnumerator CookForCustomer(CustomerController customer, string stage)
        {
            Begin(stage + ": cocina");
            Check(CustomerAlive(customer) && customer.orderedDish != null, "cliente y receta vigentes");
            RecipeSO recipe = customer.orderedDish;
            EnsureIngredients(recipe);

            CookingStation station = FindStationFor(recipe);
            if (station == null)
            {
                RecipeSO replacement = FindCookableReplacement(recipe);
                Check(replacement != null, "hay una receta alternativa preparable");
                if (replacement != null)
                {
                    customer.orderedDish = replacement;
                    customer.RegisterTableLeadDish(replacement);
                    if (customer.assignedTable != null) customer.assignedTable.RegisterDinerOrder(customer, replacement);
                    recipe = replacement;
                    EnsureIngredients(recipe);
                    station = FindStationFor(recipe);
                }
            }

            yield return CookRecipe(recipe, station, stage);
        }

        private static IEnumerator CookRecipe(RecipeSO recipe, CookingStation station, string stage)
        {
            Check(recipe != null, "receta válida");
            Check(station != null, "estación de cocina disponible para " + recipe.recipeID);

            KitchenActor actor = KitchenActor.DefaultActor;
            Check(actor != null, "chef disponible");
            yield return WaitFor(() => actor != null && !actor.IsBusy, "chef libre antes de cocinar", 30f);

            Begin(stage + ": preparación");
            Check(actor.RequestCook(station, recipe), "cocción iniciada para " + recipe.recipeID);

            float prepStarted = Time.realtimeSinceStartup;
            while (station != null && station.currentState == StationState.Preparing)
            {
                Guard(prepStarted, 60f, "preparación de " + recipe.recipeID);
                if (station.IsPreparingAtStation) station.AdvancePreparation(station.PreparationStep);
                yield return null;
            }

            Begin(stage + ": cocción");
            float cookStarted = Time.realtimeSinceStartup;
            while (station != null && station.currentState == StationState.Cooking)
            {
                Guard(cookStarted, 60f, "cocción de " + recipe.recipeID);
                yield return null;
            }
            Check(station != null && station.currentState == StationState.DishReady, "plato listo en la estación");

            Begin(stage + ": retiro al mostrador");
            yield return WaitFor(() => actor != null && !actor.IsBusy, "chef libre para retirar", 20f);
            Check(actor.RequestCollect(station), "retiro del plato aceptado");
            yield return WaitFor(() => actor == null || !actor.IsBusy, "retiro completado", 45f);
            Check(DeliveryCounter.Instance != null && DeliveryCounter.Instance.FindMatchingDish(recipe) != null, "plato en el mostrador");
        }

        private static IEnumerator ServeAndWaitPayment(CustomerController customer, Table table, string stage)
        {
            Begin(stage + ": entrega");
            Check(customer != null && table != null,
                "cliente y mesa presentes | " + DescribeCustomer(customer, table));
            KitchenActor actor = KitchenActor.DefaultActor;
            yield return WaitFor(() => actor != null && !actor.IsBusy, "chef libre para servir", 20f);

            watchedCustomer = customer;
            watchedPaid = false;
            watchedSatisfied = false;
            ClearEarned();
            int coinsBefore = EconomyManager.Instance.Coins;
            int incomeBefore = DayStatsTracker.Income;
            int tipsBefore = DayStatsTracker.Tips;
            int servedBefore = DayStatsTracker.CustomersServed;
            int expectedSale = ExpectedSale(customer);

            Check(actor.RequestServeTable(table), "entrega solicitada a la mesa");
            yield return WaitFor(() => actor == null || !actor.IsBusy, "entrega completada", 60f);
            // ReceiveDish cambia el estado antes de FinishTask. Un chef libre también
            // puede haber abortado la ruta y conservar el plato.
            if (actor == null || actor.CarriedDish != null || (CustomerAlive(customer) && !watchedPaid &&
                customer.currentState != CustomerState.Eating && customer.currentState != CustomerState.Paying))
                throw new InvalidOperationException($"Entrega incompleta. Mesa={table.gridPosition}, " +
                    $"chef={(actor != null ? actor.transform.position.ToString() : "ausente")}, " +
                    $"plato={(actor != null && actor.CarriedDish != null ? actor.CarriedDish.name : "ninguno")}, " +
                    $"cliente={(CustomerAlive(customer) ? customer.currentState.ToString() : "ausente")}");
            Check(CustomerAlive(customer), "el cliente recibió el plato");

            yield return AuditDeliveryAndPayment(customer, table, stage,
                coinsBefore, incomeBefore, tipsBefore, servedBefore, expectedSale);
        }

        /// <summary>
        /// Precio esperado de la venta. Se calcula ANTES del pago: RecordSuccessfulServing
        /// puede subir la maestría justo después de acreditar las monedas y cambiaría el
        /// multiplicador.
        /// </summary>
        private static int ExpectedSale(CustomerController customer)
        {
            if (customer == null || customer.orderedDish == null) return 0;
            int expectedSale = customer.orderedDish.sellPrice;
            if (RecipeMasteryManager.Instance != null)
            {
                expectedSale += Mathf.RoundToInt(customer.orderedDish.sellPrice *
                    RecipeMasteryManager.Instance.GetCoinBonusMultiplier(customer.orderedDish.recipeID));
            }
            return expectedSale;
        }

        /// <summary>
        /// Captura la comanda servida y el plato entregado (antes de que el pago los
        /// consuma), espera el evento de pago y audita monedas, propinas y estadísticas.
        /// </summary>
        private static IEnumerator AuditDeliveryAndPayment(
            CustomerController customer,
            Table table,
            string stage,
            int coinsBefore,
            int incomeBefore,
            int tipsBefore,
            int servedBefore,
            int expectedSale)
        {
            // La comanda y su plato entregado se capturan AQUÍ, antes del pago: al
            // terminar de comer, MarkSlotEaten consume el DishInstance (Unity lo
            // destruye) y tras el pago el cliente se retira. Leer la mesa o el plato
            // después del pago medía estado ya muerto.
            Begin(stage + ": entrega con receta");
            Table.DinerOrderInfo servedOrder = table.pendingDinerOrders
                .FirstOrDefault(o => o != null && o.customer == customer && o.isServed);
            Check(servedOrder != null, "la comanda servida sigue registrada en la mesa");
            string orderedRecipeID = servedOrder.recipe != null
                ? servedOrder.recipe.recipeID
                : (customer.orderedDish != null ? customer.orderedDish.recipeID : null);
            DishInstance deliveredDish = servedOrder.deliveredDish;
            string deliveredRecipeID = deliveredDish != null && deliveredDish.recipeData != null
                ? deliveredDish.recipeData.recipeID
                : null;
            Check(orderedRecipeID != null && deliveredDish != null && deliveredRecipeID == orderedRecipeID,
                "la comanda del cliente se sirvió con su receta");

            Begin(stage + ": pago");
            yield return WaitFor(() => watchedPaid, "evento de pago del cliente", 30f);
            Check(watchedSatisfied, "servicio pagado marcado como satisfecho");

            int coinDelta = EconomyManager.Instance.Coins - coinsBefore;
            int venta = SumEarned(CoinSource.Venta);
            int propina = SumEarned(CoinSource.Propina);
            int eventsTotal = SumAllEarned();

            Check(venta == expectedSale, "venta con CoinSource.Venta " + venta + " == precio " + expectedSale);
            Check(coinDelta == eventsTotal, "monedas acreditadas " + coinDelta + " == desglose " + eventsTotal);
            Check(DayStatsTracker.Income - incomeBefore == venta, "DayStatsTracker suma la venta");
            Check(DayStatsTracker.Tips - tipsBefore == propina, "DayStatsTracker suma la propina");
            Check(DayStatsTracker.CustomersServed - servedBefore == 1, "DayStatsTracker cuenta 1 comensal");

            // Verificación sobre la captura previa al pago: DinerOrderInfo es un
            // objeto C# normal y los IDs capturados siguen siendo válidos aunque la
            // mesa ya haya retirado la orden o el plato haya sido consumido.
            Check(servedOrder.isServed && deliveredRecipeID != null && deliveredRecipeID == orderedRecipeID,
                "la comanda pagada corresponde a la receta servida");
        }

        /// <summary>
        /// Sirve el siguiente plato del mostrador a la mesa del grupo. El juego entrega
        /// el plato al primer comensal cuyo pedido pendiente coincide con un plato listo,
        /// que puede no ser el miembro previsto (el grupo armoniza sus pedidos y dos
        /// comensales pueden pedir el mismo plato). Por eso se identifica al receptor
        /// real y se audita su pago, en vez de suponer que fue el miembro iterado.
        /// </summary>
        private static IEnumerator ServePartyDishAndWaitPayment(
            List<CustomerController> partyMembers,
            List<CustomerController> alreadyAudited,
            Table table,
            string stage)
        {
            Begin(stage + ": entrega");
            Check(table != null, "mesa del grupo presente");
            KitchenActor actor = KitchenActor.DefaultActor;
            yield return WaitFor(() => actor != null && !actor.IsBusy, "chef libre para servir", 20f);

            partyWatchActive = true;
            partyServedCustomers.Clear();
            partyServedSatisfaction.Clear();
            watchedCustomer = null;
            watchedPaid = false;
            watchedSatisfied = false;
            ClearEarned();
            int coinsBefore = EconomyManager.Instance.Coins;
            int incomeBefore = DayStatsTracker.Income;
            int tipsBefore = DayStatsTracker.Tips;
            int servedBefore = DayStatsTracker.CustomersServed;

            Check(actor.RequestServeTable(table), "entrega solicitada a la mesa del grupo");
            yield return WaitFor(() => actor == null || !actor.IsBusy, "entrega completada", 60f);

            // El receptor real es el miembro que salió de WaitingForFood, no
            // necesariamente el primero de la lista del grupo.
            // Intermitencia observada (servicio6): el comensal pudo pasar de Eating a
            // Paying/Leaving antes del sondeo, o la entrega pudo no asignarse. Se acepta
            // también la evidencia por evento de pago y se diagnóstica el estado completo.
            CustomerController receiver = null;
            float receiverWaitStart = Time.realtimeSinceStartup;
            while (receiver == null)
            {
                receiver = FindPartyReceiver(partyMembers, alreadyAudited);
                if (receiver != null) break;
                if (Time.realtimeSinceStartup - receiverWaitStart > 20f)
                {
                    throw new TimeoutException("Timeout esperando: receptor del plato servido | " +
                        BuildPartyDeliveryDiagnostics(partyMembers, alreadyAudited, table, actor));
                }
                yield return null;
            }

            alreadyAudited.Add(receiver);
            watchedCustomer = receiver;
            watchedPaid = false;
            watchedSatisfied = false;
            if (TryGetPartyServed(receiver, out bool alreadySatisfied))
            {
                // El evento pudo llegar mientras se identificaba al receptor.
                watchedPaid = true;
                watchedSatisfied = alreadySatisfied;
            }
            Check(CustomerAlive(receiver) && receiver.orderedDish != null, "el receptor del plato sigue activo");
            int expectedSale = ExpectedSale(receiver);

            yield return AuditDeliveryAndPayment(receiver, table, stage,
                coinsBefore, incomeBefore, tipsBefore, servedBefore, expectedSale);
            partyWatchActive = false;
        }

        private static bool ContainsReference<T>(List<T> list, T item) where T : class
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (ReferenceEquals(list[i], item)) return true;
            }
            return false;
        }

        private static bool TryGetPartyServed(object customer, out bool satisfied)
        {
            // Desde el final: el último evento del comensal es el definitivo
            // (pago verdadero o abandono por paciencia).
            for (int i = partyServedCustomers.Count - 1; i >= 0; i--)
            {
                if (!ReferenceEquals(partyServedCustomers[i], customer)) continue;
                satisfied = partyServedSatisfaction[i];
                return true;
            }
            satisfied = false;
            return false;
        }

        private static CustomerController FindPartyReceiver(List<CustomerController> partyMembers, List<CustomerController> alreadyAudited)
        {
            // 1) Estado observable directo: comiendo o pagando.
            foreach (CustomerController member in partyMembers)
            {
                if (!CustomerAlive(member) || ContainsReference(alreadyAudited, member)) continue;
                if (member.currentState == CustomerState.Eating || member.currentState == CustomerState.Paying)
                    return member;
            }

            // 2) Evidencia por evento de servicio: cubre la carrera en la que el cliente
            //    pasó de Eating a Paying/Leaving antes de que el sondeo lo observara.
            foreach (CustomerController member in partyMembers)
            {
                if (!CustomerAlive(member) || ContainsReference(alreadyAudited, member)) continue;
                if (TryGetPartyServed(member, out _)) return member;
            }

            // 3) Estado terminal con comanda servida en mesa (defensa ante pérdida de evento).
            foreach (CustomerController member in partyMembers)
            {
                if (!CustomerAlive(member) || ContainsReference(alreadyAudited, member)) continue;
                if (member.currentState != CustomerState.Leaving) continue;
                Table assigned = member.assignedTable;
                if (assigned == null || assigned.pendingDinerOrders == null) continue;
                for (int i = 0; i < assigned.pendingDinerOrders.Count; i++)
                {
                    Table.DinerOrderInfo order = assigned.pendingDinerOrders[i];
                    if (order != null && ReferenceEquals(order.customer, member) && order.isServed)
                        return member;
                }
            }

            return null;
        }

        private static string BuildPartyDeliveryDiagnostics(
            List<CustomerController> partyMembers,
            List<CustomerController> alreadyAudited,
            Table table,
            KitchenActor actor)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("mesa=").Append(table != null ? table.name : "null");
            if (table != null)
            {
                int pending = table.pendingDinerOrders != null ? table.pendingDinerOrders.Count : -1;
                sb.Append(", pedidos=").Append(pending);
                if (table.pendingDinerOrders != null)
                {
                    for (int i = 0; i < table.pendingDinerOrders.Count; i++)
                    {
                        Table.DinerOrderInfo o = table.pendingDinerOrders[i];
                        if (o == null) { sb.Append(" [").Append(i).Append(":null]"); continue; }
                        string recipe = o.recipe != null ? o.recipe.recipeID : "null";
                        string cust = o.customer != null ? o.customer.name : "null";
                        string custState = "n/a";
                        if (o.customer != null)
                        {
                            try { custState = o.customer.currentState.ToString(); } catch { custState = "?"; }
                        }
                        sb.Append(" [").Append(i).Append(":cust=").Append(cust)
                          .Append(",estado=").Append(custState)
                          .Append(",receta=").Append(recipe)
                          .Append(",servido=").Append(o.isServed)
                          .Append(",reservada=").Append(o.isDeliveryReserved)
                          .Append(",dish=").Append(o.deliveredDish != null ? o.deliveredDish.name : "null")
                          .Append("]");
                    }
                }
            }

            sb.Append(" | chef=").Append(actor != null ? actor.name : "null");
            sb.Append(", chefBusy=").Append(actor != null && actor.IsBusy);
            sb.Append(", chefPlato=").Append(actor != null && actor.CarriedDish != null ? actor.CarriedDish.name : "ninguno");

            var counter = DeliveryCounter.Instance;
            if (counter != null && counter.readyDishes != null)
            {
                sb.Append(" | mostrador=");
                for (int i = 0; i < counter.readyDishes.Count; i++)
                {
                    DishInstance d = counter.readyDishes[i];
                    string rid = d != null && d.recipeData != null ? d.recipeData.recipeID : "null";
                    sb.Append("[").Append(rid).Append(d != null && d.isReserved ? ",reservado" : "").Append("]");
                }
                if (counter.readyDishes.Count == 0) sb.Append("(vacío)");
            }

            sb.Append(" | miembros=");
            for (int i = 0; i < partyMembers.Count; i++)
            {
                CustomerController m = partyMembers[i];
                bool audited = ContainsReference(alreadyAudited, m);
                bool servedEvt = TryGetPartyServed(m, out bool sat);
                sb.Append("[#").Append(i)
                  .Append(" ").Append(m != null ? m.name : "null")
                  .Append(", auditado=").Append(audited)
                  .Append(", eventoServido=").Append(servedEvt).Append(servedEvt ? (sat ? "(sat)" : "(no-sat)") : "")
                  .Append(", ").Append(DescribeCustomer(m, table))
                  .Append("]");
            }
            return sb.ToString();
        }

        private static IEnumerator WaitCustomerGone(CustomerController customer, string stage, float seconds = 60f)
        {
            Begin(stage + ": salida");
            yield return WaitFor(() => !CustomerAlive(customer), "el cliente se retira", seconds);
        }

        // =====================================================================
        // Utilidades
        // =====================================================================

        private static IEnumerator WaitFor(Func<bool> condition, string what, float timeoutSeconds)
        {
            float started = Time.realtimeSinceStartup;
            while (!condition())
            {
                if (Time.realtimeSinceStartup - started > timeoutSeconds)
                {
                    throw new TimeoutException("Timeout esperando: " + what);
                }
                yield return null;
            }
        }

        private static IEnumerator WaitFrames(int frames)
        {
            int target = Time.frameCount + frames;
            while (Time.frameCount < target) yield return null;
        }

        private static void Guard(float startedAt, float seconds, string what)
        {
            if (Time.realtimeSinceStartup - startedAt > seconds)
            {
                throw new TimeoutException("Timeout esperando: " + what);
            }
        }

        private static bool CustomerAlive(CustomerController customer)
        {
            return customer != null && customer.gameObject.activeInHierarchy;
        }

        private static string DescribeCustomer(CustomerController customer, Table table = null)
        {
            string mesaArg = table != null ? table.name : "null";
            if (customer == null)
                return $"vivo=False (destruido/null), estado=n/a, paciencia=n/a, mesaAsignada=null, mesaArg={mesaArg}";

            bool alive = CustomerAlive(customer);
            string state = "n/a";
            string patience = "n/a";
            string assigned = "null";
            try
            {
                state = customer.currentState.ToString();
                patience = $"{customer.currentPatience:0.0}/{customer.maxPatience:0.0}";
                assigned = customer.assignedTable != null ? customer.assignedTable.name : "null";
            }
            catch
            {
                // El objeto puede destruirse a mitad de la lectura.
            }

            return $"vivo={alive}, estado={state}, paciencia={patience}, mesaAsignada={assigned}, mesaArg={mesaArg}";
        }

        private static void PatienceWatchdogTick()
        {
            for (int i = patienceProtected.Count - 1; i >= 0; i--)
            {
                CustomerController c = patienceProtected[i];
                if (c == null || !c.gameObject.activeInHierarchy)
                {
                    patienceProtected.RemoveAt(i);
                    continue;
                }

                // No tocar clientes que ya se van: no ocultar el estado real.
                if (c.currentState == CustomerState.Leaving)
                    continue;

                // Sostener paciencia solo mientras el cliente espera atención/comida.
                if (c.currentState == CustomerState.WaitingForFood ||
                    c.currentState == CustomerState.WaitingForOrderTaking)
                {
                    c.maxPatience = Mathf.Max(c.maxPatience, 600f);
                    c.currentPatience = c.maxPatience;
                }
            }
        }

        private static void ProtectPatience(CustomerController customer)
        {
            if (customer == null) return;
            if (!ContainsReference(patienceProtected, customer))
                patienceProtected.Add(customer);
            if (!patienceWatchdogHooked)
            {
                EditorApplication.update += PatienceWatchdogTick;
                patienceWatchdogHooked = true;
            }
        }

        private static void ClearPatienceProtection()
        {
            patienceProtected.Clear();
            if (patienceWatchdogHooked)
            {
                EditorApplication.update -= PatienceWatchdogTick;
                patienceWatchdogHooked = false;
            }
        }

        /// <summary>
        /// Acelerador de prueba: da margen de paciencia para que el escenario mida el
        /// servicio y no el temporizador (la paciencia real se prueba en el escenario 4).
        /// Espera 2 frames porque OrderAndEatRoutine recalcula la paciencia justo al
        /// entrar en WaitingForFood (tras ConfirmOrderTaken) y pisaría un valor fijado
        /// en el mismo frame. Además registra vigilancia por frame: ese reset puede
        /// ocurrir más tarde que 2 frames y, en Esc6, la espera secuencial puede drenar
        /// la paciencia mientras se atienden otros clientes.
        /// </summary>
        private static IEnumerator MakePatient(CustomerController customer, float seconds = 600f)
        {
            if (customer == null) yield break;
            ProtectPatience(customer);
            // Deja que OrderAndEatRoutine termine su reset de paciencia post-comanda.
            yield return null;
            yield return null;
            if (customer == null) yield break;
            // No tocar clientes que ya se van: no ocultar el estado real.
            if (!customer.gameObject.activeInHierarchy || customer.currentState == CustomerState.Leaving)
                yield break;
            customer.maxPatience = Mathf.Max(customer.maxPatience, seconds);
            customer.currentPatience = customer.maxPatience;
        }

        private static bool HasLeft(CustomerController customer)
        {
            for (int i = 0; i < leftCustomers.Count; i++)
            {
                if (ReferenceEquals(leftCustomers[i], customer)) return true;
            }
            return false;
        }

        private static List<Table> AllTables()
        {
            var build = BuildManager.Instance;
            if (build == null || build.activeFurniture == null) return new List<Table>();
            return build.activeFurniture.OfType<Table>().Where(t => t != null).ToList();
        }

        private static Table FindTableAt(int x, int y)
        {
            return AllTables().FirstOrDefault(t => t != null && t.gridPosition == new Vector2Int(x, y));
        }

        private static int DirtySlotCount(Table table)
        {
            if (table == null || table.surfaceSlots == null) return 0;
            int count = 0;
            foreach (TableSurfaceSlot slot in table.surfaceSlots)
            {
                if (slot != null && slot.servingState == TableSlotServingState.EmptyDirty) count++;
            }
            return count;
        }

        private static void CleanAllTables()
        {
            foreach (Table table in AllTables())
            {
                if (table == null) continue;
                if (table.needsCleaning || table.tableState == TableState.Dirty || table.tableState == TableState.Cleaning)
                {
                    table.Interact();
                }
            }
        }

        private static int CountStoredForRecipe(RecipeSO recipe)
        {
            if (recipe == null || PreservationManager.Instance == null) return 0;
            int count = 0;
            var stored = PreservationManager.Instance.GetStoredDishes();
            for (int i = 0; i < stored.Count; i++)
            {
                if (stored[i] != null && stored[i].recipeID == recipe.recipeID) count++;
            }
            return count;
        }

        private static void EnsureIngredients(RecipeSO recipe)
        {
            var inventory = InventoryManager.Instance;
            var shop = PhoneShopService.Instance;
            Check(inventory != null, "inventario disponible");
            if (recipe == null || recipe.requiredIngredients == null) return;

            foreach (var requirement in recipe.requiredIngredients)
            {
                if (requirement == null || requirement.ingredient == null) continue;
                string id = requirement.ingredient.ingredientID;
                int missing = requirement.amount - inventory.GetItemCountNormalized(id);
                if (missing <= 0) continue;

                if (shop != null)
                {
                    IngredientSO catalogItem = shop.GetCatalog().FirstOrDefault(i => i != null && i.ingredientID == id);
                    if (catalogItem != null)
                    {
                        // Compra real primero; el resultado (p. ej. variante congelada de la
                        // cadena de frío) puede no coincidir con el id pedido.
                        shop.TryOrder(catalogItem, missing, PhoneDeliveryMode.Directo, out _);
                    }
                }

                int stillMissing = requirement.amount - inventory.GetItemCountNormalized(id);
                if (stillMissing > 0)
                {
                    // Insumo intermedio o variante congelada: se abastece directo para que
                    // el E2E mida el servicio y no la logística de descongelado.
                    inventory.AddItem(id, stillMissing);
                }
            }
        }

        private static CookingStation FindStationFor(RecipeSO recipe)
        {
            CookingStation station = CookingStation.allActiveStations
                .FirstOrDefault(s => s != null && s.isActiveAndEnabled && !s.AwaitingSurface && s.CanCook(recipe, out _));
            if (station == null)
            {
                station = CookingStation.allActiveStations
                    .FirstOrDefault(s => s != null && s.isActiveAndEnabled && !s.AwaitingSurface);
            }
            return station;
        }

        private static RecipeSO FindCookableReplacement(RecipeSO original)
        {
            var manager = RecipeManager.Instance;
            if (manager == null) return null;
            var menu = manager.GetAvailableMenuRecipes();
            foreach (RecipeSO candidate in menu)
            {
                if (candidate == null || candidate == original) continue;
                EnsureIngredients(candidate);
                if (FindStationFor(candidate) != null && CookingStation.allActiveStations
                        .Any(s => s != null && s.isActiveAndEnabled && !s.AwaitingSurface && s.CanCook(candidate, out _)))
                {
                    return candidate;
                }
            }
            return null;
        }

        private static void SpawnHelper()
        {
            var manager = WorkerManager.Instance;
            Check(manager != null, "WorkerManager disponible");
            WorkerSO data = Resources.LoadAll<WorkerSO>("Workers").FirstOrDefault();
            Check(data != null, "WorkerSO disponible");
            // Solo QA: posición junto a la puerta interior para acortar el trayecto.
            manager.SpawnWorker(data, new Vector2Int(13, 4));
            helper = manager.activeWorkers.Count > 0 ? manager.activeWorkers[manager.activeWorkers.Count - 1] : null;
            Check(helper != null, "ayudante instanciado");
        }

        private static void DespawnHelper()
        {
            if (helper == null) return;
            if (WorkerManager.Instance != null) WorkerManager.Instance.DespawnWorker(helper);
            helper = null;
        }

        private static int SumEarned(CoinSource source)
        {
            int total = 0;
            for (int i = 0; i < earnedAmounts.Count; i++)
            {
                if (earnedSources[i] == source) total += earnedAmounts[i];
            }
            return total;
        }

        private static int SumAllEarned()
        {
            int total = 0;
            for (int i = 0; i < earnedAmounts.Count; i++) total += earnedAmounts[i];
            return total;
        }

        private static void ClearEarned()
        {
            earnedAmounts.Clear();
            earnedSources.Clear();
        }
    }
}
#endif
