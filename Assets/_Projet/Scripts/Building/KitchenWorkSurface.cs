using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Interaction;
using VillaDelChef.ScriptableObjects;
namespace VillaDelChef.Building
{
    // Only this object owns floor occupancy. Appliances are independently selectable and saved.
    public class KitchenWorkSurface : GridObject,IInteractable
    {
        private readonly Dictionary<int,GridObject> mounted=new Dictionary<int,GridObject>();
        private CookingStation preparationStation;
        public int Capacity=>Mathf.Max(1,furnitureData!=null?furnitureData.workSurfaceSlots:1);
        public bool HasMounted=>mounted.Count>0;
        internal IEnumerable<KeyValuePair<int, GridObject>> MountedItems => mounted;
        public string InteractionPrompt=>"Mesón: coloca un aparato en una plaza libre";
        public bool CanInteract=>true;

        /// <summary>
        /// Estación de cocina integrada que este mesón atiende (p. ej. MesaPreparacion).
        /// Comparte el GameObject del mueble pero NUNCA registra ocupación de grilla:
        /// el mesón anfitrión sigue siendo el único dueño de su huella.
        /// </summary>
        public CookingStation PreparationStation=>preparationStation;

        private void Start()
        {
            // Un fotograma después del arranque: RestaurantBootstrap ya registró el
            // mobiliario serializado y esta estación adicional no duplica su huella.
            StartCoroutine(CreatePreparationStationAfterBootstrap());
        }

        private IEnumerator CreatePreparationStationAfterBootstrap()
        {
            yield return null;
            EnsurePreparationStation();
        }

        private void Update()
        {
            // El mesón puede moverse en modo construcción; la estación vive en el mismo
            // GameObject y debe conservar la celda lógica para rutas y guardado.
            if (preparationStation != null && preparationStation.gridPosition != gridPosition)
                preparationStation.gridPosition = gridPosition;
        }

        /// <summary>
        /// Crea (una sola vez) la estación de cocina declarada por el FurnitureSO mediante
        /// useExplicitCookingStation/cookingStationType. Devuelve null si el mueble no
        /// atiende ninguna estación.
        /// </summary>
        public CookingStation EnsurePreparationStation()
        {
            if (preparationStation != null) return preparationStation;
            if (furnitureData == null || !furnitureData.useExplicitCookingStation) return null;

            CookingStation existing = GetComponent<CookingStation>();
            if (existing != null) { preparationStation = existing; return existing; }

            CookingStation station = gameObject.AddComponent<CookingStation>();
            station.stationType = furnitureData.cookingStationType;
            station.stationData = System.Array.Find(Resources.LoadAll<StationSO>("Stations"),
                data => data != null && data.stationType == furnitureData.cookingStationType);
            station.furnitureData = furnitureData;
            station.gridPosition = gridPosition;
            station.blocksWalkability = false;
            station.instanceID = string.IsNullOrEmpty(instanceID) ? string.Empty : instanceID + "_prep";
            preparationStation = station;
            return station;
        }

        public void Interact()
        {
            CookingStation preparation = EnsurePreparationStation();
            if (preparation != null) { preparation.OnInteract(); return; }
            if (UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(InteractionPrompt,transform.position+Vector3.up,Color.white);
        }
        public bool FreeSlot(GridObject ignore,out int slot)
        {
            for(int i=0;i<Capacity;i++)if(!mounted.TryGetValue(i,out var item)||item==null||item==ignore){slot=i;return true;}
            slot=-1;return false;
        }
        public bool Mount(GridObject item,int slot)
        {
            // Los aparatos de encimera (microondas, procesador, molino...) comparten la casilla
            // del mesón: se aceptan tanto los que declaran requiresWorkSurface como los que
            // KitchenModuleRules reconoce como aparato de cubierta.
            if(item==null||item==this||slot<0||slot>=Capacity||!KitchenModuleRules.IsCounterAppliance(item.furnitureData))return false;
            if(mounted.TryGetValue(slot,out var existing)&&existing!=null&&existing!=item)return false;
            if (item.SocketSurfaceHost != null) item.SocketSurfaceHost.Remove(item.gameObject);
            item.UnregisterFromGrid();if (item.SurfaceHost is var kitchenWorkSurfaceRef && kitchenWorkSurfaceRef != null) kitchenWorkSurfaceRef.Detach(item);
            mounted[slot]=item;item.SurfaceHost=this;item.SurfaceSlot=slot;item.AwaitingSurface=false;
            item.gridPosition=gridPosition;item.UpdateWorldPosition();KitchenFurniturePresentation.Ensure(item);return true;
        }
        public void Detach(GridObject item)
        {
            if(item==null)return;
            if(mounted.TryGetValue(item.SurfaceSlot,out var current)&&current==item)mounted.Remove(item.SurfaceSlot);
            if(item.SurfaceHost==this){item.SurfaceHost=null;item.SurfaceSlot=-1;item.AwaitingSurface=true;}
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
        public void DetachAll()
        {
            foreach(var item in mounted.Values)if(item!=null){item.SurfaceHost=null;item.SurfaceSlot=-1;item.AwaitingSurface=true;}
            mounted.Clear();
        }
        protected override void OnDestroy()
        {
            DetachAll();
            base.OnDestroy();
        }
    }
}
