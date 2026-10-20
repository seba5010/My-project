using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class TestVicunaCity : EditorWindow
{
    [MenuItem("Tools/Villa del Chef/Validar Ciudad Vicuña")]
    public static void ShowWindow()
    {
        GetWindow<TestVicunaCity>("Validar Ciudad Vicuña");
    }

    private void OnGUI()
    {
        GUILayout.Label("Validación de Ciudad Vicuña", EditorStyles.boldLabel);
        
        if (GUILayout.Button("Ejecutar Validación Completa"))
        {
            RunValidation();
        }
    }

    private void RunValidation()
    {
        // This would run our validation logic
        Debug.Log("Iniciando validación de Ciudad Vicuña...");
        
        // Check key assets
        CheckKeyAssets();
        
        Debug.Log("Validación completada.");
    }

    private void CheckKeyAssets()
    {
        // Check for key Vicuña assets
        string[] keyAssets = {
            "Floor/floor_vereda_vicuna",
            "Decorations/decor_torre_bauer", 
            "Decorations/street_lamp_vicuna",
            "Decorations/decor_arbol_pimiento",
            "Food/InUse/PreparedDishes/rec_completo_italiano"
        };

        foreach (string assetPath in keyAssets)
        {
            Sprite sprite = Resources.Load<Sprite>(assetPath);
            if (sprite != null)
            {
                Debug.Log($"✓ Asset encontrado: {assetPath} (PPU: {sprite.pixelsPerUnit}, FilterMode: {sprite.texture.filterMode})");
                
                // Validate PPU
                if (sprite.pixelsPerUnit == 16)
                {
                    Debug.Log($"  PPU correcto: {sprite.pixelsPerUnit}");
                }
                else
                {
                    Debug.LogWarning($"  PPU incorrecto: {sprite.pixelsPerUnit} (esperado: 16)");
                }
                
                // Validate FilterMode
                if (sprite.texture.filterMode == FilterMode.Point)
                {
                    Debug.Log($"  FilterMode correcto: Point");
                }
                else
                {
                    Debug.LogWarning($"  FilterMode incorrecto: {sprite.texture.filterMode} (esperado: Point)");
                }
            }
            else
            {
                Debug.LogError($"✗ Asset NO encontrado: {assetPath}");
            }
        }
    }
}