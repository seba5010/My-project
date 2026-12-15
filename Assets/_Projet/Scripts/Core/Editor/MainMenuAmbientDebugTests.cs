using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.EditorTests
{
    public class MainMenuAmbientDebugTests
    {
        [Test]
        public void Test_MainMenu_AmbientCharacters_AreActiveAndVisibleInSquare()
        {
            var scene = EditorSceneManager.OpenScene("Assets/_Projet/Scenes/01_MainMenu.unity", OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "01_MainMenu scene must be valid");

            var spawner = Object.FindFirstObjectByType<AmbientCharacterSpawner>();
            Assert.IsNotNull(spawner, "AmbientCharacterSpawner must exist in 01_MainMenu");

            Assert.IsTrue(spawner.enabled, "AmbientCharacterSpawner must be enabled in Main Menu");
            Assert.IsTrue(spawner.enableAmbientSpawning, "enableAmbientSpawning must be true");
            Assert.IsNotNull(spawner.ambientContainer, "ambientContainer must be assigned");

            // Initialize spawner
            spawner.InitializeSpawner();
            Assert.GreaterOrEqual(spawner.AvailableFriends.Count, 4, "Should have at least 4 eligible friends");
            Assert.GreaterOrEqual(spawner.predefinedPaths.Count, 4, "Should have at least 4 predefined pedestrian paths");

            // Verify all waypoints are in the visible plaza (Y >= -340, above the StartPrompt at -380)
            foreach (var path in spawner.predefinedPaths)
            {
                Assert.IsNotNull(path);
                Assert.GreaterOrEqual(path.waypoints.Count, 2, $"Path '{path.pathName}' must have at least 2 waypoints");
                foreach (var wp in path.waypoints)
                {
                    Assert.GreaterOrEqual(wp.position.y, -340f, $"Waypoint {wp.position} in '{path.pathName}' must be above -340f (in visible plaza, not hidden behind UI prompt)");
                    Assert.LessOrEqual(wp.position.y, -100f, $"Waypoint {wp.position} in '{path.pathName}' must be below -100f (in plaza floor)");
                }

                // Verify no collision with obstacles
                Assert.IsTrue(path.ValidateRouteAgainstObstacles(spawner.obstacleZones, out string error), $"Path '{path.pathName}' must not intersect obstacles: {error}");
            }

            // Spawn ambient character
            bool spawned = spawner.TrySpawnAmbientCharacter();
            Assert.IsTrue(spawned, "TrySpawnAmbientCharacter must succeed");
            Assert.Greater(spawner.ActiveCount, 0, "Active actor count must be > 0");

            var actor = spawner.ActiveActors[0];
            Assert.IsNotNull(actor, "Spawned actor must not be null");
            Assert.IsTrue(actor.gameObject.activeInHierarchy, "Actor must be active in hierarchy");
            Assert.IsNotNull(actor.characterImage, "Actor must have characterImage");
            Assert.IsTrue(actor.characterImage.enabled, "CharacterImage must be enabled");
            Assert.IsNotNull(actor.characterImage.sprite, "CharacterImage must have an active sprite assigned");
            Assert.GreaterOrEqual(actor.AnchoredPosition.y, -340f, "Actor must be in the visible plaza area");
        }
    }
}
