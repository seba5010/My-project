#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    // Does not edit any existing sprite, scene or customized recipe.
    public class ProductionSetupWindow : EditorWindow
    {
        private bool mixer=true;
        private Sprite front,back,side;
        [MenuItem("Tools/Villa del Chef/Producción/Configurar batidora o juguera")]
        public static void Open()=>GetWindow<ProductionSetupWindow>("Electrodomésticos");
        private void OnGUI()
        {
            GUILayout.Label("Mueble nuevo con arte direccional",EditorStyles.boldLabel);
            mixer=GUILayout.Toolbar(mixer?0:1,new[]{"Batidora","Juguera"})==0;
            EditorGUILayout.HelpBox("Las recetas V3 ya están en Resources. V4 incluye los cinco aparatos con cuatro vistas en Resources/Furniture. Este asistente permite crear variantes adicionales. PPU 16, Point, sin compresión. Los nuevos PNG V4 incluyen dos perfiles reales.",MessageType.Info);
            front=(Sprite)EditorGUILayout.ObjectField("Frente",front,typeof(Sprite),false);
            back=(Sprite)EditorGUILayout.ObjectField("Espalda",back,typeof(Sprite),false);
            side=(Sprite)EditorGUILayout.ObjectField("Perfil",side,typeof(Sprite),false);
            using(new EditorGUI.DisabledScope(front==null||back==null||side==null))
                if(GUILayout.Button("Crear configuración sin sobrescribir"))Create();
            if(GUILayout.Button("Auditar recetas y compatibilidad"))ProductionCatalogAudit.Validate();
            if(GUILayout.Button("Exportar catálogo actual a CSV"))ProductionCatalogAudit.Export();
        }
        private void Create()
        {
            string id=mixer?"station_batidora":"station_juguera";
            string path="Assets/_Projet/Resources/Furniture/"+id+".asset";
            var existing=AssetDatabase.LoadAssetAtPath<FurnitureSO>(path);
            if(existing!=null){Selection.activeObject=existing;EditorUtility.DisplayDialog("Ya existe","Se seleccionó el mueble existente. Su configuración no se sobrescribió.","Aceptar");return;}
            var f=ScriptableObject.CreateInstance<FurnitureSO>();
            f.furnitureID=id;f.furnitureName=mixer?"Batidora":"Juguera";f.category=FurnitureCategory.EstacionCrafting;
            f.useExplicitCraftStation=true;f.craftStationType=mixer?CraftingStationType.Batidora:CraftingStationType.Juguera;
            f.spriteFront=front;f.spriteBack=back;f.spriteSideRight=side;f.shopIcon=front;f.cost=150;f.sellPrice=75;f.unlockLevel=1;
            AssetDatabase.CreateAsset(f,path);
            string stationPath="Assets/_Projet/Resources/Stations/"+id+".asset";
            if(AssetDatabase.LoadAssetAtPath<StationSO>(stationPath)==null)
            {
                var s=ScriptableObject.CreateInstance<StationSO>();s.stationID=id;s.stationName=f.furnitureName;
                s.stationType=mixer?StationType.Batidora:StationType.Juguera;s.spriteFront=front;s.spriteBack=back;s.spriteSideRight=side;s.icon=front;
                AssetDatabase.CreateAsset(s,stationPath);
            }
            AssetDatabase.SaveAssets();Selection.activeObject=f;
        }
    }

    public static class ProductionCatalogAudit
    {
        [MenuItem("Tools/Villa del Chef/Producción/Auditar catálogo")]
        public static void Validate()
        {
            if(Application.isPlaying){Debug.LogWarning("Audita el catálogo fuera de Play Mode");return;}
            int errors=0;
            Action<bool,string> check=(ok,message)=>{if(!ok){errors++;Debug.LogError("[Production] "+message);}};
            var ingredients=Resources.LoadAll<IngredientSO>("Ingredients");
            var cooking=Resources.LoadAll<RecipeSO>("Recipes");
            var crafts=Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            var ids=new HashSet<string>();
            foreach(var i in ingredients)check(!string.IsNullOrEmpty(i.ingredientID)&&ids.Add(i.ingredientID),"Ingrediente duplicado/sin ID: "+i.name);
            ids.Clear();
            foreach(var r in cooking)
            {
                check(!string.IsNullOrEmpty(r.recipeID)&&ids.Add(r.recipeID),"Receta duplicada/sin ID: "+r.name);
                check(r.requiredIngredients!=null&&r.requiredIngredients.Count>0&&r.requiredIngredients.All(q=>q!=null&&q.ingredient!=null&&q.amount>0),"Ingredientes inválidos: "+r.name);
                check(!float.IsNaN(r.cookTimeSeconds)&&!float.IsInfinity(r.cookTimeSeconds)&&r.cookTimeSeconds>=0,"Duración inválida: "+r.name);
                check(r.outputIngredient==null||r.outputAmount>0,"Cantidad de insumo inválida: "+r.name);
            }
            ids.Clear();
            foreach(var r in crafts)
            {
                check(ProductionRecipeValidation.Valid(r),"Craft incompleto: "+r.name);
                check(!string.IsNullOrEmpty(r.craftID)&&ids.Add(r.craftID),"Craft duplicado/sin ID: "+r.name);
                if(r.outputKind==CraftOutputKind.PreparedDish&&r.resultDish!=null)
                {
                    var expected=r.requiredStation==CraftingStationType.Batidora?StationType.Batidora:r.requiredStation==CraftingStationType.Juguera?StationType.Juguera:r.requiredStation==CraftingStationType.Tostadora?StationType.Tostadora:r.requiredStation==CraftingStationType.Cafetera?StationType.Cafetera:StationType.Hervidor;
                    check(r.resultDish.requiredStation==expected,"Salida de bebida incompatible: "+r.name);
                }
            }
            check((int)CraftingStationType.Molino==0&&(int)CraftingStationType.CongeladorPreservacion==6&&(int)CraftingStationType.Batidora==7&&(int)CraftingStationType.Juguera==8,"Se alteraron valores persistidos de CraftingStationType");
            check((int)StationType.HornoIndustrial==11&&(int)StationType.Batidora==12&&(int)StationType.Juguera==13,"Se alteraron valores persistidos de StationType");
            check(ProductionProfiles.CanCook(StationType.HornoIndustrial,StationType.Horno),"Horno industrial debe aceptar horneado");
            check(!ProductionProfiles.CanCook(StationType.Parrilla,StationType.Horno)&&!ProductionProfiles.CanCook(StationType.Batidora,StationType.Parrilla),"Se filtró una receta incompatible");
            // Exercise actual adapter filtering with transient, inactive components; no scene mutations.
            foreach(CraftingStationType kind in Enum.GetValues(typeof(CraftingStationType)))
            {
                var go=new GameObject("ProductionAudit");go.SetActive(false);
                try
                {
                    var craft=go.AddComponent<Crafting.CraftingStation>();craft.stationType=kind;
                    var adapter=ApplianceWorkstation.Ensure(craft);
                    // Awake has not run on the inactive audit object; activate only after assigning type.
                    go.SetActive(true);
                    var menu=adapter.Operations();
                    check(menu.All(o=>o.craft!=null&&o.craft.requiredStation==kind),"Filtro mezclado: "+kind);
                    check(menu.Count==crafts.Count(r=>r.requiredStation==kind&&r.availableInRecipeBook&&ProductionRecipeValidation.Valid(r)),"Faltan recetas en el filtro: "+kind);
                }
                finally{UnityEngine.Object.DestroyImmediate(go);}
            }
            Debug.Log($"[Production] {cooking.Length} definiciones de cocina; {crafts.Length} crafteos; {ingredients.Length} ingredientes; {errors} errores. Validación estática de datos; todavía requiere Play Mode.");
        }
        [MenuItem("Tools/Villa del Chef/Producción/Exportar CSV")]
        public static void Export()
        {
            string path=EditorUtility.SaveFilePanel("Catálogo de elaboración","","Catalogo_Produccion.csv","csv");
            if(string.IsNullOrEmpty(path))return;
            var b=new StringBuilder("tipo,estacion,id,producto,ingredientes,resultado,cantidad,segundos,nivel,destino\n");
            foreach(var r in Resources.LoadAll<RecipeSO>("Recipes").OrderBy(r=>r.requiredStation).ThenBy(r=>r.recipeID))
                Row(b,"Cocina",r.requiredStation.ToString(),r.recipeID,r.recipeName,Requirements(r.requiredIngredients),r.outputIngredient!=null?r.outputIngredient.ingredientID:r.recipeID,r.outputIngredient!=null?r.outputAmount:1,r.cookTimeSeconds,r.unlockLevel,r.outputIngredient!=null?"Inventario":"Mesón");
            foreach(var r in Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes").OrderBy(r=>r.requiredStation).ThenBy(r=>r.craftID))
                Row(b,r.availableInRecipeBook?"Craft":"Craft legado oculto",r.requiredStation.ToString(),r.craftID,r.recipeName,Requirements(r.requiredIngredients),r.outputKind==CraftOutputKind.PreparedDish?r.resultDish?.recipeID:r.resultIngredient?.ingredientID,r.resultAmount,r.craftTimeSeconds,r.requiredPlayerLevel,r.outputKind==CraftOutputKind.PreparedDish?"Mesón":"Inventario");
            foreach(var i in Resources.LoadAll<IngredientSO>("Ingredients"))
            {
                if(i.washedVariant!=null)Row(b,"Conversión","Fregadero","wash:"+i.ingredientID,"Lavar "+i.ingredientName,i.ingredientID,i.washedVariant.ingredientID,1,3,1,"Inventario (si no hay receta explícita)");
                if(i.frozenVariant!=null)Row(b,"Conversión","Congelador","freeze:"+i.ingredientID,"Congelar "+i.ingredientName,i.ingredientID,i.frozenVariant.ingredientID,1,8,1,"Inventario (si no hay receta explícita)");
                if(i.preservationState==PreservationState.Congelado&&(i.thawedVariant!=null||i.previousStage!=null))Row(b,"Conversión","Microondas / Congelador","defrost:"+i.ingredientID,"Descongelar "+i.ingredientName,i.ingredientID,(i.thawedVariant??i.previousStage).ingredientID,1,1.4f,1,"Inventario (8 s en congelador)");
            }
            File.WriteAllText(path,b.ToString(),new UTF8Encoding(true));Debug.Log("Catálogo exportado: "+path);
        }
        private static string Requirements(List<IngredientRequirement> requirements)=>requirements==null?"":string.Join(" + ",requirements.Select(q=>q==null||q.ingredient==null?"INVÁLIDO":$"{q.amount}x {q.ingredient.ingredientName} [{q.ingredient.ingredientID}; {q.ingredient.preparationStage}]"));
        private static void Row(StringBuilder b,params object[] fields)=>b.AppendLine(string.Join(",",fields.Select(v=>"\""+Convert.ToString(v,System.Globalization.CultureInfo.InvariantCulture)?.Replace("\"","\"\"")+"\"")));
    }
}
#endif
