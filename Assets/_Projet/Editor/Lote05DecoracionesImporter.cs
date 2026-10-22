#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Lote 05. Configura PNG individuales opcionales. NUNCA instancia muebles ni
    /// modifica escenas o guardados. Los elementos murales deben ser no bloqueantes.
    /// </summary>
    public static class Lote05DecoracionesImporter
    {
        private const string Folder = "Assets/_Projet/Art/Furniture/Decorations/Lote05";
        private static readonly string[] Files = {
            "wall_lantern_elqui.png", "menu_chalkboard_elqui.png",
            "clock_wood_vicuna.png", "painting_torre_bauer.png",
            "lamp_pendant_copper.png"
        };

        [MenuItem("Villa del Chef/Lote 05/Importar sprites decorativos")]
        public static void ImportSprites()
        {
            int count = 0;
            foreach (string name in Files)
            {
                string path = Folder + "/" + name;
                var importer = AssetImporter.GetAtPath(path) as TextureImporter;
                if (importer == null) { Debug.LogWarning("[Lote05] No encontrado: " + path); continue; }
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 128;
                importer.spritePivot = new Vector2(0.5f, 0.5f);
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.maxTextureSize = 256;
                importer.SaveAndReimport();
                count++;
            }
            Debug.Log("[Lote05] Importados " + count + "/" + Files.Length + " sprites. No se cambió la escena.");
        }

        [MenuItem("Villa del Chef/Lote 05/Auditar decoraciones en escena")]
        public static void AuditDecorations()
        {
            // No tocar la escena: solo comprobar que las decoraciones se mantienen fuera
            // del sistema de ocupación y de los colliders sólidos de los pasillos.
            var found = Object.FindObjectsByType<SpriteRenderer>();
            int checkedObjects = 0;
            int issues = 0;
            foreach (var sr in found)
            {
                if (sr == null || sr.sprite == null) continue;
                string path = AssetDatabase.GetAssetPath(sr.sprite);
                if (string.IsNullOrEmpty(path) || !path.StartsWith(Folder)) continue;
                checkedObjects++;
                if (sr.GetComponentInParent<GridObject>() != null)
                {
                    Debug.LogWarning("[Lote05] Decoración ocupa GridObject, revisar: " + sr.name, sr);
                    issues++;
                }
                var colliders = sr.GetComponentsInParent<Collider2D>(true);
                foreach (var collider in colliders)
                {
                    if (collider.enabled && !collider.isTrigger)
                    {
                        Debug.LogWarning("[Lote05] Collider sólido detectado: " + sr.name, sr);
                        issues++; break;
                    }
                }
            }
            Debug.Log("[Lote05] Diagnóstico: " + checkedObjects + " decoraciones revisadas; " + issues + " incidencias. No hubo cambios automáticos.");
        }
    }
}
#endif
