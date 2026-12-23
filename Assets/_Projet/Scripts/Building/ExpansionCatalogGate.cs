namespace VillaDelChef.Building
{
    /// <summary>
    /// Compuerta única de venta del catálogo de expansiones.
    /// EXP_KITCHEN2: <c>exp_kitchen</c> no se ofrece al jugador hasta que exista su
    /// sala interior (muros, puerta, <c>RestaurantExpansionRoom</c> y límites de cámara):
    /// hoy gastaría 47 630 de oro sin ver ningún beneficio. El asset se conserva y las
    /// partidas antiguas que ya la tienen comprada siguen cargando por
    /// <c>ExpansionManager.LoadFromSaveData</c>, que no pasa por esta compuerta.
    /// Para reactivar la venta basta con poner <see cref="KitchenExpansionSellable"/>
    /// en <c>true</c>.
    /// </summary>
    public static class ExpansionCatalogGate
    {
        public const string KitchenExpansionID = "exp_kitchen";

        /// <summary>Bandera única de reactivación de la venta de <c>exp_kitchen</c>.</summary>
        public const bool KitchenExpansionSellable = false;

        /// <summary>Motivo canónico mostrado cuando una expansión no está a la venta.</summary>
        public const string NotSellableReason = "Esta expansión todavía no está disponible para la venta.";

        /// <summary>
        /// Indica si una expansión puede venderse. Las expansiones sin ID asignado
        /// (assets de prueba o en construcción) se consideran vendibles.
        /// </summary>
        public static bool IsSellable(string expansionID)
        {
            return KitchenExpansionSellable
                || !string.Equals(expansionID, KitchenExpansionID, System.StringComparison.Ordinal);
        }
    }
}
