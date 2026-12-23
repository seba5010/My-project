#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class PhoneIconSpriteEditModeTests
    {
        [Test]
        public void ApplyIconSprite_MissingSpriteKeepsLayoutAndCanBeRestored()
        {
            MethodInfo apply = typeof(PhoneUIController).GetMethod("ApplyIconSprite",
                BindingFlags.NonPublic | BindingFlags.Static);
            Assert.That(apply, Is.Not.Null);

            var go = new GameObject("Icon", typeof(RectTransform), typeof(Image), typeof(LayoutElement));
            Sprite sprite = null;
            try
            {
                var image = go.GetComponent<Image>();
                var layout = go.GetComponent<LayoutElement>();
                layout.minWidth = 78f;

                apply.Invoke(null, new object[] { image, null });
                Assert.That(image.enabled, Is.False);
                Assert.That(layout.isActiveAndEnabled, Is.True);
                Assert.That(LayoutUtility.GetMinWidth(image.rectTransform), Is.EqualTo(78f));

                sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
                apply.Invoke(null, new object[] { image, sprite });
                Assert.That(image.enabled, Is.True);
                Assert.That(image.sprite, Is.SameAs(sprite));

                apply.Invoke(null, new object[] { image, null });
                Assert.That(image.enabled, Is.False);
                Assert.That(image.sprite, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(go);
                if (sprite != null) Object.DestroyImmediate(sprite);
            }
        }
    }
}
#endif
