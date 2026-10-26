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

        public bool IsOpen => isOpen;
        public RestaurantOperatingState State { get; private set; } = RestaurantOperatingState.Closed;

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
            if (Instance == this) GameEvents.OnCustomerLeft += HandleCustomerLeft;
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
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                isOpen = SaveManager.Instance.SaveData.restaurantOpen;
            }

            State = isOpen ? RestaurantOperatingState.Open
                : HasActiveCustomers ? RestaurantOperatingState.Closing : RestaurantOperatingState.Closed;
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
                SetOperatingPhase(RestaurantOperatingState.Closed);
        }

        private void SetOperatingPhase(RestaurantOperatingState phase)
        {
            if (State == phase) return;
            bool nextIsOpen = phase == RestaurantOperatingState.Open;
            bool admissionChanged = isOpen != nextIsOpen;
            State = phase;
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
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
            {
                SaveManager.Instance.SaveData.restaurantOpen = isOpen;
                SaveManager.Instance.SaveGame();
            }
        }
    }
}
