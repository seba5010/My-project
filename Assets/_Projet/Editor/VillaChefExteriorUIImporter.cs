#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Contrato de importación exclusivo para VillaChef_Menus_Externos_Descarga.
/// Mantiene el canon del proyecto (PPU 16) y configura los bordes 9-slice
/// declarados por el manifiesto del paquete.
/// </summary>
public sealed class VillaChefExteriorUIImporter : AssetPostprocessor
{
    internal const string Prefix = "Assets/_Projet/Art/UI/MenusExternos/";

    public override int GetPostprocessOrder() => 1000;

    private void OnPreprocessTexture()
    {
        string normalized = assetPath.Replace('\\', '/');
        if (!normalized.StartsWith(Prefix, StringComparison.Ordinal)) return;

        var importer = (TextureImporter)assetImporter;
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.spritePixelsPerUnit = 16f;
        var settings = new TextureImporterSettings();
        importer.ReadTextureSettings(settings);
        settings.spriteMeshType = SpriteMeshType.FullRect;
        importer.SetTextureSettings(settings);
        importer.filterMode = FilterMode.Point;
        importer.mipmapEnabled = false;
        importer.wrapMode = TextureWrapMode.Clamp;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.maxTextureSize = 4096;

        if (normalized.Contains("_9slice", StringComparison.Ordinal))
        {
            float border = ResolveBorder(normalized);
            importer.spriteBorder = new Vector4(border, border, border, border);
        }
    }

    internal static float ResolveBorder(string path)
    {
        if (path.Contains("/02_Botones_9Slice/", StringComparison.Ordinal)) return 24f;
        if (path.Contains("/03_Ventanas_Paneles_9Slice/", StringComparison.Ordinal)) return 24f;
        if (path.Contains("/04_HUD_Comandas/", StringComparison.Ordinal))
            return path.Contains("_pista_", StringComparison.Ordinal) ||
                   path.Contains("_relleno_", StringComparison.Ordinal) ? 12f : 20f;
        if (path.Contains("/05_Cocina_Experimentos/", StringComparison.Ordinal))
            return path.Contains("/estado_", StringComparison.Ordinal) ? 16f : 20f;
        if (path.Contains("/06_Construccion_Tiendas/", StringComparison.Ordinal)) return 18f;
        if (path.Contains("/07_Dialogos_Tutorial/", StringComparison.Ordinal)) return 20f;
        if (path.Contains("/09_Decoracion_Estados/", StringComparison.Ordinal))
            return path.Contains("/separador_", StringComparison.Ordinal) ? 12f : 24f;
        return 24f;
    }
}
#endif
