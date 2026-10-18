namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Urban element types for city generation in Vicuña
    /// </summary>
    public enum UrbanElementType
    {
        Floor,
        Sidewalk,
        Road,
        Building,
        House,
        Storefront,
        Monument,
        Fountain,
        Tree,
        Planter,
        Bench,
        StreetLamp,
        Bollard,
        StreetSign,
        VendorStand,
        Crosswalk
    }

    /// <summary>
    /// Alias for backwards compatibility
    /// </summary>
    public enum ElementType
    {
        Floor = UrbanElementType.Floor,
        Sidewalk = UrbanElementType.Sidewalk,
        Road = UrbanElementType.Road,
        Building = UrbanElementType.Building,
        House = UrbanElementType.House,
        Storefront = UrbanElementType.Storefront,
        Monument = UrbanElementType.Monument,
        Fountain = UrbanElementType.Fountain,
        Tree = UrbanElementType.Tree,
        Planter = UrbanElementType.Planter,
        Bench = UrbanElementType.Bench,
        StreetLamp = UrbanElementType.StreetLamp,
        Bollard = UrbanElementType.Bollard,
        StreetSign = UrbanElementType.StreetSign,
        VendorStand = UrbanElementType.VendorStand,
        Crosswalk = UrbanElementType.Crosswalk
    }
}
