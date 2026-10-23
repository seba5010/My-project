#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;
using VillaDelChef.Preservation;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CANON_VERIFICATION")]
    public class QuestAndKitchenCanonEditModeTests
    {
        [MenuItem("Tools/Villa del Chef/QA/Run Canon Tests Batch", priority = 25)]
        public static void RunCanonTestsBatch()
        {
            var suite = new QuestAndKitchenCanonEditModeTests();
            suite.QuestModal_IsAnchoredToTopRightCorner_AndNeverCentered();
            suite.Kitchen_CanonicalLayout_HallwayIsCompletelyUnoccupied();
            suite.Kitchen_All14CoreStations_ArePresentAndActive();
            suite.Kitchen_Canonical5Zones_FollowOfficialZonation();
            suite.Phone_HasMissionsViewAndIcon();

            var starterSuite = new KitchenStarterLayoutEditModeTests();
            starterSuite.SetUp();
            try
            {
                starterSuite.StarterSlots_StayInsideKitchen_AndNeverOverlap();
                starterSuite.Zones_UseEditableRoomBounds_AndNeverClassifyStreetAsKitchen();
            }
            finally
            {
                starterSuite.TearDown();
            }

            Debug.Log("<color=green>[CANON TESTS PASS] All 7 canon and starter layout tests PASSED successfully!</color>");
        }

        [Test]
        public void QuestModal_IsAnchoredToTopRightCorner_AndNeverCentered()
        {
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid(), "02_Restaurant scene must load successfully.");

            GameObject questModal = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr.gameObject.name == "QuestModal")
                    {
                        questModal = tr.gameObject;
                        break;
                    }
                }
                if (questModal != null) break;
            }

            Assert.IsNotNull(questModal, "QuestModal must exist in the scene hierarchy.");
            var rt = questModal.GetComponent<RectTransform>();
            Assert.IsNotNull(rt, "QuestModal must have a RectTransform.");

            // Rule 12 / R14: Must be anchored to the top-right corner, not centered
            Assert.AreEqual(new Vector2(1f, 1f), rt.anchorMin, "QuestModal anchorMin must be top-right (1, 1).");
            Assert.AreEqual(new Vector2(1f, 1f), rt.anchorMax, "QuestModal anchorMax must be top-right (1, 1).");
            Assert.AreEqual(new Vector2(1f, 1f), rt.pivot, "QuestModal pivot must be top-right (1, 1).");
            Assert.LessOrEqual(rt.sizeDelta.x, 500f, "QuestModal width must be compact (<= 500 px) to avoid blocking the kitchen/tables.");
        }

        [Test]
        public void Kitchen_CanonicalLayout_HallwayIsCompletelyUnoccupied()
        {
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // Central hallway rows: y = 2, 3, 4 (worldY = -9.5, -8.5, -7.5)
            // No station or kitchen appliance may be placed in this hallway
            var allStations = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Where(t => t.name.StartsWith("Station_") || t.name.StartsWith("CraftingStation_"))
                .ToList();

            foreach (var station in allStations)
            {
                float y = station.position.y;
                bool isInCentralHallway = (y > -10.0f && y < -7.0f);
                Assert.IsFalse(isInCentralHallway,
                    $"Station '{station.name}' at worldY={y} blocks the central hallway (y=2..4). It must be at the back row (worldY=-10.5) or front partition (worldY=-6.5).");
            }
        }

        [Test]
        public void Kitchen_All14CoreStations_ArePresentAndActive()
        {
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            string[] expectedStations = new string[]
            {
                "Station_Fregadero Doble",
                "Station_Cocina a Gas",
                "Station_Parrilla de Hierro",
                "Station_Horno a la Piedra",
                "Station_Horno Industrial",
                "Station_Freidora Profesional",
                "Station_Refrigerador Alto",
                "Station_Arcón Congelador",
                "CraftingStation_Mesa de Amasado",
                "Station_Mesa de Preparacion",
                "Station_Microondas Gourmet",
                "DeliveryCounter",
                "CraftingStation_Procesador Culinario",
                "CraftingStation_Molino de Grano"
            };

            var sceneObjectNames = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .Select(t => t.gameObject.name)
                .ToHashSet();

            foreach (var name in expectedStations)
            {
                bool exists = sceneObjectNames.Contains(name);
                if (!exists && name == "Station_Arcón Congelador")
                {
                    exists = sceneObjectNames.Contains("Station_Arc\xF3n Congelador");
                }
                Assert.IsTrue(exists, $"Required station '{name}' was not found in 02_Restaurant scene.");
            }
        }

        [Test]
        public void Kitchen_Canonical5Zones_FollowOfficialZonation()
        {
            string scenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Assert.IsTrue(scene.IsValid());

            // 1. Zona de Cocción y Despacho en Pared Sur (worldY <= -10.0f)
            string[] southWallStations = new string[]
            {
                "Station_Cocina a Gas",
                "Station_Freidora Profesional",
                "Station_Parrilla de Hierro",
                "Station_Horno Industrial",
                "Station_Horno a la Piedra",
                "DeliveryCounter"
            };

            // 2. Zona de Lavado, Preparación y Almacenamiento en Pared Norte (worldY >= -7.0f)
            string[] northWallStations = new string[]
            {
                "Station_Fregadero Doble",
                "CraftingStation_Procesador Culinario",
                "CraftingStation_Mesa de Amasado",
                "Station_Mesa de Preparacion",
                "Station_Arcón Congelador",
                "Station_Refrigerador Alto",
                "CraftingStation_Molino de Grano",
                "Station_Microondas Gourmet"
            };

            var allTrs = scene.GetRootGameObjects()
                .SelectMany(r => r.GetComponentsInChildren<Transform>(true))
                .ToList();

            foreach (var name in southWallStations)
            {
                var tr = allTrs.FirstOrDefault(t => t.gameObject.name == name);
                Assert.IsNotNull(tr, $"South station {name} missing.");
                float y = tr.position.y;
                Assert.LessOrEqual(y, -10.0f, $"South station {name} at y={y} must be at south wall (y <= -10.0).");
            }

            foreach (var name in northWallStations)
            {
                var tr = allTrs.FirstOrDefault(t => t.gameObject.name == name);
                if (tr == null && name == "Station_Arcón Congelador")
                {
                    tr = allTrs.FirstOrDefault(t => t.gameObject.name == "Station_Arc\xF3n Congelador");
                }

                Assert.IsNotNull(tr, $"North station {name} missing.");
                float y = tr.position.y;
                Assert.GreaterOrEqual(y, -7.0f, $"North station {name} at y={y} must be at north wall (y >= -7.0).");
            }
        }

        [Test]
        public void Phone_HasMissionsViewAndIcon()
        {
            var phoneObj = new GameObject("QA_Phone");
            var phone = phoneObj.AddComponent<PhoneUIController>();

            // View.Misiones enum check
            PhoneUIController.View view = PhoneUIController.View.Misiones;
            Assert.AreEqual(PhoneUIController.View.Misiones, view);

            // App icon exists in Resources
            var icon = Resources.Load<Sprite>("UI/Phone/icon_app_missions");
            Assert.IsNotNull(icon, "Resources/UI/Phone/icon_app_missions must exist.");

            Object.DestroyImmediate(phoneObj);
        }
    }
}
#endif
