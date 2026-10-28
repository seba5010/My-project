#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class CanonicalCharacterSheetRelinkerTests
    {
        [TestCase("nico", 64, false)]
        [TestCase("zack", 64, false)]
        [TestCase("mauricio", 64, false)]
        [TestCase("rafa", 64, false)]
        [TestCase("seba", 64, false)]
        [TestCase("nikol", 64, false)]
        public void Character_UsesVerifiedGeneratedSheetAndAnimator(string characterId, int expectedFrameCount, bool expectedCustomLayout)
        {
            string characterPath = $"Assets/_Projet/Resources/Characters/{characterId}.asset";
            string normalizedSheetPath = $"Assets/_Projet/Generated/CharacterSprites/{characterId}/movimientos_rnormal_normalized.png";
            string reconstructedSheetPath = $"Assets/_Projet/Generated/CharacterSprites/{characterId}/movimientos_rnormal_reconstructed.png";
            CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(characterPath);

            Assert.That(character, Is.Not.Null);
            Assert.That(character.normalMovementSprites, Has.Length.EqualTo(expectedFrameCount));
            Assert.That(character.HasCustomLayout, Is.EqualTo(expectedCustomLayout));
            Assert.That(character.HasValidWalkAndIdle(out string errorReason), Is.True, errorReason);
            Assert.That(character.normalAnimator, Is.Not.Null);
            Assert.That(character.normalMovementSprites[0], Is.Not.Null);
            string actualPath = AssetDatabase.GetAssetPath(character.normalMovementSprites[0]);
            Assert.That(actualPath == normalizedSheetPath || actualPath == reconstructedSheetPath, Is.True, $"Sprite path should be normalized or reconstructed, but was {actualPath}");
        }
    }
}
#endif
