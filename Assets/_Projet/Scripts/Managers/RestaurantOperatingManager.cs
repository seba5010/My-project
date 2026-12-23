using System;
using UnityEngine;
using VillaDelChef.Core;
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

        private int lastPersistFrame = -1;
        private bool serviceCloseCompleted;
        private bool awaitingWaitingDinersRestore;
        private float awaitingWaitingDinersRestoreSince = -1f;
        public const float WaitingDinersRestoreTimeoutSeconds = 10f;

        public bool IsOpen => isOpen;
        public RestaurantOperatingState State { get; private set; } = RestaurantOperatingState.Closed;
        public bool IsAwaitingWaitingDinersRestore => awaitingWaitingDinersRestore;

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
            }
        }

        private void OnDisable()
        {
            GameEvents.OnCustomerLeft -= HandleCustomerLeft;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            // Cargar estado inicial desde SaveManager si está disponible
            bool hasPendingWaitingDiners = false;
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                isOpen = SaveManager.Instance.SaveData.restaurantOpen;
                hasPendingWaitingDiners = !isOpen
                    && SaveManager.Instance.SaveData.waitingDiners != null
                    && SaveManager.Instance.SaveData.waitingDiners.Count > 0;
            }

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
            // CustomerManager may remove the departing diner after our event callback.
            // Recheck at the end of the frame without interrupting any customer routine.
            CompleteCloseIfEmpty();
        }

        public void OpenRestaurant()
        {
            if (State == RestaurantOperatingState.Open || State == RestaurantOperatingState.Opening) return;

            serviceCloseCompleted = false;
            awaitingWaitingDinersRestore = false;
            awaitingWaitingDinersRestoreSince = -1f;
            SetOperatingPhase(RestaurantOperatingState.Opening);
            if (State != RestaurantOperatingState.Opening) return;
            SetOperatingPhase(RestaurantOperatingState.Open);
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
