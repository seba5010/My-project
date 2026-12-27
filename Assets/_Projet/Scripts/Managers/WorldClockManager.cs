using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Managers
{
    public enum MealTimeInterval
    {
        Madrugada = 0,   // 00:00 - 05:59 (Tranquilidad, baja afluencia)
        Desayuno = 1,    // 06:00 - 10:59 (Desayuno campesino, masas, té/café)
        Prealmuerzo = 2, // 11:00 - 11:59 (Preparación y aperitivos rápidos)
        Almuerzo = 3,    // 12:00 - 15:59 (Pico de demanda: platos de olla, cazuelas, pastel de choclo)
        Once = 4,        // 16:00 - 19:29 (Tradición chilena: té, completos, empanadas, sopaipillas)
        Cena = 5,        // 19:30 - 22:59 (Parrillas, asados, mariscos, reuniones familiares)
        Noche = 6        // 23:00 - 23:59 (Cierre de caja, limpieza y preparaciones nocturnas)
    }

    public class WorldClockManager : MonoBehaviour
    {
        public static WorldClockManager Instance { get; private set; }

        [Header("Configuración Temporal")]
        public const float RealSecondsPerFullDay = 1200f;
        public const float RealSecondsPerGameMinuteDefault = RealSecondsPerFullDay / 1440f;

        [Tooltip("Segundos reales por minuto de juego (0.8333s = exactamente 20 minutos reales por día completo)")]
        public float realSecondsPerGameMinute = RealSecondsPerGameMinuteDefault;

        [Tooltip("Pausa el reloj del mundo (útil durante tutoriales o modales bloqueantes)")]
        public bool isClockPaused = false;

        [Header("Estado Actual del Reloj")]
        [SerializeField] private int currentMinutesOfDay = 540; // 09:00 AM (Pleno Día Soleado) inicio por defecto
        [SerializeField] private int currentDay = 1;
        [SerializeField] private MealTimeInterval currentInterval = MealTimeInterval.Desayuno;

        public int CurrentHour => currentMinutesOfDay / 60;
        public int CurrentMinute => currentMinutesOfDay % 60;
        public int CurrentMinutesOfDay => currentMinutesOfDay;
        public float NormalizedDayTime => (float)currentMinutesOfDay / 1440f; // 0.0 a 1.0
        public int DayOfPlaythrough => currentDay;
        public DayOfWeek CurrentDayOfWeek => (DayOfWeek)((currentDay - 1) % 7);

        /// <summary>
        /// Mes actual (1-12) basado en día de juego (30 días por mes aprox, hemisferio sur).
        /// Día 1 = 1 de Enero (verano).
        /// </summary>
        public int CurrentMonth => Mathf.Clamp(((currentDay - 1) / 30) + 1, 1, 12);

        public MealTimeInterval CurrentInterval => currentInterval;
        public bool IsNightTime => CurrentHour >= 20 || CurrentHour < 6;

        public string CurrentIntervalName => GetIntervalDisplayName(currentInterval);

        [Header("Menú Especial del Día (1 a 3 platos recomendados)")]
        public List<string> dailyMenuSpecials = new List<string>();

        private float minuteTimer = 0f;
        private SaveManager boundSaveManager;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            if (Instance == this)
            {
                BindSaveManager();
            }
        }

        private void OnDisable()
        {
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= HandleSaveLoaded;
                boundSaveManager = null;
            }
        }

        private void OnDestroy()
        {
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= HandleSaveLoaded;
                boundSaveManager = null;
            }
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            BindSaveManager();
            ReloadFromSave();
            StartCoroutine(InitializeMenuSpecials());
        }

        private void BindSaveManager()
        {
            var save = SaveManager.Instance;
            if (save == boundSaveManager) return;
            if (boundSaveManager != null) boundSaveManager.OnLoadGame -= HandleSaveLoaded;
            boundSaveManager = save;
            if (boundSaveManager != null) boundSaveManager.OnLoadGame += HandleSaveLoaded;
        }

        private void HandleSaveLoaded(SaveData _)
        {
            ReloadFromSave();
        }

        public void ReloadFromSave()
        {
            isClockPaused = false;
            minuteTimer = 0f;
            LoadClockFromSave();
            EvaluateInterval(suppressEvents: true);
            GameEvents.TriggerClockTick(CurrentHour, CurrentMinute, CurrentIntervalName);
        }

        public bool ShouldTickClock()
        {
            if (isClockPaused || PauseMenuUI.IsPaused || Time.timeScale <= 0f || realSecondsPerGameMinute <= 0f ||
                VillaDelChef.Managers.TutorialManager.IsAwaitingAcknowledge ||
                VillaDelChef.Managers.TutorialManager.IsTutorialInProgress)
            {
                return false;
            }

            string activeScene = SceneManager.GetActiveScene().name;
            return !string.Equals(activeScene, "00_Boot", StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(activeScene, "01_MainMenu", StringComparison.OrdinalIgnoreCase) &&
                   !string.Equals(activeScene, "03_Prologue", StringComparison.OrdinalIgnoreCase);
        }

        private IEnumerator InitializeMenuSpecials()
        {
            while (RecipeManager.Instance == null || !RecipeManager.Instance.IsInitialized) yield return null;
            EnsureDailyMenuSpecials();
        }

        private void Update()
        {
            if (!ShouldTickClock()) return;

            minuteTimer += Time.deltaTime;
            if (minuteTimer >= realSecondsPerGameMinute)
            {
                minuteTimer -= realSecondsPerGameMinute;
                AdvanceGameMinute();
            }
        }

        public void AdvanceGameMinute()
        {
            currentMinutesOfDay++;
            if (currentMinutesOfDay >= 1440)
            {
                currentMinutesOfDay = 0;
                currentDay++;
                EnsureDailyMenuSpecials(forceRefresh: true);
                SyncToSave();
                GameEvents.TriggerNewDay(currentDay);
            }

            EvaluateInterval(suppressEvents: false);
            GameEvents.TriggerClockTick(CurrentHour, CurrentMinute, CurrentIntervalName);
        }

        private void EvaluateInterval(bool suppressEvents)
        {
            int hour = CurrentHour;
            MealTimeInterval newInterval;

            if (hour >= 0 && hour < 6)
            {
                newInterval = MealTimeInterval.Madrugada;
            }
            else if (hour >= 6 && hour < 11)
            {
                newInterval = MealTimeInterval.Desayuno;
            }
            else if (hour == 11)
            {
                newInterval = MealTimeInterval.Prealmuerzo;
            }
            else if (hour >= 12 && hour < 16)
            {
                newInterval = MealTimeInterval.Almuerzo;
            }
            else if (hour >= 16 && (hour < 19 || (hour == 19 && CurrentMinute < 30)))
            {
                newInterval = MealTimeInterval.Once;
            }
            else if ((hour == 19 && CurrentMinute >= 30) || (hour >= 20 && hour < 23))
            {
                newInterval = MealTimeInterval.Cena;
            }
            else
            {
                newInterval = MealTimeInterval.Noche;
            }

            if (newInterval != currentInterval)
            {
                currentInterval = newInterval;
                if (!suppressEvents)
                {
                    GameEvents.TriggerMealIntervalChanged(CurrentIntervalName);
                    Debug.Log($"[WorldClockManager] Transición de franja horaria a: {CurrentIntervalName} (Día {currentDay}, {CurrentHour:D2}:{CurrentMinute:D2})");
                    SyncToSave();
                }
            }
        }

        public float GetInflowMultiplier()
        {
            switch (currentInterval)
            {
                case MealTimeInterval.Madrugada: return 0.3f;
                case MealTimeInterval.Desayuno: return 1.0f;
                case MealTimeInterval.Prealmuerzo: return 0.8f;
                case MealTimeInterval.Almuerzo: return 1.5f;
                case MealTimeInterval.Once: return 1.3f;
                case MealTimeInterval.Cena: return 1.4f;
                case MealTimeInterval.Noche: return 0.4f;
                default: return 1.0f;
            }
        }

        public List<string> GetRecommendedRecipesForCurrentInterval()
        {
            return GetRecommendedRecipes(currentInterval);
        }

        public static List<string> GetRecommendedRecipes(MealTimeInterval interval)
        {
            var list = new List<string>();
            switch (interval)
            {
                case MealTimeInterval.Desayuno:
                    list.Add("rec_pan_amasado");
                    list.Add("rec_hallulla");
                    list.Add("rec_dobladitas");
                    list.Add("rec_ave_palta");
                    break;
                case MealTimeInterval.Almuerzo:
                    list.Add("rec_cazuela");
                    list.Add("rec_pastel_choclo");
                    list.Add("rec_charquican");
                    list.Add("rec_porotos_granados");
                    list.Add("rec_carbonada");
                    break;
                case MealTimeInterval.Once:
                    list.Add("rec_completo_italiano");
                    list.Add("rec_sopaipillas");
                    list.Add("rec_churrasco_italiano");
                    list.Add("rec_empanada_pino");
                    list.Add("rec_mote_huesillos");
                    break;
                case MealTimeInterval.Cena:
                    list.Add("rec_asado_parrillero");
                    list.Add("rec_salmon_grill");
                    list.Add("rec_pescado_frito");
                    list.Add("rec_lentejas_con_longaniza");
                    list.Add("rec_costillar_de_cerdo");
                    break;
                default:
                    list.Add("rec_completo_italiano");
                    list.Add("rec_empanada_pino");
                    break;
            }
            return list;
        }

        public void EnsureDailyMenuSpecials(bool forceRefresh = false)
        {
            var recipes = RecipeManager.Instance;
            if (recipes == null || !recipes.IsInitialized) return;
            var selected = new List<string>();
            if (!forceRefresh && dailyMenuSpecials != null)
            {
                foreach (string id in dailyMenuSpecials)
                    if (selected.Count < 3 && !selected.Contains(id) && recipes.IsRecipeOrderable(recipes.GetRecipeByID(id), false)) selected.Add(id);
            }
            if (selected.Count == 0)
                foreach (string id in GetRecommendedRecipesForCurrentInterval())
                    if (selected.Count < 3 && !selected.Contains(id) && recipes.IsRecipeOrderable(recipes.GetRecipeByID(id), false)) selected.Add(id);
            if (selected.Count == 0)
                foreach (var recipe in recipes.GetAvailableMenuRecipes())
                    if (selected.Count < 3 && recipes.IsRecipeOrderable(recipe, false) && !selected.Contains(recipe.recipeID)) selected.Add(recipe.recipeID);

            bool changed = dailyMenuSpecials == null || dailyMenuSpecials.Count != selected.Count;
            if (!changed) for (int i = 0; i < selected.Count; i++) if (dailyMenuSpecials[i] != selected[i]) { changed = true; break; }
            if (!changed) return;
            dailyMenuSpecials = selected;
            SyncToSave();
        }

        public bool IsDailySpecial(string recipeID)
        {
            var recipes = RecipeManager.Instance;
            return dailyMenuSpecials != null && dailyMenuSpecials.Contains(recipeID) && recipes != null && recipes.IsRecipeOrderable(recipes.GetRecipeByID(recipeID), false);
        }

        public static string GetIntervalDisplayName(MealTimeInterval interval)
        {
            switch (interval)
            {
                case MealTimeInterval.Madrugada: return "Madrugada (00:00 - 05:59)";
                case MealTimeInterval.Desayuno: return "Desayuno (06:00 - 10:59)";
                case MealTimeInterval.Prealmuerzo: return "Prealmuerzo (11:00 - 11:59)";
                case MealTimeInterval.Almuerzo: return "Almuerzo (12:00 - 15:59)";
                case MealTimeInterval.Once: return "Once Chilena (16:00 - 19:29)";
                case MealTimeInterval.Cena: return "Cena (19:30 - 22:59)";
                case MealTimeInterval.Noche: return "Noche (23:00 - 23:59)";
                default: return "Horario Habitual";
            }
        }

        public string GetFormattedTimeString()
        {
            return $"{CurrentHour:D2}:{CurrentMinute:D2}";
        }

        private void LoadClockFromSave()
        {
            if (SaveManager.Instance == null || SaveManager.Instance.CurrentSave == null) return;

            var save = SaveManager.Instance.CurrentSave;

            // El día canónico es gameDay; currentDay se conserva por compatibilidad
            // con sistemas narrativos y de temporadas que aún lo consultan.
            int savedDay = save.gameDay > 0
                ? save.gameDay
                : (save.currentDay > 0 ? save.currentDay : 1);

            // 00:00 es una hora válida. Solo las partidas antiguas que no tienen
            // worldClockInitialized O que tengan gameTimeMinutes < 0 pueden haber
            // quedado en 0 por un campo ausente. Si minutes == 0 y worldClockInitialized
            // es true, es 00:00 medianoche y se conserva.
            int minutes = save.gameTimeMinutes;
            if (minutes < 0 || (!save.worldClockInitialized && minutes == 0))
            {
                minutes = DeriveLegacyMinutes(save, savedDay);
            }

            currentMinutesOfDay = Mathf.Clamp(minutes, 0, 1439);
            currentDay = Mathf.Max(1, savedDay);

            if (save.dailyMenuSpecialRecipeIDs != null && save.dailyMenuSpecialRecipeIDs.Count > 0)
            {
                dailyMenuSpecials = new List<string>(save.dailyMenuSpecialRecipeIDs);
            }
            else
            {
                dailyMenuSpecials = new List<string>();
            }

            // Migración en memoria: a partir de ahora el reloj ya tiene un valor
            // explícito y una partida guardada a medianoche se restaurará como 00:00.
            if (!save.worldClockInitialized) SyncToSave();
        }

        /// <summary>
        /// Recupera una hora aproximada de partidas anteriores al reloj canónico.
        /// dayTimeSeconds representa segundos reales dentro de un día de 15 minutos
        /// (900 s); si no hay información suficiente se usa 09:00 como valor seguro.
        /// </summary>
        private static int DeriveLegacyMinutes(SaveData save, int savedDay)
        {
            if (save != null && save.dayTimeSeconds > 0f)
            {
                float normalized = Mathf.Repeat(save.dayTimeSeconds / 900f, 1f);
                int derived = Mathf.RoundToInt(normalized * 1440f) % 1440;
                if (derived > 0 || savedDay > 1) return derived;
            }

            return 540; // 09:00 AM
        }

        public void SyncToSave()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                save.gameTimeMinutes = currentMinutesOfDay;
                save.gameDay = currentDay;
                // Mantener los campos legacy sincronizados para temporadas, narrativa
                // y cualquier sistema que todavía lea currentDay/dayTimeSeconds.
                save.currentDay = currentDay;
                save.dayTimeSeconds = (currentMinutesOfDay / 1440f) * RealSecondsPerFullDay;
                save.worldClockInitialized = true;
                save.dailyMenuSpecialRecipeIDs = new List<string>(dailyMenuSpecials);
                SaveManager.Instance.MarkDirty();
            }
        }
    }
}
