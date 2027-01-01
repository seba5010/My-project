#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.NPC;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_PUERTAS_COCINA")]
    public sealed class PuertasYCocinaCollidersEditModeTests
    {
        private readonly List<Object> tracked = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object item in tracked)
            {
                if (item != null) Object.DestroyImmediate(item);
            }

            tracked.Clear();
        }

        [Test]
        public void PuertaCiudad_RespetaElDibujoAunqueLaCalleEsteAlNorte()
        {
            var go = Track(new GameObject("Local"));
            var sprite = CreateSprite(64, 80, 16);
            Track(sprite.texture);
            Track(sprite);
            go.AddComponent<SpriteRenderer>().sprite = sprite;
            var muro = go.AddComponent<BoxCollider2D>();
            var local = go.AddComponent<VendorBuilding>();
            local.cityStreetNormal = Vector2.up;
            local.ConfigureStorefrontColliders();
            var zona = local.doorTrigger.GetComponent<BoxCollider2D>();
            Assert.IsTrue(muro.enabled && !muro.isTrigger && zona.isTrigger);
            Assert.That(zona.transform.localPosition.x, Is.EqualTo(1.1f).Within(0.01f));
            Assert.That(zona.offset.y + zona.size.y / 2, Is.Zero.Within(0.01f));
            Assert.LessOrEqual(zona.size.x, 1.2f);
        }

        [Test]
        public void KitchenLayoutPlan_PasilloCentralQuedaLibre()
        {
            for (int x = 8; x <= 23; x++)
            {
                for (int y = 2; y <= 4; y++)
                {
                    Vector2Int cell = new Vector2Int(x, y);
                    bool ocupado = false;
                    for (int i = 0; i < KitchenLayoutPlan.Slots.Length; i++)
                    {
                        if (KitchenLayoutPlan.Slots[i].position == cell)
                        {
                            ocupado = true;
                            break;
                        }
                    }

                    Assert.IsFalse(ocupado, $"El pasillo central debe quedar libre, pero hay un módulo en {cell}.");
                }
            }

            bool accesoLibre = true;
            for (int i = 0; i < KitchenLayoutPlan.Slots.Length; i++)
            {
                if (KitchenLayoutPlan.Slots[i].position == new Vector2Int(13, 5))
                {
                    accesoLibre = false;
                    break;
                }
            }

            Assert.IsTrue(accesoLibre, "El acceso de entrada (13,5) debe quedar libre.");
            Assert.That(KitchenLayoutPlan.AisleProbe, Is.EqualTo(new Vector2Int(12, 3)));
        }

        private T Track<T>(T item) where T : Object
        {
            tracked.Add(item);
            return item;
        }

        private static Sprite CreateSprite(int width, int height, float pixelsPerUnit)
        {
            var texture = new Texture2D(width, height);
            texture.name = "TestTexture";
            return Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
    }
}
#endif
