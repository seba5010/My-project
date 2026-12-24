#if UNITY_EDITOR
using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public sealed class CharacterAndRestaurantVisualRegressionTests
    {
        [TestCase(-1, 180)]
        [TestCase(2, 0)]
        public void ChairFacing_RestoresDirectionalSpriteAfterLoad(int y, int expected)
        {
            var root = new GameObject("ChairFacingTest");
            try
            {
                var table = root.AddComponent<Table>();
                table.furnitureData = Resources.Load<FurnitureSO>("Furniture/table_wood");
                Assert.IsNotNull(table.furnitureData);
                table.gridPosition = Vector2Int.zero;
                var seat = new GameObject("Seat");
                seat.transform.SetParent(root.transform, false);
                var renderer = seat.AddComponent<SpriteRenderer>();
                var chair = seat.AddComponent<Chair>();
                var wood = Resources.Load<FurnitureSO>("Furniture/chair_wood");
                Assert.IsNotNull(wood);
                Assert.IsNotNull(wood.spriteBack);
                Assert.IsNotNull(wood.spriteFront);
                Assert.AreNotSame(wood.spriteFront, wood.spriteBack);
                chair.furnitureData = wood;
                chair.gridPosition = new Vector2Int(0, y);
                chair.attachedTable = table;
                renderer.sprite = y < 0 ? wood.spriteFront : wood.spriteBack;
                renderer.flipX = true;
                chair.UpdateChairFacing(table);
                Assert.AreEqual(expected, chair.rotationDegrees);
                Assert.AreSame(y < 0 ? wood.spriteBack : wood.spriteFront, renderer.sprite);
                Assert.IsFalse(renderer.flipX);
                Assert.AreEqual(Quaternion.identity, seat.transform.rotation);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private const string CharacterAtlasPath = "Assets/_Projet/Art/Atlases/Atlas_Characters.spriteatlasv2";
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string PrologueScenePath = "Assets/_Projet/Scenes/03_Prologue.unity";
        private const string KitchenFloorPath = "Assets/_Projet/Art/Environment/Tiles/floor_kitchen_checker.png";
        private const string ServiceCartPath = "Assets/_Projet/Art/Furniture/Kitchen/Lote04/cart_service_wood_front.png";
        private const string WasteBinPath = "Assets/_Projet/Art/Kitchen/BasicPack/waste_bin.png";
        private const string KitchenDoorPath = "Assets/_Projet/Art/Construction/Doors/door_kitchen_closed.png";
        private const string DishRackPath = "Assets/_Projet/Art/Kitchen/BasicPack/dish_rack.png";
        private const string CuttingBoardPath = "Assets/_Projet/Art/Kitchen/BasicPack/cutting_board.png";
        private const string ChefKnifePath = "Assets/_Projet/Art/Kitchen/BasicPack/chef_knife.png";
        private const string IngredientContainersPath = "Assets/_Projet/Art/Kitchen/BasicPack/ingredient_containers.png";
        private const string StandMixerPath = "Assets/_Projet/Art/Kitchen/BasicPack/stand_mixer.png";
        private const string LiddedPotPath = "Assets/_Projet/Art/Kitchen/BasicPack/lidded_pot.png";
        private const string PantryShelfPath = "Assets/_Projet/Art/Furniture/Kitchen/Lote04/shelf_pantry_wood_front.png";

        [TestCase("Down", 0)]
        [TestCase("Up", 8)]
        [TestCase("Left", 16)]
        [TestCase("Right", 24)]
        public void AmaroNormal_IdleUsesReconstructedFrames(string direction, int first)
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(
                "Assets/_Projet/Art/Animations/Characters/amaro/Normal/Idle_" + direction + ".anim");
            Assert.IsNotNull(clip);
            var bindings = AnimationUtility.GetObjectReferenceCurveBindings(clip);
            Assert.AreEqual(1, bindings.Length);
            var frames = AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
            Assert.AreEqual(4, frames.Length);
            for (int i = 0; i < frames.Length; i++)
            {
                var sprite = frames[i].value as Sprite;
                Assert.IsNotNull(sprite);
                Assert.AreEqual("Assets/_Projet/Generated/CharacterSprites/amaro/movimientos_rnormal_reconstructed.png",
                    AssetDatabase.GetAssetPath(sprite));
                Assert.AreEqual("movimientos_rnormal_reconstructed_" + (first + i).ToString("D2"), sprite.name);
            }
        }

        [Test]
        public void CharacterAtlas_IsIncludedSoCharactersRemainVisibleAtRuntime()
        {
            var importer = AssetImporter.GetAtPath(CharacterAtlasPath) as SpriteAtlasImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.includeInBuild, Is.True,
                "Atlas_Characters no puede excluirse del build sin implementar late binding; los personajes quedan invisibles.");
        }

        [Test]
        public void EverySelectableCharacter_HasVisibleNormalPreviewAndWorldAnimation()
        {
            CharacterSO[] characters = Resources.LoadAll<CharacterSO>("Characters");
            int selectableCount = 0;

            foreach (CharacterSO character in characters)
            {
                if (character == null || !character.selectableAsPlayer) continue;
                selectableCount++;

                Sprite preview = character.GetPreviewSprite(CharacterOutfit.Normal, false);
                Assert.That(preview, Is.Not.Null, character.characterID);
                Assert.That(preview.texture, Is.Not.Null, character.characterID);
                Assert.That(character.GetAnimator(CharacterOutfit.Normal, false), Is.Not.Null, character.characterID);
                Assert.That(character.normalMovementSprites, Is.Not.Null.And.Not.Empty, character.characterID);
                Assert.That(character.normalMovementSprites[0], Is.Not.Null, character.characterID);
            }

            Assert.That(selectableCount, Is.EqualTo(VillaDelChef.EditorTools.CharacterExtendedAnimationImporter.CharacterIds.Length));
        }

        [Test]
        public void SavedStreetClothesOutfit_IsNotReplacedByChefBlack()
        {
            var save = new SaveData { selectedChefOutfit = CharacterOutfit.Normal };
            Assert.That(PlayerController.ResolveSavedOutfit(save), Is.EqualTo(CharacterOutfit.Normal));
        }

        [Test]
        public void PrologueSelector_RendersEverySelectableCharacterPreview()
        {
            Scene scene = EditorSceneManager.OpenScene(PrologueScenePath, OpenSceneMode.Additive);
            try
            {
                PrologueController controller = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    controller = root.GetComponentInChildren<PrologueController>(true);
                    if (controller != null) break;
                }

                Assert.That(controller, Is.Not.Null);
                MethodInfo load = typeof(PrologueController).GetMethod("LoadAvailableCharacters", BindingFlags.Instance | BindingFlags.NonPublic);
                MethodInfo next = typeof(PrologueController).GetMethod("OnNextCharacter", BindingFlags.Instance | BindingFlags.NonPublic);
                FieldInfo available = typeof(PrologueController).GetField("availableCharacters", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.That(load, Is.Not.Null);
                Assert.That(next, Is.Not.Null);
                Assert.That(available, Is.Not.Null);

                load.Invoke(controller, null);
                controller.ShowStep(2);
                var characters = available.GetValue(controller) as List<CharacterSO>;
                Assert.That(characters, Is.Not.Null);
                var playerIds = VillaDelChef.Characters.CharacterCatalog.GetIds(VillaDelChef.Characters.CharacterFilter.Player);
                int expectedCount = 0;
                for (int i = 0; i < playerIds.Count; i++)
                {
                    if (!string.IsNullOrEmpty(playerIds[i]) && !string.Equals(playerIds[i], "juan", System.StringComparison.OrdinalIgnoreCase))
                    {
                        expectedCount++;
                    }
                }
                Assert.That(characters, Has.Count.EqualTo(expectedCount));

                for (int index = 0; index < characters.Count; index++)
                {
                    Assert.That(controller.characterPreviewImage.gameObject.activeInHierarchy, Is.True, characters[index].characterID);
                    Assert.That(controller.characterPreviewImage.enabled, Is.True, characters[index].characterID);
                    Assert.That(controller.characterPreviewImage.color.a, Is.EqualTo(1f), characters[index].characterID);
                    Assert.That(controller.characterPreviewImage.sprite, Is.Not.Null, characters[index].characterID);
                    Assert.That(controller.characterPreviewImage.sprite.texture, Is.Not.Null, characters[index].characterID);
                    next.Invoke(controller, null);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RestaurantScene_UsesCanonicalTiledKitchenFloor()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject floor = FindInScene(scene, "Floor_Kitchen");
                Assert.That(floor, Is.Not.Null);

                SpriteRenderer renderer = floor.GetComponent<SpriteRenderer>();
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.enabled, Is.True);
                Assert.That(renderer.sprite, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(KitchenFloorPath));
                Assert.That(renderer.drawMode, Is.EqualTo(SpriteDrawMode.Tiled));
                Assert.That(renderer.size, Is.EqualTo(new Vector2(16f, 6f)));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RestaurantScene_ServiceCartFitsCanonicalModularEnvelope()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject cart = FindInScene(scene, "Prop_CartService");
                Assert.That(cart, Is.Not.Null);
                Assert.That(cart.transform.localRotation, Is.EqualTo(Quaternion.identity));
                Assert.That(cart.transform.localScale, Is.EqualTo(Vector3.one * 0.18f));
                Assert.That(cart.transform.position, Is.EqualTo(new Vector3(6.5f, -10.5f, 0f)));

                SpriteRenderer renderer = cart.GetComponent<SpriteRenderer>();
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.sprite, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(ServiceCartPath));
                Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(32f));
                Assert.That(renderer.bounds.size.x, Is.LessThanOrEqualTo(1.45f));
                Assert.That(renderer.bounds.size.y, Is.LessThanOrEqualTo(1.45f));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RestaurantScene_WasteBinFitsOneCellVisualEnvelope()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject wasteBin = FindInScene(scene, "Prop_WasteBin");
                Assert.That(wasteBin, Is.Not.Null);
                Assert.That(wasteBin.transform.localRotation, Is.EqualTo(Quaternion.identity));
                Assert.That(wasteBin.transform.localScale, Is.EqualTo(Vector3.one * 0.05f));
                Assert.That(wasteBin.transform.position, Is.EqualTo(new Vector3(-3.5f, -6.5f, 0f)));

                SpriteRenderer renderer = wasteBin.GetComponent<SpriteRenderer>();
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.sprite, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(WasteBinPath));
                Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(32f));
                Assert.That(renderer.bounds.size.x, Is.LessThanOrEqualTo(0.99f));
                Assert.That(renderer.bounds.size.y, Is.LessThanOrEqualTo(0.99f));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RestaurantScene_HasCanonicalInteriorDoorAndFiveZoneFunctionalLayout()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                GameObject door = FindInScene(scene, "Door_Kitchen");
                Assert.That(door, Is.Not.Null, "La puerta interior de la referencia canónica debe existir.");
                Assert.That(door.transform.position, Is.EqualTo(new Vector3(-2.5f, -5f, 0f)));
                Assert.That(door.transform.rotation, Is.EqualTo(Quaternion.identity));
                Assert.That(door.GetComponent<DoorController>(), Is.Not.Null);
                Assert.That(door.GetComponent<BoxCollider2D>(), Is.Not.Null);
                Assert.That(door.GetComponent<BoxCollider2D>().isTrigger, Is.True);
                AssertSpritePath(door, KitchenDoorPath);

                AssertGridObject(scene, "Station_Cocina a Gas", "stove_01", new Vector2Int(9, 1));
                AssertGridObject(scene, "Station_Freidora Profesional", "station_freidora", new Vector2Int(11, 1));
                AssertGridObject(scene, "Station_Parrilla de Hierro", "grill_01", new Vector2Int(12, 1));
                AssertGridObject(scene, "Station_Horno Industrial", "station_horno_industrial", new Vector2Int(15, 1));
                Assert.That(AssertGridObject(scene, "Station_MesonSur", "kitchen_worktop", new Vector2Int(17, 1)), Is.TypeOf<KitchenWorkSurface>());
                AssertGridObject(scene, "DeliveryCounter", "counter_delivery", new Vector2Int(20, 1));

                AssertGridObject(scene, "Station_Fregadero Doble", "station_fregadero", new Vector2Int(9, 5));
                AssertGridObject(scene, "CraftingStation_Procesador Culinario", "station_procesador", new Vector2Int(11, 5));
                AssertGridObject(scene, "CraftingStation_Mesa de Amasado", "station_mesaamasado", new Vector2Int(14, 5));
                AssertGridObject(scene, "Station_MesonAuxiliar", "kitchen_worktop_compact", new Vector2Int(14, 1));
                GridObject worktop = AssertGridObject(scene, "Station_Mesa de Preparacion", "kitchen_worktop", new Vector2Int(16, 5));
                Assert.That(worktop, Is.TypeOf<KitchenWorkSurface>(), "El mesón de preparación no puede seguir serializado como congelador.");
                Assert.That(worktop.GetComponent<VillaDelChef.Preservation.ColdStorageStation>(), Is.Null);

                AssertGridObject(scene, "Station_Arcón Congelador", "station_congelador", new Vector2Int(18, 5));
                AssertGridObject(scene, "Station_Refrigerador Alto", "station_refrigerador", new Vector2Int(19, 5));
                AssertGridObject(scene, "CraftingStation_Molino de Grano", "station_molino", new Vector2Int(21, 5));
                AssertGridObject(scene, "Station_Microondas Gourmet", "station_microondas", new Vector2Int(22, 5));

                foreach (GridObject item in FindComponentsInScene<GridObject>(scene))
                {
                    if (item == null || item.furnitureData == null) continue;
                    for (int y = item.gridPosition.y; y < item.gridPosition.y + item.CurrentSizeY; y++)
                    {
                        bool insideKitchenColumns = item.gridPosition.x < 24 && item.gridPosition.x + item.CurrentSizeX > 8;
                        Assert.That(insideKitchenColumns && y >= 2 && y <= 4, Is.False,
                            $"'{item.name}' invade el corredor central en y={y}.");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RestaurantScene_UsesZipBasicPackPropsFromCanonicalReference()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                AssertSpritePath(FindInScene(scene, "Prop_DishRack"), DishRackPath);
                AssertSpritePath(FindInScene(scene, "Prop_Prep_CuttingBoard"), CuttingBoardPath);
                AssertSpritePath(FindInScene(scene, "Prop_Prep_ChefKnife"), ChefKnifePath);
                AssertSpritePath(FindInScene(scene, "Prop_Prep_IngredientContainers"), IngredientContainersPath);
                AssertSpritePath(FindInScene(scene, "Prop_Prep_StandMixer"), StandMixerPath);
                AssertSpritePath(FindInScene(scene, "Prop_CookingPot"), LiddedPotPath);
                GameObject pantry = FindInScene(scene, "Prop_PantryShelf");
                Assert.That(pantry == null || !pantry.activeInHierarchy,
                    "La estantería duplicada debe estar ausente o desactivada para no tapar el molino.");

                Assert.That(FindInScene(scene, "Prop_SpiceShelf_Low"), Is.Not.Null);
                Assert.That(FindInScene(scene, "Prop_DishCounterBase"), Is.Not.Null);
                Assert.That(FindInScene(scene, "Prop_Plant_Wash"), Is.Not.Null);
                Assert.That(FindInScene(scene, "Prop_Plant_Storage"), Is.Not.Null);
                Assert.That(FindInScene(scene, "Prop_Plant_Dispatch"), Is.Not.Null);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void IndependentDishRack_RemainsOnModularPresentationPipeline()
        {
            FurnitureSO rack = Resources.Load<FurnitureSO>("Furniture/kitchen_dish_rack");
            Assert.That(rack, Is.Not.Null);
            Assert.That(rack.useKitchenModules, Is.True);
            Assert.That(KitchenModuleRules.IsKitchen(rack), Is.True);
            Assert.That(KitchenModuleRules.Dimensions(rack), Is.EqualTo(Vector2Int.one));
        }

        [Test]
        public void RestaurantScene_InitialTables_UseHumbleWoodTables()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                var tables = FindComponentsInScene<Table>(scene);
                Assert.AreEqual(4, tables.Length);
                Assert.AreEqual(16, FindComponentsInScene<Chair>(scene).Length);
                foreach (var spec in DiningLayoutPlan.Tables)
                {
                    var table = FindInScene(scene, $"Table_{spec.origin.x}_{spec.origin.y}").GetComponent<Table>();
                    Assert.AreEqual("table_wood", table.furnitureData.furnitureID);
                    Assert.AreEqual(4, table.chairs.Count);
                    foreach (var seat in DiningLayoutPlan.Chairs)
                    {
                        if (seat.tableId != spec.id) continue;
                        var chair = FindInScene(scene, seat.id).GetComponent<Chair>();
                        Assert.AreSame(table, chair.attachedTable);
                        CollectionAssert.Contains(table.chairs, chair);
                        Assert.AreEqual(seat.cell, chair.gridPosition);
                        Assert.AreEqual("chair_wood", chair.furnitureData.furnitureID);
                        Assert.AreEqual(DiningLayoutPlan.RotationDegreesFor(seat.side), chair.rotationDegrees);
                        if (seat.side != DiningLayoutPlan.ChairSide.South && seat.side != DiningLayoutPlan.ChairSide.North) continue;
                        bool south = seat.side == DiningLayoutPlan.ChairSide.South;
                        var sr = chair.GetComponent<SpriteRenderer>();
                        Assert.AreEqual(south ? "chair_wood_back" : "chair_wood", sr.sprite.name);
                        float separation = chair.transform.position.y - table.transform.position.y;
                        Assert.That(separation, Is.EqualTo(south ? -1.1875f : 1.0625f).Within(0.001f));
                    }
                }

                FurnitureSO tableWood = Resources.Load<FurnitureSO>("Furniture/table_wood");
                Assert.That(tableWood, Is.Not.Null, "Furniture/table_wood debe existir en Resources/Furniture.");
                Assert.That(tableWood.furnitureID, Is.EqualTo("table_wood"));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RestaurantScene_InteriorEntranceAndLockedRooms()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                var hud = FindInScene(scene, "HUD").GetComponent<HUDController>();
                Assert.IsNotNull(hud.openCloseButton);
                Assert.AreEqual("tutorial_pointer_arrow", hud.tutorialPointer.name);
                Assert.IsFalse(FindInScene(scene, "Entrance_Archway").activeSelf);
                var doors = FindInScene(scene, "Entrance_DoubleDoors");
                Assert.AreEqual("door_restaurant_double", doors.GetComponent<SpriteRenderer>().sprite.name);
                Assert.IsTrue(doors.GetComponent<BoxCollider2D>().isTrigger);
                var wall = FindInScene(scene, "Entrance_InteriorWall").GetComponent<SpriteRenderer>();
                Assert.AreEqual(new Vector2(4, 2), wall.size);
                Assert.AreSame(FindInScene(scene, "Wall_Top_Left").GetComponent<SpriteRenderer>().sprite, wall.sprite);
                Assert.LessOrEqual(doors.GetComponent<SpriteRenderer>().bounds.max.y, 6f);
                foreach (var pair in new[] { ("exp_market", "decor_planter_se"), ("exp_crops", "decor_painting_west") })
                {
                    var sign = FindInScene(scene, "ExpansionSign_" + pair.Item1).GetComponent<SpriteRenderer>();
                    var decor = FindInScene(scene, pair.Item2).GetComponent<SpriteRenderer>();
                    Assert.IsFalse(sign.bounds.Intersects(decor.bounds), pair.Item1);
                }
                foreach (var name in new[] { "Room_Terraza", "Room_Huerto" })
                {
                    var room = FindInScene(scene, name).GetComponent<RestaurantExpansionRoom>();
                    CollectionAssert.Contains(room.hiddenWhileLocked, FindInScene(scene, name + "_Floor").GetComponent<SpriteRenderer>());
                    if (name == "Room_Huerto")
                    {
                        var plots = FindComponentsInScene<VillaDelChef.Farming.CropPlot>(scene);
                        Assert.AreEqual(6, plots.Length);
                        foreach (var plot in plots) CollectionAssert.Contains(room.hiddenWhileLocked, plot.plotBaseRenderer);
                    }
                    foreach (var visual in room.hiddenWhileLocked) Assert.IsFalse(visual.enabled, visual.name);
                    room.ApplyLockState(true, notifyCamera: false);
                    foreach (var visual in room.hiddenWhileLocked) Assert.IsTrue(visual.enabled, visual.name);
                    room.ApplyLockState(false, notifyCamera: false);
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject FindInScene(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform candidate in transforms)
                {
                    if (candidate.name == objectName) return candidate.gameObject;
                }
            }

            return null;
        }

        private static T[] FindComponentsInScene<T>(Scene scene) where T : Component
        {
            var components = new List<T>();
            foreach (GameObject root in scene.GetRootGameObjects())
                components.AddRange(root.GetComponentsInChildren<T>(true));
            return components.ToArray();
        }

        private static GridObject AssertGridObject(Scene scene, string name, string furnitureID, Vector2Int gridPosition)
        {
            GameObject go = FindInScene(scene, name);
            Assert.That(go, Is.Not.Null, name);
            GridObject gridObject = go.GetComponent<GridObject>();
            Assert.That(gridObject, Is.Not.Null, name);
            Assert.That(gridObject.furnitureData, Is.Not.Null, name);
            Assert.That(gridObject.furnitureData.furnitureID, Is.EqualTo(furnitureID), name);
            Assert.That(gridObject.gridPosition, Is.EqualTo(gridPosition), name);
            Assert.That(go.transform.rotation, Is.EqualTo(Quaternion.identity), name);
            return gridObject;
        }

        [Test]
        public void RestaurantScene_IntegratedUtensilsStayHiddenAfterRepair()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                var names = new[] { "Prop_Prep_CuttingBoard", "Prop_Prep_ChefKnife", "Prop_CookingPot" };
                foreach (string name in names)
                {
                    var renderer = FindInScene(scene, name).GetComponent<SpriteRenderer>();
                    Assert.IsFalse(renderer.enabled, name);
                    renderer.enabled = true; // Simular una escena antigua.
                }
                VillaDelChef.EditorTools.ScenePositioningAndTilemapRepairEditor.ConfigureCanonicalKitchenSurfaceAnchors(scene);
                VillaDelChef.EditorTools.ScenePositioningAndTilemapRepairEditor.ConfigureCanonicalKitchenSockets(scene, out _);
                foreach (string name in names)
                    Assert.IsFalse(FindInScene(scene, name).GetComponent<SpriteRenderer>().enabled, name);
                Assert.IsTrue(FindInScene(scene, "Prop_Prep_StandMixer").GetComponent<SpriteRenderer>().enabled);
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void RestaurantScene_PrepPropsSitOnJoinedSteelAfterLayoutRestore()
        {
            Scene scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Additive);
            try
            {
                var build = FindComponentsInScene<BuildManager>(scene)[0];
                var prep = FindInScene(scene, "Station_Mesa de Preparacion").GetComponent<KitchenWorkSurface>();
                var dough = FindInScene(scene, "CraftingStation_Mesa de Amasado").GetComponent<GridObject>();
                var south = FindInScene(scene, "Station_MesonSur").GetComponent<KitchenWorkSurface>();
                var freezer = FindInScene(scene, "Station_Arcón Congelador").GetComponent<GridObject>();
                build.activeFurniture = new List<GridObject> { south, dough, prep, freezer };
                var pots = FindInScene(scene, "Prop_Prep_IngredientContainers").GetComponent<KitchenSurfaceAnchor>();
                var mixer = FindInScene(scene, "Prop_Prep_StandMixer").GetComponent<KitchenSurfaceAnchor>();
                // Simular la pérdida del anfitrión y el orden de un mesón recién creado.
                pots.host = mixer.host = null;
                prep.GetComponent<SpriteRenderer>().sortingOrder = 10;
                build.EnsureAllCountertopSupports();
                var steel = prep.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
                Assert.AreEqual("kitchen_worktop_der", steel.sprite.name);
                float pixel = steel.bounds.size.x / 64f;
                var wood = dough.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
                KitchenFurniturePresentation.Ensure(freezer);
                var cold = KitchenFurniturePresentation.DrawingBounds(freezer.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>());
                Assert.AreEqual(wood.bounds.max.x, steel.bounds.min.x, 0.001f);
                Assert.AreEqual(wood.bounds.max.y, steel.bounds.max.y, 0.001f);
                Assert.AreEqual(cold.min.x, steel.bounds.max.x, pixel);
                Assert.AreEqual(cold.max.y, steel.bounds.max.y, pixel);
                var board = steel.transform.Find("TablaConCuchillo").GetComponent<SpriteRenderer>();
                var lip = steel.transform.Find("CantoAcero").GetComponent<SpriteRenderer>();
                Assert.Greater(board.sortingOrder, steel.sortingOrder);
                Assert.AreEqual(steel.bounds.max.y - 12 * pixel, board.bounds.min.y, 0.001f);
                Assert.AreEqual(board.bounds.min.y, lip.bounds.max.y, 0.001f);
                float right = board.bounds.max.x;
                foreach (var (anchor, leftPx, rightPx, footPx) in new[] { (pots, 87, 502, 77), (mixer, 157, 422, 42) })
                {
                    var sr = anchor.GetComponent<SpriteRenderer>();
                    Assert.AreSame(prep.transform, anchor.host);
                    Assert.IsTrue(sr.enabled && !sr.forceRenderingOff);
                    Assert.AreEqual(steel.sortingLayerID, sr.sortingLayerID);
                    Assert.Greater(sr.sortingOrder, steel.sortingOrder);
                    Assert.That(sr.sprite.name, Does.EndWith("_back"));
                    Vector3 Ink(int x) => sr.transform.TransformPoint(
                        (new Vector2(x, footPx) - sr.sprite.pivot) / sr.sprite.pixelsPerUnit);
                    Assert.Greater(Ink(leftPx).x, right);
                    right = Ink(rightPx).x;
                    Assert.Less(right, steel.bounds.max.x);
                    Assert.That((steel.bounds.max.y - Ink(leftPx).y) / pixel, Is.InRange(8f, 11f));
                }
            }
            finally
            {
                KitchenRunContinuity.Clear();
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static void AssertSpritePath(GameObject go, string expectedPath)
        {
            Assert.That(go, Is.Not.Null, expectedPath);
            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            Assert.That(renderer, Is.Not.Null, go.name);
            Assert.That(renderer.sprite, Is.Not.Null, go.name);
            Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(expectedPath), go.name);
        }
    }
}
#endif
