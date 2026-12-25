using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.Tests
{
    /// <summary>Un personaje quieto no puede dar pasos: las piernas no cambian entre los cuadros de Idle_*.</summary>
    public class PersonajeQuietoEditModeTests
    {
        private const string Folder = "Assets/_Projet/Art/Animations/Characters";
        private const int LegHeight = 40;
        private const float MaxChanged = 0.12f;

        [Test]
        public void Idle_NoMueveLasPiernas()
        {
            var sheets = new Dictionary<string, Color32[]>();
            var widths = new Dictionary<string, int>();
            var bad = new List<string>();
            int clips = 0;

            foreach (string guid in AssetDatabase.FindAssets("Idle_ t:AnimationClip", new[] { Folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                {
                    ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                    if (keys.Length == 0) continue;
                    clips++;
                    var first = keys[0].value as Sprite;
                    Assert.IsNotNull(first, path + " sin sprite");
                    for (int i = 1; i < keys.Length; i++)
                    {
                        var sprite = keys[i].value as Sprite;
                        Assert.IsNotNull(sprite, path + " sin sprite");
                        if (sprite == first) continue;
                        if (LegsChanged(first, sprite, sheets, widths) > MaxChanged) { bad.Add(path); break; }
                    }
                }
            }

            Assert.Greater(clips, 400, "No se encontraron las animaciones de reposo");
            Assert.IsEmpty(bad, "Animaciones de reposo con pasos:\n" + string.Join("\n", bad));
        }

        private static float LegsChanged(Sprite a, Sprite b, Dictionary<string, Color32[]> sheets, Dictionary<string, int> widths)
        {
            Color32[] pa = Load(a, sheets, widths, out int wa);
            Color32[] pb = Load(b, sheets, widths, out int wb);
            int used = 0, changed = 0;
            for (int y = 0; y < LegHeight; y++)
            for (int x = 0; x < (int)a.rect.width; x++)
            {
                Color32 ca = pa[((int)a.rect.y + y) * wa + (int)a.rect.x + x];
                Color32 cb = pb[((int)b.rect.y + y) * wb + (int)b.rect.x + x];
                if (ca.a <= 40 && cb.a <= 40) continue;
                used++;
                if (Mathf.Abs(ca.r - cb.r) > 40 || Mathf.Abs(ca.g - cb.g) > 40 || Mathf.Abs(ca.b - cb.b) > 40 || Mathf.Abs(ca.a - cb.a) > 40) changed++;
            }
            return used == 0 ? 0f : (float)changed / used;
        }

        private static Color32[] Load(Sprite sprite, Dictionary<string, Color32[]> sheets, Dictionary<string, int> widths, out int width)
        {
            string path = AssetDatabase.GetAssetPath(sprite.texture);
            if (!sheets.TryGetValue(path, out Color32[] pixels))
            {
                var texture = new Texture2D(2, 2);
                texture.LoadImage(File.ReadAllBytes(path));
                pixels = texture.GetPixels32();
                sheets[path] = pixels;
                widths[path] = texture.width;
                Object.DestroyImmediate(texture);
            }
            width = widths[path];
            return pixels;
        }
    }
}
