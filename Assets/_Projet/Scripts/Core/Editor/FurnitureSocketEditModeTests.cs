#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.EditorTools;
using VillaDelChef.NPC;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Tests.Editor
{
    [TestFixture]
    [Category("VDC_K2_FURNITURE_SOCKETS")]
    public class FurnitureSocketEditModeTests
    {
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string ShopInteriorScenePath = "Assets/_Projet/Scenes/04_ShopInterior.unity";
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

        private T TrackAsset<T>(T asset) where T : UnityEngine.Object
        {
            _createdObjects.Add(asset);
            return asset;
        }

        [Test]
        public void SocketChild_FollowsFurniture_WhenFurnitureMoves()
        {
            Sprite hostSprite = CreateTestSprite(32, 32, 16f);
            Sprite propSprite = CreateTestSprite(16, 16, 16f);

            GameObject hostGo = Track(new GameObject("TestWorktop"));
            hostGo.transform.position = new Vector3(1.0f, -6.5f, 0f);
            SpriteRenderer hostSr = hostGo.AddComponent<SpriteRenderer>();
            hostSr.sprite = hostSprite;
            hostSr.sortingOrder = 3;

            FurnitureSocketHost host = hostGo.AddComponent<FurnitureSocketHost>();
            host.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("tabla", SocketKind.Cubierta, new Vector2(-0.42f, 0.35f), 2)
            };
            host.EnsureSockets(allowPresentationRefresh: false);

            Transform socket = host.GetSocket("tabla");
            Assert.IsNotNull(socket, "Debe crearse el Transform hijo Socket_tabla.");
            Assert.AreEqual("Socket_tabla", socket.name);
            Assert.AreSame(hostGo.transform, socket.parent);

            GameObject propGo = Track(new GameObject("Prop_Tabla"));
            SpriteRenderer propSr = propGo.AddComponent<SpriteRenderer>();
            propSr.sprite = propSprite;
            propSr.sortingOrder = 0;

            Assert.IsTrue(host.AttachDecorativeProp("tabla", propGo, applySorting: true));
            Assert.AreSame(socket, propGo.transform.parent);
            Assert.AreEqual(5, propSr.sortingOrder, "sortingOrder debe ser mueble(3) + sortingOffset(2).");

            Vector3 initialSocketPos = socket.position;
            Vector3 delta = new Vector3(3.5f, 2.25f, 0f);
            hostGo.transform.position += delta;

            Assert.That(socket.position.x, Is.EqualTo(initialSocketPos.x + delta.x).Within(0.001f));
            Assert.That(socket.position.y, Is.EqualTo(initialSocketPos.y + delta.y).Within(0.001f));
            Assert.That(propGo.transform.position.x, Is.EqualTo(socket.position.x).Within(0.001f));
            Assert.That(propGo.transform.position.y, Is.EqualTo(socket.position.y).Within(0.001f));
        }

        [Test]
        public void Occupy_HidesDecorativeProp_And_Release_RestoresIt()
        {
            Sprite hostSprite = CreateTestSprite(32, 32, 16f);

            GameObject hostGo = Track(new GameObject("TestStove"));
            hostGo.transform.position = new Vector3(-6.0f, -10.5f, 0f);
            SpriteRenderer hostSr = hostGo.AddComponent<SpriteRenderer>();
            hostSr.sprite = hostSprite;
            hostSr.sortingOrder = 2;

            FurnitureSocketHost host = hostGo.AddComponent<FurnitureSocketHost>();
            host.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("hornilla_izq", SocketKind.Hornilla, new Vector2(-0.28f, 0.34f), 1)
            };
            host.EnsureSockets(allowPresentationRefresh: false);

            GameObject decoPot = Track(new GameObject("Prop_CookingPot"));
            decoPot.AddComponent<SpriteRenderer>();
            Assert.IsTrue(host.AttachDecorativeProp("hornilla_izq", decoPot, applySorting: true));
            Assert.IsTrue(decoPot.activeSelf, "El prop decorativo debe iniciar activo.");

            GameObject realFood = Track(new GameObject("Cooking_Cazuela"));
            Transform socket = host.GetSocket("hornilla_izq");
            realFood.transform.SetParent(socket, false);

            bool occupied = host.Occupy("hornilla_izq", realFood);
            Assert.IsTrue(occupied, "Occupy debe devolver true en un socket libre.");
            Assert.IsFalse(decoPot.activeSelf, "Al ocupar el socket con comida real, la decoración debe ocultarse.");
            Assert.IsTrue(realFood.activeSelf, "El objeto real ocupante debe permanecer activo.");

            host.Release("hornilla_izq");
            Assert.IsTrue(decoPot.activeSelf, "Al liberar el socket, la decoración debe restaurarse.");
            Assert.IsFalse(host.IsOccupied("hornilla_izq"));
        }

        [Test]
        public void GetFreeSocket_ReturnsNull_WhenAllSocketsOfKindOccupied()
        {
            GameObject hostGo = Track(new GameObject("TestDeliveryCounter"));
            hostGo.AddComponent<SpriteRenderer>().sprite = CreateTestSprite(48, 32, 16f);

            FurnitureSocketHost host = hostGo.AddComponent<FurnitureSocketHost>();
            host.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("bandeja_1", SocketKind.Bandeja, new Vector2(-0.6f, 0.3f), 1),
                new FurnitureSocket("bandeja_2", SocketKind.Bandeja, new Vector2(0.6f, 0.3f), 1),
                new FurnitureSocket("repisa_1", SocketKind.Repisa, new Vector2(0f, -0.2f), 1)
            };
            host.EnsureSockets(allowPresentationRefresh: false);

            Transform first = host.GetFreeSocket(SocketKind.Bandeja);
            Assert.IsNotNull(first);
            Assert.IsTrue(host.TryGetSocketId(first, out string firstId));

            GameObject dish1 = Track(new GameObject("Dish_1"));
            Assert.IsTrue(host.Occupy(firstId, dish1));

            Transform second = host.GetFreeSocket(SocketKind.Bandeja);
            Assert.IsNotNull(second);
            Assert.AreNotSame(first, second, "El segundo socket libre debe ser una instancia distinta al primero.");
            Assert.AreNotEqual(first.name, second.name);
            Assert.IsTrue(host.TryGetSocketId(second, out string secondId));

            GameObject dish2 = Track(new GameObject("Dish_2"));
            Assert.IsTrue(host.Occupy(secondId, dish2));

            Assert.IsNull(host.GetFreeSocket(SocketKind.Bandeja),
                "GetFreeSocket debe devolver null cuando todos los sockets de ese SocketKind están ocupados.");
            Assert.IsNotNull(host.GetFreeSocket(SocketKind.Repisa),
                "Sockets libres de otro SocketKind deben seguir disponibles.");
        }

        [Test]
        public void Rotation270_MirrorsSocketXPosition()
        {
            Sprite frontSprite = CreateTestSprite(32, 32, 16f);
            Sprite sideSprite = CreateTestSprite(32, 32, 16f);

            FurnitureSO furniture = TrackAsset(ScriptableObject.CreateInstance<FurnitureSO>());
            furniture.furnitureID = "test_worktop";
            furniture.spriteFront = frontSprite;
            furniture.spriteSideRight = sideSprite;
            furniture.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("izquierda", SocketKind.Cubierta, new Vector2(-0.42f, 0.35f), 1),
                new FurnitureSocket("derecha", SocketKind.Cubierta, new Vector2(0.45f, 0.38f), 1)
            };

            GameObject hostGo = Track(new GameObject("TestRotatableWorktop"));
            hostGo.transform.position = new Vector3(2.0f, -6.5f, 0f);
            SpriteRenderer sr = hostGo.AddComponent<SpriteRenderer>();
            sr.sprite = frontSprite;

            GridObject gridObj = hostGo.AddComponent<GridObject>();
            gridObj.furnitureData = furniture;

            FurnitureSocketHost host = hostGo.AddComponent<FurnitureSocketHost>();
            host.EnsureSockets(allowPresentationRefresh: false);

            Transform leftSocket = host.GetSocket("izquierda");
            Transform rightSocket = host.GetSocket("derecha");
            Assert.IsNotNull(leftSocket);
            Assert.IsNotNull(rightSocket);

            Assert.That(leftSocket.position.x, Is.EqualTo(2.0f - 0.42f).Within(0.001f));
            Assert.That(rightSocket.position.x, Is.EqualTo(2.0f + 0.45f).Within(0.001f));

            // Al rotar a 270° vía GridObject.ApplyRotationVisuals debe espejar X
            gridObj.ApplyRotationVisuals(270);

            Assert.That(leftSocket.position.x, Is.EqualTo(2.0f + 0.42f).Within(0.001f),
                "En rotación 270°, el desplazamiento X del socket debe espejarse (-x -> +x).");
            Assert.That(rightSocket.position.x, Is.EqualTo(2.0f - 0.45f).Within(0.001f),
                "En rotación 270°, el desplazamiento X del socket debe espejarse (+x -> -x).");
            Assert.That(leftSocket.position.y, Is.EqualTo(-6.5f + 0.35f).Within(0.001f),
                "El desplazamiento Y debe mantenerse intacto al rotar a 270°.");
        }

        [Test]
        public void EmptySocketsList_CreatesAutoCubiertaSocketFromK1()
        {
            Sprite hostSprite = CreateTestSprite(32, 32, 16f); // 2x2 world units
            GameObject hostGo = Track(new GameObject("TestAutoSocketHost"));
            hostGo.transform.position = new Vector3(0f, -6.5f, 0f);
            SpriteRenderer sr = hostGo.AddComponent<SpriteRenderer>();
            sr.sprite = hostSprite;

            FurnitureSocketHost host = hostGo.AddComponent<FurnitureSocketHost>();
            host.autoTopMargin = 0.22f;
            host.EnsureSockets(allowPresentationRefresh: false);

            Transform autoSocket = host.GetSocket(FurnitureSocketHost.AutoSocketId);
            Assert.IsNotNull(autoSocket, "Con lista vacía debe generar el socket automático 'Cubierta_Auto'.");
            Assert.AreEqual("Socket_Cubierta_Auto", autoSocket.name);
            Assert.That(autoSocket.position.y, Is.EqualTo(sr.bounds.max.y - 0.22f).Within(0.001f));
            Assert.AreSame(autoSocket, host.GetFreeSocket(SocketKind.Cubierta));
        }

        [Test]
        public void DeliveryCounter_WithSocketHost_PlacesDishesOnBandejaSockets_WithSortingOrder10()
        {
            Sprite counterSprite = CreateTestSprite(48, 32, 16f);
            Sprite dishSprite = CreateTestSprite(16, 16, 16f);

            GameObject counterGo = Track(new GameObject("TestDeliveryCounterWithHost"));
            counterGo.transform.position = new Vector3(5.0f, -10.5f, 0f);
            SpriteRenderer counterSr = counterGo.AddComponent<SpriteRenderer>();
            counterSr.sprite = counterSprite;
            counterSr.sortingOrder = 2;

            DeliveryCounter counter = counterGo.AddComponent<DeliveryCounter>();
            FurnitureSocketHost host = counterGo.AddComponent<FurnitureSocketHost>();
            host.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("bandeja_1", SocketKind.Bandeja, new Vector2(-0.65f, 0.30f), 1),
                new FurnitureSocket("bandeja_2", SocketKind.Bandeja, new Vector2(0.00f, 0.30f), 1),
                new FurnitureSocket("bandeja_3", SocketKind.Bandeja, new Vector2(0.65f, 0.30f), 1)
            };
            host.EnsureSockets(allowPresentationRefresh: false);

            RecipeSO recipe = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_test_k2";
            recipe.recipeName = "Test Dish";
            recipe.finishedDishSprite = dishSprite;

            GameObject dishGo = Track(new GameObject("Dish_Test"));
            DishInstance dish = dishGo.AddComponent<DishInstance>();
            dish.Setup(recipe);

            Assert.IsTrue(counter.AddDish(dish));
            Assert.AreSame(host.GetSocket("bandeja_1"), dish.transform.parent);
            Assert.AreEqual(10, dish.dishRenderer.sortingOrder, "Plato terminado en DeliveryCounter debe usar sortingOrder 10.");
            Assert.IsTrue(host.IsOccupied("bandeja_1"));

            var next = Track(new GameObject("Dish_Next")).AddComponent<DishInstance>();
            next.Setup(recipe);
            Assert.IsTrue(counter.AddDish(next));
            DishInstance taken = counter.TakeSpecificDish(dish);
            Assert.AreEqual(dish, taken);
            Assert.IsNull(taken.transform.parent);
            Assert.IsTrue(taken.gameObject.activeSelf);
            Assert.AreSame(host.GetSocket("bandeja_1"), next.transform.parent);
            Assert.AreSame(next, counter.TakeNextDish());
            Assert.IsNull(next.transform.parent);
            Assert.IsTrue(next.gameObject.activeSelf);
            Assert.IsFalse(host.IsOccupied("bandeja_1"), "Al retirar el plato debe liberarse la bandeja.");
        }

        [Test]
        public void CanonicalKitchenSockets_NoPropInCorridorRowsY2ToY4_AndAuditPropsParentedToSockets()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                int hostsConfigured = ScenePositioningAndTilemapRepairEditor.ConfigureCanonicalKitchenSockets(scene, out int propsReparented);

                Assert.That(hostsConfigured, Is.GreaterThanOrEqualTo(6),
                    "Deben configurarse FurnitureSocketHost en los muebles principales de cocina.");
                Assert.That(propsReparented, Is.EqualTo(6),
                    "Los 6 props decorativos de la auditoría deben quedar reparentados bajo sus sockets.");

                var expectedBindings = new (string propName, string socketName)[]
                {
                    ("Prop_CookingPot", "Socket_hornilla_izq"),
                    ("Prop_DishRack", "Socket_escurridor"),
                    ("Prop_Prep_CuttingBoard", "Socket_tabla"),
                    ("Prop_Prep_ChefKnife", "Socket_cuchillo"),
                    ("Prop_Prep_IngredientContainers", "Socket_frascos"),
                    ("Prop_Prep_StandMixer", "Socket_batidora")
                };

                foreach (var (propName, socketName) in expectedBindings)
                {
                    GameObject prop = FindInScene(scene, propName);
                    Assert.IsNotNull(prop, $"Debe existir '{propName}' en 02_Restaurant.");
                    Assert.IsNotNull(prop.transform.parent, $"'{propName}' debe tener un socket padre.");
                    Assert.AreEqual(socketName, prop.transform.parent.name,
                        $"'{propName}' debe ser hijo directo de '{socketName}'.");

                    FurnitureSocketHost host = prop.transform.parent.GetComponentInParent<FurnitureSocketHost>();
                    Assert.IsNotNull(host, $"El padre de '{propName}' debe pertenecer a un FurnitureSocketHost.");
                    Assert.IsTrue(host.TryGetHostVisualSorting(out int hostSortOrder, out _));

                    SpriteRenderer propSr = prop.GetComponent<SpriteRenderer>();
                    Assert.IsNotNull(propSr);
                    Assert.That(propSr.sortingOrder, Is.GreaterThan(hostSortOrder),
                        $"'{propName}' debe renderizarse delante de su mueble anfitrión.");

                    AssertKitchenPropRespectsCorridorRule(prop.transform, KitchenGridOrigin);
                }

                // Verificar que Prop_SpiceShelf_Low quede asentado en el piso de la casilla (8,1) con sombra de contacto (R15)
                AssertCanonicalSpiceShelfSeatedOnFloor(scene, KitchenGridOrigin);

                // Verificar que ningún prop decorativo activo de cocina invada las filas y=2..4
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(false))
                    {
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        if (!t.name.StartsWith("Prop_", StringComparison.Ordinal)) continue;

                        Vector3 pos = t.position;
                        if (pos.x < -8.0f || pos.x > 8.0f || pos.y < -11.5f || pos.y > -5.0f) continue;

                        AssertKitchenPropRespectsCorridorRule(t, KitchenGridOrigin);
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void ShopInterior_CleanShopInteriorShoppers_RemovesPlayableHelperAndNullSpriteShoppers_KeepingMerchants()
        {
            Scene scene = EditorSceneManager.OpenScene(ShopInteriorScenePath, OpenSceneMode.Additive);
            try
            {
                int cleaned = ScenePositioningAndTilemapRepairEditor.CleanShopInteriorShoppers(scene);
                Assert.That(cleaned, Is.GreaterThanOrEqualTo(0));

                int merchantCount = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    merchantCount += root.GetComponentsInChildren<NPCController>(true).Length;

                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t == null || !t.name.StartsWith("Shopper_", StringComparison.OrdinalIgnoreCase)) continue;

                        SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                        Assert.IsNotNull(sr, $"'{t.name}' en 04_ShopInterior debe tener SpriteRenderer.");
                        Assert.IsNotNull(sr.sprite, $"'{t.name}' en 04_ShopInterior no puede quedar sin sprite válido.");

                        CharacterAppearanceController appearance = t.GetComponent<CharacterAppearanceController>();
                        CharacterSO character = appearance != null ? appearance.CurrentCharacter : null;
                        if (character != null)
                        {
                            Assert.IsFalse(character.selectableAsPlayer || character.selectableAsHelper,
                                $"'{t.name}' no puede usar el personaje jugable/ayudante '{character.characterID}' horneado en 04_ShopInterior.");
                        }
                    }
                }

                Assert.That(merchantCount, Is.GreaterThanOrEqualTo(8),
                    "La limpieza de Shopper_* debe conservar intactos los 8 comerciantes en 04_ShopInterior.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>
        /// Regla unificada VDC-K3 / R15 compartida con KitchenSurfaceAnchorEditModeTests:
        /// - Un prop hijo de un Socket_* de un mueble (o anclado vía KitchenSurfaceAnchor a un mueble)
        ///   se valida por la fila del mueble anfitrión (y=1 o y=5) y por no tener Collider2D,
        ///   no por el pivote del sprite.
        /// - Un prop independiente de piso en cocina no puede invadir las filas de corredor y=2..4.
        /// </summary>
        internal static void AssertKitchenPropRespectsCorridorRule(Transform propTransform, Vector2 gridOrigin)
        {
            Assert.IsNotNull(propTransform);

            Transform hostTransform = ResolveKitchenPropHost(propTransform);
            if (hostTransform != null)
            {
                int hostGridY = Mathf.FloorToInt(hostTransform.position.y - gridOrigin.y);
                Assert.That(hostGridY == 1 || hostGridY == 5, Is.True,
                    $"El mueble anfitrión '{hostTransform.name}' de '{propTransform.name}' debe estar en fila y=1 o y=5 (actual y={hostGridY}, worldY={hostTransform.position.y:0.00}, R15).");
                Assert.IsNull(propTransform.GetComponent<Collider2D>(),
                    $"El prop decorativo '{propTransform.name}' apoyado sobre '{hostTransform.name}' no debe tener Collider2D.");
                return;
            }

            int gridY = Mathf.FloorToInt(propTransform.position.y - gridOrigin.y);
            Assert.That(gridY < 2 || gridY > 4, Is.True,
                $"El prop decorativo independiente de cocina '{propTransform.name}' invade el corredor central y={gridY} (worldY={propTransform.position.y:0.00}, R15).");
        }

        private static Transform ResolveKitchenPropHost(Transform propTransform)
        {
            if (propTransform == null) return null;

            if (propTransform.parent != null &&
                propTransform.parent.name.StartsWith(FurnitureSocketHost.SocketPrefix, StringComparison.Ordinal))
            {
                FurnitureSocketHost socketHost = propTransform.parent.GetComponentInParent<FurnitureSocketHost>();
                if (socketHost != null && socketHost.transform != propTransform)
                {
                    return socketHost.transform;
                }
            }

            KitchenSurfaceAnchor anchor = propTransform.GetComponent<KitchenSurfaceAnchor>();
            if (anchor != null && anchor.host != null && anchor.host != propTransform)
            {
                return anchor.host;
            }

            return null;
        }

        internal static void AssertCanonicalSpiceShelfSeatedOnFloor(Scene scene, Vector2 gridOrigin)
        {
            GameObject spiceShelf = FindInScene(scene, "Prop_SpiceShelf_Low");
            Assert.IsNotNull(spiceShelf, "Debe existir 'Prop_SpiceShelf_Low' en 02_Restaurant.");
            Assert.IsNull(spiceShelf.GetComponent<KitchenSurfaceAnchor>(),
                "Prop_SpiceShelf_Low es su propio mueble en (8,1) y no debe tener KitchenSurfaceAnchor hacia la cocina.");

            Vector3 pos = spiceShelf.transform.position;
            Assert.That(pos.y, Is.InRange(-11.0f, -10.0f),
                $"Prop_SpiceShelf_Low debe quedar asentado en la fila y=1 (worldY en -11..-10, actual={pos.y:0.00}, R15).");

            int gridY = Mathf.FloorToInt(pos.y - gridOrigin.y);
            Assert.AreEqual(1, gridY, $"Prop_SpiceShelf_Low debe estar en la fila y=1 (actual y={gridY}).");

            SpriteRenderer sr = spiceShelf.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr, "Prop_SpiceShelf_Low debe tener SpriteRenderer.");
            Assert.IsNotNull(sr.sprite, "Prop_SpiceShelf_Low debe tener sprite asignado.");
            Assert.That(sr.bounds.min.y, Is.InRange(-11.0f, -10.0f),
                $"La base de Prop_SpiceShelf_Low debe quedar dentro de -11..-10 (actual min.y={sr.bounds.min.y:0.00}).");

            Transform shadowChild = spiceShelf.transform.Find("ContactShadow");
            Assert.IsNotNull(shadowChild, "Prop_SpiceShelf_Low debe tener sombra de contacto (ContactShadow).");
            SpriteRenderer shadowSr = shadowChild.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(shadowSr, "ContactShadow de Prop_SpiceShelf_Low debe tener SpriteRenderer.");
            Assert.That(shadowSr.sortingOrder, Is.LessThan(sr.sortingOrder),
                "La sombra de contacto debe renderizarse detrás del especiero.");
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
