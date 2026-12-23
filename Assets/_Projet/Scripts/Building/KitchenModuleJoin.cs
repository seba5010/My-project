using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Building
{
    public static class KitchenModuleJoin
    {
        // El sufijo nombra el extremo de la serie, no el lado del vecino.
        public static string Suffix(bool left, bool right) =>
            left ? (right ? "med" : "der") : (right ? "izq" : "solo");

        public static string Front(string id)
        {
            switch (id)
            {
                case "kitchen_worktop_compact": return "kitchen_worktop";
                case "kitchen_worktop":
                case "stove_01":
                case "station_freidora":
                case "grill_01":
                case "station_horno_industrial":
                case "station_fregadero":
                case "station_mesaamasado":
                case "kitchen_dish_rack":
                case "counter_delivery": return id;
                default: return null;
            }
        }

        public static Sprite Resolve(string id, string suffix, Sprite current)
        {
            string name = Front(id);
            if (name == null) return current;
            Sprite variant = Resources.Load<Sprite>($"Furniture/Unidos/{name}/{name}_{suffix}");
            return variant != null ? variant : current;
        }

        // Las parejas se forman de oeste a este. Una mesa se prolonga sin límite.
        internal static void PresentRow(List<GridObject> row, HashSet<Vector2Int> cells)
        {
            var fronts = row.FindAll(o => o.rotationDegrees == 0 && o.furnitureData.useKitchenModules &&
                Front(o.furnitureData.furnitureID) != null);
            fronts.Sort((a, b) => a.gridPosition.x.CompareTo(b.gridPosition.x));
            bool Adjacent(int i) => i >= 0 && i + 1 < fronts.Count &&
                Front(fronts[i].furnitureData.furnitureID) == Front(fronts[i+1].furnitureData.furnitureID) &&
                fronts[i].gridPosition + Vector2Int.right * fronts[i].CurrentSizeX == fronts[i+1].gridPosition;

            bool pairedLeft = false;
            for (int i = 0; i < fronts.Count; i++)
            {
                GridObject obj = fronts[i];
                string id = Front(obj.furnitureData.furnitureID);
                bool continuous = id == "kitchen_worktop" || id == "station_mesaamasado" || id == "counter_delivery";
                bool left = continuous ? Adjacent(i-1) : pairedLeft;
                bool right = (continuous || !left) && id != "kitchen_dish_rack" && Adjacent(i);
                pairedLeft = !continuous && right;
                // El labio se comparte entre familias (industrial y mesón sur).
                // Los cuerpos emparejados solo se comparten dentro de una familia.
                bool lipLeft = cells.Contains(obj.gridPosition + Vector2Int.left);
                bool lipRight = cells.Contains(obj.gridPosition + Vector2Int.right * obj.CurrentSizeX);
                string suffix = Suffix(lipLeft, lipRight);
                if (left || right)
                {
                    bool outerJoin = (lipLeft && !left) || (lipRight && !right);
                    suffix = "par_" + Suffix(left, right) + (outerJoin ? "_ext" : "");
                }
                KitchenFurniturePresentation.Ensure(obj, suffix);
            }
            foreach (var obj in row)
                if (obj.rotationDegrees == 180 && Front(obj.furnitureData.furnitureID) != null)
                    KitchenFurniturePresentation.Ensure(obj, "solo");
        }

        // De norte a sur. Una junta de cubierta puede cruzar familias, una pareja no.
        internal static void PresentColumns(IEnumerable<List<GridObject>> rows)
        {
            var sides = new List<GridObject>();
            foreach (var row in rows)
                foreach (var obj in row)
                    if ((obj.rotationDegrees == 90 || obj.rotationDegrees == 270) &&
                        obj.furnitureData.useKitchenModules && HasColumn(obj.furnitureData.furnitureID))
                        sides.Add(obj);
            sides.Sort((a, b) => {
                int x = a.gridPosition.x.CompareTo(b.gridPosition.x);
                return x != 0 ? x : b.gridPosition.y.CompareTo(a.gridPosition.y);
            });
            bool Touch(int i) => i >= 0 && i + 1 < sides.Count &&
                sides[i].rotationDegrees == sides[i+1].rotationDegrees &&
                sides[i+1].gridPosition + Vector2Int.up * sides[i+1].CurrentSizeY == sides[i].gridPosition;

            bool pairedAbove = false;
            for (int i = 0; i < sides.Count; ++i)
            {
                var obj = sides[i];
                string id = Front(obj.furnitureData.furnitureID);
                bool above = Touch(i-1), below = Touch(i);
                bool pair = !pairedAbove && below && id != "kitchen_worktop" &&
                    id != "station_mesaamasado" && id != "counter_delivery" &&
                    id == Front(sides[i+1].furnitureData.furnitureID);
                string suffix = above ? (below ? "medio" : "abajo") : (below ? "arriba" : "solo");
                if (pair) suffix = above ? "par_arriba_ext" : "par_arriba";
                if (pairedAbove) suffix = below ? "par_abajo_ext" : "par_abajo";
                KitchenFurniturePresentation.Ensure(obj, suffix);
                pairedAbove = pair;
            }
        }

        internal static bool HasColumn(string id) => Front(id) != null && id != "kitchen_dish_rack";

        internal static Sprite Side(string id, int rotation, string suffix, Sprite fallback)
        {
            if (!HasColumn(id) || (suffix == "solo" && id != "kitchen_worktop_compact")) return fallback;
            string direction = rotation == 90 ? "este" : "oeste";
            return Resources.Load<Sprite>($"Furniture/Unidos/{id}/{id}_{direction}_{suffix}") ?? fallback;
        }

        internal static bool NeedsBase(string id) =>
            id == "station_molino" || id == "station_microondas" || id == "station_procesador";

        // Solo los aparatos independientes del plano necesitan una base visual.
        // Los montados usan la huella de su anfitrión.
        internal static HashSet<Vector2Int> Coverage(IEnumerable<GridObject> modules)
        {
            var cells = new HashSet<Vector2Int>();
            foreach (var obj in modules)
            {
                if (obj.rotationDegrees != 0 || !obj.furnitureData.useKitchenModules) continue;
                string id = obj.furnitureData.furnitureID;
                if (Front(id) == null && !NeedsBase(id)) continue;
                for (int i = 0; i < obj.CurrentSizeX; i++)
                    cells.Add(obj.gridPosition + Vector2Int.right * i);
            }
            return cells;
        }

        internal static string At(HashSet<Vector2Int> cells, Vector2Int origin, int width) =>
            Suffix(cells.Contains(origin + Vector2Int.left), cells.Contains(origin + Vector2Int.right * width));

        // Los salientes solo añaden filas arriba. El labio comienza a 28 px del suelo pintado.
        public const float Foot = 0.06f;
        public const float PixelsPerCell = 32f;
        public const float Lip = Foot + 28f / PixelsPerCell;

        internal static void Fit(SpriteRenderer renderer, float width, float cell, float bottom, float center)
        {
            Sprite sprite = renderer.sprite;
            Transform parent = renderer.transform.parent;
            Vector3 scale = parent != null ? parent.lossyScale : Vector3.one;
            float sx = Mathf.Max(0.001f, Mathf.Abs(scale.x));
            float sy = Mathf.Max(0.001f, Mathf.Abs(scale.y));
            float dx = width / sprite.rect.width;
            float dy = cell / PixelsPerCell;
            renderer.transform.localScale = new Vector3(dx * sprite.pixelsPerUnit / sx, dy * sprite.pixelsPerUnit / sy, 1);
            renderer.transform.localPosition = new Vector3((center + (sprite.pivot.x - sprite.rect.width / 2) * dx) / sx,
                (bottom + sprite.pivot.y * dy) / sy, 0);
        }
    }
}
