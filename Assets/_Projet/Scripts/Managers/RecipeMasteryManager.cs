using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// Administrador canónico del Sistema de Maestría Culinaria de Villa del Chef (5 Estrellas).
    /// Basado estrictamente en servicios exitosos pagados por comensales reales.
    /// Umbrales acumulados: 0 -> 0 | 1★ -> 3 | 2★ -> 8 | 3★ -> 15 | 4★ -> 25 | 5★ -> 40.
    /// </summary>
    public class RecipeMasteryManager : MonoBehaviour
    {
        private static RecipeMasteryManager _instance;
        public static RecipeMasteryManager Instance
        {
            get
            {
                if (_instance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = UnityEngine.Object.FindAnyObjectByType<RecipeMasteryManager>();
#else
                    _instance = UnityEngine.Object.FindObjectOfType<RecipeMasteryManager>();
#endif
                    if (_instance == null)
                    {
                        var go = new GameObject("RecipeMasteryManager");
                        _instance = go.AddComponent<RecipeMasteryManager>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        // Umbrales canónicos de servicios exitosos acumulados
        public static readonly int[] CumulativeThresholds = new int[] { 0, 3, 8, 15, 25, 40 };

        [System.Serializable]
        public class RecipeMasteryRecord
        {
            public string recipeID;
            public int successfulServings;
            public int masteryStars;
        }

        private Dictionary<string, RecipeMasteryRecord> records = new Dictionary<string, RecipeMasteryRecord>();
        // Token defensivo para evitar duplicación de acreditación por comensal/pedido
        private HashSet<string> processedTransactionTokens = new HashSet<string>();
        private SaveManager boundSaveManager;
        private SaveData loadedSave;

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnDestroy()
        {
            UnbindSaveManager();
            if (_instance == this) _instance = null;
        }

        private void Start()
        {
            LoadFromSave();
            BindSaveManager();
        }

        private static SaveManager ResolveSaveManager()
        {
            SaveManager manager = SaveManager.ExistingInstance;
            if (manager == null) manager = SaveManager.Instance;
            return manager;
        }

        private void BindSaveManager()
        {
            UnbindSaveManager();
            boundSaveManager = ResolveSaveManager();
            if (boundSaveManager != null) boundSaveManager.OnLoadGame += HandleSaveLoaded;
        }

        private void UnbindSaveManager()
        {
            if (boundSaveManager != null) boundSaveManager.OnLoadGame -= HandleSaveLoaded;
            boundSaveManager = null;
        }

        // QG-13: al cargar una partida se rehidratan las estrellas y se reevalúan las
        // recetas dependientes de maestría una vez que los datos ya están disponibles.
        private void HandleSaveLoaded(SaveData save)
        {
            // El catálogo aún podría pertenecer a la partida anterior.
            // RecipeManager reconstruye los desbloqueos en su propio callback.
            HydrateRecords(save);
        }

        public void LoadFromSave()
        {
            LoadFromSaveData(SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null);
        }

        /// <summary>
        /// Rehidrata desde una fuente explícita. Filas duplicadas de partidas antiguas
        /// se colapsan conservadoramente usando el mayor progreso observado; sumarlas
        /// otorgaría estrellas o recompensas que el jugador no obtuvo realmente.
        /// </summary>
        internal void HydrateRecords(SaveData save)
        {
            records.Clear();
            processedTransactionTokens.Clear();
            ReadRecords(save, records);
            loadedSave = save;
        }

        public void LoadFromSaveData(SaveData save)
        {
            HydrateRecords(save);
            // QG-13: las estrellas ya están hidratadas; recetas que dependen de maestría
            // pueden desbloquearse aunque RecipeManager.Start haya corrido antes.
            // La carga no anuncia recetas ya conocidas: solo sincroniza desbloqueos.
            RecipeManager recipeManager = RecipeManager.Instance;
            if (recipeManager != null) recipeManager.EvaluateMasteryUnlocks(false);
        }

        private static void ReadRecords(SaveData save, Dictionary<string, RecipeMasteryRecord> records)
        {
            if (save != null && save.recipeMastery != null)
            {
                foreach (var entry in save.recipeMastery)
                {
                    if (entry == null || string.IsNullOrEmpty(entry.recipeID)) continue;

                    // Solo las filas antiguas sin lotes usaban preparaciones como servicios.
                    int servings = Mathf.Max(0, entry.successfulServings > 0 || entry.completedBatches > 0
                        ? entry.successfulServings : entry.preparationCount);
                    if (records.TryGetValue(entry.recipeID, out RecipeMasteryRecord existing))
                    {
                        existing.successfulServings = Mathf.Max(existing.successfulServings, servings);
                        existing.masteryStars = CalculateStarsFromServings(existing.successfulServings);
                        continue;
                    }

                    records[entry.recipeID] = new RecipeMasteryRecord
                    {
                        recipeID = entry.recipeID,
                        successfulServings = servings,
                        masteryStars = CalculateStarsFromServings(servings)
                    };
                }
            }
        }

        internal static int TotalStarsForSave(SaveData save)
        {
            // Misiones puede cargar antes que maestría, incluso al cambiar de partida.
            if (_instance != null && ReferenceEquals(_instance.loadedSave, save))
                return _instance.GetTotalMasteryStars();
            var snapshot = new Dictionary<string, RecipeMasteryRecord>();
            ReadRecords(save, snapshot);
            return SumStars(snapshot);
        }

        internal static int StarsForSave(SaveData save, string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return 0;
            if (_instance != null && ReferenceEquals(_instance.loadedSave, save))
                return _instance.GetStars(recipeID);
            var snapshot = new Dictionary<string, RecipeMasteryRecord>();
            ReadRecords(save, snapshot);
            return snapshot.TryGetValue(recipeID, out var rec) && rec != null ? rec.masteryStars : 0;
        }

        internal static int MasteredCountForSave(SaveData save)
        {
            if (_instance != null && ReferenceEquals(_instance.loadedSave, save))
                return _instance.GetMasteredRecipesCount();
            var snapshot = new Dictionary<string, RecipeMasteryRecord>();
            ReadRecords(save, snapshot);
            int count = 0;
            foreach (var kvp in snapshot)
            {
                if (kvp.Value != null && kvp.Value.masteryStars >= 5) count++;
            }
            return count;
        }

        /// <summary>
        /// Calcula la cantidad de estrellas (0 a 5) basada en los umbrales acumulados canónicos.
        /// </summary>
        public static int CalculateStarsFromServings(int servings)
        {
            if (servings >= CumulativeThresholds[5]) return 5;
            if (servings >= CumulativeThresholds[4]) return 4;
            if (servings >= CumulativeThresholds[3]) return 3;
            if (servings >= CumulativeThresholds[2]) return 2;
            if (servings >= CumulativeThresholds[1]) return 1;
            return 0;
        }

        /// <summary>
        /// Cantidad de servicios totales acumulados requeridos para la siguiente estrella.
        /// Retorna el umbral de la estrella actual si ya es nivel 5.
        /// </summary>
        public static int GetRequiredServingsForNextStar(int currentStars)
        {
            if (currentStars >= 5) return CumulativeThresholds[5];
            return CumulativeThresholds[currentStars + 1];
        }

        public int GetServings(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return 0;
            return records.TryGetValue(recipeID, out var rec) ? rec.successfulServings : 0;
        }

        public int GetStars(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return 0;
            return records.TryGetValue(recipeID, out var rec) ? rec.masteryStars : 0;
        }

        public bool IsRecipeMastered(string recipeID)
        {
            return GetStars(recipeID) >= 5;
        }

        /// <summary>
        /// Progreso normalizado (0.0 a 1.0) hacia la siguiente estrella.
        /// </summary>
        public float GetProgressToNextStar(string recipeID)
        {
            int servings = GetServings(recipeID);
            int currentStars = CalculateStarsFromServings(servings);
            if (currentStars >= 5) return 1.0f;

            int prevThreshold = CumulativeThresholds[currentStars];
            int nextThreshold = CumulativeThresholds[currentStars + 1];
            int range = nextThreshold - prevThreshold;
            if (range <= 0) return 1.0f;

            return Mathf.Clamp01((float)(servings - prevThreshold) / range);
        }

        /// <summary>
        /// Retorna la suma total de estrellas acumuladas en todas las recetas conocidas.
        /// Este valor es PERMANENTE y se utiliza como requisito para expansiones territoriales.
        /// </summary>
        public int GetTotalMasteryStars() => SumStars(records);

        private static int SumStars(Dictionary<string, RecipeMasteryRecord> records)
        {
            int total = 0;
            foreach (var kvp in records)
            {
                if (kvp.Value != null)
                {
                    total += kvp.Value.masteryStars;
                }
            }
            return total;
        }

        public int GetMasteredRecipesCount()
        {
            int count = 0;
            foreach (var kvp in records)
            {
                if (kvp.Value != null && kvp.Value.masteryStars >= 5)
                {
                    count++;
                }
            }
            return count;
        }

        // ==========================================
        // BONIFICACIONES POR ESTRELLA (BALANCE CANÓNICO)
        // ==========================================

        /// <summary>
        /// ★☆☆☆☆ (Aprendiz - 3 servicios): +5% monedas por servicio exitoso.
        /// </summary>
        public float GetCoinBonusMultiplier(string recipeID)
        {
            return GetStars(recipeID) >= 1 ? 0.05f : 0f;
        }

        /// <summary>
        /// ★☆☆☆☆ (Aprendiz - 3 servicios): +5% experiencia de chef por servicio exitoso.
        /// </summary>
        public float GetXPBonusMultiplier(string recipeID)
        {
            return GetStars(recipeID) >= 1 ? 0.05f : 0f;
        }

        /// <summary>
        /// ★★☆☆☆ (Conocedor - 8 servicios): -5% en el tiempo base de cocción (multiplicador 0.95x).
        /// </summary>
        public float GetCookTimeMultiplier(string recipeID)
        {
            return GetStars(recipeID) >= 2 ? 0.95f : 1.0f;
        }

        /// <summary>
        /// ★★★☆☆ (Experimentado - 15 servicios): Otorga +1 porción adicional por preparación si hay espacio libre en el mostrador.
        /// </summary>
        public bool HasBonusPortion(string recipeID)
        {
            return GetStars(recipeID) >= 3;
        }

        /// <summary>
        /// ★★★★☆ (Especialista - 25 servicios): +10% de propina adicional en comensales satisfechos.
        /// </summary>
        public float GetTipBonusMultiplier(string recipeID)
        {
            return GetStars(recipeID) >= 4 ? 0.10f : 0f;
        }

        /// <summary>
        /// ★★★★☆ (Especialista - 25 servicios): +1 reputación extra por servicio impecable.
        /// </summary>
        public int GetBonusReputation(string recipeID)
        {
            return GetStars(recipeID) >= 4 ? 1 : 0;
        }

        // ==========================================
        // REGISTRO DE SERVICIOS Y PROGRESIÓN
        // ==========================================

        /// <summary>
        /// Registra un servicio exitoso y pagado. Punto canónico de acreditación de maestría.
        /// </summary>
        /// <param name="recipeID">Identificador de la receta.</param>
        /// <param name="transactionToken">Token opcional para evitar duplicados del mismo comensal.</param>
        public bool RecordSuccessfulServing(string recipeID, string transactionToken = null)
        {
            if (string.IsNullOrEmpty(recipeID)) return false;

            if (!string.IsNullOrEmpty(transactionToken))
            {
                if (processedTransactionTokens.Contains(transactionToken))
                {
                    Debug.LogWarning($"[RecipeMasteryManager] Token de servicio ya procesado: {transactionToken}. Ignorando duplicado.");
                    return false;
                }
                processedTransactionTokens.Add(transactionToken);
            }

            if (!records.TryGetValue(recipeID, out var record))
            {
                record = new RecipeMasteryRecord
                {
                    recipeID = recipeID,
                    successfulServings = 0,
                    masteryStars = 0
                };
                records[recipeID] = record;
            }

            record.successfulServings++;
            int previousStars = record.masteryStars;
            int newStars = CalculateStarsFromServings(record.successfulServings);

            if (newStars > previousStars)
            {
                record.masteryStars = newStars;
                OnStarUpgraded(recipeID, newStars);
            }

            SyncToSave();
            return true;
        }

        /// <summary>
        /// Registra la preparación física de un plato en cocina para propósitos de estadísticas y compatibilidad.
        /// </summary>
        public void RecordDishPrepared(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return;
        }

        private void OnStarUpgraded(string recipeID, int newStars)
        {
            string starVisual = new string('★', newStars) + new string('☆', 5 - newStars);
            string rankTitle = GetRankTitle(newStars);
            Debug.Log($"[RecipeMasteryManager] ⭐ ¡MAESTRÍA ASCENDIDA! {recipeID} alcanzó {starVisual} ({rankTitle})");

            GameEvents.TriggerRecipeMasteryUpgraded(recipeID, newStars);
            GameEvents.TriggerQuestProgressMade(QuestType.ReachRecipeStars, recipeID, newStars);
            GameEvents.TriggerQuestProgressMade(QuestType.ReachTotalMasteryStars, "", GetTotalMasteryStars());

            if (newStars >= 5)
            {
                GameEvents.TriggerQuestProgressMade(QuestType.MasterRecipe, recipeID, 1);
            }

            // Notificación visual flotante
            if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(
                $"⭐ ¡Dominio {starVisual}!\n{rankTitle}",
                Vector3.up * 1.5f,
                new Color(0.38f, 0.20f, 0.06f)
            );

            // Re-evaluar recetas dependientes que pudieran haberse desbloqueado por esta maestría
            if (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null) recipeManagerRef.EvaluateMasteryUnlocks();
        }

        public static string GetRankTitle(int stars)
        {
            switch (stars)
            {
                case 1: return "Aprendiz (+5% Oro/XP)";
                case 2: return "Conocedor (-5% Tiempo)";
                case 3: return "Experimentado (+1 Porción Extra)";
                case 4: return "Especialista (+10% Propina / +1 Rep)";
                case 5: return "Maestro Culinario (Badge de Honor)";
                default: return "Sin Dominio";
            }
        }

        public void PopulateSaveData(SaveData data)
        {
            if (data == null) return;
            if (data.recipeMastery == null) data.recipeMastery = new List<RecipeMasteryEntry>();
            // RecipeManager actualiza los lotes directamente, incluso después de hidratar
            // y para recetas que todavía no tienen ningún servicio.
            var entries = new Dictionary<string, RecipeMasteryEntry>();
            foreach (var row in data.recipeMastery)
            {
                if (row == null || string.IsNullOrEmpty(row.recipeID)) continue;
                if (!entries.TryGetValue(row.recipeID, out var existing))
                    entries.Add(row.recipeID, row);
                else
                {
                    existing.completedBatches = Mathf.Max(existing.completedBatches, row.completedBatches);
                    existing.preparationCount = Mathf.Max(existing.preparationCount, row.preparationCount);
                }
            }

            foreach (var kvp in records)
            {
                if (kvp.Value != null)
                {
                    if (!entries.TryGetValue(kvp.Key, out var row))
                        entries[kvp.Key] = row = new RecipeMasteryEntry { recipeID = kvp.Key };
                    row.successfulServings = kvp.Value.successfulServings;
                    if (row.completedBatches == 0)
                        row.preparationCount = row.successfulServings; // compatibilidad v4
                    row.masteryStars = kvp.Value.masteryStars;
                }
            }
            data.recipeMastery.Clear();
            data.recipeMastery.AddRange(entries.Values);
        }

        private void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                PopulateSaveData(SaveManager.Instance.CurrentSave);
                SaveManager.Instance.MarkDirty();
            }
        }

        public List<RecipeMasteryRecord> GetAllRecords()
        {
            return new List<RecipeMasteryRecord>(records.Values);
        }
    }
}
