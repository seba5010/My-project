#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.NPC;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Hornea las siete habitaciones de tienda en 04_ShopInterior para que
    /// existan en Edit Mode, separadas lado a lado para poder editarlas a mano.
    /// En runtime sólo se activa la habitación de la tienda actual.
    /// </summary>
    public static class ShopInteriorBakeEditor
    {
        private const string ScenePath = "Assets/_Projet/Scenes/04_ShopInterior.unity";
        private const string ContainerName = "--- BAKED SHOP INTERIORS ---";
        private const float RoomSpacing = 30f;

        private static readonly (string id, string displayName, string npcID)[] Shops =
        {
            ("shop_marina",      "Pescadería de Marina",         "npc_marina"),
            ("shop_bruno",       "Carnicería de Bruno",          "npc_bruno"),
            ("shop_elena",       "Verdulería de Elena",          "npc_elena"),
            ("shop_tomas",       "Panadería y Molino de Tomás",   "npc_tomas"),
            ("shop_lucas",       "Carpintería de Lucas",         "npc_lucas"),
            ("shop_condimentos", "Especias del Valle",        "npc_condimentos"),
            ("shop_amelia",      "Bazar de Amelia",              "npc_amelia"),
            ("shop_sofia",       "Quesería y Botánica de Sofía", "npc_sofia")
        };

        [MenuItem("Tools/Villa del Chef/Urbanismo/Hornear los 7 Interiores de Tiendas Editables", false, 192)]
        public static void BakeAllShopInteriorsFromMenu()
        {
            BakeAllShopInteriors();
        }

        public static void BakeAllShopInteriorsBatchMode()
        {
            BakeAllShopInteriors(false);
        }

        /// <summary>
        /// Devuelve true si la escena quedó horneada y guardada.
        /// Si ya existen interiores horneados, se pide confirmación antes de
        /// reemplazarlos para no perder ediciones manuales.
        /// </summary>
        public static bool BakeAllShopInteriors(bool confirmOverwrite = true)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogError("[ShopInteriorBake] Sal de Play Mode antes de hornear los interiores.");
                return false;
            }

            Scene scene = SceneManager.GetActiveScene();
            if (scene.path != ScenePath)
            {
                if (scene.isDirty)
                {
                    Debug.LogError("[ShopInteriorBake] La escena activa tiene cambios sin guardar. Guarda o descarta los cambios antes de hornear.");
                    return false;
                }

                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }

            ShopInteriorController controller = Object.FindAnyObjectByType<ShopInteriorController>(FindObjectsInactive.Include);
            if (controller == null)
            {
                Debug.LogError("[ShopInteriorBake] No se encontró ShopInteriorController en 04_ShopInterior.");
                return false;
            }

            string previousShopID = controller.shopID;
            string previousShopName = controller.shopName;
            string previousNpcID = controller.npcID;
            bool previousPreferBaked = controller.preferBakedRooms;

            // Eliminar un horneado anterior. Si hay ediciones manuales en las
            // habitaciones, el menú debe confirmar antes de reemplazarlas.
            BakedShopRoom[] oldRooms = Object.FindObjectsByType<BakedShopRoom>(FindObjectsInactive.Include);
            if (oldRooms.Length > 0 && confirmOverwrite)
            {
                bool replace = EditorUtility.DisplayDialog(
                    "Rehacer interiores de tiendas",
                    "Ya existen interiores horneados en 04_ShopInterior. " +
                    "Si los has editado a mano, esos cambios se perderán al rehornear. " +
                    "¿Deseas reemplazarlos de todos modos?",
                    "Reemplazar",
                    "Cancelar");

                if (!replace)
                {
                    Debug.Log("[ShopInteriorBake] Horneado cancelado por el usuario.");
                    return false;
                }
            }
            else if (oldRooms.Length > 0)
            {
                Debug.LogWarning("[ShopInteriorBake] Rehorneando interiores existentes; se reemplazarán las habitaciones actuales.");
            }

            foreach (BakedShopRoom oldRoom in oldRooms)
            {
                if (oldRoom != null)
                {
                    Undo.DestroyObjectImmediate(oldRoom.gameObject);
                }
            }

            GameObject oldContainer = GameObject.Find(ContainerName);
            if (oldContainer != null)
            {
                Undo.DestroyObjectImmediate(oldContainer);
            }

            GameObject container = new GameObject(ContainerName);
            Undo.RegisterCreatedObjectUndo(container, "Crear contenedor de interiores horneados");
            container.transform.position = Vector3.zero;

            Undo.RecordObject(controller, "Configurar interiores horneados");
            controller.preferBakedRooms = true;

            for (int i = 0; i < Shops.Length; i++)
            {
                var shop = Shops[i];
                GameObject room = controller.BuildShopEnvironmentForEditor(shop.id, shop.displayName, shop.npcID);
                if (room == null)
                {
                    Debug.LogError($"[ShopInteriorBake] No se pudo construir el interior de '{shop.id}'.");
                    continue;
                }

                room.name = $"SHOP_ROOM_{shop.id}";
                room.transform.SetParent(container.transform, false);
                room.transform.localPosition = new Vector3(i * RoomSpacing, 0f, 0f);
                room.transform.localRotation = Quaternion.identity;
                room.transform.localScale = Vector3.one;

                BakedShopRoom marker = room.AddComponent<BakedShopRoom>();
                marker.shopID = shop.id;

                Undo.RegisterCreatedObjectUndo(room, $"Hornear interior {shop.displayName}");
                room.SetActive(true);
                EditorUtility.SetDirty(marker);
                EditorUtility.SetDirty(room);
            }

            // Restaurar los valores originales del inspector; el runtime los
            // reemplaza con la tienda seleccionada por ShopTransitionManager.
            controller.shopID = previousShopID;
            controller.shopName = previousShopName;
            controller.npcID = previousNpcID;
            controller.preferBakedRooms = previousPreferBaked;
            EditorUtility.SetDirty(controller);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();

            Debug.Log($"<color=#27AE60><b>[ShopInteriorBake]</b></color> {Shops.Length} interiores horneados en 04_ShopInterior " +
                      $"y visibles en Edit Mode (guardado: {saved}).");
            return saved;
        }
    }
}
#endif
