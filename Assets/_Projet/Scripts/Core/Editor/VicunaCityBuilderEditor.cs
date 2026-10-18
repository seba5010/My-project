using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Editor tool to instantiate, inspect, and reconstruct the complete City of Vicuña
    /// (Plaza Gabriela Mistral, 4 perimeter streets, landmarks, pepper trees, and suppliers)
    /// </summary>
    public static class VicunaCityBuilderEditor
    {
        [MenuItem("Tools/Villa del Chef/Urbanismo/Reconstruir Ciudad de Vicuña (Plaza y Calles)", false, 201)]
        public static void ReconstructCityInScene()
        {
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
    }
}
