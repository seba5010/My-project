#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Migración canónica de 02_Restaurant_Plaza.
    ///
    /// La antigua herramienta creaba una escena vacía y horneaba la maqueta urbana
    /// procedural de 28x28. La escena de compatibilidad ahora parte siempre del
    /// restaurante funcional, que ya contiene su acceso y entorno adyacente. La primera
    /// ejecución conserva la maqueta anterior en Scenes/Legacy y mantiene el .meta/GUID
    /// de la ruta usada por Build Settings.
    /// </summary>
    public static class PlazaRestaurantSceneBuilder
    {
        public const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant_Plaza.unity";
        public const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        public const string LegacyDirectory = "Assets/_Projet/Scenes/Legacy";
        public const string LegacyScenePath = LegacyDirectory + "/02_Restaurant_Plaza_Legacy_v330.unity";
        private const string ExpectedPlazaGuid = "f165e67f5fc78ef4aa68a3038dafbd51";

        [MenuItem("Tools/Villa del Chef/Urbanismo/Sincronizar Plaza con Restaurante Funcional", false, 210)]
        public static void CreatePlazaRestaurantScene()
        {
            RewriteFromFunctionalRestaurant();
        }

        public static void RewriteFromFunctionalRestaurant()
        {
            if (!File.Exists(RestaurantScenePath))
                throw new FileNotFoundException("No existe la escena funcional de restaurante.", RestaurantScenePath);

            EnsureLegacyArchive();
            EnsureTargetGuidBeforeRewrite();

            Scene source = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            ValidateFunctionalCore(source);
            if (!EditorSceneManager.SaveScene(source, ScenePath, true))
                throw new IOException("Unity no pudo guardar la copia funcional sobre 02_Restaurant_Plaza.");

            AssetDatabase.ImportAsset(ScenePath, ImportAssetOptions.ForceSynchronousImport);
            EnsureTargetGuidBeforeRewrite();

            Scene migrated = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ValidateFunctionalCore(migrated);
            EditorSceneManager.SaveScene(migrated);
            AssetDatabase.SaveAssets();

            Debug.Log(
                "[PlazaRestaurantSceneBuilder] 02_Restaurant_Plaza ahora replica la base funcional " +
                "de 02_Restaurant. La maqueta anterior permanece en " + LegacyScenePath + ".");
        }

        public static void RewriteFromBatch()
        {
            RewriteFromFunctionalRestaurant();
        }

        private static void EnsureLegacyArchive()
        {
            if (File.Exists(LegacyScenePath)) return;
            if (!File.Exists(ScenePath))
                throw new FileNotFoundException("No existe la escena legacy que debe preservarse.", ScenePath);

            EnsureAssetFolder("Assets/_Projet/Scenes", "Legacy");
            if (!AssetDatabase.CopyAsset(ScenePath, LegacyScenePath))
                throw new IOException("No se pudo archivar la escena legacy antes de la migración.");
            AssetDatabase.ImportAsset(LegacyScenePath, ImportAssetOptions.ForceSynchronousImport);
        }

        private static void EnsureTargetGuidBeforeRewrite()
        {
            string guid = AssetDatabase.AssetPathToGUID(ScenePath);
            if (!string.Equals(guid, ExpectedPlazaGuid, System.StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException(
                    $"El GUID de 02_Restaurant_Plaza cambió: esperado {ExpectedPlazaGuid}, actual {guid}.");
        }

        private static void ValidateFunctionalCore(Scene scene)
        {
            RequireSceneObject(scene, "Main Camera");
            RequireSceneObject(scene, "PlayerAvatar_Chef");
            RequireSceneObject(scene, "Entrance_DoubleDoors");

            if (Object.FindAnyObjectByType<VillaDelChef.Core.RestaurantBootstrap>(FindObjectsInactive.Include) == null)
                throw new InvalidDataException(
                    "La escena migrada no contiene el componente funcional RestaurantBootstrap.");

            if (FindSceneObject(scene, "Vicuna2026_World") != null)
                Debug.LogWarning("[PlazaRestaurantSceneBuilder] La escena contiene la raíz prototipo; se conserva sin promoverla automáticamente.");
        }

        private static void RequireSceneObject(Scene scene, string objectName)
        {
            if (FindSceneObject(scene, objectName) == null)
                throw new InvalidDataException($"La escena migrada no contiene el objeto funcional requerido: {objectName}.");
        }

        private static GameObject FindSceneObject(Scene scene, string objectName)
        {
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Transform candidate in root.GetComponentsInChildren<Transform>(true))
                {
                    if (candidate.name == objectName) return candidate.gameObject;
                }
            }
            return null;
        }

        private static void EnsureAssetFolder(string parent, string child)
        {
            string path = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, child);
        }
    }
}
#endif
