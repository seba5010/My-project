#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    // Lote 05. Crea sólo ScriptableObjects nuevos; nunca cambia recetas/ingredientes previos.
    public static class Lote05FoodCatalogSetup
    {
        private const string Art = "Assets/_Projet/Resources/Lote05/Food/";
        private const string Ingredients = "Assets/_Projet/Resources/Ingredients/";
        private const string Recipes = "Assets/_Projet/Resources/Recipes/";
        private static readonly string[] Images = {
            "ing_papaya_entera", "ing_papaya_partida", "ing_papaya_cortada", "ing_papaya_almibar",
            "rec_dulce_papaya", "ing_queso_cabra", "ing_masa_churrasca", "ing_churrasca_dorada",
            "rec_churrasca_queso_cabra", "ing_cabrito_crudo", "ing_cabrito_guisado", "rec_cabrito_al_jugo"
        };
        private static readonly string[] RequiredExistingIngredients = {
            "ing_flour", "ing_agua_potable", "ing_sal_mar", "ing_azucar", "ing_lemon",
            "ing_cebolla_picada", "ing_zanahoria", "ing_caldo"
        };
        [MenuItem("Villa del Chef/Recetas/Lote 05 - Crear ingredientes y platos")]
        public static void Create()
        {
            foreach (string id in RequiredExistingIngredients)
                if (AssetDatabase.LoadAssetAtPath<IngredientSO>(Ingredients + id + ".asset") == null)
                {
                    Debug.LogError("[Lote05] Dependencia faltante: " + id + ". No se crearon assets nuevos.");
                    return;
                }
            foreach (string id in Images)
                if (!File.Exists(Art + id + ".png"))
                {
                    Debug.LogError("[Lote05] Falta el sprite " + id + ". No se crearon assets nuevos.");
                    return;
                }
            foreach (string id in Images) ConfigureSprite(Art + id + ".png");
            Directory.CreateDirectory(Ingredients);
            Directory.CreateDirectory(Recipes);
            var fresh = new HashSet<string>();
            // Los estados intermedios tienen precio 0: NO aparecen como compra automática.
            MakeIngredient("ing_papaya_entera", "Papaya fresca del valle", IngredientCategory.Comprable, PreparationStage.EnteroCrudo, 32, 4, 900, fresh);
            MakeIngredient("ing_papaya_partida", "Papaya partida", IngredientCategory.Procesado, PreparationStage.PeladoCortado, 0, 4, 700, fresh);
            MakeIngredient("ing_papaya_cortada", "Papaya en cubos", IngredientCategory.Procesado, PreparationStage.PeladoCortado, 0, 4, 600, fresh);
            MakeIngredient("ing_papaya_almibar", "Papaya en almíbar", IngredientCategory.Conserva, PreparationStage.CozinadoFinal, 0, 4, 2400, fresh);
            MakeIngredient("ing_queso_cabra", "Queso de cabra", IngredientCategory.Comprable, PreparationStage.EnteroCrudo, 42, 6, 800, fresh);
            MakeIngredient("ing_masa_churrasca", "Masa de churrasca", IngredientCategory.Procesado, PreparationStage.MolidoProcesado, 0, 6, 520, fresh);
            MakeIngredient("ing_churrasca_dorada", "Churrasca dorada", IngredientCategory.Procesado, PreparationStage.CozinadoFinal, 0, 6, 900, fresh);
            MakeIngredient("ing_cabrito_crudo", "Carne de cabrito cruda", IngredientCategory.Carnico, PreparationStage.EnteroCrudo, 86, 10, 520, fresh);
            MakeIngredient("ing_cabrito_guisado", "Cabrito guisado", IngredientCategory.Procesado, PreparationStage.CozinadoFinal, 0, 10, 900, fresh);
            LinkStage("ing_papaya_entera", "ing_papaya_partida", fresh);
            LinkStage("ing_papaya_partida", "ing_papaya_cortada", fresh);
            LinkStage("ing_papaya_cortada", "ing_papaya_almibar", fresh);
            LinkStage("ing_masa_churrasca", "ing_churrasca_dorada", fresh);
            LinkStage("ing_cabrito_crudo", "ing_cabrito_guisado", fresh);

            // Preparaciones intermedias: RecipeSO con outputIngredient (NO plato de cliente).
            MakeRecipe("prep_partir_papaya", "Partir papaya", StationType.MesaPreparacion, RecipeCategory.Acompanamiento,
                4, 4, 0, 4, "Papaya fresca partida con cuchillo y tabla.", "ing_papaya_partida", 1,
                Req("ing_papaya_entera",1));
            MakeRecipe("prep_cortar_papaya", "Cortar papaya en cubos", StationType.MesaPreparacion, RecipeCategory.Acompanamiento,
                4, 5, 0, 4, "Papaya en cubitos lista para cocinar.", "ing_papaya_cortada", 1,
                Req("ing_papaya_partida",1));
            MakeRecipe("prep_almibar_papaya", "Cocer papaya en almíbar", StationType.Cocina, RecipeCategory.Postre,
                4, 12, 0, 8, "Cocer los cubitos en agua y azúcar.", "ing_papaya_almibar", 1,
                Req("ing_papaya_cortada",1),Req("ing_azucar",1),Req("ing_agua_potable",1));
            MakeRecipe("prep_amasar_churrasca", "Amasar churrasca", StationType.MesaPreparacion, RecipeCategory.Acompanamiento,
                6, 8, 0, 5, "Amasar harina, agua y sal.", "ing_masa_churrasca", 1,
                Req("ing_flour",1),Req("ing_agua_potable",1),Req("ing_sal_mar",1));
            MakeRecipe("prep_dorar_churrasca", "Dorar churrasca", StationType.Parrilla, RecipeCategory.Acompanamiento,
                6, 8, 0, 7, "Dorar a la plancha la masa preparada.", "ing_churrasca_dorada", 1,
                Req("ing_masa_churrasca",1));
            MakeRecipe("prep_guisar_cabrito", "Guisar cabrito", StationType.Cocina, RecipeCategory.PlatoPrincipal,
                10, 18, 0, 13, "Carne cocida lentamente con cebolla y caldo.", "ing_cabrito_guisado", 1,
                Req("ing_cabrito_crudo",1),Req("ing_cebolla_picada",1),Req("ing_caldo",1));

            MakeRecipe("rec_dulce_papaya_elqui", "Dulce de papaya del Elqui", StationType.Cocina, RecipeCategory.Postre,
                5, 9, 180, 28, "Postre de papaya en almíbar y limón. Receta de experimentación por nivel.", null, 1,
                Req("ing_papaya_almibar",1), Req("ing_lemon",1));
            MakeRecipe("rec_churrasca_queso_cabra", "Churrasca con queso de cabra", StationType.MesaPreparacion, RecipeCategory.Acompanamiento,
                7, 8, 220, 33, "Churrasca dorada rellena con queso de cabra local.", null, 1,
                Req("ing_churrasca_dorada",1),Req("ing_queso_cabra",1));
            MakeRecipe("rec_cabrito_al_jugo", "Cabrito al jugo", StationType.Cocina, RecipeCategory.PlatoPrincipal,
                11, 16, 390, 57, "Cabrito cocido lentamente y terminado con verduras y su jugo.", null, 1,
                Req("ing_cabrito_guisado",1),Req("ing_zanahoria",1));
            AssetDatabase.SaveAssets();AssetDatabase.Refresh();
            Debug.Log("[Lote05] 9 ingredientes/etapas y 9 recetas de trabajo (6 preparaciones, 3 platos) listas. Valida estaciones disponibles, Test Runner y economía en Play Mode.");
        }
        private static Sprite ConfigureSprite(string path)
        {
            var ti=AssetImporter.GetAtPath(path) as TextureImporter;
            if(ti!=null)
            {
                ti.textureType=TextureImporterType.Sprite;
                ti.spriteImportMode=SpriteImportMode.Single;
                ti.spritePixelsPerUnit=128;
                ti.filterMode=FilterMode.Point;
                ti.textureCompression=TextureImporterCompression.Uncompressed;
                ti.mipmapEnabled=false;
                ti.alphaIsTransparency=true;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
        private static IngredientSO Ing(string id)
            => AssetDatabase.LoadAssetAtPath<IngredientSO>(Ingredients + id + ".asset");
        private static IngredientRequirement Req(string id, int quantity)
        {
            var ingredient=Ing(id);
            if(ingredient==null) throw new InvalidOperationException("Ingrediente no encontrado: "+id);
            return new IngredientRequirement{ingredient=ingredient, amount=quantity};
        }
        private static IngredientSO MakeIngredient(string id, string name, IngredientCategory category,
            PreparationStage stage, int buy, int level, float life, HashSet<string> newlyCreated)
        {
            var obj=Ing(id);
            if(obj!=null) return obj; // No reescribir un asset ya modificado por el usuario.
            obj=ScriptableObject.CreateInstance<IngredientSO>();
            obj.ingredientID=id;obj.ingredientName=name;
            obj.description="Nuevo ingrediente/etapa Lote 05 de Villa del Chef. Se obtiene de compra o preparación física según categoría.";
            obj.category=category;obj.preparationStage=stage;obj.buyPrice=buy;
            obj.sellPrice=buy>0?Mathf.Max(1,buy/3):0;
            obj.unlockLevel=level;obj.shelfLifeSeconds=life;obj.isPerishable=true;
            obj.icon=AssetDatabase.LoadAssetAtPath<Sprite>(Art + id + ".png");
            AssetDatabase.CreateAsset(obj, Ingredients+id+".asset");
            newlyCreated.Add(id);
            return obj;
        }
        private static void LinkStage(string previous, string next, HashSet<string> newlyCreated)
        {
            // Solo tocar nuevas definiciones; no pisar cadenas que se hayan editado en el Inspector.
            var a=Ing(previous);var b=Ing(next);
            if(a!=null && newlyCreated.Contains(previous)){a.nextStage=b;EditorUtility.SetDirty(a);}
            if(b!=null && newlyCreated.Contains(next)){b.previousStage=a;EditorUtility.SetDirty(b);}
        }
        private static RecipeSO MakeRecipe(string id,string title,StationType station,RecipeCategory category,
            int level,float time,int price,int xp,string description,string outputId,int outputQty,
            params IngredientRequirement[] requirements)
        {
            string path=Recipes+id+".asset";
            var recipe=AssetDatabase.LoadAssetAtPath<RecipeSO>(path);
            if(recipe!=null) return recipe;
            recipe=ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID=id;recipe.recipeName=title;recipe.requiredStation=station;
            recipe.category=category;recipe.rarity=outputId==null?RecipeRarity.Raro:RecipeRarity.Comun;
            recipe.unlockLevel=level;recipe.cookTimeSeconds=time;
            recipe.sellPrice=price;recipe.experienceReward=xp;recipe.description=description;
            recipe.requiredIngredients=new List<IngredientRequirement>(requirements);
            recipe.outputIngredient=string.IsNullOrEmpty(outputId)?null:Ing(outputId);
            recipe.outputAmount=outputQty;
            string artFile=outputId??id;
            if(artFile=="rec_dulce_papaya_elqui") artFile="rec_dulce_papaya";
            var artSprite=AssetDatabase.LoadAssetAtPath<Sprite>(Art+artFile+".png");
            recipe.icon=artSprite;recipe.finishedDishSprite=artSprite;recipe.cookingPhaseSprite=artSprite;
            // La cocina prepara insumos por nivel; el plato final exige descubrirlo experimentando.
            recipe.discoveryMode=outputId==null?RecipeDiscoveryMode.Experimentacion:RecipeDiscoveryMode.Automatico;
            recipe.minExperimentLevel=outputId==null?level:0;
            recipe.experimentMethod=id=="rec_churrasca_queso_cabra"?CookingMethod.Asado:CookingMethod.Cocido;
            AssetDatabase.CreateAsset(recipe,path);return recipe;
        }
    }
}
#endif
