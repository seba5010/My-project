using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Save;

namespace VillaDelChef.Managers
{
    public enum RestaurantOperatingState { Closed, Opening, Open, Closing }

    /// <summary>
    /// Gestiona el estado de apertura/cierre del restaurante (Fase 7).
    /// Cuando está CERRADO: no llegan nuevos clientes, pero los sentados completan su ciclo.
    /// Cuando está ABIERTO: CustomerManager reanuda el ciclo normal de spawns periódicos.
    /// </summary>
    public class RestaurantOperatingManager : MonoBehaviour
    {
        public static RestaurantOperatingManager Instance { get; private set; }

        [Header("State")]
        [SerializeField] private bool isOpen = false;

        [SerializeField, Min(1f)] private float closingMinutes = 20f;
        [SerializeField, Min(1f)] private float exitGraceSeconds = 15f;
        private float closingElapsed;
        private bool exitsRequested;

        private int lastPersistFrame = -1;
        private bool serviceCloseCompleted;
        private bool awaitingWaitingDinersRestore;
        private float awaitingWaitingDinersRestoreSince = -1f;
        private SaveManager boundSaveManager;
        public const float WaitingDinersRestoreTimeoutSeconds = 10f;

        public bool IsOpen => isOpen;
        public RestaurantOperatingState State { get; private set; } = RestaurantOperatingState.Closed;
        public bool IsAwaitingWaitingDinersRestore => awaitingWaitingDinersRestore;
        public bool IsForcingClosingExits => exitsRequested;

        public event Action<bool> OnOperatingStateChanged;
        public event Action<RestaurantOperatingState> OnOperatingPhaseChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                State = isOpen ? RestaurantOperatingState.Open : RestaurantOperatingState.Closed;
            }
            else
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnEnable()
        {
            if (Instance == this)
            {
                GameEvents.OnCustomerLeft -= HandleCustomerLeft;
                GameEvents.OnCustomerLeft += HandleCustomerLeft;
                BindSaveManager();
            }
        }

        private void OnDisable()
        {
            GameEvents.OnCustomerLeft -= HandleCustomerLeft;
            UnbindSaveManager();
        }

        private void OnDestroy()
        {
            UnbindSaveManager();
            if (Instance == this) Instance = null;
        }

