using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("R27")]
    public class R27CookStationMobileSkinEditModeTests
    {
        private GameObject _root;

        [SetUp]
        public void SetUp()
        {
            _root = new GameObject("R27_MobileSkin_Test");
        }

        [TearDown]
        public void TearDown()
        {
            if (_root != null) Object.DestroyImmediate(_root);
        }

        private static Image InvokeMobileSkin(RectTransform rect, Sprite sprite, bool hit)
        {
            var method = typeof(CookStationUI).GetMethod(
                "MobileSkin",
                BindingFlags.Static | BindingFlags.NonPublic,
                null,
                new[] { typeof(RectTransform), typeof(Sprite), typeof(bool) },
                null);

            Assert.IsNotNull(method, "CookStationUI.MobileSkin(RectTransform, Sprite, bool) no existe o cambió su firma.");
            return (Image)method.Invoke(null, new object[] { rect, sprite, hit });
        }

        [Test]
        public void MobileSkin_NullSprite_DisablesImage_NoWhitePlaceholder()
        {
            var go = new GameObject("NullSprite", typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            var rect = go.GetComponent<RectTransform>();

            var image = InvokeMobileSkin(rect, null, true);

            Assert.IsNotNull(image, "MobileSkin debe devolver una Image.");
            Assert.IsNull(image.sprite, "El sprite debe ser null.");
            Assert.IsFalse(image.enabled, "R27: Image.enabled debe ser false cuando sprite es null para evitar cuadro blanco.");
            Assert.IsTrue(image.raycastTarget, "Debe respetar el parámetro hit (true).");
        }

        [Test]
        public void MobileSkin_WithSprite_EnablesImage()
        {
            var go = new GameObject("WithSprite", typeof(RectTransform));
            go.transform.SetParent(_root.transform, false);
            var rect = go.GetComponent<RectTransform>();

            var tex = new Texture2D(2, 2);
            var sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 16f);

            try
            {
                var image = InvokeMobileSkin(rect, sprite, false);

                Assert.IsNotNull(image);
                Assert.AreSame(sprite, image.sprite);
                Assert.IsTrue(image.enabled, "Image.enabled debe ser true cuando hay sprite válido.");
                Assert.IsFalse(image.raycastTarget, "Debe respetar el parámetro hit (false).");
            }
            finally
            {
                Object.DestroyImmediate(sprite);
                Object.DestroyImmediate(tex);
            }
        }
    }
}
