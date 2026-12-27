using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Managers;

namespace VillaDelChef.Core.Editor.Tests
{
    /// <summary>
    /// Tests EditMode para FIX_TEXTOS — Verificación de textos visibles al jugador.
    /// Asegura que ningún texto visible al jugador mencione Vicuña como lugar accesible
    /// mientras la ciudad está bloqueada, según la directiva AGENTS.md R37.
    /// </summary>
    public class TextosJugadorEditModeTests
    {
        // ------------------------------------------------------------------
        // 1. Descubrimiento: no nombrar a Vicuña en mensaje de tutorial
        // ------------------------------------------------------------------

        [Test]
        public void TextosJugador_01_DiscoveryMessage_NoVicunaCuandoCiudadBloqueada()
        {
            // Act — ciudad bloqueada: el mensaje no debe nombrar a Vicuña
            string message = ContextualTutorialManager.GetDiscoveryMessage(false);

            // Assert — ninguna variante del nombre de Vicuña aparece
            Assert.IsTrue(message != null, "GetDiscoveryMessage(false) no debe devolver null");
            Assert.IsFalse(message.Contains("Vicuña"), "El mensaje con ciudad bloqueada no debe nombrar a Vicuña");
            Assert.IsFalse(message.Contains("vicuña"), "El mensaje con ciudad bloqueada no debe nombrar a vicuña en minúscula");
            Assert.IsFalse(message.Contains("Vicuna"), "El mensaje con ciudad bloqueada no debe nombrar a Vicuna sin tilde");

            // El mensaje debe orientar al recetario y a la tienda del teléfono
            Assert.IsTrue(message.Contains("recetario"), "El mensaje debe mencionar el recetario");
            Assert.IsTrue(message.Contains("teléfono"), "El mensaje debe mencionar la tienda del teléfono");
        }

        [Test]
        public void TextosJugador_02_DiscoveryMessage_NombraVicunaCuandoCiudadAccesible()
        {
            // Act — ciudad accesible: el mensaje SÍ debe nombrar a Vicuña (directiva del dueño:
            // el bloqueo aplica solo mientras la ciudad permanece cerrada).
            string message = ContextualTutorialManager.GetDiscoveryMessage(true);

            // Assert — el mensaje debe ser válido
            Assert.IsTrue(message != null, "GetDiscoveryMessage(true) no debe devolver null");

            Assert.IsTrue(message.Contains("Vicuña"), "El mensaje con ciudad accesible debe nombrar a Vicuña");

            // El mensaje debe seguir siendo útil
            Assert.IsTrue(message.Contains("vecinos"), "El mensaje debe invitar a hablar con vecinos");
            Assert.IsTrue(message.Contains("recetas antiguas"), "El mensaje debe mencionar recetas antiguas");
        }

        [Test]
        public void TextosJugador_03_DiscoveryMessageInvitaAExplorarVicuna()
        {
            // Act — ciudad accesible: el mensaje debe invitar a explorar Vicuña
            string message = ContextualTutorialManager.GetDiscoveryMessage(true);

            // Assert
            Assert.IsTrue(message.Contains("Explora Vicuña"), "El mensaje con ciudad accesible debe invitar a 'Explora Vicuña'");
        }
    }
}