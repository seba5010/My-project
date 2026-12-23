using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Chef Matías — Maestro Culinario Viajero de Vicuña.
    /// Cuenta con un puesto propio y un catálogo de recetas y condimentos regionales
    /// que rota dinámicamente cada 7 días internos del videojuego (WorldClockManager).
    /// </summary>
    public class ChefMatiasVendorController : VendorController
    {
        [Header("Chef Matías Weekly Catalogs")]
        [Tooltip("Día de la última rotación evaluada")]
        public int lastRotatedDay = -1;

        // Definiciones de catálogo semanal de recetas regionales y secretos
        private static readonly string[][] WeeklyCatalogs = new string[][]
        {
            // Semana 1: Tradición del Valle y Masas
            new string[] { "rec_churrasca_queso_cabra", "rec_empanada_pino", "ing_flour_con_polvo", "ing_oregano_elqui" },
            // Semana 2: Olla, Cazuelas y Guisos Campesinos
            new string[] { "rec_cazuela", "rec_charquican", "rec_porotos_granados", "ing_zapallo" },
            // Semana 3: Parrillas, Secano y Sabores Criollos
            new string[] { "rec_anticuchos", "rec_cabrito_al_jugo", "rec_costillar_de_cerdo", "ing_aji_color" },
            // Semana 4: Dulces Elquinos, Frutas y Tradición
            new string[] { "rec_arroz_con_leche", "rec_leche_asada", "rec_mote_huesillos", "ing_huesillo" }
        };

        private static readonly string[] WeeklyNarrativeDialogues = new string[]
        {
            "¡Saludos, colega del fogón! Esta semana el viento elquino nos trajo las mejores harinas y quesos de cabra de Diaguitas.",
            "¡Qué buen aroma hay en Vicuña! Hoy preparo secretos de cocción lenta en greda, como hacían las abuelas del valle.",
            "¡El carbón de espino está encendido! Esta semana comparto secretos de carnes nobles, asados criollos y buen fuego.",
            "Bajo el cielo más limpio del mundo, nada como endulzar la tarde con mote con huesillos y arrope tradicional."
        };

        private void Start()
        {
            InitializeStockIfNeeded();
            InitializeMerchantRelationshipsIfNeeded();
            EvaluateWeeklyCatalogRotation();
        }

        private void OnEnable()
        {
            Core.GameEvents.OnClockTick += HandleClockTick;
        }

        private void OnDisable()
        {
            Core.GameEvents.OnClockTick -= HandleClockTick;
        }

        private void HandleClockTick(int hour, int minute, string interval)
        {
            EvaluateWeeklyCatalogRotation();
        }

        public int GetCurrentWeekIndex()
        {
            int currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            return Mathf.Max(0, (currentDay - 1) / 7) % WeeklyCatalogs.Length;
        }

        public string GetCurrentDialogue()
        {
            int week = GetCurrentWeekIndex();
            return WeeklyNarrativeDialogues[week % WeeklyNarrativeDialogues.Length];
        }

        public void EvaluateWeeklyCatalogRotation(bool force = false)
        {
            int currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            int currentWeek = Mathf.Max(0, (currentDay - 1) / 7);

            if (!force && lastRotatedDay >= 0 && (lastRotatedDay - 1) / 7 == currentWeek && vendorData != null && vendorData.catalog.Count > 0)
            {
                return; // Ya está actualizado para esta semana
            }

            lastRotatedDay = currentDay;
            RebuildCatalogForWeek(currentWeek % WeeklyCatalogs.Length);
        }

        public void RebuildCatalogForWeek(int weekIndex)
        {
            if (vendorData == null)
            {
                vendorData = ScriptableObject.CreateInstance<VendorSO>();
                vendorData.vendorID = "vendor_chef_matias";
                vendorData.vendorTitle = "Chef Matías — Maestro Culinario";
                vendorData.restockIntervalSeconds = 600;
            }

            vendorData.catalog.Clear();
            string[] itemIDs = WeeklyCatalogs[Mathf.Abs(weekIndex) % WeeklyCatalogs.Length];

            foreach (var id in itemIDs)
            {
                // Buscar si es receta o ingrediente
                var recipe = (Resources.Load<RecipeSO>($"Recipes/{id}") is var recipeSORef && recipeSORef != null ? recipeSORef : (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(id) : null));
                if (recipe != null)
                {
                    bool isLearned = RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID);
                    vendorData.catalog.Add(new VendorItemEntry
                    {
                        itemID = recipe.recipeID,
                        displayName = $"Receta: {recipe.recipeName}",
                        icon = recipe.finishedDishSprite != null ? recipe.finishedDishSprite : recipe.icon,
                        buyPrice = Mathf.Max(50, recipe.sellPrice * 2),
                        maxStock = isLearned ? 0 : 1,
                        requiredPlayerLevel = Mathf.Max(1, recipe.unlockLevel),
                        isInventoryItem = false
                    });
                    continue;
                }

                var ing = (Resources.Load<IngredientSO>($"Ingredients/{id}") is var ingredientSORef && ingredientSORef != null ? ingredientSORef : Resources.Load<IngredientSO>(id));
                if (ing != null)
                {
                    vendorData.catalog.Add(new VendorItemEntry
                    {
                        itemID = ing.ingredientID,
                        displayName = ing.ingredientName,
                        icon = ing.icon,
                        buyPrice = Mathf.Max(10, ing.buyPrice),
                        maxStock = 15,
                        requiredPlayerLevel = 1,
                        isInventoryItem = true
                    });
                }
            }

            // Inicializar y sincronizar existencias de la nueva semana
            stockMap.Clear();
            foreach (var entry in vendorData.catalog)
            {
                if (entry != null)
                {
                    bool isLearned = !entry.isInventoryItem && RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(entry.itemID);
                    stockMap[entry.itemID] = isLearned ? 0 : entry.maxStock;
                }
            }
            isInitialized = true;
            SaveToCurrentSave();
            Debug.Log($"[ChefMatias] Catálogo semanal actualizado a la Semana {weekIndex + 1} ({vendorData.catalog.Count} ofertas).");
        }
    }
}
