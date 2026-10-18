using UnityEngine;
using UnityEditor;
using VillaDelChef.URBAN;

public class SetupVicunaTestScene
{
    [MenuItem("Tools/Villa del Chef/Urbanismo/Configurar Escena de Prueba de Vicuña", false, 201)]
    public static void SetupTestScene()
    {
        // Get the active scene
        var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if (scene.path.EndsWith("TestVicunaQA.unity"))
        {
            // Create a GameObject for the city manager
            GameObject go = new GameObject("VicunaCityWorldManager");
            var manager = go.AddComponent<VicunaCityWorldManager>();
            manager.buildOnStart = true;

            // Set up a simple camera if none exists
            if (Camera.main == null)
            {
                GameObject camGo = new GameObject("MainCamera");
                camGo.AddComponent<Camera>();
                camGo.tag = "MainCamera";
                camGo.transform.position = new Vector3(0, 0, -10);
                camGo.transform.rotation = Quaternion.identity;
            }

            Debug.Log("<color=#27AE60><b>[SetupVicunaTestScene]</b></color> Escena de prueba configurada con VicunaCityWorldManager.");
        }
        else
        {
            Debug.LogWarning("<color=#E67E22><b>[SetupVicunaTestScene]</b></color> Por favor, abra la escena TestVicunaQA.unity antes de ejecutar este comando.");
        }
    }
}