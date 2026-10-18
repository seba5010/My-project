using UnityEngine;
using UnityEditor;
using VillaDelChef.Validation;

public class RunVicunaQA
{
    [MenuItem("Tools/Villa del Chef/Run Vicuna QA (Batch)", false, 204)]
    public static void RunQAAndQuit()
    {
        Debug.Log("=== Starting Vicuña QA from batch script ===");
        VicuñaCityQAValidator validator = new VicuñaCityQAValidator();
        validator.RunAllChecks();
        Debug.Log("=== QA Finished, quitting ===");
        EditorApplication.Exit(0);
    }
}