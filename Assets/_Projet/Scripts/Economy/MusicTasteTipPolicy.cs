using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using VillaDelChef.Narrative.V8;
using VillaDelChef.Phone;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Economy
{
    public sealed class MusicVisitReactions
    {
        private readonly HashSet<string> songs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> genres = new HashSet<string>();

        public void Clear()
        {
            songs.Clear();
            genres.Clear();
        }

        public bool TryReact(string title, string artist, string tags, IList<string> preferences)
        {
            if (!MusicTasteTipPolicy.IsGenreCompatible(tags, preferences)) return false;
            bool fresh = true;
            if (!string.IsNullOrWhiteSpace(title))
                fresh = songs.Add(title.Trim() + "\0" + artist?.Trim());

            // Registrar también los alias de una pista ya oída en otra fuente.
            foreach (string genre in MusicTasteTipPolicy.CanonicalGenres(tags).Split('/'))
            {
                if (MusicTasteTipPolicy.IsGenreCompatible(genre, preferences))
                    fresh &= genres.Add(genre.Trim());
            }
            return fresh;
        }
    }

    /// <summary>
    /// Bonificación opcional por música realmente escuchada durante la visita o el paseo urbano.
    /// Prioridad:
    /// 1. CharacterSO.preferredMusicGenres (Inspector)
    /// 2. NarrativeV8/Profiles/<id>.json: preferred_music_genres
    /// 3. CustomerSO.preferredMusicGenres (Inspector del arquetipo)
    /// 4. MusicTasteTipPolicy.DefaultGenres (Canon de respaldo automático por CustomerArchetype)
    /// 
    /// Los gustos son reglas de diseño FICTICIAS de la obra, nunca inferencias sobre personas reales.
    /// </summary>
    public static class MusicTasteTipPolicy
    {
        // Parámetros para comensales en restaurante
        public const float PatienceDecayMultiplier = 0.95f;
        public const float RequiredListeningSeconds = 8f;
        public const float MinimumSatisfactionRatio = 0.50f;
        public const float BonusPercent = 0.05f;
        public const int MaximumBonusClp = 1500;
        // Preferencia leve de llegadas: si el género sonando coincide con los gustos
        // del tipo de cliente, su peso de aparición sube un poco (nunca filtra tipos
        // ni altera el tope de clientes por nivel).
        public const float ArrivalGenreWeightMultiplier = 1.25f;

        // Parámetros para peatones en la vía pública (Fase 5)
        public const float PedestrianListeningSecondsThreshold = 3f;
        public const float PedestrianHearingRadius = 16f;
        public const float PedestrianCooldownSeconds = 120f;
        public const int MinPedestrianBonusClp = 100;
        public const int MaxPedestrianBonusClp = 300;
        public const int MaxDailyPedestrianTipsPerCharacter = 2;

        private static readonly Dictionary<string, string[]> CachedV8Genres =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);

        /// <summary>
        /// Comprueba si Radio Elqui está efectivamente reproduciendo audio audible y entrega su género.
        /// Devuelve false si el juego está en pausa, la radio está cargando, detenida o con pista sin género.
        /// </summary>
        public static bool IsRadioPlaybackEffective(out string currentGenre)
        {
            bool effective = TryGetEffectiveTrack(out var song, out _);
            currentGenre = effective ? song.genre : null;
            return effective;
        }

        public static bool TryGetEffectiveTrack(out VillaMusicTrack song, out int sequence)
        {
            song = null;
            sequence = -1;
            if (Time.timeScale <= 0f) return false;

            var hub = UnifiedMusicHub.Instance;
            if (hub != null && (hub.IsPlaying || hub.IsLoading))
            {
                if (!hub.IsAudible || hub.IsLoading) return false;
                song = hub.Current;
                sequence = hub.PlaybackSequence;
            }
            else
            {
                var device = DeviceNowPlayingService.Instance;
                if (device == null) return false;
                song = device.Current;
                sequence = device.PlaybackSequence;
            }
            return song != null && !string.IsNullOrWhiteSpace(song.genre) && song.genre != "Desconocido";
        }

        /// <summary>
        /// Resuelve las preferencias musicales con la jerarquía canónica de 4 niveles:
        /// CharacterSO > V8 JSON > CustomerSO > Archetype Default.
        /// </summary>
        public static string[] ResolveGenres(CharacterSO character, CustomerSO customer)
        {
            // Nivel 1: CharacterSO explícito en Inspector
            if (character != null && character.preferredMusicGenres != null && character.preferredMusicGenres.Count > 0)
            {
                return character.preferredMusicGenres.ToArray();
            }

            // Nivel 2: Perfil JSON V8 opcional
            if (character != null)
            {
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
                                Debug.LogWarning("[MusicTasteTipPolicy] Perfil musical V8 inválido: " +
                                                 characterId + " (" + ex.Message + ")");
                            }
                        }
                        CachedV8Genres[characterId] = genres;
                    }
                    if (genres != null && genres.Length > 0) return genres;
                }
            }

            // Nivel 3: Respaldo de jugabilidad configurado en CustomerSO
            if (customer != null && customer.preferredMusicGenres != null && customer.preferredMusicGenres.Count > 0)
            {
                return customer.preferredMusicGenres.ToArray();
            }

            // Nivel 4: Valores por defecto del arquetipo
            return DefaultGenres(customer != null ? customer.archetype : CustomerArchetype.Normal);
        }

        public static string[] DefaultGenres(CustomerArchetype archetype)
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

            string[] heard = playingGenre.Replace("R&B", "rnb").Replace("r&b", "rnb").Split(new[] { '/', ',', ';', '|', '&', '+' },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in heard)
            {
                string genre = NormalizeGenre(part);
                if (string.IsNullOrEmpty(genre) || genre == "desconocido" || genre == "unknown" ||
                    genre == "other" || genre == "otros" || genre == "none" || genre == "ninguno")
                    continue;

                foreach (string preference in preferences)
                {
                    string favorite = NormalizeGenre(preference);
                    if (string.IsNullOrEmpty(favorite) || favorite == "desconocido" || favorite == "unknown" ||
                        favorite == "other" || favorite == "otros" || favorite == "none" || favorite == "ninguno")
                        continue;

                    // Comparación estricta de tokens normalizados:
                    // 'rap' no debe coincidir con 'trap' por coincidencia parcial de texto.
                    if (string.Equals(genre, favorite, StringComparison.Ordinal))
                        return true;
                }
            }
            return false;
        }

        public static string CanonicalGenres(string tags)
        {
            if (string.IsNullOrWhiteSpace(tags)) return "Desconocido";
            var genres = new List<string>();
            foreach (string tag in tags.Replace("R&B", "rnb").Replace("r&b", "rnb")
                .Split('/', ',', ';', '|', '&', '+', '\0'))
            {
                string genre = NormalizeGenre(tag);
                if (genre.Length > 0 && !genres.Contains(genre)) genres.Add(genre);
            }
            return genres.Count == 0 ? "Desconocido" : string.Join(" / ", genres);
        }

        public static string NormalizeGenre(string value)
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
                // Urbana / Rap / Trap / Hip-Hop
                case "hip hop": case "hiphop": case "rap": case "trap":
                case "urbano": case "urbana": case "urban": case "musica urbana":
                    return "urbano";

                // Reguetón / Dembow
                case "regueton": case "reggaeton": case "regeton": case "dembow":
                    return "reggaeton";

                // Pop y derivados
                case "latin pop": case "pop latino": case "pop": case "synthpop": case "electropop": case "dance pop":
                    return "pop";

                // Rock
                case "rock en espanol": case "rock latino": case "rock": case "hard rock": case "classic rock": case "rock and roll":
                case "rock n roll": case "rock n roll ": case "punk": case "grunge":
                    return "rock";

                // Indie y Alternativo
                case "indie": case "indie pop": case "indie rock":
                    return "indie";
                case "alternativo": case "alternative": case "musica alternativa": case "alt rock":
                    return "alternativo";

                // Cumbia
                case "cumbia": case "cumbia villera": case "nueva cumbia": case "cumbia chilena":
                    return "cumbia";

                // Ritmos Latinos
                case "latin": case "latin music": case "musica latina": case "latino": case "ritmo latino":
                    return "latino";
                case "reggae": return "reggae";
                case "salsa":
                    return "salsa";
                case "bachata":
                    return "bachata";

                // Electrónica y EDM
                case "musica electronica": case "electronic music": case "electronic": case "edm": case "electronica": case "techno": case "house":
                case "rave": case "electro": case "trance": case "dance":
                    return "electronica";

                // Jazz
                case "jazz": case "smooth jazz": case "bossa nova":
                    return "jazz";

                // Clásica
                case "classical music": case "classical": case "clasica": case "musica clasica": case "sinfonica": case "orquestal":
                    return "clasica";

                // Acústica
                case "acoustic": case "acustico": case "acustica": case "unplugged": case "instrumental":
                    return "acustica";

                // Folclore chileno / Radio Elqui
                case "folk music": case "folk rock": case "folk": case "folklore": case "folclor": case "folclore": case "cueca":
                case "musica chilena": case "folclore chileno": case "tonada": case "andina": case "tradicional":
                    return "folclore";

                case "balada": case "baladas": case "ballad": case "ballads":
                case "balada romantica": case "baladas romanticas":
                    return "baladas";

                // Lo-Fi & R&B
                case "lo fi": case "lofi": case "chillhop":
                    return "lofi";
                case "r b": case "rnb": case "r and b":
                    return "rnb";

                // Desconocidos / Sin bonus
                case "desconocido": case "unknown": case "other": case "otros":
                case "none": case "ninguno": case "sin genero":
                    return string.Empty;

                default:
                    return string.Empty;
            }
        }

        /// <summary>
        /// Avanza solo con audio realmente reproduciéndose, cliente en mesa y
        /// género compatible; el tiempo no avanza con pausa, buffering o error.
        /// La escucha acumulada es de una única visita, nunca entre clientes.
        /// </summary>
        public static float CountListeningSeconds(float previousSeconds, float deltaTime,
            bool seated, bool audioPlaying, string genre, IList<string> preferences)
        {
            bool listening = seated && audioPlaying && deltaTime > 0f &&
                previousSeconds < RequiredListeningSeconds && IsGenreCompatible(genre, preferences);
            return AccumulateListeningSeconds(previousSeconds, deltaTime, listening);
        }

        internal static float AccumulateListeningSeconds(float previousSeconds, float deltaTime, bool listening)
        {
            float elapsed = Mathf.Clamp(previousSeconds, 0f, RequiredListeningSeconds);
            if (!listening || deltaTime <= 0f || elapsed >= RequiredListeningSeconds)
                return elapsed;
            return Mathf.Min(RequiredListeningSeconds, elapsed + deltaTime);
        }

        /// <summary>
        /// Propina musical del 5% sobre el plato, máximo $1.500 por comensal y
        /// una sola vez en su cobro real. No requiere ganar la lotería de propina
        /// habitual; debe haber escuchado música compatible al menos 8 segundos.
        /// </summary>
        public static int CalculateBonus(int dishPrice, float patienceRatio, float listeningSeconds)
        {
            if (dishPrice <= 0 || float.IsNaN(patienceRatio) ||
                patienceRatio <= MinimumSatisfactionRatio ||
                listeningSeconds < RequiredListeningSeconds)
                return 0;
            return Mathf.Clamp(Mathf.RoundToInt(dishPrice * BonusPercent), 0, MaximumBonusClp);
        }

        /// <summary>
        /// Acumula tiempo de escucha para peatones en la vía pública dentro del radio de alcance acústico.
        /// </summary>
        public static float CountPedestrianListeningSeconds(float previousSeconds, float deltaTime,
            bool withinRange, bool audioPlaying, string genre, IList<string> preferences)
        {
            float elapsed = Mathf.Clamp(previousSeconds, 0f, PedestrianListeningSecondsThreshold);
            if (!withinRange || !audioPlaying || deltaTime <= 0f || elapsed >= PedestrianListeningSecondsThreshold ||
                !IsGenreCompatible(genre, preferences))
                return elapsed;
            return Mathf.Min(PedestrianListeningSecondsThreshold, elapsed + deltaTime);
        }

        /// <summary>
        /// Calcula una pequeña propina de peatón ($100 a $300 CLP), menor que una propina de mesa,
        /// calibrada de forma consistente por personaje.
        /// </summary>
        public static int CalculatePedestrianBonus(string characterId)
        {
            int seed = !string.IsNullOrEmpty(characterId) ? characterId.GetHashCode() : 42;
            int step = Mathf.Abs(seed % 5); // 0, 1, 2, 3, 4
            int bonus = MinPedestrianBonusClp + (step * 50); // $100, $150, $200, $250, $300 CLP
            return Mathf.Clamp(bonus, MinPedestrianBonusClp, MaxPedestrianBonusClp);
        }
    }
}
