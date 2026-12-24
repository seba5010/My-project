using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>luis y nikol quedan fuera de la selección de forma temporal (decisión del dueño 2026-12-24).</summary>
    public class PersonajesDeshabilitadosEditModeTests
    {
        [TestCase("luis")]
        [TestCase("nikol")]
        [TestCase("NIKOL")]
        public void DisabledList_ContainsLuisAndNikol(string id)
        {
            Assert.IsTrue(TemporarilyDisabledCharacters.IsDisabled(id));
        }

        [TestCase("luis_oscar")]
        [TestCase("jerry")]
        [TestCase("")]
        [TestCase(null)]
        public void DisabledList_DoesNotCatchOthers(string id)
        {
            Assert.IsFalse(TemporarilyDisabledCharacters.IsDisabled(id));
        }

        [Test]
        public void Catalog_SelectionFilters_ExcludeDisabled_ButAllKeepsThem()
        {
            var all = CharacterCatalog.GetIds(CharacterFilter.All);
            foreach (var filter in new[] { CharacterFilter.Player, CharacterFilter.Helper, CharacterFilter.Customer })
            {
                var ids = CharacterCatalog.GetIds(filter);
                foreach (var id in ids)
                    Assert.IsFalse(TemporarilyDisabledCharacters.IsDisabled(id), $"{filter} no debe ofrecer a {id}");
            }
            foreach (var id in TemporarilyDisabledCharacters.Ids)
            {
                if (CharacterCatalog.TryGetEntry(id, out _))
                    Assert.IsTrue(all.Exists(x => string.Equals(x, id, System.StringComparison.OrdinalIgnoreCase)),
                        $"{id} debe seguir en el catálogo completo (archivos conservados).");
            }
        }

        [Test]
        public void OldSave_WithDisabledHelper_ResolvesAsNoHelper()
        {
            var nikol = Resources.Load<CharacterSO>("Characters/nikol");
            if (nikol == null) Assert.Ignore("nikol.asset no está en Resources/Characters.");
            var save = new SaveData { selectedHelperCharacterID = "nikol", selectedPlayerCharacterID = "mario" };
            Assert.IsNull(save.ResolveHelper(), "Un ayudante deshabilitado se trata como sin ayudante.");
        }

        [Test]
        public void DisabledCharacters_AssetsArePreserved()
        {
            foreach (var id in TemporarilyDisabledCharacters.Ids)
            {
                var ch = Resources.Load<CharacterSO>("Characters/" + id);
                Assert.IsNotNull(ch, $"El asset de {id} se conserva para cuando se rehaga.");
            }
        }
    }
}
