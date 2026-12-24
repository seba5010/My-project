#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    public sealed class StreetClothesPlayerSelectionTests
    {
        private static readonly string[] FriendIds =
        {
            "alex", "amaro", "andrea", "andres_arica", "bastian", "belial", "benja_bacaba",
            "camilo", "carlos", "conny", "dafne", "dana", "diego_serena", "diego_vallenar",
            "duvan", "erin", "gabriel", "jerry", "jorge", "juan",
            "luis", "luis_oscar", "mario", "maty_hermano", "mauricio", "millaray",
            "nico", "nikol", "rafa", "seba", "sebas", "tori", "zack"
        };

        [Test]
        public void AllFriends_AreSelectableAsPlayer()
        {
            var registeredIds = VillaDelChef.EditorTools.CharacterExtendedAnimationImporter.CharacterIds;
            Assert.That(FriendIds, Is.SubsetOf(registeredIds));
            foreach (string characterId in registeredIds)
            {
                CharacterSO character = Resources.Load<CharacterSO>($"Characters/{characterId}");
                Assert.That(character, Is.Not.Null, characterId);
                Assert.That(character.selectableAsPlayer, Is.True, characterId);
                Assert.That(character.HasCompleteOutfit(CharacterOutfit.Normal), Is.True, characterId);
            }
        }

        [Test]
        public void CharactersWithoutChefAnimator_CanEnterUsingStreetClothes()
        {
            // Simular una ficha futura sin ropa de chef.
            var character = Object.Instantiate(Resources.Load<CharacterSO>("Characters/camilo"));
            try
            {
                string characterId = character.characterID;
                character.selectableAsHelper = false;
                character.blackChefAnimator = character.whiteChefAnimator = null;
                character.blackChefPreview = character.whiteChefPreview = null;
                Assert.That(PrologueController.UsesStreetClothesOnly(character), Is.True, characterId);
                Assert.That(character.selectableAsHelper, Is.False, characterId);
                Assert.That(
                    PrologueController.GetCharacterConfirmationMessage(character),
                    Does.Contain("Este personaje no tiene ropa de chef"),
                    characterId);

                var save = new SaveData
                {
                    playerName = "Chef Test",
                    playerCharacterLocked = true,
                    selectedPlayerCharacterID = characterId,
                    selectedChefOutfit = CharacterOutfit.Normal,
                    prologueStep = 5
                };

                Assert.That(
                    PrologueController.CanEnterRestaurant(save, character, CharacterOutfit.Normal, out string reason),
                    Is.True,
                    $"{characterId}: {reason}");
                Assert.That(PrologueController.ResolveResumeStep(save, character), Is.EqualTo(5), characterId);
            }
            finally
            {
                Object.DestroyImmediate(character);
            }
        }

        [TestCase("alex")]
        [TestCase("nico")]
        [TestCase("nikol")]
        [TestCase("rafa")]
        [TestCase("millaray")]
        [TestCase("gabriel")]
        [TestCase("jerry")]
        [TestCase("luis")]
        [TestCase("luis_oscar")]
        [TestCase("camilo")]
        [TestCase("seba")]
        [TestCase("sebas")]
        [TestCase("tori")]
        [TestCase("reinaldo")]
        public void CharacterWithChefOutfit_KeepsStandardConfirmation(string characterId)
        {
            CharacterSO character = Resources.Load<CharacterSO>($"Characters/{characterId}");
            Assert.That(character, Is.Not.Null, characterId);
            Assert.That(PrologueController.HasCompleteChefOutfit(character), Is.True, characterId);
            Assert.That(
                PrologueController.GetCharacterConfirmationMessage(character),
                Does.Not.Contain("no tiene ropa de chef"),
                characterId);
        }
    }
}
#endif
