using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Editor tool to instantiate, inspect, and reconstruct the complete City of Vicuña
    /// (Plaza Gabriela Mistral, 4 perimeter streets, landmarks, pepper trees, and suppliers)
    /// </summary>
    public static class VicunaCityBuilderEditor
    {
        [MenuItem("Tools/Villa del Chef/Urbanismo/Reconstruir Pavimento y Red de Calles de Vicuña (Completo)", false, 200)]
        public static void ReconstructFullPavementAndStreetsInRestaurantScene()
        {
            const string restaurantPath = "Assets/_Projet/Scenes/02_Restaurant.unity";
            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != restaurantPath)
            {
                scene = EditorSceneManager.OpenScene(restaurantPath, OpenSceneMode.Single);
            }

            VicunaCityWorldManager manager = Object.FindAnyObjectByType<VicunaCityWorldManager>();
            if (manager == null)
            {
                GameObject cityRoot = new GameObject("[City_Vicuna_World]");
                manager = cityRoot.AddComponent<VicunaCityWorldManager>();
                Undo.RegisterCreatedObjectUndo(cityRoot, "Create Vicuna City World");
            }

            manager.plazaOnly = false;
            manager.BuildOrRebuildCity(true);
            EditorUtility.SetDirty(manager.gameObject);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
            EditorSceneManager.SaveScene(manager.gameObject.scene);

            // Sincronizar automáticamente con 02_Restaurant_Plaza
            PlazaRestaurantSceneBuilder.RewriteFromFunctionalRestaurant();

            Debug.Log("<color=#27AE60><b>[VicunaCityBuilderEditor]</b></color> Reconstrucción canónica de pavimentos y red de calles de Vicuña completada y guardada en 02_Restaurant.unity y 02_Restaurant_Plaza.unity.");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Reconstruir Ciudad de Vicuña (Plaza y Calles)", false, 201)]
        public static void ReconstructCityInScene()
        {
            if (IsProtectedProductionScene(SceneManager.GetActiveScene()))
            {
                Debug.LogError(
                    "[VicunaCityBuilderEditor] Reconstrucción legacy bloqueada en escenas de producción. " +
                    "Use el prototipo Vicuña 2026 y su autoridad espacial; la maqueta 28x28 no puede regenerarse aquí.");
                return;
            }

            VicunaCityWorldManager manager = Object.FindAnyObjectByType<VicunaCityWorldManager>();
            if (manager == null)
            {
                GameObject cityRoot = new GameObject("[City_Vicuna_World]");
                manager = cityRoot.AddComponent<VicunaCityWorldManager>();
                Undo.RegisterCreatedObjectUndo(cityRoot, "Create Vicuna City World");
            }

            manager.BuildOrRebuildCity(true);
            EditorUtility.SetDirty(manager.gameObject);
            EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);

            Selection.activeGameObject = manager.gameObject;
            SceneView.FrameLastActiveSceneView();

            Debug.Log("<color=#27AE60><b>[VicunaCityBuilderEditor]</b></color> Reconstrucción urbana de Vicuña completada con éxito. Plaza Gabriela Mistral, Calles San Martín, Gabriela Mistral, Chacabuco y Arturo Prat listas.");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Limpiar Entorno Urbano de Vicuña", false, 202)]
        public static void ClearCityInScene()
        {
            if (IsProtectedProductionScene(SceneManager.GetActiveScene()))
            {
                Debug.LogError(
                    "[VicunaCityBuilderEditor] Limpieza legacy bloqueada en escenas de producción para proteger contenido manual y patrimonial.");
                return;
            }

            VicunaCityWorldManager manager = Object.FindAnyObjectByType<VicunaCityWorldManager>();
            if (manager != null)
            {
                manager.ClearCity();
                EditorUtility.SetDirty(manager.gameObject);
                EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
                Debug.Log("<color=#E67E22><b>[VicunaCityBuilderEditor]</b></color> Entorno urbano de Vicuña limpiado.");
            }
            else
            {
                Debug.LogWarning("[VicunaCityBuilderEditor] No se encontró ningún VicunaCityWorldManager en la escena activa.");
            }
        }

        internal static bool IsProtectedProductionScene(Scene scene)
        {
            return scene.IsValid() &&
                (scene.name == "02_Restaurant" ||
                 scene.name == "02_Restaurant_Plaza" ||
                 scene.name == "02_Restaurant_Vicuna2026_Prototype");
        }
    }
}
