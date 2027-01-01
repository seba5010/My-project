using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Añade colliders físicos a los props serializados de la calle que no los tenían
    /// (UAT-037) sin editar el YAML de la escena. Se ejecuta en 02_Restaurant y en las
    /// escenas de ciudad (05_Vicuna o Ciudad_Base).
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
            if (!scene.IsValid()) return;
            bool esRestaurante = string.Equals(scene.name, RestaurantSceneName, System.StringComparison.OrdinalIgnoreCase);
            if (!esRestaurante && !CiudadSecciones.EsEscenaCiudad(scene.name)) return;

            GameObject wallLeft = null;
            GameObject wallRight = null;

            // Inspeccionar solo los objetos de esta escena.
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
                {
                    if (tr == null) continue;
                    GameObject go = tr.gameObject;
                    if (wallLeft == null && go.name == "Wall_Top_Left") wallLeft = go;
                    if (wallRight == null && go.name == "Wall_Top_Right") wallRight = go;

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

            // Calibracion de muros superiores para garantizar que no obstruyan el umbral de entrada (UAT-037/VDC-CITY-002)
            if (wallLeft != null)
            {
                var box = wallLeft.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    box.size = new Vector2(6.8f, 1.9f);
                    box.offset = new Vector2(-0.1f, 0f);
                }
            }

            if (wallRight != null)
            {
                var box = wallRight.GetComponent<BoxCollider2D>();
                if (box != null)
                {
                    box.size = new Vector2(6.8f, 1.9f);
                    box.offset = new Vector2(0.1f, 0f);
                }
            }
        }

        public static bool EnsureCollider(GameObject go, bool fullSprite)
        {
            if (go == null) return false;
            Collider2D existing = go.GetComponent<Collider2D>();
            if (existing != null && !(existing is BoxCollider2D)) return false;

            SpriteRenderer renderer = go.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) return false;

            BoxCollider2D box = existing as BoxCollider2D;
            bool added = box == null;
            if (added) box = go.AddComponent<BoxCollider2D>();
            if (fullSprite)
            {
                Bounds local = renderer.localBounds;
                float height = Mathf.Clamp(local.size.y * 0.24f, 0.32f, 0.8f);
                box.size = new Vector2(local.size.x * 0.78f, height);
                box.offset = new Vector2(local.center.x, local.min.y + height * 0.5f + 0.04f);
            }
            else
            {
                // Faroles y bolardos: solo la base, no la copa/brazo superior.
                box.size = new Vector2(0.38f, 0.38f);
                box.offset = new Vector2(0f, 0.19f);
            }

            box.isTrigger = false;
            return added;
        }
    }
}
