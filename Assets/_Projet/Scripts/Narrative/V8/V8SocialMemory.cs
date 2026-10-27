using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Save
{
    /// <summary>Datos compactos; nunca se guardan textos ni 7.590 líneas en el save.</summary>
    [Serializable]
    public sealed class V8SocialMemoryEntry
    {
        public string characterId = "";
        public int encounters = 0;
        public int familiarity = 0; // 0..10, independiente de merchantRelationships
        public int lastMetDay = -1;
        public string lastTopic = "";
    }

    public partial class SaveData
    {
        public List<V8SocialMemoryEntry> v8SocialMemory = new List<V8SocialMemoryEntry>();
    }
}

namespace VillaDelChef.Narrative.V8
{
    /// <summary>
    /// Memoria de encuentros V8. Compatible con partidas antiguas: un campo
    /// ausente se inicializa al primer acceso, sin tocar saveVersion ni misiones.
    /// </summary>
    public static class V8SocialMemory
    {
        private const int MaxCharacters = 64;

        public static int GetFamiliarity(string characterId)
        {
            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            return GetFamiliarity(save, characterId);
        }

        public static int GetFamiliarity(SaveData save, string characterId)
        {
            V8SocialMemoryEntry entry = Find(save, characterId);
            return entry == null ? 0 : Mathf.Clamp(entry.familiarity, 0, 10);
        }

        public static V8SocialMemoryEntry Find(SaveData save, string characterId)
        {
            if (save == null || save.v8SocialMemory == null) return null;
            string id = V8IdentityResolver.NormalizeId(characterId);
            if (string.IsNullOrEmpty(id)) return null;
            foreach (var entry in save.v8SocialMemory)
                if (entry != null && string.Equals(entry.characterId, id,
                    StringComparison.OrdinalIgnoreCase)) return entry;
            return null;
        }

        public static bool Record(SaveData save, string characterId, string topic, int day,
            string playerId, string helperId)
        {
            if (save == null || string.IsNullOrWhiteSpace(topic) || day < 1 ||
                V8IdentityResolver.IsPlayerOrHelper(characterId, playerId, helperId)) return false;
            string id = V8IdentityResolver.NormalizeId(characterId);
            if (string.IsNullOrEmpty(id)) return false;
            if (save.v8SocialMemory == null)
                save.v8SocialMemory = new List<V8SocialMemoryEntry>();
            V8SocialMemoryEntry entry = Find(save, id);
            if (entry == null)
            {
                if (save.v8SocialMemory.Count >= MaxCharacters) return false;
                entry = new V8SocialMemoryEntry { characterId = id };
                save.v8SocialMemory.Add(entry);
            }
            if (entry.lastMetDay == day) return false;
            entry.lastMetDay = day;
            entry.lastTopic = topic;
            entry.encounters = Mathf.Clamp(entry.encounters + 1, 0, 9999);
            entry.familiarity = Mathf.Clamp(entry.familiarity + 1, 0, 10);
            return true;
        }

        public static void RecordCompleted(IList<string> characters, string topic)
        {
            // Sólo los encuentros significativos crean memoria, no cada burbuja
            // de paciencia, mensaje o comentario ambiental duplicado.
            if (characters == null || characters.Count == 0 || !IsMeaningful(topic)) return;
            var manager = SaveManager.Instance;
            SaveData save = manager != null ? manager.CurrentSave : null;
            if (save == null) return;
            int day = V8IdentityResolver.CurrentDay();
            bool changed = false;
            foreach (string id in characters)
                changed |= Record(save, id, topic, day,
                    V8IdentityResolver.PlayerCharacterId, V8IdentityResolver.HelperCharacterId);
            if (changed) manager.MarkDirty();
        }

        private static bool IsMeaningful(string topic)
        {
            switch (topic)
            {
                case "solo_arrival":
                case "solo_served":
                case "seat":
                case "served":
                case "plaza":
                case "festival":
                case "group":
                    return true;
                default: return false;
            }
        }
    }
}
