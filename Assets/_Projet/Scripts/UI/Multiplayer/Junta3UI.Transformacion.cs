using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Cada chef se deshace en cuadros grandes, le cae un rayo y de esos cuadros sale en modo pelea. Tapa el paso de los dibujos del juego a los de pelea,
    /// y pasa una sola vez por partida. Dura lo mismo en los dos equipos, tengan o no hoja de pelea sus chefs.
    /// </summary>
    public sealed partial class Junta3UI
    {
        // Cuadros a lo ancho: primero cada vez más grandes y, después del rayo, cada vez más finos. 0 es el dibujo completo.
        private static readonly int[] SeDeshace = { 0, 72, 52, 40, 30, 23, 18, 14, 11 };
        private static readonly int[] SeArma = { 10, 10, 12, 15, 19, 24, 31, 41, 56, 80, 120, 0 };

        private static int PasoDe(int[] pasos, float t) => pasos[Mathf.Clamp((int)(t * pasos.Length), 0, pasos.Length - 1)];

        /// <param name="fondo">Lo primero que debe quedar delante de la oscuridad.</param>
        private IEnumerator Transformar(RectTransform capa, Transform fondo, Junta3Chef izquierdo, Junta3Chef derecho, float alto)
        {
            var noche = Imagen("Tormenta", capa, null, Color.clear, Vector2.zero, new Vector2(5200f, 3200f));
            noche.transform.SetSiblingIndex(fondo.GetSiblingIndex());
            Vector2 centro = capa.anchoredPosition, a = izquierdo.Rect.anchoredPosition, b = derecho.Rect.anchoredPosition;
            var oscuro = new Color(0.03f, 0.02f, 0.10f, 0.78f);

            // Juntan fuerza: tiritan y les salen chispas.
            Efecto("carga", 0.8f);
            StartCoroutine(Chispear(capa, izquierdo, "rojo", alto));
            StartCoroutine(Chispear(capa, derecho, "azul", alto));
            yield return Animar(0.85f, t =>
            {
                noche.color = Color.Lerp(Color.clear, oscuro, t * 3f);
                izquierdo.Rect.anchoredPosition = a + Random.insideUnitCircle * (9f * t);
                derecho.Rect.anchoredPosition = b + Random.insideUnitCircle * (9f * t);
                float latido = 0.12f * t * Mathf.Abs(Mathf.Sin(t * 19f));
                izquierdo.Blanquear(latido);
                derecho.Blanquear(latido);
                izquierdo.Pixelar(PasoDe(SeDeshace, t));
                derecho.Pixelar(PasoDe(SeDeshace, t));
            });
            izquierdo.Rect.anchoredPosition = a;
            derecho.Rect.anchoredPosition = b;

            StartCoroutine(CaeRayo(capa, fondo, izquierdo, "rojo", new Color(1f, 0.86f, 0.70f), alto));
            yield return Animar(0.5f, t => capa.anchoredPosition = centro + Random.insideUnitCircle * (26f * (1f - t)));
            StartCoroutine(CaeRayo(capa, fondo, derecho, "azul", new Color(0.78f, 0.90f, 1f), alto, 0.4f));
            yield return Animar(1.05f, t =>
            {
                capa.anchoredPosition = centro + Random.insideUnitCircle * (30f * Mathf.Clamp01(1f - t * 1.6f));
                noche.color = Color.Lerp(oscuro, Color.clear, t * 1.5f - 0.5f);
            });
            capa.anchoredPosition = centro;
            Destroy(noche.gameObject);
        }

        private IEnumerator CaeRayo(RectTransform capa, Transform fondo, Junta3Chef chef, string color, Color luz, float alto, float fuerza = 0.85f)
        {
            Vector2 cuerpo = chef.Rect.anchoredPosition, pie = cuerpo + Vector2.down * (alto * 0.5f);
            Efecto("rayo");
            _arena?.SubirEuforia(1.4f);
            chef.Blanquear(1f);
            chef.Transformado = true; // el cambio de dibujo queda debajo del destello
            StartCoroutine(ArenaPelea.Grieta(capa, fondo, pie));
            StartCoroutine(ArenaPelea.Polvo(capa, pie + Vector2.right * 120f, 320f, 1f));
            StartCoroutine(ArenaPelea.Polvo(capa, pie + Vector2.left * 120f, 320f, -1f));
            StartCoroutine(Onda(capa, cuerpo, 620f));
            BilletePapel.Soplar(pie.x, 420f, 1f);

            var cuadros = VsPiezas.Tira("fx_rayo_" + color, 160);
            Image rayo = null;
            if (cuadros.Length > 0)
            {
                rayo = Imagen("Rayo", capa, cuadros[0], Color.white, pie + Vector2.down * 14f, new Vector2(500f, 1000f));
                rayo.rectTransform.pivot = new Vector2(0.5f, 0f);
            }
            var destello = Imagen("Destello", capa, null, Color.clear, Vector2.zero, new Vector2(5200f, 3200f));
            yield return Animar(1f, t =>
            {
                if (chef == null || destello == null) return;
                if (rayo != null)
                {
                    int cual = (int)(t * 1.9f * cuadros.Length);
                    rayo.enabled = cual < cuadros.Length;
                    if (rayo.enabled) rayo.sprite = cuadros[cual];
                }
                destello.color = new Color(luz.r, luz.g, luz.b, fuerza * Mathf.Clamp01(1f - Mathf.Abs(t - 0.10f) * (t < 0.10f ? 6f : 5f)));
                chef.Blanquear(Mathf.Clamp01(1.4f - t * 4.5f));
                chef.Pixelar(PasoDe(SeArma, t));
            });
            if (chef != null)
            {
                chef.Blanquear(0f);
                chef.Pixelar(0);
            }
            if (rayo != null) Destroy(rayo.gameObject);
            if (destello != null) Destroy(destello.gameObject);
        }

        /// <summary>Electricidad que rodea al chef mientras se carga y un rato después del rayo.</summary>
        private static IEnumerator Chispear(RectTransform capa, Junta3Chef chef, string color, float alto)
        {
            var cuadros = VsPiezas.Tira("fx_chispas_" + color, 128);
            if (cuadros.Length == 0) yield break;
            var chispas = Imagen("Chispas", capa, cuadros[0], Color.white, chef.Rect.anchoredPosition, new Vector2(alto * 0.92f, alto * 1.15f));
            const float dura = 3.2f;
            yield return Animar(dura, t =>
            {
                if (chispas == null || chef == null) return;
                chispas.sprite = cuadros[(int)(Time.unscaledTime * 18f) % cuadros.Length];
                chispas.rectTransform.anchoredPosition = chef.Rect.anchoredPosition;
                chispas.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 5f) * Mathf.Clamp01((1f - t) * 4f));
            });
            if (chispas != null) Destroy(chispas.gameObject);
        }
    }
}
