#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    /// <summary>Importa los elementos visuales coleccionables del Lote 03 sin cambiar escenas ni recetas.</summary>
    public static class RecipeBookCollectiblesSetup
    {
        private const string Folder = "Assets/_Projet/Resources/UI/Phone/RecipeBook/Collectibles/";
        private static readonly string[] Files =
        {
            "l03_hoja_receta", "l03_pergamino_antiguo", "l03_fragmento_1", "l03_fragmento_2",
            "l03_nota_pista", "l03_medalla_descubrimiento", "l03_sello_secreto", "l03_panel_progreso_fragmentos"
        };
        [MenuItem("Villa del Chef/Recetario/Lote 03 - Preparar hojas y sellos")]
        public static void Prepare()
        {
            int count=0;
            foreach (string name in Files)
            {
                var path = Folder + name + ".png";
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogWarning("[Lote03] No hay archivo " + path); continue; }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 128; // coherente con el AssetPostprocessor del recetario del Lote 02
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport(); count++;
            }
            AssetDatabase.Refresh();
            Debug.Log("[Lote03] Importados " + count + " sprites individuales de páginas, fragmentos y sellos.");
        }
    }
}
#endif
