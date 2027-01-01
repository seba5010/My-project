#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Restaurant;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    public class FachadaNocheEditModeTests
    {
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void FachadaDelRestaurante_SigueLaHora_AunqueSeRefresque(int etapa)
        {
            var go = new GameObject("FachadaPrueba", typeof(SpriteRenderer));
            try
            {
                var dibujo = go.GetComponent<SpriteRenderer>();
                var luces = go.AddComponent<WindowLightController>();
                var fachada = go.AddComponent<RestaurantFacadeStage>();
                fachada.targetRenderer = dibujo;
                fachada.RefreshVisualForCount(etapa);

                string dia = "restaurant_facade_stage" + etapa;
                luces.UpdateFacadeState(12f);
                Assert.AreEqual(dia, dibujo.sprite.name);
                luces.UpdateFacadeState(22f);
                Assert.AreEqual(dia + "_night_lit", dibujo.sprite.name);
                luces.UpdateFacadeState(2f);
                Assert.AreEqual(dia + "_night_lit", dibujo.sprite.name, "De madrugada tampoco puede verse como de día.");
                luces.UpdateFacadeState(18.5f);
                Assert.AreEqual(dia + "_sunset", dibujo.sprite.name);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
#endif
