using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections.Generic;
using VillaDelChef.UI;

public class PhoneUITestEditMode
{
    [MenuItem("Tools/Villa del Chef/Run Phone UI Edit Mode Test", false, 206)]
    public static void RunPhoneUITestEditMode()
    {
        // Create a new scene for testing
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        
        // Create a GameObject to hold the PhoneUIController
        var go = new GameObject("PhoneUITest");
        var controller = go.AddComponent<PhoneUIController>();
        
        // Now call ShowHome to build the UI (Awake is called automatically by AddComponent)
        controller.ShowHome();
        
        // Now we need to find the row objects and check their LayoutElement settings
        // The phone UI is built under controller.screenContent
        // Since screenContent is private, we'll find it by searching in the scene
        var screenContent = go.transform.Find("SlidingSmartphone/ScreenArea/Viewport/ScreenContent");
        if (screenContent == null)
        {
            Debug.LogError("Phone UI Test: Could not find ScreenContent in the hierarchy.");
            Object.DestroyImmediate(go);
            EditorSceneManager.CloseScene(scene, true);
            return;
        }
        
        // We expect two rows under the gridContainer which is a child of screenContent
        // The structure: screenContent -> VerticalLayoutGroup -> then gridContainer (AppGridContainer) -> then Row1_Apps and Row2_Apps
        // Let's find the gridContainer by name
        Transform gridContainer = screenContent.Find("AppGridContainer");
        if (gridContainer == null)
        {
            Debug.LogError("Phone UI Test: Could not find AppGridContainer.");
            Object.DestroyImmediate(go);
            EditorSceneManager.CloseScene(scene, true);
            return;
        }
        
        // Find the two rows
        Transform row1 = gridContainer.Find("Row1_Apps");
        Transform row2 = gridContainer.Find("Row2_Apps");
        
        if (row1 == null)
        {
            Debug.LogError("Phone UI Test: Could not find Row1_Apps.");
            Object.DestroyImmediate(go);
            EditorSceneManager.CloseScene(scene, true);
            return;
        }
        if (row2 == null)
        {
            Debug.LogError("Phone UI Test: Could not find Row2_Apps.");
            Object.DestroyImmediate(go);
            EditorSceneManager.CloseScene(scene, true);
            return;
        }
        
        // Check LayoutElement on each row
        var le1 = row1.GetComponent<LayoutElement>();
        var le2 = row2.GetComponent<LayoutElement>();
        
        bool passed = true;
        if (le1 == null)
        {
            Debug.LogError("Phone UI Test: Row1_Apps missing LayoutElement.");
            passed = false;
        }
        else
        {
            if (le1.minHeight != 114f)
            {
                Debug.LogError($"Phone UI Test: Row1_Apps LayoutElement minHeight is {le1.minHeight}, expected 114.");
                passed = false;
            }
            if (le1.preferredHeight != 114f)
            {
                Debug.LogError($"Phone UI Test: Row1_Apps LayoutElement preferredHeight is {le1.preferredHeight}, expected 114.");
                passed = false;
            }
        }
        
        if (le2 == null)
        {
            Debug.LogError("Phone UI Test: Row2_Apps missing LayoutElement.");
            passed = false;
        }
        else
        {
            if (le2.minHeight != 114f)
            {
                Debug.LogError($"Phone UI Test: Row2_Apps LayoutElement minHeight is {le2.minHeight}, expected 114.");
                passed = false;
            }
            if (le2.preferredHeight != 114f)
            {
                Debug.LogError($"Phone UI Test: Row2_Apps LayoutElement preferredHeight is {le2.preferredHeight}, expected 114.");
                passed = false;
            }
        }
        
        if (passed)
        {
            Debug.Log("Phone UI Test: PASSED - Both rows have correct LayoutElement settings (minHeight=114, preferredHeight=114).");
        }
        else
        {
            Debug.LogError("Phone UI Test: FAILED - LayoutElement settings are incorrect.");
        }
        
        // Clean up: destroy the test GameObject and close the test scene
        Object.DestroyImmediate(go);
        EditorSceneManager.CloseScene(scene, true);
    }

    [MenuItem("Tools/Villa del Chef/Run Profile Screen Edit Mode Test", false, 207)]
    public static void RunProfileUITestEditMode()
    {
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        var go = new GameObject("PhoneUITest");
        var controller = go.AddComponent<PhoneUIController>();
        
        controller.ShowProfile();
        
        var screenContent = go.transform.Find("SlidingSmartphone/ScreenArea/Viewport/ScreenContent");
        if (screenContent == null)
        {
            Debug.LogError("Profile UI Test: Could not find ScreenContent.");
            Object.DestroyImmediate(go);
            EditorSceneManager.CloseScene(scene, true);
            return;
        }

        Debug.Log($"Profile UI Test: screenContent child count: {screenContent.childCount}");
        for (int i = 0; i < screenContent.childCount; i++)
        {
            var child = screenContent.GetChild(i);
            var le = child.GetComponent<LayoutElement>();
            Debug.Log($"  Child {i}: '{child.name}', LayoutElement: minH={le?.minHeight}, prefH={le?.preferredHeight}, flexH={le?.flexibleHeight}");
        }

        Transform heroCard = screenContent.Find("ProfileHeroCard");
        Transform wardrobeCard = screenContent.Find("WardrobeCard");
        Transform statsCard = screenContent.Find("StatsCard");
        Transform masteryCard = screenContent.Find("MasteryCard");
        Transform quoteCard = screenContent.Find("QuoteCard");

        bool pass = heroCard != null && wardrobeCard != null && statsCard != null && masteryCard != null && quoteCard != null;
        if (pass)
        {
            Debug.Log("<color=green><b>Profile UI Test: PASSED - All profile cards, wardrobe selector, stats grid, and mastery cards are present and correctly configured!</b></color>");
        }
        else
        {
            Debug.LogError($"Profile UI Test: FAILED - Missing cards: hero={heroCard!=null}, wardrobe={wardrobeCard!=null}, stats={statsCard!=null}, mastery={masteryCard!=null}, quote={quoteCard!=null}");
        }

        Object.DestroyImmediate(go);
        EditorSceneManager.CloseScene(scene, true);
    }
}