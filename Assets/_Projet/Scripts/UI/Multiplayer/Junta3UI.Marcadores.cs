using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Marcadores de la pelea. La barra de vida es una sartén: la cara del chef va adentro y el mango es la vida.
    /// Al medio, el reloj de cocina con el tiempo que queda.
    /// </summary>
    public sealed partial class Junta3UI
    {
        private const float EscalaBarra = 1.65f; // deja libre la esquina del botón de pausa y el borde curvo de los celulares
        private const float AnchoBarra = 470f, AltoBarra = 100f;
        internal static readonly Color RojoVs = new Color(0.78f, 0.20f, 0.14f);
        internal static readonly Color AzulVs = new Color(0.18f, 0.40f, 0.70f);
        private static readonly Color VidaLlena = new Color(0.36f, 0.86f, 0.30f), VidaMedia = new Color(1f, 0.80f, 0.16f), VidaBaja = new Color(0.95f, 0.20f, 0.13f);
        private static readonly Color GuardiaLlena = new Color(0.36f, 0.76f, 1f);

        internal sealed class Barra
        {
            public RectTransform Raiz;
            public Vector2 Lugar;
            public Image Relleno, Perdida, Guardia, Fondo;
            public Junta3Chef Cara;
            public Color Lado;
            public float Mostrada = 1f, Temblor;
        }

        private sealed class RelojPelea
        {
            public RectTransform Raiz;
            public Image Tiempo;
            public Text Numero;
        }

        internal sealed class CartelCombo
        {
            public GameObject Raiz;
            public Image Fuego;
            public Text Numero, Frase;
        }

        internal sealed class Anuncio
        {
            public RectTransform Banda;
            public Text Texto;
        }

        private static Barra CrearBarra(RectTransform hud, int lado, string nombre, string id, CharacterOutfit traje)
        {
            var b = new Barra { Lugar = new Vector2(lado * 455f, 446f), Lado = lado < 0 ? RojoVs : AzulVs };
            b.Raiz = Vacio("Barra", hud);
            b.Raiz.anchorMin = b.Raiz.anchorMax = new Vector2(0.5f, 0.5f);
            b.Raiz.sizeDelta = new Vector2(AnchoBarra, AltoBarra) * EscalaBarra;
            b.Raiz.anchoredPosition = b.Lugar;

            // El dibujo mira a la izquierda; el del rival es su espejo. Así las dos se vacían hacia el reloj.
            var sarten = Vacio("Sarten", b.Raiz);
            sarten.localScale = new Vector3(lado < 0 ? 1f : -1f, 1f, 1f);
            Pieza(sarten, "barra_marco", 0f, 0f, AnchoBarra, AltoBarra);
            b.Perdida = Llenar(Pieza(sarten, "barra_relleno", 98f, 23f, 354f, 28f), new Color(1f, 0.95f, 0.80f));
            b.Relleno = Llenar(Pieza(sarten, "barra_relleno", 98f, 23f, 354f, 28f), VidaLlena);
            b.Guardia = Llenar(Pieza(sarten, "barra_guardia", 257f, 64f, 196f, 6f), GuardiaLlena);
            Pieza(sarten, "barra_vidrio", 0f, 0f, AnchoBarra, AltoBarra);

            Vector2 centro = new Vector2(lado * (AnchoBarra * 0.5f - 52f) * EscalaBarra, 0f);
            b.Fondo = Imagen("Fondo", b.Raiz, VsPiezas.Una("cara_fondo"), b.Lado, centro, Vector2.one * 100f * EscalaBarra);
            b.Fondo.gameObject.AddComponent<Mask>();
            b.Cara = Junta3Chef.Crear(b.Fondo.rectTransform, id, traje, new Vector2(-lado, 0f), 266f);
            b.Cara.Rect.anchoredPosition = new Vector2(0f, -53f);
            b.Cara.Pose(PosePelea.Guardia, 0f);
            Imagen("Aro", b.Raiz, VsPiezas.Una("cara_aro"), Color.white, centro, Vector2.one * 100f * EscalaBarra);

            var rotulo = Texto("Nombre", b.Raiz, nombre, 30, Color.white, new Vector2(lado * 100f, -25f), new Vector2(260f, 44f));
            rotulo.alignment = lado < 0 ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
            Contorno(rotulo, 3f);
            return b;
        }

        /// <summary>Pone una pieza dentro de la barra según su lugar en el dibujo original, contado desde arriba a la izquierda.</summary>
        private static Image Pieza(RectTransform barra, string nombre, float x, float y, float ancho, float alto) =>
            Imagen(nombre, barra, VsPiezas.Una(nombre), Color.white,
                new Vector2(x + ancho * 0.5f - AnchoBarra * 0.5f, AltoBarra * 0.5f - y - alto * 0.5f) * EscalaBarra, new Vector2(ancho, alto) * EscalaBarra);

        private static Image Llenar(Image imagen, Color color)
        {
            imagen.color = color;
            imagen.type = Image.Type.Filled;
            imagen.fillMethod = Image.FillMethod.Horizontal;
            imagen.fillOrigin = (int)Image.OriginHorizontal.Right;
            return imagen;
        }

        internal static void PintarBarra(Luchador l, float dt)
        {
            var b = l.Vida;
            if (b == null) return;
            float vida = Mathf.Clamp01(l.Reglas.Vida / (float)Peleador.VidaMaxima), guardia = Mathf.Clamp01(l.Reglas.Guardia / Peleador.GuardiaMaxima);
            // Lo perdido queda en claro mientras dura el combo y después se escurre.
            bool enCombo = l.Rojo > 0f || l.Reglas.Estado == EstadoPelea.Golpeado;
            b.Mostrada = Mathf.Max(vida, enCombo ? b.Mostrada : Mathf.MoveTowards(b.Mostrada, vida, dt * 0.55f));
            b.Relleno.fillAmount = vida;
            b.Perdida.fillAmount = b.Mostrada;
            b.Guardia.fillAmount = guardia;
            b.Guardia.color = guardia < 0.3f ? Color.Lerp(VidaBaja, GuardiaLlena, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 16f)) : GuardiaLlena;

            var color = vida > 0.5f ? Color.Lerp(VidaMedia, VidaLlena, (vida - 0.5f) * 2f) : Color.Lerp(VidaBaja, VidaMedia, vida * 2f);
            if (vida < 0.25f) color = Color.Lerp(color, Color.white, 0.4f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 12f)));
            b.Relleno.color = Color.Lerp(color, Color.white, Mathf.Clamp01(l.Rojo / 0.22f) * 0.7f);

            b.Temblor = Mathf.Max(0f, b.Temblor - dt * 3.2f);
            b.Raiz.anchoredPosition = b.Lugar + Random.insideUnitCircle * (b.Temblor * b.Temblor * 22f);
            float dolor = Mathf.Max(b.Temblor, vida <= 0f ? 0.7f : 0f);
            b.Fondo.color = Color.Lerp(b.Lado, new Color(1f, 0.55f, 0.15f), dolor);
            b.Cara.Imagen.color = Color.Lerp(Color.white, new Color(1f, 0.50f, 0.42f), dolor);
            b.Cara.Rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 55f) * 9f * b.Temblor);
            b.Cara.Rect.anchoredPosition = new Vector2(0f, -53f - 10f * dolor);
        }

        private static RelojPelea CrearReloj(RectTransform hud, string rotulo)
        {
            var r = new RelojPelea { Raiz = Vacio("Reloj", hud) };
            r.Raiz.anchorMin = r.Raiz.anchorMax = new Vector2(0.5f, 0.5f);
            r.Raiz.sizeDelta = Vector2.one * 187f;
            r.Raiz.anchoredPosition = new Vector2(0f, 442f);
            Imagen("Caja", r.Raiz, VsPiezas.Una("reloj"), Color.white, Vector2.zero, Vector2.one * 187f);
            r.Tiempo = Imagen("Tiempo", r.Raiz, VsPiezas.Una("reloj_tiempo"), Color.white, new Vector2(0f, -7f), Vector2.one * 122f);
            r.Tiempo.type = Image.Type.Filled;
            r.Tiempo.fillMethod = Image.FillMethod.Radial360;
            r.Tiempo.fillOrigin = (int)Image.Origin360.Top;
            r.Numero = Texto("Numero", r.Raiz, "60", 62, Tinta, new Vector2(0f, -7f), new Vector2(140f, 90f));
            Contorno(Texto("Ronda", hud, rotulo, 26, Dorado, new Vector2(0f, 330f), new Vector2(460f, 40f)), 3f);
            return r;
        }

        private static void PintarReloj(RelojPelea r, float quedan)
        {
            bool apuro = quedan <= SegundosSuspenso;
            r.Numero.text = Mathf.CeilToInt(quedan).ToString();
            r.Numero.color = apuro ? Granate : Tinta;
            r.Tiempo.fillAmount = quedan / PeleaLogica.Segundos;
            r.Tiempo.color = apuro ? new Color(0.95f, 0.30f, 0.18f, 0.75f) : new Color(1f, 0.70f, 0.24f, 0.55f);
            // En los últimos segundos late y se sacude como despertador.
            float latido = apuro && quedan > 0f ? 1f - Mathf.Repeat(quedan, 1f) : 1f;
            r.Raiz.localScale = Vector3.one * (1f + 0.14f * (1f - Mathf.Clamp01(latido * 4f)));
            r.Raiz.localRotation = Quaternion.Euler(0f, 0f, apuro && quedan > 0f && quedan <= 5f ? Mathf.Sin(Time.unscaledTime * 40f) * 4f : 0f);
        }

        internal static CartelCombo CrearCombo(RectTransform hud, int lado)
        {
            var raiz = Vacio("Combo", hud);
            raiz.anchorMin = raiz.anchorMax = new Vector2(0.5f, 0.5f);
            raiz.sizeDelta = new Vector2(560f, 220f);
            raiz.anchoredPosition = new Vector2(lado * 640f, 200f);
            raiz.localRotation = Quaternion.Euler(0f, 0f, lado < 0 ? 5f : -5f);
            var c = new CartelCombo { Raiz = raiz.gameObject, Fuego = Imagen("Fuego", raiz, VsPiezas.Una("cartel_combo"), Color.white, Vector2.zero, new Vector2(560f, 220f)) };
            c.Numero = Texto("Numero", raiz, "", 72, Color.white, new Vector2(0f, -30f), new Vector2(520f, 96f));
            Contorno(c.Numero, 5f);
            c.Frase = Texto("Frase", raiz, "", 40, Dorado, new Vector2(0f, -112f), new Vector2(620f, 60f));
            Contorno(c.Frase, 4f);
            c.Raiz.SetActive(false);
            return c;
        }

        internal static void PintarCombo(CartelCombo c, Luchador l)
        {
            if (c == null) return;
            float hace = Time.unscaledTime - l.UltimoGolpe;
            int golpes = l.Reglas.Combo;
            bool ver = golpes > 1 && hace < 1.3f;
            if (c.Raiz.activeSelf != ver) c.Raiz.SetActive(ver);
            if (!ver) return;
            c.Numero.text = golpes + " GOLPES";
            c.Frase.text = golpes >= 6 ? "¡QUÉ SAZÓN!" : golpes >= 5 ? "¡COMBO COMPLETO!" : golpes >= 3 ? "¡BUENA!" : "";
            float fuera = Mathf.InverseLerp(1.05f, 1.3f, hace);
            c.Fuego.color = new Color(1f, 1f, 1f, golpes >= 3 ? 1f - fuera : 0.55f * (1f - fuera));
            c.Raiz.transform.localScale = new Vector3(1f, 1f - 0.8f * fuera, 1f) * (Mathf.Min(1.25f, 0.82f + golpes * 0.07f) + 0.5f * Mathf.Clamp01(1f - hace * 7f));
        }

        internal static Anuncio CrearAnuncio(RectTransform hud)
        {
            var a = new Anuncio { Banda = Imagen("BandaAnuncio", hud, VsPiezas.Una("cartel_anuncio"), Color.white, new Vector2(0f, 232f), new Vector2(1500f, 250f)).rectTransform };
            a.Texto = Texto("Anuncio", hud, "", 112, Dorado, new Vector2(0f, 232f), new Vector2(1800f, 200f));
            Contorno(a.Texto, 7f);
            a.Banda.gameObject.SetActive(false);
            return a;
        }

        internal static IEnumerator Anunciar(Anuncio a, string palabra, float segundos)
        {
            a.Texto.text = palabra;
            a.Banda.gameObject.SetActive(true);
            yield return Animar(0.16f, t =>
            {
                if (a.Texto == null) return;
                a.Banda.localScale = new Vector3(Mathf.Lerp(0.2f, 1f, t), Mathf.Lerp(0.05f, 1f, t * t), 1f);
                a.Texto.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.6f, 1f, t * t);
            });
            yield return new WaitForSecondsRealtime(segundos);
            // Si entretanto salió otro anuncio, ese se encarga de cerrar la banda.
            if (a.Texto == null || a.Texto.text != palabra) yield break;
            a.Texto.text = "";
            yield return Animar(0.12f, t => { if (a.Banda != null && a.Texto.text == "") a.Banda.localScale = new Vector3(1f, 1f - t, 1f); });
            if (a.Banda != null && a.Texto.text == "") a.Banda.gameObject.SetActive(false);
        }
    }
}
