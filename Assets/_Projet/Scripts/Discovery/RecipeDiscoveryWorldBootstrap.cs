using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;

namespace VillaDelChef.Discovery
{
    /// <summary>
    /// Instala los objetos investigables de recetas secretas en 02_Restaurant y 05_Vicuna
    /// de manera idempotente y en coordenadas accesibles, sin alterar el archivo YAML.
    /// LANZ2: mientras CityAccessConfig no permita la ciudad, los fragmentos
    /// pastel_abue_02/03 que hoy viven en 05_Vicuna también aparecen dentro del comedor
    /// de 02_Restaurant; con la ciudad abierta todo se comporta como antes.
    /// </summary>
    public static class RecipeDiscoveryWorldBootstrap
    {
        private const string RestaurantSceneName = "02_Restaurant";
        private const string CitySceneName = "05_Vicuna";
        private const string ContainerName = "RecipeDiscovery_WorldCaches";
        private const float WorldSpotScale = 0.5f;

        /// <summary>Definición pura de un escondite; permite probar el reparto sin abrir escenas.</summary>
        public readonly struct SpotSpec
        {
            public readonly string name;
            public readonly Vector3 position;
            public readonly float scale;
            public readonly string clueResourcePath;
            public readonly string spriteResourcePath;
            public readonly string recipeID;
            public readonly string fragmentID;
            public readonly string displayName;
            public readonly string hint;
            public readonly string discoveredText;
            public readonly string activationQuestID;

            public SpotSpec(string name, Vector3 position, float scale, string clueResourcePath, string spriteResourcePath,
                string recipeID, string fragmentID, string displayName, string hint, string discoveredText,
                string activationQuestID)
            {
                this.name = name;
                this.position = position;
                this.scale = scale;
                this.clueResourcePath = clueResourcePath;
                this.spriteResourcePath = spriteResourcePath;
                this.recipeID = recipeID;
                this.fragmentID = fragmentID;
                this.displayName = displayName;
                this.hint = hint;
                this.discoveredText = discoveredText;
                this.activationQuestID = activationQuestID;
            }
        }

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
            EnsureDiscoverySpotsForScene(scene.name);
        }

        /// <summary>
        /// Asegura los escondites que correspondan a la escena según el acceso actual a la ciudad.
        /// La comprobación de duplicados es por fragmentID, no por «existe cualquier escondite»,
        /// porque 02_Restaurant ya trae serializada la caja de pastel_abue_01.
        /// </summary>
        public static void EnsureDiscoverySpotsForScene(string sceneName)
        {
            List<SpotSpec> specs = GetSpotSpecs(sceneName, CityAccessConfig.IsCityAccessAllowed(out _));
            if (specs.Count == 0) return;

            HashSet<string> existing = CollectExistingFragmentIDs();
            specs.RemoveAll(spec => existing.Contains(spec.fragmentID));
            if (specs.Count == 0) return;

            Transform container = FindOrCreateContainer();
            InstallMissingSpots(container, specs, existing);
        }

        /// <summary>
        /// Reparto de escondites por escena. Puro a propósito: recibe la accesibilidad de la ciudad
        /// ya resuelta para poder probarse en EditMode sin cargar escenas ni tocar Resources.
        /// </summary>
        public static List<SpotSpec> GetSpotSpecs(string sceneName, bool cityAccessible)
        {
            var specs = new List<SpotSpec>();
            bool isRestaurant = sceneName == RestaurantSceneName || sceneName == "Restaurant";
            bool isCity = VillaDelChef.URBAN.CiudadSecciones.EsEscenaCiudad(sceneName);
            if (!isRestaurant && !isCity) return specs;

            if (isRestaurant)
            {
                // 1. Caja de recetas en el restaurante (zona transitable interior, junto al muro este).
                specs.Add(new SpotSpec(
                    "Spot_Caja_Restaurante", new Vector3(6.0f, 2.5f, 0f), WorldSpotScale,
                    "RecipeDiscovery/Clues/clue_01_caja_pastel",
                    "RecipeDiscovery/World/obj_caja_recetas",
                    "rec_pastel_choclo_abuela", "pastel_abue_01",
                    "Caja de recetas", "Busca una caja de papeles en el restaurante.", "Primera hoja recuperada.", "quest_elena_01"));

                if (!cityAccessible)
                {
                    // LANZ2: la ciudad está cerrada, así que las hojas 2 y 3 se esconden en el
                    // comedor (X: -8..7, Y: -5..3), pegadas a los muros oeste y este, lejos de
                    // mesas/sillas y del pasillo central. Nunca en la cocina 16x6 (R15).
                    // Partida del dueño 2026-12-24: el atril y el tarro son de la cadena de misiones
                    // de Elena; quedan ocultos hasta que esa misión se acepte.
                    specs.Add(CreateAtrilSpec("Spot_Atril_Comedor", new Vector3(-7.0f, 2.75f, 0f), RestaurantCluesActivationQuestID));
                    specs.Add(CreateTarroSpec("Spot_Tarro_Despensa", new Vector3(7.0f, -2.0f, 0f), RestaurantCluesActivationQuestID));
                }
            }
            else
            {
                // 2. Atril del mercado en la plaza (vereda este de la plaza de Vicuña).
                specs.Add(CreateAtrilSpec("Spot_Atril_Mercado", new Vector3(22.0f, 5.0f, 0f)));
                // 3. Tarro de recetas cerca del puesto comercial de Elena.
                specs.Add(CreateTarroSpec("Spot_Tarro_Elena", new Vector3(25.5f, 8.5f, 0f)));
            }

            return specs;
        }

