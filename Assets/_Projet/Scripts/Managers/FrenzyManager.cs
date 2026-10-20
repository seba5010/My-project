using System.Collections;
using UnityEngine;
using VillaDelChef.Core;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// Administrador del Modo Frenesí Culinario (Idea 2 del GDD).
    /// Dispara periódicamente o por racha de pedidos un estado de efervescencia comercial:
    /// - Cocción de platos al doble de velocidad (x2).
    /// - Ayudantes y mozos se desplazan y atienden más rápido (x1.5).
    /// - Llegada de clientes acelerada (intervalos reducidos al 50%).
    /// - Ganancias y propinas duplicadas (x2 Oro).
    /// </summary>
    public class FrenzyManager : MonoBehaviour
    {
        public static FrenzyManager Instance { get; private set; }

        [Header("Multiplier Settings")]
        [SerializeField] private float cookingSpeedMultiplier = 2.0f;
        [SerializeField] private float workerSpeedMultiplier = 1.5f;
        [SerializeField] private float customerSpawnIntervalMultiplier = 0.5f;
        [SerializeField] private int goldMultiplier = 2;

        [Header("Duration & Cooldowns")]
        [SerializeField] private float defaultFrenzyDuration = 35.0f;
        [SerializeField] private float periodicFrenzyInterval = 160.0f; // Cada ~2.5 minutos de servicio
        [SerializeField] private bool autoTriggerPeriodicFrenzy = true;

        [Header("Fervor Meter (Racha de Clientes)")]
        [SerializeField] private float maxFervor = 100f;
        [SerializeField] private float fervorPerCustomerServed = 18f;
        [SerializeField] private float currentFervor = 0f;

        private bool isFrenzyActive = false;
        private float frenzyTimer = 0f;
        private float currentDuration = 35.0f;
        private float periodicTimer = 0f;

        public static bool IsFrenzyActive => Instance != null && Instance.isFrenzyActive;
        public static float CookingSpeedMultiplier => (Instance != null && Instance.isFrenzyActive) ? Instance.cookingSpeedMultiplier : 1.0f;
        public static float WorkerSpeedMultiplier => (Instance != null && Instance.isFrenzyActive) ? Instance.workerSpeedMultiplier : 1.0f;
        public static float CustomerSpawnIntervalMultiplier => (Instance != null && Instance.isFrenzyActive) ? Instance.customerSpawnIntervalMultiplier : 1.0f;
        public static int GoldMultiplier => (Instance != null && Instance.isFrenzyActive) ? Instance.goldMultiplier : 1;

        public float RemainingTime => Mathf.Max(0f, frenzyTimer);
        public float TotalDuration => currentDuration;
        public float FervorRatio => Mathf.Clamp01(currentFervor / Mathf.Max(1f, maxFervor));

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
            GameEvents.OnCustomerServed += HandleCustomerServed;
        }

        private void OnDestroy()
        {
            GameEvents.OnCustomerServed -= HandleCustomerServed;
        }

        private void Update()
        {
            // Solo avanzar temporizadores si el restaurante está operando.
            // Si el local se cierra con el frenesí activo, hay que terminarlo antes de
            // salir: de lo contrario el timer queda congelado y el banner nunca se oculta.
            bool isOpen = RestaurantOperatingManager.Instance == null || RestaurantOperatingManager.Instance.IsOpen;
            if (!isOpen)
            {
                if (isFrenzyActive) EndFrenzy();
                return;
            }

            if (isFrenzyActive)
            {
                frenzyTimer -= Time.deltaTime;
                if (frenzyTimer <= 0f)
                {
                    EndFrenzy();
                }
            }
            else if (autoTriggerPeriodicFrenzy)
            {
                periodicTimer += Time.deltaTime;
                if (periodicTimer >= periodicFrenzyInterval)
                {
                    periodicTimer = 0f;
                    TriggerFrenzy(defaultFrenzyDuration);
                }
            }
        }

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            if (satisfied && !isFrenzyActive)
            {
                AddFervor(fervorPerCustomerServed);
            }
        }

        public void AddFervor(float amount)
        {
            if (isFrenzyActive) return;

            currentFervor += amount;
            if (currentFervor >= maxFervor)
            {
                currentFervor = 0f;
                TriggerFrenzy(defaultFrenzyDuration);
            }
        }

        public void TriggerFrenzy(float duration = 35f)
        {
            isFrenzyActive = true;
            currentDuration = duration;
            frenzyTimer = duration;
            currentFervor = 0f;
            periodicTimer = 0f;

            Debug.Log($"<color=orange><b>[FrenzyManager] ¡MODO FRENESÍ ACTIVADO POR {duration}s! (x{goldMultiplier} Oro, x{cookingSpeedMultiplier} Cocina)</b></color>");
            AudioManager.Instance?.PlayCoin();
            AudioManager.Instance?.PlayLevelUp();
            GameEvents.TriggerFrenzyModeChanged(true, duration);
        }

        public void EndFrenzy()
        {
            if (!isFrenzyActive) return;

            isFrenzyActive = false;
            frenzyTimer = 0f;
            Debug.Log("[FrenzyManager] Modo Frenesí finalizado. Restaurante retorna a velocidad estándar.");
            GameEvents.TriggerFrenzyModeChanged(false, 0f);
        }
    }
}
