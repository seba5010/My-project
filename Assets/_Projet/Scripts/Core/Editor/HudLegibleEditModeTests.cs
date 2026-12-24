using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>La letra del HUD debe leerse sobre su botón (reporte del dueño: "menús sin letras").</summary>
    public class HudLegibleEditModeTests
    {
        [TestCase("UI/Buttons/ui_button_secondary_9slice")]
        [TestCase("UI/Buttons/ui_button_danger_9slice")]
        [TestCase("UI/Buttons/ui_button_success_9slice")]
        [TestCase("UI/Buttons/ui_button_primary_9slice")]
        public void TextOn_ContrastsWithButtonSprite(string resource)
        {
            Sprite sprite = Resources.Load<Sprite>(resource);
            Assert.IsNotNull(sprite, resource);
            float contrast = Contrast(UIDesignTheme.TextOn(sprite), AverageCenter(sprite));
            Assert.GreaterOrEqual(contrast, 3f, $"{resource}: contraste {contrast:0.0} insuficiente.");
        }

        [Test]
        public void CozyFont_IsRealBoldNotVariableLight()
        {
            // La fuente variable se dibujaba en su peso Light: hilos casi invisibles.
            byte[] data = System.IO.File.ReadAllBytes("Assets/_Projet/Resources/Fonts/Fredoka-Bold.ttf");
            var tables = new List<string>();
            int count = (data[4] << 8) | data[5];
            for (int i = 0; i < count; i++)
                tables.Add(System.Text.Encoding.ASCII.GetString(data, 12 + i * 16, 4));
            CollectionAssert.DoesNotContain(tables, "fvar", "Fredoka-Bold debe ser estática en negrita.");
        }

        private static Color AverageCenter(Sprite sprite)
        {
            var copy = new Texture2D(2, 2);
            copy.LoadImage(System.IO.File.ReadAllBytes(UnityEditor.AssetDatabase.GetAssetPath(sprite)));
            Color sum = Color.clear;
            int n = 0;
            for (int x = copy.width / 4; x < copy.width * 3 / 4; x++)
            for (int y = copy.height / 4; y < copy.height * 3 / 4; y++)
            {
                sum += copy.GetPixel(x, y);
                n++;
            }
            Object.DestroyImmediate(copy);
            return sum / n;
        }

        private static float Contrast(Color a, Color b)
        {
            float la = Luminance(a) + 0.05f, lb = Luminance(b) + 0.05f;
            return Mathf.Max(la, lb) / Mathf.Min(la, lb);
        }

        private static float Luminance(Color c)
        {
            Color l = c.linear;
            return 0.2126f * l.r + 0.7152f * l.g + 0.0722f * l.b;
        }
    }
}
