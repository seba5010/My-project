using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// La pantalla se quiebra como un vidrio: toma una foto de lo que se ve, la parte en trozos desde un punto y los suelta
    /// girando. Lo que venga después aparece por detrás.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PantallaRota : MaskableGraphic
    {
        private const int Brazos = 15;
        private static readonly float[] Anillos = { 0f, 120f, 300f, 560f, 900f, 2600f };

        private sealed class Trozo
        {
            public Vector2[] Puntas; // respecto a su centro
            public Vector2 Centro, Velocidad;
            public float Giro, Vuelta, Eje, Espera;
        }

        private readonly List<Trozo> _trozos = new List<Trozo>();
        private Texture2D _foto;
        private PantallaRota _filos;
        private bool _esFilo;
        private float _tiempo = -1f; // antes de soltarse solo se ven las grietas

        public override Texture mainTexture => _foto != null ? _foto : s_WhiteTexture;

        /// <summary>Quiebra lo que está en pantalla y avisa cuando los trozos ya se pueden soltar con <see cref="Soltar"/>.</summary>
        public static IEnumerator Quebrar(RectTransform padre, Vector2 punto, System.Action<PantallaRota> lista)
        {
            yield return new WaitForEndOfFrame();
            var rota = Crear("PantallaRota", padre);
            rota._foto = ScreenCapture.CaptureScreenshotAsTexture();
            rota.Partir(punto);
            rota._filos = Crear("Filos", rota.transform);
            rota._filos._esFilo = true;
            rota._filos._trozos.AddRange(rota._trozos);
            lista(rota);
        }

        private static PantallaRota Crear(string nombre, Transform padre)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(padre, false);
            Junta3UI.Estirar((RectTransform)go.transform);
            var rota = go.AddComponent<PantallaRota>();
            rota.raycastTarget = false;
            return rota;
        }

        /// <summary>Los trozos caen hacia quien mira y se borra sola.</summary>
        public IEnumerator Soltar()
        {
            for (float t = 0f; t < 1.5f; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                transform.SetAsLastSibling();
                _tiempo = _filos._tiempo = t;
                SetVerticesDirty();
                _filos.SetVerticesDirty();
                yield return null;
            }
            Destroy(gameObject);
        }

        private void Partir(Vector2 punto)
        {
            Rect r = rectTransform.rect;
            var malla = new Vector2[Anillos.Length, Brazos];
            for (int a = 0; a < Anillos.Length; a++)
                for (int b = 0; b < Brazos; b++)
                {
                    float angulo = (b + (a == 0 ? 0f : Random.Range(-0.3f, 0.3f)) + a % 2 * 0.35f) * Mathf.PI * 2f / Brazos;
                    malla[a, b] = punto + new Vector2(Mathf.Cos(angulo), Mathf.Sin(angulo)) * (Anillos[a] * Random.Range(0.82f, 1.18f));
                }
            for (int a = 0; a < Anillos.Length - 1; a++)
                for (int b = 0; b < Brazos; b++)
                {
                    int c = (b + 1) % Brazos;
                    // Algunos trozos se parten otra vez en diagonal, para que no se note la rueda.
                    if (a == 0) Agregar(r, punto, malla[0, b], malla[1, b], malla[1, c]);
                    else if (Random.value < 0.55f)
                    {
                        Agregar(r, punto, malla[a, b], malla[a + 1, b], malla[a + 1, c]);
                        Agregar(r, punto, malla[a, b], malla[a + 1, c], malla[a, c]);
                    }
                    else Agregar(r, punto, malla[a, b], malla[a + 1, b], malla[a + 1, c], malla[a, c]);
                }
        }

        private void Agregar(Rect r, Vector2 punto, params Vector2[] puntas)
        {
            var forma = new List<Vector2>(puntas);
            Recortar(forma, p => p.x - r.xMin);
            Recortar(forma, p => r.xMax - p.x);
            Recortar(forma, p => p.y - r.yMin);
            Recortar(forma, p => r.yMax - p.y);
            if (forma.Count < 3) return;
            Vector2 centro = Vector2.zero;
            foreach (var p in forma) centro += p / forma.Count;
            Vector2 rumbo = centro - punto;
            for (int i = 0; i < forma.Count; i++) forma[i] -= centro;
            _trozos.Add(new Trozo
            {
                Puntas = forma.ToArray(),
                Centro = centro,
                Velocidad = rumbo.normalized * Random.Range(260f, 760f) + Vector2.up * Random.Range(80f, 520f),
                Giro = Random.Range(-210f, 210f),
                Vuelta = Random.Range(2f, 7f),
                Eje = Random.Range(0f, Mathf.PI),
                Espera = rumbo.magnitude / 5200f + Random.Range(0f, 0.08f)
            });
        }

        /// <summary>Deja solo lo que queda del lado positivo del borde.</summary>
        private static void Recortar(List<Vector2> forma, System.Func<Vector2, float> dentro)
        {
            var antes = forma.ToArray();
            forma.Clear();
            for (int i = 0; i < antes.Length; i++)
            {
                Vector2 a = antes[i], b = antes[(i + 1) % antes.Length];
                float da = dentro(a), db = dentro(b);
                if (da >= 0f) forma.Add(a);
                if (da >= 0f != db >= 0f) forma.Add(Vector2.Lerp(a, b, da / (da - db)));
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            foreach (var trozo in _trozos)
            {
                float t = Mathf.Max(0f, _tiempo - trozo.Espera);
                // Quebrada pero sin caer: cada trozo queda apenas corrido y con distinto brillo.
                Vector2 lugar = trozo.Centro + trozo.Velocidad * (0.008f + t) + Vector2.down * (1500f * t * t);
                float giro = (trozo.Giro * t + trozo.Giro * 0.006f) * Mathf.Deg2Rad, vuelta = Mathf.Cos(trozo.Vuelta * t), crece = 1f + 0.55f * t;
                float brillo = Mathf.Lerp(0.80f, 1f, Mathf.Abs(Mathf.Sin(trozo.Eje * 3f))) * Mathf.Lerp(0.55f, 1f, Mathf.Abs(vuelta));
                Vector2 eje = new Vector2(Mathf.Cos(trozo.Eje), Mathf.Sin(trozo.Eje));
                float cos = Mathf.Cos(giro), sen = Mathf.Sin(giro);
                Vector2 Poner(Vector2 p)
                {
                    float a = Vector2.Dot(p, eje);
                    p = (p - eje * a + eje * (a * vuelta)) * crece;
                    return lugar + new Vector2(p.x * cos - p.y * sen, p.x * sen + p.y * cos);
                }

                int n = trozo.Puntas.Length, inicio = vh.currentVertCount;
                if (!_esFilo)
                {
                    var tono = new Color(brillo, brillo, brillo, 1f);
                    foreach (var p in trozo.Puntas)
                    {
                        Vector2 donde = trozo.Centro + p;
                        vh.AddVert(Poner(p), tono, new Vector2((donde.x - r.xMin) / r.width, (donde.y - r.yMin) / r.height));
                    }
                    for (int i = 1; i < n - 1; i++) vh.AddTriangle(inicio, inicio + i, inicio + i + 1);
                    continue;
                }
                for (int i = 0; i < n; i++)
                {
                    Vector2 a = Poner(trozo.Puntas[i]), b = Poner(trozo.Puntas[(i + 1) % n]), normal = Vector2.Perpendicular((b - a).normalized);
                    // La luz viene de arriba a la izquierda: esos cantos brillan más.
                    float luz = Mathf.Lerp(0.25f, 0.95f, Mathf.Clamp01(Vector2.Dot(-normal, new Vector2(-0.6f, 0.8f)) * 0.5f + 0.5f));
                    var claro = new Color(0.88f, 0.96f, 1f, luz);
                    var nada = new Color(0.88f, 0.96f, 1f, 0f);
                    int v = vh.currentVertCount;
                    vh.AddVert(a, claro, Vector2.zero);
                    vh.AddVert(b, claro, Vector2.zero);
                    vh.AddVert(b + normal * 9f, nada, Vector2.zero);
                    vh.AddVert(a + normal * 9f, nada, Vector2.zero);
                    vh.AddTriangle(v, v + 1, v + 2);
                    vh.AddTriangle(v, v + 2, v + 3);
                }
            }
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (_foto != null) Destroy(_foto);
        }
    }
}
