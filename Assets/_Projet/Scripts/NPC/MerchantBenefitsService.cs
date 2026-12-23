using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Beneficios visibles de un comerciante (VDC-L3-04): nivel de relación,
    /// descuento actual y siguiente, capítulo del arco, receta e ingrediente
    /// asociados al cierre del arco.
    /// </summary>
    public struct MerchantBenefitInfo
    {
        public string merchantID;
        public string displayName;
        public int relationshipLevel;
        public int discountPercent;
        public int nextLevel;
        public int nextDiscountPercent;
        public bool atDiscountCap;
        public int storyChapter;
        public bool arcComplete;
        public string arcRecipeID;
        public string arcRecipeName;
        public string exclusiveIngredientID;
        public string exclusiveIngredientName;
    }

    /// <summary>
    /// Fuente única de los beneficios por relación con comerciantes (VDC-L3-04).
    /// - La relación vive en <see cref="QuestManager.merchantRelationships"/> y se persiste
    ///   en <see cref="SaveData.merchantRelationships"/> (no se agrega nada al guardado).
    /// - El descuento se calcula con <see cref="VendorController.CalculateRelationshipDiscountPercent"/>
    ///   (5% por nivel, tope 20%).
    /// - El dueño de cada producto del teléfono se resuelve con los catálogos de los
    ///   <see cref="VendorSO"/> de Resources/Vendors, el mismo dato que usa VendorUI.
    /// VendorUI, la tienda del teléfono y la app Misiones leen de aquí.
    /// </summary>
    public static class MerchantBenefitsService
    {
        public const int MaxRelationshipLevel = 10;
        public const int MaxDiscountPercent = VendorController.MaxRelationshipDiscountPercent;

        private static readonly string[] MerchantOrder =
        {
            "elena", "tomas", "bruno", "sofia", "lucas", "marina", "amelia"
        };

        private static Dictionary<string, List<string>> itemMerchantMap;
        private static List<VendorSO> configuredVendors;

        /// <summary>IDs canónicos de los 7 comerciantes, en el orden de la columna de misiones.</summary>
        public static IReadOnlyList<string> MerchantIDs => MerchantOrder;

        /// <summary>Normaliza un ID de comerciante a la clave canónica en minúsculas.</summary>
        public static string NormalizeMerchantID(string merchantID)
        {
            return string.IsNullOrWhiteSpace(merchantID) ? string.Empty : merchantID.Trim().ToLowerInvariant();
        }

        public static string GetMerchantDisplayName(string merchantID)
        {
            switch (NormalizeMerchantID(merchantID))
            {
                case "elena": return "Elena";
                case "bruno": return "Bruno";
                case "tomas": return "Tomás";
                case "marina": return "Marina";
                case "amelia": return "Amelia";
                case "lucas": return "Lucas";
                case "sofia": return "Sofía";
                case "condimentos": return "Condimentos";
                default: return string.IsNullOrEmpty(merchantID) ? "Comerciante" : merchantID;
            }
        }

        /// <summary>Nivel de relación 0-10. QuestManager manda; si no existe, se lee el guardado.</summary>
        public static int GetRelationshipLevel(string merchantID)
        {
            string key = NormalizeMerchantID(merchantID);
            if (string.IsNullOrEmpty(key)) return 0;

            QuestManager questManager = QuestManager.Instance;
            if (questManager != null)
            {
                return Mathf.Clamp(questManager.GetMerchantRelationship(key), 0, MaxRelationshipLevel);
            }

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && save.merchantRelationships != null
                && save.merchantRelationships.TryGetValue(key, out int level))
            {
                return Mathf.Clamp(level, 0, MaxRelationshipLevel);
            }
            return 0;
        }

        /// <summary>Descuento actual en porcentaje (5% por nivel, tope 20%).</summary>
        public static int GetDiscountPercent(string merchantID)
        {
            return VendorController.CalculateRelationshipDiscountPercent(GetRelationshipLevel(merchantID));
        }

        /// <summary>Capítulo 0-3 del arco del comerciante. QuestManager manda; si no existe, se lee el guardado.</summary>
        public static int GetStoryChapter(string merchantID)
        {
            string key = NormalizeMerchantID(merchantID);
            if (string.IsNullOrEmpty(key)) return 0;

            QuestManager questManager = QuestManager.Instance;
            if (questManager != null)
            {
                return Mathf.Clamp(questManager.GetMerchantStoryChapter(key), 0, 3);
            }

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null && save.merchantStoryChapters != null
                && save.merchantStoryChapters.TryGetValue(key, out int chapter))
            {
                return Mathf.Clamp(chapter, 0, 3);
            }
            return 0;
        }

        /// <summary>
        /// Reemplaza los catálogos de comerciantes usados para resolver productos.
        /// En juego se usan los VendorSO de Resources/Vendors; las pruebas inyectan
        /// catálogos sintéticos sin tocar assets reales.
        /// </summary>
        public static void ConfigureVendorCatalogs(IReadOnlyList<VendorSO> vendors)
        {
            configuredVendors = vendors != null ? new List<VendorSO>(vendors) : new List<VendorSO>();
            itemMerchantMap = BuildItemMerchantMap(configuredVendors);
        }

        /// <summary>Descarta el mapa y la configuración inyectada (pruebas o recarga de partida).</summary>
        public static void ResetCache()
        {
            itemMerchantMap = null;
            configuredVendors = null;
        }

        /// <summary>Construye el índice itemID -> comerciantes que lo venden.</summary>
        public static Dictionary<string, List<string>> BuildItemMerchantMap(IReadOnlyList<VendorSO> vendors)
        {
            var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
            if (vendors == null) return map;

            for (int i = 0; i < vendors.Count; i++)
            {
                VendorSO vendor = vendors[i];
                if (vendor == null || vendor.catalog == null) continue;

                string merchantID = ResolveVendorMerchantID(vendor);
                if (string.IsNullOrEmpty(merchantID)) continue;

                for (int c = 0; c < vendor.catalog.Count; c++)
                {
                    VendorItemEntry entry = vendor.catalog[c];
                    if (entry == null || string.IsNullOrWhiteSpace(entry.itemID)) continue;

                    if (!map.TryGetValue(entry.itemID, out List<string> owners))
                    {
                        owners = new List<string>();
                        map[entry.itemID] = owners;
                    }
                    if (!owners.Contains(merchantID)) owners.Add(merchantID);
                }
            }
            return map;
        }

        private static string ResolveVendorMerchantID(VendorSO vendor)
        {
            if (vendor == null) return string.Empty;
            string id = NormalizeMerchantID(vendor.vendorID);
            if (id.StartsWith("vendor_", StringComparison.Ordinal)) id = id.Substring("vendor_".Length);
            return id;
        }

        private static Dictionary<string, List<string>> GetItemMerchantMap()
        {
            if (itemMerchantMap != null) return itemMerchantMap;

            IReadOnlyList<VendorSO> vendors = configuredVendors;
            if (vendors == null)
            {
                vendors = Resources.LoadAll<VendorSO>("Vendors");
            }
            itemMerchantMap = BuildItemMerchantMap(vendors);
            return itemMerchantMap;
        }

        /// <summary>
        /// Comerciante al que pertenece un producto. Si varios lo venden, gana el de
        /// mayor relación (mejor descuento para el jugador) y se desempata por ID.
        /// Cadena vacía si ningún VendorSO lo ofrece.
        /// </summary>
        public static string ResolveMerchantForItem(string itemID)
        {
            if (string.IsNullOrWhiteSpace(itemID)) return string.Empty;
            Dictionary<string, List<string>> map = GetItemMerchantMap();
            if (!map.TryGetValue(itemID, out List<string> owners) || owners == null || owners.Count == 0)
            {
                return string.Empty;
            }

            string best = string.Empty;
            int bestLevel = -1;
            for (int i = 0; i < owners.Count; i++)
            {
                string candidate = owners[i];
                int level = GetRelationshipLevel(candidate);
                if (level > bestLevel
                    || (level == bestLevel && string.CompareOrdinal(candidate, best) < 0))
                {
                    best = candidate;
                    bestLevel = level;
                }
            }
            return best;
        }

        /// <summary>Descuento aplicable a un producto según el comerciante que lo vende.</summary>
        public static int GetDiscountPercentForItem(string itemID)
        {
            return GetDiscountPercent(ResolveMerchantForItem(itemID));
        }

        /// <summary>
        /// Aplica el descuento de relación al precio base (ya con Milagros si corresponde).
        /// Sin comerciante asociado devuelve el precio base intacto.
        /// </summary>
        public static int ApplyDiscountToPrice(string itemID, int basePrice)
        {
            if (basePrice <= 0) return 0;
            string merchantID = ResolveMerchantForItem(itemID);
            if (string.IsNullOrEmpty(merchantID)) return basePrice;
            return VendorController.ApplyRelationshipDiscount(basePrice, GetRelationshipLevel(merchantID));
        }

        /// <summary>Reúne todo lo que la ficha del comerciante debe mostrar.</summary>
        public static MerchantBenefitInfo GetBenefitInfo(string merchantID)
        {
            var info = new MerchantBenefitInfo();
            string key = NormalizeMerchantID(merchantID);
            info.merchantID = key;
            info.displayName = GetMerchantDisplayName(key);
            info.relationshipLevel = GetRelationshipLevel(key);
            info.discountPercent = VendorController.CalculateRelationshipDiscountPercent(info.relationshipLevel);
            info.nextLevel = Mathf.Min(MaxRelationshipLevel, info.relationshipLevel + 1);
            info.nextDiscountPercent = VendorController.CalculateRelationshipDiscountPercent(info.nextLevel);
            info.atDiscountCap = info.discountPercent >= MaxDiscountPercent;
            info.storyChapter = GetStoryChapter(key);

            QuestManager questManager = QuestManager.Instance;
            QuestSO closingQuest = questManager != null ? questManager.GetArcClosingQuest(key) : null;
            if (closingQuest == null) return info;

            if (closingQuest.unlockedRecipeReward != null)
            {
                RecipeSO visibleReward = QuestManager.ResolveVisibleRecipeReward(closingQuest.unlockedRecipeReward);
                info.arcRecipeID = visibleReward.recipeID;
                info.arcRecipeName = string.IsNullOrWhiteSpace(visibleReward.recipeName)
                    ? visibleReward.recipeID
                    : visibleReward.recipeName;
            }

            if (!string.IsNullOrWhiteSpace(closingQuest.targetID))
            {
                IngredientSO ingredient = Resources.Load<IngredientSO>("Ingredients/" + closingQuest.targetID);
                if (ingredient != null)
                {
                    info.exclusiveIngredientID = ingredient.ingredientID;
                    info.exclusiveIngredientName = string.IsNullOrWhiteSpace(ingredient.ingredientName)
                        ? ingredient.ingredientID
                        : ingredient.ingredientName;
                }
            }

            info.arcComplete = questManager != null
                ? questManager.IsQuestCompleted(closingQuest.questID)
                : info.storyChapter >= 3;
            return info;
        }

        // ------------------------------------------------------------------
        // Textos visibles (VendorUI, app Misiones y tienda del teléfono).
        // ------------------------------------------------------------------

        public static string FormatBenefitTitle(MerchantBenefitInfo info)
        {
            return "🧑‍🍳 " + info.displayName + " · Relación " + info.relationshipLevel + "/" + MaxRelationshipLevel;
        }

        public static string FormatCurrentBenefit(MerchantBenefitInfo info)
        {
            if (info.discountPercent <= 0) return "Descuento actual: 0% (aún sin confianza)";
            return "Descuento actual: " + info.discountPercent + "% en su tienda";
        }

        public static string FormatNextBenefit(MerchantBenefitInfo info)
        {
            if (info.relationshipLevel >= MaxRelationshipLevel)
            {
                return "Nivel máximo de relación alcanzado.";
            }

            string line = "Siguiente (nivel " + info.nextLevel + "): " + info.nextDiscountPercent + "%";
            if (info.nextDiscountPercent == info.discountPercent) line += " · tope de descuento";
            return line;
        }

        public static string FormatArcBenefit(MerchantBenefitInfo info)
        {
            var parts = new List<string>();
            if (!string.IsNullOrEmpty(info.arcRecipeName)) parts.Add("Receta: " + info.arcRecipeName);
            if (!string.IsNullOrEmpty(info.exclusiveIngredientName)) parts.Add("Ingrediente: " + info.exclusiveIngredientName);

            if (parts.Count == 0)
            {
                return info.arcComplete ? "¡Arco del comerciante completado!" : string.Empty;
            }

            string list = string.Join(" · ", parts);
            return info.arcComplete ? "¡Arco completo! " + list : "Al cerrar su arco: " + list;
        }
    }
}
