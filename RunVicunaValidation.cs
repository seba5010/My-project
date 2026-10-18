using UnityEngine;
using UnityEditor;
using VillaDelChef.Validation;

public class RunVicunaValidation
{
    [MenuItem("Tools/Villa del Chef/Run Vicuna Validation", false, 205)]
    public static void RunValidation()
    {
        Debug.Log("=== Starting Vicuña City Validation ===");
        VicuñaCityQAValidator validator = new VicuñaCityQAValidator();
        validator.RunAllChecks();
        Debug.Log("=== Validation Finished ===");
    }
    
    [MenuItem("Tools/Villa del Chef/Run Vicuna QA (Batch)", false, 206)]
    public static void RunQAAndQuit()
    {
        Debug.Log("=== Starting Vicuña QA from batch script ===");
        VicuñaCityQAValidator validator = new VicuñaCityQAValidator();
        validator.RunAllChecks();
        Debug.Log("=== QA Finished, quitting ===");
        EditorApplication.Exit(0);
    }
}