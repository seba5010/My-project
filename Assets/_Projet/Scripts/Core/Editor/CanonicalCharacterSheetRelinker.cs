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
            EnsureNicoCanonicalGrid();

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

        private static void EnsureNicoCanonicalGrid()
        {
            const string sheetPath = "Assets/_Projet/Generated/CharacterSprites/nico/movimientos_rnormal_normalized.png";
            TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException($"No existe importador para {sheetPath}.");
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            if (texture == null || texture.width % CharacterAnimationUtility.Columns != 0 || texture.height % CharacterAnimationUtility.Rows != 0)
            {
                throw new InvalidOperationException("La hoja derivada de Nico no tiene dimensiones compatibles con 4x16.");
            }

            int cellWidth = texture.width / CharacterAnimationUtility.Columns;
            int cellHeight = texture.height / CharacterAnimationUtility.Rows;
            SpriteMetaData[] slices = new SpriteMetaData[CharacterAnimationUtility.TotalFrames];
            for (int row = 0; row < CharacterAnimationUtility.Rows; row++)
            {
                for (int column = 0; column < CharacterAnimationUtility.Columns; column++)
                {
                    int index = row * CharacterAnimationUtility.Columns + column;
                    slices[index] = new SpriteMetaData
                    {
                        name = $"movimientos_rnormal_normalized_{index}",
                        rect = new Rect(column * cellWidth, texture.height - ((row + 1) * cellHeight), cellWidth, cellHeight),
                        alignment = (int)SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f)
                    };
                }
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
#pragma warning disable CS0618
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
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
