using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Customers;
using VillaDelChef.Save;
using VillaDelChef.Building;
using VillaDelChef.Progression;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Postal capturada por el jugador (VC-E24, MX-14).
    /// Estructura de datos serializable para persistencia en SaveData.
    /// </summary>
    [Serializable]
    public struct AlbumPostal
    {
        public string postalId;           // ej. "postal_levelup_15_day20"
        public string layoutHash;         // Hash del layout de la casona (GridManager state)
        public string screenshotPath;     // Ruta opcional a screenshot (consentimiento jugador)
        public long dayCaptured;          // Día de juego (WorldClockManager.DayOfPlaythrough)
        public string caption;            // Texto es-CL autorado offline
        public string identityStyle;      // Estilo de identidad al momento (RestaurantStyle.ToString())
    }

    /// <summary>
    /// Servicio de Álbum de Postales (VC-E24, MX-14).
    /// Captura postales del restaurante con layout hash + screenshot opcional (consentimiento).
    /// Máximo 1 postal por día, solo si hay hito (nivel, maestría 5★, identidad nueva, expansión).
    /// Persiste en SaveData.albumPostals (migración v13).
    /// </summary>
    public class AlbumService : MonoBehaviour
    {
        public static AlbumService Instance { get; private set; }

        private const int MAX_POSTALS = 50;           // Capacidad total del álbum
        private const int MAX_PER_DAY = 1;            // Máximo 1 postal por día
        private List<AlbumPostal> _postals = new List<AlbumPostal>();
        private long _lastCaptureDay = -1;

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
                return;
            }
        }

        private void Start()
        {
            SubscribeToEvents();
            HydrateFromSave();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            // Registrar callbacks de guardado/carga
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame += OnSaveGame;
                SaveManager.Instance.OnLoadGame += OnLoadGame;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame -= OnSaveGame;
                SaveManager.Instance.OnLoadGame -= OnLoadGame;
            }
        }

        private void HydrateFromSave()
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null) return;

            // Migración v12 → v13: inicializar albumPostals si no existe
            if (save.saveVersion < 13)
            {
                if (save.albumPostals == null)
                {
                    save.albumPostals = new List<AlbumPostal>();
                }
                Debug.Log("[AlbumService] Migración v13: albumPostals inicializado.");
            }

            if (save.albumPostals != null)
            {
                _postals = new List<AlbumPostal>(save.albumPostals);
            }

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            _lastCaptureDay = currentDay;
            foreach (var p in _postals)
            {
                if (p.dayCaptured == currentDay) _lastCaptureDay = currentDay;
            }

            Debug.Log($"[AlbumService] Hidratadas {_postals.Count} postales. Última captura día: {_lastCaptureDay}");
        }

        // ==================== PUBLIC API ====================

        /// <summary>
        /// Verifica si se puede capturar una postal hoy.
        /// Condiciones: máx 1/día, y debe haber un hito (nivel, maestría 5★, identidad, expansión, tradicional, comunidad).
        /// </summary>
        public bool CanCaptureToday(out string reason)
        {
            reason = string.Empty;

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            // Límite diario
            if (_lastCaptureDay == currentDay)
            {
                reason = "Ya capturaste una postal hoy. Vuelve mañana.";
                return false;
            }

            // Debe haber un hito calificable
            if (!HasQualifyingMilestoneToday())
            {
                reason = "No hay hitos destacados hoy para capturar. Sube de nivel, logra una maestría 5★, desbloquea una identidad o expande la casona.";
                return false;
            }

            // Capacidad total
            if (_postals.Count >= MAX_POSTALS)
            {
                reason = "El álbum está lleno (50 postales).";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Captura una postal: genera layout hash + screenshot opcional.
        /// </summary>
        public AlbumPostal? CapturePostal(bool includeScreenshot = false)
        {
            if (!CanCaptureToday(out string reason))
            {
                Debug.LogWarning($"[AlbumService] No se puede capturar: {reason}");
                return null;
            }

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            // Generar layout hash del estado actual de la casona
            string layoutHash = GenerateLayoutHash();

            // Capturar screenshot opcional (consentimiento jugador)
            string screenshotPath = null;
            if (includeScreenshot)
            {
                screenshotPath = CaptureScreenshot(currentDay);
            }

            // Generar caption basado en hito del día
            string caption = GenerateCaptionForToday();
            string identityStyle = GetCurrentIdentityStyle();

            var postal = new AlbumPostal
            {
                postalId = $"postal_{GeneratePostalTypeSuffix()}_{currentDay}_{UnityEngine.Random.Range(1000, 9999)}",
                layoutHash = layoutHash,
                screenshotPath = screenshotPath,
                dayCaptured = currentDay,
                caption = caption,
                identityStyle = identityStyle
            };

            _postals.Insert(0, postal); // Más recientes al principio

            // Mantener límite total
            while (_postals.Count > MAX_POSTALS)
            {
                _postals.RemoveAt(_postals.Count - 1);
            }

            _lastCaptureDay = currentDay;
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();

            Debug.Log($"[AlbumService] 📸 Postal capturada: {postal.postalId} - \"{caption}\"");
            return postal;
        }

        /// <summary>
        /// Obtiene todas las postales en orden cronológico (más antiguas primero).
        /// </summary>
        public List<AlbumPostal> GetPostals()
        {
            var result = new List<AlbumPostal>(_postals);
            result.Reverse(); // Cronológico: más antigua primero
            return result;
        }

        /// <summary>
        /// Obtiene postales en orden inverso (más recientes primero, para UI).
        /// </summary>
        public List<AlbumPostal> GetPostalsReverse()
        {
            return new List<AlbumPostal>(_postals);
        }

        /// <summary>
        /// Obtiene una postal por ID.
        /// </summary>
        public AlbumPostal? GetPostal(string postalId)
        {
            foreach (var p in _postals)
            {
                if (p.postalId == postalId) return p;
            }
            return null;
        }

        /// <summary>
        /// Elimina una postal del álbum.
        /// </summary>
        public bool DeletePostal(string postalId)
        {
            int removed = _postals.RemoveAll(p => p.postalId == postalId);
            if (removed > 0)
            {
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                Debug.Log($"[AlbumService] Postal {postalId} eliminada.");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Fuerza captura de prueba (solo testing).
        /// </summary>
        public AlbumPostal? ForceCaptureTestPostal(string milestoneType = "test")
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            string layoutHash = GenerateLayoutHash();
            string caption = GetTestCaption(milestoneType);
            string identityStyle = GetCurrentIdentityStyle();

            var postal = new AlbumPostal
            {
                postalId = $"postal_test_{milestoneType}_{currentDay}_{UnityEngine.Random.Range(1000, 9999)}",
                layoutHash = layoutHash,
                screenshotPath = null,
                dayCaptured = currentDay,
                caption = caption,
                identityStyle = identityStyle
            };

            _postals.Insert(0, postal);
            while (_postals.Count > MAX_POSTALS) _postals.RemoveAt(_postals.Count - 1);
            _lastCaptureDay = currentDay;
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();

            return postal;
        }

        // ==================== INTERNAL: CAPTURA Y GENERACIÓN ====================

        private bool HasQualifyingMilestoneToday()
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            var mastery = RecipeMasteryManager.Instance;
            var identity = RestaurantIdentityEvaluator.Instance;
            var expansionMgr = ExpansionManager.Instance;
            var progression = ProgressionManager.Instance;

            // 1. Subida de nivel hoy (verificar si level cambió respecto a ayer)
            if (save != null && progression != null)
            {
                int currentLevel = progression.CurrentLevel;
                string flagKey = $"album_notified_level_{currentLevel}";
                bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                if (!alreadyNotified && currentLevel > 1)
                {
                    // Verificar si subió hoy (heurística: si no se notificó antes)
                    return true;
                }
            }

            // 2. Maestría 5★ alcanzada hoy
            if (mastery != null && save != null)
            {
                foreach (var rec in mastery.GetAllRecords())
                {
                    if (rec.masteryStars >= 5 && rec.successfulServings > 0)
                    {
                        string flagKey = $"album_notified_mastery5_{rec.recipeID}";
                        bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                        if (!alreadyNotified) return true;
                    }
                }
            }

            // 3. Nueva identidad desbloqueada
            if (identity != null && save != null)
            {
                var currentIdentity = identity.GetIdentity();
                if (currentIdentity.dominantStyle != RestaurantStyle.Mixto)
                {
                    string flagKey = $"album_notified_identity_{currentIdentity.dominantStyle}";
                    bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified) return true;
                }
            }

            // 4. Expansión desbloqueada hoy
            if (expansionMgr != null && save != null)
            {
                foreach (string expId in save.unlockedExpansions)
                {
                    string flagKey = $"album_notified_expansion_{expId}";
                    bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified) return true;
                }
            }

            // 5. Primera receta tradicional servida (hito narrativo)
            if (mastery != null && save != null)
            {
                string[] traditionalRecipes = { "rec_cazuela", "rec_cazuela_vacuno", "rec_pastel_choclo", "rec_charquican", "rec_porotos_granados", "rec_carbonada" };
                foreach (string id in traditionalRecipes)
                {
                    var rec = mastery.GetAllRecords().Find(r => r.recipeID == id);
                    if (rec != null && rec.successfulServings > 0)
                    {
                        string flagKey = $"album_notified_traditional_{id}";
                        bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                        if (!alreadyNotified) return true;
                    }
                }
            }

            // 6. Turno comunitario completado (5+ habituales)
            var regulars = RegularCustomerService.Instance;
            if (regulars != null)
            {
                int count = 0;
                foreach (var profile in regulars.GetAllProfiles())
                {
                    if (profile.Value.lastVisitDay == currentDay && profile.Value.IsRecognized)
                        count++;
                }
                if (count >= 5)
                {
                    string flagKey = "album_notified_community_shift";
                    bool alreadyNotified = save != null && save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified) return true;
                }
            }

            return false;
        }

        private string GenerateLayoutHash()
        {
            // Hash del estado actual de la grilla (mobiliario colocado)
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);

            var hashData = new System.Text.StringBuilder();

            // Usar SaveData para el hash (más confiable y persistente)
            if (save != null && save.placedFurniture != null)
            {
                foreach (var f in save.placedFurniture)
                {
                    hashData.Append($"{f.furnitureID}:{f.gridX},{f.gridY}:{f.rotationDegrees};");
                }
            }

            // Añadir identidad actual
            var identity = RestaurantIdentityEvaluator.Instance;
            if (identity != null)
            {
                hashData.Append($"|id:{identity.GetDominantStyle()}");
            }

            // Añadir nivel y día
            hashData.Append($"|lvl:{save?.level ?? 1}|day:{(WorldClockManager.Instance is var worldClockManagerRef && worldClockManagerRef != null ? worldClockManagerRef.DayOfPlaythrough : 1)}");

            // Hash simple pero determinístico
            return ComputeSimpleHash(hashData.ToString());
        }

        private string ComputeSimpleHash(string input)
        {
            // FNV-1a 32-bit hash, resultado en hex
            uint hash = 2166136261;
            foreach (byte b in System.Text.Encoding.UTF8.GetBytes(input))
            {
                hash ^= b;
                hash *= 16777619;
            }
            return hash.ToString("x8");
        }

        private string CaptureScreenshot(long day)
        {
            try
            {
                string dir = Path.Combine(Application.persistentDataPath, "AlbumPostals");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);

                string fileName = $"postal_{day}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}.png";
                string fullPath = Path.Combine(dir, fileName);

                // Capturar pantalla actual
                ScreenCapture.CaptureScreenshot(fullPath, 1); // Superresolución 1x (nativa)

                Debug.Log($"[AlbumService] Screenshot guardado: {fullPath}");
                return fullPath;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[AlbumService] Error capturando screenshot: {ex.Message}");
                return null;
            }
        }

        private string GenerateCaptionForToday()
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            var mastery = RecipeMasteryManager.Instance;
            var identity = RestaurantIdentityEvaluator.Instance;
            var expansionMgr = ExpansionManager.Instance;
            var progression = ProgressionManager.Instance;

            // Prioridad: nivel > maestría 5★ > identidad > expansión > tradicional > comunidad
            var captions = new List<string>();

            // Subida de nivel
            if (progression != null && save != null)
            {
                int currentLevel = progression.CurrentLevel;
                string flagKey = $"album_notified_level_{currentLevel}";
                bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                if (!alreadyNotified && currentLevel > 1)
                {
                    captions.Add($"Día {currentDay}: Alcanzamos el nivel {currentLevel}. La casona crece, el valle nos conoce.");
                }
            }

            // Maestría 5★
            if (mastery != null && save != null)
            {
                foreach (var rec in mastery.GetAllRecords())
                {
                    if (rec.masteryStars >= 5 && rec.successfulServings > 0)
                    {
                        string flagKey = $"album_notified_mastery5_{rec.recipeID}";
                        bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                        if (!alreadyNotified)
                        {
                            var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(rec.recipeID) : null);
                            string name = (recipeSO != null ? recipeSO.recipeName : null) ?? rec.recipeID;
                            captions.Add($"Día {currentDay}: {name} alcanzó 5★. Cuarenta servicios perfeccionando el sazón del Elqui.");
                        }
                    }
                }
            }

            // Nueva identidad
            if (identity != null && save != null)
            {
                var currentIdentity = identity.GetIdentity();
                if (currentIdentity.dominantStyle != RestaurantStyle.Mixto)
                {
                    string flagKey = $"album_notified_identity_{currentIdentity.dominantStyle}";
                    bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified)
                    {
                        captions.Add($"Día {currentDay}: Identidad confirmada — {currentIdentity.title}. Estilo {currentIdentity.dominantStyle}.");
                    }
                }
            }

            // Expansión
            if (expansionMgr != null && save != null)
            {
                foreach (string expId in save.unlockedExpansions)
                {
                    string flagKey = $"album_notified_expansion_{expId}";
                    bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified)
                    {
                        var expSO = expansionMgr.GetAllExpansions().Find(e => e != null && e.expansionID == expId);
                        if (expSO != null)
                        {
                            captions.Add($"Día {currentDay}: Nueva expansión — {expSO.displayName}. Más mesas, más historias.");
                        }
                    }
                }
            }

            // Primera tradicional
            if (mastery != null && save != null)
            {
                string[] traditionalRecipes = { "rec_cazuela", "rec_cazuela_vacuno", "rec_pastel_choclo", "rec_charquican", "rec_porotos_granados", "rec_carbonada" };
                foreach (string id in traditionalRecipes)
                {
                    var rec = mastery.GetAllRecords().Find(r => r.recipeID == id);
                    if (rec != null && rec.successfulServings > 0)
                    {
                        string flagKey = $"album_notified_traditional_{id}";
                        bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                        if (!alreadyNotified)
                        {
                            var recipeSO = (RecipeManager.Instance is var recipeManagerRef2 && recipeManagerRef2 != null ? recipeManagerRef2.GetRecipeByID(id) : null);
                            string name = (recipeSO != null ? recipeSO.recipeName : null) ?? id;
                            captions.Add($"Día {currentDay}: Primer {name} servido. La tradición del valle en nuestra mesa.");
                        }
                    }
                }
            }

            // Turno comunitario
            if (RegularCustomerService.Instance != null)
            {
                int count = 0;
                foreach (var profile in RegularCustomerService.Instance.GetAllProfiles())
                {
                    if (profile.Value.lastVisitDay == currentDay && profile.Value.IsRecognized)
                        count++;
                }
                if (count >= 5)
                {
                    string flagKey = "album_notified_community_shift";
                    bool alreadyNotified = save != null && save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified)
                    {
                        captions.Add($"Día {currentDay}: Turno comunitario — {count} habituales compartieron mesa. El pulso del pueblo late aquí.");
                    }
                }
            }

            // Seleccionar caption (prioridad ordenada arriba)
            if (captions.Count > 0)
            {
                string chosen = captions[0];

                // Marcar flags como notificados
                if (save != null)
                {
                    if (save.albumNotifiedFlags == null) save.albumNotifiedFlags = new List<string>();

                    // Marcar todos los flags correspondientes al caption elegido
                    if (chosen.Contains("nivel"))
                    {
                        int lvl = (progression != null ? progression.CurrentLevel : 1);
                        save.albumNotifiedFlags.Add($"album_notified_level_{lvl}");
                    }
                    else if (chosen.Contains("5★") || chosen.Contains("estrellas"))
                    {
                        foreach (var rec in (mastery != null ? mastery.GetAllRecords() : null) ?? new List<RecipeMasteryManager.RecipeMasteryRecord>())
                        {
                            if (rec.masteryStars >= 5 && chosen.Contains((RecipeManager.Instance is var recipeManagerRef3 && recipeManagerRef3 != null ? (recipeManagerRef3.GetRecipeByID(rec.recipeID) is var recipeSORef3 && recipeSORef3 != null ? recipeSORef3.recipeName : null) : null) ?? ""))
                            {
                                save.albumNotifiedFlags.Add($"album_notified_mastery5_{rec.recipeID}");
                            }
                        }
                    }
                    else if (chosen.Contains("Identidad"))
                    {
                        var idStyle = (identity != null ? identity.GetDominantStyle() : RestaurantStyle.Mixto);
                        save.albumNotifiedFlags.Add($"album_notified_identity_{idStyle}");
                    }
                    else if (chosen.Contains("Expansión") || chosen.Contains("expansión"))
                    {
                        foreach (string expId in save?.unlockedExpansions ?? new List<string>())
                        {
                            save.albumNotifiedFlags.Add($"album_notified_expansion_{expId}");
                        }
                    }
                    else if (chosen.Contains("tradición") || chosen.Contains("Primer"))
                    {
                        string[] traditionalRecipes = { "rec_cazuela", "rec_cazuela_vacuno", "rec_pastel_choclo", "rec_charquican", "rec_porotos_granados", "rec_carbonada" };
                        foreach (string id in traditionalRecipes)
                        {
                            if (chosen.Contains((RecipeManager.Instance is var recipeManagerRef4 && recipeManagerRef4 != null ? (recipeManagerRef4.GetRecipeByID(id) is var recipeSORef4 && recipeSORef4 != null ? recipeSORef4.recipeName : null) : null) ?? ""))
                                save.albumNotifiedFlags.Add($"album_notified_traditional_{id}");
                        }
                    }
                    else if (chosen.Contains("comunitario"))
                    {
                        save.albumNotifiedFlags.Add("album_notified_community_shift");
                    }
                }

                return chosen;
            }

            // Fallback genérico
            return $"Día {currentDay}: Otra jornada en la casona del Elqui. El aroma a leña y guiso flota en la plaza.";
        }

        private string GetCurrentIdentityStyle()
        {
            var identity = RestaurantIdentityEvaluator.Instance;
            if (identity != null)
                return identity.GetDominantStyle().ToString();
            return "Mixto";
        }

        private string GeneratePostalTypeSuffix()
        {
            // Determinar tipo basado en hito del día para ID legible
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            var mastery = RecipeMasteryManager.Instance;
            var identity = RestaurantIdentityEvaluator.Instance;
            var expansionMgr = ExpansionManager.Instance;
            var progression = ProgressionManager.Instance;

            if (progression != null && save != null)
            {
                int currentLevel = progression.CurrentLevel;
                string flagKey = $"album_notified_level_{currentLevel}";
                bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                if (!alreadyNotified && currentLevel > 1) return "levelup";
            }

            if (mastery != null && save != null)
            {
                foreach (var rec in mastery.GetAllRecords())
                {
                    if (rec.masteryStars >= 5)
                    {
                        string flagKey = $"album_notified_mastery5_{rec.recipeID}";
                        bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                        if (!alreadyNotified) return "mastery5";
                    }
                }
            }

            if (identity != null && save != null)
            {
                var currentIdentity = identity.GetIdentity();
                if (currentIdentity.dominantStyle != RestaurantStyle.Mixto)
                {
                    string flagKey = $"album_notified_identity_{currentIdentity.dominantStyle}";
                    bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified) return "identity";
                }
            }

            if (expansionMgr != null && save != null)
            {
                foreach (string expId in save.unlockedExpansions)
                {
                    string flagKey = $"album_notified_expansion_{expId}";
                    bool alreadyNotified = save.albumNotifiedFlags != null && save.albumNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified) return "expansion";
                }
            }

            return "memory";
        }

        private string GetTestCaption(string milestoneType)
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            return milestoneType switch
            {
                "levelup" => $"Día {currentDay}: TEST - Subimos al nivel 15. La casona crece.",
                "mastery5" => $"Día {currentDay}: TEST - Completo Italiano 5★. Cuarenta servicios.",
                "identity" => $"Día {currentDay}: TEST - Identidad Tradicional confirmada.",
                "expansion" => $"Día {currentDay}: TEST - Terraza del Elqui desbloqueada.",
                _ => $"Día {currentDay}: TEST - Postal de prueba capturada."
            };
        }

        // ==================== SAVE/LOAD CALLBACKS ====================

        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            if (data.albumPostals == null)
                data.albumPostals = new List<AlbumPostal>();

            data.albumPostals.Clear();
            data.albumPostals.AddRange(_postals);
        }

        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v12 → v13
            if (data.saveVersion < 13)
            {
                if (data.albumPostals == null)
                    data.albumPostals = new List<AlbumPostal>();
                if (data.albumNotifiedFlags == null)
                    data.albumNotifiedFlags = new List<string>();
                Debug.Log("[AlbumService] Migración v13 completada en OnLoadGame.");
            }

            HydrateFromSave();
        }
    }
}