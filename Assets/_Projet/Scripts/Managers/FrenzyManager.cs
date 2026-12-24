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
        // Durante el tutorial el ritmo es lento y guiado: sin frenesí (partida del dueño 2026-12-24).
        public static bool CanTriggerFrenzy => RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen
            && !TutorialManager.IsTutorialInProgress;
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
            if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingStateChanged += HandleOperatingStateChanged;
            }
        }

        private void OnDestroy()
        {
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingStateChanged -= HandleOperatingStateChanged;
            }
        }

        private void HandleOperatingStateChanged(bool isOpen)
        {
            if (!isOpen)
            {
                if (isFrenzyActive) EndFrenzy();
                currentFervor = 0f;
                periodicTimer = 0f;
            }
        }

        private void Update()
        {
            // Solo avanzar temporizadores si el restaurante está estrictamente abierto.
            // Si el local se cierra con el frenesí activo, se finaliza inmediatamente.
            if (!CanTriggerFrenzy)
            {
                if (isFrenzyActive) EndFrenzy();
                currentFervor = 0f;
                periodicTimer = 0f;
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
            if (satisfied && !isFrenzyActive && CanTriggerFrenzy)
            {
                AddFervor(fervorPerCustomerServed);
            }
        }

        public void AddFervor(float amount)
        {
            if (isFrenzyActive || !CanTriggerFrenzy) return;

            currentFervor += amount;
            if (currentFervor >= maxFervor)
            {
                currentFervor = 0f;
                TriggerFrenzy(defaultFrenzyDuration);
            }
        }

        public void TriggerFrenzy(float duration = 35f)
        {
            if (!CanTriggerFrenzy)
            {
                Debug.LogWarning("[FrenzyManager] No se puede activar el Modo Frenesí: El restaurante debe estar ABIERTO.");
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show("¡El restaurante debe estar ABIERTO para el Modo Frenesí!", Vector3.zero, new Color(1.0f, 0.85f, 0.25f));
                return;
            }

            isFrenzyActive = true;
            currentDuration = duration;
            frenzyTimer = duration;
            currentFervor = 0f;
            periodicTimer = 0f;

#if UNITY_EDITOR
            Debug.Log($"<color=orange><b>[FrenzyManager] ¡MODO FRENESÍ ACTIVADO POR {duration}s! (x{goldMultiplier} Oro, x{cookingSpeedMultiplier} Cocina)</b></color>");
#endif
            if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlayCoin();
            if (AudioManager.Instance is var audioManagerRef2 && audioManagerRef2 != null) audioManagerRef2.PlayLevelUp();
            GameEvents.TriggerFrenzyModeChanged(true, duration);
        }

        public void EndFrenzy()
        {
            if (!isFrenzyActive) return;

            isFrenzyActive = false;
            frenzyTimer = 0f;
#if UNITY_EDITOR
            Debug.Log("[FrenzyManager] Modo Frenesí finalizado. Restaurante retorna a velocidad estándar.");
#endif
            GameEvents.TriggerFrenzyModeChanged(false, 0f);
        }
    }
}
