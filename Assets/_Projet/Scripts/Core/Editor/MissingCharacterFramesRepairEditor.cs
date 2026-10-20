#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    public static class MissingCharacterFramesRepairEditor
    {
        private const string GeneratedSpritesRoot = "Assets/_Projet/Generated/CharacterSprites";
        private const string CharacterResourcesRoot = "Assets/_Projet/Resources/Characters";
        private const string CharacterAnimationsRoot = "Assets/_Projet/Art/Animations/Characters";
        private const string ReportPath = "Logs/CharacterFrameRepair/camilo_millaray_import.json";

        private static readonly string[] CharacterIds = { "camilo", "millaray" };

        [MenuItem("Tools/Villa del Chef/Characters/Repair Missing Camilo and Millaray Frames", priority = 24)]
        public static void RepairMissingFrames()
        {
            var results = new List<CharacterRepairResult>();

            foreach (string characterId in CharacterIds)
            {
                results.Add(RepairCharacter(characterId));
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var report = new CharacterRepairReport
            {
                generatedAtUtc = DateTime.UtcNow.ToString("O"),
                characters = results.ToArray()
            };

            string absoluteReportPath = Path.Combine(Directory.GetCurrentDirectory(), ReportPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteReportPath));
            File.WriteAllText(absoluteReportPath, JsonUtility.ToJson(report, true));

            foreach (CharacterRepairResult result in results)
            {
                if (!result.success)
                {
                    throw new InvalidOperationException(
                        $"[CharacterFrameRepair] Falló {result.characterId}: {result.message}");
                }
            }

            Debug.Log($"[CharacterFrameRepair] Camilo y Millaray reparados. Evidencia: {ReportPath}");
        }

        public static void RepairCamiloOnly()
        {
            CharacterRepairResult result = RepairCharacter("camilo");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            if (!result.success)
            {
                throw new InvalidOperationException($"[CharacterFrameRepair] Falló camilo: {result.message}");
            }
            Debug.Log("[CharacterFrameRepair] CAMILO_ONLY_PASS: 64 frames y Animator normal reconstruidos.");
        }

        private static CharacterRepairResult RepairCharacter(string characterId)
        {
            string sheetPath = $"{GeneratedSpritesRoot}/{characterId}/movimientos_rnormal_normalized.png";
            string characterPath = $"{CharacterResourcesRoot}/{characterId}.asset";
            string animationPath = $"{CharacterAnimationsRoot}/{characterId}";

            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), sheetPath)))
            {
                return Failure(characterId, $"No existe la hoja normalizada: {sheetPath}");
            }

            AssetDatabase.ImportAsset(sheetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            if (importer == null)
            {
                return Failure(characterId, $"No se pudo obtener TextureImporter para {sheetPath}");
            }

            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            if (texture == null || texture.width % CharacterAnimationUtility.Columns != 0 ||
                texture.height % CharacterAnimationUtility.Rows != 0)
            {
                return Failure(characterId, "La hoja no respeta la geometría 4x16 declarada.");
            }

            int frameWidth = texture.width / CharacterAnimationUtility.Columns;
            int frameHeight = texture.height / CharacterAnimationUtility.Rows;
            SpriteMetaData[] spriteSheet = new SpriteMetaData[CharacterAnimationUtility.TotalFrames];

            for (int row = 0; row < CharacterAnimationUtility.Rows; row++)
            {
                for (int column = 0; column < CharacterAnimationUtility.Columns; column++)
                {
                    int index = row * CharacterAnimationUtility.Columns + column;
                    spriteSheet[index] = new SpriteMetaData
                    {
                        name = $"movimientos_rnormal_{index}",
                        rect = new Rect(
                            column * frameWidth,
                            texture.height - ((row + 1) * frameHeight),
                            frameWidth,
                            frameHeight),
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
            importer.alphaIsTransparency = true;
#pragma warning disable CS0618
            importer.spritesheet = spriteSheet;
#pragma warning restore CS0618
            importer.SaveAndReimport();

            var importedSprites = new List<Sprite>();
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(sheetPath))
            {
                if (asset is Sprite sprite)
                {
                    importedSprites.Add(sprite);
                }
            }

            Sprite[] canonicalSprites = CharacterAnimationUtility.GetCanonicalSprites(importedSprites);
            if (canonicalSprites.Length != CharacterAnimationUtility.TotalFrames)
            {
                return Failure(characterId, $"Unity importó {canonicalSprites.Length} sprites; se esperaban 64.");
            }

            for (int index = 0; index < canonicalSprites.Length; index++)
            {
                if (canonicalSprites[index] == null)
                {
                    return Failure(characterId, $"El frame canónico {index} quedó nulo.");
                }
            }

            CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(characterPath);
            if (character == null)
            {
                return Failure(characterId, $"No existe CharacterSO: {characterPath}");
            }

            character.normalMovementSprites = canonicalSprites;
            character.usesCustomLayout = false;
            character.customActionSequences = new List<ActionSequenceMapping>();
            EditorUtility.SetDirty(character);

            RuntimeAnimatorController animator = CharacterPipelineEditor.BuildOutfitAnimator(
                characterId,
                "Normal",
                sheetPath,
                animationPath,
                character);

            if (animator == null)
            {
                return Failure(characterId, "No se pudo construir el Animator normal.");
            }

            character.normalAnimator = animator;
            EditorUtility.SetDirty(character);

            return new CharacterRepairResult
            {
                characterId = characterId,
                success = true,
                importedFrames = canonicalSprites.Length,
                frameWidth = frameWidth,
                frameHeight = frameHeight,
                sheetPath = sheetPath,
                animatorPath = AssetDatabase.GetAssetPath(animator),
                message = "64 frames canónicos importados y Animator reconstruido."
            };
        }

        private static CharacterRepairResult Failure(string characterId, string message)
        {
            return new CharacterRepairResult
            {
                characterId = characterId,
                success = false,
                message = message
            };
        }

        [Serializable]
        private sealed class CharacterRepairReport
        {
            public string generatedAtUtc;
            public CharacterRepairResult[] characters;
        }

        [Serializable]
        private sealed class CharacterRepairResult
        {
            public string characterId;
            public bool success;
            public int importedFrames;
            public int frameWidth;
            public int frameHeight;
            public string sheetPath;
            public string animatorPath;
            public string message;
        }
    }
}
#endif
