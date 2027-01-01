#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.NPC;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CIUDAD")]
    public sealed class CiudadSpawnSeguroEditModeTests
    {
        [Test]
        public void ResolverSpawnCiudadSeguro_PosicionEnCalle_VuelveALaPuertaDelRestaurante()
        {
            // Chacabuco es una calle horizontal: este punto cae sobre la calzada.
            Vector3 enCalle = new Vector3(56f, -1.5f, 0f);
            Vector3 seguro = ShopTransitionManager.ResolverSpawnCiudadSeguro(enCalle);

            Assert.AreEqual(ShopTransitionManager.DefaultCityRestaurantSpawn, seguro);
        }

        [Test]
        public void ResolverSpawnCiudadSeguro_PosicionEnVereda_SeMantiene()
        {
            Vector3 enVereda = new Vector3(56f, -13.4f, 0f);
            Vector3 seguro = ShopTransitionManager.ResolverSpawnCiudadSeguro(enVereda);

            Assert.AreEqual(enVereda, seguro);
        }
    }
}
#endif
