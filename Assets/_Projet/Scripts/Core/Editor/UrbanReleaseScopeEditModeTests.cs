using NUnit.Framework;
using UnityEngine;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    public sealed class UrbanReleaseScopeEditModeTests
    {
        [Test]
        public void NewCityManager_DefaultsToPlazaAndRestaurantScope()
        {
            GameObject root = new GameObject("CityScope_Test");

            try
            {
                VicunaCityWorldManager manager = root.AddComponent<VicunaCityWorldManager>();

                Assert.IsTrue(manager.plazaOnly, "La versión 1.0 debe mostrar solo plaza y restaurante.");
                Assert.IsFalse(manager.build45POIMap, "Los 45 POI pertenecen a una expansión futura.");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
