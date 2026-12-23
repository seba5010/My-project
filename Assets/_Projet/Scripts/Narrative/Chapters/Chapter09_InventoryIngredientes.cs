using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Inventory;
using VillaDelChef.Core;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH09: Inventario y Ingredientes.
    /// Este capítulo define el sistema de gestión de inventario de ingredientes,
    /// stock levels, y condiciones de desbloqueo basadas en disponibilidad de recursos.
    /// </summary>
    public class Chapter09_InventoryIngredientes : MonoBehaviour
    {
        [Header("Configuración CH09")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Diccionario de niveles de stock por ingrediente")]
        [System.NonSerialized] public Dictionary<string, int> ingredientStockLevels = new Dictionary<string, int>();

        [Tooltip("Ingredientes críticos trackeados")]
        public List<string> ingredientesCriticos = new List<string>();

        [Tooltip("Progreso: Total de ingredientes diferentes en stock")]
        public int totalIngredientesDiferentes = 0;

        [Tooltip("Progreso: Suma total de stock acumulado")]
        public int stockTotalAcumulado = 0;

        [Tooltip("Estado: ¿CH09 desbloqueado?")]
        public bool ch09Unlocked = false;

        [Tooltip("Configuración: Ingredientes iniciales obligatorios")]
        public string[] ingredientesIniciales = new string[] { "choclo", "viena", "pan" };

        [Tooltip("Configuración: Stock mínimo por ingrediente para recetas básicas")]
        public int stockMinimoPorIngrediente = 5;
        private bool eventsSubscribed;
        private InventoryManager canonicalInventory;

        /// <summary>
        /// Inicializa el capítulo 9.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalIngredientesDiferentes = save.totalIngredientesDiferentes >= 0 ? save.totalIngredientesDiferentes : 0;
                stockTotalAcumulado = save.stockTotalAcumulado >= 0 ? save.stockTotalAcumulado : 0;
                ch09Unlocked = save.ch09Unlocked;
                ingredientesCriticos = save.ingredientesCriticos ?? new List<string>();
                
            }

            RecalculateFromCanonicalInventory();

            if (!eventsSubscribed)
            {
                GameEvents.OnInventoryUpdated += OnInventoryUpdated;
                ChapterGameEvents.OnRecipeStarted += OnRecipeStarted;
                eventsSubscribed = true;
            }

            Debug.Log("[Chapter09_InventoryIngredientes] Capítulo 9 inicializado");
        }

        /// <summary>
        /// Inicializa el stock de ingredientes al inicio.
        /// </summary>
        private void InitializeStockInicial()
        {
            foreach (string ingrediente in ingredientesIniciales)
            {
                if (!ingredientStockLevels.ContainsKey(ingrediente))
                {
                    ingredientStockLevels.Add(ingrediente, 20); // Stock inicial de 20
                }
            }
            ingredientesCriticos = new List<string>(ingredientesIniciales);
        }

        /// <summary>
        /// Evento cuando se compra un ingrediente.
        /// </summary>
        /// <param name="ingredientID">ID del ingrediente comprado</param>
        /// <param name="amount">Cantidad comprada</param>
        private void OnInventoryUpdated(string ingredientID, int currentAmount)
        {
            RecalculateFromCanonicalInventory();
            CheckCH09Progress();
        }

        public void RecalculateFromCanonicalInventory(InventoryManager inventoryOverride = null)
        {
            ingredientStockLevels.Clear();
            canonicalInventory = inventoryOverride != null ? inventoryOverride : InventoryManager.Instance;
            var inventory = canonicalInventory;
            if (inventory != null)
            {
                foreach (var item in inventory.GetAllItems())
                {
                    if (item.Value > 0) ingredientStockLevels[item.Key] = item.Value;
                }
            }
            else
            {
                var saveItems = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.inventory : null);
                if (saveItems != null)
                {
                    foreach (var item in saveItems)
                    {
                        if (item != null && !string.IsNullOrEmpty(item.itemID) && item.amount > 0)
                            ingredientStockLevels[item.itemID] = item.amount;
                    }
                }
            }

            totalIngredientesDiferentes = 0;
            stockTotalAcumulado = 0;
            var normalizedIDs = new HashSet<string>();
            ingredientesCriticos.Clear();
            foreach (var item in ingredientStockLevels)
            {
                string normalized = InventoryManager.NormalizeItemID(item.Key);
                if (normalizedIDs.Add(normalized)) totalIngredientesDiferentes++;
                stockTotalAcumulado += Mathf.Max(0, item.Value);
                if (IsIngredienteCritico(normalized) && !ingredientesCriticos.Contains(normalized))
                    ingredientesCriticos.Add(normalized);
            }

            SyncProgressToSave();
        }

        private void SyncProgressToSave()
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null) return;
            save.totalIngredientesDiferentes = totalIngredientesDiferentes;
            save.stockTotalAcumulado = stockTotalAcumulado;
            save.ch09Unlocked = ch09Unlocked;
            save.ingredientesCriticos = new List<string>(ingredientesCriticos);
            SaveManager.Instance.MarkDirty();
        }

        /// <summary>
        /// Verifica si un ingrediente es crítico.
        /// </summary>
        /// <param name="ingredientID">ID del ingrediente</param>
        /// <returns>True si es crítico</returns>
        private bool IsIngredienteCritico(string ingredientID)
        {
            // Ingredientes críticos son los necesarios para recetas básicas
            foreach (string critico in new string[] { "choclo", "vienesa", "palta", "tomate", "bread" })
            {
                if (ingredientID.Contains(critico)) return true;
            }
            return false;
        }

        /// <summary>
        /// Evento cuando se inicia una receta.
        /// </summary>
        /// <param name="recipe">Receta que se está preparando</param>
        private void OnRecipeStarted(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (recipe == null) return;

            // Verificar si hay suficientes ingredientes en stock
            bool suficientes = VerificarSuficientesIngredientes(recipe.requiredIngredients);

            if (!suficientes)
            {
                Debug.Log($"[Chapter09_InventoryIngredientes] Stock insuficiente para: {recipe.recipeID}");
            }
        }

        /// <summary>
        /// Verifica si hay suficientes ingredientes en stock para una receta.
        /// </summary>
        /// <param name="requiredIngredients">Ingredientes requeridos por la receta</param>
        /// <returns>True si hay suficiente stock</returns>
        public bool VerificarSuficientesIngredientes(List<IngredientRequirement> requiredIngredients)
        {
            if (requiredIngredients == null) return true;

            foreach (var req in requiredIngredients)
            {
                if (req == null || req.ingredient == null)
                {
                    return false;
                }

                int available = GetStockLevel(req.ingredient.ingredientID);
                if (available < req.amount)
                {
                    return false; // Stock insuficiente
                }
            }
            return true;
        }

        /// <summary>
        /// Verifica y avanza el progreso CH09.
        /// </summary>
        private void CheckCH09Progress()
        {
            // Condición: Tener 5 ingredientes diferentes en stock
            if (totalIngredientesDiferentes >= 5 && !ch09Unlocked)
            {
                ch09Unlocked = true;
                Debug.Log("[Chapter09_InventoryIngredientes] CH09 desbloqueado: 5 ingredientes diferentes en stock");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalIngredientesDiferentes = totalIngredientesDiferentes;
                    save.stockTotalAcumulado = stockTotalAcumulado;
                    save.ch09Unlocked = true;
                    save.ingredientesCriticos = ingredientesCriticos;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH09", "Inventario e Ingredientes");
            }
        }

        /// <summary>
        /// Obtiene el nivel de stock de un ingrediente.
        /// </summary>
        /// <param name="ingredientID">ID del ingrediente</param>
        /// <returns>Nivel de stock</returns>
        public int GetStockLevel(string ingredientID)
        {
            InventoryManager inventory = canonicalInventory != null ? canonicalInventory : InventoryManager.Instance;
            if (inventory != null)
            {
                return inventory.GetItemCountNormalized(ingredientID);
            }

            string normalized = InventoryManager.NormalizeItemID(ingredientID);
            int total = 0;
            foreach (var pair in ingredientStockLevels)
                if (InventoryManager.NormalizeItemID(pair.Key) == normalized) total += pair.Value;
            return total;
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Ingredientes diferentes (50% del progreso)
            currentPoints += Mathf.RoundToInt(50f * totalIngredientesDiferentes / 5f); // Max 50% a 5 ingredientes

            // Stock total (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * stockTotalAcumulado / 100f); // Max 30% a 100 unidades

            // Ingredientes críticos (20% del progreso)
            currentPoints += Mathf.RoundToInt(20f * ingredientesCriticos.Count / 5f); // Max 20% a 5 críticos

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            if (eventsSubscribed)
            {
                GameEvents.OnInventoryUpdated -= OnInventoryUpdated;
                ChapterGameEvents.OnRecipeStarted -= OnRecipeStarted;
                eventsSubscribed = false;
            }
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter09Events
    {
        public static event Action OnCH09Unlocked;

        public static void TriggerCH09Unlocked()
        {
            OnCH09Unlocked?.Invoke();
        }
    }
}
