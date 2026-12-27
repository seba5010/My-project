#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Threading;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Graba el juego para los videos (solo en builds de desarrollo): cuadros JPG con su hora en el nombre,
    /// el sonido mezclado en audio.wav y dónde va cada chef en chefs.csv. Los parlantes quedan en silencio.
    /// </summary>
    public sealed class GrabadoraQa : MonoBehaviour
    {
        private const int MaximoEnCola = 90;

        private readonly ConcurrentBag<byte[]> _memoria = new ConcurrentBag<byte[]>();
        private readonly Stopwatch _reloj = new Stopwatch();
        private string _dir;
        private float _cada;
        private int _enCola, _perdidos, _cuadros;
        private StreamWriter _chefs;
        private FileStream _audio;
        private byte[] _pcm = new byte[0];
        private int _canales, _hz;
        private long _bytesAudio;
        private volatile bool _grabando;
        private readonly object _candado = new object();

        public static GrabadoraQa Empezar(string dir, float cuadrosPorSegundo)
        {
            var oido = FindAnyObjectByType<AudioListener>();
            if (oido == null) return null;
            var g = oido.gameObject.AddComponent<GrabadoraQa>();
            g._dir = Path.Combine(dir, "video");
            Directory.CreateDirectory(g._dir);
            g._cada = 1f / cuadrosPorSegundo;
            g._hz = AudioSettings.outputSampleRate;
            g._chefs = new StreamWriter(Path.Combine(g._dir, "chefs.csv"));
            g._audio = new FileStream(Path.Combine(g._dir, "audio.wav"), FileMode.Create);
            g._audio.Write(new byte[44], 0, 44);
            g._reloj.Start();
            g._grabando = true;
            g.StartCoroutine(g.Grabar());
            return g;
        }

        private IEnumerator Grabar()
        {
            var fin = new WaitForEndOfFrame();
            double proximo = 0;
            while (_grabando)
            {
                yield return fin;
                // Pausa la música de fondo del restaurante y silencia la radio; MusicaVs sigue sonando.
                var sonido = Managers.AudioManager.Instance;
                if (sonido != null && sonido.IsMusicPlaying) sonido.PauseMusic();
                if (Phone.CustomRadioManager.Instance != null) Phone.CustomRadioManager.Instance.Silenciar(true);
                double ahora = _reloj.Elapsed.TotalSeconds;
                if (ahora < proximo) continue;
                proximo = Math.Max(proximo + _cada, ahora - _cada);
                if (_enCola >= MaximoEnCola) { _perdidos++; continue; }
                Anotar(ahora);
                Interlocked.Increment(ref _enCola);
                int w = Screen.width, h = Screen.height;
                var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(rt);
                string archivo = Path.Combine(_dir, $"f_{(int)(ahora * 1000):0000000}.jpg");
                AsyncGPUReadback.Request(rt, 0, TextureFormat.RGBA32, r =>
                {
                    RenderTexture.ReleaseTemporary(rt);
                    if (r.hasError) { Interlocked.Decrement(ref _enCola); return; }
                    var datos = r.GetData<byte>();
                    if (!_memoria.TryTake(out var copia) || copia.Length != datos.Length) copia = new byte[datos.Length];
                    datos.CopyTo(copia);
                    ThreadPool.QueueUserWorkItem(_ =>
                    {
                        try { File.WriteAllBytes(archivo, ImageConversion.EncodeArrayToJPG(copia, GraphicsFormat.R8G8B8A8_SRGB, (uint)w, (uint)h, 0, 93)); }
                        finally { _memoria.Add(copia); Interlocked.Decrement(ref _enCola); }
                    });
                });
                _cuadros++;
            }
        }

        private void Anotar(double ahora)
        {
            var pelea = GameObject.Find("Junta3_Canvas/Pelea/Mundo");
            if (pelea == null) return;
            string linea = ((int)(ahora * 1000)).ToString();
            foreach (Transform hijo in pelea.transform)
                if (hijo.name.StartsWith("Chef_")) linea += $",{(int)hijo.position.x},{(int)hijo.position.y}";
            _chefs.WriteLine(linea);
        }

        private void OnAudioFilterRead(float[] datos, int canales)
        {
            if (!_grabando) return;
            lock (_candado)
            {
                if (_audio == null) return;
                _canales = canales;
                // El sonido parte después que los cuadros: se rellena con silencio para que calcen.
                if (_bytesAudio == 0)
                {
                    int falta = (int)(_reloj.Elapsed.TotalSeconds * _hz) * canales * 2;
                    _audio.Write(new byte[falta], 0, falta);
                    _bytesAudio = falta;
                }
                if (_pcm.Length != datos.Length * 2) _pcm = new byte[datos.Length * 2];
                for (int i = 0; i < datos.Length; i++)
                {
                    short v = (short)(Math.Max(-1f, Math.Min(1f, datos[i])) * 32767f);
                    _pcm[i * 2] = (byte)v;
                    _pcm[i * 2 + 1] = (byte)(v >> 8);
                    datos[i] = 0f;
                }
                _audio.Write(_pcm, 0, _pcm.Length);
                _bytesAudio += _pcm.Length;
            }
        }

        public IEnumerator Terminar()
        {
            _grabando = false;
            for (float t = 0f; t < 20f && _enCola > 0; t += Time.unscaledDeltaTime) yield return null;
            Cerrar();
            UnityEngine.Debug.Log($"[QA video] {_cuadros} cuadros, {_perdidos} perdidos, {_reloj.Elapsed.TotalSeconds:0.0} s");
        }

        private void Cerrar()
        {
            _chefs?.Dispose();
            lock (_candado)
            {
                if (_audio == null) return;
                _audio.Position = 0;
                using (var w = new BinaryWriter(_audio))
                {
                    int canales = Math.Max(1, _canales);
                    w.Write(0x46464952); w.Write((int)(36 + _bytesAudio)); w.Write(0x45564157);
                    w.Write(0x20746d66); w.Write(16); w.Write((short)1); w.Write((short)canales);
                    w.Write(_hz); w.Write(_hz * canales * 2); w.Write((short)(canales * 2)); w.Write((short)16);
                    w.Write(0x61746164); w.Write((int)_bytesAudio);
                }
                _audio = null;
            }
        }

        private void OnDestroy()
        {
            _grabando = false;
            Cerrar();
        }
    }
}
#endif
