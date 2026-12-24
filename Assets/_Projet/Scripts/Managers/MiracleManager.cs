using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Core;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// Gestor de Milagros del Chef (VDC-MIRACLES-001, tarjeta L3-07).
    /// Ciclo por milagro: Normal -> Active (duración) -> Fatigue breve (penalización suave) -> Normal,
    /// con una recarga propia por milagro que corre desde la activación.
    /// Desbloqueo por hazañas (GDD §17.3): clientes atendidos, recetas desbloqueadas o nivel.
    /// Nunca modifica Time.timeScale: "Tiempo Lento" actúa sobre el desgaste de paciencia de clientes.
    /// </summary>
    public class MiracleManager : MonoBehaviour
    {
        public static MiracleManager Instance { get; private set; }

        /// <summary>Tope de velocidad de cocina combinada (milagro × Frenesí/temporada), tarjeta L3-07b.</summary>
        public const float MaxCombinedCookSpeed = 1.6f;

        /// <summary>Limita el multiplicador combinado de cocina al rango [0.1, 1.6].</summary>
        public static float ClampCombinedCookSpeed(float combined) => Mathf.Clamp(combined, 0.1f, MaxCombinedCookSpeed);

        public enum MiracleCycleState
        {
            Normal,
            Active,
            Fatigue,
            Cooldown
        }

        [Header("Configuración")]
        [Tooltip("Lista de todos los milagros disponibles")]
        public List<MiracleSO> allMiracles = new List<MiracleSO>();

        [Tooltip("Puntos de milagro iniciales")]
        public int startingMiraclePoints = 0;

        [Header("Estado Runtime")]
        [SerializeField] private int currentMiraclePoints = 0;
        private readonly Dictionary<string, float> miracleCooldowns = new Dictionary<string, float>();
        // Buffer reutilizado para iterar claves sin asignar una List nueva por frame.
        private readonly List<string> cooldownKeysBuffer = new List<string>();
        [SerializeField] private List<string> unlockedMiracles = new List<string>();
        [SerializeField] private MiracleSO activeMiracle = null;
        [SerializeField] private float activeMiracleEndTime = 0f;
        [SerializeField] private MiracleSO fatigueMiracle = null;
        [SerializeField] private float fatigueEndTime = 0f;
        [SerializeField] private string equippedMiracleID = "";

        public string EquippedMiracleID => equippedMiracleID;

        public static event Action<MiracleSO> OnMiracleActivated;
        public static event Action<MiracleSO> OnMiracleDeactivated;
        public static event Action<MiracleSO> OnMiracleEquipped;
        public static event Action<MiracleSO> OnMiracleUnequipped;
        public static event Action<int> OnMiraclePointsChanged;
        /// <summary>Se emite con el milagro recién desbloqueado por hazaña.</summary>
        public static event Action<MiracleSO> OnMiracleUnlocked;

        // ------------------------------------------------------------------
        // Ciclo de vida
        // ------------------------------------------------------------------

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
                LoadMiraclesFromResources();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            currentMiraclePoints = startingMiraclePoints;
            LoadUnlockedMiracles();
            EvaluateFeatUnlocks();
        }

        private void OnEnable()
        {
            GameEvents.OnCustomerServed += HandleCustomerServed;
            GameEvents.OnLevelUp += HandleLevelUp;
        }

        private void OnDisable()
        {
            GameEvents.OnCustomerServed -= HandleCustomerServed;
            GameEvents.OnLevelUp -= HandleLevelUp;
        }

        private void Update()
        {
            AdvanceCooldowns(Time.deltaTime);

            if (activeMiracle != null && Time.time >= activeMiracleEndTime)
            {
                DeactivateCurrentMiracle();
            }
            else if (activeMiracle != null && !IsRestaurantOpen())
            {
                // L3-07h: al cerrar el restaurante el milagro termina sin fatiga.
                MiracleSO ended = activeMiracle;
                activeMiracle = null;
                GameEvents.SafeInvokeAction(OnMiracleDeactivated, ended, nameof(OnMiracleDeactivated));
            }

            if (fatigueMiracle != null && Time.time >= fatigueEndTime)
            {
                fatigueMiracle = null;
            }
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveMiracleData();
        }

        private void OnDestroy()
        {
            SaveMiracleData();
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------
        // Estado del ciclo
        // ------------------------------------------------------------------

        public bool IsMiracleActive => activeMiracle != null;
        public bool IsInFatigue => fatigueMiracle != null && Time.time < fatigueEndTime;

        /// <summary>Estado global calculado: Active > Fatigue > Cooldown (alguna recarga pendiente) > Normal.</summary>
        public MiracleCycleState CurrentCycleState
        {
            get
            {
                if (activeMiracle != null) return MiracleCycleState.Active;
                if (IsInFatigue) return MiracleCycleState.Fatigue;
                if (miracleCooldowns.Count > 0) return MiracleCycleState.Cooldown;
                return MiracleCycleState.Normal;
            }
        }

        public float GetFatigueRemaining() => IsInFatigue ? Mathf.Max(0f, fatigueEndTime - Time.time) : 0f;
        public MiracleSO GetFatigueMiracle() => IsInFatigue ? fatigueMiracle : null;

        /// <summary>
        /// Avanza el tiempo de los cooldowns de forma segura contra mutación de colección.
        /// </summary>
        public void AdvanceCooldowns(float deltaTime)
        {
            if (miracleCooldowns.Count == 0) return;
            cooldownKeysBuffer.Clear();
            cooldownKeysBuffer.AddRange(miracleCooldowns.Keys);
            foreach (var key in cooldownKeysBuffer)
            {
                float remaining = miracleCooldowns[key] - deltaTime;
                if (remaining <= 0f) miracleCooldowns.Remove(key);
                else miracleCooldowns[key] = remaining;
            }
        }

        // ------------------------------------------------------------------
        // Activación
        // ------------------------------------------------------------------

        public bool TryActivateMiracle(string miracleID)
        {
            // L3-07i / R35: los milagros quedan desactivados durante una partida Chef VS Chef activa.
            if (IsChefVsChefMatchActive())
            {
                Debug.LogWarning("[MiracleManager] Los milagros no se pueden activar durante una partida Chef VS Chef.");
                return false;
            }

            var miracle = FindMiracle(miracleID);
            if (miracle == null)
            {
                Debug.LogWarning($"[MiracleManager] Milagro no encontrado: {miracleID}");
                return false;
            }
            if (!unlockedMiracles.Contains(miracleID))
            {
                Debug.LogWarning($"[MiracleManager] Milagro no desbloqueado: {miracleID}");
                return false;
            }
            if (miracleCooldowns.ContainsKey(miracleID))
            {
                Debug.LogWarning($"[MiracleManager] Milagro en recarga: {miracleID}");
                return false;
            }
            if (activeMiracle != null)
            {
                Debug.LogWarning("[MiracleManager] Ya hay un milagro activo");
                return false;
            }
            if (IsInFatigue)
            {
                Debug.LogWarning("[MiracleManager] El chef está fatigado; espera unos segundos.");
                return false;
            }
            if (!IsRestaurantOpen())
            {
                Debug.LogWarning("[MiracleManager] Los milagros solo se usan con el restaurante abierto.");
                return false;
            }

            activeMiracle = miracle;
            activeMiracleEndTime = Time.time + Mathf.Max(0f, miracle.duration);
            fatigueMiracle = null;
            if (miracle.cooldown > 0f) miracleCooldowns[miracleID] = miracle.cooldown;

            if (miracle.activationVFX != null)
            {
                var vfx = Instantiate(miracle.activationVFX);
                Destroy(vfx, miracle.duration);
            }
            if (miracle.activationSFX != null)
                { if (AudioManager.Instance is var audioManagerRef && audioManagerRef != null) audioManagerRef.PlaySFX(miracle.activationSFX); }

            Debug.Log($"[MiracleManager] Milagro activado: {miracle.miracleName} por {miracle.duration}s");
            GameEvents.SafeInvokeAction(OnMiracleActivated, miracle, nameof(OnMiracleActivated));
            GameEvents.TriggerQuestProgressMade(QuestType.UseMiracle, miracle.miracleID, 1);
            return true;
        }

        /// <summary>Termina el milagro activo y abre la fatiga breve del GDD §17.2.</summary>
        private void DeactivateCurrentMiracle()
        {
            if (activeMiracle == null) return;

            MiracleSO ended = activeMiracle;
            activeMiracle = null;

            if (ended.fatigueDuration > 0f)
            {
                fatigueMiracle = ended;
                fatigueEndTime = Time.time + ended.fatigueDuration;
            }

            GameEvents.SafeInvokeAction(OnMiracleDeactivated, ended, nameof(OnMiracleDeactivated));
            Debug.Log($"[MiracleManager] Milagro terminado: {ended.miracleName} (fatiga {ended.fatigueDuration}s)");
        }

        // ------------------------------------------------------------------
        // Efectos consultados por otros sistemas
        // ------------------------------------------------------------------

        /// <summary>
        /// Multiplicador vigente para un efecto: cookspeed, movespeed, gold, xp, reputation,
        /// ingredientcost o patiencedecay. Durante la fatiga solo cocina y movimiento bajan levemente.
        /// </summary>
        public float GetActiveMultiplier(string effectType)
        {
            if (string.IsNullOrEmpty(effectType)) return 1f;
            // Evitar normalizar de nuevo las claves canónicas consultadas cada frame.
            string key = effectType is "cookspeed" or "patiencedecay" or "movespeed"
                ? effectType : effectType.ToLowerInvariant();

            if (activeMiracle != null)
            {
                switch (key)
                {
                    case "cookspeed": return activeMiracle.cookSpeedMultiplier;
                    case "movespeed": return activeMiracle.moveSpeedMultiplier;
                    case "gold": return activeMiracle.goldMultiplier;
                    case "xp": return activeMiracle.xpMultiplier;
                    case "reputation": return activeMiracle.reputationMultiplier;
                    case "ingredientcost": return 1f - activeMiracle.ingredientCostReduction;
                    case "patiencedecay": return activeMiracle.customerPatienceDecayMultiplier;
                    default: return 1f;
                }
            }

            if (IsInFatigue)
            {
                switch (key)
                {
                    case "cookspeed": return fatigueMiracle.cookSpeedMultiplierDuringFatigue;
                    case "movespeed": return fatigueMiracle.moveSpeedMultiplierDuringFatigue;
                    default: return 1f;
                }
            }

            return 1f;
        }

        public float GetCriticalChance() => activeMiracle != null ? activeMiracle.criticalChance : 0f;
        public bool CanReviveBurnedDish() => activeMiracle != null && activeMiracle.revivesBurnedDish;
        public bool HealsStress() => activeMiracle != null && activeMiracle.healsStress;

        // ------------------------------------------------------------------
        // Desbloqueo
        // ------------------------------------------------------------------

        /// <summary>Desbloqueo heredado gastando puntos de milagro (se conserva por compatibilidad).</summary>
        public bool TryUnlockMiracle(string miracleID)
        {
            var miracle = FindMiracle(miracleID);
            if (miracle == null) return false;
            if (unlockedMiracles.Contains(miracleID)) return true;
            if (currentMiraclePoints < miracle.miraclePointsCost) return false;

            currentMiraclePoints -= miracle.miraclePointsCost;
            unlockedMiracles.Add(miracleID);
            GameEvents.SafeInvokeAction(OnMiraclePointsChanged, currentMiraclePoints, nameof(OnMiraclePointsChanged));
            SaveMiracleData();
            Debug.Log($"[MiracleManager] Milagro desbloqueado: {miracle.miracleName}");
            return true;
        }

        /// <summary>
        /// Desbloquea, sin gastar puntos, los milagros cuya hazaña ya se cumplió según el guardado.
        /// Devuelve los IDs recién desbloqueados.
        /// </summary>
        public List<string> EvaluateFeatUnlocks()
        {
            var newlyUnlocked = new List<string>();
            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save == null) return newlyUnlocked;

            foreach (var miracle in allMiracles)
            {
                if (miracle == null || string.IsNullOrEmpty(miracle.miracleID)) continue;
                if (miracle.unlockFeat == MiracleSO.MiracleFeat.Ninguna) continue;
                if (unlockedMiracles.Contains(miracle.miracleID)) continue;
                if (GetFeatProgress(save, miracle.unlockFeat) < miracle.unlockFeatTarget) continue;

                unlockedMiracles.Add(miracle.miracleID);
                newlyUnlocked.Add(miracle.miracleID);
                Debug.Log($"[MiracleManager] Milagro desbloqueado por hazaña: {miracle.miracleName}");
                GameEvents.SafeInvokeAction(OnMiracleUnlocked, miracle, nameof(OnMiracleUnlocked));
            }

            if (newlyUnlocked.Count > 0)
            {
                if (string.IsNullOrEmpty(equippedMiracleID)) equippedMiracleID = newlyUnlocked[0];
                SaveMiracleData();
            }
            return newlyUnlocked;
        }

        /// <summary>Progreso actual de una hazaña leído del guardado.</summary>
        public static int GetFeatProgress(SaveData save, MiracleSO.MiracleFeat feat)
        {
            if (save == null) return 0;
            switch (feat)
            {
                case MiracleSO.MiracleFeat.ClientesAtendidos: return save.customersServedTotal;
                case MiracleSO.MiracleFeat.RecetasDesbloqueadas: return save.unlockedRecipes != null ? save.unlockedRecipes.Count : 0;
                case MiracleSO.MiracleFeat.NivelAlcanzado: return save.level;
                default: return 0;
            }
        }

        private void HandleCustomerServed(object customer, bool satisfied) => EvaluateFeatUnlocks();
        private void HandleLevelUp(int newLevel) => EvaluateFeatUnlocks();

        public void AddMiraclePoints(int amount)
        {
            currentMiraclePoints += amount;
            GameEvents.SafeInvokeAction(OnMiraclePointsChanged, currentMiraclePoints, nameof(OnMiraclePointsChanged));
            SaveMiracleData();
        }

        // ------------------------------------------------------------------
        // Consultas
        // ------------------------------------------------------------------

        public bool IsUnlocked(string miracleID) => unlockedMiracles.Contains(miracleID);
        public bool IsOnCooldown(string miracleID) => miracleCooldowns.ContainsKey(miracleID);
        public float GetCooldownRemaining(string miracleID) => miracleCooldowns.TryGetValue(miracleID, out float cd) ? cd : 0f;
        public MiracleSO GetActiveMiracle() => activeMiracle;
        public float GetActiveMiracleTimeRemaining() => activeMiracle != null ? Mathf.Max(0f, activeMiracleEndTime - Time.time) : 0f;
        public int GetMiraclePoints() => currentMiraclePoints;
        public IReadOnlyList<MiracleSO> GetAllMiracles() => allMiracles;
        public IReadOnlyList<string> GetUnlockedMiracles() => unlockedMiracles;

        /// <summary>
        /// Devuelve true cuando existe un ChefVsChefController en partida activa (State == InMatch).
        /// Usa Instance y, si no está inicializado (p. ej. EditMode), busca la instancia en escena.
        /// </summary>
        public static bool IsChefVsChefMatchActive()
        {
            var vs = ChefVsChefController.Instance;
            if (vs == null)
                vs = UnityEngine.Object.FindAnyObjectByType<ChefVsChefController>(FindObjectsInactive.Include);
            return vs != null && vs.State == ChefVsChefState.InMatch;
        }

        /// <summary>Sin gestor de operación (tests, escenas sueltas) se considera abierto.</summary>
        private static bool IsRestaurantOpen()
        {
            var op = RestaurantOperatingManager.Instance;
            return op == null || op.IsOpen;
        }

        private MiracleSO FindMiracle(string miracleID)
        {
            if (string.IsNullOrEmpty(miracleID)) return null;
            return allMiracles.Find(m => m != null && m.miracleID == miracleID);
        }

        // ------------------------------------------------------------------
        // Equipamiento
        // ------------------------------------------------------------------

        public bool EquipMiracle(string miracleID)
        {
            if (string.IsNullOrEmpty(miracleID))
            {
                UnequipMiracle();
                return true;
            }

            var miracle = FindMiracle(miracleID);
            if (miracle == null)
            {
                Debug.LogWarning($"[MiracleManager] No se puede equipar: milagro no encontrado '{miracleID}'");
                return false;
            }
            if (!unlockedMiracles.Contains(miracleID))
            {
                Debug.LogWarning($"[MiracleManager] No se puede equipar: milagro no desbloqueado '{miracleID}'");
                return false;
            }

            equippedMiracleID = miracleID;
            SaveMiracleData();
            GameEvents.SafeInvokeAction(OnMiracleEquipped, miracle, nameof(OnMiracleEquipped));
            return true;
        }

        public void UnequipMiracle()
        {
            if (string.IsNullOrEmpty(equippedMiracleID)) return;
            var prevMiracle = FindMiracle(equippedMiracleID);
            equippedMiracleID = "";
            SaveMiracleData();
            if (prevMiracle != null) GameEvents.SafeInvokeAction(OnMiracleUnequipped, prevMiracle, nameof(OnMiracleUnequipped));
        }

        public MiracleSO GetEquippedMiracle() => FindMiracle(equippedMiracleID);

        // ------------------------------------------------------------------
        // Persistencia
        // ------------------------------------------------------------------

        /// <summary>Carga el catálogo de milagros desde Resources (útil en EditMode, donde Awake no se ejecuta tras AddComponent).</summary>
        public void LoadMiraclesFromResources()
        {
            var miracles = Resources.LoadAll<MiracleSO>("Miracles");
            foreach (var m in miracles)
            {
                if (m != null && !allMiracles.Contains(m)) allMiracles.Add(m);
            }
            allMiracles.Sort((a, b) => a.unlockLevel.CompareTo(b.unlockLevel));
        }

        private void LoadUnlockedMiracles()
        {
            if ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) == null) return;
            var save = SaveManager.Instance.CurrentSave;
            if (save.unlockedMiracles != null)
                unlockedMiracles = new List<string>(save.unlockedMiracles);
            currentMiraclePoints = save.miraclePoints;
            equippedMiracleID = save.equippedMiracleID ?? "";
        }

        public void SaveMiracleData()
        {
            if ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) == null) return;
            var save = SaveManager.Instance.CurrentSave;
            save.unlockedMiracles = new List<string>(unlockedMiracles);
            save.miraclePoints = currentMiraclePoints;
            save.equippedMiracleID = equippedMiracleID ?? "";
        }

        // ------------------------------------------------------------------
        // API de pruebas
        // ------------------------------------------------------------------

        public static void SetInstanceForTesting(MiracleManager manager)
        {
            Instance = manager;
        }

        public void SetActiveMiracleForTesting(MiracleSO miracle, float duration = 30f)
        {
            activeMiracle = miracle;
            activeMiracleEndTime = Time.time + duration;
        }

        public void SetCooldownForTesting(string miracleID, float cooldown)
        {
            miracleCooldowns[miracleID] = cooldown;
        }

        public void SetEquippedMiracleForTesting(string miracleID)
        {
            equippedMiracleID = miracleID ?? "";
        }

        /// <summary>Termina el milagro activo como si su duración hubiera vencido (entra en fatiga).</summary>
        public void ForceEndActiveForTesting()
        {
            DeactivateCurrentMiracle();
        }

        /// <summary>Termina la fatiga de inmediato.</summary>
        public void ForceEndFatigueForTesting()
        {
            fatigueMiracle = null;
            fatigueEndTime = 0f;
        }
    }
}
