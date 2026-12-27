using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using Celda = VillaDelChef.Network.Modes.Junta3Logica.Celda;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Fondo de los menús del VS: la cocina, los colores de cada lado y brasas que suben.</summary>
    internal sealed class FondoVs : MonoBehaviour
    {
        private readonly List<RectTransform> _brasas = new List<RectTransform>();
        private RectTransform _rojo, _azul, _cocina;
        private float _edad;

        public static FondoVs Crear(Transform padre, float colores)
        {
            var raiz = Junta3UI.Imagen("FondoVs", padre, null, new Color(0.10f, 0.05f, 0.04f), Vector2.zero, Vector2.zero);
            Junta3UI.Estirar(raiz.rectTransform);
            raiz.gameObject.AddComponent<RectMask2D>();
            var fondo = raiz.gameObject.AddComponent<FondoVs>();
            fondo._cocina = Junta3UI.Imagen("Cocina", raiz.transform, VsPiezas.Una("fondo_cocina"), new Color(0.62f, 0.56f, 0.58f), new Vector2(0f, -20f), new Vector2(2800f, 1500f)).rectTransform;
            fondo._rojo = Lado(raiz.transform, -1f, new Color(0.72f, 0.13f, 0.09f, colores));
            fondo._azul = Lado(raiz.transform, 1f, new Color(0.08f, 0.27f, 0.60f, colores));
            var sombra = Junta3UI.Imagen("Borde", raiz.transform, VsPiezas.Una("fx_borde"), new Color(0f, 0f, 0f, 0.85f), Vector2.zero, Vector2.zero);
            Junta3UI.Estirar(sombra.rectTransform);
            for (int i = 0; i < 26; i++)
            {
                var brasa = Junta3UI.Imagen("Brasa", raiz.transform, VsEfectos.Chispa, new Color(1f, Random.Range(0.6f, 1f), 0.55f, 0.75f),
                    new Vector2(Random.Range(-960f, 960f), Random.Range(-600f, 600f)), Vector2.one * Random.Range(8f, 22f));
                fondo._brasas.Add(brasa.rectTransform);
            }
            return fondo;
        }

        private static RectTransform Lado(Transform padre, float signo, Color color)
        {
            var lado = Junta3UI.Imagen(signo < 0f ? "LadoRojo" : "LadoAzul", padre, null, color, new Vector2(signo * 2300f, 0f), new Vector2(2150f, 2000f)).rectTransform;
            lado.localRotation = Quaternion.Euler(0f, 0f, -10f);
            var filo = Junta3UI.Imagen("Filo", lado, null, new Color(1f, 0.82f, 0.36f, 0.9f), new Vector2(-signo * 1071f, 0f), new Vector2(8f, 2000f));
            filo.raycastTarget = false;
            return lado;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), t = Time.unscaledTime;
            _edad += dt;
            float abre = 1f - Mathf.Pow(1f - Mathf.Clamp01(_edad / 0.5f), 3f);
            _rojo.anchoredPosition = new Vector2(-Mathf.Lerp(2300f, 1080f, abre), 0f);
            _azul.anchoredPosition = new Vector2(Mathf.Lerp(2300f, 1080f, abre), 0f);
            _cocina.anchoredPosition = new Vector2(24f * Mathf.Sin(t * 0.25f), -20f);
            for (int i = 0; i < _brasas.Count; i++)
            {
                var p = _brasas[i].anchoredPosition;
                p.y += (40f + 17f * (i % 5)) * dt;
                p.x += Mathf.Sin(t * 1.3f + i) * 26f * dt;
                if (p.y > 600f) p = new Vector2(Random.Range(-960f, 960f), -600f);
                _brasas[i].anchoredPosition = p;
                _brasas[i].localScale = Vector3.one * (0.7f + 0.3f * Mathf.Sin(t * 5f + i * 2f));
            }
        }
    }

    /// <summary>Tablero de muestra que juega solo, con las mismas reglas de la partida: enseña también las diagonales.</summary>
    internal sealed class TableroDemo : MonoBehaviour
    {
        private const int Lado = Junta3Logica.Lado;
        private readonly Image[,] _fichas = new Image[Lado, Lado];
        private Junta3Logica _reglas;
        private System.Random _azar;
        private RectTransform _mesa;
        private float _paso;

        public static TableroDemo Crear(Transform padre, Vector2 lugar, float paso, int semilla)
        {
            var mesa = Junta3UI.Imagen("TableroDemo", padre, null, new Color(0.36f, 0.20f, 0.11f), lugar, Vector2.one * (paso * Lado + 14f));
            var demo = mesa.gameObject.AddComponent<TableroDemo>();
            demo._mesa = mesa.rectTransform;
            demo._paso = paso;
            demo._azar = new System.Random(semilla);
            demo._reglas = new Junta3Logica(semilla);
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++)
                    Junta3UI.Placa("Casilla", mesa.transform, (x + y) % 2 == 0 ? new Color(1f, 0.92f, 0.74f) : new Color(0.95f, 0.79f, 0.56f), demo.Lugar(x, y), Vector2.one * (paso - 3f));
            for (int x = 0; x < Lado; x++)
                for (int y = 0; y < Lado; y++) demo._fichas[x, y] = demo.Ficha(x, y, y);
            return demo;
        }

        private Vector2 Lugar(float x, float y) => new Vector2(x - (Lado - 1) * 0.5f, y - (Lado - 1) * 0.5f) * _paso;

        private Image Ficha(int x, int y, float desde)
        {
            var f = Junta3UI.Imagen("Ficha", _mesa, Junta3UI.DibujoDe(_reglas[x, y]), Color.white, Lugar(x, desde), Vector2.one * (_paso * 0.88f));
            f.preserveAspect = true;
            return f;
        }

        private void OnEnable() => StartCoroutine(Jugar());

        private IEnumerator Jugar()
        {
            yield return null;
            while (true)
            {
                yield return new WaitForSecondsRealtime(0.55f);
                var jugadas = _reglas.Jugadas();
                // Al centro, que es lo que se ve, y de preferencia en diagonal.
                var buenas = jugadas.FindAll(j => j.Key.X > 0 && j.Key.X < Lado - 2 && j.Key.Y > 1 && j.Key.Y < Lado - 2);
                var esquinas = buenas.FindAll(j => j.Key.X != j.Value.X && j.Key.Y != j.Value.Y);
                if (esquinas.Count > 0 && _azar.Next(3) > 0) buenas = esquinas;
                if (buenas.Count == 0) buenas = jugadas;
                var jugada = buenas[_azar.Next(buenas.Count)];
                Celda a = jugada.Key, b = jugada.Value;
                RectTransform fa = _fichas[a.X, a.Y].rectTransform, fb = _fichas[b.X, b.Y].rectTransform;
                yield return Junta3UI.Animar(0.22f, t =>
                {
                    float s = Mathf.SmoothStep(0f, 1f, t);
                    fa.anchoredPosition = Vector2.Lerp(Lugar(a.X, a.Y), Lugar(b.X, b.Y), s);
                    fb.anchoredPosition = Vector2.Lerp(Lugar(b.X, b.Y), Lugar(a.X, a.Y), s);
                    fa.localScale = Vector3.one * (1f + 0.2f * Mathf.Sin(t * Mathf.PI));
                });
                _reglas.Intercambiar(a, b);
                (_fichas[a.X, a.Y], _fichas[b.X, b.Y]) = (_fichas[b.X, b.Y], _fichas[a.X, a.Y]);
                for (var grupos = _reglas.Quitar(); grupos.Count > 0; grupos = _reglas.Quitar())
                {
                    var fuera = new List<Image>();
                    foreach (var g in grupos)
                        foreach (var c in g.Celdas)
                        {
                            fuera.Add(_fichas[c.X, c.Y]);
                            _fichas[c.X, c.Y] = null;
                            StartCoroutine(Junta3UI.Chispa(_mesa, Lugar(c.X, c.Y), _paso * 1.25f, Color.white));
                        }
                    yield return Junta3UI.Animar(0.2f, t => { foreach (var f in fuera) f.rectTransform.localScale = Vector3.one * (t < 0.3f ? 1f + t : 1.3f * (1f - t)); });
                    foreach (var f in fuera) Destroy(f.gameObject);
                    var caidas = _reglas.Caer();
                    var bajan = new List<RectTransform>();
                    foreach (var c in caidas)
                    {
                        var f = c.Desde >= Lado ? Ficha(c.X, c.Hasta, c.Desde) : _fichas[c.X, c.Desde];
                        if (c.Desde < Lado) _fichas[c.X, c.Desde] = null;
                        _fichas[c.X, c.Hasta] = f;
                        bajan.Add(f.rectTransform);
                    }
                    yield return Junta3UI.Animar(0.24f, t =>
                    {
                        for (int i = 0; i < caidas.Count; i++) bajan[i].anchoredPosition = Lugar(caidas[i].X, Mathf.Lerp(caidas[i].Desde, caidas[i].Hasta, t * t));
                    });
                }
                if (!_reglas.MezclarSiHaceFalta()) continue;
                for (int x = 0; x < Lado; x++)
                    for (int y = 0; y < Lado; y++) _fichas[x, y].sprite = Junta3UI.DibujoDe(_reglas[x, y]);
            }
        }
    }

    /// <summary>Dos chefs peleando en chico, con los dibujos y efectos de la pelea.</summary>
    internal sealed class PeleaDemo : MonoBehaviour
    {
        private Junta3Chef _a, _b;
        private RectTransform _escena;
        private float _separados, _medida, _piso;

        private static readonly (PosePelea Ataque, PosePelea Recibe, bool Fuerte)[] Guion =
        {
            (PosePelea.Puno, PosePelea.Golpeado, false), (PosePelea.Puno, PosePelea.Defensa, false), (PosePelea.Patada, PosePelea.Golpeado, true),
            (PosePelea.Gancho, PosePelea.Golpeado, true), (PosePelea.Barrida, PosePelea.Defensa, false)
        };

        /// <summary>Los dos que pelean en la muestra: el chef propio si ya tiene sus dibujos de pelea, y otro que los tenga.</summary>
        public static (string Yo, string Otro) Pareja()
        {
            string yo = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave?.selectedPlayerCharacterID : null;
            var listos = new List<string>();
            foreach (string id in new[] { "camilo", "conny", "seba", "sebas", "diego_serena" })
                if (id != yo && Resources.Load<Texture2D>(HojaPelea.Ruta(id, CharacterOutfit.ChefBlack)) != null) listos.Add(id);
            bool propio = !string.IsNullOrEmpty(yo) && Resources.Load<Texture2D>(HojaPelea.Ruta(yo, CharacterOutfit.ChefBlack)) != null;
            if (!propio && listos.Count > 0) { yo = listos[0]; listos.RemoveAt(0); }
            return (string.IsNullOrEmpty(yo) ? "camilo" : yo, listos.Count > 0 ? listos[Random.Range(0, listos.Count)] : "conny");
        }

        public static PeleaDemo Crear(Transform padre, Vector2 lugar, float medida, float separados, (string Yo, string Otro) pareja)
        {
            var go = new GameObject("PeleaDemo", typeof(RectTransform));
            go.transform.SetParent(padre, false);
            var demo = go.AddComponent<PeleaDemo>();
            demo._escena = (RectTransform)go.transform;
            demo._escena.anchoredPosition = lugar;
            demo._separados = separados;
            demo._medida = medida;
            demo._piso = -medida * 0.5f;
            for (int lado = -1; lado <= 1; lado += 2)
                Junta3UI.Imagen("Sombra", go.transform, VsEfectos.Brillo, new Color(0f, 0f, 0f, 0.7f), new Vector2(lado * separados, demo._piso + medida * 0.06f), new Vector2(medida * 0.8f, medida * 0.2f));
            demo._a = Junta3Chef.Crear(go.transform, pareja.Yo, CharacterOutfit.ChefBlack, Vector2.right, medida);
            demo._b = Junta3Chef.Crear(go.transform, pareja.Otro, CharacterOutfit.ChefBlack, Vector2.left, medida);
            demo._a.Transformado = demo._b.Transformado = true;
            demo.Poner(0f, 0f);
            return demo;
        }

        private void Poner(float a, float b)
        {
            _a.Rect.anchoredPosition = new Vector2(-_separados + a, 0f);
            _b.Rect.anchoredPosition = new Vector2(_separados - b, 0f);
        }

        private void OnEnable() => StartCoroutine(Pelear());

        private IEnumerator Pelear()
        {
            yield return null;
            for (int i = 0; ; i++)
            {
                var (ataque, recibe, fuerte) = Guion[i % Guion.Length];
                bool mio = i % 3 != 1;
                var pega = mio ? _a : _b;
                var otro = mio ? _b : _a;
                float sentido = mio ? 1f : -1f, avance = _separados * 0.45f;
                yield return Junta3UI.Animar(0.32f, t =>
                {
                    pega.Pose(PosePelea.Caminar, t);
                    Poner(mio ? avance * t : 0f, mio ? 0f : avance * t);
                });
                yield return Junta3UI.Animar(0.12f, t => pega.Pose(ataque, t * 0.6f));
                Vector2 golpe = new Vector2(sentido * _separados * 0.62f, _medida * 0.02f);
                StartCoroutine(Junta3UI.Tirita(_escena, recibe == PosePelea.Defensa ? "fx_bloqueo" : fuerte ? "fx_fuerte" : "fx_golpe", 112, golpe, Vector2.one * _medida * (fuerte ? 0.85f : 0.6f), 0.3f, sentido));
                StartCoroutine(Junta3UI.Onda(_escena, golpe, _medida * 0.8f));
                float empuja = recibe == PosePelea.Defensa ? 10f : fuerte ? 46f : 24f;
                yield return Junta3UI.Animar(0.36f, t =>
                {
                    pega.Pose(ataque, 0.6f + 0.4f * t);
                    otro.Pose(recibe, 0f);
                    float atras = -empuja * Mathf.Sin(t * Mathf.PI);
                    Poner(mio ? avance : atras, mio ? atras : avance);
                });
                otro.Pose(PosePelea.Guardia, 0f);
                yield return Junta3UI.Animar(0.3f, t =>
                {
                    pega.Pose(PosePelea.Guardia, 0f);
                    Poner(mio ? avance * (1f - t) : 0f, mio ? 0f : avance * (1f - t));
                });
                yield return new WaitForSecondsRealtime(0.25f);
            }
        }
    }
}
