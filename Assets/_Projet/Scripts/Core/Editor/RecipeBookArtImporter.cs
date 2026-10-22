#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
namespace VillaDelChef.Editor
{
    public sealed class RecipeBookArtImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Projet/Resources/UI/Phone/RecipeBook/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.spritePixelsPerUnit = 128;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
        }
        [MenuItem("Villa del Chef/Recetario/Preparar sprites")]
        public static void ImportRecipeBookSprites()
        {
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] {
                "Assets/_Projet/Resources/UI/Phone/RecipeBook"});
            foreach (string guid in guids)
                AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid), ImportAssetOptions.ForceUpdate);
            AssetDatabase.Refresh();
            Debug.Log("[Recetario] " + guids.Length + " texturas importadas como sprites Point/128 PPU.");
        }
    }
}
#endif
