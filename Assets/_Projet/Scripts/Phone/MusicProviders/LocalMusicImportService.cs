using System;
using System.Collections.Concurrent;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEngine;

namespace VillaDelChef.Phone.MusicProviders
{
    public sealed class LocalMusicImportService : MonoBehaviour
    {
        private const long MaxAudioBytes = 512L * 1024L * 1024L;
        private readonly ConcurrentQueue<ImportOutcome> pendingOutcomes = new ConcurrentQueue<ImportOutcome>();
        public event Action<string> OnImportCompleted;
        public event Action<string> OnImportError;

        private sealed class ImportOutcome
        {
            public bool success;
            public string value;
        }

        private void Update()
        {
            while (pendingOutcomes.TryDequeue(out ImportOutcome outcome))
            {
                if (outcome.success) SafeInvoke(OnImportCompleted, outcome.value, nameof(OnImportCompleted));
                else Fail(outcome.value);
            }
        }

        public void PickAudioFile()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var picker = new AndroidJavaClass("com.villadelchef.radioelqui.RadioElquiFilePicker"))
                    picker.CallStatic("pickAudio", gameObject.name, nameof(OnAndroidAudioPicked));
            }
            catch (Exception exception) { Fail("No se pudo abrir el selector Android: " + exception.Message); }
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
            string selected = WindowsOpenAudioFile();
            if (!string.IsNullOrWhiteSpace(selected))
            {
                string directory = Path.Combine(Application.persistentDataPath, "RadioLocal");
                ThreadPool.QueueUserWorkItem(_ => ImportAuthorizedFile(selected, directory));
            }
            else Fail("Selección cancelada.");
#else
            Fail("El selector nativo todavía no está disponible en esta plataforma.");
#endif
        }

        public void OnAndroidAudioPicked(string payload)
        {
            if (string.IsNullOrWhiteSpace(payload)) { Fail("Android no devolvio un archivo."); return; }
            int separator = payload.IndexOf('|');
            string state = separator >= 0 ? payload.Substring(0, separator) : "ERR";
            string value = separator >= 0 ? payload.Substring(separator + 1) : payload;
            if (state == "OK" && File.Exists(value)) SafeInvoke(OnImportCompleted, value, nameof(OnImportCompleted));
            else Fail(string.IsNullOrWhiteSpace(value) ? "No se pudo importar el archivo." : value);
        }

        public static string DisplayTitle(string path)
        {
            return string.IsNullOrWhiteSpace(path) ? "Archivo local" : Path.GetFileNameWithoutExtension(path);
        }

        private void ImportAuthorizedFile(string sourcePath, string directory)
        {
            try
            {
                var source = new FileInfo(sourcePath);
                if (!source.Exists) throw new FileNotFoundException("El archivo seleccionado ya no existe.");
                if (source.Length <= 0 || source.Length > MaxAudioBytes)
                    throw new InvalidDataException("El archivo debe pesar entre 1 byte y 512 MB.");
                string extension = source.Extension.ToLowerInvariant();
                if (extension != ".mp3" && extension != ".wav" && extension != ".ogg")
                    throw new InvalidDataException("Formato no compatible. Usa MP3, WAV u OGG.");

                Directory.CreateDirectory(directory);
                string sourceHash = ComputeSha256(source.FullName);
                foreach (string candidate in Directory.GetFiles(directory, "*" + extension, SearchOption.TopDirectoryOnly))
                {
                    var existing = new FileInfo(candidate);
                    if (existing.Length == source.Length && ComputeSha256(candidate) == sourceHash)
                    {
                        pendingOutcomes.Enqueue(new ImportOutcome { success = true, value = candidate });
                        return;
                    }
                }

                string safeName = SafeFileName(Path.GetFileNameWithoutExtension(source.Name));
                string destination = Path.Combine(directory, safeName + extension);
                for (int suffix = 2; File.Exists(destination); suffix++)
                    destination = Path.Combine(directory, safeName + " (" + suffix + ")" + extension);
                using (FileStream input = File.OpenRead(source.FullName))
                using (FileStream output = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None, 1024 * 1024))
                    input.CopyTo(output, 1024 * 1024);
                pendingOutcomes.Enqueue(new ImportOutcome { success = true, value = destination });
            }
            catch (Exception exception)
            {
                pendingOutcomes.Enqueue(new ImportOutcome { success = false, value = exception.Message });
            }
        }

        private static string SafeFileName(string value)
        {
            var builder = new StringBuilder();
            foreach (char c in value ?? string.Empty)
                if (Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0) builder.Append(c);
            string result = builder.ToString().Trim();
            return string.IsNullOrWhiteSpace(result) ? "audio_personal" : result;
        }

        private static string ComputeSha256(string path)
        {
            using (var sha = SHA256.Create())
            using (FileStream stream = File.OpenRead(path))
                return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", string.Empty);
        }

        private void Fail(string message)
        {
            Debug.LogWarning("[RadioElqui] " + message);
            SafeInvoke(OnImportError, message, nameof(OnImportError));
        }

        private static void SafeInvoke<T>(Action<T> evt, T arg, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
            {
                try
                {
                    if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                    ((Action<T>)d)(arg);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[LocalMusicImportService] Excepcion aislada en suscriptor de {name}: {ex.Message}");
                }
            }
        }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct OpenFileName
        {
            public int structSize;
            public IntPtr owner;
            public IntPtr instance;
            public string filter;
            public string customFilter;
            public int maxCustomFilter;
            public int filterIndex;
            public IntPtr file;
            public int maxFile;
            public IntPtr fileTitle;
            public int maxFileTitle;
            public string initialDirectory;
            public string title;
            public int flags;
            public short fileOffset;
            public short fileExtension;
            public string defaultExtension;
            public IntPtr customData;
            public IntPtr hook;
            public string templateName;
            public IntPtr reservedPtr;
            public int reservedInt;
            public int flagsEx;
        }

        [DllImport("comdlg32.dll", EntryPoint = "GetOpenFileNameW", CharSet = CharSet.Unicode, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetOpenFileName(ref OpenFileName fileName);

        private static string WindowsOpenAudioFile()
        {
            // La ruta va en memoria propia: el juego compilado no puede pasar un StringBuilder dentro de la estructura.
            const int largoRuta = 4096;
            IntPtr ruta = Marshal.AllocHGlobal(largoRuta * 2);
            try
            {
                Marshal.WriteInt16(ruta, 0);
                OpenFileName dialog = CrearDialogo(ruta, largoRuta);
                return GetOpenFileName(ref dialog) ? Marshal.PtrToStringUni(ruta) : string.Empty;
            }
            finally { Marshal.FreeHGlobal(ruta); }
        }

        private static OpenFileName CrearDialogo(IntPtr ruta, int largoRuta)
        {
            return new OpenFileName
            {
                structSize = Marshal.SizeOf(typeof(OpenFileName)),
                filter = "Audio compatible (*.mp3;*.wav;*.ogg)\0*.mp3;*.wav;*.ogg\0Todos los archivos\0*.*\0",
                filterIndex = 1,
                file = ruta,
                maxFile = largoRuta,
                title = "Importar música personal a Radio Elqui",
                flags = 0x00001000 | 0x00000800 | 0x00000008
            };
        }
#endif
    }
}
