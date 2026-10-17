using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Crafting;

namespace VillaDelChef.Building
{
    public static class KitchenLayoutPlan
    {
        public sealed class Slot
        {
            public string id,label;public Vector2Int position;
            public Slot(string id,string label,int x,int y){this.id=id;this.label=label;position=new Vector2Int(x,y);}
        }
        // The existing room has kitchen floor x=8..23, y=1..6.
        // Work lines occupy y=1 and y=5; three complete rows remain open between them.
        public static readonly Slot[] Slots={
            new Slot("station_fregadero","Lavado",8,1),new Slot("stove_01","Cocina",10,1),new Slot("grill_01","Parrilla",12,1),
            new Slot("station_horno","Horno",14,1),new Slot("station_horno_industrial","Horno industrial",16,1),new Slot("station_freidora","Freidora",18,1),
            new Slot("station_refrigerador","Refrigerador",20,1),new Slot("station_congelador","Congelador",22,1),
            new Slot("station_mesaamasado","Amasado",8,5),new Slot("station_batidora","Batidora",10,5),new Slot("station_juguera","Juguera",11,5),
            new Slot("station_microondas","Microondas",12,5),new Slot("counter_delivery","Pase al comedor",14,5),
            new Slot("station_procesador","Procesador",18,5),new Slot("station_molino","Molino",19,5),new Slot("station_prensalactea","Prensa",20,5),new Slot("station_marmitadulce","Marmita",21,5)
        };
        private static string Key(GridObject obj)
        {
            if(obj.furnitureData!=null)return obj.furnitureData.furnitureID;
            return "";
        }
        public static bool TryArrange(IList<GridObject> furniture,out string message)
        {
            var grid=GridManager.Instance!=null?GridManager.Instance:Object.FindAnyObjectByType<GridManager>();
            if(grid==null){message="Falta GridManager";return false;}
            foreach(var obj in furniture)if(obj is KitchenWorkSurface surface&&surface.HasMounted){message="Retira los aparatos antes de reordenar el plano; puedes moverlos a otro mesón desde Construir";return false;}
            var targets=new Dictionary<GridObject,Slot>();
            foreach(var slot in Slots)
                foreach(var obj in furniture)
                    if(obj!=null&&!targets.ContainsKey(obj)&&Key(obj)==slot.id){targets.Add(obj,slot);break;}
            if(targets.Count==0){message="No hay módulos de cocina configurados en la escena";return false;}
            foreach(var pair in targets)
            {
                var obj=pair.Key;
                if(obj.furnitureData==null||!obj.furnitureData.useKitchenModules){message="Activa cocina modular en "+obj.name;return false;}
                if(obj is CraftingStation craft&&craft.currentState!=CraftingState.Idle||obj is CookingStation cooking&&cooking.currentState!=StationState.Idle||obj.GetComponent<ApplianceWorkstation>()?.BlocksBuilding==true||obj is Restaurant.DeliveryCounter counter&&(counter.readyDishes.Count>0||counter.HasKitchenReservations))
                {message="Termina los trabajos y vacía el pase antes de ordenar";return false;}
                var dimensions=KitchenModuleRules.Dimensions(obj.furnitureData);var pos=pair.Value.position;
                if(pos.x<8||pos.x+dimensions.x>24||pos.y<1||pos.y+dimensions.y>7||!grid.IsPlacementInsideGrid(pos,dimensions.x,dimensions.y))
                {message="El módulo no cabe en el plano: "+obj.name;return false;}
                Rect rect=new Rect(pos.x,pos.y,dimensions.x,dimensions.y);
                foreach(var other in targets)
                {
                    if(other.Key==obj)continue;var d=KitchenModuleRules.Dimensions(other.Key.furnitureData);var p=other.Value.position;
                    if(rect.Overlaps(new Rect(p.x,p.y,d.x,d.y))){message="Dos módulos se superponen; revisa dimensiones personalizadas";return false;}
                }
                foreach(var obstacle in furniture)
                {
                    if(obstacle==null||targets.ContainsKey(obstacle)||!obstacle.blocksWalkability)continue;
                    if(rect.Overlaps(new Rect(obstacle.gridPosition.x,obstacle.gridPosition.y,obstacle.CurrentSizeX,obstacle.CurrentSizeY)))
                    {message="El plano está ocupado por "+obstacle.name+"; muévelo primero";return false;}
                }
            }
            // All checks complete before changing any object. No furniture is bought, deleted or replaced.
            foreach(var obj in targets.Keys)obj.UnregisterFromGrid();
            foreach(var pair in targets)
            {
                var obj=pair.Key;obj.gridPosition=pair.Value.position;obj.ApplyRotationVisuals(0);
                obj.transform.position=grid.GridToWorld(obj.gridPosition,obj.CurrentSizeX,obj.CurrentSizeY);
                obj.RegisterWithGrid();KitchenFurniturePresentation.Ensure(obj);
            }
            if(Application.isPlaying)Save.SaveManager.Instance?.MarkDirty();message=$"{targets.Count} módulos ordenados; pasillo y comedor conservados";return true;
        }
    }
}
