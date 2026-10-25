#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Building.Decorations;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Paso 05, ejecutar una sola vez DESPUÉS de 01 y 03.
    /// No sobrescribe proyectos ajenos, escenas, FurnitureSO ni guardados.
    /// Vuelve a ejecutar 05 si se reinstalan los prefabs desde 01.
    /// </summary>
    public static class TuliluffyActionBridgeInstaller
    {
        private const string Prefabs = "Assets/_Projet/Prefabs/Furniture/Tuliluffy";
        private static readonly string[] Variants =
            { "terracota", "azul", "crema", "verde", "roja", "madera", "flor" };

        [MenuItem("Villa del Chef/Tuliluffy/05 - Conectar reacciones del juego")]
        public static void Install()
        {
            int success = 0;
            foreach (string variant in Variants)
            {
                string path = $"{Prefabs}/Tuliluffy_{variant}.prefab";
                if (AssetDatabase.LoadAssetAtPath<GameObject>(path) == null)
                {
                    Debug.LogError("[Tuliluffy V3] Prefab inexistente: " + path);
                    continue;
                }
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    var grid = root.GetComponent<GridObject>();
                    var anim = root.GetComponentInChildren<TuliluffyPersonalityAnimator>(true);
                    if (grid == null || anim == null)
                    {
                        Debug.LogError("[Tuliluffy V3] Falta GridObject o PersonalityAnimator en " + path +
                            ". Ejecuta primero instaladores 01 y 03.");
                        continue;
                    }
                    if (root.GetComponent<TuliluffyActionBridge>() == null)
                        root.AddComponent<TuliluffyActionBridge>();
                    Transform hit = root.transform.Find("TuliluffyTapArea");
                    if (hit == null)
                    {
                        GameObject go = new GameObject("TuliluffyTapArea");
                        go.transform.SetParent(root.transform, false);
                        hit = go.transform;
                    }
                    // Collider de selección no sólido. El collider original de maceta
                    // y el bloqueo de 1 celda permanecen intactos.
                    var box = hit.GetComponent<BoxCollider2D>();
                    if (box == null) box = hit.gameObject.AddComponent<BoxCollider2D>();
                    box.isTrigger = true;
                    box.size = new Vector2(1.08f, 1.60f);
                    box.offset = new Vector2(0f, 0.85f);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                    success++;
                }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[Tuliluffy V3] Reacciones conectadas: {success}/7 prefabs. No se cambiaron escenas ni guardados.");
        }

        [MenuItem("Villa del Chef/Tuliluffy/06 - Validar reacciones y zona táctil")]
        public static void Validate()
        {
            int errors = 0;
            foreach (string variant in Variants)
            {
                string path = $"{Prefabs}/Tuliluffy_{variant}.prefab";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var bridge = prefab != null ? prefab.GetComponent<TuliluffyActionBridge>() : null;
                var grid = prefab != null ? prefab.GetComponent<GridObject>() : null;
                var anim = prefab != null ? prefab.GetComponentInChildren<TuliluffyPersonalityAnimator>(true) : null;
                var hit = prefab != null ? prefab.transform.Find("TuliluffyTapArea") : null;
                var hitbox = hit != null ? hit.GetComponent<BoxCollider2D>() : null;
                if (bridge == null || grid == null || anim == null || hitbox == null || !hitbox.isTrigger)
                {
                    errors++;
                    Debug.LogError("[Tuliluffy V3] Validación FAIL: " + variant);
                }
            }
            if (errors == 0) Debug.Log("[Tuliluffy V3] PASS: 7 prefabs, 7 bridges y 7 zonas táctiles no sólidas.");
            else Debug.LogError($"[Tuliluffy V3] FAIL: {errors} prefabs con problemas.");
        }
    }
}
#endif
