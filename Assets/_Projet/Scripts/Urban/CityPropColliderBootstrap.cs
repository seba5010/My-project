using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Añade colliders físicos a los props serializados de la calle que no los tenían
    /// (UAT-037) sin editar el YAML de la escena. Se ejecuta solo en 02_Restaurant.
    /// No toca Scenery_Left/Right ni el vano del arco para no bloquear el corredor.
    /// </summary>
    public static class CityPropColliderBootstrap
    {
        private const string RestaurantSceneName = "02_Restaurant";

        private static readonly string[] FullPropNames =
        {
            "Decor_Planter_Sidewalk",
            "Decor_Planter_Entrance_Right",
            "Decor_Planter_Entrance_Left",
            "Decor_Pirca_NorthWest",
            "Decor_Pirca_NorthEast",
            "Town_TrashBin"
        };

        private static readonly string[] BasePropNames =
        {
            "Town_StreetLamp_South",
            "Town_StreetLamp_North",
            "Town_StreetLamp_TorreBauer",
            "Town_StreetLamp_Center",
            "Town_Bollard_1",
            "Town_Bollard_2"
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void HookSceneLoaded()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void EnsureInitialScene()
        {
            EnsureForScene(SceneManager.GetActiveScene());
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureForScene(scene);
        }

        public static void EnsureForScene(Scene scene)
        {
            if (!scene.IsValid() || scene.name != RestaurantSceneName) return;

            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include))
            {
                if (go == null) continue;
                if (System.Array.IndexOf(FullPropNames, go.name) >= 0)
                {
                    EnsureCollider(go, fullSprite: true);
                }
                else if (System.Array.IndexOf(BasePropNames, go.name) >= 0)
                {
                    EnsureCollider(go, fullSprite: false);
                }
            }
        }

        public static bool EnsureCollider(GameObject go, bool fullSprite)
        {
            if (go == null || go.GetComponent<Collider2D>() != null) return false;

            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) return false;

            BoxCollider2D box = go.AddComponent<BoxCollider2D>();
            if (fullSprite)
            {
                // localBounds está en unidades locales del sprite, por lo que respeta
                // el PPU, el pivote y la escala del Transform.
                Bounds local = renderer.localBounds;
                box.size = local.size;
                box.offset = local.center;
            }
            else
            {
                // Faroles y bolardos: solo la base, no la copa/brazo superior.
                box.size = new Vector2(0.38f, 0.38f);
                box.offset = new Vector2(0f, 0.19f);
            }

            box.isTrigger = false;
            return true;
        }
    }
}
