#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Characters;
using VillaDelChef.EditorTools;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public sealed class CharacterExtendedAnimationEditModeTests
    {
        [Test]
        public void Resolver_MapsFourActionsAndDirectionsToCanonicalRows()
        {
            Assert.That(CharacterExtendedAnimationUtility.GetStartFrame(
                CharacterExtendedAction.Sit, CharacterDirection.Down), Is.EqualTo(0));
            Assert.That(CharacterExtendedAnimationUtility.GetStartFrame(
                CharacterExtendedAction.Jump, CharacterDirection.Up), Is.EqualTo(20));
            Assert.That(CharacterExtendedAnimationUtility.GetStartFrame(
                CharacterExtendedAction.Eat, CharacterDirection.Left), Is.EqualTo(40));
            Assert.That(CharacterExtendedAnimationUtility.GetStartFrame(
                CharacterExtendedAction.Talk, CharacterDirection.Right), Is.EqualTo(60));
        }

        [Test]
        public void ChairRotations_MapToVisibleCharacterDirections()
        {
            Assert.That(CharacterExtendedAnimationPlayer.DirectionFromChairRotation(0),
                Is.EqualTo(CharacterDirection.Down));
            Assert.That(CharacterExtendedAnimationPlayer.DirectionFromChairRotation(90),
                Is.EqualTo(CharacterDirection.Right));
            Assert.That(CharacterExtendedAnimationPlayer.DirectionFromChairRotation(180),
                Is.EqualTo(CharacterDirection.Up));
            Assert.That(CharacterExtendedAnimationPlayer.DirectionFromChairRotation(270),
                Is.EqualTo(CharacterDirection.Left));
            Assert.That(CharacterExtendedAnimationPlayer.DirectionFromChairRotation(-90),
                Is.EqualTo(CharacterDirection.Left));
        }

        [Test]
        public void AllExtendedSheets_HaveCanonicalImportSettingsAnd64Sprites()
        {
            var selectableIds = Resources.LoadAll<CharacterSO>("Characters")
                .Where(character => character.selectableAsPlayer)
                .Select(character => character.characterID);
            Assert.That(CharacterExtendedAnimationImporter.CharacterIds, Is.EquivalentTo(selectableIds));
            foreach (string characterId in CharacterExtendedAnimationImporter.CharacterIds)
            {
                string sheetPath =
                    $"Assets/_Projet/Generated/CharacterSprites/{characterId}/Extended/" +
                    "movimientos_extended_reconstructed.png";
                Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
                TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
                Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(sheetPath).OfType<Sprite>().ToArray();

                Assert.That(texture, Is.Not.Null, characterId);
                Assert.That(texture.width, Is.EqualTo(512), characterId);
                Assert.That(texture.height, Is.EqualTo(2048), characterId);
                Assert.That(importer, Is.Not.Null, characterId);
                Assert.That(importer.textureType, Is.EqualTo(TextureImporterType.Sprite), characterId);
                Assert.That(importer.spriteImportMode, Is.EqualTo(SpriteImportMode.Multiple), characterId);
                Assert.That(importer.spritePixelsPerUnit, Is.EqualTo(16f), characterId);
                Assert.That(importer.filterMode, Is.EqualTo(FilterMode.Point), characterId);
                Assert.That(importer.textureCompression,
                    Is.EqualTo(TextureImporterCompression.Uncompressed), characterId);
                Assert.That(sprites, Has.Length.EqualTo(64), characterId);
                Assert.That(sprites.All(sprite => sprite.rect.width == 128f && sprite.rect.height == 128f),
                    Is.True, characterId);
            }
        }

        [Test]
        public void AllExtendedSets_Expose64FramesAnd16FourFrameClips()
        {
            foreach (string characterId in CharacterExtendedAnimationImporter.CharacterIds)
            {
                string assetPath =
                    $"Assets/_Projet/Resources/CharacterExtendedAnimations/{characterId}.asset";
                CharacterExtendedAnimationSetSO set =
                    AssetDatabase.LoadAssetAtPath<CharacterExtendedAnimationSetSO>(assetPath);
                Assert.That(set, Is.Not.Null, characterId);
                Assert.That(set.CharacterID, Is.EqualTo(characterId));
                Assert.That(set.SourceSheet, Is.Not.Null, characterId);
                Assert.That(set.Frames, Has.Length.EqualTo(64), characterId);
                Assert.That(set.Frames.All(sprite => sprite != null), Is.True, characterId);
                Assert.That(set.Clips, Has.Length.EqualTo(16), characterId);

                for (int row = 0; row < set.Clips.Length; row++)
                {
                    AnimationClip clip = set.Clips[row];
                    Assert.That(clip, Is.Not.Null, $"{characterId} row {row}");
                    EditorCurveBinding[] bindings =
                        AnimationUtility.GetObjectReferenceCurveBindings(clip);
                    Assert.That(bindings, Has.Length.EqualTo(1), clip.name);
                    ObjectReferenceKeyframe[] keys =
                        AnimationUtility.GetObjectReferenceCurve(clip, bindings[0]);
                    Assert.That(keys, Has.Length.EqualTo(4), clip.name);
                    Assert.That(keys.All(key => key.value is Sprite), Is.True, clip.name);
                }
            }
        }

        [Test]
        public void SitAndJumpAreOneShot_EatAndTalkLoop()
        {
            CharacterExtendedAnimationSetSO set = AssetDatabase.LoadAssetAtPath<
                CharacterExtendedAnimationSetSO>(
                "Assets/_Projet/Resources/CharacterExtendedAnimations/alex.asset");
            Assert.That(set, Is.Not.Null);
            foreach (CharacterDirection direction in System.Enum.GetValues(typeof(CharacterDirection)))
            {
                Assert.That(AnimationUtility.GetAnimationClipSettings(
                    set.GetClip(CharacterExtendedAction.Sit, direction)).loopTime, Is.False);
                Assert.That(AnimationUtility.GetAnimationClipSettings(
                    set.GetClip(CharacterExtendedAction.Jump, direction)).loopTime, Is.False);
                Assert.That(AnimationUtility.GetAnimationClipSettings(
                    set.GetClip(CharacterExtendedAction.Eat, direction)).loopTime, Is.True);
                Assert.That(AnimationUtility.GetAnimationClipSettings(
                    set.GetClip(CharacterExtendedAction.Talk, direction)).loopTime, Is.True);
            }
        }
    }
}
#endif
