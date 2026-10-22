// Villa del Chef - Lote 06 (herramienta OPCIONAL de Editor)
// No modifica escenas, FurnitureSO, colliders, archivos de guardado ni spawners.
// Uso: copiar bajo Assets/_Projet/Editor/ junto con los PNG del paquete.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

namespace VillaDelChef.EditorTools
{
    internal static class Lote06AccesoriosImporter
    {
        private const string Base = "Assets/_Projet/Art/Furniture/Kitchen/Lote06";
        private const string Prefabs = "Assets/_Projet/Prefabs/Lote06_AccesoriosOpcionales";
        private static readonly string[] FileNames =
        {
            "porta_comandas_pared.png",
            "organizador_cubiertos_meson.png",
            "dispensador_servilletas.png",
            "indicador_pedidos_muro.png"
        };

        [MenuItem("Villa del Chef/Lote 06/1. Preparar sprites sin colisiones")]
        public static void ConfigureSprites()
        {
            int ok = 0;
            foreach (string file in FileNames)
            {
                string path = Base + "/" + file;
                TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null)
                {
                    Debug.LogWarning("[Lote06] No se encontró PNG: " + path);
                    continue;
                }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 128f; // textura 128 px = 1 unidad visual
                importer.spritePivot = new Vector2(0.5f, 0.5f);
                importer.filterMode = FilterMode.Point;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.SaveAndReimport();
                ok++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Lote06] PNG configurados: " + ok + "/" + FileNames.Length + ". No se modificaron escenas.");
        }

        [MenuItem("Villa del Chef/Lote 06/2. Crear prefabs visuales opcionales")]
        public static void CreatePrefabs()
        {
            EnsureFolder(Prefabs);
            int created = 0;
            foreach (string file in FileNames)
            {
                string sourcePath = Base + "/" + file;
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(sourcePath);
                if (sprite == null)
                {
                    Debug.LogWarning("[Lote06] Importa primero el sprite: " + sourcePath);
                    continue;
                }
                string prefabPath = Prefabs + "/" + System.IO.Path.GetFileNameWithoutExtension(file) + ".prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) != null)
                {
                    Debug.Log("[Lote06] Prefab ya existente; se conserva sin sobrescribir: " + prefabPath);
                    continue;
                }
                GameObject go = new GameObject("DECOR_VISUAL_" + System.IO.Path.GetFileNameWithoutExtension(file));
                try
                {
                    SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sprite = sprite;
                    renderer.sortingOrder = 0; // configurar en la escena de destino
                    // Sin BoxCollider2D, GridObject, Rigidbody2D ni autospawn.
                    PrefabUtility.SaveAsPrefabAsset(go, prefabPath);
                    created++;
                }
                finally
                {
                    Object.DestroyImmediate(go);
                }
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Lote06] Prefabs visuales creados: " + created + ". Colócalos manualmente como hijos de pared o mesón.");
        }

        [MenuItem("Villa del Chef/Lote 06/3. Verificar prefabs seguros")]
        public static void ValidatePrefabs()
        {
            int checkedCount = 0, errors = 0;
            foreach (string file in FileNames)
            {
                string prefabPath = Prefabs + "/" + System.IO.Path.GetFileNameWithoutExtension(file) + ".prefab";
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
                if (prefab == null)
                {
                    Debug.LogWarning("[Lote06] Prefab opcional no creado: " + prefabPath);
                    continue;
                }
                checkedCount++;
                if (prefab.GetComponent<Collider2D>() != null ||
                    prefab.GetComponent<Rigidbody2D>() != null ||
                    prefab.GetComponent<VillaDelChef.Building.GridObject>() != null)
                {
                    errors++;
                    Debug.LogError("[Lote06] El prefab contiene un componente físico no esperado: " + prefabPath);
                }
            }
            Debug.Log("[Lote06] Revisión estática de prefabs: " + checkedCount + " revisados, " + errors + " no conformes. " +
                "Aún falta probar movimiento, render, puerta y guardado en Play Mode.");
        }

        private static void EnsureFolder(string path)
        {
            string[] parts = path.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
