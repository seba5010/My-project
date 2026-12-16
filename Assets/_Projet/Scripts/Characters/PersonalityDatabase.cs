using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Datos de personalidad escritos por el propietario para un CharacterSO.
    /// Los nombres de campos son el contrato JSON documentado en FORMATO_PERSONALIDADES.md.
    /// </summary>
    [Serializable]
    public sealed class PersonalityProfile
    {
        public string id;
        public string estilo;
        public string[] muletillas;
        public string[] saludo;
        public string[] pedido;
        public string[] comida_rica;
        public string[] comida_mala;
        public string[] espera_larga;
        public string[] enojo;
        public string[] despedida;
        public string[] propina;
        public string[] como_ayudante;
        public string[] telefono_chat;
        public string[] musica_gusta;
        public string[] musica_no_gusta;
        public string[] gustos_comida;
        public string[] generos_musica;
    }

    /// <summary>
    /// Carga perezosa de los datasets autorales ubicados en Resources/Personalities.
    /// Nunca sustituye el fallback recibido cuando falta un perfil, un contexto o una línea válida.
    /// </summary>
    public static class PersonalityDatabase
    {
        public const string ResourcePath = "Personalities";

        public const string Saludo = "saludo";
        public const string Pedido = "pedido";
        public const string ComidaRica = "comida_rica";
        public const string ComidaMala = "comida_mala";
        public const string EsperaLarga = "espera_larga";
        public const string Enojo = "enojo";
        public const string Despedida = "despedida";
        public const string Propina = "propina";
        public const string ComoAyudante = "como_ayudante";
        public const string TelefonoChat = "telefono_chat";
        public const string MusicaGusta = "musica_gusta";
        public const string MusicaNoGusta = "musica_no_gusta";

        private static readonly Dictionary<string, PersonalityProfile> Profiles =
            new Dictionary<string, PersonalityProfile>(StringComparer.OrdinalIgnoreCase);

        private static readonly Dictionary<string, string> LastLines =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static bool loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            loaded = false;
            Profiles.Clear();
            LastLines.Clear();
        }

        /// <summary>
        /// Descarta la caché y carga los TextAsset entregados. Si assets es null,
        /// lee todos los TextAsset de Resources/Personalities. Un JSON defectuoso
        /// se omite con warning sin impedir la carga de los demás perfiles.
        /// </summary>
        public static void Reload(IEnumerable<TextAsset> assets = null)
        {
            loaded = true;
            Profiles.Clear();
            LastLines.Clear();

            bool loadingFromResources = assets == null;
            IEnumerable<TextAsset> source = assets ?? Resources.LoadAll<TextAsset>(ResourcePath);
            foreach (TextAsset asset in source)
            {
                if (asset == null)
                {
                    Debug.LogWarning("[PersonalityDatabase] TextAsset nulo omitido.");
                    continue;
                }

                if (loadingFromResources && string.Equals(asset.name, "README", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                string sourceName = string.IsNullOrWhiteSpace(asset.name) ? "(sin nombre)" : asset.name;
                PersonalityProfile profile;
                try
                {
                    profile = JsonUtility.FromJson<PersonalityProfile>(asset.text);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PersonalityDatabase] JSON inválido en '{sourceName}': {ex.Message}");
                    continue;
                }

                if (profile == null)
                {
                    Debug.LogWarning($"[PersonalityDatabase] JSON inválido en '{sourceName}': no contiene un perfil.");
                    continue;
                }

                profile.id = CleanText(profile.id);
                if (string.IsNullOrEmpty(profile.id))
                {
                    Debug.LogWarning($"[PersonalityDatabase] Perfil sin id válido en '{sourceName}'; omitido.");
                    continue;
                }

                if (Profiles.ContainsKey(profile.id))
                {
                    Debug.LogWarning($"[PersonalityDatabase] Id duplicado '{profile.id}' en '{sourceName}'; se conserva el primer perfil.");
                    continue;
                }

                Sanitize(profile);
                Profiles.Add(profile.id, profile);
            }
        }

        /// <summary>
        /// Obtiene una línea autoral aleatoria para el personaje y contexto.
        /// Si hay dos o más opciones, nunca repite la última entregada para ese mismo par.
        /// Sin dataset o contexto disponible devuelve genericFallback sin alterar el juego actual.
        /// </summary>
        public static string GetLine(string characterId, string contexto, string genericFallback = "")
        {
            string fallback = genericFallback ?? string.Empty;
            if (string.IsNullOrWhiteSpace(characterId) || string.IsNullOrWhiteSpace(contexto)) return fallback;

            EnsureLoaded();
            string normalizedId = characterId.Trim();
            string normalizedContext = contexto.Trim().ToLowerInvariant();
            if (!Profiles.TryGetValue(normalizedId, out PersonalityProfile profile)) return fallback;

            string[] lines = GetContextLines(profile, normalizedContext);
            if (lines == null || lines.Length == 0) return fallback;

            string key = normalizedId + "\u001f" + normalizedContext;
            LastLines.TryGetValue(key, out string lastLine);

            string selected;
            if (lines.Length == 1)
            {
                selected = lines[0];
            }
            else
            {
                int candidateCount = lines.Length - (string.IsNullOrEmpty(lastLine) ? 0 : 1);
                if (candidateCount <= 0) candidateCount = 1;
                int randomIndex = UnityEngine.Random.Range(0, candidateCount);
                selected = null;

                for (int i = 0; i < lines.Length; i++)
                {
                    if (string.Equals(lines[i], lastLine, StringComparison.Ordinal)) continue;
                    if (randomIndex == 0)
                    {
                        selected = lines[i];
                        break;
                    }
                    randomIndex--;
                }

                // Respaldo defensivo ante un estado de caché imposible tras una recarga externa.
                if (string.IsNullOrEmpty(selected)) selected = lines[0];
            }

            LastLines[key] = selected;
            return selected;
        }

        /// <summary>
        /// Devuelve el perfil cargado para el characterId (insensible a mayúsculas), si existe.
        /// </summary>
        public static bool TryGetProfile(string characterId, out PersonalityProfile profile)
        {
            profile = null;
            if (string.IsNullOrWhiteSpace(characterId)) return false;

            EnsureLoaded();
            return Profiles.TryGetValue(characterId.Trim(), out profile);
        }

        private static void EnsureLoaded()
        {
            if (!loaded) Reload();
        }

        private static string[] GetContextLines(PersonalityProfile profile, string contexto)
        {
            switch (contexto)
            {
                case Saludo: return profile.saludo;
                case Pedido: return profile.pedido;
                case ComidaRica: return profile.comida_rica;
                case ComidaMala: return profile.comida_mala;
                case EsperaLarga: return profile.espera_larga;
                case Enojo: return profile.enojo;
                case Despedida: return profile.despedida;
                case Propina: return profile.propina;
                case ComoAyudante: return profile.como_ayudante;
                case TelefonoChat: return profile.telefono_chat;
                case MusicaGusta: return profile.musica_gusta;
                case MusicaNoGusta: return profile.musica_no_gusta;
                default: return null;
            }
        }

        private static void Sanitize(PersonalityProfile profile)
        {
            profile.estilo = CleanText(profile.estilo);
            profile.muletillas = CleanArray(profile.muletillas);
            profile.saludo = CleanArray(profile.saludo);
            profile.pedido = CleanArray(profile.pedido);
            profile.comida_rica = CleanArray(profile.comida_rica);
            profile.comida_mala = CleanArray(profile.comida_mala);
            profile.espera_larga = CleanArray(profile.espera_larga);
            profile.enojo = CleanArray(profile.enojo);
            profile.despedida = CleanArray(profile.despedida);
            profile.propina = CleanArray(profile.propina);
            profile.como_ayudante = CleanArray(profile.como_ayudante);
            profile.telefono_chat = CleanArray(profile.telefono_chat);
            profile.musica_gusta = CleanArray(profile.musica_gusta);
            profile.musica_no_gusta = CleanArray(profile.musica_no_gusta);
            profile.gustos_comida = CleanArray(profile.gustos_comida);
            profile.generos_musica = CleanArray(profile.generos_musica);
        }

        private static string[] CleanArray(string[] values)
        {
            if (values == null || values.Length == 0) return Array.Empty<string>();

            List<string> clean = new List<string>(values.Length);
            HashSet<string> unique = new HashSet<string>(StringComparer.Ordinal);
            foreach (string value in values)
            {
                string text = CleanText(value);
                if (!string.IsNullOrEmpty(text) && unique.Add(text)) clean.Add(text);
            }
            return clean.ToArray();
        }

        private static string CleanText(string value)
        {
            return string.IsNullOrWhiteSpace(value) ? string.Empty : value.Trim();
        }
    }
}
