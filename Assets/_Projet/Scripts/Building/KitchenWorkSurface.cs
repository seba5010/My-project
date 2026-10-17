using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Interaction;
namespace VillaDelChef.Building
{
    // Only this object owns floor occupancy. Appliances are independently selectable and saved.
    public class KitchenWorkSurface : GridObject,IInteractable
    {
        private readonly Dictionary<int,GridObject> mounted=new Dictionary<int,GridObject>();
        public int Capacity=>Mathf.Max(1,furnitureData!=null?furnitureData.workSurfaceSlots:1);
        public bool HasMounted=>mounted.Count>0;
        public string InteractionPrompt=>"Mesón: coloca un aparato en una plaza libre";
        public bool CanInteract=>true;
        public void Interact()=>UI.FloatingTextManager.Instance?.Show(InteractionPrompt,transform.position+Vector3.up,Color.white);
        public bool FreeSlot(GridObject ignore,out int slot)
        {
            for(int i=0;i<Capacity;i++)if(!mounted.TryGetValue(i,out var item)||item==null||item==ignore){slot=i;return true;}
            slot=-1;return false;
        }
        public bool Mount(GridObject item,int slot)
        {
            if(item==null||item==this||slot<0||slot>=Capacity||!KitchenModuleRules.IsCountertop(item.furnitureData))return false;
            if(mounted.TryGetValue(slot,out var existing)&&existing!=null&&existing!=item)return false;
            item.UnregisterFromGrid();item.SurfaceHost?.Detach(item);
            mounted[slot]=item;item.SurfaceHost=this;item.SurfaceSlot=slot;item.AwaitingSurface=false;
            item.gridPosition=gridPosition;item.UpdateWorldPosition();KitchenFurniturePresentation.Ensure(item);return true;
        }
        public void Detach(GridObject item)
        {
            if(item==null)return;
            if(mounted.TryGetValue(item.SurfaceSlot,out var current)&&current==item)mounted.Remove(item.SurfaceSlot);
            if(item.SurfaceHost==this){item.SurfaceHost=null;item.SurfaceSlot=-1;}
        }
        public Vector3 Anchor(int slot)
        {
            var presentation=GetComponent<KitchenFurniturePresentation>();
            if(presentation!=null&&presentation.TryGetSurfaceAnchor(slot,Capacity,out var anchor))return anchor;
            float cell=GridManager.Instance!=null?GridManager.Instance.cellSize:1;
            float offset=((slot+0.5f)/Capacity-0.5f);
            bool vertical=rotationDegrees%180!=0;
            // Side-view depth is projected onto the visible countertop, not the full floor footprint.
            // A whole-cell separation would leave the rear appliance floating above the furniture.
            return transform.position+new Vector3(vertical?0:offset*CurrentSizeX*cell,vertical?offset*0.6f*cell:0,0)+Vector3.up*(0.43f*cell);
        }
        public static KitchenWorkSurface FindAt(IList<GridObject> objects,Vector2Int pos,GridObject ignore,out int slot)
        {
            foreach(var obj in objects)if(obj is KitchenWorkSurface surface&&obj.isActiveAndEnabled&&pos.x>=obj.gridPosition.x&&pos.y>=obj.gridPosition.y&&pos.x<obj.gridPosition.x+obj.CurrentSizeX&&pos.y<obj.gridPosition.y+obj.CurrentSizeY&&surface.FreeSlot(ignore,out slot))return surface;
            slot=-1;return null;
        }
        protected override void OnDestroy()
        {
            foreach(var item in mounted.Values)if(item!=null){item.SurfaceHost=null;item.SurfaceSlot=-1;item.AwaitingSurface=true;}
            mounted.Clear();base.OnDestroy();
        }
    }
}
