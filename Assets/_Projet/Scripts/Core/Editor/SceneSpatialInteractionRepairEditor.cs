#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Farming;
using VillaDelChef.NPC;
using VillaDelChef.UI;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    public static class SceneSpatialInteractionRepairEditor
    {
        private const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";

        private static readonly Dictionary<string, (Vector2Int grid, Vector3 world)> VendorLayout =
            new Dictionary<string, (Vector2Int, Vector3)>(StringComparer.OrdinalIgnoreCase)
            {
                { "shop_marina", (new Vector2Int(1, 20), new Vector3(-18f, 21f, 0f)) },
                { "shop_bruno", (new Vector2Int(5, 20), new Vector3(-12f, 21f, 0f)) },
                { "shop_elena", (new Vector2Int(9, 20), new Vector3(-6f, 21f, 0f)) },
                { "shop_tomas", (new Vector2Int(13, 20), new Vector3(0f, 21f, 0f)) },
                { "shop_condimentos", (new Vector2Int(17, 20), new Vector3(6f, 21f, 0f)) },
                { "shop_amelia", (new Vector2Int(21, 20), new Vector3(12f, 21f, 0f)) },
                { "shop_sofia", (new Vector2Int(25, 20), new Vector3(18f, 21f, 0f)) }
            };

        [MenuItem("Tools/Villa del Chef/Repair/Aplicar reparación espacial e interacción", false, 6)]
        public static void ApplyFromMenu() => ApplyAndValidate();

        public static void ApplyFromBatch()
        {
            ApplyAndValidate();
            EditorApplication.Exit(0);
        }

        private static void ApplyAndValidate()
        {
            RestaurantSceneSetupEditor.RepairRestaurantSceneStations();
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            RepairHud(scene);
            RepairMarketAndBuildings(scene);
            RepairCropsAndSign(scene);
            RepairRoadOrientation(scene);
            RepairColliders(scene);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Validate(scene);
            PlazaRestaurantSceneBuilder.RewriteFromFunctionalRestaurant();
            Debug.Log("[SCENE_SPATIAL_REPAIR_PASS] Reparación aplicada y validada en restaurante y plaza.");
        }

        private static void RepairHud(Scene scene)
        {
            HUDController hud = FindAll<HUDController>(scene).FirstOrDefault();
            Assert.IsNotNull(hud, "Falta HUDController.");
            if (hud.storageButton == null)
            {
                Button source = hud.buildModeButton;
                Assert.IsNotNull(source, "Falta BuildBtn para crear el botón Almacén.");
                GameObject clone = UnityEngine.Object.Instantiate(source.gameObject, source.transform.parent);
                clone.name = "StorageBtn";
                foreach (Text label in clone.GetComponentsInChildren<Text>(true)) label.text = "ALMACÉN";
                hud.storageButton = clone.GetComponent<Button>();
            }
            hud.buildModeButton.interactable = true;
            hud.storageButton.interactable = true;
            EditorUtility.SetDirty(hud);
        }

        private static void RepairMarketAndBuildings(Scene scene)
        {
            foreach (VendorBuilding vendor in FindAll<VendorBuilding>(scene))
            {
                if (!VendorLayout.TryGetValue(vendor.shopID ?? string.Empty, out var slot)) continue;
                vendor.gridPosition = slot.grid;
                vendor.transform.position = slot.world;

                // La fachada completa es sólida: 4x5 con pivote inferior.
                BoxCollider2D facade = vendor.GetComponent<BoxCollider2D>();
                if (facade == null) facade = vendor.gameObject.AddComponent<BoxCollider2D>();
                facade.size = new Vector2(4f, 5f);
                facade.offset = new Vector2(0f, 2.5f);
                facade.isTrigger = false;

                EditorUtility.SetDirty(vendor);
                EditorUtility.SetDirty(vendor.transform);
                EditorUtility.SetDirty(facade);
            }

            foreach (Transform tr in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
            {
                if (!tr.name.StartsWith("Facade_", StringComparison.Ordinal)) continue;
                tr.position = new Vector3(tr.position.x, 21f, tr.position.z);
                EditorUtility.SetDirty(tr);
            }
        }

        private static void RepairCropsAndSign(Scene scene)
        {
            CropPlot[] plots = FindAll<CropPlot>(scene).OrderBy(p => p.transform.position.x).Take(3).ToArray();
            Vector2Int[] targets = { new Vector2Int(8, 17), new Vector2Int(13, 17), new Vector2Int(18, 17) };
            for (int i = 0; i < plots.Length; i++)
            {
                plots[i].gridPosition = targets[i];
                plots[i].transform.position = GridToWorld(targets[i], 2, 2);
                plots[i].name = $"CropPlot_{targets[i].x}_{targets[i].y}";
                EditorUtility.SetDirty(plots[i]);
            }

            foreach (ExpansionSign sign in FindAll<ExpansionSign>(scene))
            {
                if (sign.expansionData == null || sign.expansionData.expansionID != "exp_crops") continue;
                sign.transform.position = new Vector3(-13f, 7.5f, 0f);
                EditorUtility.SetDirty(sign.transform);
            }
        }

        private static void RepairRoadOrientation(Scene scene)
        {
            string[] horizontal = { "GabrielaMistral_Road", "Chacabuco_Road", "Infante_Road" };
            foreach (Transform tr in scene.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
            {
                if (Array.IndexOf(horizontal, tr.name) < 0) continue;
                tr.localRotation = Quaternion.Euler(0f, 0f, 90f);
                EditorUtility.SetDirty(tr);
            }
        }

        private static void RepairColliders(Scene scene)
        {
            foreach (GridObject obj in FindAll<GridObject>(scene))
            {
                if (!KitchenModuleRules.IsKitchen(obj.furnitureData)) continue;
                BoxCollider2D box = obj.GetComponent<BoxCollider2D>();
                if (box == null) continue;
                Vector2Int size = KitchenModuleRules.Dimensions(obj.furnitureData);
                box.size = new Vector2(size.x * 0.7f, Mathf.Min(0.62f, size.y * 0.34f));
                box.offset = new Vector2(0f, -size.y * 0.5f + box.size.y * 0.5f + 0.08f);
                EditorUtility.SetDirty(box);
            }
            CityPropColliderBootstrap.EnsureForScene(scene);
        }

        private static void ConfigureSpriteFootprint(BoxCollider2D box, SpriteRenderer renderer, float widthFactor, float maxHeight)
        {
            if (box == null || renderer == null || renderer.sprite == null) return;
            Bounds b = renderer.sprite.bounds;
            float h = Mathf.Clamp(b.size.y * 0.22f, 0.35f, maxHeight);
            box.size = new Vector2(Mathf.Max(0.8f, b.size.x * widthFactor), h);
            box.offset = new Vector2(b.center.x, b.min.y + h * 0.5f + 0.05f);
            EditorUtility.SetDirty(box);
        }

        private static void Validate(Scene scene)
        {
            HUDController hud = FindAll<HUDController>(scene).FirstOrDefault();
            Assert.IsNotNull(hud?.buildModeButton);
            Assert.IsNotNull(hud?.storageButton);
            Assert.IsTrue(hud.buildModeButton.interactable && hud.storageButton.interactable);

            VendorBuilding[] vendors = FindAll<VendorBuilding>(scene).Where(v => VendorLayout.ContainsKey(v.shopID ?? string.Empty)).ToArray();
            Assert.AreEqual(7, vendors.Length, "Deben existir exactamente siete puestos funcionales.");
            Assert.IsTrue(vendors.All(v => Mathf.Abs(v.transform.position.y - 21f) <= 0.05f),
                "Las siete fachadas deben formar una sola fila limpia en Y = 21.");
            int[] xs = vendors.Select(v => Mathf.RoundToInt(v.transform.position.x)).OrderBy(x => x).ToArray();
            CollectionAssert.AreEqual(new[] { -18, -12, -6, 0, 6, 12, 18 }, xs,
                "Las fachadas deben ocupar X = -18, -12, -6, 0, 6, 12, 18.");

            foreach (CropPlot plot in FindAll<CropPlot>(scene))
            {
                Assert.IsFalse(new RectInt(8, 1, 16, 6).Contains(plot.gridPosition), "No puede haber cultivos en cocina.");
                Assert.IsFalse(new RectInt(8, 7, 16, 9).Contains(plot.gridPosition), "No puede haber cultivos en comedor.");
            }
            Assert.IsNull(Find(scene, "Prop_PantryShelf"), "La estantería duplicada sobre el molino debe eliminarse.");
        }

        private static Vector3 GridToWorld(Vector2Int pos, int width, int height) =>
            new Vector3(-16f + pos.x + width * 0.5f, -12f + pos.y + height * 0.5f, 0f);

        private static T[] FindAll<T>(Scene scene) where T : Component => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

        private static GameObject Find(Scene scene, string name) => scene.GetRootGameObjects()
            .SelectMany(root => root.GetComponentsInChildren<Transform>(true))
            .FirstOrDefault(tr => tr.name == name)?.gameObject;
    }
}
#endif
