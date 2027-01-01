using System;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Phone;

namespace VillaDelChef.Social
{
    /// <summary>
    /// Codificación y decodificación ITU-T G.711 mu-law (8 bits) sin dependencias de Unity.
    /// </summary>
    public static class CodecMuLaw
    {
        private const int Sesgo = 0x84;
        private const int Limite = 32635;

        public static byte CodificarMuestra(short pcm16)
        {
            int s = pcm16;
            int signo = 0;
            if (s < 0)
            {
                signo = 0x80;
                s = -s;
            }
            if (s > Limite) s = Limite;
            s += Sesgo;

            int exponente = 7;
            for (int mascara = 0x4000; exponente > 0 && (s & mascara) == 0; exponente--, mascara >>= 1) { }

            int mantisa = (s >> (exponente + 3)) & 0x0F;
            return (byte)~(signo | (exponente << 4) | mantisa);
        }

        public static short DecodificarMuestra(byte mulaw)
        {
            int inv = ~mulaw & 0xFF;
            int signo = inv & 0x80;
            int exponente = (inv >> 4) & 0x07;
            int mantisa = inv & 0x0F;
            int muestra = (((mantisa << 3) + Sesgo) << exponente) - Sesgo;
            return (short)(signo != 0 ? -muestra : muestra);
        }

        public static byte CodificarFloat(float muestra)
        {
            if (muestra > 1f) muestra = 1f;
            else if (muestra < -1f) muestra = -1f;
            return CodificarMuestra((short)(muestra * 32767f));
        }

        public static float DecodificarFloat(byte mulaw) => DecodificarMuestra(mulaw) / 32768f;

        public static void Codificar(float[] entrada, int offsetEntrada, int cantidad, byte[] salida, int offsetSalida = 0)
        {
            if (entrada == null || salida == null || cantidad <= 0) return;
            for (int i = 0; i < cantidad; i++)
            {
                salida[offsetSalida + i] = CodificarFloat(entrada[offsetEntrada + i]);
            }
        }

        public static byte[] Codificar(float[] entrada)
        {
            if (entrada == null) return Array.Empty<byte>();
            var salida = new byte[entrada.Length];
            Codificar(entrada, 0, entrada.Length, salida, 0);
            return salida;
        }

        public static void Decodificar(byte[] entrada, int offsetEntrada, int cantidad, float[] salida, int offsetSalida = 0)
        {
            if (entrada == null || salida == null || cantidad <= 0) return;
            for (int i = 0; i < cantidad; i++)
            {
                salida[offsetSalida + i] = DecodificarFloat(entrada[offsetEntrada + i]);
            }
        }

        public static float[] Decodificar(byte[] entrada)
        {
            if (entrada == null) return Array.Empty<float>();
            var salida = new float[entrada.Length];
            Decodificar(entrada, 0, entrada.Length, salida, 0);
            return salida;
        }
    }

    /// <summary>Búfer circular seguro entre hilos para suavizar la reproducción de voz (~120 ms).</summary>
    public sealed class BuferCircularVoz
    {
        private readonly float[] _datos;
        private readonly int _prebufer;
        private readonly object _bloqueo = new object();
        private int _lectura;
        private int _escritura;
        private int _cantidad;
        private bool _reproduciendo;

        public BuferCircularVoz(int capacidad = 4800, int prebufer = 1920)
        {
            _datos = new float[Math.Max(320, capacidad)];
            _prebufer = prebufer < 0 ? 0 : (prebufer > _datos.Length ? _datos.Length : prebufer);
        }

        public int Cantidad
        {
            get { lock (_bloqueo) return _cantidad; }
        }

