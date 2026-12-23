using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Customers;
using VillaDelChef.Building;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH03: Ingrediente Faltante.
    /// Este capítulo se centra en la gestión de inventario, proveedores y
    /// aseguramiento de que los ingredientes necesarios estén disponibles
    /// para la cocina del restaurante.
    /// </summary>
    public class Chapter03_IngredienteFaltante : MonoBehaviour
    {
        [Header("Configuración CH03")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Proveedores visitados")]
        public int suppliersVisited = 0;

        [Tooltip("Progreso: Ingredientes en inventario")]
        public int ingredientsInStock = 0;

        [Tooltip("Progreso: Pedidos completados con ingredientes disponibles")]
        public int ordersCompletedWithIngredients = 0;

        [Tooltip("Estado: ¿CH03 desbloqueado?")]
        public bool ch03Unlocked = false;

        [Tooltip("Ingredientes críticos tracking")]
        public List<string> criticalIngredients = new List<string>
        {
            "choclo", "viena", "palta", "tomate", "pan"
        };

        [Tooltip("Tracking de stock por ingrediente")]
        [System.NonSerialized] public Dictionary<string, int> ingredientStockLevels = new Dictionary<string, int>();

        /// <summary>
        /// Inicializa el capítulo 3.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                suppliersVisited = save.suppliersVisited >= 0 ? save.suppliersVisited : 0;
                ingredientsInStock = save.ingredientsInStock >= 0 ? save.ingredientsInStock : 0;
                ordersCompletedWithIngredients = save.ordersCompletedWithIngredients >= 0 ? save.ordersCompletedWithIngredients : 0;
                ch03Unlocked = save.ch03Unlocked;

                // Cargar niveles de stock
                if (save.ingredientStockDictionary != null)
                {
                    ingredientStockLevels = new Dictionary<string, int>(save.ingredientStockDictionary);
                }
                else
                {
                    // Inicializar con valores por defecto
                    foreach (var ing in criticalIngredients)
                    {
                        ingredientStockLevels[ing] = 10; // Stock inicial
                    }
                }
            }

            // Registrar eventos
            ChapterGameEvents.OnIngredientPurchased += OnIngredientPurchased;
            ChapterGameEvents.OnOrderCompleted += OnOrderCompleted;
            ChapterGameEvents.OnInventoryChanged += OnInventoryChanged;

            Debug.Log("[Chapter03_IngredienteFaltante] Capítulo 3 inicializado");
        }

        /// <summary>
        /// Evento cuando se compra un ingrediente.
        /// </summary>
        /// <param name="ingredientID">ID del ingrediente comprado</param>
        /// <param name="amount">Cantidad comprada</param>
        private void OnIngredientPurchased(string ingredientID, int amount)
        {
            if (string.IsNullOrEmpty(ingredientID) || amount <= 0) return;

            if (!ingredientStockLevels.ContainsKey(ingredientID))
                ingredientStockLevels[ingredientID] = 0;

            ingredientStockLevels[ingredientID] += amount;
            RecalculateDerivedStockCounts();

            // Verificar condición de desbloqueo
            CheckCH03Progress();
        }

        /// <summary>
        /// Evento cuando un pedido es completado.
        /// </summary>
        /// <param name="order">Pedido completado</param>
        private void OnOrderCompleted(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            // Verificar si el pedido se completó con ingredientes suficientes
            bool hasEnoughIngredients = CheckIngredientsForRecipe(recipe);

            if (hasEnoughIngredients)
            {
                ordersCompletedWithIngredients++;
            }

            CheckCH03Progress();
        }

        /// <summary>
        /// Evento cuando el inventario cambia.
        /// </summary>
        /// <param name="changes">Cambios en el inventario</param>
        private void OnInventoryChanged(Dictionary<string, int> changes)
        {
            if (changes == null) return;

            // Actualizar niveles de stock (incluye ingredientes nuevos para no bloquear CH03
            // en lanzamiento solo-restaurante donde no existe compra por proveedores de ciudad).
            foreach (var change in changes)
            {
                if (string.IsNullOrEmpty(change.Key)) continue;
                ingredientStockLevels[change.Key] = Mathf.Max(0, change.Value);
            }

            RecalculateDerivedStockCounts();
            CheckCH03Progress();
        }

        /// <summary>
        /// Verifica si hay ingredientes suficientes para una receta.
        /// </summary>
        /// <param name="recipe">Receta a verificar</param>
        /// <returns>True si hay suficientes ingredientes</returns>
        private bool CheckIngredientsForRecipe(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (recipe == null || recipe.requiredIngredients == null) return false;

            foreach (var req in recipe.requiredIngredients)
            {
                if (req == null || req.ingredient == null) continue;

                string ingredientName = req.ingredient.ingredientID;
                if (ingredientStockLevels.ContainsKey(ingredientName))
                {
                    if (ingredientStockLevels[ingredientName] < req.amount)
                    {
                        // Ingrediente insuficiente
                        return false;
                    }
                }
                else
                {
                    // Ingrediente no trackeado
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Verifica y avanza el progreso CH03.
        /// </summary>
        private void CheckCH03Progress()
        {
            // Lanzamiento solo-restaurante: no hay proveedores de ciudad disponibles.
            // Se considera progreso válido tener ingredientes distintos en stock (inventario real).
            int distinctStockedIngredients = CountDistinctStockedIngredients();
            int uniqueSuppliers = CountUniqueSuppliers();
            int progressCount = Mathf.Max(uniqueSuppliers, distinctStockedIngredients);
            suppliersVisited = Mathf.Max(suppliersVisited, progressCount);

            if (progressCount >= 3 && !ch03Unlocked)
            {
                ch03Unlocked = true;
                Debug.Log("[Chapter03_IngredienteFaltante] CH03 desbloqueado: inventario/proveedores disponibles en restaurante");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.ch03Unlocked = true;
                    save.suppliersVisited = suppliersVisited;
                    save.ingredientsInStock = ingredientsInStock;
                    save.ingredientStockDictionary = new Dictionary<string, int>(ingredientStockLevels);
                    save.ordersCompletedWithIngredients = ordersCompletedWithIngredients;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH03", "Ingrediente Faltante");
            }
        }

        /// <summary>
        /// Cuenta proveedores únicos visitados.
        /// </summary>
        /// <returns>Número de proveedores únicos</returns>
        private int CountUniqueSuppliers()
        {
            var unique = new HashSet<string>();
            foreach (var kvp in ingredientStockLevels)
            {
                if (kvp.Value <= 0) continue;
                // Asumir que diferentes prefijos de ingrediente = diferentes proveedores
                string supplier = GetSupplierFromIngredientKey(kvp.Key);
                if (!string.IsNullOrEmpty(supplier))
                    unique.Add(supplier);
                else
                    unique.Add(kvp.Key); // fallback: ingrediente distinto cuenta como fuente/progreso
            }
            return unique.Count;
        }

        private int CountDistinctStockedIngredients()
        {
            int count = 0;
            foreach (var kvp in ingredientStockLevels)
                if (kvp.Value > 0) count++;
            return count;
        }

        private void RecalculateDerivedStockCounts()
        {
            ingredientsInStock = 0;
            foreach (var kvp in ingredientStockLevels)
            {
                if (kvp.Value > 0) ingredientsInStock += kvp.Value;
            }
            suppliersVisited = Mathf.Max(suppliersVisited, Mathf.Max(CountUniqueSuppliers(), CountDistinctStockedIngredients()));
        }

        /// <summary>
        /// Obtiene el proveedor para un ingrediente.
        /// </summary>
        /// <param name="ingredientID">ID del ingrediente</param>
        /// <returns>Nombre del proveedor</returns>
        private string GetSupplierForIngredient(string ingredientID)
        {
            // Mapeo simplificado: ingredientes con prefixos diferentes = proveedores diferentes
            if (ingredientID.Contains("elena_")) return "Elena";
            if (ingredientID.Contains("bruno_")) return "Bruno";
            if (ingredientID.Contains("market_")) return "Mercado";
            return "Desconocido";
        }

        /// <summary>
        /// Obtiene proveedor desde clave de diccionario.
        /// </summary>
        /// <param name="ingredientKey">Clave del diccionario</param>
        /// <returns>Nombre del proveedor</returns>
        private string GetSupplierFromIngredientKey(string ingredientKey)
        {
            // Extraer proveedor de la clave (formato: supplier_ingrediente)
            int underscoreIdx = ingredientKey.IndexOf('_');
            if (underscoreIdx > 0) return ingredientKey.Substring(0, underscoreIdx);
            return "";
        }

        /// <summary>
        /// Desbloquea el capítulo 3.
        /// </summary>
        public void UnlockCH03()
        {
            ch03Unlocked = true;
            Debug.Log("[Chapter03_IngredienteFaltante] CH03 desbloqueado manualmente");

            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.ch03Unlocked = true;
                save.suppliersVisited = suppliersVisited;
            }
        }

        /// <summary>
        /// Verifica si el capítulo está desbloqueado.
        /// </summary>
        /// <returns>True si CH03 está desbloqueado</returns>
        public bool IsUnlocked() => ch03Unlocked;

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Proveedores visitados (30% del progreso)
            int uniqueSuppliers = CountUniqueSuppliers();
            currentPoints += Mathf.RoundToInt(30f * uniqueSuppliers / 3f); // Max 30% a 3 proveedores

            // Ingredientes en stock (30% del progreso)
            if (criticalIngredients != null && criticalIngredients.Count > 0)
            {
                int stockedIngredients = 0;
                foreach (var stock in ingredientStockLevels.Values)
                {
                    if (stock > 0) stockedIngredients++;
                }
                currentPoints += Mathf.RoundToInt(30f * stockedIngredients / criticalIngredients.Count);
            }

            // Pedidos completados (40% del progreso)
            currentPoints += Mathf.RoundToInt(40f * ordersCompletedWithIngredients / 10f); // Max 40% a 10 pedidos

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnIngredientPurchased -= OnIngredientPurchased;
            ChapterGameEvents.OnOrderCompleted -= OnOrderCompleted;
            ChapterGameEvents.OnInventoryChanged -= OnInventoryChanged;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter03Events
    {
        public static event Action OnCH03Unlocked;

        public static void TriggerCH03Unlocked()
        {
            OnCH03Unlocked?.Invoke();
        }
    }
}
