#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Core.Editor;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class CanonicalCharacterSheetRelinker
    {
        private static readonly string[] CharacterIds =
        {
            "nico", "zack", "mauricio", "rafa", "seba", "nikol"
        };

        [MenuItem("Tools/Villa del Chef/Characters/Relink Canonical Normal Sheets", priority = 27)]
        public static void RelinkKnownCharacters()
        {
            foreach (string characterId in CharacterIds)
            {
                string characterPath = $"Assets/_Projet/Resources/Characters/{characterId}.asset";
                string sheetPath = $"Assets/_Projet/Generated/CharacterSprites/{characterId}/movimientos_rnormal_normalized.png";
                CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(characterPath);
                if (character == null)
                {
                    throw new InvalidOperationException($"No existe CharacterSO: {characterPath}");
                }

                List<Sprite> sprites = new List<Sprite>();
                foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
                {
                    if (asset is Sprite sprite) sprites.Add(sprite);
                }

                Sprite[] canonicalSprites = CharacterAnimationUtility.GetCanonicalSprites(sprites);
                if (canonicalSprites.Length < 32)
                {
                    throw new InvalidOperationException($"{characterId} importó {canonicalSprites.Length} sprites; se requieren al menos 32 para locomoción completa.");
                }

                character.normalMovementSprites = canonicalSprites;
                ConfigureLayout(characterId, character);
                character.normalAnimator = CharacterPipelineEditor.BuildOutfitAnimator(
                    characterId,
                    "Normal",
                    sheetPath,
                    $"Assets/_Projet/Art/Animations/Characters/{characterId}",
                    character);

                if (character.normalAnimator == null)
                {
                    throw new InvalidOperationException($"No fue posible reconstruir el Animator normal de {characterId}.");
                }

                if (!AmbientCharacterProfileRepairEditor.TryBuildProfile(character, out CharacterSpriteExtractionProfile profile, out string profileError))
                {
                    throw new InvalidOperationException($"No fue posible recalibrar el perfil de {characterId}: {profileError}");
                }
                character.extractionProfile = profile;

                EditorUtility.SetDirty(character);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[CanonicalCharacterSheetRelinker] PASS: seis CharacterSO y Animators apuntan a hojas normalizadas.");
        }

        private static void ConfigureLayout(string characterId, CharacterSO character)
        {
            if (characterId == "nico")
            {
                character.usesCustomLayout = true;
                character.customActionSequences = CreateCanonicalLocomotionMappings();
                return;
            }

            if (characterId == "zack")
            {
                character.usesCustomLayout = true;
                character.customActionSequences = new List<ActionSequenceMapping>
                {
                    Mapping(CharacterAction.Idle, CharacterDirection.Down, 24),
                    Mapping(CharacterAction.Walk, CharacterDirection.Down, 28),
                    Mapping(CharacterAction.Idle, CharacterDirection.Up, 0),
                    Mapping(CharacterAction.Walk, CharacterDirection.Up, 4),
                    Mapping(CharacterAction.Idle, CharacterDirection.Left, 8),
                    Mapping(CharacterAction.Walk, CharacterDirection.Left, 12),
                    Mapping(CharacterAction.Idle, CharacterDirection.Right, 16),
                    Mapping(CharacterAction.Walk, CharacterDirection.Right, 20)
                };
                return;
            }

            character.usesCustomLayout = false;
            character.customActionSequences = new List<ActionSequenceMapping>();
        }

        private static List<ActionSequenceMapping> CreateCanonicalLocomotionMappings()
        {
            return new List<ActionSequenceMapping>
            {
                Mapping(CharacterAction.Idle, CharacterDirection.Down, 0),
                Mapping(CharacterAction.Walk, CharacterDirection.Down, 4),
                Mapping(CharacterAction.Idle, CharacterDirection.Up, 8),
                Mapping(CharacterAction.Walk, CharacterDirection.Up, 12),
                Mapping(CharacterAction.Idle, CharacterDirection.Left, 16),
                Mapping(CharacterAction.Walk, CharacterDirection.Left, 20),
                Mapping(CharacterAction.Idle, CharacterDirection.Right, 24),
                Mapping(CharacterAction.Walk, CharacterDirection.Right, 28)
            };
        }

        private static ActionSequenceMapping Mapping(CharacterAction action, CharacterDirection direction, int firstFrame)
        {
            return new ActionSequenceMapping(action, direction, new[]
            {
                firstFrame,
                firstFrame + 1,
                firstFrame + 2,
                firstFrame + 3
            });
        }
    }
}
#endif
