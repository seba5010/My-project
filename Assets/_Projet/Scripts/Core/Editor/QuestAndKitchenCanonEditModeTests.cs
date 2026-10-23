#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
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
