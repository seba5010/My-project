#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Characters;
using VillaDelChef.PlayerInput;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Crea una copia de trabajo no destructiva de 02_Restaurant. Si el prototipo ya
    /// existe, sólo sincroniza su estructura; nunca vuelve a copiar ni borra la escena.
    /// </summary>
    public static class VicunaPrototypeSceneBuilder
    {
        public const string SourceScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        public const string PrototypeScenePath = "Assets/_Projet/Scenes/02_Restaurant_Vicuna2026_Prototype.unity";
        public const string WorldRootName = "Vicuna2026_World";

        private static readonly string[] LayerRoots =
        {
            "00_GeographicAnchors",
            "01_Ground",
            "02_Patrimony",
            "03_Vegetation",
            "04_StreetFurniture",
            "05_Buildings",
            "06_PedestrianNavigation",
            "07_StreetLighting",
            "08_RestaurantConnection",
            "09_DebugAndQA"
        };

        [MenuItem("Tools/Villa del Chef/Vicuña 2026/Create or Sync Safe Prototype")]
        public static void CreateOrSyncPrototype()
        {
            if (!File.Exists(SourceScenePath))
                throw new FileNotFoundException("No existe la escena funcional de origen.", SourceScenePath);

            if (!File.Exists(PrototypeScenePath))
            {
                if (!AssetDatabase.CopyAsset(SourceScenePath, PrototypeScenePath))
                    throw new IOException("Unity no pudo copiar la escena funcional al prototipo.");
                AssetDatabase.ImportAsset(PrototypeScenePath, ImportAssetOptions.ForceSynchronousImport);
            }

            Scene scene = EditorSceneManager.OpenScene(PrototypeScenePath, OpenSceneMode.Single);
            GameObject world = FindSceneObject(scene, WorldRootName) ?? new GameObject(WorldRootName);
            VicunaWorldCoordinateSystem coordinates = world.GetComponent<VicunaWorldCoordinateSystem>();
            if (coordinates == null) coordinates = world.AddComponent<VicunaWorldCoordinateSystem>();
            coordinates.RestorePrototypeAnchors();

            foreach (string layerName in LayerRoots)
                EnsureChild(world.transform, layerName);

            coordinates.SyncAnchorTransforms(world.transform.Find("00_GeographicAnchors"));
            EnsureLegacyGeneratorBlocker(scene);
            DisableLegacyPanorama(scene);
            ConfigureExploration(scene, coordinates);

            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene, PrototypeScenePath))
                throw new IOException("No se pudo guardar la escena prototipo.");
            AssetDatabase.SaveAssets();

            Debug.Log($"[VicunaPrototypeSceneBuilder] Prototipo seguro sincronizado: {PrototypeScenePath}. No se añadió a Build Settings.");
        }

        public static void BuildFromBatch()
        {
            CreateOrSyncPrototype();
        }

        private static void EnsureLegacyGeneratorBlocker(Scene scene)
        {
            GameObject blocker = FindSceneObject(scene, "[City_Vicuna_World]");
            if (blocker == null) blocker = new GameObject("[City_Vicuna_World]");

            VicunaCityWorldManager legacy = blocker.GetComponent<VicunaCityWorldManager>();
            if (legacy == null) legacy = blocker.AddComponent<VicunaCityWorldManager>();
            legacy.buildOnStart = false;
            legacy.build45POIMap = false;
            // Debe permanecer detectable por RestaurantBootstrap. Si el componente se
            // desactiva, una versión futura de la búsqueda podría ignorarlo y crear un
            // segundo gestor que sí reconstruya la maqueta antigua.
            legacy.enabled = true;
        }

        private static void DisableLegacyPanorama(Scene scene)
        {
            foreach (string objectName in new[] { "Scenery_Background", "Scenery_Left", "Scenery_Right" })
            {
                GameObject legacy = FindSceneObject(scene, objectName);
                if (legacy != null) legacy.SetActive(false);
            }
        }

        private static void ConfigureExploration(Scene scene, VicunaWorldCoordinateSystem coordinates)
        {
            Bounds worldBounds = coordinates.GetPlayableWorldBounds();
            Vector2 min = worldBounds.min;
            Vector2 max = worldBounds.max;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                PlayerController player = root.GetComponentInChildren<PlayerController>(true);
                if (player != null)
                {
                    player.walkBoundsMin = min;
                    player.walkBoundsMax = max;
                    player.moveSpeed = 1.8f;
                }

                CameraController2D camera = root.GetComponentInChildren<CameraController2D>(true);
                if (camera != null)
                {
                    camera.minBounds = min;
                    camera.maxBounds = max;
                    camera.minZoom = 4f;
                    camera.maxZoom = 12f;
                    camera.defaultZoom = 7.5f;
                }
            }
        }

        private static Transform EnsureChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);
            if (child != null) return child;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go.transform;
        }

        private static GameObject FindSceneObject(Scene scene, string name)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (Transform candidate in transforms)
                {
                    if (candidate.name == name) return candidate.gameObject;
                }
            }
            return null;
        }
    }
}
#endif
