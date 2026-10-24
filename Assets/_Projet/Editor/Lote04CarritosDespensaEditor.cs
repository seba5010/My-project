#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

/// <summary>
/// Lote 04: importación y registro OPTATIVO de DOS muebles nuevos.
/// Ningún menú modifica escenas, SaveData, muebles existentes, coordenadas o partidas.
/// Confirmar escala y colisiones en Play antes de autorizar uso real.
/// </summary>
public static class Lote04CarritosDespensaEditor
{
    private const string Root = "Assets/_Projet/Art/Furniture/Kitchen/Lote04/";
    private const string FurnitureRoot = "Assets/_Projet/Resources/Furniture/";

    private sealed class Spec
    {
        public string id, prefix, description;
        public int level, cost, width, depth;
        public ZoneType[] zones;
        public Spec(string id, string prefix, string description, int level, int cost, ZoneType[] zones)
        {
            this.id = id; this.prefix = prefix; this.description = description;
            this.level = level; this.cost = cost; this.width = 2; this.depth = 1;
            this.zones = zones;
        }
    }

    private static readonly Spec[] Items = {
        new Spec("cart_service_wood_l04", "cart_service_wood",
            "Lote 04: carrito decorativo de servicio; la comida dibujada es ilustrativa, NO entrega recetas ni inventario.",
            2, 95, new [] { ZoneType.Kitchen, ZoneType.Dining }),
        new Spec("shelf_pantry_wood_l04", "shelf_pantry_wood",
            "Lote 04: estantería decorativa de despensa; las provisiones del sprite NO son stock funcional.",
            3, 120, new [] { ZoneType.Kitchen })
    };

    [MenuItem("Villa del Chef/Lote 04/1 - Configurar 6 PNG nuevos")]
    public static void ImportTextures()
    {
        int configured = 0;
        foreach (var item in Items)
        foreach (string view in new [] { "front", "back", "side" })
        {
            string path = Root + item.prefix + "_" + view + ".png";
            if (!(AssetImporter.GetAtPath(path) is TextureImporter importer))
            {
                Debug.LogWarning("[L04] No está el PNG: " + path);
                continue;
            }
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            // Furniture keeps the project-wide PPU 32 contract. The modular
            // presentation below fits the 256 px canvas to its 2x1 footprint.
            importer.spritePixelsPerUnit = 32f;
            importer.spritePivot = new Vector2(0.5f, 0.06f);
            importer.filterMode = FilterMode.Point;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.SaveAndReimport();
            configured++;
        }
        Debug.Log("[L04] " + configured + "/6 PNG importados (Point, PPU 32, sin mipmaps). No se han creado muebles en escena.");
    }

    [MenuItem("Villa del Chef/Lote 04/2 - Crear 2 FurnitureSO opcionales (sin colocarlos)")]
    public static void CreateOptionalCatalog()
    {
        int created = 0;
        foreach (Spec spec in Items)
        {
            string dest = FurnitureRoot + spec.id + ".asset";
            if (AssetDatabase.LoadMainAssetAtPath(dest) != null)
            {
                Debug.Log("[L04] Ya existe; sin cambios: " + dest);
                continue;
            }
            Sprite front = AssetDatabase.LoadAssetAtPath<Sprite>(Root + spec.prefix + "_front.png");
            Sprite back = AssetDatabase.LoadAssetAtPath<Sprite>(Root + spec.prefix + "_back.png");
            Sprite side = AssetDatabase.LoadAssetAtPath<Sprite>(Root + spec.prefix + "_side.png");
            if (front == null || back == null || side == null)
            {
                Debug.LogWarning("[L04] Faltan sprites. Ejecutar primero el menú 1 para: " + spec.id);
                continue;
            }
            var data = ScriptableObject.CreateInstance<FurnitureSO>();
            data.furnitureID = spec.id;
            data.furnitureName = spec.id == "cart_service_wood_l04" ? "Carrito de servicio artesanal" : "Estantería de despensa artesanal";
            data.description = spec.description;
            data.category = FurnitureCategory.Decoracion;
            data.allowedZones = new List<ZoneType>(spec.zones);
            // It remains decorative, but the modular presenter must fit the
            // 256x256 source canvas instead of rendering an 8x8 world object.
            data.kitchenUtility = spec.id == "cart_service_wood_l04" ? "service" : "storage";
            data.useKitchenModules = true;
            data.kitchenModuleWidth = spec.width;
            data.kitchenModuleDepth = spec.depth;
            data.sizeX = spec.width;
            data.sizeY = spec.depth;
            data.maxDinersCapacity = 0;
            data.shopIcon = front;
            data.spriteFront = front;
            data.spriteBack = back;
            data.spriteSideRight = side;
            data.spriteSideLeft = null; // GetDirectionalSprite ya invierte la vista lateral.
            data.unlockLevel = spec.level; // Balance sugerido, ajustable por diseñador.
            data.cost = spec.cost;         // Balance sugerido; no descontar nada al crear catálogo.
            data.sellPrice = spec.cost / 2;
            data.comfortRating = 1;
            AssetDatabase.CreateAsset(data, dest);
            created++;
        }
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[L04] " + created + " FurnitureSO NUEVOS creados. NO se han agregado a ninguna partida, tienda, escena ni inventario.");
    }

