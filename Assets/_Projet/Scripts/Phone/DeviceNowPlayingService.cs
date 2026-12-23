using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Economy;

namespace VillaDelChef.Phone
{
    public sealed class DeviceMusicSettings
    {
        public bool detect;
        public bool lookup;
        public Dictionary<string, string> genres = new Dictionary<string, string>();

        public static DeviceMusicSettings ReadPreferences(string libraryJson, Func<string> readLegacy)
        {
            JToken section = libraryJson == null ? null : JObject.Parse(libraryJson)["deviceMusic"];
            string legacy = section == null ? readLegacy() : null;
            DeviceMusicSettings saved = section?.ToObject<DeviceMusicSettings>() ??
                (legacy == null ? null : JsonConvert.DeserializeObject<DeviceMusicSettings>(legacy));
            return saved?.genres != null ? saved : new DeviceMusicSettings();
        }

        public string MergeInto(string libraryJson)
        {
            // Solo una biblioteca inexistente permite empezar desde cero.
            JObject root = libraryJson == null ? new JObject() : JObject.Parse(libraryJson);
            root["deviceMusic"] = JObject.FromObject(this);
            return root.ToString(Formatting.Indented);
        }

        public bool ShouldLookup(string songKey, bool apiAvailable) =>
            detect && lookup && apiAvailable && songKey != null && !genres.ContainsKey(songKey);

        public static string Key(string title, string artist)
        {
            using var hash = System.Security.Cryptography.SHA256.Create();
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(title.Length + ":" + title + artist);
            return Convert.ToBase64String(hash.ComputeHash(bytes));
        }

        public string Genre(string key) =>
            detect && lookup && genres.TryGetValue(key, out string genre) ? genre : null;

        public string SearchUrl(string title, string artist)
        {
            if (!detect || !lookup || genres.ContainsKey(Key(title, artist))) return null;
            return "https://itunes.apple.com/search?term=" +
                Uri.EscapeDataString((title + " " + artist).Trim()) + "&entity=song&limit=1";
        }

        public void Remember(string key, string genre) =>
            genres[key] = MusicTasteTipPolicy.CanonicalGenres(genre);
    }

    public sealed class DeviceNowPlayingService : MonoBehaviour
    {
        public static DeviceNowPlayingService Instance { get; private set; }
        public enum SourceKind { None, Windows, Android }

        public static SourceKind SelectSource(RuntimePlatform platform) => platform switch
        {
            RuntimePlatform.Android => SourceKind.Android,
            RuntimePlatform.WindowsEditor or RuntimePlatform.WindowsPlayer => SourceKind.Windows,
            _ => SourceKind.None
        };

        public static bool Supported(RuntimePlatform platform) => SelectSource(platform) != SourceKind.None;
        public bool NeedsAccess => Detect && source is AndroidNowPlayingSource android && !android.HasAccess;

        public void OpenNotificationSettings()
        {
            if (NeedsAccess) ((AndroidNowPlayingSource)source).OpenSettings();
        }

        private DeviceMusicSettings settings = new DeviceMusicSettings();
        private IDeviceNowPlayingSource source;
        private CancellationTokenSource cancellation;
        private UnityWebRequest request;
        private string path, key;
        private VillaMusicTrack track;
        private bool awaitingRefresh;
        // Radio uses nonnegative playback IDs. Customers start at -1.
        private static int sequence = -1;
        public int PlaybackSequence { get; private set; }
        public bool Detect => settings.detect;
        public bool Lookup => settings.lookup;
        public string LastError { get; private set; }
        public event Action Changed;

        private void NotifyChanged() =>
            VillaDelChef.Core.GameEvents.SafeInvokeAction(Changed, nameof(Changed));

        public static bool RadioBusy
        {
            get
            {
                var radio = CustomRadioManager.Instance;
                return radio != null && (radio.IsPlaying || radio.IsLoading);
            }
        }

