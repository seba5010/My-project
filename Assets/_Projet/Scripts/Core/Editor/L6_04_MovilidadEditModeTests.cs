using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.PlayerInput;
using VillaDelChef.UI;

namespace VillaDelChef.Tests
{
    public class L6_04_MovilidadEditModeTests
    {
        [Test]
        public void VelocidadExteriorSuperaAlInterior()
        {
            var objeto = new GameObject();
            objeto.SetActive(false);
            try
            {
                var jugador = objeto.AddComponent<PlayerController>();
                Assert.AreEqual(jugador.moveSpeed, jugador.VelocidadParaEscena("02_Restaurant"));
                Assert.Greater(jugador.VelocidadParaEscena("05_Vicuna"), jugador.moveSpeed);
            }
            finally { Object.DestroyImmediate(objeto); }
        }

        [TestCase("05_Vicuna", true)]
        [TestCase("02_Restaurant", false)]
        [TestCase("04_ShopInterior", false)]
        [TestCase("", false)]
        public void AtajoSoloEnVicuna(string escena, bool disponible)
        {
            Assert.AreEqual(disponible, PauseMenuUI.TieneAtajoRestaurante(escena));
        }

        [Test]
        public void ZoomExteriorRespetaRango()
        {
            var objeto = new GameObject();
            objeto.SetActive(false);
            try
            {
                var camara = objeto.AddComponent<CameraController2D>();
                Assert.That(camara.ZoomExterior, Is.InRange(camara.minZoom, camara.maxZoom));
                camara.maxZoom = 6f;
                Assert.AreEqual(6f, camara.ZoomExterior);
                camara.maxZoom = 12f;
                camara.minZoom = 10f;
                Assert.AreEqual(10f, camara.ZoomExterior);
            }
            finally { Object.DestroyImmediate(objeto); }
        }
    }
}
