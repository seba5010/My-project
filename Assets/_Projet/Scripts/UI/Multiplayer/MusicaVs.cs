using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Managers;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Música de Chef VS Chef y de la Escuela de Pelea: tableros suaves, entradas de piano,
    /// redobles entre asaltos y canciones de rock/metal alternadas entre partidas.
    /// </summary>
    public sealed class MusicaVs : MonoBehaviour
    {
        public const float DuracionEntrada = 8.23f;
        public const float SegundosEntradaSoloPelea = 8.2f;
        public const float SegundosEntradaDuelo = 5.8f;
        public const float SegundosCartelAsalto = 1.1f;
        public const float CorteEntrada = 0.05f;
        public const float CorteNocaut = 0.12f;
        public const float ApagadoSuspenso = 0.8f;
        public const float GananciaEscuela = 0.55f;

        private const string Carpeta = "Music/VS/";
        public const string CancionDesempate = "metal_4";
        public const string EntradaDesempateClip = "entrada_31";
        public const string CancionDesempateRespaldo = "metal_3";
        public const string EntradaDesempateRespaldo = "entrada_33";

        private static int _siguienteGrupo = -1;

        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly HashSet<string> _avisados = new HashSet<string>();

        private AudioSource _cancion;
        private AudioSource _puente;
        private bool _esMetal;
        private bool _peleaPreparada;

        private float _fundidoCancion;
        private float _velocidadCancion;
        private float _gananciaCancion = 1f;
        private float _fundidoPuente;
        private float _velocidadPuente;

        public bool EsMetal => _esMetal;

        private void Awake() => AsegurarFuentes();

        private void AsegurarFuentes()
        {
            if (_cancion == null)
            {
                _cancion = gameObject.AddComponent<AudioSource>();
                _cancion.playOnAwake = false;
                _cancion.loop = true;
                _cancion.spatialBlend = 0f;
            }
            if (_puente == null)
            {
                _puente = gameObject.AddComponent<AudioSource>();
                _puente.playOnAwake = false;
                _puente.loop = false;
                _puente.spatialBlend = 0f;
            }
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (!AudioListener.pause)
            {
                float dt = Time.unscaledDeltaTime;
                if (_velocidadCancion > 0f && _fundidoCancion > 0f)
                {
                    _fundidoCancion = Mathf.Max(0f, _fundidoCancion - _velocidadCancion * dt);
                    if (_fundidoCancion <= 0f)
                    {
                        _velocidadCancion = 0f;
                        if (_cancion != null) _cancion.Stop();
                    }
                }
                if (_velocidadPuente > 0f && _fundidoPuente > 0f)
                {
                    _fundidoPuente = Mathf.Max(0f, _fundidoPuente - _velocidadPuente * dt);
                    if (_fundidoPuente <= 0f)
                    {
                        _velocidadPuente = 0f;
                        if (_puente != null) _puente.Stop();
                    }
                }
            }
            AplicarVolumen();
        }

        /// <summary>Precarga las pistas de tablero para evitar tirones al cambiar de ronda.</summary>
        public void PrecargarTableros(int rondas = 3)
        {
            int max = Mathf.Clamp(rondas, 1, 3);
            for (int i = 1; i <= max; i++) Precargar(NombreTablero(i));
        }

        /// <summary>Fija el grupo (rock o metal) para esta pelea, alternando en memoria, y precarga sus clips.</summary>
        public void PrepararPelea()
        {
            if (_peleaPreparada) return;
            _peleaPreparada = true;
            if (_siguienteGrupo < 0) _siguienteGrupo = Random.Range(0, 2);
            _esMetal = _siguienteGrupo == 1;
            _siguienteGrupo = 1 - _siguienteGrupo;

            for (int i = 1; i <= 3; i++)
            {
                Precargar(NombreCancion(_esMetal, i));
                Precargar(NombreEntrada(_esMetal, i));
            }
            Precargar(NombreRedoble(_esMetal, 2));
            Precargar(NombreRedoble(_esMetal, 3));
        }

        /// <summary>Inicia la música suave de la ronda N de tableros.</summary>
        public void Tablero(int ronda)
        {
            AsegurarFuentes();
            DetenerPuente();
            var clip = Cargar(NombreTablero(ronda));
            TocarCancion(clip, 1f);
        }

        /// <summary>Inicia la música de la Escuela de Pelea (siempre rock_1 a ganancia 0.55).</summary>
        public void Escuela()
        {
            AsegurarFuentes();
            DetenerPuente();
            var clip = Cargar("rock_1");
            TocarCancion(clip, GananciaEscuela);
        }

        /// <summary>Suena el piano de entrada del tono de la canción que viene, alineado para terminar en A PELEAR.</summary>
        public void Entrada(int cancion, float segundosQueFaltan)
        {
            if (!_peleaPreparada) PrepararPelea();
            AsegurarFuentes();
            DetenerCancion();
            TocarPuente(Cargar(NombreEntrada(_esMetal, cancion)), segundosQueFaltan);
        }

        /// <summary>Suena el redoble del asalto que viene, alineado para terminar en A PELEAR.</summary>
        public void Redoble(int cancion, float segundosQueFaltan)
        {
            if (!_peleaPreparada) PrepararPelea();
            AsegurarFuentes();
            TocarPuente(Cargar(NombreRedoble(_esMetal, cancion)), segundosQueFaltan);
        }

        /// <summary>Arranca la canción de pelea desde cero y corta la entrada en 0.05 s.</summary>
        public void Pelea(int cancion)
        {
            if (!_peleaPreparada) PrepararPelea();
            AsegurarFuentes();
            if (_puente != null && _puente.isPlaying && _fundidoPuente > 0f)
                _velocidadPuente = _fundidoPuente / CorteEntrada;
            TocarCancion(Cargar(NombreCancion(_esMetal, cancion)), 1f);
        }

        /// <summary>Precarga el tema pesado de la Ronda 4 (metal_4 + entrada_31, o metal_3 + entrada_33 si falta).</summary>
        public void PrecargarDesempate()
        {
            bool tieneMetal4 = Cargar(CancionDesempate) != null;
            Precargar(ResolverCancionDesempate(tieneMetal4));
            Precargar(ResolverEntradaDesempate(tieneMetal4));
        }

        /// <summary>Entrada de piano para la Ronda 4 · Desempate Final.</summary>
        public void EntradaDesempate(float segundosQueFaltan)
        {
            AsegurarFuentes();
            DetenerCancion();
            bool tieneMetal4 = Cargar(CancionDesempate) != null;
            TocarPuente(Cargar(ResolverEntradaDesempate(tieneMetal4)), segundosQueFaltan);
        }

        /// <summary>Canción pesada de la Ronda 4 · Desempate Final (metal_4 o metal_3 si falta) y del Golpe de Oro.</summary>
        public void Desempate()
        {
            AsegurarFuentes();
            if (_puente != null && _puente.isPlaying && _fundidoPuente > 0f)
                _velocidadPuente = _fundidoPuente / CorteEntrada;
            bool tieneMetal4 = Cargar(CancionDesempate) != null;
            TocarCancion(Cargar(ResolverCancionDesempate(tieneMetal4)), 1f);
        }

        public static string ResolverCancionDesempate(bool tieneMetal4) =>
            tieneMetal4 ? CancionDesempate : CancionDesempateRespaldo;

        public static string ResolverEntradaDesempate(bool tieneMetal4) =>
            tieneMetal4 ? EntradaDesempateClip : EntradaDesempateRespaldo;

        /// <summary>Apaga la música actual en los segundos indicados (o al instante si segundos <= 0).</summary>
        public void Apagar(float segundos)
        {
            if (segundos <= 0f)
            {
                DetenerCancion();
                DetenerPuente();
                return;
            }
            if (_cancion != null && _cancion.isPlaying && _fundidoCancion > 0f)
                _velocidadCancion = _fundidoCancion / segundos;
            if (_puente != null && _puente.isPlaying && _fundidoPuente > 0f)
                _velocidadPuente = _fundidoPuente / segundos;
        }

        public static string NombreTablero(int ronda) => "conecta_" + Mathf.Clamp(ronda, 1, 3);

        public static string NombreCancion(bool metal, int cancion)
        {
            int n = Mathf.Clamp(cancion, 1, 3);
            return metal ? "metal_" + n : "rock_" + n;
        }

        public static string NombreEntrada(bool metal, int cancion)
        {
            int n = Mathf.Clamp(cancion, 1, 3);
            if (metal)
            {
                if (n == 1) return "entrada_36";
                if (n == 2) return "entrada_38";
                return "entrada_33";
            }
            if (n == 1) return "entrada_38";
            if (n == 2) return "entrada_40";
            return "entrada_36";
        }

        public static string NombreRedoble(bool metal, int cancion)
        {
            int n = Mathf.Clamp(cancion, 2, 3);
            return metal ? "redoble_metal_" + n : "redoble_rock_" + n;
        }

        public static float Desde(float largoClip, float segundosQueFaltan)
        {
            if (largoClip <= 0f) return 0f;
            return Mathf.Clamp(largoClip - segundosQueFaltan, 0f, largoClip);
        }

        private void TocarCancion(AudioClip clip, float ganancia)
        {
            _gananciaCancion = Mathf.Clamp01(ganancia);
            _fundidoCancion = 1f;
            _velocidadCancion = 0f;
            if (!Application.isPlaying) return;
            if (clip == null)
            {
                DetenerCancion();
                return;
            }
            _cancion.clip = clip;
            _cancion.loop = true;
            AplicarVolumen();
            _cancion.Play();
            _cancion.time = 0f;
        }

        private void TocarPuente(AudioClip clip, float segundosQueFaltan)
        {
            _fundidoPuente = 1f;
            _velocidadPuente = 0f;
            if (!Application.isPlaying) return;
            if (clip == null)
            {
                DetenerPuente();
                return;
            }
            float inicio = Desde(clip.length, segundosQueFaltan);
            _puente.clip = clip;
            _puente.loop = false;
            AplicarVolumen();
            _puente.Play();
            _puente.time = Mathf.Min(inicio, Mathf.Max(0f, clip.length - 0.01f));
        }

        private void DetenerCancion()
        {
            _fundidoCancion = 0f;
            _velocidadCancion = 0f;
            if (_cancion != null) _cancion.Stop();
        }

        private void DetenerPuente()
        {
            _fundidoPuente = 0f;
            _velocidadPuente = 0f;
            if (_puente != null) _puente.Stop();
        }

        private void Precargar(string nombre)
        {
            var clip = Cargar(nombre);
            if (clip != null) clip.LoadAudioData();
        }

        private AudioClip Cargar(string nombre)
        {
            if (_clips.TryGetValue(nombre, out var cached)) return cached;
            var clip = Resources.Load<AudioClip>(Carpeta + nombre);
            _clips[nombre] = clip;
            if (clip == null && _avisados.Add(nombre))
                Debug.LogWarning("[MusicaVs] Falta el clip de audio: " + Carpeta + nombre);
            return clip;
        }

        /// <summary>Quita de _clips los clips que no estén sonando en ninguna de las dos fuentes.</summary>
        public static void VaciarCache()
        {
            var instancia = FindAnyObjectByType<MusicaVs>();
            if (instancia == null) return;
            var paraQuitar = new List<string>();
            foreach (var par in instancia._clips)
            {
                bool sonando = (instancia._cancion != null && instancia._cancion.clip == par.Value && instancia._cancion.isPlaying)
                            || (instancia._puente != null && instancia._puente.clip == par.Value && instancia._puente.isPlaying);
                if (!sonando) paraQuitar.Add(par.Key);
            }
            foreach (var clave in paraQuitar) instancia._clips.Remove(clave);
        }

        private void AplicarVolumen()
        {
            var am = AudioManager.ExistingInstance;
            AudioSource musica = am != null ? am.musicSource : null;
            float baseVol = musica != null ? musica.volume : 0f;
            bool mute = AudioManager.MusicBlocked || (musica != null && musica.mute);
            if (AudioManager.MusicBlocked) baseVol = 0f;

            if (_cancion != null)
            {
                _cancion.volume = baseVol * _fundidoCancion * _gananciaCancion;
                _cancion.mute = mute;
            }
            if (_puente != null)
            {
                _puente.volume = baseVol * _fundidoPuente;
                _puente.mute = mute;
            }
        }
    }
}
