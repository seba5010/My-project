using UnityEngine;
using UnityEditor;
using UnityEngine.SceneManagement;
using UnityEditor.SceneManagement;
using VillaDelChef.URBAN;
using VillaDelChef.Validation;

public class TestVicunaCitySetup
{
    [MenuItem("Tools/Villa del Chef/Urbanismo/Crear Escena de Test y Ejecutar QA", false, 204)]
    public static void CreateTestSceneAndRunQA()
    {
        // Create a new scene
        if (Application.isPlaying) return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        Scene testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        SceneManager.SetActiveScene(testScene);

        // Create a GameObject for the VicunaCityWorldManager
        GameObject go = new GameObject("VicunaCityWorldManager");
        VicunaCityWorldManager manager = go.AddComponent<VicunaCityWorldManager>();
        manager.buildOnStart = true;

        // Save the scene
        string path = "Assets/_Projet/Scenes/TestVicunaCity.unity";

        // Build the city (in edit mode)
        if (!Application.isPlaying)
        {
            manager.BuildOrRebuildCity(false);
        }

        EditorSceneManager.SaveScene(testScene, path);

        // Run the validation
        VicuñaCityQAValidator.RunQAFromMenu();

        Debug.Log("<color=#27AE60><b>[TestVicunaCitySetup]</b></color> Escena de test creada, ciudad construida y QA ejecutado.");
    }
}
