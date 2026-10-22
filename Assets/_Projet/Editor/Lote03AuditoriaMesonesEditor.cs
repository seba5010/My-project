#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>Solo lectura: detecta colisiones de huella en la escena actualmente cargada.</summary>
    public static class Lote03AuditoriaMesonesEditor
    {
        [MenuItem("Villa del Chef/Lote 03/Auditar mesones y paso de puerta")]
        public static void Audit()
        {
            var grid = Object.FindAnyObjectByType<GridManager>();
            if (grid == null) { Debug.LogWarning("[Lote03] Abrir escena Restaurante / Play Mode."); return; }
            var errors = new List<string>();
            var occupied = new Dictionary<Vector2Int,GridObject>();
            int count = 0;
            foreach (var obj in Object.FindObjectsByType<GridObject>())
            {
                if (obj == null || obj.furnitureData == null || obj.SurfaceHost != null) continue;
                var cat = obj.furnitureData.category;
                if (cat == FurnitureCategory.Pared || cat == FurnitureCategory.Piso || cat == FurnitureCategory.Decoracion) continue;
                int w = Mathf.Max(1,obj.CurrentSizeX), h = Mathf.Max(1,obj.CurrentSizeY);
                var room = new RectInt(obj.gridPosition.x,obj.gridPosition.y,w,h);
                bool tableOrChair = cat == FurnitureCategory.Mesa || cat == FurnitureCategory.Silla;
                if (tableOrChair && Intersects(room,grid.kitchenBounds)) errors.Add("Mesa/silla de clientes invade cocina: " + obj.name + " " + room);
                for (int x=room.xMin;x<room.xMax;x++) for(int y=room.yMin;y<room.yMax;y++)
                {
                    var cell = new Vector2Int(x,y);
                    if (occupied.TryGetValue(cell,out var other) && other != obj) errors.Add("Colision de celdas " + cell + ": " + other.name + " con " + obj.name);
                    else occupied[cell] = obj;
                }
                count++;
            }
            foreach (var cell in new[]{new Vector2Int(12,6),new Vector2Int(12,7),new Vector2Int(13,7)})
            {
                if (occupied.TryGetValue(cell,out var obj)) errors.Add("Paso de puerta ocupado " + cell + " por " + obj.name);
            }
            if (occupied.TryGetValue(new Vector2Int(14,6),out var badCounter))
                errors.Add("La casilla (14,6) esta ocupada por "+badCounter.name+". Incompatible con pared de lote 2 en x13..14.");
            var output = new StringBuilder("[LOTE 03] Auditoria NO destructiva. Objetos=").Append(count).Append("; incidencias=").Append(errors.Count).AppendLine();
            foreach (var e in errors) output.AppendLine("- " + e);
            output.AppendLine("No se movio ningun mueble. Verificar rutas NPC y guardados MANUALMENTE en Play.");
            Debug.Log(output.ToString());
            EditorUtility.DisplayDialog("Lote 03 - Auditoria", "Incidencias: " + errors.Count + " (revisar Console). No se modifico nada.", "OK");
        }

        private static bool Intersects(RectInt a,RectInt b) =>
            a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;
    }
}
#endif
