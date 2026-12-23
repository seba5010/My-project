#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.EditorTools;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Tests.Editor
{
    /// <summary>
    /// FIX_P39: el escurreplatos (Prop_DishRack) debe apoyarse en el plano frontal de la
    /// cubierta del meson de la pared sur (fila y=1). El socket local del mueble base, al
    /// estar escalado, lo dejaba flotando sobre el corredor central y=2..4.
    /// </summary>
    [TestFixture]
    [Category("VDC_COCINA_CONTINUA")]
    public sealed class DishRackSeatingEditModeTests
    {
        private const float GridOriginX = -16f;
        private const float GridOriginY = -12f;

        private readonly List<UnityEngine.Object> _createdAssets = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            KitchenRunContinuity.Clear();
            for (int i = _createdAssets.Count - 1; i >= 0; i--)
            {
                if (_createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(_createdAssets[i]);
            }
            _createdAssets.Clear();
        }

        [Test]
        public void DishRack_OnSouthWall_SeatsOnCounterSurface_AndDoesNotInvadeCorridorRows()
        {
            FurnitureSO moduleData = Resources.Load<FurnitureSO>("Furniture/counter_delivery");
            Assert.IsNotNull(moduleData, "Debe existir Furniture/counter_delivery.");

            var moduleGo = new GameObject("DishCounter_Module", typeof(SpriteRenderer), typeof(BoxCollider2D));
            var host = new GameObject("Prop_DishCounterBase");
            var socket = new GameObject("Socket_escurridor");
            var rack = new GameObject("Prop_DishRack");
            try
            {
                var module = moduleGo.AddComponent<GridObject>();
                module.furnitureData = moduleData;
                module.gridPosition = new Vector2Int(19, 1);
                Vector2Int dims = KitchenModuleRules.Dimensions(moduleData);
                moduleGo.transform.position = new Vector3(
                    GridOriginX + 19 + dims.x * 0.5f,
                    GridOriginY + 1 + dims.y * 0.5f, 0f);

                // Mueble base canonico de (19,1): misma posicion y escala que en 02_Restaurant.
                host.transform.position = new Vector3(3.5f, -10.2525f, 0f);
                host.transform.localScale = Vector3.one;
                socket.transform.SetParent(host.transform, false);
                socket.transform.localPosition = new Vector3(0f, 0.31111082f, 0f);

                var hostSr = host.AddComponent<SpriteRenderer>();
                hostSr.sprite = CreateTestSprite(32, 32, 16f, new Vector2(0.5f, 0.5f));
                hostSr.sortingOrder = 2;

                var rackSr = rack.AddComponent<SpriteRenderer>();
                rackSr.sprite = CreateTestSprite(16, 16, 16f, new Vector2(0.5f, 0f));
                rackSr.sortingOrder = 5;

                Assert.IsTrue(KitchenRunContinuity.InstallForModules(new[] { module }),
                    "La fila sur debe generar la franja de meson continuo.");
                Assert.IsTrue(KitchenRunContinuity.TryGetCounterSurface(host.transform.position, out float surface),
                    "La base del escurridor debe estar sobre una fila de meson continuo.");

                // Antes del arreglo, el socket escalado del mueble base caia en el corredor y=2.
                float socketPlane = host.transform.position.y +
                    socket.transform.localPosition.y * Mathf.Abs(host.transform.lossyScale.y);
                Assert.That(Mathf.FloorToInt(socketPlane - GridOriginY), Is.EqualTo(2),
                    "El socket escalado del mueble base no es un plano valido: cae en el corredor y=2.");

                float seatY = RestaurantSceneSetupEditor.SeatCountertopProp(rack, host, "Socket_escurridor", 0.28f);

                Assert.That(seatY, Is.EqualTo(surface).Within(0.001f),
                    "La base del escurridor debe quedar en el plano de la cubierta sur.");
                Assert.That(rack.transform.position.y, Is.EqualTo(surface).Within(0.001f));
                Assert.That(seatY, Is.LessThan(hostSr.bounds.max.y),
                    "El escurridor no debe flotar por encima del borde visible del mueble.");
                Assert.That(seatY, Is.GreaterThan(hostSr.bounds.min.y),
                    "El escurridor debe quedar dentro del rango vertical del mueble.");

                Assert.That(Mathf.FloorToInt(seatY - GridOriginY), Is.EqualTo(1),
                    "La base debe quedar en la fila y=1 (pared sur).");
                for (int row = 2; row <= 4; row++)
                {
                    float rowBottom = GridOriginY + row;
                    Assert.That(seatY, Is.LessThan(rowBottom),
                        $"La base del escurridor invade la fila y={row} (worldY desde {rowBottom:0.00}).");
                }

                KitchenSurfaceAnchor anchor = rack.GetComponent<KitchenSurfaceAnchor>();
                Assert.IsNotNull(anchor);
                Assert.AreSame(host.transform, anchor.host);
                Assert.That(anchor.topMargin, Is.EqualTo(hostSr.bounds.max.y - seatY).Within(0.001f),
                    "El margen debe reproducir el plano de cubierta al re-snappear en tiempo de ejecucion.");
            }
            finally
            {
                Object.DestroyImmediate(rack);
                Object.DestroyImmediate(socket);
                Object.DestroyImmediate(host);
                Object.DestroyImmediate(moduleGo);
            }
        }

        [Test]
        public void DishRack_WithoutKitchenRun_KeepsDeclaredSocketPlane()
        {
            var host = new GameObject("DishBase_NoRun");
            var rack = new GameObject("DishRack_NoRun");
            try
            {
                host.transform.position = new Vector3(3.5f, -10.5f, 0f);
                var hostSr = host.AddComponent<SpriteRenderer>();
                hostSr.sprite = CreateTestSprite(32, 32, 16f, new Vector2(0.5f, 0.5f));

                var rackSr = rack.AddComponent<SpriteRenderer>();
                rackSr.sprite = CreateTestSprite(16, 16, 16f, new Vector2(0.5f, 0f));

                KitchenRunContinuity.Clear();
                float seatY = RestaurantSceneSetupEditor.SeatCountertopProp(rack, host, "Socket_escurridor", 0.28f);

                Assert.That(seatY, Is.EqualTo(-10.5f + 0.28f).Within(0.001f),
                    "Sin franja de meson se conserva la altura declarada del socket.");
            }
            finally
            {
                Object.DestroyImmediate(rack);
                Object.DestroyImmediate(host);
            }
        }

        private Sprite CreateTestSprite(int widthPx, int heightPx, float ppu, Vector2 pivot)
        {
            var tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), pivot, ppu);
            _createdAssets.Add(tex);
            _createdAssets.Add(sprite);
            return sprite;
        }
    }
}
#endif
