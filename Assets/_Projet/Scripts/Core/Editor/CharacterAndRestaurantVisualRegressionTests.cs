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
                Assert.That(cart.transform.localScale, Is.EqualTo(Vector3.one * 0.25f));
                Assert.That(cart.transform.position, Is.EqualTo(new Vector3(7f, -10.5f, 0f)));

                SpriteRenderer renderer = cart.GetComponent<SpriteRenderer>();
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.sprite, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(ServiceCartPath));
                Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(32f));
                Assert.That(renderer.bounds.size.x, Is.LessThanOrEqualTo(2.01f));
                Assert.That(renderer.bounds.size.y, Is.LessThanOrEqualTo(2.01f));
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
                Assert.That(wasteBin.transform.localScale, Is.EqualTo(Vector3.one * 0.08f));
                Assert.That(wasteBin.transform.position, Is.EqualTo(new Vector3(-3.5f, -6.5f, 0f)));

                SpriteRenderer renderer = wasteBin.GetComponent<SpriteRenderer>();
                Assert.That(renderer, Is.Not.Null);
                Assert.That(renderer.sprite, Is.Not.Null);
                Assert.That(AssetDatabase.GetAssetPath(renderer.sprite), Is.EqualTo(WasteBinPath));
                Assert.That(renderer.sprite.pixelsPerUnit, Is.EqualTo(32f));
                Assert.That(renderer.bounds.size.x, Is.LessThanOrEqualTo(1.58f));
                Assert.That(renderer.bounds.size.y, Is.LessThanOrEqualTo(1.58f));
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
    }
}
#endif
