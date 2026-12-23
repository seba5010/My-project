using UnityEngine;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Instalador idempotente de las mini funciones de los props decorativos de cocina.
    /// Se invoca desde RestaurantBootstrap en 02_Restaurant: agrega los componentes y un
    /// collider de interacción (trigger, no bloquea el paso) sin editar la escena a mano.
    ///
    /// No agrega luces, halos ni resplandores frontales (R10): solo lógica + collider.
    /// </summary>
    public static class KitchenPropFunctionsInstaller
    {
        public const string SpiceShelfName = "Prop_SpiceShelf_Low";
        public const string WasteBinName = "Prop_WasteBin";
        public const string CartServiceName = "Prop_CartService";

        public static readonly string[] PlantNames =
        {
            "Prop_Plant_Wash", "Prop_Plant_Storage", "Prop_Plant_Dispatch"
        };

        // Tamaños en unidades de mundo: se dividen por la escala del prop.
        private static readonly Vector2 SpiceShelfColliderSize = new Vector2(0.9f, 0.7f);
        private static readonly Vector2 SpiceShelfColliderOffset = new Vector2(0f, 0.35f);
        private static readonly Vector2 PlantColliderSize = new Vector2(0.5f, 0.7f);
        private static readonly Vector2 PlantColliderOffset = new Vector2(0f, 0.3f);
        private static readonly Vector2 WasteBinColliderSize = new Vector2(0.45f, 0.45f);
        private static readonly Vector2 WasteBinColliderOffset = new Vector2(0f, 0.2f);
        private static readonly Vector2 CartColliderSize = new Vector2(0.6f, 0.6f);
        private static readonly Vector2 CartColliderOffset = new Vector2(0f, 0.3f);

        /// <summary>
        /// Instala todas las funciones en la escena activa. Devuelve cuántos props
        /// recibieron su componente por primera vez (0 en una segunda pasada).
        /// </summary>
        public static int InstallAll()
        {
            int installed = 0;

            GameObject spiceShelf = FindProp(SpiceShelfName);
            if (spiceShelf != null)
            {
                var shelf = spiceShelf.GetComponent<SpriteRenderer>();
                if (shelf != null && shelf.sprite != null && shelf.sprite.name == "wall_shelf_spices")
                {
                    // El dibujo ocupa las 40 columnas centrales de 48.
                    var t = shelf.transform;
                    var scale = t.localScale;
                    scale.x *= 0.96f / Mathf.Max(0.001f, shelf.bounds.size.x * 40f / 48f);
                    t.localScale = scale;
                    // Las seis filas inferiores del lienzo son transparentes.
                    var bounds = shelf.bounds;
                    t.position += new Vector3(-7.5f - bounds.center.x,
                        -10.94f - (bounds.min.y + bounds.size.y * 6f / 24f), 0f);
                }
                installed += InstallIfMissing<SpiceShelfFunction>(spiceShelf, SpiceShelfColliderSize, SpiceShelfColliderOffset);
            }

            foreach (string plantName in PlantNames)
            {
                GameObject plant = FindProp(plantName);
                if (plant != null) installed += InstallIfMissing<PlantWateringFunction>(plant, PlantColliderSize, PlantColliderOffset);
            }

            GameObject wasteBin = FindProp(WasteBinName);
            if (wasteBin != null) installed += InstallIfMissing<WasteBinFunction>(wasteBin, WasteBinColliderSize, WasteBinColliderOffset);

            GameObject cart = FindProp(CartServiceName);
            if (cart != null) installed += InstallIfMissing<ServiceCartFunction>(cart, CartColliderSize, CartColliderOffset);

            return installed;
        }

        private static int InstallIfMissing<T>(GameObject target, Vector2 worldSize, Vector2 worldOffset) where T : Component
        {
            bool isNew = target.GetComponent<T>() == null;
            InstallComponent<T>(target, worldSize, worldOffset);
            return isNew ? 1 : 0;
        }

        /// <summary>
        /// Agrega el componente si falta y garantiza el collider de interacción.
        /// Es idempotente: devuelve el componente existente si ya estaba.
        /// </summary>
        public static T InstallComponent<T>(GameObject target, Vector2 worldColliderSize, Vector2 worldColliderOffset) where T : Component
        {
            if (target == null) return null;
            T component = target.GetComponent<T>();
            if (component == null) component = target.AddComponent<T>();
            EnsureInteractionCollider(target, worldColliderSize, worldColliderOffset);
            return component;
        }

        /// <summary>
        /// Collider de interacción tipo trigger (no bloquea al jugador). Si el prop ya
        /// tiene un collider (autoría de escena), no se modifica.
        /// </summary>
        public static BoxCollider2D EnsureInteractionCollider(GameObject target, Vector2 worldSize, Vector2 worldOffset)
        {
            if (target == null) return null;

            BoxCollider2D collider = target.GetComponent<BoxCollider2D>();
            if (collider != null) return collider;

            collider = target.AddComponent<BoxCollider2D>();
            collider.isTrigger = true;

            Vector3 lossy = target.transform.lossyScale;
            float sx = Mathf.Max(0.001f, Mathf.Abs(lossy.x));
            float sy = Mathf.Max(0.001f, Mathf.Abs(lossy.y));
            collider.size = new Vector2(Mathf.Max(0.05f, worldSize.x / sx), Mathf.Max(0.05f, worldSize.y / sy));
            collider.offset = new Vector2(worldOffset.x / sx, worldOffset.y / sy);
            return collider;
        }

        /// <summary>Busca un prop por nombre, incluidos objetos inactivos.</summary>
        public static GameObject FindProp(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == name && all[i].gameObject.scene == scene) return all[i].gameObject;
            }
            return null;
        }
    }
}