        public void Escribir(float[] muestras, int cantidad)
        {
            if (muestras == null || cantidad <= 0) return;
            lock (_bloqueo)
            {
                int cap = _datos.Length;
                for (int i = 0; i < cantidad; i++)
                {
                    if (_cantidad == cap)
                    {
                        _lectura = (_lectura + 1) % cap;
                        _cantidad--;
                    }
                    _datos[_escritura] = muestras[i];
                    _escritura = (_escritura + 1) % cap;
                    _cantidad++;
                }
                if (!_reproduciendo && _cantidad >= _prebufer) _reproduciendo = true;
            }
        }

        public void Leer(float[] destino)
        {
            if (destino == null || destino.Length == 0) return;
            lock (_bloqueo)
            {
                if (!_reproduciendo || _cantidad == 0)
                {
                    Array.Clear(destino, 0, destino.Length);
                    if (_cantidad == 0) _reproduciendo = false;
                    return;
                }

                int cap = _datos.Length;
                int i = 0;
                for (; i < destino.Length && _cantidad > 0; i++)
                {
                    destino[i] = _datos[_lectura];
                    _lectura = (_lectura + 1) % cap;
                    _cantidad--;
                }
                for (; i < destino.Length; i++) destino[i] = 0f;
                if (_cantidad == 0) _reproduciendo = false;
            }
        }

        public void Limpiar()
        {
            lock (_bloqueo)
            {
                _lectura = 0;
                _escritura = 0;
                _cantidad = 0;
                _reproduciendo = false;
            }
        }
    }

    /// <summary>
    /// Audio de llamadas 1 a 1: 16 kHz mono, tramas de 20 ms en mu-law, reproducción en AudioSource
    /// con búfer circular de ~120 ms y atenuación temporal de la música durante la llamada.
    /// </summary>
    public sealed class LlamadaVoz : MonoBehaviour
    {
        public const int FrecuenciaMuestreo = 16000;
        public const int MuestrasPorTrama = 320;      // 20 ms a 16 kHz
        public const int MuestrasPrebufer = 1920;     // 120 ms a 16 kHz
        public const int CapacidadBufer = 4800;       // 300 ms máx.
        public const string MensajeNoDisponibleMovil = "Las llamadas de voz todavía no están disponibles en el teléfono.";
        public const string MensajeSinMicrofono = "No se encontró un micrófono.";

        private const float FactorMusicaEnLlamada = 0.15f;

        private static LlamadaVoz _instance;
        public static LlamadaVoz ExistingInstance => _instance;

        public static LlamadaVoz Instance
        {
            get
            {
                if (_instance == null && !RuntimeLifecycle.IsQuitting)
                {
                    _instance = UnityEngine.Object.FindAnyObjectByType<LlamadaVoz>(FindObjectsInactive.Include);
                    if (_instance == null)
                    {
                        var go = new GameObject("LlamadaVoz");
                        _instance = go.AddComponent<LlamadaVoz>();
                        if (Application.isPlaying) DontDestroyOnLoad(go);
                    }
                }
                return _instance;
            }
        }

        public static bool LlamadasDisponiblesEnPlataforma
        {
            get
            {
#if !UNITY_ANDROID || VILLA_LLAMADAS
                return true;
#else
                return false;
#endif
            }
        }

        public bool EnLlamada => _audioActivo;
        public bool MicrofonoSilenciado { get; private set; }
        public bool SinMicrofono { get; private set; }

        private readonly BuferCircularVoz _buferSalida = new BuferCircularVoz(CapacidadBufer, MuestrasPrebufer);
        private readonly float[] _tramaPcm = new float[MuestrasPorTrama];
        private readonly byte[] _tramaMuLaw = new byte[MuestrasPorTrama];
        private readonly float[] _pcmEntrada = new float[2048];

        private SocialClient _clienteSuscrito;
        private AudioSource _fuenteVoz;
        private AudioClip _clipSalida;
        private bool _audioActivo;
        private bool _musicaBajado;
        private AudioSource _musicaAtenuada;
        private float _volumenMusicaAntes;
        private AudioSource _radioAtenuada;
        private float _volumenRadioAntes;

#if !UNITY_ANDROID || VILLA_LLAMADAS
        private AudioClip _clipMicro;
        private string _dispositivoMicro;
        private int _ultimaPosMicro;
#endif

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            _instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            SuscribirCliente();
        }

