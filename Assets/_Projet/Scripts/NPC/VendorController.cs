using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.NPC
{
    public class VendorController : MonoBehaviour
    {
        public const int DiscountPercentPerRelationshipLevel = 5;
        public const int MaxRelationshipDiscountPercent = 20;

        [Header("Vendor Definition")]
        public VendorSO vendorData;

        [Header("Runtime State")]
        public long nextRestockTimestampSeconds = 0;

        protected Dictionary<string, int> stockMap = new Dictionary<string, int>();
        protected bool isInitialized = false;
        private bool purchaseInProgress = false;

        // Merchant relationship tracking (new)
        private Dictionary<string, int> merchantRelationships = new Dictionary<string, int>();

        private void Start()
        {
            InitializeStockIfNeeded();
            InitializeMerchantRelationshipsIfNeeded();
        }

        public void InitializeMerchantRelationshipsIfNeeded()
        {
            if (merchantRelationships.Count > 0) return;
            
            // Initialize relationships for all 7 merchants to default level 0
            merchantRelationships["elena"] = 0;
            merchantRelationships["bruno"] = 0;
            merchantRelationships["tomas"] = 0;
            merchantRelationships["marina"] = 0;
            merchantRelationships["amelia"] = 0;
            merchantRelationships["lucas"] = 0;
            merchantRelationships["sofia"] = 0;
        }

        public int GetMerchantRelationship(string merchantID)
        {
            if (merchantRelationships.TryGetValue(merchantID, out int level))
            {
                return level;
            }
            return 0;
        }

        public void SetMerchantRelationship(string merchantID, int level)
        {
            if (merchantRelationships.ContainsKey(merchantID))
            {
                merchantRelationships[merchantID] = Mathf.Clamp(level, 0, 10);
                GameEvents.TriggerMerchantRelationshipChanged(merchantID, merchantRelationships[merchantID]);
            }
        }

        /// <summary>
        /// VDC-L3-04: descuento porcentual por nivel de relación con el comerciante
        /// (5% por nivel, con tope máximo de 20%).
        /// </summary>
        public static int CalculateRelationshipDiscountPercent(int relationshipLevel)
        {
            if (relationshipLevel <= 0) return 0;
            return Mathf.Min(MaxRelationshipDiscountPercent, relationshipLevel * DiscountPercentPerRelationshipLevel);
        }

        /// <summary>
        /// VDC-L3-04: aplica el descuento por nivel de relación al precio base (mínimo 1 si basePrice > 0).
        /// </summary>
        public static int ApplyRelationshipDiscount(int basePrice, int relationshipLevel)
        {
            if (basePrice <= 0) return 0;
            int discountPercent = CalculateRelationshipDiscountPercent(relationshipLevel);
            if (discountPercent <= 0) return basePrice;
            return Mathf.Max(1, Mathf.RoundToInt(basePrice * (100 - discountPercent) / 100f));
        }

        /// <summary>
        /// Resuelve el ID canónico del comerciante ("elena", "bruno", ...) desde NPCSO o VendorSO.
        /// </summary>
        public static string ResolveCanonicalMerchantID(VendorSO vendor, NPCSO npcData = null)
        {
            if (npcData != null)
            {
                if (npcData.characterReference != null && !string.IsNullOrEmpty(npcData.characterReference.characterID))
                    return npcData.characterReference.characterID.ToLowerInvariant();
                if (!string.IsNullOrEmpty(npcData.npcID))
                    return (npcData.npcID.StartsWith("npc_") ? npcData.npcID.Substring(4) : npcData.npcID).ToLowerInvariant();
            }

            if (vendor != null && !string.IsNullOrEmpty(vendor.vendorID))
            {
                string vid = vendor.vendorID;
                return (vid.StartsWith("vendor_") ? vid.Substring(7) : vid).ToLowerInvariant();
            }

            return string.Empty;
        }

        public string GetCanonicalMerchantID()
        {
            var npc = GetComponent<NPCController>();
            return ResolveCanonicalMerchantID(vendorData, npc != null ? npc.npcData : null);
        }

        public int GetActiveRelationshipLevel()
        {
            string merchantID = GetCanonicalMerchantID();
            if (string.IsNullOrEmpty(merchantID)) return 0;
            // VDC-L3-04: misma fuente de verdad que VendorUI, el teléfono y Misiones.
            return MerchantBenefitsService.GetRelationshipLevel(merchantID);
        }

        public int GetRelationshipDiscountPercent()
        {
            return CalculateRelationshipDiscountPercent(GetActiveRelationshipLevel());
        }

        public int GetEffectiveUnitPrice(VendorItemEntry item)
        {
            if (item == null || item.buyPrice <= 0) return 0;
            return ApplyRelationshipDiscount(item.buyPrice, GetActiveRelationshipLevel());
        }

        // Method to trigger merchant mission start
        public void TriggerMerchantMissionStart(string merchantID, string missionID)
        {
            GameEvents.TriggerMerchantMissionStarted(merchantID, missionID);
        }

        // Method to trigger merchant mission completion
        public void TriggerMerchantMissionCompletion(string merchantID, string missionID)
        {
            GameEvents.TriggerMerchantMissionCompleted(merchantID, missionID);
        }

        // Method to trigger merchant mission progress
        public void TriggerMerchantMissionProgress(string merchantID, string missionID, int progressPercentage)
        {
            GameEvents.TriggerMerchantMissionProgress(merchantID, missionID, progressPercentage);
        }

        public void InitializeStockIfNeeded()
        {
            if (isInitialized || vendorData == null) return;

            // 1. Try loading from save data
            LoadFromSave();

            if (!isInitialized)
            {
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (nextRestockTimestampSeconds <= 0)
                {
                    nextRestockTimestampSeconds = now + vendorData.restockIntervalSeconds;
                }

                foreach (var item in vendorData.catalog)
                {
                    if (item != null && !stockMap.ContainsKey(item.itemID))
                    {
                        stockMap[item.itemID] = item.maxStock;
                    }
                }

                isInitialized = true;
                SaveToCurrentSave();
                if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            }
        }

        public void CheckRestock()
        {
            if (vendorData == null) return;
            InitializeStockIfNeeded();

            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            if (now >= nextRestockTimestampSeconds)
            {
                // Full restock
                foreach (var item in vendorData.catalog)
                {
                    if (item != null)
                    {
                        stockMap[item.itemID] = item.maxStock;
                    }
                }
                nextRestockTimestampSeconds = now + vendorData.restockIntervalSeconds;
                SaveToCurrentSave();
                if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                Debug.Log($"[VendorController] Puesto {vendorData.vendorID} ha sido reabastecido por completo.");
            }
        }

        public int GetStock(string itemID)
        {
            InitializeStockIfNeeded();
            CheckRestock();

            if (stockMap.TryGetValue(itemID, out int current))
            {
                return current;
            }
            return 0;
        }

        public int GetCurrentStock(string itemID) => GetStock(itemID);

        public long GetRemainingRestockSeconds()
        {
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            return Math.Max(0, nextRestockTimestampSeconds - now);
        }

        public static FurnitureSO ResolvePlaceableFurniture(string itemID)
        {
            if (string.IsNullOrEmpty(itemID)) return null;

            // 1. Ruta directa por Resources
            FurnitureSO furn = (Resources.Load<FurnitureSO>($"Furniture/{itemID}") is var furnitureSORef && furnitureSORef != null ? furnitureSORef 
                               : Resources.Load<FurnitureSO>(itemID));
            if (furn != null) return furn;

            // 2. Mapeo explícito para IDs de estaciones y mobiliario de vendedores (ej. Amelia)
            switch (itemID)
            {
                case "station_cocina":
                    return Resources.Load<FurnitureSO>("Furniture/stove_01");
                case "station_parrilla":
                    return Resources.Load<FurnitureSO>("Furniture/grill_01");
                case "station_horno":
                    return Resources.Load<FurnitureSO>("Furniture/station_horno");
                case "station_freidora":
                    return Resources.Load<FurnitureSO>("Furniture/station_freidora");
                case "station_microondas":
                    return Resources.Load<FurnitureSO>("Furniture/station_microondas");
                case "station_congelador":
                    return Resources.Load<FurnitureSO>("Furniture/station_congelador");
                case "station_horno_industrial":
                    return Resources.Load<FurnitureSO>("Furniture/station_horno_industrial");
                case "door_kitchen":
                    return Resources.Load<FurnitureSO>("Furniture/door_kitchen_wood");
                default:
                    return null;
            }
        }

        public bool TryPurchaseItem(VendorItemEntry item, int amount = 1)
        {
            // Currency/inventory events are synchronous and may attempt another purchase.
            if (purchaseInProgress) return false;

            purchaseInProgress = true;
            try
            {
                return TryPurchaseItemInternal(item, amount);
            }
            finally
            {
                purchaseInProgress = false;
            }
        }

        /// <summary>
        /// Una entrada es comprable si tiene precio válido y, cuando representa un
        /// ingrediente, ese ingrediente no está descompuesto ni bloqueado. UAT-043.
        /// </summary>
        private static bool IsRecipeAlreadyUnlocked(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return false;
            if (RecipeManager.Instance != null && RecipeManager.Instance.IsRecipeUnlocked(recipeID))
                return true;
            var save = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.CurrentSave : null;
            return save != null && save.unlockedRecipes != null && save.unlockedRecipes.Contains(recipeID);
        }

        public bool IsCatalogEntryPurchasable(VendorItemEntry item)
        {
            if (item == null || item.buyPrice <= 0 || !VillaDelChef.Building.BuildManager.CanPurchaseFurniture(item.itemID)) return false;
            if (!item.isInventoryItem)
            {
                var recipe = (Resources.Load<RecipeSO>($"Recipes/{item.itemID}") is var recipeSORef && recipeSORef != null ? recipeSORef : (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(item.itemID) : null));
                if (recipe != null && IsRecipeAlreadyUnlocked(recipe.recipeID))
                {
                    return false; // Ya adquirida permanentemente
                }
                return true;
            }

            IngredientSO ingredient = (Resources.Load<IngredientSO>($"Ingredients/{item.itemID}") is var ingredientSORef && ingredientSORef != null ? ingredientSORef
                                      : Resources.Load<IngredientSO>(item.itemID));
            return ingredient == null || ingredient.IsPurchasable;
        }

        private bool TryPurchaseItemInternal(VendorItemEntry item, int amount)
        {
            // A shop may close while its catalog window is still on screen.
            // The transaction itself must reject purchases outside trading hours.
            var shop = GetComponentInParent<VendorBuilding>();
            if (shop != null && !shop.IsTradingOpen) return false;
            if (item == null || amount <= 0 || item.buyPrice <= 0) return false;
            if (!IsCatalogEntryPurchasable(item)) return false;

            EconomyManager economy = EconomyManager.Instance;
            if (economy == null)
            {
                Debug.LogWarning("[VendorController] EconomyManager no disponible. Compra cancelada sin cambios.");
                return false;
            }

            int effectiveUnitPrice = GetEffectiveUnitPrice(item);
            long totalCostWide = (long)effectiveUnitPrice * amount;
            if (totalCostWide > int.MaxValue)
            {
                Debug.LogWarning($"[VendorController] Importe fuera de rango para {item.displayName}. Compra cancelada sin cambios.");
                return false;
            }
            int totalCost = (int)totalCostWide;

            InitializeStockIfNeeded();
            CheckRestock();

            int currentStock = GetStock(item.itemID);
            if (currentStock < amount)
            {
                Debug.LogWarning($"[VendorController] Stock insuficiente para {item.displayName}. Stock actual: {currentStock}, Solicitado: {amount}");
                return false;
            }

            if (!economy.HasCoins(totalCost))
            {
                Debug.LogWarning($"[VendorController] Monedas insuficientes para comprar {item.displayName}. Costo: {totalCost}");
                return false;
            }

            // Para ítems colocables o recetas
            FurnitureSO furnToDeliver = null;
            RecipeSO recipeToDeliver = null;
            Save.SaveData placementSave = null;
            if (!item.isInventoryItem)
            {
                // Verificar si es una receta culinaria
                recipeToDeliver = (Resources.Load<RecipeSO>($"Recipes/{item.itemID}") is var recipeSORef && recipeSORef != null ? recipeSORef 
                               : (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(item.itemID) : null));

                if (recipeToDeliver != null)
                {
                    if (RecipeManager.Instance == null && (Save.SaveManager.Instance == null || Save.SaveManager.Instance.CurrentSave == null))
                    {
                        Debug.LogWarning($"[VendorController] RecipeManager y SaveData no disponibles para entregar '{item.itemID}'. Compra cancelada sin cobro.");
                        return false;
                    }
                }
                else
                {
                    furnToDeliver = ResolvePlaceableFurniture(item.itemID);
                    if (furnToDeliver == null || string.IsNullOrEmpty(furnToDeliver.furnitureID))
                    {
                        Debug.LogError($"[VendorController] No se pudo resolver FurnitureSO ni RecipeSO para el ítem '{item.itemID}'. Transacción abortada sin cobro.");
                        return false;
                    }

                    placementSave = Save.SaveManager.Instance != null ? Save.SaveManager.Instance.CurrentSave : null;
                    if (placementSave == null)
                    {
                        Debug.LogWarning($"[VendorController] Guardado no disponible para entregar '{item.itemID}'. Compra cancelada sin cobro.");
                        return false;
                    }
                }
            }

            // L4-12: validar el destino antes de cobrar. Antes se cobraba y luego se devolvía el
            // dinero si no había inventario, y esa devolución contaba como ingreso ganado.
            if (item.isInventoryItem && InventoryManager.Instance == null)
            {
                Debug.LogWarning($"[VendorController] InventoryManager no disponible para entregar '{item.itemID}'. Compra cancelada sin cobro.");
                return false;
            }

            // Deducción económica con verificación de éxito
            bool spendOk = economy.SpendCoins(totalCost, CoinSpendSource.Compra);
            if (!spendOk)
            {
                Debug.LogWarning($"[VendorController] Falló la deducción de monedas para {item.displayName}. Transacción cancelada.");
                return false;
            }

            // Descontar stock exactamente una vez tras validar fondos y destino
            stockMap[item.itemID] = currentStock - amount;

            // Entrega garantizada con reversión atómica si la entrega falla
            if (item.isInventoryItem)
            {
                if (InventoryManager.Instance != null)
                {
                    bool added = InventoryManager.Instance.TryAddPurchase(item.itemID, amount);
                    if (!added)
                    {
                        economy.AddCoins(totalCost, CoinSource.Reembolso);
                        stockMap[item.itemID] = currentStock;
                        Debug.LogError($"[VendorController] Falló la entrega en inventario para {item.displayName}. Rollback completado.");
                        return false;
                    }
                }
                else
                {
                    economy.AddCoins(totalCost, CoinSource.Reembolso);
                    stockMap[item.itemID] = currentStock;
                    Debug.LogError($"[VendorController] InventoryManager no disponible. Rollback de {totalCost} monedas.");
                    return false;
                }
            }
            else
            {
                if (recipeToDeliver != null)
                {
                    if (RecipeManager.Instance != null)
                    {
                        RecipeManager.Instance.UnlockRecipe(recipeToDeliver.recipeID);
                    }
                    else if (Save.SaveManager.Instance != null && Save.SaveManager.Instance.CurrentSave != null)
                    {
                        var unlocked = Save.SaveManager.Instance.CurrentSave.unlockedRecipes;
                        if (unlocked == null)
                        {
                            unlocked = new List<string>();
                            Save.SaveManager.Instance.CurrentSave.unlockedRecipes = unlocked;
                        }
                        if (!unlocked.Contains(recipeToDeliver.recipeID))
                        {
                            unlocked.Add(recipeToDeliver.recipeID);
                        }
                    }
                    stockMap[item.itemID] = 0;
                    if (UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"¡Receta Aprendida: {recipeToDeliver.recipeName}!", transform.position + Vector3.up * 1f, Color.yellow);
                }
                else if (furnToDeliver != null)
                {
                    // The pending queue is the durable delivery; immediate selection is optional.
                    if (placementSave.pendingFurnitureToPlace == null)
                    {
                        placementSave.pendingFurnitureToPlace = new List<string>();
                    }
                    for (int i = 0; i < amount; i++)
                    {
                        placementSave.pendingFurnitureToPlace.Add(furnToDeliver.furnitureID);
                    }

                    if (Building.BuildManager.Instance != null)
                    {
                        Building.BuildManager.Instance.SelectFurnitureToBuild(furnToDeliver);
                    }

                    if (UI.FloatingTextManager.Instance is var floatingTextManagerRef2 && floatingTextManagerRef2 != null) floatingTextManagerRef2.Show($"Adquirido: {furnToDeliver.furnitureName}", transform.position + Vector3.up * 1f, Color.cyan);
                }
                else
                {
                    // Reversión total si falló la entrega del objeto
                    economy.AddCoins(totalCost, CoinSource.Reembolso);
                    stockMap[item.itemID] = currentStock;
                    Debug.LogError($"[VendorController] Fallo inesperado al entregar objeto/receta {item.itemID}. Compra revertida.");
                    return false;
                }
            }

            SaveToCurrentSave();
            if (Save.SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            if (recipeToDeliver != null) Save.SaveManager.Instance?.RequestSaveSoon("desbloqueo_receta_pagado");
            GameEvents.TriggerQuestProgressMade(QuestType.CollectIngredients, item.itemID, amount);
            Debug.Log($"[VendorController] Comprado {amount}x {item.displayName} por {totalCost} monedas. Stock restante: {stockMap[item.itemID]}");
            return true;
        }

        public void LoadFromSave()
        {
            if (vendorData == null || Save.SaveManager.Instance == null || Save.SaveManager.Instance.CurrentSave == null) return;

            var list = Save.SaveManager.Instance.CurrentSave.vendors;
            if (list == null) return;

            var entry = list.Find(v => v.vendorID == vendorData.vendorID);
            if (entry != null && entry.stock != null && entry.stock.Count > 0)
            {
                stockMap.Clear();
                foreach (var s in entry.stock)
                {
                    stockMap[s.itemID] = s.currentStock;
                }
                nextRestockTimestampSeconds = entry.nextRestockTimestampSeconds;
                isInitialized = true;
                CheckRestock();
            }
        }

        public void SaveToCurrentSave()
        {
            if (vendorData == null || Save.SaveManager.Instance == null || Save.SaveManager.Instance.CurrentSave == null) return;

            var list = Save.SaveManager.Instance.CurrentSave.vendors;
            if (list == null) return;

            var entry = list.Find(v => v.vendorID == vendorData.vendorID);
            if (entry == null)
            {
                entry = new Save.VendorSaveData { vendorID = vendorData.vendorID };
                list.Add(entry);
            }

            entry.nextRestockTimestampSeconds = nextRestockTimestampSeconds;
            entry.stock.Clear();
            foreach (var kvp in stockMap)
            {
                entry.stock.Add(new Save.VendorStockSaveEntry { itemID = kvp.Key, currentStock = kvp.Value });
            }
        }

        public Dictionary<string, int> ExportStock()
        {
            InitializeStockIfNeeded();
            return new Dictionary<string, int>(stockMap);
        }

        public void ImportStock(Dictionary<string, int> savedStock, long savedRestockTime)
        {
            if (savedStock != null)
            {
                stockMap = new Dictionary<string, int>(savedStock);
            }
            nextRestockTimestampSeconds = savedRestockTime;
            isInitialized = true;
            CheckRestock();
        }
    }
}

