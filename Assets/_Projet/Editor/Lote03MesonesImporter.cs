#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    // Configuracion no destructiva para 3 nuevas texturas; no toca PNG preexistentes.
    public class Lote03MesonesImporter : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/_Projet/Art/Furniture/Kitchen/Stations/Lote03/")) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = TextureImporterType.Sprite;
            t.spriteImportMode = SpriteImportMode.Single;
            t.spritePixelsPerUnit = 32;
            t.filterMode = FilterMode.Point;
            t.mipmapEnabled = false;
            t.textureCompression = TextureImporterCompression.Uncompressed;
            t.alphaIsTransparency = true;
            t.wrapMode = TextureWrapMode.Clamp;
            t.spritePivot = new Vector2(.5f, .5f);
        }
    }
}
#endif
