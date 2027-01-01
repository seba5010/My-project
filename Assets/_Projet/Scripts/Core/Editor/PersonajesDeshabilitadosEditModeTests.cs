using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>El dueño habilitó a Luis, Nikol y Yisus el 2027-01-01: los tres se pueden elegir.</summary>
    public class PersonajesDeshabilitadosEditModeTests
    {
        [TestCase("luis")]
        [TestCase("nikol")]
        [TestCase(" YISUS ")]
        [TestCase("jerry")]
        [TestCase("")]
        [TestCase(null)]
        public void NingunPersonajeEstaBloqueado(string id)
        {
            Assert.IsFalse(TemporarilyDisabledCharacters.IsDisabled(id));
        }

        [TestCase("luis")]
        [TestCase("nikol")]
        [TestCase("yisus")]
        public void SePuedeElegirComoJugadorAyudanteYCliente(string id)
        {
            CharacterCatalog.ResetCacheForTests();
            foreach (var filtro in new[] { CharacterFilter.Player, CharacterFilter.Helper, CharacterFilter.Customer })
                Assert.IsTrue(CharacterCatalog.GetIds(filtro).Contains(id), $"{id} falta en {filtro}");

            var ficha = Resources.Load<CharacterSO>("Characters/" + id);
            Assert.IsNotNull(ficha, $"Falta la ficha de {id}");
            Assert.AreEqual(64, ficha.normalMovementSprites.Length);
            Assert.IsNotNull(ficha.normalAnimator);
            Assert.IsNotNull(ficha.blackChefAnimator);
            Assert.IsNotNull(ficha.whiteChefAnimator);
            Assert.IsNotNull(Resources.Load("CharacterExtendedAnimations/" + id), $"{id} no sabe sentarse");
        }

        [Test]
        public void PartidaConAyudanteHabilitado_LoRespeta()
        {
            var save = new SaveData { selectedHelperCharacterID = "nikol", selectedPlayerCharacterID = "mario" };
            Assert.IsNotNull(save.ResolveHelper());
        }
    }
}
