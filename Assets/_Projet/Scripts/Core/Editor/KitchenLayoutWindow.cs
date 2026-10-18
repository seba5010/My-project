#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Building;

namespace VillaDelChef.Core.Editor
{
    public class KitchenLayoutWindow:EditorWindow
    {
        private bool preview=true;
        [MenuItem("Tools/Villa del Chef/Cocina modular/Plano y proporciones")]
        private static void Open()=>GetWindow<KitchenLayoutWindow>("Plano de cocina");
        private void OnEnable()=>SceneView.duringSceneGui+=DrawPlan;
        private void OnDisable(){SceneView.duringSceneGui-=DrawPlan;SceneView.RepaintAll();}
        private void OnGUI()
        {
            EditorGUILayout.HelpBox("Cocina existente: 16 × 6 casillas. Línea caliente y lavado al fondo; preparación y pase al frente; pasillo central de 3 casillas. El comedor conserva sus muebles. Los aparatos pequeños incluyen mesón de apoyo.",MessageType.Info);
            preview=EditorGUILayout.Toggle("Mostrar plano en Scene",preview);SceneView.RepaintAll();
            if(GUILayout.Button("Ajustar proporciones de los módulos existentes"))
            {
                foreach(var obj in Object.FindObjectsByType<GridObject>(FindObjectsSortMode.None))
                    if(KitchenModuleRules.IsKitchen(obj.furnitureData))
                    {
                        Undo.RecordObject(obj,"Proporciones de cocina");Undo.RecordObject(obj.transform,"Proporciones de cocina");
                        if(obj.GetComponent<KitchenFurniturePresentation>()==null)Undo.AddComponent<KitchenFurniturePresentation>(obj.gameObject);
                        KitchenFurniturePresentation.Ensure(obj);
                    }
                EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
            if(GUILayout.Button("Ordenar los módulos existentes según el plano"))
            {
                var objects=Object.FindObjectsByType<GridObject>(FindObjectsSortMode.None);
                Undo.RecordObjects(objects.Cast<Object>().Concat(objects.Select(o=>(Object)o.transform)).ToArray(),"Ordenar cocina");
                bool ok=KitchenLayoutPlan.TryArrange(objects,out string result);Debug.Log(result);
                if(ok)EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            }
        }
        private void DrawPlan(SceneView view)
        {
            if(!preview)return;var grid=Object.FindAnyObjectByType<GridManager>();if(grid==null)return;
            foreach(var slot in KitchenLayoutPlan.Slots)
            {
                var data=Resources.Load<ScriptableObjects.FurnitureSO>("Furniture/"+slot.id);
                var d=data!=null?KitchenModuleRules.Dimensions(data):Vector2Int.one;
                var center=grid.GridToWorld(slot.position,d.x,d.y);Handles.color=slot.position.y==1?new Color(1,0.64f,0.2f,0.85f):new Color(0.42f,0.84f,0.75f,0.85f);
                Handles.DrawWireCube(center,new Vector3(d.x*grid.cellSize,d.y*grid.cellSize,0));Handles.Label(center,slot.label+(data==null?" (sin configurar)":""));
            }
            Handles.color=new Color(0.45f,1,0.5f,0.6f);Handles.DrawWireCube(grid.GridToWorld(new Vector2Int(8,2),16,3),new Vector3(16*grid.cellSize,3*grid.cellSize,0));
        }
    }
}
#endif
