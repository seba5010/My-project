using UnityEngine;
using UnityEditor;
using System.Collections;

public class PhoneTest
{
    [MenuItem("Tools/Villa del Chef/Test Phone UI (Play Mode)", false, 205)]
    public static void RunPhoneTest()
    {
        // Enter play mode
        EditorApplication.isPlaying = true;
        
        // Wait a bit for initialization
        EditorApplication.update += WaitForPhoneInit;
    }

    private static void WaitForPhoneInit()
    {
        // Check if PhoneUIController instance exists and is initialized
        var controller = Object.FindObjectOfType<PhoneUIController>();
        if (controller != null && controller.phoneCanvas != null)
        {
            // Log some info
            Debug.Log("Phone UI Test: PhoneUIController found.");
            Debug.Log("Phone UI Test: Panel scale: " + controller.panel.localScale);
            Debug.Log("Phone UI Test: Panel position: " + controller.panel.anchoredPosition);
            Debug.Log("Phone UI Test: Opened: " + controller.opened);
            
            // Try to open the phone if not already opened
            if (!controller.opened)
            {
                controller.TogglePhone();
                Debug.Log("Phone UI Test: Toggled phone to open.");
            }
            
            // Wait a bit more to let UI settle
            EditorApplication.update -= WaitForPhoneInit;
            EditorApplication.update += WaitForUIUpdate;
        }
    }

    private static void WaitForUIUpdate()
    {
        // Wait a few frames then exit play mode
        EditorApplication.update -= WaitForUIUpdate;
        // Wait 2 seconds then exit play mode and quit Unity
        EditorApplication.delayCall += () =>
        {
            EditorApplication.isPlaying = false;
            Debug.Log("Phone UI Test: Exiting play mode.");
            // Quit Unity after a short delay to ensure logs are flushed
            EditorApplication.delayCall += () =>
            {
                EditorApplication.Exit(0);
            };
        };
    }
}