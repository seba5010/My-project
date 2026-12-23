using VillaDelChef.NPC;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Precio unitario de la tienda del teléfono (VDC-L3-04): primero el
    /// multiplicador de Milagros de <see cref="PhoneShopPricing"/> y luego el
    /// descuento por relación con el comerciante que vende el producto.
    /// La UI, el carrito y el cobro real usan este mismo cálculo.
    /// </summary>
    public static class PhoneMerchantPricing
    {
        /// <summary>Comerciante dueño del producto (cadena vacía si ninguno lo vende).</summary>
        public static string GetMerchantID(IngredientSO item)
        {
            return item != null ? MerchantBenefitsService.ResolveMerchantForItem(item.ingredientID) : string.Empty;
        }

        /// <summary>Nivel de relación del comerciante del producto.</summary>
        public static int GetRelationshipLevel(IngredientSO item)
        {
            return MerchantBenefitsService.GetRelationshipLevel(GetMerchantID(item));
        }

        /// <summary>Precio unitario final: Milagros y después descuento de relación.</summary>
        public static int GetEffectiveUnitPrice(IngredientSO item)
        {
            if (item == null) return 0;
            int miraclePrice = PhoneShopPricing.GetEffectiveUnitPrice(item.buyPrice);
            return MerchantBenefitsService.ApplyDiscountToPrice(item.ingredientID, miraclePrice);
        }

        /// <summary>Etiqueta corta del beneficio para las tarjetas ("−10% Elena") o vacío.</summary>
        public static string GetDiscountBadge(IngredientSO item)
        {
            string merchantID = GetMerchantID(item);
            int discount = MerchantBenefitsService.GetDiscountPercent(merchantID);
            if (string.IsNullOrEmpty(merchantID) || discount <= 0) return string.Empty;
            return "−" + discount + "% " + MerchantBenefitsService.GetMerchantDisplayName(merchantID);
        }
    }
}