        public VillaMusicTrack Current => Detect && isActiveAndEnabled && !RadioBusy && !awaitingRefresh ? track : null;

        public static bool TryParse(string json, out VillaMusicTrack song)
        {
            song = null;
            if (string.IsNullOrWhiteSpace(json) || json.Length > 16384) return false;
            try
            {
                JObject data = JObject.Parse(json);
                if (data["playing"]?.Type != JTokenType.Boolean || !(bool)data["playing"] ||
                    data["title"]?.Type != JTokenType.String ||
                    (data["artist"] != null && data["artist"].Type != JTokenType.String)) return false;
                string title = ((string)data["title"]).Trim();
                string artist = ((string)data["artist"] ?? "").Trim();
                if (title.Length == 0 || title.Length > 512 || artist.Length > 512) return false;
                song = new VillaMusicTrack { title = title, artist = artist, genre = "Desconocido" };
                return true;
            }
            catch (JsonException) { return false; }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { enabled = false; return; }
            SourceKind kind = SelectSource(Application.platform);
            if (kind == SourceKind.Android) source = new AndroidNowPlayingSource();
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            if (kind == SourceKind.Windows) source = new WindowsNowPlayingSource(Application.isEditor
                ? Path.Combine(Application.dataPath, "_Projet/Scripts/Phone/DeviceNowPlaying.ps1")
                : Path.Combine(Application.streamingAssetsPath, "DeviceNowPlaying.ps1"));
#endif
            if (source == null) { enabled = false; return; }
            Instance = this;
            path = Path.Combine(Application.persistentDataPath, "RadioElqui", "musica_usuario.json");
            try
            {
                settings = DeviceMusicSettings.ReadPreferences(
                    File.Exists(path) ? File.ReadAllText(path) : null,
                    () =>
                    {
                        string legacyPath = Path.Combine(Path.GetDirectoryName(path), "musica_dispositivo.json");
                        return File.Exists(legacyPath) ? File.ReadAllText(legacyPath) : null;
                    });
            }
            catch (Exception) { Warn(); }

        }

#if UNITY_EDITOR
        private static bool warned;
#endif
        private static void Warn()
        {
#if UNITY_EDITOR
            if (warned) return;
            warned = true;
            Debug.LogWarning("Radio Elqui no pudo acceder a la música del equipo o a sus preferencias.");
#endif
        }

