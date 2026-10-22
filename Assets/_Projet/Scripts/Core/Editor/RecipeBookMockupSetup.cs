#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public static class RecipeBookMockupSetup
    {
        private const string Dir = "Assets/_Projet/Resources/RecipeBook/Presentation";

        [MenuItem("Villa del Chef/Recetario/Lote 06 - Crear perfiles iniciales")]
        public static void MakeProfiles()
        {
            System.IO.Directory.CreateDirectory(Dir);
            // Ejemplos de diseño: se guarda la presentación por ID y NO altera RecipeSO.
            AddIfMissing("rec_empanada_secreta_elqui",RecipeBookShelf.Tradicionales,
                "Preparar el pino", "Rellenar la masa", "Hornear hasta dorar");
            AddIfMissing("rec_pastel_choclo_abuela",RecipeBookShelf.Tradicionales,
                "Preparar el relleno", "Cubrir con pastelera", "Hornear y servir");
            AddIfMissing("rec_dulce_papaya_elqui",RecipeBookShelf.Postres,
                "Preparar la papaya", "Cocinar con almíbar", "Enfriar antes de servir");
            AddIfMissing("rec_churrasca_queso_cabra",RecipeBookShelf.Tradicionales,
                "Preparar la masa", "Dorar la churrasca", "Agregar queso de cabra");
            AddIfMissing("rec_cabrito_al_jugo",RecipeBookShelf.Tradicionales,
                "Preparar el cabrito", "Cocinar a fuego lento", "Servir con su jugo");
            AssetDatabase.SaveAssets(); AssetDatabase.Refresh();
            Debug.Log("[Lote06] Se crearon solo los perfiles nuevos; clasifica el resto en Inspector.");
        }
        private static void AddIfMissing(string id, RecipeBookShelf shelf, params string[] steps)
        {
            string assetPath=Dir+"/presentacion_"+id+".asset";
            if (AssetDatabase.LoadAssetAtPath<RecipeBookPresentationSO>(assetPath)!=null) return;
            RecipeBookPresentationSO so=ScriptableObject.CreateInstance<RecipeBookPresentationSO>();
            so.recipeID=id;so.shelf=shelf;
            so.preparationSteps = new List<string>(steps);
            AssetDatabase.CreateAsset(so,assetPath);
        }

        [MenuItem("Villa del Chef/Recetario/Lote 06 - Auditar datos")]
        public static void Audit()
        {
            var recipes=Resources.LoadAll<RecipeSO>("Recipes");
            var profiles=Resources.LoadAll<RecipeBookPresentationSO>("RecipeBook/Presentation");
            var ids=new HashSet<string>();
            var errors=new List<string>();var warnings=new List<string>();
            foreach(var recipe in recipes)
            {
                if(recipe==null) continue;
                if(string.IsNullOrWhiteSpace(recipe.recipeID) || !ids.Add(recipe.recipeID))
                    errors.Add("ID vacío/duplicado: "+recipe.name);
                if(recipe.icon==null && recipe.finishedDishSprite==null)
                    warnings.Add("Sin ilustración: "+recipe.recipeID);
                if(recipe.requiredIngredients!=null)
                    foreach(var req in recipe.requiredIngredients)
                        if(req==null || req.ingredient==null || req.amount<=0)
                            errors.Add("Ingrediente inválido: "+recipe.recipeID);
            }
            var profilesSeen=new HashSet<string>();
            foreach(var p in profiles)
            {
                if(p==null)continue;
                if(!ids.Contains(p.recipeID))warnings.Add("Presentación sin RecipeSO: "+p.recipeID);
                if(!profilesSeen.Add(p.recipeID))errors.Add("Presentación duplicada: "+p.recipeID);
                if(p.preparationSteps!=null && p.preparationSteps.Any(x=>string.IsNullOrWhiteSpace(x)))
                    warnings.Add("Paso vacío: "+p.recipeID);
            }
            foreach(var e in errors)Debug.LogError("[Lote06] "+e);
            foreach(var w in warnings)Debug.LogWarning("[Lote06] "+w);
            Debug.Log("[Lote06] Auditoría: "+recipes.Length+" recetas, "+profiles.Length+
                " perfiles. Errores="+errors.Count+", avisos="+warnings.Count+
                ". Las nuevas técnicas no están activadas; solo 5 técnicas de cocción originales.");
        }
    }
}
#endif
