using UnityEngine;

public class TestAssetLoader : MonoBehaviour
{
    private void Awake()
    {
        Debug.Log("=== Testing Asset Loading ===");
        
        // Test loading some key Vicuña assets
        Sprite vereda = Resources.Load<Sprite>("Floor/floor_vereda_vicuna");
        Sprite pimiento = Resources.Load<Sprite>("Decorations/decor_arbol_pimiento");
        Sprite bauer = Resources.Load<Sprite>("Decorations/decor_torre_bauer");
        Sprite iglesia = Resources.Load<Sprite>("Exterior/facade_iglesia_inmaculada_vicuna");
        Sprite municipalidad = Resources.Load<Sprite>("Exterior/facade_municipalidad_vicuna");
        Sprite completo = Resources.Load<Sprite>("Food/InUse/PreparedDishes/rec_completo_italiano");
        
        LogSpriteInfo("Vereda Vicuña", vereda);
        LogSpriteInfo("Árbol Pimiento", pimiento);
        LogSpriteInfo("Torre Bauer", bauer);
        LogSpriteInfo("Iglesia", iglesia);
        LogSpriteInfo("Municipalidad", municipalidad);
        LogSpriteInfo("Completo Italiano", completo);
        
        // Test PPU specifically
        if (vereda != null)
        {
            Debug.Log($"Vereda PPU: {vereda.pixelsPerUnit} (expected: 16)");
        }
        
        if (pimiento != null)
        {
            Debug.Log($"Pimiento PPU: {pimiento.pixelsPerUnit} (expected: 16)");
            Debug.Log($"Pimiento FilterMode: {pimiento.texture.filterMode} (expected: Point)");
        }
        
        Debug.Log("=== Asset Loading Test Complete ===");
    }
    
    private void LogSpriteInfo(string name, Sprite sprite)
    {
        if (sprite != null)
        {
            Debug.Log($"{name}: Loaded successfully - PPU: {sprite.pixelsPerUnit}, Size: {sprite.texture.width}x{sprite.texture.height}");
        }
        else
        {
            Debug.LogWarning($"{name}: FAILED TO LOAD");
        }
    }
}