        private void BindSaveManager()
        {
            SaveManager save = SaveManager.ExistingInstance ?? SaveManager.Instance;
            if (boundSaveManager == save) return;
            UnbindSaveManager();
            boundSaveManager = save;
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame += HandleSaveLoaded;
            }
        }

        private void UnbindSaveManager()
        {
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= HandleSaveLoaded;
                boundSaveManager = null;
            }
        }

        private void HandleSaveLoaded(SaveData data)
        {
            RestoreFromSave(data);
        }

        private void Start()
        {
            BindSaveManager();
            SaveData data = boundSaveManager != null ? boundSaveManager.SaveData : (SaveManager.Instance != null ? SaveManager.Instance.SaveData : null);
            RestoreFromSave(data);
        }

        public void RestoreFromSave(SaveData data)
        {
            closingElapsed = 0f;
            exitsRequested = false;
            serviceCloseCompleted = false;
            isOpen = data != null && data.restaurantOpen;
            bool hasPendingWaitingDiners = !isOpen
                && data != null
                && data.waitingDiners != null
                && data.waitingDiners.Count > 0;

            // Si el save trae comensales pendientes de restaurar, arrancar en Closing
            // para no publicar Closed antes de que CustomerManager los recupere.
            // LateUpdate/ReevaluateOperatingState cerrarán si finalmente no se restaura ninguno.
            awaitingWaitingDinersRestore = hasPendingWaitingDiners;
            awaitingWaitingDinersRestoreSince = hasPendingWaitingDiners ? Time.realtimeSinceStartup : -1f;
            State = isOpen ? RestaurantOperatingState.Open
                : (HasActiveCustomers || hasPendingWaitingDiners) ? RestaurantOperatingState.Closing : RestaurantOperatingState.Closed;
            OnOperatingStateChanged?.Invoke(isOpen);
            OnOperatingPhaseChanged?.Invoke(State);
        }

        private void LateUpdate()
        {
            TickClosing(Time.deltaTime);
        }

        private void TickClosing(float seconds)
        {
            if (State != RestaurantOperatingState.Closing) return;
            var customers = CustomerManager.Instance;
            if (HasActiveCustomers && !customers.IsRestoringWaitingDiners)
            {
                // Acumular minutos incluso al cambiar la velocidad del reloj. La salida
                // usa segundos de simulacion para dar tiempo a recorrer el comedor.
                var clock = WorldClockManager.Instance;
                float secondsPerMinute = clock != null && clock.realSecondsPerGameMinute > 0f
                    ? clock.realSecondsPerGameMinute : WorldClockManager.RealSecondsPerGameMinuteDefault;
                closingElapsed += exitsRequested ? seconds : seconds / secondsPerMinute;
                float limit = exitsRequested ? exitGraceSeconds : closingMinutes;
                if (closingElapsed >= limit)
                {
                    bool force = exitsRequested;
                    closingElapsed = 0f;
                    exitsRequested = true;
                    WorkerManager.Instance?.ReleaseAllWorkerReservations();
                    // OnCustomerLeft modifica la lista y puede completar el cierre.
                    foreach (var customer in customers.activeCustomers.ToArray())
                    {
                        if (State != RestaurantOperatingState.Closing) break;
                        if (customer == null || !customer.gameObject.activeInHierarchy) continue;
                        if (force) customer.FinishDeparture();
                        else customer.RequestClosingExit();
                    }
                }
            }
            // CustomerManager may remove the departing diner after our event callback.
            // Recheck at the end of the frame without interrupting any customer routine.
            CompleteCloseIfEmpty();
        }

        public void OpenRestaurant()
        {
            if (Economy.CuentasDelMes.SinLuz)
            {
                UI.HUDController.NotifyPlayer("Sin luz. Abre Banco en el teléfono para pagar o pedir ayuda.", 5f);
                return;
            }
            if (State == RestaurantOperatingState.Open || State == RestaurantOperatingState.Opening) return;

            serviceCloseCompleted = false;
            awaitingWaitingDinersRestore = false;
            awaitingWaitingDinersRestoreSince = -1f;
            SetOperatingPhase(RestaurantOperatingState.Opening);
            if (State != RestaurantOperatingState.Opening) return;
            SetOperatingPhase(RestaurantOperatingState.Open);
            EconomyManager.Instance?.ResetAccounting();
            if (AudioManager.Instance != null) AudioManager.Instance.PlayServiceSfx(ServiceSfx.RestaurantOpened);
            Debug.Log("[RestaurantOperatingManager] <color=green>¡El restaurante ahora está ABIERTO!</color>");
        }

        public void CloseRestaurant()
        {
            if (State == RestaurantOperatingState.Closing)
            {
                CompleteCloseIfEmpty();
                return;
            }
            if (State == RestaurantOperatingState.Closed) return;

            // Cierre explícito del usuario: no bloquear por la guarda de restauración de arranque.
            awaitingWaitingDinersRestore = false;
            awaitingWaitingDinersRestoreSince = -1f;
            SetOperatingPhase(HasActiveCustomers ? RestaurantOperatingState.Closing : RestaurantOperatingState.Closed);
            if (AudioManager.Instance != null) AudioManager.Instance.PlayServiceSfx(ServiceSfx.RestaurantClosed);
            Debug.Log("[RestaurantOperatingManager] <color=yellow>El restaurante dejó de admitir clientes. Los comensales actuales completarán su ciclo.</color>");
        }

        public void ToggleOperatingState()
        {
            // State es la fuente autoritativa durante Opening/Closing. Usar solo isOpen
            // podía interpretar Closing como Closed y dejar el botón fuera de sincronía.
            if (State == RestaurantOperatingState.Open || State == RestaurantOperatingState.Opening)
            {
                CloseRestaurant();
            }
            else
            {
                OpenRestaurant();
            }
        }

        private bool HasActiveCustomers => CustomerManager.Instance != null && CustomerManager.Instance.ActiveCustomerCount > 0;

        private void HandleCustomerLeft(object customer)
        {
            CompleteCloseIfEmpty();
        }

        private void CompleteCloseIfEmpty()
        {
            if (State == RestaurantOperatingState.Closing && !HasActiveCustomers)
            {
                // No cerrar antes de que CustomerManager.RestoreWaitingDiners() termine:
                // sus yields (frame + FurnitureLayoutInitialized) pueden dejar ActiveCustomerCount en 0
                // durante los primeros frames aunque haya comensales guardados por restaurar.
                // El plazo solo libera una espera abandonada, nunca una corrutina en curso.
                if (awaitingWaitingDinersRestore && (!HasWaitingDinersRestoreTimedOut() ||
                    (CustomerManager.Instance != null && CustomerManager.Instance.IsRestoringWaitingDiners)))
                    return;

                awaitingWaitingDinersRestore = false;
                awaitingWaitingDinersRestoreSince = -1f;
                SetOperatingPhase(RestaurantOperatingState.Closed);
                // Hallazgo 8: guardar al completar el cierre (Closing -> Closed).
                // Null-safe y sin duplicar si ya se guardó en este mismo frame.
                if (lastPersistFrame != Time.frameCount) PersistState();
            }
        }

        private bool HasWaitingDinersRestoreTimedOut()
        {
            return awaitingWaitingDinersRestoreSince < 0f
                || (Time.realtimeSinceStartup - awaitingWaitingDinersRestoreSince) >= WaitingDinersRestoreTimeoutSeconds;
        }

        /// <summary>
        /// Re-evalúa el estado tras restaurar comensales guardados. Si el restaurante
        /// estaba cerrado para admisión pero quedaron clientes activos restaurados,
        /// vuelve a Closing hasta que se retiren, salvo si ya se publicó el cierre del servicio.
        /// </summary>
        public void ReevaluateOperatingState()
        {
            // Señal de fin de restauración (CustomerManager.RestoreWaitingDiners).
            awaitingWaitingDinersRestore = false;
            awaitingWaitingDinersRestoreSince = -1f;

            if (!isOpen && HasActiveCustomers)
            {
                if (State == RestaurantOperatingState.Closed && !serviceCloseCompleted)
                    SetOperatingPhase(RestaurantOperatingState.Closing);
            }
            else
            {
                CompleteCloseIfEmpty();
            }
        }

        private void SetOperatingPhase(RestaurantOperatingState phase)
        {
            if (State == phase) return;
            bool nextIsOpen = phase == RestaurantOperatingState.Open;
            bool admissionChanged = isOpen != nextIsOpen;
            closingElapsed = 0f;
            exitsRequested = false;
            State = phase;
            if (phase == RestaurantOperatingState.Closed) serviceCloseCompleted = true;
            isOpen = nextIsOpen;
            if (admissionChanged)
            {
                PersistState();
                OnOperatingStateChanged?.Invoke(nextIsOpen);
            }
            // A listener may have issued another command; do not publish a stale phase.
            if (State == phase) OnOperatingPhaseChanged?.Invoke(phase);
        }

        private void PersistState()
        {
            // Un guardado anterior del mismo frame puede corresponder a otra admisión.
            lastPersistFrame = -1;
            var save = SaveManager.Instance;
            if (save == null || save.SaveData == null) return;
            save.SaveData.restaurantOpen = isOpen;
            if (save.SaveGame()) lastPersistFrame = Time.frameCount;
        }
    }
}
