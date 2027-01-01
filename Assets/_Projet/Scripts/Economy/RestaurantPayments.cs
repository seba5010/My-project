using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Caja del restaurante con dos formas de pago (pedido del dueño 2026-12-24):
    /// - Efectivo: queda en la caja; cobrarlo a mano da un extra de propina. Si nadie lo cobra
    ///   se cobra solo, sin castigo.
    /// - Tarjeta (desde el nivel 3): entra al Banco Patito, ficticio, con una comisión chica y
    ///   se deposita al cerrar el restaurante.
    /// El dinero pendiente vive en SaveData, así que cerrar el juego a la mitad no lo pierde.
    /// Sin caja en la escena, o durante el tutorial, el cobro sigue siendo inmediato.
    /// </summary>
    [DefaultExecutionOrder(-200)] // cobra antes de que SaveManager guarde al salir
    public sealed class RestaurantPayments : MonoBehaviour, IInteractable
    {
        public const string BankName = "Banco Patito";
        public const int CardUnlockLevel = 3;
        public const float CardChance = 0.45f;
        public const float CardFeeRate = 0.02f;
        public const float QuickCashTipRate = 0.05f;
        public const float AutoCollectSeconds = 15f;
        public const int MaxMovements = 20;
        public const int MaxReceipts = 30;
        private const string CashIntroKey = "VDC_CajaEfectivoIntro";
        private const string BillIntroKey = "VDC_CuentaIntro";

        public static RestaurantPayments Instance { get; private set; }

        private readonly List<CustomerController> fila = new List<CustomerController>();

        public int TomarTurno(CustomerController cliente)
        {
            fila.RemoveAll(c => c == null || !c.isActiveAndEnabled ||
                c.currentState != CustomerState.Eating || c.Bill != CustomerController.BillStage.EnCaja);
            if (!fila.Contains(cliente)) fila.Add(cliente);
            return fila.IndexOf(cliente);
        }

        public void DejarTurno(CustomerController cliente) => fila.Remove(cliente);

        private float collectAt;
        private int quickTip;
        private RestaurantOperatingManager attachedManager;
        private Collider2D tapArea;
        private GameObject button;
        private Text buttonText;
        private Transform marker;
        private GameObject flickerOverlay;
        private Coroutine flickerRoutine;

        private static SaveData CurrentSave => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        // ------------------------------------------------------------- reglas puras

        public static bool UsesCard(int level, float roll) => level >= CardUnlockLevel && roll < CardChance;

        /// <summary>
        /// Reparte las boletas con tarjeta entre Débito (6 de cada 10) y CTM (4 de cada 10)
        /// usando solo el número de boleta, sin guardar nada nuevo.
        /// </summary>
        public static string TipoDeTarjeta(ReceiptSaveEntry receipt)
        {
            int n = receipt != null ? Math.Max(0, receipt.number) : 0;
            uint h = (uint)n * 2654435761u;
            h ^= h >> 16;
            return (h % 10u) < 6u ? "Débito" : "CTM";
        }

        public static int CardFee(int amount) => Mathf.Max(0, Mathf.RoundToInt(amount * CardFeeRate));

        public static int QuickTipFor(int sale) => CuentasDelMes.AjustarPropinaPorConfianza(Mathf.Max(0, Mathf.RoundToInt(sale * QuickCashTipRate)));

        /// <summary>Suma sin desbordar: los montos en pesos son grandes.</summary>
        public static int SafeAdd(int a, int b) => b > int.MaxValue - a ? int.MaxValue : a + b;

        // ------------------------------------------------------------- cobro de clientes

        /// <summary>Hay caja funcionando: los clientes piden la cuenta y pagan con boleta.</summary>
        public static bool IsReady => Instance != null && Instance.isActiveAndEnabled &&
            EconomyManager.Instance != null && CurrentSave != null;

        public static bool RollCard() =>
            !TutorialManager.IsTutorialInProgress &&
            TarjetaCtm.NivelMora < 3 &&
            UsesCard(ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel : 1, UnityEngine.Random.value);

        /// <summary>
        /// Recibe el pago de un cliente. Devuelve false si debe cobrarse al instante como siempre.
        /// Si el jugador llevó la cuenta, suma el extra y el efectivo entra de inmediato.
        /// </summary>
        public static bool TryReceive(int sale, int tip, int musicTip, int bonus, string customer, string dish, string groupId, Vector3 position,
            bool? card = null, bool byPlayer = false)
        {
            if (!IsReady) return false;
            tip = CuentasDelMes.AjustarPropinaPorConfianza(tip);
            musicTip = CuentasDelMes.AjustarPropinaPorConfianza(musicTip);
            Instance.Receive(sale, byPlayer ? SafeAdd(tip, QuickTipFor(sale)) : tip, musicTip, bonus, customer, dish, groupId, position,
                FindGroupReceipt(CurrentSave, groupId)?.card ?? card ?? RollCard(), byPlayer);
            return true;
        }

        /// <summary>La primera vez explica qué hacer cuando un cliente pide la cuenta.</summary>
        public void AnnounceBill()
        {
            if (AudioManager.Instance != null) AudioManager.Instance.PlayTouchPop(0.5f, 1.2f);
            if (PlayerPrefs.GetInt(BillIntroKey, 0) != 0) return;
            PlayerPrefs.SetInt(BillIntroKey, 1);
            HUDController.NotifyPlayer("¡Te piden la cuenta! Toca al cliente para llevarle la boleta y gana un extra de propina.", 6f);
        }

        /// <summary>Muestra la boleta escribiéndose, con los platos de toda la mesa y el total en blanco.</summary>
        public void ShowBillDraft(List<CustomerController> payers, bool card, float seconds)
        {
            if (button == null || CurrentSave == null) return;
            var scratch = new SaveData { currentDay = CurrentSave.currentDay, lastReceiptNumber = CurrentSave.lastReceiptNumber };
            ReceiptSaveEntry draft = null;
            foreach (CustomerController payer in payers)
                draft = AddReceipt(scratch, payer.characterAppearance != null ? payer.characterAppearance.displayName : "",
                    payer.orderedDish != null ? payer.orderedDish.recipeName : "",
                    payer.orderedDish != null ? payer.orderedDish.sellPrice : 0, 0, 0, "mesa", card);
            if (draft != null) ReceiptPaperUI.ShowWriting(button.transform.parent, draft, seconds);
        }

        public void Receive(int sale, int tip, int musicTip, int bonus, string customer, string dish, string groupId, Vector3 position, bool card,
            bool byPlayer = false)
        {
            SaveData save = CurrentSave;
            var floating = FloatingTextManager.Instance;
            if (card)
            {
                int fee = Mathf.Min(sale, CardFee(sale + tip + musicTip + bonus));
                int net = EconomyManager.Instance.RecordDeferredServiceIncome(sale - fee, tip, musicTip, bonus);
                bool first = save.bankMovements.Count == 0;
                save.bankPending = SafeAdd(save.bankPending, net);
                AddMovement(save, string.IsNullOrEmpty(customer) ? "Pago con tarjeta" : "Pago de " + customer, net);
                PrintReceipt(AddReceipt(save, customer, dish, sale, tip + musicTip + bonus, fee, groupId, true));
                if (floating != null) floating.ShowSuccess($"Tarjeta: {ChileanCurrency.Format(net)}", position + Vector3.up * 0.4f);
                if (first)
                    HUDController.NotifyPlayer($"¡Ya aceptas tarjeta! El {BankName} deposita al cerrar el restaurante.", 6f);
                return;
            }

            int cash = EconomyManager.Instance.RecordDeferredServiceIncome(sale, tip, musicTip, bonus);
            if (save.cashPending <= 0) collectAt = Time.time + AutoCollectSeconds;
            save.cashPending = SafeAdd(save.cashPending, cash);
            if (!byPlayer) quickTip = SafeAdd(quickTip, QuickTipFor(sale));
            PrintReceipt(AddReceipt(save, customer, dish, sale, tip + musicTip + bonus, 0, groupId, false));
            if (floating != null) floating.ShowSuccess($"Efectivo: {ChileanCurrency.Format(cash)}", position + Vector3.up * 0.4f);
            if (byPlayer)
            {
                CollectCash(true, position);
                return;
            }
            if (PlayerPrefs.GetInt(CashIntroKey, 0) == 0)
            {
                PlayerPrefs.SetInt(CashIntroKey, 1);
                HUDController.NotifyPlayer("¡Te pagaron en efectivo! Toca COBRAR y gana un extra de propina.", 6f);
            }
            RefreshVisuals();
        }

        /// <summary>Pasa el efectivo a las monedas. A mano suma el extra; solo, no.</summary>
        public int CollectCash(bool byHand, Vector3? from = null)
        {
            SaveData save = CurrentSave;
            if (save == null || EconomyManager.Instance == null || save.cashPending <= 0) return 0;
            int amount = save.cashPending;
            int extra = byHand ? quickTip : 0;
            save.cashPending = 0;
            quickTip = 0;
            EconomyManager.Instance.SettleDeferredIncome(amount);
            if (extra > 0) EconomyManager.Instance.AddCoins(extra, CoinSource.Propina);
            SaveManager.Instance.RequestSaveSoon("cobro_caja");

            if (byHand && Application.isPlaying && isActiveAndEnabled) // el mesón puede estar moviéndose
            {
                var floating = FloatingTextManager.Instance;
                if (floating != null && extra > 0)
                    floating.ShowSuccess(ChileanCurrency.FormatGain(extra) + " extra", transform.position + Vector3.up * 0.7f);
                StartCoroutine(FlyMoney(amount + extra, from));
            }
            RefreshVisuals();
            return amount + extra;
        }

        /// <summary>El banco deposita todo lo pendiente (al cerrar el restaurante).</summary>
        public static int DepositBank()
        {
            SaveData save = CurrentSave;
            if (save == null || EconomyManager.Instance == null || save.bankPending <= 0) return 0;
            int amount = save.bankPending;
            save.bankPending = 0;
            AddMovement(save, "Depósito a tu caja", -amount);
            EconomyManager.Instance.SettleDeferredIncome(amount);
            SaveManager.Instance.RequestSaveSoon("deposito_banco");
            HUDController.NotifyPlayer($"{BankName}: te depositamos {ChileanCurrency.Format(amount)}.", 5f);
            return amount;
        }

        /// <summary>Deja constancia en el banco de plata que ya se movió en la caja, como una apuesta.</summary>
        public static void AnotarMovimiento(string label, int amount)
        {
            SaveData save = CurrentSave;
            if (save != null && amount != 0) AddMovement(save, label, amount);
        }

        private static void AddMovement(SaveData save, string label, int amount)
        {
            save.bankMovements.Insert(0, new BankMovementSaveEntry { day = save.currentDay, label = label, amount = amount });
            if (save.bankMovements.Count > MaxMovements)
                save.bankMovements.RemoveRange(MaxMovements, save.bankMovements.Count - MaxMovements);
        }

        /// <summary>Boleta ya abierta del grupo: todos los de una mesa pagan en la misma.</summary>
        private static ReceiptSaveEntry FindGroupReceipt(SaveData save, string groupId) =>
            string.IsNullOrEmpty(groupId) ? null : save.receipts.Find(r => r != null && r.groupId == groupId);

        /// <summary>
        /// Anota el pago en una boleta nueva o en la del mismo grupo. Un plato por renglón;
        /// los repetidos se juntan.
        /// </summary>
        public static ReceiptSaveEntry AddReceipt(SaveData save, string customer, string dish, int sale, int tip, int fee,
            string groupId, bool card)
        {
            customer = string.IsNullOrWhiteSpace(customer) ? "Cliente" : customer.Trim();
            ReceiptSaveEntry receipt = FindGroupReceipt(save, groupId);
            if (receipt == null)
            {
                receipt = new ReceiptSaveEntry
                {
                    number = ++save.lastReceiptNumber,
                    day = Mathf.Max(1, save.currentDay),
                    customer = customer,
                    leader = customer,
                    groupId = groupId ?? string.Empty,
                    card = card
                };
                save.receipts.Insert(0, receipt);
                if (save.receipts.Count > MaxReceipts)
                    save.receipts.RemoveRange(MaxReceipts, save.receipts.Count - MaxReceipts);
            }
            else
            {
                receipt.people++;
                receipt.customer = receipt.people == 2
                    ? $"{receipt.leader} y {customer}"
                    : $"{receipt.leader} y {receipt.people - 1} más";
            }

            dish = CookStationUI.DishTitle(dish);
            if (dish.Length == 0) dish = "Plato del día";
            ReceiptLineSaveEntry line = receipt.lines.Find(l => l.dish == dish);
            if (line == null) receipt.lines.Add(new ReceiptLineSaveEntry { dish = dish, amount = sale });
            else
            {
                line.quantity++;
                line.amount = SafeAdd(line.amount, sale);
            }
            receipt.tip = SafeAdd(receipt.tip, tip);
            receipt.fee = SafeAdd(receipt.fee, fee);
            receipt.total = SafeAdd(receipt.total, SafeAdd(sale, tip));
            return receipt;
        }

        private void PrintReceipt(ReceiptSaveEntry receipt)
        {
            if (button != null) ReceiptPaperUI.ShowPopup(button.transform.parent, receipt);
        }

        // ------------------------------------------------------------- toque sobre la caja

        public string InteractionPrompt => "Cobrar";
        public bool CanInteract => CurrentSave != null && CurrentSave.cashPending > 0;
        public void Interact() => CollectCash(true);

        // ------------------------------------------------------------- ciclo de vida

        private void Awake()
        {
            Instance = this;
            CuentasDelMes.Escuchar();
        }

        private void Start()
        {
            if (GetComponent<EscenaCorteLuz>() == null) gameObject.AddComponent<EscenaCorteLuz>();
            tapArea = gameObject.AddComponent<BoxCollider2D>();
            tapArea.isTrigger = true;
            ((BoxCollider2D)tapArea).size = new Vector2(2f, 2f);
            BuildMarker();
            BuildButton();
            collectAt = Time.time + AutoCollectSeconds; // efectivo que venía de una partida guardada
            RefreshVisuals();
        }

        private void Update()
        {
            if (attachedManager != RestaurantOperatingManager.Instance) Attach(RestaurantOperatingManager.Instance);
            if (!CanInteract)
            {
                if (button != null && button.activeSelf) RefreshVisuals();
                return;
            }
            if (marker != null) marker.localPosition = new Vector3(0f, 1.5f + Mathf.Sin(Time.time * 4f) * 0.12f, 0f);
            if (Time.time >= collectAt) CollectCash(false);
        }

        /// <summary>
        /// Cobra a todo el que ya recibió su comida (comiendo, con la cuenta pedida o escribiéndose) y lo
        /// despide. Esas mesas no se restauran: hay que llamarlo antes de guardar al salir del restaurante.
        /// El cliente queda saliendo, así que llamarlo otra vez no cobra de nuevo.
        /// </summary>
        public static int CobrarMesasServidas()
        {
            if (Network.Modes.ArenaVsRuntimeZone.IsArenaMatchActive) return 0;
            int cobrados = 0;
            foreach (CustomerController customer in FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude))
            {
                if (customer.currentState != CustomerState.Eating) continue;
                customer.RequestClosingExit();
                cobrados++;
            }
            return cobrados;
        }

        /// <summary>
        /// Segundo plano y cierre: cobra y guarda aquí mismo, así da igual si SaveManager
        /// recibió el aviso antes o después.
        /// </summary>
        private static void CobrarYGuardar()
        {
            // Con la partida ya cerrada o sin empezar, el cobro no quedaría guardado.
            var manager = SaveManager.ExistingInstance;
            if (manager == null || manager.CurrentSave == null || !manager.CurrentSave.hasStartedGame) return;
            if (CobrarMesasServidas() == 0) return;
            // Igual que SaveManager: un mueble a medio mover vuelve a su sitio antes de guardar.
            var build = Building.BuildManager.Instance;
            if (build != null && build.IsMovingExistingObject) build.CancelSelection();
            manager.SaveGame();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) CobrarYGuardar();
        }

        // Perder solo el foco (cambiar de ventana, bajar la barra de avisos) no despide a nadie:
        // en segundo plano de verdad siempre llega OnApplicationPause.

        // wantsToQuit llega antes que cualquier OnApplicationQuit, cuando SaveManager todavía puede guardar.
        private static bool CobrarAntesDeCerrar()
        {
            CobrarYGuardar();
            return true;
        }

        private void OnApplicationQuit() => CobrarYGuardar();

        private void OnEnable()
        {
            Application.wantsToQuit -= CobrarAntesDeCerrar;
            Application.wantsToQuit += CobrarAntesDeCerrar;
        }

        private void OnDisable()
        {
            fila.Clear();
            Application.wantsToQuit -= CobrarAntesDeCerrar;
            LimpiarLuzTitila();
        }

        private void OnDestroy()
        {
            LimpiarLuzTitila();
            if (Instance == this) CuentasDelMes.DejarDeEscuchar();
            Attach(null);
            if (button != null) Destroy(button);
            if (Instance == this) Instance = null;
        }

        private void Attach(RestaurantOperatingManager manager)
        {
            if (attachedManager != null) attachedManager.OnOperatingPhaseChanged -= HandlePhase;
            attachedManager = manager;
            if (attachedManager == null) return;
            attachedManager.OnOperatingPhaseChanged += HandlePhase;
            HandlePhase(attachedManager.State);
        }

        private void LimpiarLuzTitila()
        {
            if (flickerRoutine != null)
            {
                StopCoroutine(flickerRoutine);
                flickerRoutine = null;
            }
            if (flickerOverlay != null)
            {
                Destroy(flickerOverlay);
                flickerOverlay = null;
            }
        }

        /// <summary>Con las cuentas atrasadas la luz titila un momento al abrir. Es solo un aviso: no corta nada ni tapa los botones.</summary>
        private System.Collections.IEnumerator ParpadeaLaLuz()
        {
            if (flickerOverlay != null) yield break;
            var go = new GameObject("LuzTitila", typeof(Canvas), typeof(UnityEngine.UI.Image));
            flickerOverlay = go;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20; // debajo de la barra y de las ventanas
            var velo = go.GetComponent<UnityEngine.UI.Image>();
            velo.raycastTarget = false;
            foreach (float oscuro in new[] { 0.45f, 0f, 0.3f, 0f, 0.5f, 0.15f, 0f, 0.35f, 0f })
            {
                if (flickerOverlay == null) yield break;
                velo.color = new Color(0.02f, 0.02f, 0.06f, oscuro);
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(0.06f, 0.18f));
            }
            if (flickerOverlay != null)
            {
                Destroy(flickerOverlay);
                flickerOverlay = null;
            }
            flickerRoutine = null;
        }

        private void HandlePhase(RestaurantOperatingState phase)
        {
            if (phase == RestaurantOperatingState.Open && CuentasDelMes.Atrasada && flickerOverlay == null && flickerRoutine == null)
                flickerRoutine = StartCoroutine(ParpadeaLaLuz());
            if (phase == RestaurantOperatingState.Open) SueldoAyudante.ReclamarHoySiCorresponde();
            if (phase != RestaurantOperatingState.Closed) return;
            CollectCash(false);
            DepositBank();
            if (TutorialManager.IsTutorialInProgress) return;
            int interes = BancoAhorro.PagarDia();
            if (interes > 0) HUDController.NotifyPlayer($"{BankName}: tu ahorro ganó {ChileanCurrency.Format(interes)}.", 5f);
            bool nuevaBoleta = CuentasDelMes.CerrarDia();
            var resumenSueldo = SueldoAyudante.CerrarDia();
            if (resumenSueldo.QuedoAburrido)
                HUDController.NotifyPlayer("Tu ayudante se aburrió: dejó de trabajar hasta que le pagues su sueldo. Págalo en Personal.", 7f);
            else if (resumenSueldo.MontoPorQuincena > 0)
                HUDController.NotifyPlayer($"Quincena del ayudante: {ChileanCurrency.Format(resumenSueldo.MontoPorQuincena)} por pagar. Revísalo en Personal.", 6f);
            else if (resumenSueldo.MontoPorFinDeMes > 0)
                HUDController.NotifyPlayer($"Fin de mes del ayudante: {ChileanCurrency.Format(resumenSueldo.MontoPorFinDeMes)} por pagar. Revísalo en Personal.", 6f);
            if (CuentasDelMes.AvisoCorte)
                HUDController.NotifyPlayer("Segundo día de atraso. Si no pagas, mañana cortan la luz. Revisa Banco.", 8f);
            if (CuentasDelMes.AvisoCorteAgua)
                HUDController.NotifyPlayer("Si no pagas, mañana Aguas Clarita te corta el agua. Revisa Banco.", 8f);
            var resumenTarjeta = TarjetaCtm.CerrarDia();
            var resumenPlazo = DepositoPlazo.CerrarDia();
            var resumenSucursal = PrestamoSucursal.CerrarDia();
            if (nuevaBoleta)
            {
                string bienvenida = CuentasDelMes.EsPrimeraBoleta ? " (¡Mitad de precio de bienvenida!)" : "";
                HUDController.NotifyPlayer($"Llegaron tus cuentas de luz, agua y gas: {ChileanCurrency.Format(CuentasDelMes.Total)}{bienvenida}. Págalas en el teléfono, en Banco.", 6f);
            }
            else if (CuentasDelMes.Atrasada)
            {
                HUDController.NotifyPlayer($"Tus cuentas de luz, agua y gas están atrasadas y tienen un recargo de {ChileanCurrency.Format(CuentasDelMes.RecargoActual)}. Págalas en el teléfono, en Banco.", 6f);
            }
            if (resumenTarjeta.nivelMora >= 4)
            {
                HUDController.NotifyPlayer(
                    $"Entraste a la lista negra del Patito y tu reputación bajó. Paga {ChileanCurrency.Format(resumenTarjeta.deudaAtrasada)} para salir.",
                    6f);
            }
            else if (resumenTarjeta.nivelMora == 3)
            {
                HUDController.NotifyPlayer(
                    "Banco Patito apagó tu máquina de tarjetas. Ponte al día para que vuelva.",
                    6f);
            }
            else if (resumenTarjeta.nivelMora == 2)
            {
                HUDController.NotifyPlayer(
                    $"El patito te está buscando: debes {ChileanCurrency.Format(resumenTarjeta.deudaAtrasada)} atrasados y suben cada día.",
                    6f);
            }
            else if (resumenTarjeta.nivelMora == 1 || resumenTarjeta.atrasado > 0)
            {
                int recargoAviso = resumenTarjeta.recargoNuevo > 0 ? resumenTarjeta.recargoNuevo : resumenTarjeta.recargoTotal;
                HUDController.NotifyPlayer(
                    $"Tarjeta CTM: no alcanzó para tu cuota. Quedó atrasada con un recargo de {ChileanCurrency.Format(recargoAviso)}.",
                    6f);
            }
            else if (resumenTarjeta.perdono)
            {
                HUDController.NotifyPlayer("Quedaste al día. El patito te perdona, pero te mira.", 5f);
            }
            else if (resumenTarjeta.cobradoDebito > 0)
            {
                HUDController.NotifyPlayer(
                    $"Tarjeta CTM: tu cuota de {ChileanCurrency.Format(resumenTarjeta.cobradoDebito)} se pagó desde tu débito.",
                    5f);
            }
            else if (resumenTarjeta.terminados > 0)
            {
                HUDController.NotifyPlayer("Tarjeta CTM: terminaste de pagar. El patito está orgulloso.", 5f);
            }
            else if (resumenTarjeta.cobrado > 0)
            {
                HUDController.NotifyPlayer($"Tarjeta CTM: se pagó tu cuota de {ChileanCurrency.Format(resumenTarjeta.cobrado)}.", 5f);
            }

            if (resumenPlazo.vencidos > 0)
            {
                HUDController.NotifyPlayer(
                    $"Plazo fijo vencido: pasaron {ChileanCurrency.Format(resumenPlazo.totalPagado)} a tu ahorro (ganaste {ChileanCurrency.Format(resumenPlazo.gananciaPagada)}).",
                    6f);
            }

            if (resumenSucursal.atrasado > 0)
            {
                int recargoSuc = resumenSucursal.recargoNuevo > 0 ? resumenSucursal.recargoNuevo : resumenSucursal.recargoTotal;
                HUDController.NotifyPlayer(
                    $"Préstamo del local: no alcanzó para la cuota. Quedó atrasada con recargo de {ChileanCurrency.Format(recargoSuc)}.",
                    6f);
            }
            else if (resumenSucursal.cobradoDebito > 0)
            {
                HUDController.NotifyPlayer(
                    $"Préstamo del local: se pagó tu cuota de {ChileanCurrency.Format(resumenSucursal.cobradoDebito)} desde tu ahorro.",
                    5f);
            }
            else if (resumenSucursal.terminados > 0)
            {
                HUDController.NotifyPlayer("Préstamo del local: terminaste de pagar todo.", 5f);
            }
            else if (resumenSucursal.cobrado > 0)
            {
                HUDController.NotifyPlayer($"Préstamo del local: se pagó tu cuota de {ChileanCurrency.Format(resumenSucursal.cobrado)}.", 5f);
            }
        }

        // ------------------------------------------------------------- visual

        private void RefreshVisuals()
        {
            bool pending = CanInteract;
            if (tapArea != null) tapArea.enabled = pending;
            if (marker != null) marker.gameObject.SetActive(pending);
            if (button == null) return;
            button.SetActive(pending);
            if (pending) buttonText.text = "COBRAR " + ChileanCurrency.Format(CurrentSave.cashPending);
        }

        private void BuildMarker()
        {
            var go = new GameObject("MonedaPendiente");
            marker = go.transform;
            marker.SetParent(transform, false);
            marker.localScale = Vector3.one * 1.2f;
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = DineroChileno.Fajo;
            renderer.enabled = renderer.sprite != null;
            renderer.sortingOrder = 30;
            if (renderer.sprite != null)
                marker.localScale = Vector3.one * (0.55f / Mathf.Max(0.01f, renderer.sprite.bounds.size.x) / Mathf.Max(0.01f, transform.lossyScale.x));
        }

        private void BuildButton()
        {
            HUDController hud = HUDController.Instance != null ? HUDController.Instance : FindAnyObjectByType<HUDController>();
            Canvas canvas = hud != null ? hud.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return;
            button = new GameObject("Btn_CobrarCaja", typeof(RectTransform), typeof(Image), typeof(Button));
            var rect = (RectTransform)button.transform;
            rect.SetParent(canvas.transform, false);
            rect.SetAsFirstSibling(); // los menús abiertos quedan siempre encima
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0f);
            rect.anchoredPosition = new Vector2(0f, 88f);
            rect.sizeDelta = new Vector2(300f, 60f);

            var image = button.GetComponent<Image>();
            image.sprite = Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice");
            image.type = Image.Type.Sliced;
            if (image.sprite == null) image.color = UIDesignTheme.ColorWarning;
            var click = button.GetComponent<Button>();
            click.targetGraphic = image;
            click.onClick.AddListener(Interact);

            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            var labelRect = (RectTransform)label.transform;
            labelRect.SetParent(rect, false);
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = labelRect.offsetMax = Vector2.zero;
            buttonText = label.GetComponent<Text>();
            UIFontHelper.ApplyCozyStyle(buttonText, 22, UIDesignTheme.TextOn(image.sprite), false);
            buttonText.alignment = TextAnchor.MiddleCenter;
            UIFontHelper.SetupButton(click, 1.06f, 0.92f);
        }

        /// <summary>Los billetes y monedas del cobro vuelan del botón, o de la mesa que pagó, al saldo.</summary>
        private IEnumerator FlyMoney(int amount, Vector3? world)
        {
            HUDController hud = HUDController.Instance;
            List<int> pieces = DineroChileno.Desglosar(amount);
            if (hud == null || hud.coinsText == null || button == null || pieces.Count == 0) yield break;
            Transform canvas = button.transform.parent;
            Vector3 from = button.transform.position;
            Canvas owner = canvas.GetComponentInParent<Canvas>();
            if (world.HasValue && Camera.main != null && owner != null && RectTransformUtility.ScreenPointToWorldPointInRectangle(
                    (RectTransform)canvas, Camera.main.WorldToScreenPoint(world.Value + Vector3.up * 0.6f),
                    owner.renderMode == RenderMode.ScreenSpaceOverlay ? null : owner.worldCamera, out Vector3 table))
                from = table;
            Vector3 to = hud.coinsText.transform.position;
            int count = pieces.Count;
            var coins = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                var image = new GameObject("MonedaVuela", typeof(RectTransform)).AddComponent<Image>();
                image.sprite = DineroChileno.Dibujo(pieces[i]);
                image.enabled = image.sprite != null;
                image.preserveAspect = true;
                image.raycastTarget = false;
                coins[i] = image.rectTransform;
                coins[i].SetParent(canvas, false);
                coins[i].sizeDelta = DineroChileno.EsBillete(pieces[i]) ? new Vector2(76f, 40f) : new Vector2(38f, 38f);
                coins[i].position = from;
            }
            const float flight = 0.5f, gap = 0.05f;
            for (float t = 0f; t < flight + gap * count; t += Time.unscaledDeltaTime)
            {
                for (int i = 0; i < count; i++)
                {
                    if (coins[i] == null) continue;
                    float k = Mathf.Clamp01((t - i * gap) / flight);
                    Vector3 side = Vector3.Cross(to - from, Vector3.forward) * (0.10f * Mathf.Sin(k * Mathf.PI) * (i % 2 == 0 ? 1f : -1f));
                    coins[i].position = Vector3.Lerp(from, to, k * k) + side;
                    if (k >= 1f) coins[i].gameObject.SetActive(false);
                }
                yield return null;
            }
            foreach (RectTransform coin in coins)
                if (coin != null) Destroy(coin.gameObject);
        }

    }
}
