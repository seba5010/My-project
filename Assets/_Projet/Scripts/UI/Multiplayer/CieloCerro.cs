using System;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Fondo animado de EL CERRO en Chef VS Chef (día o noche), con capas en el orden canónico,
    /// coordenadas al doble exacto del dibujo original, objetos pre-creados y animación sin reservas por cuadro.
    /// </summary>
    public sealed class CieloCerro : MonoBehaviour
    {
        private const float Escala = 2f;
        private const float DuracionCruce = 0.6f;
        private const float RadioExclusionLuna = 66f;
        private const int CantidadEstrellas = 70;
        private const int EstrellasTitilantes = 14;
        private const int CantidadNubesNoche = 3;
        private const int CantidadNubesDia = 4;
        private const int CantidadVelas = 5;

        private static readonly Vector2[] CentrosLunaPx =
        {
            new Vector2(830f, 212f),
            new Vector2(915f, 206f),
            new Vector2(1060f, 212f),
            new Vector2(915f, 206f)
        };

        private struct EstrellaData
        {
            public Image Img;
            public bool Titila;
            public float Velocidad;
            public float Fase;
            public float AlfaBase;
        }

        private struct NubeData
        {
            public Image Img;
            public float Px;
            public float Py;
            public float VelocidadPx;
        }

        private struct BrilloData
        {
            public Image Img;
            public float Fase;
            public float Ritmo;
        }

        private System.Random _azar;
        private bool _esDeDia;
        private int _ronda;
        private float _tiempo;

        private Image _tinteCielo;
        private Color _tinteDesde;
        private Color _tinteHasta;

        // Noche
        private Sprite[] _cuadrosLuna;
        private Sprite[] _cuadrosEstrella;
        private Sprite[] _cuadrosFugaz;
        private Image _luna;
        private Image _lunaCruce;
        private Image _aureolaLuna;
        private float _aureolaDesde;
        private float _aureolaHasta;
        private EstrellaData[] _estrellas;
        private Image _fugaz;
        private float _proximaFugaz;
        private bool _fugazActiva;
        private float _fugazTiempo;
        private Vector2 _fugazInicioPx;
        private BrilloData[] _antenas;
        private BrilloData[] _velas;

        // Día
        private Sprite[] _cuadrosSol;
        private Sprite[] _cuadrosCondor;
        private Image _sol;
        private Image _solCruce;
        private float _relojSol;
        private int _cuadroSol;
        private Image _condor;
        private float _proximoCondor;
        private bool _condorActivo;
        private float _condorPx;
        private float _condorPy;
        private float _condorVelocidadPx;
        private int _condorDir;
        private float _condorRelojCuadro;
        private int _condorCuadro;

        // Compartido
        private NubeData[] _nubes;
        private float _cruceRestante;

        public bool EsDeDia => _esDeDia;
        public int RondaActual => _ronda;

        /// <summary>Convierte coordenadas (px, py) desde arriba a la izquierda del dibujo 1600x760 a la interfaz al doble.</summary>
        public static Vector2 PxAInterfaz(float px, float py) => new Vector2(px * Escala - 1600f, 720f - py * Escala);

        /// <summary>Índice de cuadro en fx_lunas para la ronda (1..4, valores fuera de rango acotados).</summary>
        public static int IndiceLuna(int ronda) => Mathf.Clamp(ronda, 1, 4) - 1;

        /// <summary>Centro de la luna en píxeles del dibujo según la ronda (1..4).</summary>
        public static Vector2 PosicionLunaPx(int ronda)
        {
            switch (Mathf.Clamp(ronda, 1, 4))
            {
                case 1: return new Vector2(830f, 212f);
                case 2: return new Vector2(915f, 206f);
                case 3: return new Vector2(1060f, 212f);
                default: return new Vector2(915f, 206f);
            }
        }

        /// <summary>Centro del sol en píxeles del dibujo según la ronda (1..4).</summary>
        public static Vector2 PosicionSolPx(int ronda)
        {
            switch (Mathf.Clamp(ronda, 1, 4))
            {
                case 1: return new Vector2(330f, 212f);
                case 2: return new Vector2(900f, 186f);
                case 3: return new Vector2(1290f, 212f);
                default: return new Vector2(1290f, 225f);
            }
        }

        /// <summary>
        /// Crea el escenario animado del Cerro dentro de mundo antes del público.
        /// Devuelve null sin dejar objetos si falta el dibujo del cielo o del frente.
        /// </summary>
        public static CieloCerro IntentarCrear(RectTransform mundo, int semilla, bool esDeDia, int ronda)
        {
            if (mundo == null) return null;
            var cielo = VsPiezas.Una(esDeDia ? "cerro_dia_cielo" : "cerro_noche_cielo");
            var frente = VsPiezas.Una(esDeDia ? "cerro_dia_frente" : "cerro_noche_frente");
            if (cielo == null || frente == null) return null;

            var go = new GameObject("CieloCerro", typeof(RectTransform), typeof(CieloCerro));
            go.transform.SetParent(mundo, false);
            Junta3UI.Estirar((RectTransform)go.transform);

            var comp = go.GetComponent<CieloCerro>();
            comp.Inicializar(semilla, esDeDia, ronda, cielo, frente);
            return comp;
        }

        private void Inicializar(int semilla, bool esDeDia, int ronda, Sprite cielo, Sprite frente)
        {
            _esDeDia = esDeDia;
            _ronda = Mathf.Clamp(ronda, 1, 4);
            _azar = new System.Random(semilla ^ 0x6D2B79F5);

            var padre = (RectTransform)transform;

            // 1. Cielo + tinte de cielo
            var tamCielo = cielo.rect.size * Escala;
            var centroCielo = PxAInterfaz(cielo.rect.width * 0.5f, cielo.rect.height * 0.5f);
            var imgCielo = Junta3UI.Imagen("Cielo", padre, cielo, Color.white, centroCielo, tamCielo);
            imgCielo.raycastTarget = false;

            Color colorTinte = ColorTinteObjetivo(_esDeDia, _ronda);
            _tinteCielo = Junta3UI.Imagen("TinteCielo", padre, null, colorTinte, centroCielo, tamCielo);
            _tinteCielo.raycastTarget = false;
            _tinteCielo.enabled = colorTinte.a > 0f;
            _tinteDesde = _tinteHasta = colorTinte;

            if (!_esDeDia)
                ConstruirNoche(padre);
            else
                ConstruirDia(padre);

            // 7. Frente (montañas, ciudad, monumento, valla, piso)
            var imgFrente = Junta3UI.Imagen("Frente", padre, frente, Color.white, new Vector2(0f, -40f), frente.rect.size * Escala);
            imgFrente.raycastTarget = false;

            // Luces nocturnas sobre el frente (antenas y velas del pedestal)
            if (!_esDeDia)
                ConstruirLucesFrente(padre);
        }

        private void ConstruirNoche(RectTransform padre)
        {
            // 2. Estrellas
            _cuadrosEstrella = VsPiezas.Tira("fx_estrella", 27);
            _estrellas = new EstrellaData[CantidadEstrellas];
            bool hayEstrellas = _cuadrosEstrella.Length > 0;
            Vector2 tamEstrella = hayEstrellas ? _cuadrosEstrella[0].rect.size * Escala : Vector2.zero;

            for (int i = 0; i < CantidadEstrellas; i++)
            {
                Vector2 px = BuscarPosicionEstrella();
                var img = Junta3UI.Imagen("Estrella_" + i, padre, hayEstrellas ? _cuadrosEstrella[0] : null, Color.white, PxAInterfaz(px.x, px.y), tamEstrella);
                img.raycastTarget = false;
                img.enabled = hayEstrellas;
                bool titila = i < EstrellasTitilantes;
                float alfa = titila ? 1f : 0.72f + (float)_azar.NextDouble() * 0.28f;
                img.color = new Color(1f, 1f, 1f, alfa);
                _estrellas[i] = new EstrellaData
                {
                    Img = img,
                    Titila = titila,
                    Velocidad = titila ? 2.2f + (float)_azar.NextDouble() * 3.4f : 0f,
                    Fase = (float)_azar.NextDouble() * 10f,
                    AlfaBase = alfa
                };
            }

            // 3. Luna (+ aureola para luna roja + capa de cruce)
            _cuadrosLuna = VsPiezas.Tira("fx_lunas", 102);
            Vector2 posLuna = PxAInterfaz(PosicionLunaPx(_ronda).x, PosicionLunaPx(_ronda).y);
            _aureolaHasta = _ronda >= 4 ? 0.45f : 0f;
            _aureolaDesde = _aureolaHasta;
            _aureolaLuna = Junta3UI.Imagen("AureolaLuna", padre, VsEfectos.Brillo, new Color(0.95f, 0.22f, 0.14f, _aureolaHasta), posLuna, new Vector2(360f, 360f));
            _aureolaLuna.raycastTarget = false;
            _aureolaLuna.enabled = _aureolaHasta > 0f;

            bool hayLuna = _cuadrosLuna.Length > 0;
            Sprite spriteLuna = hayLuna ? _cuadrosLuna[Mathf.Clamp(IndiceLuna(_ronda), 0, _cuadrosLuna.Length - 1)] : null;
            Vector2 tamLuna = spriteLuna != null ? spriteLuna.rect.size * Escala : new Vector2(204f, 204f);

            _lunaCruce = Junta3UI.Imagen("LunaCruce", padre, spriteLuna, new Color(1f, 1f, 1f, 0f), posLuna, tamLuna);
            _lunaCruce.raycastTarget = false;
            _lunaCruce.enabled = false;

            _luna = Junta3UI.Imagen("Luna", padre, spriteLuna, Color.white, posLuna, tamLuna);
            _luna.raycastTarget = false;
            _luna.enabled = hayLuna;

            // 4. Fugaces (un único objeto reutilizable)
            _cuadrosFugaz = VsPiezas.Tira("fx_fugaz", 192);
            Vector2 tamFugaz = _cuadrosFugaz.Length > 0 ? _cuadrosFugaz[0].rect.size * Escala : Vector2.zero;
            _fugaz = Junta3UI.Imagen("Fugaz", padre, _cuadrosFugaz.Length > 0 ? _cuadrosFugaz[0] : null, Color.white, Vector2.zero, tamFugaz);
            _fugaz.raycastTarget = false;
            _fugaz.enabled = false;
            _proximaFugaz = 3f + (float)_azar.NextDouble() * 4f;

            // 5. Nubes nocturnas
            ConstruirNubes(padre, "fx_nubes_noche", CantidadNubesNoche, 4f, 8f);
        }

        private void ConstruirDia(RectTransform padre)
        {
            // 3. Sol (+ capa de cruce)
            _cuadrosSol = VsPiezas.Tira("fx_sol", 138);
            bool haySol = _cuadrosSol.Length > 0;
            Sprite spriteSol = haySol ? _cuadrosSol[0] : null;
            Vector2 tamSol = spriteSol != null ? spriteSol.rect.size * Escala : new Vector2(276f, 276f);
            Vector2 posSol = PxAInterfaz(PosicionSolPx(_ronda).x, PosicionSolPx(_ronda).y);

            _solCruce = Junta3UI.Imagen("SolCruce", padre, spriteSol, new Color(1f, 1f, 1f, 0f), posSol, tamSol);
            _solCruce.raycastTarget = false;
            _solCruce.enabled = false;

            _sol = Junta3UI.Imagen("Sol", padre, spriteSol, Color.white, posSol, tamSol);
            _sol.raycastTarget = false;
            _sol.enabled = haySol;

            // 5. Nubes diurnas
            ConstruirNubes(padre, "fx_nubes_dia", CantidadNubesDia, 6f, 12f);

            // 6. Cóndor (un único objeto reutilizable)
            _cuadrosCondor = VsPiezas.Tira("fx_condor", 108);
            Vector2 tamCondor = _cuadrosCondor.Length > 0 ? _cuadrosCondor[0].rect.size * Escala : Vector2.zero;
            _condor = Junta3UI.Imagen("Condor", padre, _cuadrosCondor.Length > 0 ? _cuadrosCondor[0] : null, Color.white, Vector2.zero, tamCondor);
            _condor.raycastTarget = false;
            _condor.enabled = false;
            _proximoCondor = 5f + (float)_azar.NextDouble() * 7f;
        }

        private void ConstruirNubes(RectTransform padre, string nombreTira, int cantidad, float velMin, float velMax)
        {
            var cuadros = VsPiezas.Tira(nombreTira, 330);
            _nubes = new NubeData[cantidad];
            bool hayNubes = cuadros.Length > 0;
            for (int i = 0; i < cantidad; i++)
            {
                Sprite s = hayNubes ? cuadros[i % cuadros.Length] : null;
                Vector2 tam = s != null ? s.rect.size * Escala : Vector2.zero;
                float px = 140f + i * (1320f / Mathf.Max(1, cantidad)) + (float)_azar.NextDouble() * 140f;
                float py = 165f + (i % 3) * 24f + (float)_azar.NextDouble() * 15f;
                var img = Junta3UI.Imagen("Nube_" + i, padre, s, new Color(1f, 1f, 1f, _esDeDia ? 0.94f : 0.85f), PxAInterfaz(px, py), tam);
                img.raycastTarget = false;
                img.enabled = hayNubes;
                _nubes[i] = new NubeData
                {
                    Img = img,
                    Px = px,
                    Py = py,
                    VelocidadPx = velMin + (float)_azar.NextDouble() * (velMax - velMin)
                };
            }
        }

        private void ConstruirLucesFrente(RectTransform padre)
        {
            _antenas = new BrilloData[2];
            Vector2[] posAntenas = { new Vector2(1127f, 244f), new Vector2(1169f, 268f) };
            for (int i = 0; i < posAntenas.Length; i++)
            {
                var img = Junta3UI.Imagen("Antena_" + i, padre, VsEfectos.Brillo, new Color(1f, 0.18f, 0.12f, 0.9f),
                    PxAInterfaz(posAntenas[i].x, posAntenas[i].y), new Vector2(24f, 24f));
                img.raycastTarget = false;
                _antenas[i] = new BrilloData { Img = img, Fase = i * 0.8f, Ritmo = Mathf.PI * 2f / 1.6f };
            }

            _velas = new BrilloData[CantidadVelas];
            float[] pxVelas = { 548f, 594f, 640f, 686f, 724f };
            float[] pyVelas = { 462f, 458f, 464f, 459f, 466f };
            for (int i = 0; i < CantidadVelas; i++)
            {
                var img = Junta3UI.Imagen("Vela_" + i, padre, VsEfectos.Brillo, new Color(1f, 0.72f, 0.25f, 0.42f),
                    PxAInterfaz(pxVelas[i], pyVelas[i]), new Vector2(44f, 44f));
                img.raycastTarget = false;
                _velas[i] = new BrilloData
                {
                    Img = img,
                    Fase = (float)_azar.NextDouble() * 6.28f,
                    Ritmo = 5.5f + (float)_azar.NextDouble() * 3.5f
                };
            }
        }

        private Vector2 BuscarPosicionEstrella()
        {
            for (int intento = 0; intento < 80; intento++)
            {
                float px = 24f + (float)_azar.NextDouble() * 1552f;
                float py = 8f + (float)_azar.NextDouble() * 230f;
                if (!CercaDeAlgunaLuna(px, py)) return new Vector2(px, py);
            }
            return new Vector2(40f + (float)_azar.NextDouble() * 600f, 8f + (float)_azar.NextDouble() * 230f);
        }

        private static bool CercaDeAlgunaLuna(float px, float py)
        {
            float r2 = RadioExclusionLuna * RadioExclusionLuna;
            for (int i = 0; i < CentrosLunaPx.Length; i++)
            {
                float dx = px - CentrosLunaPx[i].x;
                float dy = py - CentrosLunaPx[i].y;
                if (dx * dx + dy * dy < r2) return true;
            }
            return false;
        }

        private static Color ColorTinteObjetivo(bool esDeDia, int ronda)
        {
            if (ronda < 4) return Color.clear;
            return esDeDia
                ? new Color(1f, 0.48f, 0.14f, 0.14f)
                : new Color(0.75f, 0.12f, 0.10f, 0.10f);
        }

        /// <summary>Cambia la ronda con un cruce suave de 0,6 s (luna o sol y tinte del cielo).</summary>
        public void CambiarRonda(int nuevaRonda)
        {
            int destino = Mathf.Clamp(nuevaRonda, 1, 4);
            if (destino == _ronda) return;
            _ronda = destino;
            _cruceRestante = DuracionCruce;

            _tinteDesde = _tinteCielo != null ? _tinteCielo.color : Color.clear;
            _tinteHasta = ColorTinteObjetivo(_esDeDia, _ronda);
            if (_tinteCielo != null && (_tinteDesde.a > 0f || _tinteHasta.a > 0f)) _tinteCielo.enabled = true;

            if (!_esDeDia)
            {
                if (_luna != null && _cuadrosLuna != null && _cuadrosLuna.Length > 0)
                {
                    if (_lunaCruce != null)
                    {
                        _lunaCruce.sprite = _luna.sprite;
                        _lunaCruce.rectTransform.anchoredPosition = _luna.rectTransform.anchoredPosition;
                        _lunaCruce.rectTransform.sizeDelta = _luna.rectTransform.sizeDelta;
                        _lunaCruce.color = _luna.color;
                        _lunaCruce.enabled = _luna.enabled && _lunaCruce.sprite != null;
                    }
                    Sprite nuevo = _cuadrosLuna[Mathf.Clamp(IndiceLuna(_ronda), 0, _cuadrosLuna.Length - 1)];
                    Vector2 pos = PxAInterfaz(PosicionLunaPx(_ronda).x, PosicionLunaPx(_ronda).y);
                    _luna.sprite = nuevo;
                    _luna.rectTransform.anchoredPosition = pos;
                    if (nuevo != null) _luna.rectTransform.sizeDelta = nuevo.rect.size * Escala;
                    _luna.color = new Color(1f, 1f, 1f, 0f);
                    _luna.enabled = nuevo != null;

                    if (_aureolaLuna != null)
                    {
                        _aureolaDesde = _aureolaLuna.enabled ? _aureolaLuna.color.a : 0f;
                        _aureolaHasta = _ronda >= 4 ? 0.45f : 0f;
                        _aureolaLuna.rectTransform.anchoredPosition = pos;
                        if (_aureolaDesde > 0f || _aureolaHasta > 0f) _aureolaLuna.enabled = true;
                    }
                }
            }
            else if (_sol != null && _cuadrosSol != null && _cuadrosSol.Length > 0)
            {
                if (_solCruce != null)
                {
                    _solCruce.sprite = _sol.sprite;
                    _solCruce.rectTransform.anchoredPosition = _sol.rectTransform.anchoredPosition;
                    _solCruce.rectTransform.sizeDelta = _sol.rectTransform.sizeDelta;
                    _solCruce.color = _sol.color;
                    _solCruce.enabled = _sol.enabled && _solCruce.sprite != null;
                }
                Vector2 pos = PxAInterfaz(PosicionSolPx(_ronda).x, PosicionSolPx(_ronda).y);
                _sol.rectTransform.anchoredPosition = pos;
                _sol.color = new Color(1f, 1f, 1f, 0f);
            }
        }

        private void Update()
        {
            Avanzar(Mathf.Min(Time.unscaledDeltaTime, 0.05f));
        }

        /// <summary>Avanza todas las animaciones visuales con dt en segundos reales (sin reservar memoria).</summary>
        public void Avanzar(float dt)
        {
            if (dt <= 0f) return;
            _tiempo += dt;

            ActualizarCruce(dt);
            ActualizarNubes(dt);

            if (!_esDeDia)
            {
                ActualizarEstrellas();
                ActualizarFugaz(dt);
                ActualizarAntenasYVelas();
            }
            else
            {
                ActualizarSol(dt);
                ActualizarCondor(dt);
            }
        }

        private void ActualizarCruce(float dt)
        {
            if (_cruceRestante <= 0f) return;
            _cruceRestante = Mathf.Max(0f, _cruceRestante - dt);
            float t = 1f - (_cruceRestante / DuracionCruce);

            if (_tinteCielo != null)
            {
                Color c = Color.Lerp(_tinteDesde, _tinteHasta, t);
                _tinteCielo.color = c;
                if (_cruceRestante <= 0f && c.a <= 0.001f) _tinteCielo.enabled = false;
            }

            if (!_esDeDia)
            {
                if (_luna != null) _luna.color = new Color(1f, 1f, 1f, t);
                if (_lunaCruce != null)
                {
                    _lunaCruce.color = new Color(1f, 1f, 1f, 1f - t);
                    if (_cruceRestante <= 0f) _lunaCruce.enabled = false;
                }
                if (_aureolaLuna != null)
                {
                    float a = Mathf.Lerp(_aureolaDesde, _aureolaHasta, t);
                    _aureolaLuna.color = new Color(0.95f, 0.22f, 0.14f, a);
                    if (_cruceRestante <= 0f && a <= 0.001f) _aureolaLuna.enabled = false;
                }
            }
            else
            {
                if (_sol != null) _sol.color = new Color(1f, 1f, 1f, t);
                if (_solCruce != null)
                {
                    _solCruce.color = new Color(1f, 1f, 1f, 1f - t);
                    if (_cruceRestante <= 0f) _solCruce.enabled = false;
                }
            }
        }

        private void ActualizarNubes(float dt)
        {
            if (_nubes == null) return;
            for (int i = 0; i < _nubes.Length; i++)
            {
                if (!_nubes[i].Img.enabled) continue;
                float px = _nubes[i].Px + _nubes[i].VelocidadPx * dt;
                if (px > 1800f) px = -200f;
                _nubes[i].Px = px;
                _nubes[i].Img.rectTransform.anchoredPosition = PxAInterfaz(px, _nubes[i].Py);
            }
        }

        private void ActualizarEstrellas()
        {
            if (_estrellas == null || _cuadrosEstrella == null || _cuadrosEstrella.Length == 0) return;
            int total = _cuadrosEstrella.Length;
            for (int i = 0; i < _estrellas.Length; i++)
            {
                var e = _estrellas[i];
                if (!e.Titila || !e.Img.enabled) continue;
                int cuadro = (int)((_tiempo * e.Velocidad + e.Fase) % total);
                e.Img.sprite = _cuadrosEstrella[cuadro];
                float brillo = 0.65f + 0.35f * Mathf.Sin(_tiempo * e.Velocidad * 1.5f + e.Fase);
                e.Img.color = new Color(1f, 1f, 1f, e.AlfaBase * brillo);
            }
        }

        private void ActualizarFugaz(float dt)
        {
            if (_fugaz == null || _cuadrosFugaz == null || _cuadrosFugaz.Length == 0) return;
            if (!_fugazActiva)
            {
                _proximaFugaz -= dt;
                if (_proximaFugaz > 0f) return;
                _fugazActiva = true;
                _fugazTiempo = 0f;
                _fugazInicioPx = new Vector2(420f + (float)_azar.NextDouble() * 760f, 130f + (float)_azar.NextDouble() * 70f);
                _fugaz.enabled = true;
            }

            const float duracion = 0.45f;
            _fugazTiempo += dt;
            float p = Mathf.Clamp01(_fugazTiempo / duracion);
            int cuadro = Mathf.Min((int)(p * _cuadrosFugaz.Length), _cuadrosFugaz.Length - 1);
            _fugaz.sprite = _cuadrosFugaz[cuadro];
            _fugaz.rectTransform.anchoredPosition = PxAInterfaz(_fugazInicioPx.x + 52f * p, _fugazInicioPx.y + 30f * p);
            float alfa = p < 0.2f ? p / 0.2f : (1f - p) / 0.8f;
            _fugaz.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alfa));

            if (_fugazTiempo >= duracion)
            {
                _fugazActiva = false;
                _fugaz.enabled = false;
                _proximaFugaz = 3f + (float)_azar.NextDouble() * 4f;
            }
        }

        private void ActualizarAntenasYVelas()
        {
            if (_antenas != null)
            {
                for (int i = 0; i < _antenas.Length; i++)
                {
                    float s = 0.5f + 0.5f * Mathf.Sin(_tiempo * _antenas[i].Ritmo + _antenas[i].Fase);
                    float a = 0.15f + 0.85f * (s * s * s);
                    _antenas[i].Img.color = new Color(1f, 0.18f, 0.12f, a);
                }
            }
            if (_velas != null)
            {
                for (int i = 0; i < _velas.Length; i++)
                {
                    float temblor = 0.5f + 0.5f * Mathf.Sin(_tiempo * _velas[i].Ritmo + _velas[i].Fase);
                    float a = 0.30f + 0.14f * temblor;
                    _velas[i].Img.color = new Color(1f, 0.72f, 0.25f, a);
                }
            }
        }

        private void ActualizarSol(float dt)
        {
            if (_sol == null || _cuadrosSol == null || _cuadrosSol.Length < 2) return;
            _relojSol += dt;
            if (_relojSol >= 0.5f)
            {
                _relojSol -= 0.5f;
                _cuadroSol = (_cuadroSol + 1) % _cuadrosSol.Length;
                _sol.sprite = _cuadrosSol[_cuadroSol];
                if (_solCruce != null && _solCruce.enabled) _solCruce.sprite = _cuadrosSol[_cuadroSol];
            }
        }

        private void ActualizarCondor(float dt)
        {
            if (_condor == null || _cuadrosCondor == null || _cuadrosCondor.Length == 0) return;
            if (!_condorActivo)
            {
                _proximoCondor -= dt;
                if (_proximoCondor > 0f) return;
                _condorActivo = true;
                _condorDir = _azar.Next(2) == 0 ? 1 : -1;
                _condorPx = _condorDir > 0 ? -90f : 1690f;
                _condorPy = 170f + (float)_azar.NextDouble() * 55f;
                _condorVelocidadPx = 115f + (float)_azar.NextDouble() * 35f;
                _condorRelojCuadro = 0f;
                _condorCuadro = 0;
                _condor.sprite = _cuadrosCondor[0];
                _condor.rectTransform.localScale = new Vector3(_condorDir < 0 ? -1f : 1f, 1f, 1f);
                _condor.enabled = true;
            }

            _condorPx += _condorDir * _condorVelocidadPx * dt;
            _condorRelojCuadro += dt;
            if (_condorRelojCuadro >= 0.28f)
            {
                _condorRelojCuadro -= 0.28f;
                _condorCuadro = (_condorCuadro + 1) % _cuadrosCondor.Length;
                _condor.sprite = _cuadrosCondor[_condorCuadro];
            }
            float aleteoY = Mathf.Sin(_tiempo * 2.4f) * 3f;
            _condor.rectTransform.anchoredPosition = PxAInterfaz(_condorPx, _condorPy + aleteoY);

            if ((_condorDir > 0 && _condorPx > 1700f) || (_condorDir < 0 && _condorPx < -100f))
            {
                _condorActivo = false;
                _condor.enabled = false;
                _proximoCondor = 12f + (float)_azar.NextDouble() * 8f;
            }
        }
    }
}
