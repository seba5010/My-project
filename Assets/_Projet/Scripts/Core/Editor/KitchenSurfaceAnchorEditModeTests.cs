#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.EditorTools;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Tests.Editor
{
    [TestFixture]
    [Category("VDC_K1_KITCHEN_SURFACE_ANCHOR")]
    public class KitchenSurfaceAnchorEditModeTests
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private static readonly Vector2 KitchenGridOrigin = new Vector2(-16f, -12f);

        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        private Sprite CreateTestSprite(int widthPx, int heightPx, float ppu = 16f)
        {
            Texture2D tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0.5f, 0.5f), ppu);
            _createdObjects.Add(sprite);
            _createdObjects.Add(tex);
            return sprite;
        }

        private GameObject Track(GameObject go)
        {
            _createdObjects.Add(go);
            return go;
        }

        [Test]
        public void Anchor_SnapsPropOntoHostTopSurface_WithHigherSortingOrder()
        {
            Sprite hostSprite = CreateTestSprite(32, 32, 16f); // 2x2 world units
            Sprite propSprite = CreateTestSprite(16, 16, 16f); // 1x1 world units

            GameObject hostGo = Track(new GameObject("TestHost_Worktop"));
            hostGo.transform.position = new Vector3(1.0f, -6.5f, 0f);
            SpriteRenderer hostSr = hostGo.AddComponent<SpriteRenderer>();
            hostSr.sprite = hostSprite;
            hostSr.sortingOrder = 4;

            GameObject propGo = Track(new GameObject("TestProp_CuttingBoard"));
            propGo.transform.position = new Vector3(10.0f, 10.0f, 0f);
            SpriteRenderer propSr = propGo.AddComponent<SpriteRenderer>();
            propSr.sprite = propSprite;
            propSr.sortingOrder = 0;

            KitchenSurfaceAnchor anchor = propGo.AddComponent<KitchenSurfaceAnchor>();
            bool snapped = anchor.ConfigureAndSnap(hostGo.transform, new Vector2(-0.4f, 0f), margin: 0.25f, orderOffset: 1);

            Assert.IsTrue(snapped, "SnapToHost debe retornar true con un anfitrión válido.");

            Bounds hostBounds = hostSr.bounds;
            float expectedX = hostBounds.center.x - 0.4f;
            float expectedY = hostBounds.max.y - 0.25f;

            Assert.That(propGo.transform.position.x, Is.EqualTo(expectedX).Within(0.001f));
            Assert.That(propGo.transform.position.y, Is.EqualTo(expectedY).Within(0.001f));
            Assert.That(propGo.transform.position.y, Is.LessThanOrEqualTo(hostBounds.max.y),
                "El prop debe apoyarse sobre la cubierta del anfitrión, no flotar por encima de bounds.max.y.");
            Assert.That(propGo.transform.position.y, Is.GreaterThanOrEqualTo(hostBounds.min.y),
                "El prop debe quedar dentro del rango vertical del anfitrión.");
            Assert.That(propSr.sortingOrder, Is.GreaterThan(hostSr.sortingOrder),
                "El prop debe renderizarse delante del mueble anfitrión.");
            Assert.That(propSr.sortingOrder, Is.EqualTo(hostSr.sortingOrder + 1));
            Assert.That(propSr.sortingLayerID, Is.EqualTo(hostSr.sortingLayerID));
        }

        [Test]
        public void SnapAllInScene_SnapsAllRegisteredKitchenSurfaceAnchors()
        {
            Sprite hostSprite = CreateTestSprite(32, 16, 16f); // 2x1 world units
            Sprite propSprite = CreateTestSprite(16, 16, 16f);

            GameObject hostA = Track(new GameObject("HostA"));
            hostA.transform.position = new Vector3(-1.0f, -6.5f, 0f);
            SpriteRenderer srA = hostA.AddComponent<SpriteRenderer>();
            srA.sprite = hostSprite;
            srA.sortingOrder = 3;

            GameObject propA = Track(new GameObject("PropA"));
            propA.transform.position = new Vector3(0f, 0f, 0f);
            SpriteRenderer propSrA = propA.AddComponent<SpriteRenderer>();
            propSrA.sprite = propSprite;
            propSrA.sortingOrder = 1;
            KitchenSurfaceAnchor anchorA = propA.AddComponent<KitchenSurfaceAnchor>();
            anchorA.host = hostA.transform;
            anchorA.localOffset = new Vector2(-0.3f, 0f);
            anchorA.topMargin = 0.2f;

            GameObject hostB = Track(new GameObject("HostB"));
            hostB.transform.position = new Vector3(3.5f, -10.5f, 0f);
            SpriteRenderer srB = hostB.AddComponent<SpriteRenderer>();
            srB.sprite = hostSprite;
            srB.sortingOrder = 2;

            GameObject propB = Track(new GameObject("PropB"));
            propB.transform.position = new Vector3(0f, 0f, 0f);
            SpriteRenderer propSrB = propB.AddComponent<SpriteRenderer>();
            propSrB.sprite = propSprite;
            propSrB.sortingOrder = 0;
            KitchenSurfaceAnchor anchorB = propB.AddComponent<KitchenSurfaceAnchor>();
            anchorB.host = hostB.transform;
            anchorB.localOffset = Vector2.zero;
            anchorB.topMargin = 0.2f;

            int count = KitchenSurfaceAnchor.SnapAllInScene();

            Assert.That(count, Is.GreaterThanOrEqualTo(2));
            Assert.That(propA.transform.position.y, Is.EqualTo(srA.bounds.max.y - 0.2f).Within(0.001f));
            Assert.That(propSrA.sortingOrder, Is.GreaterThan(srA.sortingOrder));
            Assert.That(propB.transform.position.y, Is.EqualTo(srB.bounds.max.y - 0.2f).Within(0.001f));
            Assert.That(propSrB.sortingOrder, Is.GreaterThan(srB.sortingOrder));
        }

        [Test]
        public void KitchenVisualChild_PreferredWhenRootRendererDisabled()
        {
            Sprite hostSprite = CreateTestSprite(32, 32, 16f);
            Sprite propSprite = CreateTestSprite(16, 16, 16f);

            GameObject hostGo = Track(new GameObject("HostWithKitchenVisual"));
            hostGo.transform.position = new Vector3(-6.0f, -10.5f, 0f);
            SpriteRenderer rootSr = hostGo.AddComponent<SpriteRenderer>();
            rootSr.sprite = hostSprite;
            rootSr.sortingOrder = 2;
            rootSr.enabled = false; // Simula KitchenFurniturePresentation desactivando el SpriteRenderer raíz

            GameObject visualChild = new GameObject("KitchenVisual");
            visualChild.transform.SetParent(hostGo.transform, false);
            visualChild.transform.localPosition = new Vector3(0f, 0.1f, 0f);
            visualChild.transform.localScale = new Vector3(0.9f, 0.7f, 1f);
            SpriteRenderer visualSr = visualChild.AddComponent<SpriteRenderer>();
            visualSr.sprite = hostSprite;
            visualSr.sortingOrder = 6;

            GameObject propGo = Track(new GameObject("PropOnKitchenVisual"));
            SpriteRenderer propSr = propGo.AddComponent<SpriteRenderer>();
            propSr.sprite = propSprite;
            propSr.sortingOrder = 1;

            KitchenSurfaceAnchor anchor = propGo.AddComponent<KitchenSurfaceAnchor>();
            bool snapped = anchor.ConfigureAndSnap(hostGo.transform, Vector2.zero, margin: 0.25f, orderOffset: 1);

            Assert.IsTrue(snapped);
            Assert.That(propGo.transform.position.y, Is.EqualTo(visualSr.bounds.max.y - 0.25f).Within(0.001f));
            Assert.That(propSr.sortingOrder, Is.EqualTo(7),
                "El sortingOrder debe superar al del KitchenVisual activo.");
        }

        [Test]
        public void CanonicalKitchenProps_NoneInCorridorRowsY2ToY4_AndAllAnchoredAboveHost()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                int configured = ScenePositioningAndTilemapRepairEditor.ConfigureCanonicalKitchenSurfaceAnchors(scene);
                int snapped = KitchenSurfaceAnchor.SnapAllInScene(scene);

                Assert.That(configured, Is.EqualTo(6), "Deben configurarse los 6 props decorativos sobre mesones/estaciones.");
                Assert.That(snapped, Is.GreaterThanOrEqualTo(6));

                string[] anchoredPropNames =
                {
                    "Prop_Prep_CuttingBoard",
                    "Prop_Prep_ChefKnife",
                    "Prop_Prep_IngredientContainers",
                    "Prop_Prep_StandMixer",
                    "Prop_CookingPot",
                    "Prop_DishRack"
                };

                foreach (string propName in anchoredPropNames)
                {
                    GameObject prop = FindInScene(scene, propName);
                    Assert.IsNotNull(prop, $"Debe existir '{propName}' en 02_Restaurant.");

                    KitchenSurfaceAnchor anchor = prop.GetComponent<KitchenSurfaceAnchor>();
                    Assert.IsNotNull(anchor, $"'{propName}' debe tener KitchenSurfaceAnchor.");
                    Assert.IsNotNull(anchor.host, $"'{propName}' debe tener un host asignado.");

                    Assert.IsTrue(
                        KitchenSurfaceAnchor.TryResolveHostVisual(anchor.host, false, out Bounds hostBounds, out int hostSortOrder, out _),
                        $"No se pudieron resolver los bounds del host de '{propName}'.");

                    SpriteRenderer propSr = prop.GetComponent<SpriteRenderer>();
                    Assert.IsNotNull(propSr, $"'{propName}' debe tener SpriteRenderer.");
                    Assert.That(propSr.sortingOrder, Is.GreaterThan(hostSortOrder),
                        $"'{propName}' debe tener sortingOrder ({propSr.sortingOrder}) > host ({hostSortOrder}).");
                    Assert.That(prop.transform.position.y, Is.LessThanOrEqualTo(hostBounds.max.y),
                        $"'{propName}' no debe flotar por encima de la cubierta de '{anchor.host.name}'.");

                    FurnitureSocketEditModeTests.AssertKitchenPropRespectsCorridorRule(prop.transform, KitchenGridOrigin);
                }

                // Verificar además que Prop_SpiceShelf_Low quede asentado en el piso de (8,1) con sombra de contacto (R15)
                FurnitureSocketEditModeTests.AssertCanonicalSpiceShelfSeatedOnFloor(scene, KitchenGridOrigin);

                // Verificar además que NINGÚN prop decorativo activo de cocina invada las filas y=2..4
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(false))
                    {
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        if (!t.name.StartsWith("Prop_", StringComparison.Ordinal)) continue;

                        Vector3 pos = t.position;
                        // Zona de cocina: x en [-8, 8], y en [-11.5, -5.0]
                        if (pos.x < -8.0f || pos.x > 8.0f || pos.y < -11.5f || pos.y > -5.0f) continue;

                        FurnitureSocketEditModeTests.AssertKitchenPropRespectsCorridorRule(t, KitchenGridOrigin);
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject FindInScene(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && string.Equals(t.name, name, StringComparison.Ordinal))
                        return t.gameObject;
                }
            }
            return null;
        }
    }
}
#endif
