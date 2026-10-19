using UnityEngine;
using UnityEditor;
using System.Collections;
using VillaDelChef.UI;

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
        var controller = Object.FindAnyObjectByType<PhoneUIController>();
        if (controller != null)
        {
            var flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var canvas = typeof(PhoneUIController).GetField("phoneCanvas", flags)?.GetValue(controller) as Canvas;
            var panel = typeof(PhoneUIController).GetField("panel", flags)?.GetValue(controller) as RectTransform;
            var openedField = typeof(PhoneUIController).GetField("opened", flags);
            bool opened = openedField != null && (bool)openedField.GetValue(controller);

            if (canvas != null)
            {
                // Log some info
                Debug.Log("Phone UI Test: PhoneUIController found.");
                if (panel != null)
                {
                    Debug.Log("Phone UI Test: Panel scale: " + panel.localScale);
                    Debug.Log("Phone UI Test: Panel position: " + panel.anchoredPosition);
                }
                Debug.Log("Phone UI Test: Opened: " + opened);
                
                // Try to open the phone if not already opened
                if (!opened)
                {
                    controller.TogglePhone();
                    Debug.Log("Phone UI Test: Toggled phone to open.");
                }
                
                // Wait a bit more to let UI settle
                EditorApplication.update -= WaitForPhoneInit;
                EditorApplication.update += WaitForUIUpdate;
            }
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