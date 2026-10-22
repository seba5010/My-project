#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Audit ONLY. Diagnoses the initial restaurant scene / active Play Mode.
    /// Does not modify furniture, wall state, saves, or unlocks.
    /// </summary>
    public static class Lote02AuditoriaDistribucionEditor
    {
        [MenuItem("Villa del Chef/Lote 02/3 - Auditar distribucion inicial")]
        public static void AuditInitialLayout()
        {
            var grid = Object.FindAnyObjectByType<GridManager>();
            if (grid == null)
            {
                EditorUtility.DisplayDialog("Lote 02", "No se encontro GridManager. Abre 02_Restaurant.", "OK");
                return;
            }

            RectInt kitchen = grid.kitchenBounds;
            RectInt dining = grid.diningBounds;
            var all = Object.FindObjectsByType<GridObject>();
            var errors = new List<string>();
            var checkedFurniture = new List<GridObject>();
            var occupied = new Dictionary<Vector2Int, GridObject>();
            int tables = 0, chairs = 0, kitchenItems = 0;

            foreach (var item in all)
            {
                if (item == null || !item.gameObject.scene.IsValid() || item.furnitureData == null)
                    continue;
                var category = item.furnitureData.category;
                if (category == FurnitureCategory.Piso || category == FurnitureCategory.Pared || category == FurnitureCategory.Decoracion)
                    continue;
                // Appliances installed on a worktop intentionally share its grid footprint.
                if (item.SurfaceHost != null) continue;

                int w = Mathf.Max(1, item.CurrentSizeX);
                int h = Mathf.Max(1, item.CurrentSizeY);
                var footprint = new RectInt(item.gridPosition.x, item.gridPosition.y, w, h);
                bool forDining = category == FurnitureCategory.Mesa || category == FurnitureCategory.Silla;
                bool forKitchen = category == FurnitureCategory.Cocina || category == FurnitureCategory.EstacionCrafting;
                bool serviceCounter = category == FurnitureCategory.MesaEntrega;

                if (category == FurnitureCategory.Mesa) tables++;
                if (category == FurnitureCategory.Silla) chairs++;
                if (forKitchen) kitchenItems++;
                if (forDining && Overlap(footprint, kitchen))
                    errors.Add("Mesa/silla de cliente DENTRO de cocina: " + Explain(item, footprint));
                if (forKitchen && Overlap(footprint, dining))
                    errors.Add("Estacion de cocina DENTRO del comedor: " + Explain(item, footprint));
                if (forDining && !dining.Contains(item.gridPosition))
                    errors.Add("Mueble de comedor fuera de diningBounds (validar terraza/expansion): " + Explain(item, footprint));
                if (serviceCounter && !Overlap(footprint, kitchen))
                    errors.Add("Mostrador de entrega fuera de cocina: " + Explain(item, footprint));

                // Spatial overlap, excluding mounted appliances checked above.
                for (int y = footprint.yMin; y < footprint.yMax; y++)
                for (int x = footprint.xMin; x < footprint.xMax; x++)
                {
                    var pos = new Vector2Int(x, y);
                    if (occupied.TryGetValue(pos, out var existing) && existing != item)
                        errors.Add("Solape en " + pos + ": " + existing.name + " / " + item.name);
                    else occupied[pos] = item;
                }
                checkedFurniture.Add(item);
            }

            // Doorway and exit routing. The center (12,8) is not assumed clear
            // because a dining chair may occupy it; test actual pathfinding in Play.
            var routeCells = new[] { new Vector2Int(12, 6), new Vector2Int(12, 7), new Vector2Int(13, 7) };
            foreach (var pos in routeCells)
            {
                if (occupied.TryGetValue(pos, out var furniture))
                    errors.Add("Paso de puerta obstruido en " + pos + " por " + furniture.name);
            }

            var report = new StringBuilder();
            report.AppendLine("[LOTE 02] Auditoria visual/espacial NO destructiva");
            report.AppendLine("Cocina: " + kitchen + "; comedor: " + dining);
            report.AppendLine("Mesas: " + tables + ", sillas: " + chairs + ", estaciones: " + kitchenItems);
            if (all.Length == 0 || checkedFurniture.Count == 0)
                report.AppendLine("SIN MUEBLES EN ESCENA: puede que el Bootstrap los genere en Play; volver a auditar en Play Mode.");
            report.AppendLine("Incidencias: " + errors.Count);
            foreach (var e in errors) report.AppendLine("- " + e);
            report.AppendLine("Pendiente: colisiones fisicas, rutas de NPC, sprites y guardados; validar en Play.");
            Debug.Log(report.ToString());
            EditorUtility.DisplayDialog("Lote 02 - Distribucion",
                "Mesas " + tables + ", sillas " + chairs + ", cocina " + kitchenItems + ".\n" +
                "Incidencias espaciales " + errors.Count + ".\nVer informe completo en Console.\nNo se ha movido nada.", "OK");
        }

        private static bool Overlap(RectInt a, RectInt b) =>
            a.xMin < b.xMax && b.xMin < a.xMax && a.yMin < b.yMax && b.yMin < a.yMax;

        private static string Explain(GridObject item, RectInt r) =>
            item.name + " [" + item.furnitureData.furnitureID + "] huella " + r;
    }
}
#endif