        /// <summary>Misión que hace visibles las hojas 2 y 3 escondidas en el comedor.</summary>
        public const string RestaurantCluesActivationQuestID = "quest_elena_01";

        private static SpotSpec CreateAtrilSpec(string name, Vector3 position, string activationQuestID = null)
        {
            return new SpotSpec(name, position, WorldSpotScale,
                "RecipeDiscovery/Clues/clue_02_atril_elena",
                "RecipeDiscovery/World/obj_atril_recetas",
                "rec_pastel_choclo_abuela", "pastel_abue_02",
                "Atril del mercado", "Consulta el atril cercano al puesto de Elena.", "Segunda hoja recuperada.", activationQuestID);
        }

        private static SpotSpec CreateTarroSpec(string name, Vector3 position, string activationQuestID = null)
        {
            return new SpotSpec(name, position, WorldSpotScale,
                "RecipeDiscovery/Clues/clue_03_tarro_elena",
                "RecipeDiscovery/World/obj_tarro_recetas",
                "rec_pastel_choclo_abuela", "pastel_abue_03",
                "Tarro de recetas", "Un tarro del mercado guarda notas de cocina elquina.", "Tercera hoja recuperada.", activationQuestID);
        }

        /// <summary>Fragmentos ya presentes en escena (serializados o creados en esta sesión).</summary>
        public static HashSet<string> CollectExistingFragmentIDs()
        {
            var existing = new HashSet<string>();
            SecretRecipeCache[] caches = Object.FindObjectsByType<SecretRecipeCache>(
                FindObjectsInactive.Include);
            for (int i = 0; i < caches.Length; i++)
            {
                string fragmentID = caches[i] != null && caches[i].clue != null ? caches[i].clue.fragmentID : null;
                if (!string.IsNullOrEmpty(fragmentID)) existing.Add(fragmentID);
            }
            return existing;
        }

        /// <summary>
        /// Devuelve el contenedor de escondites de la escena activa, incluso si está inactivo.
        /// <c>GameObject.Find</c> ignora objetos inactivos, por lo que al volver a entrar a una
        /// escena se crearían contenedores duplicados; esta búsqueda recorre la jerarquía completa.
        /// </summary>
        public static Transform FindOrCreateContainer()
        {
            Scene activeScene = SceneManager.GetActiveScene();
            Transform[] candidates = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include);
            for (int i = 0; i < candidates.Length; i++)
            {
                Transform candidate = candidates[i];
                if (candidate == null || candidate.name != ContainerName) continue;
                // Solo el contenedor de la escena activa: FindObjectsByType incluye
                // todas las escenas cargadas y objetos DontDestroyOnLoad.
                if (activeScene.IsValid() && candidate.gameObject.scene != activeScene) continue;
                return candidate;
            }

            return new GameObject(ContainerName).transform;
        }

        /// <summary>
        /// Crea solo los escondites cuyo fragmento no exista todavía. Devuelve cuántos creó.
        /// </summary>
        public static int InstallMissingSpots(Transform container, IReadOnlyList<SpotSpec> specs, ICollection<string> alreadyPresent)
        {
            if (container == null || specs == null) return 0;
            int created = 0;
            for (int i = 0; i < specs.Count; i++)
            {
                SpotSpec spec = specs[i];
                if (alreadyPresent != null && alreadyPresent.Contains(spec.fragmentID)) continue;
                CreateSpot(container, spec);
                alreadyPresent?.Add(spec.fragmentID);
                created++;
            }
            return created;
        }

        private static void CreateSpot(Transform parent, SpotSpec spec)
        {
            GameObject spot = new GameObject(spec.name);
            spot.transform.SetParent(parent, false);
            spot.transform.position = spec.position;
            if (spec.scale > 0f) spot.transform.localScale = Vector3.one * spec.scale;

            var sr = spot.AddComponent<SpriteRenderer>();
            sr.sprite = Resources.Load<Sprite>(spec.spriteResourcePath);
            sr.sortingOrder = 5;

            var col = spot.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(1.2f, 1.2f);

            var cache = spot.AddComponent<SecretRecipeCache>();
            var clue = Resources.Load<SecretRecipeClueSO>(spec.clueResourcePath);
            if (clue == null)
            {
                // Fallback dinámico si el asset ScriptableObject aún no se creó
                clue = ScriptableObject.CreateInstance<SecretRecipeClueSO>();
                clue.recipeID = spec.recipeID;
                clue.fragmentID = spec.fragmentID;
                clue.displayName = spec.displayName;
                clue.publicHint = spec.hint;
                clue.discoveredText = spec.discoveredText;
                clue.worldSprite = sr.sprite;
            }
            cache.clue = clue;
            cache.interactionRadius = 2.2f;
            cache.activationQuestID = spec.activationQuestID;
        }
    }
}
