using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Presentación de Chef VS Chef con los dos personajes elegidos. Dos luces chocan a oscuras, la pantalla se parte
    /// en dos con un rayo, entran los chefs dejando su estela y la V y la S se estrellan al medio.
    /// Se usa al empezar la partida y antes de la pelea.
    /// </summary>
    public static class VsPresentacion
    {
        public const float Duracion = 4.8f;

        public readonly struct Lado
        {
            public readonly string Nombre, Personaje;
            public readonly CharacterOutfit Traje;
            public Lado(string nombre, string personaje, CharacterOutfit traje)
            {
                Nombre = nombre; Personaje = personaje; Traje = traje;
            }
        }

        private static readonly Color Rojo = new Color(0.72f, 0.15f, 0.11f);
        private static readonly Color Azul = new Color(0.11f, 0.30f, 0.58f);
        private static readonly Color Dorado = new Color(1f, 0.80f, 0.26f);
        private static readonly Color Tinta = new Color(0.12f, 0.05f, 0.03f);

        public static IEnumerator Mostrar(RectTransform padre, Lado izquierda, Lado derecha, string titulo, string pie)
        {
            float fin = Time.realtimeSinceStartup + Duracion;
            var e = new Escena(padre, izquierda, derecha, titulo, pie);
            yield return e.Choque();
            yield return e.Entrada();
            yield return e.Letras();
            while (Time.realtimeSinceStartup < fin - 0.4f)
            {
                e.Vivir(1f);
                yield return null;
            }
            yield return e.Salida();
            Object.Destroy(e.Raiz.gameObject);
        }

        private sealed class Mitad
        {
            public RectTransform Rect;
            public readonly List<RectTransform> Rayas = new List<RectTransform>();
            public Image Halo;
            public Junta3Chef Chef;
            public readonly Image[] Estela = new Image[4];
            public readonly Vector2[] Rastro = new Vector2[16];
            public RectTransform Nombre;
            public float Signo;
        }

        private struct Brasa
        {
            public Image Imagen;
            public Vector2 Lugar, Velocidad;
            public float Vida, Total;
        }

        private sealed class Escena
        {
            public readonly Image Raiz;
            private readonly RectTransform _escena, _rayo;
            private readonly Mitad _a, _b;
            private readonly Text _v, _s, _titulo, _pie;
            private readonly Image _destello, _luzA, _luzB, _onda;
            private readonly List<Image> _tramos = new List<Image>();
            private readonly List<Brasa> _brasas = new List<Brasa>();
            private float _cambioRayo, _edad;

            private const float ChefX = 540f, ChefY = -185f, NombreY = -330f;
            private const float Inclinacion = 0.1763f; // tangente de 10 grados: la línea que parte la pantalla

            public Escena(RectTransform padre, Lado izquierda, Lado derecha, string titulo, string pie)
            {
                Raiz = Junta3UI.Imagen("PresentacionVS", padre, null, new Color(0.05f, 0.02f, 0.02f), Vector2.zero, Vector2.zero);
                Raiz.raycastTarget = true;
                Junta3UI.Estirar(Raiz.rectTransform);
                _escena = new GameObject("Escena", typeof(RectTransform)).GetComponent<RectTransform>();
                _escena.SetParent(Raiz.transform, false);

                _a = CrearMitad(-1f, Rojo);
                _b = CrearMitad(1f, Azul);
                PonerChef(_a, izquierda);
                PonerChef(_b, derecha);
                _rayo = new GameObject("Rayo", typeof(RectTransform)).GetComponent<RectTransform>();
                _rayo.SetParent(_escena, false);
                for (int i = 0; i < 28; i++) _tramos.Add(Junta3UI.Imagen("Tramo", _rayo, null, i < 14 ? Dorado : Color.white, Vector2.zero, Vector2.zero));
                _rayo.gameObject.SetActive(false);
                PonerNombre(_a, izquierda.Nombre);
                PonerNombre(_b, derecha.Nombre);

                _onda = Junta3UI.Imagen("Onda", _escena, VsEfectos.Anillo, Color.clear, Vector2.zero, new Vector2(1500f, 1500f));
                _v = Letra("V", new Vector2(-118f, 40f));
                _s = Letra("S", new Vector2(118f, -40f));
                _titulo = Junta3UI.Texto("TituloVS", _escena, titulo, 64, Dorado, new Vector2(0f, 455f), new Vector2(1700f, 90f));
                Junta3UI.Contorno(_titulo, 5f);
                _pie = Junta3UI.Texto("PieVS", _escena, pie, 34, Color.white, new Vector2(0f, -490f), new Vector2(1700f, 60f));
                Junta3UI.Contorno(_pie, 3f);
                _titulo.enabled = _pie.enabled = _v.enabled = _s.enabled = false;

                _luzA = Junta3UI.Imagen("LuzRoja", Raiz.transform, VsEfectos.Brillo, new Color(1f, 0.35f, 0.22f), new Vector2(-1700f, 0f), new Vector2(900f, 110f));
                _luzB = Junta3UI.Imagen("LuzAzul", Raiz.transform, VsEfectos.Brillo, new Color(0.35f, 0.68f, 1f), new Vector2(1700f, 0f), new Vector2(900f, 110f));
                _destello = Junta3UI.Imagen("Destello", Raiz.transform, null, Color.clear, Vector2.zero, Vector2.zero);
                Junta3UI.Estirar(_destello.rectTransform);
            }

            // ---------- Tiempos ----------

            /// <summary>A oscuras, una luz roja y una azul corren a chocar.</summary>
            public IEnumerator Choque()
            {
                Junta3UI.Efecto("aire");
                yield return Junta3UI.Animar(0.42f, t =>
                {
                    float x = Mathf.Lerp(1700f, 120f, t * t * t);
                    _luzA.rectTransform.anchoredPosition = new Vector2(-x, -x * 0.12f);
                    _luzB.rectTransform.anchoredPosition = new Vector2(x, x * 0.12f);
                    float grosor = 1f + 0.5f * Mathf.Sin(t * 40f);
                    _luzA.rectTransform.localScale = _luzB.rectTransform.localScale = new Vector3(1f + t, grosor, 1f);
                });
                Junta3UI.Efecto("choque");
                Object.Destroy(_luzA.gameObject);
                Object.Destroy(_luzB.gameObject);
            }

            /// <summary>La pantalla se parte y los chefs entran a toda velocidad.</summary>
            public IEnumerator Entrada()
            {
                _rayo.gameObject.SetActive(true);
                _a.Chef.Correr();
                _b.Chef.Correr();
                Saltar(26, Vector2.zero, 900f);
                yield return Junta3UI.Animar(0.55f, t =>
                {
                    float abre = 1f - Mathf.Pow(1f - Mathf.Clamp01(t * 2.4f), 3f), entra = 1f - Mathf.Pow(1f - t, 4f);
                    _destello.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t * 2.2f));
                    Ubicar(_a, Mathf.Lerp(700f, 0f, abre), Mathf.Lerp(1500f, 0f, entra));
                    Ubicar(_b, Mathf.Lerp(700f, 0f, abre), Mathf.Lerp(1500f, 0f, entra));
                    Vivir(0f);
                });
                _a.Chef.Quieto();
                _b.Chef.Quieto();
                // Con hoja de pelea, se plantan en guardia.
                _a.Chef.Pose(PosePelea.Guardia, 0f);
                _b.Chef.Pose(PosePelea.Guardia, 0f);
            }

            /// <summary>La V baja y la S sube hasta estrellarse.</summary>
            public IEnumerator Letras()
            {
                _v.enabled = _s.enabled = true;
                Vector2 lugarV = new Vector2(-118f, 40f), lugarS = new Vector2(118f, -40f);
                yield return Junta3UI.Animar(0.20f, t =>
                {
                    float s = t * t * t;
                    _v.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(60f, 900f), lugarV, s);
                    _s.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(-60f, -900f), lugarS, s);
                    _v.rectTransform.localScale = _s.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.4f, 1f, s);
                    Vivir(1f);
                });
                Junta3UI.Efecto("nocaut", 0.9f);
                Saltar(40, Vector2.zero, 1300f);
                _titulo.enabled = _pie.enabled = true;
                yield return Junta3UI.Animar(0.5f, t =>
                {
                    float queda = 1f - t;
                    _destello.color = new Color(1f, 0.96f, 0.85f, 0.9f * queda * queda * queda);
                    _escena.anchoredPosition = Random.insideUnitCircle * (44f * queda * queda);
                    _onda.color = new Color(1f, 0.92f, 0.7f, 0.9f * queda);
                    _onda.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.1f, 1.5f, Mathf.Sqrt(t));
                    _titulo.rectTransform.localScale = _pie.rectTransform.localScale = Vector3.one * (1f + 0.6f * queda * queda * queda);
                    float golpe = 90f * Mathf.Sin(Mathf.Clamp01(t * 1.6f) * Mathf.PI); // el choque los echa atrás
                    Ubicar(_a, 0f, golpe);
                    Ubicar(_b, 0f, golpe);
                    Vivir(1f);
                });
                _escena.anchoredPosition = Vector2.zero;
                _destello.color = _onda.color = Color.clear;
            }

            public IEnumerator Salida()
            {
                Junta3UI.Efecto("aire");
                foreach (var t in new[] { _v, _s, _titulo, _pie }) t.enabled = false;
                _rayo.gameObject.SetActive(false);
                foreach (var b in _brasas) b.Imagen.enabled = false;
                Raiz.color = Color.clear;
                yield return Junta3UI.Animar(0.34f, t =>
                {
                    _destello.color = new Color(1f, 1f, 1f, 0.8f * Mathf.Clamp01(1f - t * 2f));
                    Ubicar(_a, t * t * 2300f, 0f);
                    Ubicar(_b, t * t * 2300f, 0f);
                });
            }

            /// <summary>Lo que nunca se detiene: rayas de velocidad, rayo, brasas y respiración.</summary>
            public void Vivir(float letras)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f), t = Time.unscaledTime;
                _edad += dt;
                foreach (var m in new[] { _a, _b })
                {
                    for (int i = 0; i < m.Rayas.Count; i++)
                    {
                        var raya = m.Rayas[i];
                        Vector2 p = raya.anchoredPosition;
                        p.x += m.Signo * -(900f + 260f * (i % 4)) * dt; // corren hacia el centro
                        if (p.x * -m.Signo > 1250f) p.x += m.Signo * 2500f;
                        raya.anchoredPosition = p;
                    }
                    m.Halo.rectTransform.localScale = Vector3.one * (1f + 0.07f * Mathf.Sin(t * 5f + m.Signo));
                    m.Chef.Rect.localScale = new Vector3(1f, 1f + 0.012f * Mathf.Sin(t * 6f + m.Signo), 1f);
                    // Cada copia de la estela está donde estuvo el chef unos cuadros antes.
                    for (int i = m.Rastro.Length - 1; i > 0; i--) m.Rastro[i] = m.Rastro[i - 1];
                    m.Rastro[0] = m.Chef.Rect.anchoredPosition;
                    for (int i = 0; i < m.Estela.Length; i++)
                    {
                        var copia = m.Estela[i];
                        Vector2 lugar = m.Rastro[(i + 1) * 3];
                        bool lejos = _edad > 0.2f && (lugar - m.Rastro[0]).sqrMagnitude > 900f;
                        copia.enabled = lejos && m.Chef.Imagen.sprite != null;
                        if (!copia.enabled) continue;
                        copia.sprite = m.Chef.Imagen.sprite;
                        copia.rectTransform.anchoredPosition = lugar;
                        copia.rectTransform.localScale = m.Chef.Rect.localScale;
                    }
                }

                if (letras > 0f)
                {
                    float late = 1f + 0.05f * Mathf.Pow(Mathf.Abs(Mathf.Sin(t * 4.5f)), 6f);
                    if (_titulo.enabled) _v.rectTransform.localScale = _s.rectTransform.localScale = Vector3.one * late;
                    _escena.localScale = Vector3.one * (1f + 0.018f * Mathf.Max(0f, _edad - 0.8f)); // acercamiento lento
                }

                _cambioRayo -= dt;
                if (_cambioRayo <= 0f)
                {
                    _cambioRayo = Random.Range(0.05f, 0.11f);
                    DibujarRayo();
                    if (_titulo.enabled) Saltar(2, new Vector2(0f, Random.Range(-420f, 420f)), 420f);
                }
                for (int i = _brasas.Count - 1; i >= 0; i--)
                {
                    var b = _brasas[i];
                    b.Vida -= dt;
                    if (b.Vida <= 0f)
                    {
                        Object.Destroy(b.Imagen.gameObject);
                        _brasas.RemoveAt(i);
                        continue;
                    }
                    b.Velocidad += Vector2.down * (900f * dt);
                    b.Lugar += b.Velocidad * dt;
                    b.Imagen.rectTransform.anchoredPosition = b.Lugar;
                    b.Imagen.rectTransform.localRotation = Quaternion.Euler(0f, 0f, b.Vida * 500f);
                    b.Imagen.rectTransform.localScale = Vector3.one * Mathf.Clamp01(b.Vida / b.Total * 1.6f);
                    _brasas[i] = b;
                }
            }

            // ---------- Piezas ----------

            private static void Ubicar(Mitad m, float abierta, float chef)
            {
                m.Rect.anchoredPosition = new Vector2(m.Signo * (1080f + abierta), 0f);
                m.Chef.Rect.anchoredPosition = new Vector2(m.Signo * (ChefX + chef + abierta), ChefY);
                m.Halo.rectTransform.anchoredPosition = new Vector2(m.Signo * (ChefX + abierta), 60f);
                m.Nombre.anchoredPosition = new Vector2(m.Signo * (560f + chef * 1.3f + abierta), NombreY);
            }

            private Mitad CrearMitad(float signo, Color color)
            {
                var m = new Mitad { Signo = signo };
                m.Rect = Junta3UI.Imagen(signo < 0f ? "LadoIzquierdo" : "LadoDerecho", _escena, null, color, new Vector2(signo * 3000f, 0f), new Vector2(2150f, 2000f)).rectTransform;
                m.Rect.localRotation = Quaternion.Euler(0f, 0f, -10f);
                for (int i = 0; i < 16; i++)
                {
                    var tono = Color.Lerp(color, i % 3 == 0 ? Color.black : i % 3 == 1 ? Color.white : Dorado, i % 3 == 2 ? 0.22f : 0.14f);
                    m.Rayas.Add(Junta3UI.Imagen("Raya", m.Rect, null, tono, new Vector2(Random.Range(-1200f, 1200f), -680f + i * 90f), new Vector2(Random.Range(420f, 1100f), 10f + i % 4 * 14f)).rectTransform);
                }
                m.Halo = Junta3UI.Imagen("Halo", _escena, VsEfectos.Brillo, Color.Lerp(color, signo < 0 ? new Color(1f, 0.88f, 0.55f) : new Color(0.62f, 0.86f, 1f), 0.6f), new Vector2(signo * 3000f, 60f), new Vector2(1250f, 1250f));
                return m;
            }

            private void PonerChef(Mitad m, Lado lado)
            {
                for (int i = m.Estela.Length - 1; i >= 0; i--)
                {
                    var tono = Color.Lerp(m.Signo < 0f ? new Color(1f, 0.55f, 0.35f) : new Color(0.5f, 0.8f, 1f), Color.white, 0.2f);
                    tono.a = 0.42f - i * 0.09f;
                    m.Estela[i] = Junta3UI.Imagen("Estela", _escena, null, tono, Vector2.zero, new Vector2(1150f, 1150f));
                    m.Estela[i].preserveAspect = true;
                    m.Estela[i].enabled = false;
                }
                m.Chef = Junta3Chef.Crear(_escena, lado.Personaje, lado.Traje, new Vector2(-m.Signo, 0f), 1150f);
                m.Chef.Transformado = true; // aquí entran directo con el dibujo de pelea
                m.Chef.Rect.anchoredPosition = new Vector2(m.Signo * 3000f, ChefY);
                for (int i = 0; i < m.Rastro.Length; i++) m.Rastro[i] = m.Chef.Rect.anchoredPosition;
            }

            /// <summary>Franja oscura con filo dorado y el nombre en grande, inclinada como el corte de la pantalla.</summary>
            private void PonerNombre(Mitad m, string nombre)
            {
                m.Nombre = Junta3UI.Imagen("Nombre", _escena, null, new Color(0.10f, 0.04f, 0.03f, 0.88f), new Vector2(m.Signo * 3000f, NombreY), new Vector2(900f, 118f)).rectTransform;
                Junta3UI.Imagen("Filo", m.Nombre, null, Dorado, new Vector2(0f, 62f), new Vector2(900f, 7f));
                Junta3UI.Imagen("Filo", m.Nombre, null, Dorado, new Vector2(0f, -62f), new Vector2(900f, 7f));
                m.Nombre.localRotation = Quaternion.Euler(0f, 0f, 3f);
                var texto = Junta3UI.Texto("Texto", m.Nombre, nombre.ToUpperInvariant(), 70, Color.white, new Vector2(m.Signo * 30f, 0f), new Vector2(700f, 100f));
                texto.resizeTextForBestFit = true;
                texto.resizeTextMinSize = 28;
                texto.resizeTextMaxSize = 70;
                Junta3UI.Contorno(texto, 4f);
            }

            private Text Letra(string letra, Vector2 lugar)
            {
                var t = Junta3UI.Texto(letra, _escena, letra, 300, Dorado, lugar, new Vector2(500f, 460f));
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                t.verticalOverflow = VerticalWrapMode.Overflow;
                Junta3UI.Contorno(t, 9f);
                var blanco = t.gameObject.AddComponent<Outline>();
                blanco.effectColor = new Color(0.70f, 0.18f, 0.08f);
                blanco.effectDistance = new Vector2(5f, -16f);
                t.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 8f);
                return t;
            }

            private void DibujarRayo()
            {
                const int tramos = 14;
                float alto = 1240f / tramos;
                Vector2 desde = new Vector2(-620f * Inclinacion, -620f);
                for (int i = 0; i < tramos; i++)
                {
                    float y = -620f + alto * (i + 1);
                    Vector2 hasta = new Vector2(y * Inclinacion + (i == tramos - 1 ? 0f : Random.Range(-34f, 34f)), y);
                    Vector2 d = hasta - desde;
                    for (int capa = 0; capa < 2; capa++)
                    {
                        var rt = _tramos[capa * tramos + i].rectTransform;
                        rt.anchoredPosition = (desde + hasta) * 0.5f;
                        rt.sizeDelta = new Vector2(d.magnitude + 10f, capa == 0 ? 24f : 9f);
                        rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
                    }
                    desde = hasta;
                }
            }

            private void Saltar(int cuantas, Vector2 lugar, float fuerza)
            {
                for (int i = 0; i < cuantas; i++)
                {
                    float vida = Random.Range(0.4f, 1.0f), medida = Random.Range(14f, 44f);
                    Vector2 desde = lugar + new Vector2(lugar.y * Inclinacion, 0f);
                    var imagen = Junta3UI.Imagen("Brasa", _escena, VsEfectos.Chispa, Color.Lerp(Color.white, new Color(1f, 0.62f, 0.2f), Random.value), desde, Vector2.one * medida);
                    _brasas.Add(new Brasa { Imagen = imagen, Lugar = desde, Velocidad = Random.insideUnitCircle * fuerza + Vector2.up * (fuerza * 0.35f), Vida = vida, Total = vida });
                }
            }
        }
    }
}
