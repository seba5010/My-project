using UnityEngine;
using UnityEditor;
using System.Collections.Generic;

public class AssetLoadTest
{
    [MenuItem("Tools/Villa del Chef/Urbanismo/Probar Carga de Assets", false, 205)]
    public static void TestAssetLoading()
    {
        List<string> testAssets = new List<string>
        {
            "Floor/floor_vereda_vicuna",
            "Decorations/decor_arbol_pimiento",
            "Decorations/decor_torre_bauer",
            "Exterior/facade_iglesia_inmaculada_vicuna",
            "Food/InUse/PreparedDishes/rec_completo_italiano"
        };

        Debug.Log("<color=#3498DB><b>[AssetLoadTest]</b></color> Iniciando prueba de carga de assets...");

        int loadedCount = 0;
        int totalCount = testAssets.Count;

        foreach (string assetPath in testAssets)
        {
            Sprite sprite = Resources.Load<Sprite>(assetPath);
            if (sprite != null)
            {
                Debug.Log($"<color=#2ECC71>✓</color> Asset cargado: {assetPath} (PPU: {sprite.pixelsPerUnit})");
                loadedCount++;
            }
            else
            {
                Debug.LogWarning($"<color=#E74C3C>✗</color> Asset NO encontrado: {assetPath}");
            }
        }

        Debug.Log($"<color=#3498DB><b>[AssetLoadTest]</b></color> Prueba completada: {loadedCount}/{totalCount} assets cargados correctamente.");

        if (loadedCount == totalCount)
        {
            Debug.Log("<color=#2ECC71><b>Todos los assets de prueba están disponibles.</b></color>");
        }
        else
        {
            Debug.LogWarning("<color=#F39C12><b>Algunos assets faltan. Verifique que los assets estén en las carpetas Resources correctas.</b></color>");
        }
    }
}