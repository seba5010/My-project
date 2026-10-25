#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Building.Decorations;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Instalador idempotente: configura sprites, prefabs y FurnitureSO.
    /// NO inserta objetos en escenas, NO toca guardados y NO ejecuta commits.
    /// </summary>
    public static class TuliluffyPackInstaller
    {
        private const string Art = "Assets/_Projet/Art/Furniture/Decorations/Tuliluffy";
        private const string Prefabs = "Assets/_Projet/Prefabs/Furniture/Tuliluffy";
        private const string Furniture = "Assets/_Projet/Resources/Furniture";
        private const string Mystery = "Assets/_Projet/Resources/Decorations/Tuliluffy/tuliluffy_misterio.png";
        private const int FrameCount = 16;
        private const float VisualScale = 0.17f; // 128 x 192 px, PPU 16: ~1.36 x 2.04 unidades

        private struct Variant
        {
            public string key, display;
            public int cost, level;
            public Variant(string k, string d, int c, int l)
            { key = k; display = d; cost = c; level = l; }
        }

        private static readonly Variant[] Items =
        {
            new Variant("terracota", "Tuliluffy clásico", 300, 1),
            new Variant("azul", "Tuliluffy cerámica azul", 390, 4),
            new Variant("crema", "Tuliluffy marfil", 420, 7),
            new Variant("verde", "Tuliluffy verde valle", 450, 9),
            new Variant("roja", "Tuliluffy festival", 550, 12),
            new Variant("madera", "Tuliluffy madera", 490, 10),
            new Variant("flor", "Tuliluffy margarita", 600, 15),
        };

        [MenuItem("Villa del Chef/Tuliluffy/01 - Instalar pack (7 variantes)")]
        public static void Install()
        {
            EnsureDirectory(Prefabs);
            EnsureDirectory(Furniture);
            // Paso A: Configurar todos los TextureImporters dentro de StartAssetEditing
            // para evitar que el SpriteAtlas reconstruya 10 páginas por cada archivo individual.
            AssetDatabase.StartAssetEditing();
            try
            {
                SetSpriteImport(Mystery);
                foreach (Variant variant in Items)
                {
                    for (int i = 0; i < FrameCount; i++)
                    {
                        string png = $"{Art}/{variant.key}/tuliluffy_{variant.key}_sway_{i:00}.png";
                        SetSpriteImport(png);
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.Refresh();

            int installed = 0;
            foreach (Variant variant in Items)
            {
                Sprite[] frames = new Sprite[FrameCount];
                bool missing = false;
                for (int i = 0; i < FrameCount; i++)
                {
                    string png = $"{Art}/{variant.key}/tuliluffy_{variant.key}_sway_{i:00}.png";
                    frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(png);
                    if (frames[i] == null) { missing = true; Debug.LogError("[Tuliluffy] No se pudo cargar: " + png); break; }
                }
                if (missing) continue;

                // SpriteRenderer en un único hijo Visual, para que la transformación de
                // la maceta y la coordenada del GridObject permanezcan inmóviles.
                GameObject root = new GameObject($"Tuliluffy_{variant.key}");
                GridObject grid = root.AddComponent<GridObject>();
                grid.blocksWalkability = true;
                grid.playerMovable = true;
                var collider = root.AddComponent<BoxCollider2D>();
                collider.size = new Vector2(0.55f, 0.25f);
                collider.offset = new Vector2(0f, 0.12f);
                collider.isTrigger = false;

                var child = new GameObject("Visual");
                child.transform.SetParent(root.transform, false);
                child.transform.localScale = Vector3.one * VisualScale;
                child.transform.localPosition = new Vector3(0f, 0.03f, 0f);
                var renderer = child.AddComponent<SpriteRenderer>();
                renderer.sprite = frames[0];
                renderer.sortingOrder = 10;
                var animator = child.AddComponent<TuliluffySwayAnimator>();
                animator.frames = frames;
                animator.framesPerSecond = 8f;

                string prefabPath = $"{Prefabs}/Tuliluffy_{variant.key}.prefab";
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
                UnityEngine.Object.DestroyImmediate(root);
                if (prefab == null) { Debug.LogError("[Tuliluffy] Prefab falló: " + prefabPath); continue; }

                string id = $"decor_tuliluffy_{variant.key}";
                string soPath = $"{Furniture}/{id}.asset";
                FurnitureSO data = AssetDatabase.LoadAssetAtPath<FurnitureSO>(soPath);
                if (data == null)
                {
                    data = ScriptableObject.CreateInstance<FurnitureSO>();
                    AssetDatabase.CreateAsset(data, soPath);
                }
                data.furnitureID = id;
                data.furnitureName = variant.display;
                data.category = FurnitureCategory.Decoracion;
                data.prefab = prefab;
                data.shopIcon = frames[0];
                data.spriteFront = frames[0];
                data.spriteBack = null; // Frontal intencional; no inventar otras perspectivas.
                data.spriteSideRight = null;
                data.spriteSideLeft = null;
                data.sizeX = 1;
                data.sizeY = 1;
                data.useKitchenModules = false;
                data.cost = variant.cost;
                data.sellPrice = variant.cost / 2;
                data.unlockLevel = variant.level;
                data.comfortRating = 2;
                data.description = "Maceta decorativa de Tuliluffy. Se balancea suavemente al pasar el tiempo.";
                EditorUtility.SetDirty(data);
                installed++;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Tuliluffy] {installed}/{Items.Length} FurnitureSO y prefabs instalados. Ninguna escena modificada.");
        }

        [MenuItem("Villa del Chef/Tuliluffy/02 - Validar instalación")]
        public static void Validate()
        {
            int problems = 0;
            foreach (Variant variant in Items)
            {
                string id = $"decor_tuliluffy_{variant.key}";
                var so = AssetDatabase.LoadAssetAtPath<FurnitureSO>($"{Furniture}/{id}.asset");
                if (so == null || so.furnitureID != id || so.category != FurnitureCategory.Decoracion || so.prefab == null)
                { Debug.LogError("[Tuliluffy] SO/prefab ausente: " + id); problems++; continue; }
                var anim = so.prefab.GetComponentInChildren<TuliluffySwayAnimator>();
                if (anim == null || anim.frames == null || anim.frames.Length != FrameCount)
                { Debug.LogError("[Tuliluffy] Animación incorrecta: " + id); problems++; }
                for (int i = 0; i < FrameCount; i++)
                {
                    string path = $"{Art}/{variant.key}/tuliluffy_{variant.key}_sway_{i:00}.png";
                    var texture = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (texture == null || texture.spritePixelsPerUnit != 16 || texture.filterMode != FilterMode.Point || texture.mipmapEnabled)
                    { Debug.LogError("[Tuliluffy] Import incorrecto: " + path); problems++; }
                }
            }
            if (problems == 0) Debug.Log("[Tuliluffy] PASS: 7 FurnitureSO, 7 prefabs, 112 frames y configuración pixel-art.");
            else Debug.LogError($"[Tuliluffy] FAIL: {problems} incidencias.");
        }

        private static bool SetSpriteImport(string path)
        {
            var imp = AssetImporter.GetAtPath(path) as TextureImporter;
            if (imp == null) return false;
            TextureImporterSettings settings = new TextureImporterSettings();
            imp.ReadTextureSettings(settings);
            bool dirty = imp.textureType != TextureImporterType.Sprite ||
                         imp.spritePixelsPerUnit != 16 ||
                         imp.filterMode != FilterMode.Point ||
                         imp.mipmapEnabled ||
                         imp.textureCompression != TextureImporterCompression.Uncompressed ||
                         settings.spriteAlignment != (int)SpriteAlignment.Custom ||
                         Vector2.Distance(settings.spritePivot, new Vector2(0.5f, 0.02f)) > 0.001f;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = 16;
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = new Vector2(0.5f, 0.02f);
            imp.SetTextureSettings(settings);
            imp.spritePivot = new Vector2(0.5f, 0.02f);
            imp.filterMode = FilterMode.Point;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.maxTextureSize = 256;
            if (dirty) imp.SaveAndReimport();
            return true;
        }

        private static void EnsureDirectory(string fullPath)
        {
            var pieces = fullPath.Split('/');
            string parent = pieces[0];
            for (int i = 1; i < pieces.Length; i++)
            {
                string path = parent + "/" + pieces[i];
                if (!AssetDatabase.IsValidFolder(path)) AssetDatabase.CreateFolder(parent, pieces[i]);
                parent = path;
            }
        }
    }
}
#endif