        private void OnEnable() => SuscribirCliente();

        /// <summary>Suscribe manualmente en pruebas EditMode donde Awake/OnEnable no se ejecutan.</summary>
        public void PrepararParaPruebas() => SuscribirCliente();

        private void OnDisable()
        {
            DetenerAudioYRestaurar();
            DesuscribirCliente();
        }

        private void OnDestroy()
        {
            DetenerAudioYRestaurar();
            DesuscribirCliente();
            if (_instance == this) _instance = null;
        }

        private void SuscribirCliente()
        {
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente == null || cliente == _clienteSuscrito) return;
            DesuscribirCliente();
            _clienteSuscrito = cliente;
            _clienteSuscrito.LlamadaCambio += AlCambiarLlamada;
            _clienteSuscrito.AudioRecibido += AlRecibirAudio;
        }

        private void DesuscribirCliente()
        {
            if (_clienteSuscrito == null) return;
            _clienteSuscrito.LlamadaCambio -= AlCambiarLlamada;
            _clienteSuscrito.AudioRecibido -= AlRecibirAudio;
            _clienteSuscrito = null;
        }

        public bool IniciarLlamada(long userId, string nombre, string characterId, out string error)
        {
            error = "";
            if (!LlamadasDisponiblesEnPlataforma)
            {
                error = MensajeNoDisponibleMovil;
                return false;
            }
            if (!SocialClient.HayServidorDisponible)
            {
                error = "No hay servidor disponible.";
                return false;
            }
            SocialClient cliente = SocialClient.Instance;
            SuscribirCliente();
            if (!cliente.EstaConectado)
            {
                error = "Sin conexión con el servidor.";
                return false;
            }
            BajarMusica();
            cliente.IniciarLlamadaWs(userId, nombre, characterId);
            return true;
        }

        public bool ContestarLlamada(out string error)
        {
            error = "";
            SocialClient cliente = SocialClient.ExistingInstance;
            if (!LlamadasDisponiblesEnPlataforma)
            {
                error = MensajeNoDisponibleMovil;
                if (cliente != null && !string.IsNullOrEmpty(cliente.LlamadaActual.CallId))
                {
                    cliente.RechazarLlamadaWs(cliente.LlamadaActual.CallId);
                }
                return false;
            }
            if (cliente == null || cliente.LlamadaActual.State != SocialCallState.Entrante || string.IsNullOrEmpty(cliente.LlamadaActual.CallId))
            {
                error = "La llamada ya no está disponible.";
                return false;
            }
            SuscribirCliente();
            BajarMusica();
            cliente.AceptarLlamadaWs(cliente.LlamadaActual.CallId);
            return true;
        }

        public void RechazarLlamada()
        {
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente != null && !string.IsNullOrEmpty(cliente.LlamadaActual.CallId))
            {
                cliente.RechazarLlamadaWs(cliente.LlamadaActual.CallId);
            }
            DetenerAudioYRestaurar();
        }

        public void Colgar()
        {
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente != null)
            {
                cliente.ColgarLlamadaWs(cliente.LlamadaActual.CallId);
            }
            DetenerAudioYRestaurar();
        }

        public void AlternarSilencio() => SetSilencio(!MicrofonoSilenciado);

        public void SetSilencio(bool silenciado) => MicrofonoSilenciado = silenciado;

        private void AlCambiarLlamada(SocialCallInfo info)
        {
            if (info == null) return;
            switch (info.State)
            {
                case SocialCallState.Llamando:
                    BajarMusica();
                    break;
                case SocialCallState.Activa:
                    BajarMusica();
                    IniciarAudio();
                    break;
                case SocialCallState.Terminada:
                case SocialCallState.Inactiva:
                    DetenerAudioYRestaurar();
                    break;
            }
        }

        private void AlRecibirAudio(byte[] datos, int largo)
        {
            if (!_audioActivo || datos == null || largo <= 0) return;
            int n = Math.Min(largo, _pcmEntrada.Length);
            CodecMuLaw.Decodificar(datos, 0, n, _pcmEntrada, 0);
            _buferSalida.Escribir(_pcmEntrada, n);
        }

        private void IniciarAudio()
        {
            if (_audioActivo) return;
            _buferSalida.Limpiar();
            MicrofonoSilenciado = false;

            if (_fuenteVoz == null)
            {
                _fuenteVoz = gameObject.GetComponent<AudioSource>();
                if (_fuenteVoz == null) _fuenteVoz = gameObject.AddComponent<AudioSource>();
                _fuenteVoz.playOnAwake = false;
                _fuenteVoz.loop = true;
                _fuenteVoz.spatialBlend = 0f;
            }
            _fuenteVoz.volume = ObtenerVolumenEfectos();

            if (_clipSalida != null)
            {
                Destroy(_clipSalida);
                _clipSalida = null;
            }
            _clipSalida = AudioClip.Create("VozSocial", FrecuenciaMuestreo, 1, FrecuenciaMuestreo, true, AlLeerAudioSalida);
            _fuenteVoz.clip = _clipSalida;
            _fuenteVoz.Play();

            IniciarCapturaMicrofono();
            _audioActivo = true;
        }

        private void AlLeerAudioSalida(float[] destino)
        {
            _buferSalida.Leer(destino);
        }

        private void DetenerAudioYRestaurar()
        {
            _audioActivo = false;
            MicrofonoSilenciado = false;
            SinMicrofono = false;
            DetenerCapturaMicrofono();
            _buferSalida.Limpiar();

            if (_fuenteVoz != null)
            {
                _fuenteVoz.Stop();
                _fuenteVoz.clip = null;
            }
            if (_clipSalida != null)
            {
                if (Application.isPlaying) Destroy(_clipSalida);
                else DestroyImmediate(_clipSalida);
                _clipSalida = null;
            }

            RestaurarMusica();
        }

        private void Update()
        {
            if (_clienteSuscrito == null && SocialClient.ExistingInstance != null)
            {
                SuscribirCliente();
            }
            if (!_audioActivo) return;
            ProcesarCapturaMicrofono();
        }

        private void IniciarCapturaMicrofono()
        {
            SinMicrofono = false;
#if !UNITY_ANDROID || VILLA_LLAMADAS
            try
            {
                string[] dispositivos = UnityEngine.Microphone.devices;
                if (dispositivos == null || dispositivos.Length == 0)
                {
                    RegistrarSinMicrofono();
                    return;
                }
                _dispositivoMicro = dispositivos[0];
                _clipMicro = UnityEngine.Microphone.Start(_dispositivoMicro, true, 1, FrecuenciaMuestreo);
                if (_clipMicro == null)
                {
                    RegistrarSinMicrofono();
                    return;
                }
                _ultimaPosMicro = 0;
            }
            catch (Exception)
            {
                RegistrarSinMicrofono();
            }
#endif
        }

        private void RegistrarSinMicrofono()
        {
#if !UNITY_ANDROID || VILLA_LLAMADAS
            _dispositivoMicro = null;
            _clipMicro = null;
#endif
            SinMicrofono = true;
            SocialClient cliente = SocialClient.ExistingInstance;
            if (cliente != null) cliente.NotificarFallo(MensajeSinMicrofono);
        }

        private void ProcesarCapturaMicrofono()
        {
#if !UNITY_ANDROID || VILLA_LLAMADAS
            if (_clipMicro == null || string.IsNullOrEmpty(_dispositivoMicro)) return;
            int pos = UnityEngine.Microphone.GetPosition(_dispositivoMicro);
            if (pos < 0) return;

            int total = _clipMicro.samples;
            if (total <= 0) return;
            int disponibles = pos - _ultimaPosMicro;
            if (disponibles < 0) disponibles += total;

            SocialClient cliente = SocialClient.ExistingInstance;
            int tramasEnviadas = 0;
            while (disponibles >= MuestrasPorTrama && tramasEnviadas < 5)
            {
                _clipMicro.GetData(_tramaPcm, _ultimaPosMicro);
                _ultimaPosMicro = (_ultimaPosMicro + MuestrasPorTrama) % total;
                disponibles -= MuestrasPorTrama;
                tramasEnviadas++;

                if (!MicrofonoSilenciado && cliente != null)
                {
                    CodecMuLaw.Codificar(_tramaPcm, 0, MuestrasPorTrama, _tramaMuLaw, 0);
                    cliente.EnviarAudio(_tramaMuLaw, MuestrasPorTrama);
                }
            }
#endif
        }

        private void DetenerCapturaMicrofono()
        {
#if !UNITY_ANDROID || VILLA_LLAMADAS
            try
            {
                if (!string.IsNullOrEmpty(_dispositivoMicro) && UnityEngine.Microphone.IsRecording(_dispositivoMicro))
                {
                    UnityEngine.Microphone.End(_dispositivoMicro);
                }
            }
            catch (Exception) { }
            _clipMicro = null;
            _dispositivoMicro = null;
            _ultimaPosMicro = 0;
#endif
        }

        private void BajarMusica()
        {
            if (_musicaBajado) return;
            _musicaBajado = true;

            AudioManager am = AudioManager.ExistingInstance;
            if (am != null && am.musicSource != null)
            {
                _musicaAtenuada = am.musicSource;
                _volumenMusicaAntes = ObtenerVolumenMusicaActual(am);
                _musicaAtenuada.volume = _volumenMusicaAntes * FactorMusicaEnLlamada;
            }

            CustomRadioManager radio = CustomRadioManager.Instance;
            if (radio != null)
            {
                AudioSource src = radio.GetComponent<AudioSource>();
                if (src != null)
                {
                    _radioAtenuada = src;
                    _volumenRadioAntes = ObtenerVolumenRadioActual(radio);
                    src.volume = _volumenRadioAntes * FactorMusicaEnLlamada;
                }
            }
        }

        private void RestaurarMusica()
        {
            if (!_musicaBajado) return;
            _musicaBajado = false;

            if (_musicaAtenuada != null)
            {
                // Si el jugador movió el volumen durante la llamada, manda el suyo.
                if (Mathf.Approximately(_musicaAtenuada.volume, _volumenMusicaAntes * FactorMusicaEnLlamada))
                    _musicaAtenuada.volume = _volumenMusicaAntes;
                _musicaAtenuada = null;
            }
            if (_radioAtenuada != null)
            {
                CustomRadioManager radio = CustomRadioManager.Instance;
                _radioAtenuada.volume = ObtenerVolumenRadioActual(radio);
                _radioAtenuada = null;
            }
        }

        private static float ObtenerVolumenEfectos()
        {
            AudioManager am = AudioManager.ExistingInstance;
            if (am != null && am.sfxSource != null)
                return Mathf.Clamp01(am.sfxSource.volume);
            return Mathf.Clamp01(PlayerPrefs.GetFloat("VDC_SfxVolume", 1f));
        }

        private static float ObtenerVolumenMusicaActual(AudioManager am)
        {
            if (am != null && am.musicSource != null)
                return Mathf.Clamp01(am.musicSource.volume);
            return Mathf.Clamp01(PlayerPrefs.GetFloat("VDC_MusicVolume", 1f));
        }

        private static float ObtenerVolumenRadioActual(CustomRadioManager radio)
        {
            if (radio != null)
                return Mathf.Clamp01(radio.Volume);
            return Mathf.Clamp01(PlayerPrefs.GetFloat("VDC_RadioVolume", 0.85f));
        }
    }
}