    [MenuItem("Villa del Chef/Lote 04/3 - Auditar muebles y pasillos (solo Play Mode)")]
    public static void AuditKitchen()
    {
        if (!EditorApplication.isPlaying)
        {
            Debug.LogWarning("[L04] Primero abrir 02_Restaurant en Play para disponer de GridManager y mobiliario real.");
            return;
        }
        GridManager grid = GridManager.Instance;
        if (grid == null) { Debug.LogWarning("[L04] GridManager no disponible."); return; }
        GridObject[] objects = Object.FindObjectsByType<GridObject>()
            .Where(o => o != null && o.furnitureData != null && o.isActiveAndEnabled).ToArray();
        int warnings = 0;
        for (int i = 0; i < objects.Length; i++)
        {
            GridObject a = objects[i];
            var dim = KitchenModuleRules.Dimensions(a.furnitureData);
            if (a.rotationDegrees % 180 != 0) dim = new Vector2Int(dim.y, dim.x);
            var rect = new RectInt(a.gridPosition, dim);
            if (!string.IsNullOrEmpty(a.furnitureData.furnitureID) && a.furnitureData.furnitureID.EndsWith("_l04"))
            {
                for (int x = rect.xMin; x < rect.xMax; x++)
                for (int y = rect.yMin; y < rect.yMax; y++)
                {
                    if (!grid.IsInsideGrid(x, y) || !grid.GetCell(x,y).isUnlocked ||
                        grid.GetCell(x,y).isStaticObstacle ||
                        !a.furnitureData.allowedZones.Contains(grid.GetZoneAt(x,y)))
                    {
                        Debug.LogWarning($"[L04] {a.name}: casilla no válida ({x},{y}); revisar zona/terreno/pared.", a);
                        warnings++;
                    }
                }
            }
            for (int j = i + 1; j < objects.Length; j++)
            {
                GridObject b = objects[j];
                if (a.SurfaceHost == b || b.SurfaceHost == a) continue; // Equipos montados sobre soporte válido.
                var bDim = KitchenModuleRules.Dimensions(b.furnitureData);
                if (b.rotationDegrees % 180 != 0) bDim = new Vector2Int(bDim.y, bDim.x);
                var bRect = new RectInt(b.gridPosition, bDim);
                if (rect.Overlaps(bRect))
                {
                    Debug.LogWarning($"[L04] Posible superposición en grilla: {a.name} {rect} / {b.name} {bRect}. Revisar antes de mover.");
                    warnings++;
                }
            }
        }
        // Corredor original del lote 02. Debe comprobarse con navegación en Play;
        // no es una regla fija para restaurantes expandidos.
        foreach (Vector2Int p in new[] { new Vector2Int(12,5), new Vector2Int(12,6), new Vector2Int(12,7) })
        {
            var cell = grid.GetCell(p.x,p.y);
            if (cell != null && (!cell.isWalkable || cell.isStaticObstacle || cell.occupyingObject != null))
            {
                Debug.LogWarning($"[L04] Acceso de puerta inicial posiblemente obstruido: ({p.x},{p.y}).");
                warnings++;
            }
        }
        Debug.Log($"[L04] Auditoría completada: {objects.Length} muebles inspeccionados, {warnings} avisos. Solo lectura. Validar también rutas NPC y BoxCollider2D.");
    }
}
#endif
