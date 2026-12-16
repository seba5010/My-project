using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Save;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Instala los objetos investigables de recetas secretas en 02_Restaurant
    /// de manera idempotente y en coordenadas accesibles de Vicuña sin alterar el archivo YAML.
    /// </summary>
    public static class RecipeDiscoveryWorldBootstrap
    {
        private const string RestaurantSceneName = "02_Restaurant";
        private const string CitySceneName = "05_Vicuna";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnSceneLoaded()
        {
            EnsureDiscoverySpots(SceneManager.GetActiveScene());
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            EnsureDiscoverySpots(scene);
        }

        public static void EnsureDiscoverySpots(Scene scene)
        {
            if (!scene.IsValid()) return;
            bool isRestaurant = scene.name == RestaurantSceneName || scene.name == "Restaurant";
            bool isCity = scene.name == CitySceneName;
            if (!isRestaurant && !isCity) return;

            // Verificar si ya existen los escondites en la escena
            if (Object.FindAnyObjectByType<SecretRecipeCache>() != null) return;

            // Contenedor organizado en la jerarquía
            GameObject container = new GameObject("RecipeDiscovery_WorldCaches");

            if (isRestaurant)
            {
                // 1. Caja de recetas en el restaurante (zona transitable interior)
                CreateSpot(container.transform, "Spot_Caja_Restaurante",
                    new Vector3(6.0f, 2.5f, 0f),
                    "RecipeDiscovery/Clues/clue_01_caja_pastel",
                    "RecipeDiscovery/World/obj_caja_recetas",
                    "rec_pastel_choclo_abuela", "pastel_abue_01",
                    "Caja de recetas", "Busca una caja de papeles en el restaurante.", "Primera hoja recuperada.", "quest_elena_01");
                Debug.Log("[RecipeDiscoveryWorldBootstrap] Escondite interior del restaurante instalado.");
            }
            else if (isCity)
            {
                // 2. Atril del mercado en la plaza (vereda este de la plaza de Vicuña)
                CreateSpot(container.transform, "Spot_Atril_Mercado",
                    new Vector3(22.0f, 5.0f, 0f),
                    "RecipeDiscovery/Clues/clue_02_atril_elena",
                    "RecipeDiscovery/World/obj_atril_recetas",
                    "rec_pastel_choclo_abuela", "pastel_abue_02",
                    "Atril del mercado", "Consulta el atril cercano al puesto de Elena.", "Segunda hoja recuperada.", null);

                // 3. Tarro de recetas cerca del puesto comercial de Elena
                CreateSpot(container.transform, "Spot_Tarro_Elena",
                    new Vector3(25.5f, 8.5f, 0f),
                    "RecipeDiscovery/Clues/clue_03_tarro_elena",
                    "RecipeDiscovery/World/obj_tarro_recetas",
                    "rec_pastel_choclo_abuela", "pastel_abue_03",
                    "Tarro de recetas", "Un tarro del mercado guarda notas de cocina elquina.", "Tercera hoja recuperada.", null);
                Debug.Log("[RecipeDiscoveryWorldBootstrap] 2 escondites de recetas instalados en 05_Vicuna.");
            }
        }

        private static void CreateSpot(Transform parent, string name, Vector3 pos,
            string clueResourcePath, string spriteResourcePath,
            string recipeID, string fragmentID, string displayName, string hint, string discoveredText,
            string activationQuestID)
        {
            GameObject spot = new GameObject(name);
            spot.transform.SetParent(parent, false);
            spot.transform.position = pos;

            var sr = spot.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>(spriteResourcePath);
            sr.sortingOrder = 5;

            var col = spot.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.2f, 1.2f);

            var cache = spot.AddComponent<SecretRecipeCache>();
            var clue = Resources.Load<SecretRecipeClueSO>(clueResourcePath);
            if (clue == null)
            {
                // Fallback dinámico si el asset ScriptableObject aún no se creó
                clue = ScriptableObject.CreateInstance<SecretRecipeClueSO>();
                clue.recipeID = recipeID;
                clue.fragmentID = fragmentID;
                clue.displayName = displayName;
                clue.publicHint = hint;
                clue.discoveredText = discoveredText;
                clue.worldSprite = sr.sprite;
            }
            cache.clue = clue;
            cache.interactionRadius = 2.2f;
            cache.activationQuestID = activationQuestID;
        }
    }
}
