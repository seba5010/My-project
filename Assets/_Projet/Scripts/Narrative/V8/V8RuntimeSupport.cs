// Villa del Chef V8 — soporte de identidad y bloqueo de gameplay.
// No modifica assets ni sistemas existentes. Sólo lee estado real de Unity.
using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Narrative.V8
{
    public static class V8IdentityResolver
    {
        private static readonly Dictionary<string, CharacterSO> CharacterCache =
            new Dictionary<string, CharacterSO>(StringComparer.OrdinalIgnoreCase);

        public static string PlayerCharacterId => NormalizeId(
            SaveManager.Instance != null && SaveManager.Instance.SaveData != null
                ? SaveManager.Instance.SaveData.selectedPlayerCharacterID
                : string.Empty);

        public static string HelperCharacterId => NormalizeId(
            SaveManager.Instance != null && SaveManager.Instance.SaveData != null
                ? SaveManager.Instance.SaveData.selectedHelperCharacterID
                : string.Empty);

        /// <summary>
        /// Alias editoriales confirmados. No se fusionan identidades distintas:
        /// seba y sebas siguen siendo dos personajes; diego_serena y
        /// diego_vallenar también.
        /// </summary>
        public static string NormalizeId(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return string.Empty;
            string value = id.Trim().ToLowerInvariant();
            if (value.StartsWith("npc_")) value = value.Substring(4);
            switch (value)
            {
                case "diego rojas":
                case "diego_rojas":
                case "diego-rojas":
                    return "diego_serena";
                case "benja inacap t":
                case "benja_inacap_t":
                case "benja-inacap-t":
                case "benja_inacap":
                    return "benja_bacaba";
                case "don mateo":
                case "don_mateo":
                    return "lucas";
                default:
                    return value;
            }
        }

        public static bool IsPlayerOrHelper(string id, string playerId = null, string helperId = null)
        {
            string normalized = NormalizeId(id);
            if (string.IsNullOrEmpty(normalized)) return false;
            string player = NormalizeId(playerId ?? PlayerCharacterId);
            string helper = NormalizeId(helperId ?? HelperCharacterId);
            return (!string.IsNullOrEmpty(player) && string.Equals(normalized, player, StringComparison.OrdinalIgnoreCase)) ||
                   (!string.IsNullOrEmpty(helper) && string.Equals(normalized, helper, StringComparison.OrdinalIgnoreCase));
        }

        public static CharacterSO GetCharacter(string id)
        {
            string normalized = NormalizeId(id);
            if (string.IsNullOrEmpty(normalized)) return null;
            if (CharacterCache.TryGetValue(normalized, out var cached)) return cached;
            CharacterSO character = Resources.Load<CharacterSO>("Characters/" + normalized);
            // No cachear null: si el asset aún no está importado, un intento
            // posterior puede resolverlo.
            if (character != null) CharacterCache[normalized] = character;
            return character;
        }

        public static string GetDisplayName(string id)
        {
            CharacterSO character = GetCharacter(id);
            if (character != null && !string.IsNullOrWhiteSpace(character.displayName))
                return character.displayName;
            string normalized = NormalizeId(id);
            if (string.IsNullOrEmpty(normalized)) return "Comensal";
            string[] parts = normalized.Replace('-', '_').Split('_');
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length == 0) continue;
                parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            }
            return string.Join(" ", parts);
        }

        public static Sprite GetPortrait(string id)
        {
            string normalized = NormalizeId(id);
            if (string.IsNullOrEmpty(normalized)) return null;
            // Retratos aprobados del elenco y de comerciantes, incluidos en Resources
            // para que funcionen en Android (AssetDatabase no existe en runtime).
            Sprite portrait = Resources.Load<Sprite>("NarrativeV8/Portraits/" + normalized);
            if (portrait != null) return portrait;

            CharacterSO character = GetCharacter(normalized);
            if (character != null)
            {
                Sprite charSprite = character.GetPreviewSprite(CharacterOutfit.Normal, false);
                if (charSprite != null) return charSprite;
            }

            NPCSO npc = Resources.Load<NPCSO>("NPC/npc_" + normalized) ?? Resources.Load<NPCSO>("NPC/" + normalized);
            if (npc != null)
            {
                Sprite npcSprite = npc.GetPortrait();
                if (npcSprite != null) return npcSprite;
            }

            return null;
        }

        public static bool AreDistinct(string first, string second)
        {
            string a = NormalizeId(first);
            string b = NormalizeId(second);
            return !string.IsNullOrEmpty(a) && !string.IsNullOrEmpty(b) &&
                   !string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        }

        public static int CurrentDay()
        {
            if (VillaDelChef.Managers.WorldClockManager.Instance != null)
                return VillaDelChef.Managers.WorldClockManager.Instance.DayOfPlaythrough;
            if (SaveManager.Instance != null && SaveManager.Instance.SaveData != null)
                return SaveManager.Instance.SaveData.currentDay;
            return 1;
        }
    }

    public static class V8GameplayState
    {
        /// <summary>
        /// Cualquier superficie que deba silenciar la conversación ambiental o
        /// de servicio. Se consulta antes de cada turno; no se cachea.
        /// </summary>
        public static bool IsBlocked
        {
            get
            {
                if (Time.timeScale <= 0.0001f) return true;

                BuildManager build = BuildManager.Instance;
                if (build != null && build.isBuildMode) return true;

                BuildUI buildUi = BuildUI.Instance;
                if (buildUi != null && buildUi.panelRoot != null && buildUi.panelRoot.activeInHierarchy)
                    return true;

                PhoneUIController phone = PhoneUIController.Instance;
                if (phone != null && phone.BlocksWorldInput) return true;

                NPCConversationDialogueUI npcDialogue = NPCConversationDialogueUI.Instance;
                if (npcDialogue != null && npcDialogue.IsOpen()) return true;

                QuestUI quest = QuestUI.Instance;
                if (quest != null && quest.IsOpen()) return true;

                VendorUI vendor = VendorUI.Instance;
                if (vendor != null && vendor.IsOpen()) return true;

                CookStationUI cook = CookStationUI.Instance;
                if (cook != null && cook.panelRoot != null && cook.panelRoot.activeInHierarchy)
                    return true;

                StoryCampaignUI story = StoryCampaignUI.Instance;
                if (story != null && story.IsOpenForTests) return true;

                return false;
            }
        }
    }
}
