using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Core;
using VillaDelChef.Save;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// Gestor de Milagros del Chef (VDC-MIRACLES-001).
    /// Maneja activación, cooldowns, puntos de milagro y efectos.
    /// </summary>
    public class MiracleManager : MonoBehaviour
    {
        public static MiracleManager Instance { get; private set; }

        [Header("Configuración")]
        [Tooltip("Lista de todos los milagros disponibles")]
        public List<MiracleSO> allMiracles = new List<MiracleSO>();

        [Tooltip("Puntos de milagro iniciales")]
        public int startingMiraclePoints = 0;

        [Header("Estado Runtime")]
        [SerializeField] private int currentMiraclePoints = 0;
        [SerializeField] private Dictionary<string, float> miracleCooldowns = new Dictionary<string, float>();
        [SerializeField] private List<string> unlockedMiracles = new List<string>();
        [SerializeField] private MiracleSO activeMiracle = null;
        [SerializeField] private float activeMiracleEndTime = 0f;
        [SerializeField] private string equippedMiracleID = "";

        public string EquippedMiracleID => equippedMiracleID;

        public static event Action<MiracleSO> OnMiracleActivated;
        public static event Action<MiracleSO> OnMiracleDeactivated;
        public static event Action<MiracleSO> OnMiracleEquipped;
        public static event Action<MiracleSO> OnMiracleUnequipped;
        public static event Action<int> OnMiraclePointsChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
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
        }

        private void Update()
        {
            AdvanceCooldowns(Time.deltaTime);

            // Verificar milagro activo
            if (activeMiracle != null && Time.time >= activeMiracleEndTime)
            {
                DeactivateCurrentMiracle();
            }
        }

        /// <summary>
        /// Avanza el tiempo de los cooldowns de milagros de forma segura contra mutación de colección.
        /// </summary>
        public void AdvanceCooldowns(float deltaTime)
        {
            if (miracleCooldowns.Count > 0)
            {
                var keys = new List<string>(miracleCooldowns.Keys);
                var keysToRemove = new List<string>();
                foreach (var key in keys)
                {
                    miracleCooldowns[key] -= deltaTime;
                    if (miracleCooldowns[key] <= 0f)
                        keysToRemove.Add(key);
                }
                foreach (var key in keysToRemove)
                    miracleCooldowns.Remove(key);
            }
        }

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

        private void LoadMiraclesFromResources()
        {
            var miracles = Resources.LoadAll<MiracleSO>("Miracles");
            allMiracles.AddRange(miracles);
            allMiracles.Sort((a, b) => a.unlockLevel.CompareTo(b.unlockLevel));
        }

        private void LoadUnlockedMiracles()
        {
            // Cargar desde SaveData si existe
            if (SaveManager.Instance?.CurrentSave != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                if (save.unlockedMiracles != null)
                    unlockedMiracles = new List<string>(save.unlockedMiracles);
                currentMiraclePoints = save.miraclePoints;
                equippedMiracleID = save.equippedMiracleID ?? "";
            }
        }

        public void SaveMiracleData()
        {
            if (SaveManager.Instance?.CurrentSave != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                save.unlockedMiracles = new List<string>(unlockedMiracles);
                save.miraclePoints = currentMiraclePoints;
                save.equippedMiracleID = equippedMiracleID ?? "";
            }
        }

        /// <summary>
        /// Intenta activar un milagro.
        /// </summary>
        public bool TryActivateMiracle(string miracleID)
        {
            var miracle = allMiracles.Find(m => m.miracleID == miracleID);
            if (miracle == null)
            {
                Debug.LogWarning($"[MiracleManager] Milagro no encontrado: {miracleID}");
                return false;
            }

            // Verificar si está desbloqueado
            if (!unlockedMiracles.Contains(miracleID))
            {
                Debug.LogWarning($"[MiracleManager] Milagro no desbloqueado: {miracleID}");
                return false;
            }

            // Verificar cooldown
            if (miracleCooldowns.ContainsKey(miracleID))
            {
                Debug.LogWarning($"[MiracleManager] Milagro en cooldown: {miracleID}");
                return false;
            }

            // Verificar si ya hay uno activo (solo uno a la vez)
            if (activeMiracle != null)
            {
                Debug.LogWarning("[MiracleManager] Ya hay un milagro activo");
                return false;
            }

            // Activar
            activeMiracle = miracle;
            activeMiracleEndTime = Time.time + miracle.duration;
            miracleCooldowns[miracleID] = miracle.cooldown;

            // Aplicar efectos
            ApplyMiracleEffects(miracle, true);

            // Visual/Audio
            if (miracle.activationVFX != null)
            {
                var vfx = Instantiate(miracle.activationVFX);
                Destroy(vfx, miracle.duration);
            }
            if (miracle.activationSFX != null)
                AudioManager.Instance?.PlaySFX(miracle.activationSFX);

            Debug.Log($"[MiracleManager] Milagro activado: {miracle.miracleName} por {miracle.duration}s");
            OnMiracleActivated?.Invoke(miracle);
            return true;
        }

        private void DeactivateCurrentMiracle()
        {
            if (activeMiracle == null) return;

            ApplyMiracleEffects(activeMiracle, false);
            OnMiracleDeactivated?.Invoke(activeMiracle);
            Debug.Log($"[MiracleManager] Milagro desactivado: {activeMiracle.miracleName}");
            activeMiracle = null;
        }

        private void ApplyMiracleEffects(MiracleSO miracle, bool apply)
        {
            // Los efectos se aplican mediante multiplicadores globales
            // Otros sistemas deben consultar GetActiveMultiplier()
            // Aquí solo registramos para debug
            Debug.Log($"[MiracleManager] Efectos {(apply ? "aplicados" : "removidos")}: {miracle.miracleName}");
        }

        /// <summary>
        /// Obtiene el multiplicador activo para un tipo de efecto.
        /// </summary>
        public float GetActiveMultiplier(string effectType)
        {
            if (activeMiracle == null) return 1f;

            switch (effectType.ToLower())
            {
                case "cookspeed": return activeMiracle.cookSpeedMultiplier;
                case "movespeed": return activeMiracle.moveSpeedMultiplier;
                case "gold": return activeMiracle.goldMultiplier;
                case "xp": return activeMiracle.xpMultiplier;
                case "reputation": return activeMiracle.reputationMultiplier;
                case "ingredientcost": return 1f - activeMiracle.ingredientCostReduction;
                default: return 1f;
            }
        }

        public float GetCriticalChance()
        {
            return activeMiracle != null ? activeMiracle.criticalChance : 0f;
        }

        public bool CanReviveBurnedDish()
        {
            return activeMiracle != null && activeMiracle.revivesBurnedDish;
        }

        public bool HealsStress()
        {
            return activeMiracle != null && activeMiracle.healsStress;
        }

        /// <summary>
        /// Intenta desbloquear un milagro gastando puntos de milagro.
        /// </summary>
        public bool TryUnlockMiracle(string miracleID)
        {
            var miracle = allMiracles.Find(m => m.miracleID == miracleID);
            if (miracle == null) return false;

            if (unlockedMiracles.Contains(miracleID))
                return true; // Ya desbloqueado

            if (currentMiraclePoints < miracle.miraclePointsCost)
                return false;

            currentMiraclePoints -= miracle.miraclePointsCost;
            unlockedMiracles.Add(miracleID);
            OnMiraclePointsChanged?.Invoke(currentMiraclePoints);
            SaveMiracleData();
            
            Debug.Log($"[MiracleManager] Milagro desbloqueado: {miracle.miracleName}");
            return true;
        }

        public void AddMiraclePoints(int amount)
        {
            currentMiraclePoints += amount;
            OnMiraclePointsChanged?.Invoke(currentMiraclePoints);
            SaveMiracleData();
        }

        public bool IsUnlocked(string miracleID) => unlockedMiracles.Contains(miracleID);
        public bool IsOnCooldown(string miracleID) => miracleCooldowns.ContainsKey(miracleID);
        public float GetCooldownRemaining(string miracleID) => miracleCooldowns.TryGetValue(miracleID, out float cd) ? cd : 0f;
        public MiracleSO GetActiveMiracle() => activeMiracle;
        public float GetActiveMiracleTimeRemaining() => activeMiracle != null ? Mathf.Max(0f, activeMiracleEndTime - Time.time) : 0f;
        public int GetMiraclePoints() => currentMiraclePoints;
        public IReadOnlyList<MiracleSO> GetAllMiracles() => allMiracles;
        public IReadOnlyList<string> GetUnlockedMiracles() => unlockedMiracles;

        public bool IsMiracleActive => activeMiracle != null;

        /// <summary>
        /// Equipa un milagro como amuleto/reliquia activa del chef.
        /// </summary>
        public bool EquipMiracle(string miracleID)
        {
            if (string.IsNullOrEmpty(miracleID))
            {
                UnequipMiracle();
                return true;
            }

            var miracle = allMiracles.Find(m => m.miracleID == miracleID);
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
            OnMiracleEquipped?.Invoke(miracle);
            Debug.Log($"[MiracleManager] Milagro equipado: {miracle.miracleName}");
            return true;
        }

        /// <summary>
        /// Desequipa el milagro actualmente portado por el chef.
        /// </summary>
        public void UnequipMiracle()
        {
            if (string.IsNullOrEmpty(equippedMiracleID)) return;

            var prevMiracle = allMiracles.Find(m => m.miracleID == equippedMiracleID);
            equippedMiracleID = "";
            SaveMiracleData();
            if (prevMiracle != null) OnMiracleUnequipped?.Invoke(prevMiracle);
            Debug.Log("[MiracleManager] Milagro desequipado");
        }

        public MiracleSO GetEquippedMiracle()
        {
            if (string.IsNullOrEmpty(equippedMiracleID)) return null;
            return allMiracles.Find(m => m.miracleID == equippedMiracleID);
        }

        public void SetEquippedMiracleForTesting(string miracleID)
        {
            equippedMiracleID = miracleID ?? "";
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus) SaveMiracleData();
        }

        private void OnDestroy()
        {
            SaveMiracleData();
        }
    }
}