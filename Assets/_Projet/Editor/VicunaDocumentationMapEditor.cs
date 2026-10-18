using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.URBAN;

public static class VicunaDocumentationMapEditor
{
    public const string ScenePath = "Assets/_Projet/Scenes/04_Vicuna_Documentacion.unity";

    [MenuItem("Tools/Villa del Chef/Urbanismo/Abrir mapa del Word (45 lugares)", false, 205)]
    public static void OpenMap()
    {
        if (Application.isPlaying) { Debug.LogWarning("Salir de Play antes de abrir otra escena."); return; }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!File.Exists(ScenePath)) CreateScene();
        else EditorSceneManager.OpenScene(ScenePath);
    }

    public static void CreateScene()
    {
        if (File.Exists(ScenePath)) throw new IOException("Preserving existing documentation scene; open it instead.");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Vicuna_Word_Reference_Map").AddComponent<VicunaDocumentationMap>();
        Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
        EditorSceneManager.SaveScene(scene, ScenePath);
        Debug.Log("Mapa documental creado; Scene02 y Build Settings no modificados. Abrir Play para explorar.");
    }
}
