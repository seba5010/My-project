using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace VillaDelChef.Narrative.V8
{
    [Serializable]
    public sealed class V8LegacyLine
    {
        public string dialogue_id;
        public string event_key; // optional compatibility field
        public string text;
        public string character_id;
        public string locale_voice;
        public string origin;
        public int min_relationship;
        public string[] context_tags;
        public string[] conditions;
        public bool requires_runtime_trigger;
    }

    [Serializable]
    public sealed class V8LegacyProfile
    {
        public string character_id;
        public V8LegacyEventLine[] dialogues;
    }

    [Serializable]
    public sealed class V8LegacyEventLine
    {
        public string dialogue_id;
        public string @event;
        public string text;
        public int min_relationship;
        public string[] context_tags;
        public string[] conditions;
    }

    /// <summary>
    /// Complemento de lectura V7: frases individuales seleccionadas sólo cuando
    /// el sistema propietario validó un evento. Nunca crea misiones ni clientes.
    /// El archivo FullProfiles contiene 330 entradas; sólo indexa las 300 voice_*.
    /// </summary>
    public sealed class V8LegacyDialogueBank
    {
        private readonly Dictionary<string, Dictionary<string, List<V8LegacyEventLine>>> cache =
            new Dictionary<string, Dictionary<string, List<V8LegacyEventLine>>>(StringComparer.OrdinalIgnoreCase);

        private static readonly HashSet<string> DisallowedRestaurantPlaces =
            new HashSet<string>(StringComparer.Ordinal)
            {
                "vicuna", "elqui", "valle", "plaza", "feria", "puesto", "puestos", "farolas"
            };

        public bool TryResolveSolo(string characterId, string scenario, V8DialogueContext context,
            out V8SpokenTurn turn)
        {
            turn = null;
            string eventName;
            switch (scenario)
            {
                case "solo_arrival": eventName = "arrival"; break;
                case "solo_order": eventName = "order"; break;
                case "solo_wait": eventName = "waiting_60"; break;
                case "solo_wait30": eventName = "waiting_30"; break;
                case "solo_urgent": eventName = "waiting_10"; break;
                case "solo_served": eventName = "served"; break;
                case "solo_farewell": eventName = "farewell"; break;
                case "solo_failed": eventName = "failed"; break;
                case "solo_idle":
                    if (context != null &&
                        (string.Equals(context.EventKey, "friendship_3", StringComparison.Ordinal) ||
                         string.Equals(context.EventKey, "friendship_5", StringComparison.Ordinal)))
                    {
                        if (TryResolveValidatedEvent(characterId, context.EventKey, context, out turn))
                            return true;
                        // Si el filtro dejó sin frases de amistad, cae a charla idle normal.
                        context.EventKey = "idle";
                    }
                    eventName = "idle";
                    break;
                default: return false;
            }
            return TryResolveValidatedEvent(characterId, eventName, context, out turn);
        }

        /// <summary>
        /// Punto de extensión para los 30 eventos V7. El llamador debe verificar
        /// previamente el evento real de su sistema (misión, teléfono, estación, etc.).
        /// No convierte una etiqueta de contenido en una acción de gameplay.
        /// </summary>
        public bool TryResolveValidatedEvent(string characterId, string eventName,
            V8DialogueContext context, out V8SpokenTurn turn)
        {
            turn = null;
            if (!HasValidEventContext(characterId, eventName, context, out string normalizedId))
                return false;
            if (V8IdentityResolver.IsPlayerOrHelper(normalizedId, context.PlayerCharacterId,
                    context.HelperCharacterId))
                return false;
            return TrySelectValidatedLine(normalizedId, eventName, context, out turn);
        }

        /// <summary>
        /// Variante exclusiva para comentarios del ayudante activo por el teléfono.
        /// Exige que characterId coincida justamente con HelperCharacterId y comparte
        /// todos los filtros de ubicación, relación y condiciones.
        /// </summary>
        public bool TryResolveHelperEvent(string characterId, string eventName,
            V8DialogueContext context, out V8SpokenTurn turn)
        {
            turn = null;
            if (!HasValidEventContext(characterId, eventName, context, out string normalizedId))
                return false;
            string activeHelperId = V8IdentityResolver.NormalizeId(context.HelperCharacterId);
            string playerId = V8IdentityResolver.NormalizeId(context.PlayerCharacterId);
            if (string.IsNullOrEmpty(activeHelperId) ||
                !string.Equals(normalizedId, activeHelperId, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(normalizedId, playerId, StringComparison.OrdinalIgnoreCase))
                return false;
            return TrySelectValidatedLine(normalizedId, eventName, context, out turn);
        }

        private static bool HasValidEventContext(string characterId, string eventName,
            V8DialogueContext context, out string normalizedId)
        {
            normalizedId = null;
            if (context == null || !context.OwningSystemValidatedEvent || context.IsGameplayBlocked ||
                string.IsNullOrWhiteSpace(context.EventSessionId) ||
                !string.Equals(context.EventKey, eventName, StringComparison.Ordinal) ||
                string.IsNullOrWhiteSpace(characterId) || string.IsNullOrWhiteSpace(eventName))
                return false;
            normalizedId = V8IdentityResolver.NormalizeId(characterId);
            return !string.IsNullOrEmpty(normalizedId);
        }

        private bool TrySelectValidatedLine(string characterId, string eventName,
            V8DialogueContext context, out V8SpokenTurn turn)
        {
            turn = null;
            if (!TryGetEvents(characterId, out var events) ||
                !events.TryGetValue(eventName, out var choices) || choices.Count == 0)
                return false;

            bool filterRestaurantPlaces = string.Equals(context.Location, "restaurant",
                StringComparison.OrdinalIgnoreCase);
            int offset = PositiveHash(context.EventSessionId + "|" + characterId + "|" + eventName) % choices.Count;
            for (int index = 0; index < choices.Count; index++)
            {
                V8LegacyEventLine choice = choices[(offset + index) % choices.Count];
                if (choice.min_relationship > context.RelationshipLevel ||
                    string.IsNullOrWhiteSpace(choice.text) ||
                    !FitsLocation(choice, context.Location) ||
                    !FitsExplicitConditions(choice))
                    continue;
                if (filterRestaurantPlaces && ContainsDisallowedRestaurantPlace(choice.text))
                    continue;
                // «Señor» es tratamiento de Bastián a Seba, nunca a otro avatar.
                if (string.Equals(characterId, "bastian", StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(context.PlayerCharacterId, "seba", StringComparison.OrdinalIgnoreCase) &&
                    choice.text.IndexOf("señor", StringComparison.OrdinalIgnoreCase) >= 0)
                    continue;

                turn = new V8SpokenTurn(characterId, choice.dialogue_id, choice.text);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Comprueba si un texto menciona lugares de la villa que no deben aparecer
        /// dentro del restaurante en el lanzamiento inicial (comparación por palabra completa,
        /// sin distinguir mayúsculas ni tildes/virgulilla).
        /// </summary>
        public static bool ContainsDisallowedRestaurantPlace(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            string decomposed = text.Normalize(NormalizationForm.FormD);
            var word = new StringBuilder(24);
            for (int i = 0; i < decomposed.Length; i++)
            {
                char ch = decomposed[i];
                if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark)
                    continue;
                if (char.IsLetterOrDigit(ch))
                {
                    word.Append(char.ToLowerInvariant(ch));
                }
                else if (word.Length > 0)
                {
                    if (DisallowedRestaurantPlaces.Contains(word.ToString()))
                        return true;
                    word.Clear();
                }
            }
            return word.Length > 0 && DisallowedRestaurantPlaces.Contains(word.ToString());
        }

        public int CountLegacyLines(string characterId)
        {
            if (!TryGetEvents(V8IdentityResolver.NormalizeId(characterId), out var events)) return 0;
            int sum = 0;
            foreach (var pair in events) sum += pair.Value.Count;
            return sum;
        }

        private static bool FitsLocation(V8LegacyEventLine line, string location)
        {
            // Etiquetas explícitas impiden usar texto de restaurante en la plaza
            // y viceversa. Los eventos sin etiqueta de ubicación dependen del
            // evento autorizado por el sistema propietario.
            if (line.context_tags == null) return true;
            bool restaurant = false, plaza = false;
            foreach (string tag in line.context_tags)
            {
                if (string.Equals(tag, "restaurant", StringComparison.OrdinalIgnoreCase))
                    restaurant = true;
                if (string.Equals(tag, "plaza", StringComparison.OrdinalIgnoreCase))
                    plaza = true;
            }
            if (restaurant && !plaza && !string.Equals(location, "restaurant", StringComparison.Ordinal)) return false;
            if (plaza && !restaurant && !string.Equals(location, "plaza", StringComparison.Ordinal)) return false;
            return true;
        }

        private static bool FitsExplicitConditions(V8LegacyEventLine line)
        {
            // Condiciones declarativas V7 pueden describir gates que aún no
            // existen; no interpretar texto libre como condición verdadera.
            return line.conditions == null || line.conditions.Length == 0;
        }

        private bool TryGetEvents(string characterId,
            out Dictionary<string, List<V8LegacyEventLine>> events)
        {
            events = null;
            if (string.IsNullOrEmpty(characterId)) return false;
            if (cache.TryGetValue(characterId, out events)) return true;
            var asset = Resources.Load<TextAsset>("NarrativeV8/FullProfiles/" + characterId);
            if (asset == null) return false;
            V8LegacyProfile profile;
            try { profile = JsonUtility.FromJson<V8LegacyProfile>(asset.text); }
            catch (Exception error)
            {
                Debug.LogWarning("[V8Legacy] Perfil ilegible: " + characterId + " (" + error.Message + ")");
                return false;
            }
            if (profile == null || profile.dialogues == null ||
                !string.Equals(profile.character_id, characterId, StringComparison.OrdinalIgnoreCase)) return false;
            events = new Dictionary<string, List<V8LegacyEventLine>>(StringComparer.Ordinal);
            var used = new HashSet<string>(StringComparer.Ordinal);
            foreach (V8LegacyEventLine line in profile.dialogues)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.dialogue_id) ||
                    !line.dialogue_id.StartsWith("voice_", StringComparison.Ordinal) ||
                    !used.Add(line.dialogue_id) || string.IsNullOrWhiteSpace(line.@event))
                    continue;
                if (!events.TryGetValue(line.@event, out var bucket))
                {
                    bucket = new List<V8LegacyEventLine>();
                    events[line.@event] = bucket;
                }
                bucket.Add(line);
            }
            cache[characterId] = events;
            return true;
        }

        public static int PositiveHash(string value)
        {
            unchecked
            {
                uint hash = 2166136261;
                foreach (char c in value ?? string.Empty) hash = (hash ^ c) * 16777619;
                return (int)(hash & 0x7fffffff);
            }
        }

        public void ClearCache() { cache.Clear(); }
    }
}
