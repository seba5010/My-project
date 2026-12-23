using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Cooking
{
    public enum ProductionAction { Heat, Grill, Fry, Bake, Brew, Chop, Grind, Knead, Press, Stir, Whisk, Blend, Wash, Freeze, Chill, Defrost, Reheat, Store, Retrieve, Toast, Boil }
    public static class ProductionProfiles
    {
        // Explicit compatibility: industrial ovens can bake the ordinary oven's menu.
        public static bool CanCook(StationType appliance,StationType required)
            =>appliance==required||appliance==StationType.HornoIndustrial&&required==StationType.Horno;
        // R10: recetas de café, té, tostadas, licuados y batidos se producen con
        // electrodomésticos de craft; no existe una CookingStation de esos tipos.
        public static bool IsCraftApplianceStation(StationType type)
        {
            switch(type)
            {
                case StationType.Cafetera:
                case StationType.Batidora:
                case StationType.Juguera:
                case StationType.Tostadora:
                case StationType.Hervidor: return true;
                default: return false;
            }
        }
        public static bool TryGetCraftApplianceType(StationType type,out CraftingStationType craftType)
        {
            switch(type)
            {
                case StationType.Cafetera: craftType=CraftingStationType.Cafetera; return true;
                case StationType.Batidora: craftType=CraftingStationType.Batidora; return true;
                case StationType.Juguera: craftType=CraftingStationType.Juguera; return true;
                case StationType.Tostadora: craftType=CraftingStationType.Tostadora; return true;
                case StationType.Hervidor: craftType=CraftingStationType.Hervidor; return true;
                default: craftType=default(CraftingStationType); return false;
            }
        }
        public static ProductionAction ForCooking(StationType type)
        {
            switch(type){case StationType.Parrilla:return ProductionAction.Grill;case StationType.Horno:case StationType.HornoIndustrial:return ProductionAction.Bake;
            case StationType.Freidora:return ProductionAction.Fry;case StationType.Cafetera:return ProductionAction.Brew;case StationType.MesaPreparacion:return ProductionAction.Chop;
            case StationType.Tostadora:return ProductionAction.Toast;case StationType.Hervidor:return ProductionAction.Boil;case StationType.Batidora:return ProductionAction.Whisk;case StationType.Juguera:return ProductionAction.Blend;default:return ProductionAction.Heat;}
        }
        public static ProductionAction ForCraft(CraftingStationType type)
        {
            switch(type){case CraftingStationType.Tostadora:return ProductionAction.Toast;case CraftingStationType.Cafetera:return ProductionAction.Brew;case CraftingStationType.Hervidor:return ProductionAction.Boil;case CraftingStationType.Molino:return ProductionAction.Grind;case CraftingStationType.MesaAmasado:return ProductionAction.Knead;
            case CraftingStationType.Procesador:return ProductionAction.Chop;case CraftingStationType.PrensaLactea:return ProductionAction.Press;
            case CraftingStationType.MarmitaDulce:return ProductionAction.Stir;case CraftingStationType.FregaderoLavado:return ProductionAction.Wash;
            case CraftingStationType.CongeladorPreservacion:return ProductionAction.Freeze;case CraftingStationType.Batidora:return ProductionAction.Whisk;case CraftingStationType.Juguera:return ProductionAction.Blend;default:return ProductionAction.Stir;}
        }
        public static string Verb(ProductionAction action)
        {
            switch(action){case ProductionAction.Toast:return "Tostar";case ProductionAction.Boil:return "Hervir agua";case ProductionAction.Grill:return "Asar";case ProductionAction.Fry:return "Freír";case ProductionAction.Bake:return "Hornear";
            case ProductionAction.Brew:return "Preparar café";case ProductionAction.Chop:return "Picar / procesar";case ProductionAction.Grind:return "Moler";
            case ProductionAction.Knead:return "Amasar";case ProductionAction.Press:return "Prensar";case ProductionAction.Stir:return "Mezclar";
            case ProductionAction.Whisk:return "Batir";case ProductionAction.Blend:return "Licuar / exprimir";case ProductionAction.Wash:return "Lavar";
            case ProductionAction.Freeze:return "Congelar";case ProductionAction.Chill:return "Refrigerar";case ProductionAction.Defrost:return "Descongelar";
            case ProductionAction.Reheat:return "Recalentar";case ProductionAction.Store:return "Guardar";case ProductionAction.Retrieve:return "Retirar";default:return "Preparar cocción";}
        }
        public static bool IsHot(ProductionAction a)=>a==ProductionAction.Toast||a==ProductionAction.Boil||a==ProductionAction.Heat||a==ProductionAction.Grill||a==ProductionAction.Fry||a==ProductionAction.Bake||a==ProductionAction.Brew||a==ProductionAction.Reheat||a==ProductionAction.Stir;
    }
    public interface IProductionFeedback
    {
        GridObject Object { get; }
        StationState State { get; }
        RecipeSO DisplayRecipe { get; }
        KitchenActor TaskOwner { get; }
        int PreparationStep { get; }
        int PreparationStepCount { get; }
        bool IsPreparingAtStation { get; }
        bool CanAdvancePreparation { get; }
        float Elapsed { get; }
        float Duration { get; }
        float GraceSeconds { get; }
        float ReadyAge { get; }
        bool CanSpoil { get; }
        string FinalAction { get; }
        ProductionAction Action { get; }
        void AdvancePreparation(int step);
        void CollectResult();
        void Interact();
    }
    public static class ProductionRecipeValidation
    {
        public static bool Valid(RecipeSO r)
        {
            if(r==null||string.IsNullOrEmpty(r.recipeID)||r.requiredIngredients==null||r.requiredIngredients.Count==0||float.IsNaN(r.cookTimeSeconds)||float.IsInfinity(r.cookTimeSeconds)||r.cookTimeSeconds<0||r.outputIngredient!=null&&r.outputAmount<=0)return false;
            foreach(var req in r.requiredIngredients)if(req==null||req.ingredient==null||string.IsNullOrEmpty(req.ingredient.ingredientID)||req.amount<=0)return false;
            return true;
        }
        public static bool Valid(CraftingRecipeSO r)
        {
            if(r==null||string.IsNullOrEmpty(r.craftID)||r.requiredIngredients==null||r.requiredIngredients.Count==0||r.resultAmount<=0||float.IsNaN(r.craftTimeSeconds)||float.IsInfinity(r.craftTimeSeconds)||r.craftTimeSeconds<0)return false;
            if(!System.Enum.IsDefined(typeof(CraftingStationType),r.requiredStation)||!System.Enum.IsDefined(typeof(CraftOutputKind),r.outputKind))return false;
            if(r.outputKind==CraftOutputKind.PreparedDish?(r.resultDish==null||r.resultDish.outputIngredient!=null||r.resultAmount!=1):r.resultIngredient==null||string.IsNullOrEmpty(r.resultIngredient.ingredientID))return false;
            foreach(var req in r.requiredIngredients)if(req==null||req.ingredient==null||req.amount<=0)return false;
            return true;
        }
    }
    public enum ApplianceOperationKind { Craft, Wash, Freeze, Defrost, StoreIngredient, RetrieveIngredient, ReheatDish, StoreDish, ThawDish }
    public class ApplianceOperation
    {
        public string id,name;
        public ApplianceOperationKind kind;
        public ProductionAction action;
        public CraftingRecipeSO craft;
        public IngredientSO input,output;
        public RecipeSO dishRecipe;
        public DishInstance sourceDish;
        public bool fromHands;
        public string storedDishID;
        public bool frozen;
        public int amount=1,level=1;
        public float seconds=3;
        public List<IngredientRequirement> requirements=new List<IngredientRequirement>();
        public Sprite Icon=>craft!=null?(craft.outputKind==CraftOutputKind.PreparedDish?(craft.resultDish != null ? craft.resultDish.icon : null):(craft.resultIngredient != null ? craft.resultIngredient.icon : null)):dishRecipe!=null?((dishRecipe.finishedDishSprite != null ? dishRecipe.finishedDishSprite:dishRecipe.icon)):output!=null?output.icon:input!=null?input.icon:null;
        public bool IsDish=>kind==ApplianceOperationKind.ReheatDish||kind==ApplianceOperationKind.Craft&&craft!=null&&craft.outputKind==CraftOutputKind.PreparedDish;
        public string Destination=>kind==ApplianceOperationKind.StoreIngredient||kind==ApplianceOperationKind.StoreDish||kind==ApplianceOperationKind.ThawDish?"Almacenamiento en frío":IsDish?"Mesón de servicio":"Inventario de insumos";
    }
}
