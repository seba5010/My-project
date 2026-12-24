#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Verifica el indicador de posición y el wrap del carrusel del prólogo (41 personajes).
    /// No llama Awake/Start/OnEnable: solo prueba helpers puros.
    /// </summary>
    [Category("VDC_PROLOGUE_CAROUSEL")]
    public class PrologueCarruselEditModeTests
    {
        [Test]
        public void FormatCharacterPosition_UsesOneBasedIndexAndTotal()
        {
            string text = PrologueController.FormatCharacterPosition(6, 41);

            Assert.AreEqual("7 / 41", text, "El indicador debe mostrar posición 1-based y total para lectura móvil.");
        }

        [Test]
        public void FormatCharacterPosition_WrapsOutOfRangeIndex()
        {
            Assert.AreEqual("1 / 41", PrologueController.FormatCharacterPosition(41, 41));
            Assert.AreEqual("41 / 41", PrologueController.FormatCharacterPosition(-1, 41));
        }

        [Test]
        public void WrapCharacterIndex_WrapsForwardAndBackward_With41Characters()
        {
            Assert.AreEqual(40, PrologueController.WrapCharacterIndex(-1, 41), "Prev desde el primero debe ir al último.");
            Assert.AreEqual(0, PrologueController.WrapCharacterIndex(41, 41), "Next desde el último debe volver al primero.");
            Assert.AreEqual(1, PrologueController.WrapCharacterIndex(0 + 1, 41));
            Assert.AreEqual(39, PrologueController.WrapCharacterIndex(40 - 1, 41));
        }

        [Test]
        public void WrapCharacterIndex_EmptyOrInvalidCount_ReturnsZero()
        {
            Assert.AreEqual(0, PrologueController.WrapCharacterIndex(0, 0));
            Assert.AreEqual(0, PrologueController.WrapCharacterIndex(5, 0));
            Assert.AreEqual(0, PrologueController.WrapCharacterIndex(-1, -3));
        }

        [Test]
        public void FormatCharacterPosition_EmptyList_ReturnsZeroZero()
        {
            Assert.AreEqual("0 / 0", PrologueController.FormatCharacterPosition(0, 0));
        }
    }
}
#endif
