using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Cinemática previa a la pelea: los chefs rompen los tableros. La pelea está en Junta3UI.Combate.cs.</summary>
    public sealed partial class Junta3UI
    {
        private static readonly Color Madera = new Color(0.47f, 0.27f, 0.14f);

        // ---------- Cinemática: rompen el tablero ----------

        private struct Trozo
        {
            public RectTransform Rect;
            public Vector2 Desde, Velocidad;
            public float Giro;
        }

        private IEnumerator RomperTableros()
        {
            _aviso.text = "";
            _marca.gameObject.SetActive(false);
            var titulo = Texto("Empate", _raiz, $"¡EMPATE {_vs.RondasLocal} A {_vs.RondasRival}!", 96, Dorado, new Vector2(0f, 330f), new Vector2(1700f, 140f));
            Contorno(titulo, 5f);
            Sonido(0.7f);
            _chefYo.transform.SetAsLastSibling();
            _chefRival.transform.SetAsLastSibling();
            titulo.transform.SetAsLastSibling();

            Vector2 yo = _chefYo.Rect.anchoredPosition, otro = _chefRival.Rect.anchoredPosition;
            Vector2 atrasYo = new Vector2(-1080f, -120f), atrasOtro = new Vector2(1080f, -120f);
            Vector2 golpeYo = new Vector2(-790f, -90f), golpeOtro = new Vector2(790f, -60f);
            _chefYo.Mirar(Vector2.right);
            _chefRival.Mirar(Vector2.left);
            _chefYo.Correr();
            _chefRival.Correr();
            yield return Animar(0.45f, t =>
            {
                _chefYo.Rect.anchoredPosition = Vector2.Lerp(yo, atrasYo, t);
                _chefRival.Rect.anchoredPosition = Vector2.Lerp(otro, atrasOtro, t);
                titulo.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, t);
            });

            // Tres golpes: cada uno deja más grietas.
            Vector2 mesaYo = _mesa.anchoredPosition, mesaOtro = _mesaRival.anchoredPosition;
            for (int golpe = 0; golpe < 3; golpe++)
            {
                Vector2 salidaYo = _chefYo.Rect.anchoredPosition, salidaOtro = _chefRival.Rect.anchoredPosition;
                bool ultimo = golpe == 2;
                yield return Animar(ultimo ? 0.3f : 0.2f, t =>
                {
                    float salto = Mathf.Sin(t * Mathf.PI) * (ultimo ? 210f : 40f);
                    _chefYo.Pose(ultimo ? PosePelea.Patada : PosePelea.Puno, t);
                    _chefRival.Pose(ultimo ? PosePelea.Patada : PosePelea.Puno, t);
                    _chefYo.Rect.anchoredPosition = Vector2.Lerp(salidaYo, golpeYo, t) + Vector2.up * salto;
                    _chefRival.Rect.anchoredPosition = Vector2.Lerp(salidaOtro, golpeOtro, t) + Vector2.up * salto;
                    if (!ultimo) return;
                    if (!_chefYo.TieneHojaPelea) _chefYo.Rect.localRotation = Quaternion.Euler(0f, 0f, 35f * t);
                    if (!_chefRival.TieneHojaPelea) _chefRival.Rect.localRotation = Quaternion.Euler(0f, 0f, -35f * t);
                });
                Efecto(ultimo ? "choque" : "patada");
                if (ultimo) break;
                Grietas(_mesa, new Vector2(-_mesa.sizeDelta.x * 0.42f + golpe * 190f, 60f - golpe * 170f), 1f);
                Grietas(_mesaRival, new Vector2(_mesaRival.sizeDelta.x * 0.42f - golpe * 90f, 20f - golpe * 80f), 0.5f);
                _chefYo.Golpear();
                _chefRival.Golpear();
                yield return Animar(0.3f, t =>
                {
                    Vector2 temblor = Random.insideUnitCircle * (20f * (1f - t));
                    _mesa.anchoredPosition = mesaYo + temblor;
                    _mesaRival.anchoredPosition = mesaOtro - temblor;
                    _chefYo.Rect.anchoredPosition = golpeYo + Vector2.left * (130f * t);
                    _chefRival.Rect.anchoredPosition = golpeOtro + Vector2.right * (130f * t);
                });
            }

            _mesa.anchoredPosition = mesaYo;
            _mesaRival.anchoredPosition = mesaOtro;
            foreach (var adorno in _adornos) adorno.SetActive(false);
            var trozos = new List<Trozo>();
            Despedazar(_mesa, 1f, trozos);
            Despedazar(_mesaRival, 1f, trozos);
            Nube(_raiz, golpeYo + Vector2.right * 120f);
            Nube(_raiz, golpeOtro + Vector2.left * 120f);
            var destello = Imagen("Destello", _raiz, null, Color.white, Vector2.zero, Vector2.zero);
            Estirar(destello.rectTransform);
            const float vuelo = 1.15f;
            yield return Animar(vuelo, t =>
            {
                destello.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - t * 5f));
                float s = t * vuelo;
                foreach (var trozo in trozos)
                {
                    trozo.Rect.anchoredPosition = trozo.Desde + trozo.Velocidad * s + Vector2.down * (1500f * s * s);
                    trozo.Rect.localRotation = Quaternion.Euler(0f, 0f, trozo.Giro * s);
                }
                _chefYo.Rect.localRotation = Quaternion.Slerp(_chefYo.Rect.localRotation, Quaternion.identity, t);
                _chefRival.Rect.localRotation = Quaternion.Slerp(_chefRival.Rect.localRotation, Quaternion.identity, t);
                _chefYo.Rect.anchoredPosition = Vector2.Lerp(golpeYo, new Vector2(-520f, -200f), Mathf.Clamp01(t * 2f));
                _chefRival.Rect.anchoredPosition = Vector2.Lerp(golpeOtro, new Vector2(520f, -200f), Mathf.Clamp01(t * 2f));
            });
            _chefYo.Quieto();
            _chefRival.Quieto();
            _mesa.gameObject.SetActive(false);
            _mesaRival.gameObject.SetActive(false);
            Destroy(destello.gameObject);
            Destroy(titulo.gameObject);
        }

        /// <summary>Suelta las casillas, los platillos y el marco para que salgan volando.</summary>
        private static void Despedazar(RectTransform mesa, float fuerza, List<Trozo> trozos)
        {
            float medio = mesa.sizeDelta.x * 0.5f;
            mesa.GetComponent<Image>().enabled = false;
            for (int i = 0; i < 12; i++)
            {
                bool horizontal = i < 6;
                float a = (i % 3 - 1) * medio * 0.66f, borde = i / 3 % 2 == 0 ? medio : -medio;
                Imagen("Tabla", mesa, null, i % 2 == 0 ? Madera : Madera * 0.8f + Color.black * 0.2f,
                    horizontal ? new Vector2(a, borde) : new Vector2(borde, a),
                    horizontal ? new Vector2(medio * 0.62f, 30f) : new Vector2(30f, medio * 0.62f));
            }
            foreach (Transform hijo in mesa)
            {
                if (!hijo.gameObject.activeSelf) continue;
                var rt = (RectTransform)hijo;
                Vector2 rumbo = rt.anchoredPosition / medio;
                trozos.Add(new Trozo
                {
                    Rect = rt,
                    Desde = rt.anchoredPosition,
                    Velocidad = (rumbo * Random.Range(380f, 900f) + Vector2.up * Random.Range(350f, 1000f)) * fuerza,
                    Giro = Random.Range(-540f, 540f)
                });
            }
        }

        private static void Grietas(RectTransform mesa, Vector2 punto, float escala)
        {
            for (int i = 0; i < 7; i++)
            {
                float angulo = i * 51f + Random.Range(-14f, 14f);
                Vector2 desde = punto;
                for (int tramo = 0; tramo < 3; tramo++)
                {
                    float largo = Random.Range(55f, 115f) * escala;
                    Vector2 rumbo = Quaternion.Euler(0f, 0f, angulo) * Vector2.right;
                    var linea = Imagen("Grieta", mesa, null, new Color(0.12f, 0.06f, 0.03f, 0.95f), desde + rumbo * (largo * 0.5f), new Vector2(largo + 3f, (9f - tramo * 2.5f) * Mathf.Max(0.6f, escala)));
                    linea.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angulo);
                    desde += rumbo * largo;
                    angulo += Random.Range(-38f, 38f);
                }
            }
        }

        // ---------- Golpes ----------

        private static IEnumerator Onomatopeya(RectTransform escena, Vector2 lugar, string palabra)
        {
            var texto = Texto("Golpe", escena, palabra, 88, Dorado, lugar, new Vector2(700f, 140f));
            Contorno(texto, 5f);
            texto.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-14f, 14f));
            yield return Animar(0.65f, t =>
            {
                texto.rectTransform.localScale = Vector3.one * (t < 0.2f ? Mathf.Lerp(0.3f, 1.25f, t * 5f) : Mathf.Lerp(1.25f, 1f, (t - 0.2f) * 3f));
                texto.color = new Color(Dorado.r, Dorado.g, Dorado.b, Mathf.Clamp01((1f - t) * 3f));
            });
            Destroy(texto.gameObject);
        }

        internal static void Contorno(Text texto, float grosor)
        {
            var borde = texto.gameObject.AddComponent<Outline>();
            borde.effectColor = Tinta;
            borde.effectDistance = new Vector2(grosor, -grosor);
        }

        private static IEnumerator Chispa(RectTransform mundo, Vector2 lugar, float medida, Color color)
        {
            var chispa = Imagen("Chispa", mundo, VsEfectos.Chispa, color, lugar, Vector2.one * medida);
            float giro = Random.Range(0f, 90f);
            yield return Animar(0.2f, t =>
            {
                if (chispa == null) return;
                chispa.rectTransform.localScale = Vector3.one * (t < 0.3f ? Mathf.Lerp(0.3f, 1.1f, t / 0.3f) : Mathf.Lerp(1.1f, 0.5f, (t - 0.3f) / 0.7f));
                chispa.rectTransform.localRotation = Quaternion.Euler(0f, 0f, giro + 40f * t);
                chispa.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(2f - 2f * t));
            });
            if (chispa != null) Destroy(chispa.gameObject);
        }

        /// <summary>Cara del chef en un marco con el color de su lado, para la ronda de tableros.</summary>
        private static void Retrato(RectTransform padre, int lado, string id, ScriptableObjects.CharacterOutfit traje, Vector2 lugar, float medida)
        {
            var marco = Placa("Retrato", padre, Dorado, lugar, Vector2.one * medida);
            var ventana = Imagen("Ventana", marco.rectTransform, null, lado < 0 ? RojoVs : AzulVs, Vector2.zero, Vector2.one * (medida - 18f));
            ventana.gameObject.AddComponent<RectMask2D>();
            var cara = Junta3Chef.Crear(ventana.rectTransform, id, traje, new Vector2(-lado, 0f), medida * 2.2f);
            cara.Rect.anchoredPosition = new Vector2(0f, -medida * 0.46f);
            cara.Pose(PosePelea.Guardia, 0f);
        }

        private static RectTransform Franja(RectTransform padre, int lado, Color color, float largo, float alto, float y)
        {
            var rt = Imagen("Franja", padre, null, color, Vector2.zero, new Vector2(largo, alto)).rectTransform;
            rt.pivot = new Vector2(lado < 0 ? 1f : 0f, 0.5f);
            rt.anchoredPosition = new Vector2(-lado * largo * 0.5f, y);
            return rt;
        }

        /// <summary>Nube de harina con estrellas.</summary>
        private void Nube(RectTransform escena, Vector2 lugar)
        {
            var humo = Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial");
            var estrella = Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d");
            for (int i = 0; i < 11; i++)
            {
                bool esEstrella = i % 3 == 0;
                var trozo = Imagen("Nube", escena, esEstrella ? estrella : humo, esEstrella ? Color.white : Crema, lugar, Vector2.one * (esEstrella ? 60f : Random.Range(130f, 220f)));
                if (trozo.sprite == null) { Destroy(trozo.gameObject); continue; }
                Vector2 rumbo = Quaternion.Euler(0f, 0f, i * 360f / 11f) * Vector2.right * Random.Range(90f, 190f);
                StartCoroutine(Esparcir(trozo, lugar, rumbo));
            }
        }

        private static IEnumerator Esparcir(Image trozo, Vector2 desde, Vector2 rumbo)
        {
            Color color = trozo.color;
            yield return Animar(0.55f, t =>
            {
                if (trozo == null) return;
                trozo.rectTransform.anchoredPosition = desde + rumbo * Mathf.Sqrt(t);
                trozo.color = new Color(color.r, color.g, color.b, 1f - t);
            });
            if (trozo != null) Destroy(trozo.gameObject);
        }
    }
}
