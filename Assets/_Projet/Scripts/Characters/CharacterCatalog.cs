using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Characters
{
    public enum CharacterFilter
    {
        All = 0,
        Player = 1,
        Helper = 2,
        Customer = 3
    }

    [Serializable]
    public class CharacterIndexEntry
    {
        public string id;
        public string displayName;
        public bool selectableAsPlayer;
        public bool selectableAsHelper;
        public bool selectableAsCustomer;
    }

    [Serializable]
    public class CharacterIndexRoot
    {
        public CharacterIndexEntry[] characters;
    }

    /// <summary>
    /// Catálogo estático con carga perezosa (lazy) de CharacterSO desde Resources/Characters.
    /// Lee un índice JSON liviano (character_index.json) para filtrar sin cargar spritesheets
    /// hasta que un personaje específico sea requerido.
    /// </summary>
    public static class CharacterCatalog
    {
        private const string IndexResourcePath = "Characters/character_index";
        private const string CharactersResourceFolder = "Characters";
        public const float DefaultTrimIntervalSeconds = 60f;

        private static bool _initialized;
        private static bool _usingFallbackLoadAll;
        private static float _lastTrimTime = float.NegativeInfinity;
        private static readonly List<CharacterIndexEntry> _entries = new List<CharacterIndexEntry>();
        private static readonly Dictionary<string, CharacterIndexEntry> _entryById =
            new Dictionary<string, CharacterIndexEntry>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, CharacterSO> _cache =
            new Dictionary<string, CharacterSO>(StringComparer.OrdinalIgnoreCase);

        public static bool IsUsingFallbackLoadAll
        {
            get
            {
                EnsureInitialized();
                return _usingFallbackLoadAll;
            }
        }

        public static int CachedCount => _cache.Count;
        public static float LastTrimTime => _lastTrimTime;

        public static bool IsCached(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return false;
            return _cache.TryGetValue(id.Trim(), out CharacterSO cached) && cached != null;
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _entries.Clear();
            _entryById.Clear();

            TextAsset indexAsset = Resources.Load<TextAsset>(IndexResourcePath);
            if (indexAsset != null && !string.IsNullOrWhiteSpace(indexAsset.text))
            {
                try
                {
                    CharacterIndexRoot root = JsonUtility.FromJson<CharacterIndexRoot>(indexAsset.text);
                    if (root != null && root.characters != null && root.characters.Length > 0)
                    {
                        _usingFallbackLoadAll = false;
                        for (int i = 0; i < root.characters.Length; i++)
                        {
                            CharacterIndexEntry entry = root.characters[i];
                            if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;
                            _entries.Add(entry);
                            if (!_entryById.ContainsKey(entry.id))
                            {
                                _entryById[entry.id] = entry;
                            }
                        }
                        return;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[CharacterCatalog] Error al parsear {IndexResourcePath}.json, usando fallback LoadAll: {ex.Message}");
                }
            }

            // Fallback seguro si el índice no existe o está vacío/corrupto: mantiene comportamiento original.
            _usingFallbackLoadAll = true;
            CharacterSO[] all = Resources.LoadAll<CharacterSO>(CharactersResourceFolder);
            if (all == null) return;

            for (int i = 0; i < all.Length; i++)
            {
                CharacterSO ch = all[i];
                if (ch == null) continue;
                string id = !string.IsNullOrWhiteSpace(ch.characterID) ? ch.characterID.Trim() : ch.name;
                if (string.IsNullOrWhiteSpace(id)) continue;

                var entry = new CharacterIndexEntry
                {
                    id = id,
                    displayName = string.IsNullOrWhiteSpace(ch.displayName) ? id : ch.displayName,
                    selectableAsPlayer = ch.selectableAsPlayer,
                    selectableAsHelper = ch.selectableAsHelper,
                    selectableAsCustomer = ch.canAppearAsCustomer
                };

                _entries.Add(entry);
                if (!_entryById.ContainsKey(id)) _entryById[id] = entry;
                if (!_cache.ContainsKey(id)) _cache[id] = ch;
                if (!string.IsNullOrWhiteSpace(ch.name) && !_cache.ContainsKey(ch.name)) _cache[ch.name] = ch;
            }
        }

        public static List<string> GetIds(CharacterFilter filter = CharacterFilter.All)
        {
            // Los personajes deshabilitados temporalmente no se ofrecen como protagonista,
            // ayudante ni cliente; con All se siguen resolviendo (partidas antiguas, catálogo).
            return GetIds(entry => filter switch
            {
                CharacterFilter.Player => entry.selectableAsPlayer && !TemporarilyDisabledCharacters.IsDisabled(entry.id),
                CharacterFilter.Helper => entry.selectableAsHelper && !TemporarilyDisabledCharacters.IsDisabled(entry.id),
                CharacterFilter.Customer => entry.selectableAsCustomer && !TemporarilyDisabledCharacters.IsDisabled(entry.id),
                _ => true
            });
        }

        public static List<string> GetIds(Predicate<CharacterIndexEntry> filter)
        {
            EnsureInitialized();
            var result = new List<string>(_entries.Count);
            for (int i = 0; i < _entries.Count; i++)
            {
                CharacterIndexEntry entry = _entries[i];
                if (entry == null || string.IsNullOrWhiteSpace(entry.id)) continue;
                if (filter == null || filter(entry))
                {
                    result.Add(entry.id);
                }
            }
            return result;
        }

        public static bool TryGetEntry(string id, out CharacterIndexEntry entry)
        {
            EnsureInitialized();
            if (string.IsNullOrWhiteSpace(id))
            {
                entry = null;
                return false;
            }
            return _entryById.TryGetValue(id.Trim(), out entry);
        }

        public static CharacterSO Load(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            EnsureInitialized();

            string normalized = id.Trim();
            if (_cache.TryGetValue(normalized, out CharacterSO cached) && cached != null)
            {
                return cached;
            }

            CharacterSO loaded = Resources.Load<CharacterSO>($"{CharactersResourceFolder}/{normalized}");
            if (loaded == null && _entryById.TryGetValue(normalized, out CharacterIndexEntry entry) &&
                !string.IsNullOrWhiteSpace(entry.id) &&
                !string.Equals(entry.id, normalized, StringComparison.Ordinal))
            {
                loaded = Resources.Load<CharacterSO>($"{CharactersResourceFolder}/{entry.id}");
            }

            if (loaded == null)
            {
                // Fallback para partidas antiguas que guardaron el nombre del asset o distinta capitalización
                CharacterSO[] all = Resources.LoadAll<CharacterSO>(CharactersResourceFolder);
                if (all != null)
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        CharacterSO candidate = all[i];
                        if (candidate == null) continue;
                        if (string.Equals(candidate.characterID, normalized, StringComparison.OrdinalIgnoreCase) ||
                            string.Equals(candidate.name, normalized, StringComparison.OrdinalIgnoreCase))
                        {
                            loaded = candidate;
                            break;
                        }
                    }
                }
            }

            if (loaded != null)
            {
                _cache[normalized] = loaded;
                if (!string.IsNullOrWhiteSpace(loaded.characterID))
                {
                    _cache[loaded.characterID.Trim()] = loaded;
                }
                if (!string.IsNullOrWhiteSpace(loaded.name))
                {
                    _cache[loaded.name] = loaded;
                }
            }

            return loaded;
        }

        /// <summary>Suelta las referencias guardadas sin descargar nada; el índice se conserva.</summary>
        public static void VaciarCache() => _cache.Clear();

        /// <summary>
        /// Elige al azar entre los ids y carga solo lo que prueba: los que no sirven salen de la lista
        /// y se sueltan. Cada uno de los que sirven tiene la misma probabilidad.
        /// </summary>
        public static CharacterSO TomarAlAzar(List<string> ids, Predicate<CharacterSO> sirve)
        {
            while (ids != null && ids.Count > 0)
            {
                int i = UnityEngine.Random.Range(0, ids.Count);
                CharacterSO ch = Load(ids[i]);
                if (ch != null && (sirve == null || sirve(ch))) return ch;
                Release(ids[i]);
                ids.RemoveAt(i);
            }
            return null;
        }

        public static void Release(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return;
            string normalized = id.Trim();

            if (_cache.TryGetValue(normalized, out CharacterSO removed))
            {
                _cache.Remove(normalized);
                if (removed != null)
                {
                    if (!string.IsNullOrWhiteSpace(removed.characterID)) _cache.Remove(removed.characterID.Trim());
                    if (!string.IsNullOrWhiteSpace(removed.name)) _cache.Remove(removed.name);
                }
            }
        }

        public static void ReleaseAllExcept(IEnumerable<string> ids)
        {
            PruneCacheExcept(ids);
            Resources.UnloadUnusedAssets();
        }

        /// <summary>
        /// Libera de la caché cualquier personaje que no esté en <paramref name="keepIds"/>
        /// y ejecuta <see cref="Resources.UnloadUnusedAssets"/> como máximo una vez cada
        /// <paramref name="minIntervalSeconds"/> segundos de juego (o inmediatamente si <paramref name="force"/> es true).
        /// </summary>
        public static bool TrimUnused(IEnumerable<string> keepIds, bool force = false, float minIntervalSeconds = DefaultTrimIntervalSeconds)
        {
            float interval = Mathf.Max(0f, minIntervalSeconds);
            float now = Time.unscaledTime;

            if (!force && !float.IsNegativeInfinity(_lastTrimTime) && now >= _lastTrimTime && (now - _lastTrimTime) < interval)
            {
                return false;
            }

            PruneCacheExcept(keepIds);
            _lastTrimTime = now;
            Resources.UnloadUnusedAssets();
            return true;
        }

        private static void PruneCacheExcept(IEnumerable<string> ids)
        {
            var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (ids != null)
            {
                foreach (string id in ids)
                {
                    if (!string.IsNullOrWhiteSpace(id))
                    {
                        keep.Add(id.Trim());
                    }
                }
            }

            var toRemove = new List<string>();
            foreach (var kvp in _cache)
            {
                string key = kvp.Key;
                CharacterSO ch = kvp.Value;
                bool shouldKeep = keep.Contains(key) ||
                    (ch != null && !string.IsNullOrWhiteSpace(ch.characterID) && keep.Contains(ch.characterID.Trim())) ||
                    (ch != null && !string.IsNullOrWhiteSpace(ch.name) && keep.Contains(ch.name));
                if (!shouldKeep)
                {
                    toRemove.Add(key);
                }
            }

            for (int i = 0; i < toRemove.Count; i++)
            {
                _cache.Remove(toRemove[i]);
            }
        }

        public static void ResetCacheForTests()
        {
            _initialized = false;
            _usingFallbackLoadAll = false;
            _lastTrimTime = float.NegativeInfinity;
            _entries.Clear();
            _entryById.Clear();
            _cache.Clear();
        }
    }
}
