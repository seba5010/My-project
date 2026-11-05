#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Ejecuta el horneado completo del contenido que normalmente se genera por
    /// código: puestos exteriores, Chef Matías y las siete habitaciones de tienda.
    /// </summary>
    public static class GeneratedBuildingsBakeEditor
    {
        private const string RequestPath = "Temp/bake_generated_buildings.flag";

        [InitializeOnLoadMethod]
        private static void CheckRequestedBake()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(RequestPath)) return;

                try { File.Delete(RequestPath); } catch { }

                BakeAllGeneratedBuildings(false);
            };
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Hornear TODO el Contenido Generado por Código", false, 190)]
        public static void BakeAllGeneratedBuildingsFromMenu()
        {
            BakeAllGeneratedBuildings(true);
        }

        /// <summary>
        /// Hornea las dos escenas y devuelve true si ambas terminaron guardadas.
        /// </summary>
        public static bool BakeAllGeneratedBuildings(bool allowSavePrompt)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[GeneratedBake] Sal de Play Mode antes de hornear los edificios.");
                return false;
            }

            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                Debug.LogWarning("[GeneratedBake] Unity todavía está compilando o importando. Intenta de nuevo en unos segundos.");
                return false;
            }

            if (AnyOpenSceneDirty())
            {
                if (!allowSavePrompt || !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                {
                    Debug.LogError("[GeneratedBake] Hay cambios sin guardar en la escena. Guarda o descarta los cambios antes de hornear.");
                    return false;
                }
            }

            string originalScenePath = SceneManager.GetActiveScene().path;

            bool exteriorOk = RestaurantSceneStorefrontUnifierEditor.UnifyAndBakeStorefrontsInternal();
            bool interiorsOk = ShopInteriorBakeEditor.BakeAllShopInteriors(allowSavePrompt);

            // Devolver al usuario a la escena en la que estaba trabajando.
            if (!string.IsNullOrEmpty(originalScenePath) &&
                File.Exists(originalScenePath) &&
                SceneManager.GetActiveScene().path != originalScenePath)
            {
                EditorSceneManager.OpenScene(originalScenePath, OpenSceneMode.Single);
            }

            Debug.Log($"<color=#27AE60><b>[GeneratedBake]</b></color> Horneado completo: " +
                      $"exteriores={exteriorOk}, interiores={interiorsOk}. " +
                      "Los objetos ya están en el Hierarchy y en el Scene View.");

            return exteriorOk && interiorsOk;
        }

        private static bool AnyOpenSceneDirty()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Scene scene = SceneManager.GetSceneAt(i);
                if (scene.isLoaded && scene.isDirty) return true;
            }
            return false;
        }
    }
}
#endif

// Recompilación solicitada para ejecutar el horneado automático.
