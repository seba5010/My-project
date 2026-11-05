#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.NPC;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Convierte el mapa visible en Edit Mode en la autoridad del layout jugable.
    /// Nunca reconstruye una ciudad que ya contiene objetos, por lo que conserva
    /// edificios y posiciones acomodados manualmente.
    /// </summary>
    public static class AuthoredWorldLayoutEditor
    {
        private const string BakeRequestPath = "Temp/bake_authored_world_layout.flag";

        [InitializeOnLoadMethod]
        private static void RunRequestedBakeAfterReload()
        {
            EditorApplication.delayCall += () =>
            {
                if (!System.IO.File.Exists(BakeRequestPath)) return;

                try
                {
                    System.IO.File.Delete(BakeRequestPath);
                }
                catch (System.Exception exception)
                {
                    Debug.LogError($"[AuthoredWorldLayout] No se pudo consumir la solicitud de horneado: {exception.Message}");
                    return;
                }

                BakeVisibleWorldLayout();
            };
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Hornear edificios visibles y conservar posiciones", false, 190)]
        public static void BakeVisibleWorldLayout()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[AuthoredWorldLayout] Sal de Play Mode antes de hornear el mapa.");
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded)
            {
                Debug.LogError("[AuthoredWorldLayout] No hay una escena cargada.");
                return;
            }

            VicunaCityWorldManager city = Object.FindAnyObjectByType<VicunaCityWorldManager>(FindObjectsInactive.Include);
            if (city == null)
            {
                GameObject cityRoot = new GameObject("[City_Vicuna_World]");
                Undo.RegisterCreatedObjectUndo(cityRoot, "Crear raiz urbana editable");
                city = cityRoot.AddComponent<VicunaCityWorldManager>();
            }

            bool generatedMissingWorld = false;
            if (!city.HasBakedWorldContent())
            {
                Undo.RegisterFullObjectHierarchyUndo(city.gameObject, "Hornear ciudad visible");
                city.BuildOrRebuildCity(true);
                generatedMissingWorld = true;
            }

            city.buildOnStart = false;
            EditorUtility.SetDirty(city);

            RestaurantBootstrap bootstrap = Object.FindAnyObjectByType<RestaurantBootstrap>(FindObjectsInactive.Include);
            if (bootstrap != null)
            {
                bootstrap.respectAuthoredWorldLayout = true;
                EditorUtility.SetDirty(bootstrap);
            }

            GridManager grid = Object.FindAnyObjectByType<GridManager>(FindObjectsInactive.Include);
            int syncedVendors = 0;
            if (grid != null)
            {
                foreach (VendorBuilding vendor in Object.FindObjectsByType<VendorBuilding>(
                    FindObjectsInactive.Include))
                {
                    if (vendor == null || vendor.associatedNPC == null) continue;

                    Vector2Int origin = GridOriginFromCenter(grid, vendor.transform.position, vendor.sizeX, vendor.sizeY);
                    if (!grid.IsPlacementInsideGrid(origin, vendor.sizeX, vendor.sizeY))
                    {
                        Debug.LogWarning($"[AuthoredWorldLayout] '{vendor.name}' queda fuera de la grilla funcional; " +
                            "su Transform se conserva, pero no se cambio gridPosition.", vendor);
                        continue;
                    }

                    if (vendor.gridPosition != origin)
                    {
                        Undo.RecordObject(vendor, "Sincronizar tienda con posicion visible");
                        vendor.gridPosition = origin;
                        EditorUtility.SetDirty(vendor);
                    }
                    syncedVendors++;
                }
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Selection.activeGameObject = city.gameObject;

            Debug.Log($"[AuthoredWorldLayout] Escena '{scene.name}' guardada. " +
                $"Ciudad generada={generatedMissingWorld}; tiendas sincronizadas={syncedVendors}. " +
                "Play Mode respetara las posiciones y la visibilidad del Editor.");
        }

        internal static Vector2Int GridOriginFromCenter(GridManager grid, Vector3 worldPosition, int sizeX, int sizeY)
        {
            float safeCellSize = Mathf.Max(0.0001f, grid.cellSize);
            int x = Mathf.RoundToInt((worldPosition.x - grid.gridOrigin.x) / safeCellSize - sizeX * 0.5f);
            int y = Mathf.RoundToInt((worldPosition.y - grid.gridOrigin.y) / safeCellSize - sizeY * 0.5f);
            return new Vector2Int(x, y);
        }
    }
}
#endif
