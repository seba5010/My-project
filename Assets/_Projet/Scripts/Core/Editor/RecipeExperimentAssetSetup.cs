#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>Prepara sprites Point y objetos reutilizables para fallos sin tocar recetas previas.</summary>
    public static class RecipeExperimentAssetSetup
    {
        private const string ResultsFolder = "Assets/_Projet/Resources/RecipeDiscovery/Results/";
        private const string IngredientsFolder = "Assets/_Projet/Resources/Ingredients/";

        [MenuItem("Villa del Chef/Experimentacion/Preparar lote 01")]
        public static void Configure()
        {
            var mapping = new (string image, string ingredientID, string displayName)[]
            {
                ("resultado_mezcla_extrana", "ing_mezcolanza_experimental", "Mezcolanza extraña"),
                ("resultado_masa_amorfa", "ing_masa_amorfa", "Masa amorfa"),
                ("resultado_masa_cruda", "ing_masa_cruda_experimental", "Masa cruda"),
                ("resultado_comida_quemada", "ing_comida_quemada_experimental", "Comida quemada"),
                ("resultado_plato_imperfecto", "ing_plato_imperfecto_experimental", "Plato imperfecto")
            };
            // También convierte a sprites los PNG que no crean un IngredientSO nuevo.
            foreach (string filename in new[]{"resultado_comida_podrida", "resultado_empanada_correcta"})
                PrepareSprite(ResultsFolder + filename + ".png");

            foreach (var entry in mapping)
            {
                var icon = PrepareSprite(ResultsFolder + entry.image + ".png");
                string path = IngredientsFolder + entry.ingredientID + ".asset";
                var data = AssetDatabase.LoadAssetAtPath<IngredientSO>(path);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<IngredientSO>();
                    data.ingredientID = entry.ingredientID;
                    data.ingredientName = entry.displayName;
                    data.description = "Resultado de un experimento fallido. No se puede vender como plato.";
                    data.category = IngredientCategory.Procesado;
                    data.buyPrice = 0;
                    data.sellPrice = 0;
                    data.isPerishable = false;
                    data.unlockLevel = 1;
                    AssetDatabase.CreateAsset(data,path);
                }
                data.icon = icon;
                EditorUtility.SetDirty(data);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[RecipeExperiment] Lote 01 listo: PNG Pixel/Point, sprites y 5 ingredientes de fracaso creados.");
        }

        private static Sprite PrepareSprite(string path)
        {
            if (!File.Exists(path)) { Debug.LogWarning("Falta el PNG del lote: "+path); return null; }
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 128;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
#endif
