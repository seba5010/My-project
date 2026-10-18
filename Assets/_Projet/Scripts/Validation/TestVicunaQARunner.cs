using UnityEngine;
using VillaDelChef.Validation;

public class TestVicunaQARunner : MonoBehaviour
{
    void Awake()
    {
        Debug.Log("=== Starting Vicuña City QA Test ===");
        VicuñaCityQAValidator validator = new VicuñaCityQAValidator();
        validator.RunAllChecks();
        Debug.Log("=== QA Test Finished ===");
        
        // Auto-close after a moment for batch testing
        Invoke("QuitGame", 2.0f);
    }
    
    void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}