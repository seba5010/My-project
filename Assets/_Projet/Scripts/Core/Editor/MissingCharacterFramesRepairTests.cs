#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public sealed class MissingCharacterFramesRepairTests
    {
        [TestCase("camilo", 128, 128)]
        [TestCase("millaray", 128, 128)]
        public void RepairedCharacter_HasCanonicalPixelArtFramesAndAnimator(
            string characterId,
            int expectedFrameWidth,
            int expectedFrameHeight)
        {
            string characterPath = $"Assets/_Projet/Resources/Characters/{characterId}.asset";
            string sheetPath = $"Assets/_Projet/Generated/CharacterSprites/{characterId}/movimientos_rnormal_reconstructed.png";
            if (!System.IO.File.Exists(sheetPath))
            {
                sheetPath = $"Assets/_Projet/Generated/CharacterSprites/{characterId}/movimientos_rnormal_normalized.png";
            }

            CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(characterPath);
            Assert.That(character, Is.Not.Null);
            Assert.That(character.HasCanonicalMovementSprites, Is.True);
            Assert.That(character.HasValidWalkAndIdle(out string errorReason), Is.True, errorReason);
            Assert.That(character.normalAnimator, Is.Not.Null);
            Assert.That(character.usesCustomLayout, Is.False);

            TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            Assert.That(importer, Is.Not.Null);
            Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple));
            Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(16f));
            Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point));
            Assert.That(importer.textureCompression, Is.EqualTo(TextureImporterCompression.Uncompressed));
            Assert.That(importer.mipmapEnabled, Is.False);

            foreach (Sprite frame in character.normalMovementSprites)
            {
                Assert.That(frame, Is.Not.Null);
                Assert.That(frame.rect.width, Is.EqualTo(expectedFrameWidth));
                Assert.That(frame.rect.height, Is.EqualTo(expectedFrameHeight));
                Assert.That(frame.pivot.x, Is.EqualTo(expectedFrameWidth * 0.5f).Within(0.01f));
                Assert.That(frame.pivot.y, Is.EqualTo(0f).Within(0.01f));
            }
        }
    }
}
#endif
