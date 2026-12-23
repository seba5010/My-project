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
            if(KitchenModuleRules.IsCountertop(furnitureData)&&SurfaceHost==null&&SocketSurfaceHost==null){if (UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.ShowWarning("Coloca este utensilio sobre un mesón",transform.position+Vector3.up);return;}
            if (KitchenActor.DefaultActor is var kitchenActorRef && kitchenActorRef != null) kitchenActorRef.RequestUtility(this,()=>
            {
                if(furnitureData.kitchenUtility=="waste")
                {
                    var save=(SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                    int amount=save!=null?save.kitchenWasteCount:0;
                    if(save!=null)save.kitchenWasteCount=0;
                    if (UI.FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.ShowSuccess("Residuos retirados: "+amount,transform.position+Vector3.up);if (SaveManager.Instance is var saveManagerRef2 && saveManagerRef2 != null) saveManagerRef2.MarkDirty();
                }
                else UI.KitchenEquipmentView.Open(furnitureData.kitchenUtility=="supplies");
            });
        }
    }
}
