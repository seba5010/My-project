#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Imports and links the non-destructive canonical character sheets built
    /// by Tools/reconstruct_character_frames.py. Source Friends art is never
    /// modified by this pipeline. The generated layer remains rebuildable at any time.
    /// </summary>
    [InitializeOnLoad]
    public static class UniversalCharacterReconstructionEditor
    {
        private const string GeneratedRoot = "Assets/_Projet/Generated/CharacterSprites";
        private const string CharacterRoot = "Assets/_Projet/Resources/Characters";
        private const string AnimationRoot = "Assets/_Projet/Art/Animations/Characters";
        private const string QaRoot = "Assets/_Projet/Documentation/QA/Characters/Codex/20261025";
        private static readonly string MarkerPath = Path.Combine(
            Directory.GetParent(Application.dataPath).FullName,
            "Logs", "CharacterReconstruction", "run_character_reconstruction.marker");
        private const int CellSize = 128;
        private const int Columns = 4;
        private const int Rows = 16;
        private static readonly string[] MerchantIds =
        {
            "amelia", "bruno", "elena", "lucas", "marina", "sofia", "tomas"
        };

        private static readonly string[] ExpectedClips =
        {
            "Idle_Down", "Walk_Down", "Idle_Up", "Walk_Up",
            "Idle_Left", "Walk_Left", "Idle_Right", "Walk_Right",
            "Cook_Down", "Cook_Up", "Cook_Left", "Cook_Right",
            "Think", "Pickup", "Carry_Serve", "Celebrate"
        };

        static UniversalCharacterReconstructionEditor()
        {
            EditorApplication.delayCall += TryRunMarker;
        }

        private static void TryRunMarker()
        {
            if (!File.Exists(MarkerPath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorApplication.delayCall += TryRunMarker;
                return;
            }

            File.Delete(MarkerPath);
            try
            {
                RebuildAndValidate();
            }
            catch (Exception exception)
            {
                Directory.CreateDirectory("Logs/CharacterReconstruction");
                File.WriteAllText("Logs/CharacterReconstruction/last_run.txt", "FAILED\n" + exception);
                Debug.LogException(exception);
            }
        }

        [MenuItem("Tools/Villa del Chef/Characters/Reconstruct All Canonical Character Assets", priority = 24)]
        public static void RebuildAndValidate()
        {
            RebuildAndValidate(null);
        }

        [MenuItem("Tools/Villa del Chef/Characters/Reconstruct Merchant Character Assets", priority = 25)]
        public static void RebuildMerchantsAndValidate()
        {
            RebuildAndValidate(MerchantIds);
        }

        [MenuItem("Tools/Villa del Chef/Characters/Calibrate Extended Character Sheets", priority = 26)]
        public static void CalibrateExtendedSheets()
        {
            if (!Directory.Exists(GeneratedRoot)) return;
            string[] charDirs = Directory.GetDirectories(GeneratedRoot);
            int calibrated = 0;
            foreach (string charDir in charDirs.OrderBy(d => Path.GetFileName(d), StringComparer.Ordinal))
            {
                string id = Path.GetFileName(charDir);
                string path = $"{GeneratedRoot}/{id}/Extended/movimientos_extended_reconstructed.png";
                if (File.Exists(path))
                {
                    ConfigureCanonicalSheet(path);
                    Debug.Log($"[UniversalCharacterReconstructionEditor] Hoja extendida calibrada canónicamente: {path}");
                    calibrated++;
                }
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"<color=green><b>=== CALIBRACIÓN EXTENDIDA FINALIZADA: {calibrated} HOJAS CANÓNICAS CONFIGURADAS ===</b></color>");
        }

        private static void RebuildAndValidate(IReadOnlyCollection<string> requestedIds)
        {
            bool merchantOnly = requestedIds != null;
            string[] ids = merchantOnly
                ? requestedIds.Where(id => File.Exists(NormalSheet(id))).OrderBy(id => id, StringComparer.Ordinal).ToArray()
                : Directory.GetDirectories(GeneratedRoot)
                    .Select(Path.GetFileName)
                    .Where(id => File.Exists(NormalSheet(id)))
                    .OrderBy(id => id, StringComparer.Ordinal)
                    .ToArray();

            var characters = new List<CharacterSO>();
            var validation = new List<string>
            {
                "character,outfit,sheet,spriteCount,clipCount,keyframeCount,status"
            };

            foreach (string id in ids)
            {
                CharacterSO character = AssetDatabase.LoadAssetAtPath<CharacterSO>($"{CharacterRoot}/{id}.asset");
                if (character == null)
                {
                    validation.Add($"{id},-,{NormalSheet(id)},0,0,0,FAIL_MISSING_CHARACTER_SO");
                    continue;
                }

                character.usesCustomLayout = false;
                character.customActionSequences.Clear();
                character.enableChibiMoldFallback = false;

                string animationDirectory = $"{AnimationRoot}/{id}";
                Directory.CreateDirectory(animationDirectory);

                character.normalAnimator = ImportAndBuild(
                    character, id, "Normal", NormalSheet(id), animationDirectory,
                    sprites => character.normalMovementSprites = sprites, validation);

                string namedAlias = NamedNormalSheet(id);
                if (File.Exists(namedAlias))
                {
                    ConfigureCanonicalSheet(namedAlias);
                    Sprite[] aliasSprites = LoadCanonicalSprites(namedAlias);
                    ValidateSheetImport(id, "NormalAlias", namedAlias, aliasSprites, validation);
                }

                string blackSheet = Sheet(id, "rnchef");
                if (File.Exists(blackSheet))
                {
                    character.blackChefAnimator = ImportAndBuild(
                        character, id, "ChefBlack", blackSheet, animationDirectory, null, validation);
                }

                string whiteSheet = Sheet(id, "rbchef");
                if (File.Exists(whiteSheet))
                {
                    character.whiteChefAnimator = ImportAndBuild(
                        character, id, "ChefWhite", whiteSheet, animationDirectory, null, validation);
                }

                EditorUtility.SetDirty(character);
                characters.Add(character);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            if (!merchantOnly)
            {
                foreach (CharacterSO character in characters)
                {
                    var strip = new VillaDelChef.EditorTools.CharacterAnimationStripQA(character);
                    strip.WriteAndDispose();
                }
            }

            string qaRoot = merchantOnly
                ? "Assets/_Projet/Documentation/QA/Characters/Merchants/20261028"
                : QaRoot;
            Directory.CreateDirectory(qaRoot);
            string validationPath = $"{qaRoot}/unity_relink_validation.csv";
            File.WriteAllLines(validationPath, validation);
            bool passed = validation.Skip(1).All(line => line.EndsWith(",PASS", StringComparison.Ordinal));

            Directory.CreateDirectory("Logs/CharacterReconstruction");
            File.WriteAllText(
                "Logs/CharacterReconstruction/last_run.txt",
                $"{(passed ? "PASS" : "FAIL")}\ncharacters={characters.Count}\nrows={validation.Count - 1}\nqa={validationPath}\n");

            AssetDatabase.Refresh();
            if (!passed)
            {
                throw new InvalidOperationException($"Character reconstruction validation failed. See {validationPath}.");
            }

            Debug.Log($"<color=green><b>[CharacterReconstruction] PASS: {characters.Count} personajes reconstruidos y auditados.</b></color>");
        }

        private static void ValidateSheetImport(
            string id,
            string outfit,
            string sheetPath,
            Sprite[] sprites,
            List<string> rows)
        {
            TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            bool pass = sprites.Length == 64 &&
                        importer != null &&
                        importer.textureType == TextureImporterType.Sprite &&
                        importer.spriteImportMode == SpriteImportMode.Multiple &&
                        Mathf.Approximately(importer.spritePixelsPerUnit, 16f) &&
                        importer.filterMode == FilterMode.Point &&
                        importer.textureCompression == TextureImporterCompression.Uncompressed &&
                        !importer.mipmapEnabled;
            rows.Add(string.Join(",", id, outfit, sheetPath, sprites.Length, 0, 0, pass ? "PASS" : "FAIL"));
        }

        private static RuntimeAnimatorController ImportAndBuild(
            CharacterSO character,
            string id,
            string outfit,
            string sheetPath,
            string animationDirectory,
            Action<Sprite[]> assignSprites,
            List<string> validation)
        {
            ConfigureCanonicalSheet(sheetPath);
            Sprite[] sprites = LoadCanonicalSprites(sheetPath);
            assignSprites?.Invoke(sprites);

            RuntimeAnimatorController controller = CharacterPipelineEditor.BuildOutfitAnimator(
                id, outfit, sheetPath, animationDirectory, character);
            ValidateOutfit(id, outfit, sheetPath, sprites, controller, validation);
            return controller;
        }

        private static void ConfigureCanonicalSheet(string assetPath)
        {
            AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                throw new InvalidOperationException("TextureImporter missing for " + assetPath);
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
            string baseName = Path.GetFileNameWithoutExtension(assetPath);
            var metadata = new SpriteMetaData[Columns * Rows];
            for (int visualRow = 0; visualRow < Rows; visualRow++)
            {
                for (int column = 0; column < Columns; column++)
                {
                    int index = visualRow * Columns + column;
                    metadata[index] = new SpriteMetaData
                    {
                        name = $"{baseName}_{index:D2}",
                        rect = new Rect(column * CellSize, (Rows - 1 - visualRow) * CellSize, CellSize, CellSize),
                        alignment = (int)SpriteAlignment.BottomCenter,
                        pivot = new Vector2(0.5f, 0f)
                    };
                }
            }

#pragma warning disable CS0618
            importer.spritesheet = metadata;
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }

        private static Sprite[] LoadCanonicalSprites(string path)
        {
            Sprite[] sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
            Sprite[] canonical = CharacterAnimationUtility.GetCanonicalSprites(sprites);
            if (canonical.Length != 64 || canonical.Any(sprite => sprite == null))
            {
                throw new InvalidOperationException($"{path} did not import as 64 non-null sprites.");
            }
            return canonical;
        }

        private static void ValidateOutfit(
            string id,
            string outfit,
            string sheetPath,
            Sprite[] sprites,
            RuntimeAnimatorController controller,
            List<string> rows)
        {
            int clipCount = 0;
            int keyframeCount = 0;
            bool pass = sprites.Length == 64 && controller != null;
            var clips = controller != null ? controller.animationClips : Array.Empty<AnimationClip>();
            foreach (string expected in ExpectedClips)
            {
                AnimationClip clip = clips.FirstOrDefault(item => item.name == expected);
                if (clip == null)
                {
                    pass = false;
                    continue;
                }

                clipCount++;
                EditorCurveBinding binding = AnimationUtility.GetObjectReferenceCurveBindings(clip)
                    .FirstOrDefault(item => item.propertyName == "m_Sprite");
                ObjectReferenceKeyframe[] keys = AnimationUtility.GetObjectReferenceCurve(clip, binding);
                if (keys == null || keys.Length != 4)
                {
                    pass = false;
                    continue;
                }

                keyframeCount += keys.Length;
                foreach (ObjectReferenceKeyframe key in keys)
                {
                    if (!(key.value is Sprite sprite) || AssetDatabase.GetAssetPath(sprite) != sheetPath)
                    {
                        pass = false;
                    }
                }
            }

            TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            pass &= importer != null &&
                    importer.textureType == TextureImporterType.Sprite &&
                    importer.spriteImportMode == SpriteImportMode.Multiple &&
                    Mathf.Approximately(importer.spritePixelsPerUnit, 16f) &&
                    importer.filterMode == FilterMode.Point &&
                    importer.textureCompression == TextureImporterCompression.Uncompressed &&
                    !importer.mipmapEnabled;

            rows.Add(string.Join(",", id, outfit, sheetPath, sprites.Length, clipCount, keyframeCount, pass ? "PASS" : "FAIL"));
        }

        private static string NormalSheet(string id) => Sheet(id, "rnormal");
        private static string NamedNormalSheet(string id) =>
            $"{GeneratedRoot}/{id}/movimientos_{id}_rnormal_reconstructed.png";
        private static string Sheet(string id, string suffix) =>
            $"{GeneratedRoot}/{id}/movimientos_{suffix}_reconstructed.png";
    }
}
#endif