        private void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                string merged = settings.MergeInto(File.Exists(path) ? File.ReadAllText(path) : null);
                string temp = path + ".tmp";
                File.WriteAllText(temp, merged);
                if (!File.Exists(path)) File.Move(temp, path);
                else
                {
                    string backup = path + ".previous";
                    try
                    {
                        File.Replace(temp, path, backup, true);
                        if (File.Exists(backup)) File.Delete(backup);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(temp, path, true);
                        File.Delete(temp);
                    }
                }
            }
            catch (Exception) { Warn(); }
        }

        public void Configure(bool detect, bool lookup)
        {
            if (source == null) return;
            StopReading();
            settings.detect = detect;
            settings.lookup = lookup;
            if (!lookup) LastError = null;
            Save();
            if (isActiveAndEnabled) BeginReading();
            NotifyChanged();
        }

        private void OnDisable() => StopReading();
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void OnEnable() => BeginReading();

        private void BeginReading()
        {
            if (!Detect || source == null || cancellation != null) return;
            cancellation = new CancellationTokenSource();
            StartCoroutine(Poll(cancellation.Token));
        }

        private void StopReading()
        {
            cancellation?.Cancel();
            cancellation?.Dispose();
            cancellation = null;
            StopAllCoroutines();
            request?.Abort();
            request?.Dispose();
            request = null;
            key = null;
            track = null;
        }

        private IEnumerator Poll(CancellationToken token)
        {
            var delay = new WaitForSecondsRealtime(5f);
            while (Detect && !token.IsCancellationRequested)
            {
                bool neededAccess = NeedsAccess;
                string json = null;
                if (!RadioBusy)
                {
                    var read = source.ReadAsync(token);
                    while (!read.IsCompleted) yield return null;
                    if (read.IsCompletedSuccessfully) json = read.Result;
                    if (json == null && !NeedsAccess) Warn();
                }
                else if (source is AndroidNowPlayingSource android) android.RefreshAccess();
                if (neededAccess != NeedsAccess) NotifyChanged();
                if (token.IsCancellationRequested || !Detect) yield break;
                // Current oculta la pista durante la radio. Conservar su identidad.
                if (RadioBusy)
                {
                    awaitingRefresh = true;
                    delay.waitTime = 5f;
                    yield return delay;
                    continue;
                }
                awaitingRefresh = false;
                TryParse(json, out VillaMusicTrack next);
                string nextKey = next == null ? null : DeviceMusicSettings.Key(next.title, next.artist);
                bool changed = key != nextKey;
                float deadline = Time.realtimeSinceStartup + 5f;
                if (changed)
                {
                    key = nextKey;
                    track = next;
                    if (next != null)
                    {
                        PlaybackSequence = --sequence;
                        next.genre = settings.Genre(key) ?? "Desconocido";
                    }
                    NotifyChanged();
                }
                // Tras el backoff, reintentar incluso si sigue sonando la misma pista.
                if (next != null && !RadioBusy && !token.IsCancellationRequested &&
                    settings.ShouldLookup(nextKey, RadioElquiFederatedProviders.CanQueryApi("itunes")))
                {
                    string url = settings.SearchUrl(next.title, next.artist);
                    if (url != null) yield return FindGenre(url);
                }
                delay.waitTime = Mathf.Max(0, deadline - Time.realtimeSinceStartup);
                yield return delay;
            }
        }

        public static bool TryReadGenre(string json, out string genre)
        {
            genre = null;
            if (string.IsNullOrWhiteSpace(json)) return false;
            try
            {
                if (!(JObject.Parse(json)["results"] is JArray results)) return false;
                if (results.Count == 0) return true;
                if (!(results[0] is JObject song) || song["primaryGenreName"]?.Type != JTokenType.String) return false;
                genre = song.Value<string>("primaryGenreName");
                return true;
            }
            catch (Exception) { return false; }
        }

        private IEnumerator FindGenre(string url)
        {
            if (!RadioElquiFederatedProviders.CanQueryApi("itunes"))
            {
                LastError = "iTunes: " + RadioElquiFederatedProviders.ApiStatusLabel("itunes") + ".";
                NotifyChanged();
                yield break;
            }

            request = UnityWebRequest.Get(url);
            request.timeout = 4;
            request.redirectLimit = 0;
            UnityWebRequestAsyncOperation op = request.SendWebRequest();
            float deadline = Time.realtimeSinceStartup + 5f;
            while (!op.isDone && Time.realtimeSinceStartup < deadline)
                yield return null;
            if (!op.isDone)
                request.Abort();

            string genre = null;
            bool valid = request.result == UnityWebRequest.Result.Success && request.responseCode < 400 &&
                TryReadGenre(request.downloadHandler.text, out genre);
            if (valid)
            {
                RadioElquiFederatedProviders.MarkApiSuccess("itunes");
                LastError = null;
                settings.Remember(key, genre);
                Save();
                if (track != null) track.genre = settings.Genre(key) ?? "Desconocido";
            }
            else
            {
                RadioElquiFederatedProviders.HideFailedApi("itunes", request.responseCode);
                LastError = request.responseCode == 429
                    ? "iTunes: límite temporal de consultas."
                    : (request.responseCode == 0
                        ? "iTunes: sin conexión o tiempo de espera agotado."
                        : "iTunes: no disponible (HTTP " + request.responseCode + ").");
                Debug.LogWarning("[RadioElqui] " + LastError);
            }
            request.Dispose();
            request = null;
            NotifyChanged();
        }
    }
}
