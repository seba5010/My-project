using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using VillaDelChef.Narrative.V8;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Bonificacion opcional por musica realmente escuchada durante la visita.
    /// Prioridad: gustos de CharacterSO > perfil narrativo V8 > arquetipo de comensal.
    /// Los gustos de arquetipo son reglas de diseno FICTICIAS, nunca inferencias
    /// sobre gustos personales de las personas que inspiran a los personajes.
    /// No se consultan cuentas, preferencias privadas ni historial musical.
    /// </summary>
    public static class MusicTasteTipPolicy
    {
        public const float RequiredListeningSeconds = 8f;
        public const float MinimumSatisfactionRatio = 0.50f;
        public const float BonusPercent = 0.05f;
        public const int MaximumBonusClp = 1500;

        private static readonly Dictionary<string, string[]> CachedV8Genres =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Cada personaje puede definir generos propios en el Inspector o en el JSON V8.
        /// El arquetipo aporta compatibilidad por defecto hasta que se autoricen gustos
        /// particulares de ficcion. Un perfil vacio nunca inventa datos de un chat.
        /// </summary>
        public static string[] ResolveGenres(CharacterSO character, CustomerSO customer)
        {
            if (character != null)
            {
                if (character.preferredMusicGenres != null && character.preferredMusicGenres.Count > 0)
                    return character.preferredMusicGenres.ToArray();

                string characterId = V8IdentityResolver.NormalizeId(character.characterID);
                if (!string.IsNullOrEmpty(characterId))
                {
                    if (!CachedV8Genres.TryGetValue(characterId, out string[] genres))
                    {
                        genres = Array.Empty<string>();
                        TextAsset asset = Resources.Load<TextAsset>("NarrativeV8/Profiles/" + characterId);
                        if (asset != null)
                        {
                            try
                            {
                                var profile = JsonUtility.FromJson<V8CharacterProfile>(asset.text);
                                if (profile != null &&
                                    string.Equals(V8IdentityResolver.NormalizeId(profile.character_id), characterId,
                                        StringComparison.OrdinalIgnoreCase) &&
                                    profile.preferred_music_genres != null)
                                {
                                    genres = profile.preferred_music_genres;
                                }
                            }
                            catch (Exception ex)
                            {
                                Debug.LogWarning("[MusicTasteTipPolicy] Perfil musical V8 invalido: " +
                                                 characterId + " (" + ex.Message + ")");
                            }
                        }
                        CachedV8Genres[characterId] = genres;
                    }
                    if (genres.Length > 0) return genres;
                }
            }
            return DefaultGenres(customer != null ? customer.archetype : CustomerArchetype.Normal);
        }

        private static string[] DefaultGenres(CustomerArchetype archetype)
        {
            switch (archetype)
            {
                case CustomerArchetype.Impaciente: return new[] { "rock", "electronica" };
                case CustomerArchetype.Generoso: return new[] { "cumbia", "folclore" };
                case CustomerArchetype.Gourmet: return new[] { "jazz", "acustica" };
                case CustomerArchetype.VIP: return new[] { "jazz", "indie" };
                case CustomerArchetype.CriticoGastronomico: return new[] { "jazz", "clasica" };
                case CustomerArchetype.Turista: return new[] { "latino", "cumbia" };
                case CustomerArchetype.Familia: return new[] { "pop", "cumbia" };
                case CustomerArchetype.Celebridad: return new[] { "urbano", "pop" };
                case CustomerArchetype.MisionEspecial: return Array.Empty<string>();
                default: return new[] { "pop", "latino" };
            }
        }

        public static bool IsGenreCompatible(string playingGenre, IList<string> preferences)
        {
            if (string.IsNullOrWhiteSpace(playingGenre) || preferences == null || preferences.Count == 0)
                return false;

            string[] heard = playingGenre.Split(new[] { '/', ',', ';', '|', '&', '+' },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in heard)
            {
                string genre = NormalizeGenre(part);
                if (string.IsNullOrEmpty(genre) || genre == "desconocido" || genre == "unknown" ||
                    genre == "other" || genre == "otros")
                    continue;

                foreach (string preference in preferences)
                {
                    string favorite = NormalizeGenre(preference);
                    if (string.IsNullOrEmpty(favorite) || favorite == "desconocido" || favorite == "unknown")
                        continue;
                    // Evitar coincidencias parciales: 'rap' no debe coincidir con 'trap'
                    // por accidente. Las familias equivalentes se unifican en NormalizeGenre.
                    if (string.Equals(genre, favorite, StringComparison.Ordinal))
                        return true;
                }
            }
            return false;
        }

        private static string NormalizeGenre(string value)
        {
            if (string.IsNullOrWhiteSpace(value)) return string.Empty;
            var builder = new StringBuilder();
            foreach (char letter in value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD))
            {
                if (CharUnicodeInfo.GetUnicodeCategory(letter) == UnicodeCategory.NonSpacingMark)
                    continue;
                builder.Append(char.IsLetterOrDigit(letter) ? letter : ' ');
            }
            string normalized = string.Join(" ", builder.ToString().Split(
                new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
            switch (normalized)
            {
                case "hip hop": case "hiphop": case "rap": case "trap":
                case "urbana": case "urban": case "musica urbana": return "urbano";
                case "regueton": case "reggaeton": return "reggaeton";
                case "latin": case "latin music": case "musica latina": return "latino";
                case "electronic": case "edm": case "electronica": return "electronica";
                case "folk": case "folklore": case "folclor": return "folclore";
                case "classical": case "clasica": return "clasica";
                case "acoustic": case "acustico": case "acustica": return "acustica";
                case "lo fi": case "lofi": return "lofi";
                case "r b": case "rnb": return "rnb";
                default: return normalized;
            }
        }

        /// <summary>
        /// Avanza solo con audio realmente reproduciendose, cliente en mesa y
        /// genero compatible; el tiempo no avanza con pausa, buffering o error.
        /// La escucha acumulada es de una unica visita, nunca entre clientes.
        /// </summary>
        public static float CountListeningSeconds(float previousSeconds, float deltaTime,
            bool seated, bool audioPlaying, string genre, IList<string> preferences)
        {
            float elapsed = Mathf.Clamp(previousSeconds, 0f, RequiredListeningSeconds);
            if (!seated || !audioPlaying || deltaTime <= 0f || elapsed >= RequiredListeningSeconds ||
                !IsGenreCompatible(genre, preferences))
                return elapsed;
            return Mathf.Min(RequiredListeningSeconds, elapsed + deltaTime);
        }

        /// <summary>
        /// Propina musical del 5% sobre el plato, maximo $1.500 por cliente y
        /// una sola vez en su cobro real. No requiere ganar la loteria de propina
        /// habitual; debe haber escuchado musica compatible al menos 8 segundos.
        /// </summary>
        public static int CalculateBonus(int dishPrice, float patienceRatio, float listeningSeconds)
        {
            if (dishPrice <= 0 || float.IsNaN(patienceRatio) ||
                patienceRatio <= MinimumSatisfactionRatio ||
                listeningSeconds < RequiredListeningSeconds)
                return 0;
            return Mathf.Clamp(Mathf.RoundToInt(dishPrice * BonusPercent), 0, MaximumBonusClp);
        }
    }
}
