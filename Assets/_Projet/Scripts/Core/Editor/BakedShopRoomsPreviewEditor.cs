#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.NPC;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Atajos para revisar y editar a mano los siete interiores horneados.
    /// Las habitaciones están una al lado de la otra en 04_ShopInterior y en
    /// runtime sólo se activa la tienda seleccionada.
    /// </summary>
    public static class BakedShopRoomsPreviewEditor
    {
        private const string ShopScenePath = "Assets/_Projet/Scenes/04_ShopInterior.unity";
        private const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";
        private const string ContainerName = "--- BAKED SHOP INTERIORS ---";
        private const string OpenRequestPath = "Temp/open_baked_interiors.flag";
        private const string FocusStorefrontsRequestPath = "Temp/focus_storefronts.flag";
        private const string ReturnRequestPath = "Temp/return_to_restaurant.flag";

        [InitializeOnLoadMethod]
        private static void CheckRequestedNavigation()
        {
            EditorApplication.delayCall += () =>
            {
                if (File.Exists(ReturnRequestPath))
                {
                    try { File.Delete(ReturnRequestPath); } catch { }
                    ReturnToRestaurant();
                    return;
                }

                if (File.Exists(FocusStorefrontsRequestPath))
                {
                    try { File.Delete(FocusStorefrontsRequestPath); } catch { }
                    FocusStorefronts();
                    return;
                }

                if (File.Exists(OpenRequestPath))
                {
                    try { File.Delete(OpenRequestPath); } catch { }
                    OpenBakedInteriors();
                }
            };
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Abrir los 7 Interiores Horneados", false, 193)]
        public static void OpenBakedInteriors()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BakedPreview] Sal de Play Mode para editar los interiores.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ShopScenePath)
            {
                scene = EditorSceneManager.OpenScene(ShopScenePath, OpenSceneMode.Single);
            }

            GameObject container = GameObject.Find(ContainerName);
            if (container == null)
            {
                Debug.LogError($"[BakedPreview] No se encontró '{ContainerName}' en 04_ShopInterior. " +
                               "Ejecuta primero 'Hornear los 7 Interiores de Tiendas Editables'.");
                return;
            }

            BakedShopRoom[] rooms = container.GetComponentsInChildren<BakedShopRoom>(true);
            Selection.objects = rooms
                .Where(room => room != null)
                .Select(room => room.gameObject)
                .ToArray();

            EditorApplication.delayCall += () =>
            {
                SceneView view = SceneView.lastActiveSceneView;
                if (view != null)
                {
                    view.FrameSelected();
                    view.Repaint();
                }
                EditorGUIUtility.PingObject(container);
            };

            Debug.Log($"<color=#27AE60><b>[BakedPreview]</b></color> {rooms.Length} interiores horneados visibles. " +
                      "Selecciona una habitación en el Hierarchy para editarla.");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Enfocar las 7 Tiendas del Bulevar", false, 195)]
        public static void FocusStorefronts()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BakedPreview] Sal de Play Mode para editar las tiendas.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != RestaurantScenePath)
            {
                scene = EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            }

            GameObject[] storefronts = Object.FindObjectsByType<VendorBuilding>(FindObjectsInactive.Include)
                .Where(vendor => vendor != null &&
                                 vendor.gameObject.scene == scene &&
                                 vendor.gameObject.name.StartsWith("Tienda_"))
                .Select(vendor => vendor.gameObject)
                .ToArray();

            if (storefronts.Length == 0)
            {
                Debug.LogError("[BakedPreview] No se encontraron las 7 tiendas Tienda_* en 02_Restaurant.");
                return;
            }

            Selection.objects = storefronts;
            EditorApplication.delayCall += () =>
            {
                SceneView view = SceneView.lastActiveSceneView;
                if (view != null)
                {
                    view.FrameSelected();
                    view.Repaint();
                }
            };

            Debug.Log($"<color=#27AE60><b>[BakedPreview]</b></color> {storefronts.Length} tiendas del bulevar seleccionadas.");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Volver a 02_Restaurant", false, 194)]
        public static void ReturnToRestaurant()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("[BakedPreview] Sal de Play Mode para volver al restaurante.");
                return;
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            if (SceneManager.GetActiveScene().path != RestaurantScenePath)
            {
                EditorSceneManager.OpenScene(RestaurantScenePath, OpenSceneMode.Single);
            }
        }
    }
}
#endif

// Recompilación para enfocar las fachadas.
