using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Interaction;
using VillaDelChef.Save;
namespace VillaDelChef.Building
{
    public class KitchenUtilityStation:GridObject,IInteractable
    {
        public string InteractionPrompt=>furnitureData!=null?furnitureData.furnitureName:"Apoyo de cocina";
        public bool CanInteract=>KitchenActor.DefaultActor!=null;
        public void Interact()
        {
            if(KitchenModuleRules.IsCountertop(furnitureData)&&SurfaceHost==null){UI.FloatingTextManager.Instance?.ShowWarning("Coloca este utensilio sobre un mesón",transform.position+Vector3.up);return;}
            KitchenActor.DefaultActor?.RequestUtility(this,()=>
            {
                if(furnitureData.kitchenUtility=="waste")
                {
                    var save=SaveManager.Instance?.CurrentSave;
                    int amount=save!=null?save.kitchenWasteCount:0;
                    if(save!=null)save.kitchenWasteCount=0;
                    UI.FloatingTextManager.Instance?.ShowSuccess("Residuos retirados: "+amount,transform.position+Vector3.up);SaveManager.Instance?.MarkDirty();
                }
                else UI.KitchenEquipmentView.Open(furnitureData.kitchenUtility=="supplies");
            });
        }
    }
}
