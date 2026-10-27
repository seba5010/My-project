// Villa del Chef V8 — prototipo compilable para Unity 6000.6, independiente de sistemas existentes.
// Agregar en Assets/_Projet/Scripts/Narrative/V8/V8ConversationBank.cs
// Los assets JSON por perfil van en Resources/NarrativeV8/Profiles/<character_id>.json
using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Narrative.V8
{
    [Serializable]
    public sealed class V8DialogueLine
    {
        public string character_id;
        public string dialogue_id;
        // "event" del JSON se valida mediante el mapa seguro de escenario, no por deserialización de keyword C#.
        public string text;
        public string scenario_key;
        public string turn_role;
        public int min_relationship;
        public bool requires_same_party;
        public int min_party_size;
        public int max_party_size;
        public bool must_not_auto_speak_if_player = true;
    }

    [Serializable]
    public sealed class V8CharacterProfile
    {
        public string character_id;
        public string display_name;
        public V8DialogueLine[] dialogues;
    }

    public sealed class V8DialogueContext
    {
        public string PlayerCharacterId;
        public string HelperCharacterId;
        public string Topic;
        public string Location;
        public string EventKey;
        public int PartySize;
        public int RelationshipLevel;
        // SIEMPRE validado fuera del motor por CustomerController / QuestManager / reloj / eventos.
        public bool OwningSystemValidatedEvent;
        public bool AllSpeakersShareParty;
        public bool SpeakersAreNearAndVisible;
        public bool IsGameplayBlocked;
        public string EventSessionId; // orderId o partyId; jamás nombre de una persona.
    }

    public sealed class V8SpokenTurn
    {
        public readonly string SpeakerId;
        public readonly string DialogueId;
        public readonly string Text;
        public V8SpokenTurn(string speakerId, string dialogueId, string text)
        {
            SpeakerId = speakerId;
            DialogueId = dialogueId;
            Text = text;
        }
    }

    /// <summary>
    /// Selector no mutante: NO inicia quest, NO genera clientes, NO reserva mesa, NO otorga XP.
    /// Falla de forma segura: false -> cliente/NPC vuelve al sistema de diálogo actual.
    /// No hace Update() ni cargas masivas; solo carga perfil cuando alguien necesita hablar.
    /// </summary>
    public sealed class V8ConversationBank
    {
        private readonly Dictionary<string, Dictionary<string, V8DialogueLine>> profiles =
            new Dictionary<string, Dictionary<string, V8DialogueLine>>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> recentEventTokens = new HashSet<string>(StringComparer.Ordinal);
        private readonly Queue<string> recentEventOrder = new Queue<string>();
        private const int RecentEventLimit = 192;

        private static readonly HashSet<string> AmbientTopics = new HashSet<string>(StringComparer.Ordinal)
        { "plaza", "festival", "ambient" };

        public bool TryResolveSolo(string characterId, string soloKey, V8DialogueContext ctx,
            out V8SpokenTurn turn)
        {
            turn = null;
            if (ctx == null || ctx.PartySize != 1 || !ValidSpeaker(characterId, ctx)) return false;
            if (string.IsNullOrEmpty(soloKey) || !soloKey.StartsWith("solo_", StringComparison.Ordinal)) return false;
            if (!MatchesContext(soloKey, ctx)) return false;
            // Bastián usa «señor» cuando se dirige a Seba, no automáticamente con otros jugadores.
            if (string.Equals(characterId, "bastian", StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(ctx.PlayerCharacterId, "seba", StringComparison.OrdinalIgnoreCase)) return false;
            string id = "v8_" + characterId + "_" + soloKey + "_01";
            if (!TryGetLine(characterId, id, ctx, false, out var line)) return false;
            turn = new V8SpokenTurn(characterId, id, line.text);
            return true;
        }

        /// <summary>
        /// Dos invitados => A/B/A. Tres o cuatro invitados => A/B/C; cuarto escucha.
        /// `participants` proviene del partido real, no de una lista de personajes aleatorios.
        /// En plaza, participantes deben estar físicamente próximos y visibles.
        /// </summary>
        public bool TryCompose(string topic, IList<string> participants, V8DialogueContext ctx,
            out V8SpokenTurn[] turns)
        {
            turns = null;
            if (ctx == null || participants == null || string.IsNullOrEmpty(topic)) return false;
            if (ctx.IsGameplayBlocked || !ctx.OwningSystemValidatedEvent) return false;
            if (participants.Count < 2 || participants.Count > 4 || participants.Count != ctx.PartySize) return false;
            if (!string.Equals(ctx.Topic, topic, StringComparison.Ordinal)) return false;
            if (!MatchesContext(topic, ctx)) return false;
            bool ambient = AmbientTopics.Contains(topic);
            if (ambient && !ctx.SpeakersAreNearAndVisible) return false;
            if (!ambient && !ctx.AllSpeakersShareParty) return false;
            if (topic == "group" && participants.Count < 3) return false;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string id in participants)
                if (!ValidSpeaker(id, ctx) || !seen.Add(id)) return false;

            string[] speakers = participants.Count == 2
                ? new[] { participants[0], participants[1], participants[0] }
                : new[] { participants[0], participants[1], participants[2] };
            string[] roles = { "opening", "response", "closing" };
            var ready = new V8SpokenTurn[3];
            for (int i = 0; i < 3; i++)
            {
                string id = "v8_" + speakers[i] + "_" + topic + "_" + roles[i] + "_01";
                if (!TryGetLine(speakers[i], id, ctx, !ambient, out var line)) return false;
                ready[i] = new V8SpokenTurn(speakers[i], id, line.text);
            }
            turns = ready;
            return true;
        }

        // El evento es el disparador real del sistema propietario, no un texto arbitrario de un NPC.
        // Los flags sobre pedidos, mesas, presencia y escena deben venir del estado REAL de Unity.
        private static bool MatchesContext(string scenario, V8DialogueContext ctx)
        {
            if (ctx == null || !ctx.OwningSystemValidatedEvent) return false;
            string expectedEvent;
            string expectedLocation;
            switch (scenario)
            {
                case "solo_arrival": expectedEvent = "arrival"; expectedLocation = "restaurant"; break;
                case "solo_order": expectedEvent = "order"; expectedLocation = "restaurant"; break;
                case "solo_wait": expectedEvent = "waiting_60"; expectedLocation = "restaurant"; break;
                case "solo_served": expectedEvent = "served"; expectedLocation = "restaurant"; break;
                case "solo_farewell": expectedEvent = "farewell"; expectedLocation = "restaurant"; break;
                case "solo_idle": expectedEvent = "idle"; expectedLocation = "restaurant"; break;
                case "seat": expectedEvent = "party_seated"; expectedLocation = "restaurant"; break;
                case "menu": expectedEvent = "party_menu_discussion"; expectedLocation = "restaurant"; break;
                case "wait": expectedEvent = "party_waiting"; expectedLocation = "restaurant"; break;
                case "served": expectedEvent = "party_served"; expectedLocation = "restaurant"; break;
                case "group": expectedEvent = "party_arrival"; expectedLocation = "restaurant"; break;
                case "plaza": expectedEvent = "npc_plaza_encounter"; expectedLocation = "plaza"; break;
                case "festival": expectedEvent = "npc_festival"; expectedLocation = "plaza"; break;
                case "ambient": expectedEvent = "npc_world_chatter"; expectedLocation = "plaza"; break;
                default: return false;
            }
            return string.Equals(ctx.EventKey, expectedEvent, StringComparison.Ordinal) &&
                   string.Equals(ctx.Location, expectedLocation, StringComparison.Ordinal);
        }

        private static bool ValidSpeaker(string characterId, V8DialogueContext ctx)
        {
            if (string.IsNullOrWhiteSpace(characterId) || ctx == null) return false;
            if (string.Equals(characterId, ctx.PlayerCharacterId, StringComparison.OrdinalIgnoreCase)) return false;
            // No provocar dos instancias del ayudante cuando aparece como cliente.
            if (string.Equals(characterId, ctx.HelperCharacterId, StringComparison.OrdinalIgnoreCase)) return false;
            return !ctx.IsGameplayBlocked;
        }

        private bool TryGetLine(string charId, string lineId, V8DialogueContext ctx,
            bool requiresParty, out V8DialogueLine line)
        {
            line = null;
            if (!ctx.OwningSystemValidatedEvent || string.IsNullOrWhiteSpace(ctx.EventSessionId)) return false;
            if (requiresParty && !ctx.AllSpeakersShareParty) return false;
            if (!TryGetProfile(charId, out var table)) return false;
            if (!table.TryGetValue(lineId, out line) || string.IsNullOrWhiteSpace(line.text)) return false;
            if (ctx.RelationshipLevel < line.min_relationship) return false;
            if (ctx.PartySize < line.min_party_size || ctx.PartySize > line.max_party_size) return false;
            return true;
        }

        private bool TryGetProfile(string charId, out Dictionary<string, V8DialogueLine> table)
        {
            if (profiles.TryGetValue(charId, out table)) return true;
            TextAsset asset = Resources.Load<TextAsset>("NarrativeV8/Profiles/" + charId);
            if (asset == null) return false;
            var profile = JsonUtility.FromJson<V8CharacterProfile>(asset.text);
            if (profile == null || !string.Equals(profile.character_id, charId,
                    StringComparison.OrdinalIgnoreCase) || profile.dialogues == null) return false;
            table = new Dictionary<string, V8DialogueLine>(StringComparer.Ordinal);
            foreach (var line in profile.dialogues)
            {
                if (line == null || string.IsNullOrWhiteSpace(line.dialogue_id)) continue;
                // Los 6.900 diálogos V7 no requieren escena adicional; solo se usan aquí ids V8.
                if (line.dialogue_id.StartsWith("v8_", StringComparison.Ordinal))
                    table[line.dialogue_id] = line;
            }
            profiles[charId] = table;
            return true;
        }

        /// <summary>
        /// Llamar solo cuando la UI emitió los turnos sin ser interrumpida.
        /// La identidad del evento incluye su sesión, tema e IDs de hablantes.
        /// Se mantiene en memoria; guardar una marca de evento importante por SaveManager aparte.
        /// </summary>
        public bool TryMarkEmitted(V8DialogueContext ctx, string topic, IList<string> actors)
        {
            if (ctx == null || !ctx.OwningSystemValidatedEvent || string.IsNullOrWhiteSpace(ctx.EventSessionId)) return false;
            string token = ctx.EventSessionId + ":" + topic + ":" + string.Join(",", actors);
            if (!recentEventTokens.Add(token)) return false;
            recentEventOrder.Enqueue(token);
            while (recentEventOrder.Count > RecentEventLimit)
                recentEventTokens.Remove(recentEventOrder.Dequeue());
            return true;
        }

        public void ClearTemporaryCache()
        {
            profiles.Clear();
            recentEventTokens.Clear();
            recentEventOrder.Clear();
        }
    }
}
