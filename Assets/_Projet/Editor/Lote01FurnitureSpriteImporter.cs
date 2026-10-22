#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

/// <summary>
/// Lote 01: importa sprites NUEVOS, sin sustituir arte original ni tocar la escena.
/// Las mesas solo tienen vistas frontales de propuesta: NO se instalan automáticamente.
/// Las sillas incluyen frontal, posterior y perfil; 270° usa el flipX existente.
/// </summary>
public static class Lote01FurnitureSpriteImporter
{
    private const string Root = "Assets/_Projet/Art/Furniture/Lote01_DecoracionMesas/";
    private const string FurnitureResources = "Assets/_Projet/Resources/Furniture/";
    private static readonly string[] Files = {
        "table_wood_cloth_front", "table_wood_cloth_alt_front",
        "table_round_cloth_front", "table_round_cloth_alt_front",
        "chair_wood_cloth_front", "chair_wood_cloth_back", "chair_wood_cloth_side",
        "chair_cushion_red_front", "chair_cushion_red_back", "chair_cushion_red_side"
    };

    [MenuItem("Tools/Villa del Chef/Lote 01/1 - Configurar 10 PNG")]
    public static void ConfigureSprites()
    {
        int imported = 0;
        foreach (var name in Files)
        {
            string path = Root + name + ".png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) { Debug.LogError("Falta sprite del lote 01: " + path); continue; }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // Imagen de 256 px, objeto visible ~170-220 px. 128 PPU aproxima la escala
            // del mobiliario original a 32 PPU; VERIFICAR en Play antes de aprobar.
            importer.spritePixelsPerUnit = 128;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.spritePivot = new Vector2(0.5f, 0.5f);
            importer.SaveAndReimport();
            imported++;
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[Lote01] {imported}/{Files.Length} sprites configurados. Ningún mueble original ha sido sustituido.");
    }

    [MenuItem("Tools/Villa del Chef/Lote 01/2 - Crear SOLO variantes de silla")]
    public static void CreateChairVariants()
    {
        ConfigureSprites();
        CreateChairVariant("chair_wood", "chair_wood_cojin_lote01", "Silla de madera con cojín marfil", "chair_wood_cloth");
        CreateChairVariant("chair_cushion", "chair_cushion_rojo_lote01", "Silla tapizada roja de restaurante", "chair_cushion_red");
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[Lote01] Variantes opcionales de silla creadas; catálogo y partida inicial SIN cambios.");
    }

    private static void CreateChairVariant(string sourceId, string targetId, string title, string spriteStem)
    {
        var source = AssetDatabase.LoadAssetAtPath<FurnitureSO>(FurnitureResources + sourceId + ".asset");
        if (source == null) { Debug.LogError("Falta SO original de silla: " + sourceId); return; }
        var front = AssetDatabase.LoadAssetAtPath<Sprite>(Root + spriteStem + "_front.png");
        var back = AssetDatabase.LoadAssetAtPath<Sprite>(Root + spriteStem + "_back.png");
        var side = AssetDatabase.LoadAssetAtPath<Sprite>(Root + spriteStem + "_side.png");
        if (front == null || back == null || side == null) {
            Debug.LogError("Faltan vistas de silla: " + targetId); return;
        }
        string path = FurnitureResources + targetId + ".asset";
        if (AssetDatabase.LoadAssetAtPath<FurnitureSO>(path) != null) {
            Debug.Log("[Lote01] Variante existente conservada (no sobrescrita): " + path); return;
        }
        var variant = Object.Instantiate(source);
        variant.name = targetId;
        variant.furnitureID = targetId;
        variant.furnitureName = title;
        variant.shopIcon = front;
        variant.spriteFront = front;
        variant.spriteBack = back;
        variant.spriteSideRight = side;
        variant.spriteSideLeft = null; // la rotación oeste reutiliza lado derecho con flipX
        // No tocar costs, tamaño, categoría, colisiones, desbloqueo, ni reglas de zona.
        AssetDatabase.CreateAsset(variant, path);
    }

    [MenuItem("Tools/Villa del Chef/Lote 01/3 - Validar PNG y datos")]
    public static void Validate()
    {
        int pass = 0;
        foreach (var name in Files)
        {
            var path = Root + name + ".png";
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            bool ok = tex != null && tex.width == 256 && tex.height == 256
                && sprite != null && importer != null && importer.spritePixelsPerUnit == 128;
            if (ok) pass++; else Debug.LogError("[Lote01] INVALID: " + path);
        }
        Debug.Log($"[Lote01] {pass}/{Files.Length} PNG validados (inspección en escena pendiente).");
    }
}
#endif
