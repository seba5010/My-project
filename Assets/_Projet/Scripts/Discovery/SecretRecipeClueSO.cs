using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.Discovery
{
    /// <summary>Un único fragmento oculto vinculado al recetario existente (Lotes 01-02).</summary>
    [CreateAssetMenu(fileName = "secret_clue", menuName = "VillaDelChef/Secretos/Pista de receta")]
    public sealed class SecretRecipeClueSO : ScriptableObject
    {
        public string recipeID = "rec_pastel_choclo_abuela";
        public string fragmentID = "pastel_abue_01";
        public string displayName = "Receta escondida";
        [TextArea(2, 4)] public string publicHint = "Hay un papel olvidado en alguna parte de Vicuña.";
        [TextArea(2, 4)] public string discoveredText = "¡Encontraste un fragmento de receta!";
        public Sprite worldSprite;
        [Header("Requisitos opcionales: vacíos significan sin requisito")]
        [Min(0)] public int requiredLevel = 0;
        public string completedQuestID = "";
        public string merchantID = "";
        [Range(0, 10)] public int minimumRelationship = 0;
        public bool useGameTime = false;
        [Range(0, 23)] public int openingHour = 9;
        [Range(0, 24)] public int closingHour = 19;
        [Header("Entrega alternativa por progreso; nunca dos veces")]
        public bool grantWhenQuestCompleted;
        public bool grantWhenRelationshipReached;

        public bool AlreadyCollected()
        {
            var entries = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.discoveredRecipeFragments : null);
            if (entries == null || string.IsNullOrEmpty(recipeID) || string.IsNullOrEmpty(fragmentID)) return false;
            var entry = entries.Find(e => e != null && e.recipeID == recipeID);
            return entry != null && entry.collectedFragmentIDs != null && entry.collectedFragmentIDs.Contains(fragmentID);
        }

        public bool MeetsRequirements(out string reason)
        {
            int level = ProgressionManager.Instance != null ? ProgressionManager.Instance.CurrentLevel
                : ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.level : (int?)null) ?? 1);
            QuestManager quests = QuestManager.Instance;
            WorldClockManager clock = WorldClockManager.Instance;
            bool cityAccessible = CityAccessConfig.IsCityAccessAllowed(out _);
            return SecretRecipeGate.CanCollect(requiredLevel, completedQuestID, merchantID,
                minimumRelationship, useGameTime, openingHour, closingHour,
                level, quests != null && (string.IsNullOrEmpty(completedQuestID) || quests.IsQuestCompleted(completedQuestID)),
                quests != null ? quests.GetMerchantRelationship(merchantID) : 0,
                clock != null ? clock.CurrentHour : -1,
                cityAccessible, out reason);
        }
    }

    /// <summary>Pureza para Test Runner: reglas compartidas sin tocar progreso del jugador.</summary>
    public static class SecretRecipeGate
    {
        public static bool CanCollect(int minLevel, string questID, string merchantID,
            int minRelationship, bool useTime, int startHour, int endHour,
            int level, bool questCompleted, int relationship, int hour, out string reason)
        {
            return CanCollect(minLevel, questID, merchantID, minRelationship, useTime, startHour, endHour,
                level, questCompleted, relationship, hour, true, out reason);
        }

        /// <summary>
        /// R9: con la ciudad bloqueada (CityAccessConfig) las pistas reubicadas en el
        /// restaurante no pueden depender de misiones, amistad ni horarios de Vicuña.
        /// El nivel mínimo sigue siendo obligatorio.
        /// </summary>
        public static bool CanCollect(int minLevel, string questID, string merchantID,
            int minRelationship, bool useTime, int startHour, int endHour,
            int level, bool questCompleted, int relationship, int hour,
            bool cityAccessible, out string reason)
        {
            reason = "";
            if (level < Mathf.Max(0, minLevel)) { reason = "Necesitas nivel " + minLevel + "."; return false; }
            if (!cityAccessible) return true;
            if (!string.IsNullOrEmpty(questID) && !questCompleted) { reason = "Completa la misión previa para leer esta hoja."; return false; }
            if (!string.IsNullOrEmpty(merchantID) && minRelationship > relationship)
            { reason = "Conoce mejor a este comerciante (amistad " + minRelationship + ")."; return false; }
            if (useTime)
            {
                if (hour < 0) { reason = "Aún no está disponible el reloj del pueblo."; return false; }
                bool available = startHour == endHour || (startHour < endHour
                    ? hour >= startHour && hour < endHour : hour >= startHour || hour < endHour);
                if (!available) { reason = "Vuelve durante el horario del puesto."; return false; }
            }
            return true;
        }
    }
}
