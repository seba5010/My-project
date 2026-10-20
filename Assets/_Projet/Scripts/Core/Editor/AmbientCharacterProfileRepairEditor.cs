#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Core.Editor;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class AmbientCharacterProfileRepairEditor
    {
        private const string CharactersRoot = "Assets/_Projet/Resources/Characters";
        private const string ProfilesRoot = "Assets/_Projet/Generated/CharacterProfiles";
        private const string MauricioSourcePath = "Assets/_Projet/Art/Characters/Friends/mauricio/movimientos_rnormal.png";
        private const string MauricioDerivedPath = "Assets/_Projet/Generated/CharacterSprites/mauricio/movimientos_rnormal_normalized.png";

        [MenuItem("Tools/Villa del Chef/Characters/Repair Ambient Calibration Profiles", priority = 25)]
        public static void RepairAmbientProfiles()
        {
            Directory.CreateDirectory(ProfilesRoot);
            int repaired = 0;
            List<CharacterSO> characters = LoadEligibleCharacters();

            foreach (CharacterSO character in characters)
            {
                if (character == null || character.normalMovementSprites == null || character.normalMovementSprites.Length == 0)
                {
                    Debug.LogError($"[AmbientProfileRepair] {character?.characterID ?? "unknown"}: CharacterSO o frames normales no disponibles.");
                    continue;
                }

                if (!TryBuildProfile(character, out CharacterSpriteExtractionProfile profile, out string error))
                {
                    Debug.LogError($"[AmbientProfileRepair] {character.characterID}: {error}");
                    continue;
                }

                character.extractionProfile = profile;
                EditorUtility.SetDirty(character);
                repaired++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[AmbientProfileRepair] RESULTADO: {repaired}/{characters.Count} perfiles reparados o verificados.");

            if (Application.isBatchMode && repaired != characters.Count)
            {
                EditorApplication.Exit(1);
            }
        }

        [MenuItem("Tools/Villa del Chef/Characters/Derive Mauricio Runtime Sheet", priority = 26)]
        public static void DeriveMauricioRuntimeSheet()
        {
            string targetDirectory = Path.GetDirectoryName(MauricioDerivedPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(targetDirectory)) throw new InvalidOperationException("Ruta derivada de Mauricio inválida.");
            Directory.CreateDirectory(targetDirectory);
            File.Copy(MauricioSourcePath, MauricioDerivedPath, true);
            AssetDatabase.ImportAsset(MauricioDerivedPath, ImportAssetOptions.ForceSynchronousImport | ImportAssetOptions.ForceUpdate);

            TextureImporter sourceImporter = AssetImporter.GetAtPath(MauricioSourcePath) as TextureImporter;
            TextureImporter targetImporter = AssetImporter.GetAtPath(MauricioDerivedPath) as TextureImporter;
            if (sourceImporter == null || targetImporter == null)
            {
                throw new InvalidOperationException("No fue posible cargar los importadores fuente/derivado de Mauricio.");
            }

#pragma warning disable CS0618
            SpriteMetaData[] sourceSprites = sourceImporter.spritesheet;
#pragma warning restore CS0618
            if (sourceSprites == null || sourceSprites.Length != CharacterSpriteExtractionProfile.TotalFrames)
            {
                throw new InvalidOperationException($"Mauricio requiere 64 rects fuente; encontrados {sourceSprites?.Length ?? 0}.");
            }

            SpriteMetaData[] derivedSprites = new SpriteMetaData[sourceSprites.Length];
            for (int index = 0; index < sourceSprites.Length; index++)
            {
                SpriteMetaData source = sourceSprites[index];
                derivedSprites[index] = new SpriteMetaData
                {
                    name = $"movimientos_rnormal_normalized_{index}",
                    rect = source.rect,
                    alignment = (int)SpriteAlignment.BottomCenter,
                    pivot = new Vector2(0.5f, 0f),
                    border = source.border
                };
            }

            targetImporter.textureType = TextureImporterType.Sprite;
            targetImporter.spriteImportMode = SpriteImportMode.Multiple;
            targetImporter.spritePixelsPerUnit = 16f;
            targetImporter.filterMode = FilterMode.Point;
            targetImporter.textureCompression = TextureImporterCompression.Uncompressed;
            targetImporter.mipmapEnabled = false;
            targetImporter.isReadable = true;
#pragma warning disable CS0618
            targetImporter.spritesheet = derivedSprites;
#pragma warning restore CS0618
            targetImporter.SaveAndReimport();

            List<Sprite> importedSprites = new List<Sprite>();
            foreach (UnityEngine.Object asset in AssetDatabase.LoadAllAssetsAtPath(MauricioDerivedPath))
            {
                if (asset is Sprite sprite) importedSprites.Add(sprite);
            }
            if (importedSprites.Count != CharacterSpriteExtractionProfile.TotalFrames)
            {
                throw new InvalidOperationException($"La hoja derivada de Mauricio importó {importedSprites.Count}/64 sprites.");
            }

            CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>($"{CharactersRoot}/mauricio.asset");
            if (character == null) throw new InvalidOperationException("No se encontró mauricio.asset.");
            character.normalMovementSprites = CharacterAnimationUtility.GetCanonicalSprites(importedSprites);

            string animationDirectory = "Assets/_Projet/Art/Animations/Characters/mauricio";
            RuntimeAnimatorController animator = CharacterPipelineEditor.BuildOutfitAnimator(
                character.characterID,
                "Normal",
                MauricioDerivedPath,
                animationDirectory,
                character);
            if (animator == null) throw new InvalidOperationException("No se pudo reconstruir el animador normal de Mauricio.");
            character.normalAnimator = animator;

            if (!TryBuildProfile(character, out CharacterSpriteExtractionProfile profile, out string profileError))
            {
                throw new InvalidOperationException($"Perfil de Mauricio inválido: {profileError}");
            }
            character.extractionProfile = profile;
            EditorUtility.SetDirty(character);
            AssetDatabase.SaveAssets();

            string qaPath = WriteNormalGridQa(character);
            Debug.Log($"[AmbientProfileRepair] MAURICIO_DERIVED_PASS: 64/64 sprites, CharacterSO y Animator relinkeados; QA pixel-exacta en {qaPath}.");
        }

        private static string WriteNormalGridQa(CharacterSO character)
        {
            Sprite[] frames = character.normalMovementSprites;
            if (frames == null || frames.Length != CharacterSpriteExtractionProfile.TotalFrames)
            {
                throw new InvalidOperationException("La QA de Mauricio requiere exactamente 64 frames.");
            }

            int cellWidth = (int)frames[0].rect.width;
            int cellHeight = (int)frames[0].rect.height;
            Texture2D output = new Texture2D(cellWidth * 4, cellHeight * 16, TextureFormat.RGBA32, false);
            Color32 background = new Color32(38, 49, 54, 255);
            Color32[] outputPixels = new Color32[output.width * output.height];
            for (int index = 0; index < outputPixels.Length; index++) outputPixels[index] = background;

            for (int frameIndex = 0; frameIndex < frames.Length; frameIndex++)
            {
                Sprite frame = frames[frameIndex];
                Rect textureRect = frame.textureRect;
                int sourceX = Mathf.RoundToInt(textureRect.x);
                int sourceY = Mathf.RoundToInt(textureRect.y);
                Color32[] framePixels = frame.texture.GetPixels32();
                int column = frameIndex % 4;
                int row = frameIndex / 4;
                int targetX = column * cellWidth;
                int targetY = output.height - ((row + 1) * cellHeight);

                for (int localY = 0; localY < cellHeight; localY++)
                {
                    for (int localX = 0; localX < cellWidth; localX++)
                    {
                        int textureX = sourceX + localX;
                        int textureY = sourceY + localY;
                        if (textureX < 0 || textureX >= frame.texture.width || textureY < 0 || textureY >= frame.texture.height) continue;
                        Color32 source = framePixels[textureY * frame.texture.width + textureX];
                        if (source.a == 0) continue;
                        outputPixels[(targetY + localY) * output.width + targetX + localX] = source;
                    }
                }

                int floorY = Mathf.Clamp(targetY + 1, 0, output.height - 1);
                for (int localX = 0; localX < cellWidth; localX++)
                {
                    outputPixels[floorY * output.width + targetX + localX] = new Color32(255, 32, 32, 255);
                }
            }

            output.SetPixels32(outputPixels);
            output.Apply(false, false);
            byte[] png = output.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(output);

            string persistentDirectory = "Assets/_Projet/Documentation/QA/Characters/Codex/20261020/Mauricio";
            string persistentPath = $"{persistentDirectory}/qa_strip_mauricio_normal.png";
            Directory.CreateDirectory(persistentDirectory);
            File.WriteAllBytes(persistentPath, png);

            string logDirectory = "Logs/CharacterAnimationQA";
            Directory.CreateDirectory(logDirectory);
            File.WriteAllBytes($"{logDirectory}/qa_strip_mauricio_normal.png", png);

            string tempDirectory = "Temp/QA_V2/mauricio";
            Directory.CreateDirectory(tempDirectory);
            File.WriteAllBytes($"{tempDirectory}/qa_strip_mauricio.png", png);
            return persistentPath;
        }

        private static List<CharacterSO> LoadEligibleCharacters()
        {
            List<CharacterSO> characters = new List<CharacterSO>();
            foreach (string guid in AssetDatabase.FindAssets("t:CharacterSO", new[] { CharactersRoot }))
            {
                CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>(AssetDatabase.GUIDToAssetPath(guid));
                if (character != null && character.canAppearAsCustomer && character.characterID != "juan")
                {
                    characters.Add(character);
                }
            }
            characters.Sort((left, right) => string.CompareOrdinal(left.characterID, right.characterID));
            return characters;
        }

        internal static bool TryBuildProfile(CharacterSO character, out CharacterSpriteExtractionProfile profile, out string error)
        {
            profile = null;
            error = null;
            Sprite firstSprite = character.normalMovementSprites[0];
            if (firstSprite == null || firstSprite.texture == null)
            {
                error = "el primer frame no posee textura.";
                return false;
            }

            int canvasWidth = (int)firstSprite.rect.width;
            int canvasHeight = (int)firstSprite.rect.height;
            if (canvasWidth <= 0 || canvasHeight <= 0)
            {
                error = $"canvas inválido {canvasWidth}x{canvasHeight}.";
                return false;
            }

            foreach (Sprite sprite in character.normalMovementSprites)
            {
                if (sprite == null || (int)sprite.rect.width != canvasWidth || (int)sprite.rect.height != canvasHeight)
                {
                    error = "los frames no comparten un canvas uniforme.";
                    return false;
                }
            }

            string profilePath = $"{ProfilesRoot}/{character.characterID}_sprite_profile.asset";
            profile = AssetDatabase.LoadAssetAtPath<CharacterSpriteExtractionProfile>(profilePath);
            bool isNewProfile = profile == null;
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CharacterSpriteExtractionProfile>();
                AssetDatabase.CreateAsset(profile, profilePath);
            }

            if (!isNewProfile && profile.frameRects != null && profile.frameRects.Length >= character.normalMovementSprites.Length)
            {
                bool geometryChanged = profile.normalizedCanvasWidth != canvasWidth || profile.normalizedCanvasHeight != canvasHeight;
                profile.normalizedCanvasWidth = canvasWidth;
                profile.normalizedCanvasHeight = canvasHeight;
                if (profile.baselineY <= 0f)
                {
                    profile.baselineY = 1f;
                }
                if (geometryChanged)
                {
                    profile.validationStatus = ProfileValidationStatus.NeedsReview;
                }
                profile.ambientEligible = true;
                EditorUtility.SetDirty(profile);
                return true;
            }

            Texture2D texture = firstSprite.texture;
            int frameCount = character.normalMovementSprites.Length;
            RectInt[] frameRects = new RectInt[frameCount];
            RectInt[] contentBounds = new RectInt[frameCount];
            Vector2[] offsets = new Vector2[frameCount];
            List<int> contentHeights = new List<int>(frameCount);
            List<int> contentWidths = new List<int>(frameCount);
            List<int> baselines = new List<int>(frameCount);
            Color32[] pixels = null;

            if (texture.isReadable)
            {
                pixels = texture.GetPixels32();
            }

            for (int index = 0; index < frameCount; index++)
            {
                Sprite sprite = character.normalMovementSprites[index];
                Rect rect = sprite.rect;
                RectInt sourceRect = new RectInt(
                    Mathf.RoundToInt(rect.x),
                    Mathf.RoundToInt(rect.y),
                    canvasWidth,
                    canvasHeight);
                frameRects[index] = sourceRect;
                contentBounds[index] = pixels != null
                    ? FindContentBounds(pixels, texture.width, texture.height, sourceRect)
                    : new RectInt(0, 0, canvasWidth, canvasHeight);

                RectInt bounds = contentBounds[index];
                contentWidths.Add(bounds.width);
                contentHeights.Add(bounds.height);
                baselines.Add(bounds.y);
            }

            contentWidths.Sort();
            contentHeights.Sort();
            baselines.Sort();

            profile.characterID = character.characterID;
            profile.sourceTexture = texture;
            profile.sourceWidth = texture.width;
            profile.sourceHeight = texture.height;
            profile.frameRects = frameRects;
            profile.frameContentBounds = contentBounds;
            profile.frameOffsets = offsets;
            profile.normalizedCanvasWidth = canvasWidth;
            profile.normalizedCanvasHeight = canvasHeight;
            profile.bodyReferenceWidth = Median(contentWidths);
            profile.bodyReferenceHeight = Median(contentHeights);
            profile.baselineY = Mathf.Clamp(Median(baselines), 1f, Mathf.Max(1f, canvasHeight - 1f));
            profile.visualScaleCorrection = 1f;
            profile.globalVisualOffset = Vector2.zero;
            profile.validationStatus = ProfileValidationStatus.NeedsReview;
            profile.ambientEligible = true;
            profile.columnCuts = BuildCuts(4, canvasWidth);
            profile.rowCuts = BuildCuts(16, canvasHeight);
            EditorUtility.SetDirty(profile);
            return true;
        }

        private static RectInt FindContentBounds(Color32[] pixels, int textureWidth, int textureHeight, RectInt rect)
        {
            int minX = rect.width;
            int minY = rect.height;
            int maxX = -1;
            int maxY = -1;

            for (int localY = 0; localY < rect.height; localY++)
            {
                int sourceY = rect.y + localY;
                if (sourceY < 0 || sourceY >= textureHeight) continue;

                for (int localX = 0; localX < rect.width; localX++)
                {
                    int sourceX = rect.x + localX;
                    if (sourceX < 0 || sourceX >= textureWidth) continue;
                    if (pixels[sourceY * textureWidth + sourceX].a == 0) continue;

                    minX = Math.Min(minX, localX);
                    minY = Math.Min(minY, localY);
                    maxX = Math.Max(maxX, localX);
                    maxY = Math.Max(maxY, localY);
                }
            }

            return maxX >= minX && maxY >= minY
                ? new RectInt(minX, minY, maxX - minX + 1, maxY - minY + 1)
                : new RectInt(0, 0, rect.width, rect.height);
        }

        private static int[] BuildCuts(int count, int cellSize)
        {
            int[] cuts = new int[count + 1];
            for (int index = 0; index <= count; index++) cuts[index] = index * cellSize;
            return cuts;
        }

        private static float Median(List<int> values)
        {
            if (values.Count == 0) return 0f;
            int middle = values.Count / 2;
            return values.Count % 2 == 0
                ? (values[middle - 1] + values[middle]) * 0.5f
                : values[middle];
        }
    }
}
#endif
