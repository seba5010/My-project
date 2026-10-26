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

            Assert.That(selectableCount, Is.EqualTo(29));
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
                Assert.That(characters, Has.Count.EqualTo(29));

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
                AssertGridObject(scene, "Station_Horno a la Piedra", "station_horno", new Vector2Int(17, 1));
                AssertGridObject(scene, "DeliveryCounter", "counter_delivery", new Vector2Int(20, 1));

                AssertGridObject(scene, "Station_Fregadero Doble", "station_fregadero", new Vector2Int(9, 5));
                AssertGridObject(scene, "CraftingStation_Procesador Culinario", "station_procesador", new Vector2Int(11, 5));
                AssertGridObject(scene, "CraftingStation_Mesa de Amasado", "station_mesaamasado", new Vector2Int(14, 5));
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
                var tables = Object.FindObjectsByType<Table>(FindObjectsInactive.Include);
                foreach (var table in tables)
                {
                    if (table.furnitureData != null)
                    {
                        Assert.That(table.furnitureData.furnitureID, Is.EqualTo("table_wood"),
                            $"La mesa '{table.name}' tiene '{table.furnitureData.furnitureID}', pero debe ser 'table_wood' (mobiliario inicial humilde).");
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
