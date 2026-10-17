#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Save;
namespace VillaDelChef.EditorTools
{
    public static class BasicKitchenPackValidation
    {
        [MenuItem("Tools/Villa del Chef/QA/Validar instrumentos V4")]
        public static void Validate()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)throw new InvalidOperationException("Ejecuta fuera de Play Mode");
            int checks=0;
            void Check(bool ok,string label){if(!ok)throw new Exception("Cocina V4: "+label);checks++;}
            var tools=Resources.LoadAll<KitchenToolSO>("KitchenTools");
            Check(tools.Length==15,"15 utensilios o conjuntos");
            foreach(var tool in tools)
            {
                Check(tool.Complete,tool.toolID+": cuatro vistas importadas");
                Check(tool.View(0)==tool.front&&tool.View(90)==tool.right&&tool.View(180)==tool.back&&tool.View(270)==tool.left,tool.toolID+": orientación");
            }
            string[] ids={"station_batidora","station_juguera","station_tostadora","station_cafetera","station_hervidor"};
            int[] types={7,8,9,10,11};
            for(int i=0;i<ids.Length;i++)
            {
                var f=Resources.Load<FurnitureSO>("Furniture/"+ids[i]);
                Check(f!=null&&f.requiresWorkSurface&&f.useExplicitCraftStation&&(int)f.craftStationType==types[i],ids[i]+": configuración ("+
                    (f==null?"null":"soporte="+f.requiresWorkSurface+", tipo explícito="+f.useExplicitCraftStation+", tipo="+(int)f.craftStationType)+")");
                Check(f.spriteFront!=null&&f.spriteBack!=null&&f.spriteSideRight!=null&&f.spriteSideLeft!=null,ids[i]+": cuatro vistas");
                Check(Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes").Any(r=>r.availableInRecipeBook&&r.requiredStation==f.craftStationType),ids[i]+": recetas disponibles");
            }
            foreach(string id in new[]{"kitchen_worktop","kitchen_drawer_cabinet","kitchen_spice_shelf","kitchen_dish_rack","kitchen_waste_bin","kitchen_ingredient_containers"})
            {
                var f=Resources.Load<FurnitureSO>("Furniture/"+id);
                Check(f!=null&&f.shopIcon!=null&&f.spriteFront!=null&&f.spriteBack!=null&&f.spriteSideRight!=null,id+": apoyo con icono y vistas enlazadas");
            }
            foreach(var g in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/_Projet/Art/Kitchen/BasicPack"}))
            {
                string path=AssetDatabase.GUIDToAssetPath(g);var importer=AssetImporter.GetAtPath(path) as TextureImporter;
                Check(importer!=null&&importer.spriteImportMode==SpriteImportMode.Multiple&&importer.filterMode==FilterMode.Point&&Mathf.Approximately(importer.spritePixelsPerUnit,16)&&importer.textureCompression==TextureImporterCompression.Uncompressed,path+": importación");
                Check(AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Count()==4,path+": exactamente cuatro sub-sprites");
            }
            var one=new ApplianceJobSaveEntry{instanceID="mixer-A",gridX=10,gridY=5};
            var two=new ApplianceJobSaveEntry{instanceID="blender-B",gridX=10,gridY=5};
            var json=JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(new SaveData{applianceJobs=new System.Collections.Generic.List<ApplianceJobSaveEntry>{one,two}}));
            Check(json.applianceJobs[0].instanceID!=json.applianceJobs[1].instanceID,"identidad aunque compartan coordenadas");
            Check((int)CraftingStationType.Juguera==8&&(int)StationType.Juguera==13,"compatibilidad de enums históricos");
            Debug.Log("Cocina V4: "+checks+" comprobaciones de datos e importación aprobadas. Prueba también montaje y recorrido en Play Mode.");
        }

        [MenuItem("Tools/Villa del Chef/QA/Probar plazas de mesón V4 (escena vacía)")]
        public static void ValidateSurface()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode||GridManager.Instance!=null)throw new InvalidOperationException("Usa una escena vacía fuera de Play, sin GridManager");
            GameObject gridGO=null,hostGO=null,aGO=null,bGO=null,cGO=null;
            try
            {
                gridGO=new GameObject("QA_Grid");var grid=gridGO.AddComponent<GridManager>();grid.InitializeGrid();
                if(GridManager.Instance!=grid)typeof(GridManager).GetProperty("Instance").SetValue(null,grid);
                hostGO=new GameObject("QA_Worktop");var host=hostGO.AddComponent<KitchenWorkSurface>();
                var surface=Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
                host.Setup(surface,new Vector2Int(4,2),0);
                GridObject Device(ref GameObject go,string id)
                {
                    go=new GameObject("QA_"+id);var item=go.AddComponent<GridObject>();
                    item.Setup(Resources.Load<FurnitureSO>("Furniture/"+id),new Vector2Int(4,2),0);return item;
                }
                var a=Device(ref aGO,"station_batidora");var b=Device(ref bGO,"station_juguera");var c=Device(ref cGO,"station_tostadora");
                if(!host.Mount(a,0)||!host.Mount(b,1)||host.Mount(c,1)||host.FreeSlot(null,out _))throw new Exception("Capacidad o exclusión incorrecta");
                a.RegisterWithGrid();a.UnregisterFromGrid();
                if(grid.GetCell(4,2).occupyingObject!=host||grid.GetCell(5,2).occupyingObject!=host)throw new Exception("Un aparato alteró la ocupación del mesón");
                host.Detach(a);if(!host.FreeSlot(null,out int slot)||slot!=0)throw new Exception("No se liberó la plaza");
                if(b.CurrentSizeX!=host.CurrentSizeX||b.gridPosition!=host.gridPosition)throw new Exception("La navegación perdió la huella del soporte");
                Debug.Log("Cocina V4: dos plazas, exclusión, desmontaje y ocupación del suelo aprobados.");
            }
            finally{foreach(var go in new[]{aGO,bGO,cGO,hostGO,gridGO})if(go!=null)UnityEngine.Object.DestroyImmediate(go);typeof(GridManager).GetProperty("Instance").SetValue(null,null);}
        }
    }
}
#endif
