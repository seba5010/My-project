using UnityEngine;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Dibujos chicos de los efectos del VS (chispa, onda, estela, rayo y casilla). Se arman una vez en memoria.</summary>
    internal static class VsEfectos
    {
        private static Sprite _anillo, _chispa, _estela, _casilla, _brillo;

        /// <summary>Onda de choque.</summary>
        public static Sprite Anillo => _anillo != null ? _anillo : _anillo = Pintar(160, 0, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            float a = Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) / 0.14f);
            return new Color(1f, 1f, 1f, a);
        });

        /// <summary>Estrella de impacto de ocho puntas, blanca al centro y dorada en las puntas.</summary>
        public static Sprite Chispa => _chispa != null ? _chispa : _chispa = Pintar(48, 0, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y), angulo = Mathf.Atan2(y, x);
            float punta = Mathf.Abs(Mathf.Cos(angulo * 4f));
            float borde = Mathf.Lerp(0.30f, Mathf.Abs(Mathf.Cos(angulo * 2f)) > 0.7f ? 1f : 0.68f, punta * punta * punta);
            if (r > borde) return Color.clear;
            float t = r / borde;
            return t < 0.45f ? Color.white : t < 0.75f ? new Color(1f, 0.93f, 0.45f) : new Color(1f, 0.58f, 0.13f);
        });

        /// <summary>Medialuna que deja un golpe rápido. Mira a la derecha.</summary>
        public static Sprite Estela => _estela != null ? _estela : _estela = Pintar(144, 0, (x, y) =>
        {
            float afuera = Mathf.Sqrt(x * x + y * y), adentro = Mathf.Sqrt((x + 0.38f) * (x + 0.38f) + y * y);
            if (afuera > 0.95f || adentro < 0.92f || x < -0.2f) return Color.clear;
            float filo = Mathf.InverseLerp(0.92f, 1.3f, adentro);
            return new Color(1f, Mathf.Lerp(0.82f, 1f, filo), Mathf.Lerp(0.45f, 0.95f, filo), Mathf.Lerp(0.25f, 1f, filo));
        });

        /// <summary>Casilla con esquinas redondeadas y canto iluminado, para estirar en 9 partes.</summary>
        public static Sprite Casilla => _casilla != null ? _casilla : _casilla = Pintar(16, 5, (x, y) =>
        {
            float dx = Mathf.Max(0f, Mathf.Abs(x) - 0.62f), dy = Mathf.Max(0f, Mathf.Abs(y) - 0.62f);
            float d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d > 0.36f) return Color.clear;
            float brillo = y > 0.8f || x < -0.8f ? 1f : y < -0.8f || x > 0.8f ? 0.70f : 0.92f;
            return new Color(brillo, brillo, brillo, 1f);
        });

        /// <summary>Resplandor redondo que se apaga hacia afuera.</summary>
        public static Sprite Brillo => _brillo != null ? _brillo : _brillo = Pintar(64, 0, (x, y) =>
        {
            float a = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
            return new Color(1f, 1f, 1f, a * a);
        }, FilterMode.Bilinear);

        private static Sprite Pintar(int lado, int borde, System.Func<float, float, Color> pixel, FilterMode filtro = FilterMode.Point)
        {
            var textura = new Texture2D(lado, lado, TextureFormat.RGBA32, false) { filterMode = filtro, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            for (int y = 0; y < lado; y++)
                for (int x = 0; x < lado; x++)
                    textura.SetPixel(x, y, pixel((x + 0.5f) / lado * 2f - 1f, (y + 0.5f) / lado * 2f - 1f));
            textura.Apply();
            var dibujo = Sprite.Create(textura, new Rect(0, 0, lado, lado), new Vector2(0.5f, 0.5f), 16f, 0, SpriteMeshType.FullRect, Vector4.one * borde);
            dibujo.hideFlags = HideFlags.DontSave;
            return dibujo;
        }
    }
}
