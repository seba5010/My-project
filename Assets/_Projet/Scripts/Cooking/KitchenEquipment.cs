using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
namespace VillaDelChef.Cooking
{
    public static class KitchenEquipment
    {
        private static KitchenToolSO[] tools;
        public static KitchenToolSO[] Tools=>tools??(tools=Resources.LoadAll<KitchenToolSO>("KitchenTools"));
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]private static void Reset()=>tools=null;
        public static List<string> Required(List<string> authored,ProductionAction action)
        {
            if(authored!=null&&authored.Count>0)return authored;
            switch(action)
            {
                case ProductionAction.Heat:return new List<string>{"lidded_pot","ladle"};
                case ProductionAction.Grill:return new List<string>{"tongs"};
                case ProductionAction.Fry:return new List<string>{"frying_pan","spatula_spoon"};
                case ProductionAction.Bake:return new List<string>{"baking_set"};
                case ProductionAction.Chop:return new List<string>{"cutting_board","chef_knife"};
                case ProductionAction.Grind:return new List<string>{"kitchen_scale"};
                case ProductionAction.Knead:return new List<string>{"rolling_pin","measuring_set","kitchen_scale"};
                case ProductionAction.Press:case ProductionAction.Wash:return new List<string>{"colander"};
                case ProductionAction.Stir:return new List<string>{"lidded_pot","spatula_spoon"};
                case ProductionAction.Whisk:return new List<string>{"mixing_bowls","hand_whisk"};
                case ProductionAction.Blend:case ProductionAction.Brew:case ProductionAction.Boil:return new List<string>{"measuring_set"};
                case ProductionAction.Toast:return new List<string>{"tongs"};
                default:return new List<string>();
            }
        }
        // Required conserva su contrato de listas mutables independientes.
        private static readonly Dictionary<ProductionAction, List<string>> defaults = new Dictionary<ProductionAction, List<string>>();
        internal static IReadOnlyList<string> ReadRequired(List<string> authored, ProductionAction action)
        {
            if (authored != null && authored.Count > 0) return authored;
            if (!defaults.TryGetValue(action, out var ids))
                defaults[action] = ids = Required(null, action);
            return ids;
        }

        public static void EnsureStarterKit()
        {
            var save=(SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);if(save==null)return;
            if(save.kitchenToolsOwned==null)save.kitchenToolsOwned=new List<string>();
            // Reusable baseline equipment, granted once per pack tool. No ingredient is created here.
            foreach(var tool in Tools)if(tool!=null&&tool.Complete&&!save.kitchenToolsOwned.Contains(tool.toolID))save.kitchenToolsOwned.Add(tool.toolID);
        }
        public static KitchenToolSO Find(string id)
        {
            foreach (var tool in Tools)
                if (tool != null && tool.toolID == id) return tool;
            return null;
        }
        public static bool Check(List<string> authored,ProductionAction action,out string reason)
        {
            EnsureStarterKit();reason="";
            foreach(string id in Required(authored,action))
            {
                var tool=Find(id);
                if(tool==null){reason="Falta configurar utensilio: "+id;return false;}
            }
            return true;
        }
        public static Sprite ToolSprite(RecipeSO recipe,ProductionAction action,int direction,int toolIndex=0)
        {
            var required=ReadRequired(recipe!=null?recipe.requiredToolIDs:null,action);
            return required.Count>0?(Find(required[Mathf.Clamp(toolIndex,0,required.Count-1)]) is var kitchenToolSORef && kitchenToolSORef != null ? kitchenToolSORef.View(direction) : null):null;
        }
        public static void RecordUse(List<string> authored,ProductionAction action)
        {
            var save=(SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);if(save==null)return;
            if(save.kitchenToolUses==null)save.kitchenToolUses=new List<InventoryItemEntry>();
            foreach(string id in Required(authored,action))
            {
                var entry=save.kitchenToolUses.Find(e=>e.itemID==id);
                if(entry==null){entry=new InventoryItemEntry{itemID=id};save.kitchenToolUses.Add(entry);}
                entry.amount++;
            }
            SaveManager.Instance.MarkDirty();
        }
    }
}
