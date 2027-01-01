#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Importador aditivo para las hojas Extended 4x16. No modifica CharacterSO,
    /// Animators canónicos ni las hojas movimientos_rnormal existentes.
    /// </summary>
    public static class CharacterExtendedAnimationImporter
    {
        public static readonly string[] CharacterIds =
        {
            "alex", "amaro", "andrea", "andres_arica", "bastian", "belial",
            "benja_bacaba", "camilo", "carlos", "conny", "dafne", "dana",
            "diego_serena", "diego_vallenar", "duvan", "erin", "gabriel", "jerry", "jorge", "juan",
            "luis", "luis_oscar",
            "mario", "maty_hermano", "mauricio", "millaray", "nico", "nikol",
            "reinaldo",
            "rafa", "seba", "sebas", "tori", "valentin", "yisus", "zack"
        };

        public const string ResourcesRoot = "Assets/_Projet/Resources/CharacterExtendedAnimations";
        private const int CellSize = 128;

        [MenuItem("Tools/Villa del Chef/Characters/Import Extended Sit Jump Eat Talk", priority = 29)]
        public static void ImportAll()
        {
            EnsureFolder(ResourcesRoot);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            int imported = 0;
            foreach (string characterId in CharacterIds)
            {
                ImportCharacter(characterId);
                imported++;
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[CharacterExtendedAnimationImporter] PASS: {imported} personajes, " +
                      $"{imported * CharacterExtendedAnimationUtility.TotalFrames} sprites y " +
                      $"{imported * CharacterExtendedAnimationUtility.Rows} clips importados.");
        }

        public static CharacterExtendedAnimationSetSO ImportCharacter(string characterId)
        {
            string extendedRoot = $"Assets/_Projet/Generated/CharacterSprites/{characterId}/Extended";
            string sheetPath = $"{extendedRoot}/movimientos_extended_reconstructed.png";
            string clipsRoot = $"{extendedRoot}/Animations";
            if (!File.Exists(sheetPath))
                throw new FileNotFoundException($"No existe la hoja Extended de {characterId}.", sheetPath);

            EnsureFolder(extendedRoot);
            EnsureFolder(clipsRoot);
            ConfigureAndSliceSheet(characterId, sheetPath);

            Texture2D sheet = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            if (sheet == null || sheet.width != CharacterExtendedAnimationUtility.Columns * CellSize ||
                sheet.height != CharacterExtendedAnimationUtility.Rows * CellSize)
            {
                throw new InvalidOperationException(
                    $"{characterId}: se esperaba 512x2048 y se obtuvo " +
                    $"{sheet?.width ?? 0}x{sheet?.height ?? 0}.");
            }

            Dictionary<string, Sprite> spritesByName = AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .ToDictionary(sprite => sprite.name, sprite => sprite, StringComparer.Ordinal);
            Sprite[] frames = new Sprite[CharacterExtendedAnimationUtility.TotalFrames];
            AnimationClip[] clips = new AnimationClip[CharacterExtendedAnimationUtility.Rows];

            foreach (CharacterExtendedAction action in Enum.GetValues(typeof(CharacterExtendedAction)))
            {
                foreach (CharacterDirection direction in Enum.GetValues(typeof(CharacterDirection)))
                {
                    int row = CharacterExtendedAnimationUtility.GetRow(action, direction);
                    int start = row * CharacterExtendedAnimationUtility.Columns;
                    List<Sprite> rowFrames = new List<Sprite>(CharacterExtendedAnimationUtility.Columns);
                    for (int column = 0; column < CharacterExtendedAnimationUtility.Columns; column++)
                    {
                        string spriteName = SpriteName(characterId, action, direction, column);
                        if (!spritesByName.TryGetValue(spriteName, out Sprite sprite) || sprite == null)
                            throw new InvalidOperationException($"{characterId}: falta el sprite {spriteName}.");
                        frames[start + column] = sprite;
                        rowFrames.Add(sprite);
                    }

                    string stateName = CharacterExtendedAnimationUtility.GetStateName(action, direction);
                    string clipPath = $"{clipsRoot}/{characterId}_{stateName}.anim";
                    clips[row] = BuildClip(clipPath, rowFrames, action);
                }
            }

            string assetPath = $"{ResourcesRoot}/{characterId}.asset";
            CharacterExtendedAnimationSetSO set =
                AssetDatabase.LoadAssetAtPath<CharacterExtendedAnimationSetSO>(assetPath);
            if (set == null)
            {
                set = ScriptableObject.CreateInstance<CharacterExtendedAnimationSetSO>();
                AssetDatabase.CreateAsset(set, assetPath);
            }

            SerializedObject serializedSet = new SerializedObject(set);
            serializedSet.FindProperty("characterID").stringValue = characterId;
            serializedSet.FindProperty("sourceSheet").objectReferenceValue = sheet;
            SetObjectArray(serializedSet.FindProperty("frames"), frames);
            SetObjectArray(serializedSet.FindProperty("clips"), clips);
            serializedSet.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(set);
            return set;
        }

        private static void ConfigureAndSliceSheet(string characterId, string sheetPath)
        {
            AssetDatabase.ImportAsset(sheetPath, ImportAssetOptions.ForceSynchronousImport);
            TextureImporter importer = AssetImporter.GetAtPath(sheetPath) as TextureImporter;
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(sheetPath);
            if (importer == null || texture == null)
                throw new InvalidOperationException($"{characterId}: no se pudo abrir el importador de {sheetPath}.");
            if (texture.width != 512 || texture.height != 2048)
                throw new InvalidOperationException($"{characterId}: dimensiones inválidas {texture.width}x{texture.height}.");

            SpriteMetaData[] slices = new SpriteMetaData[CharacterExtendedAnimationUtility.TotalFrames];
            foreach (CharacterExtendedAction action in Enum.GetValues(typeof(CharacterExtendedAction)))
            {
                foreach (CharacterDirection direction in Enum.GetValues(typeof(CharacterDirection)))
                {
                    int row = CharacterExtendedAnimationUtility.GetRow(action, direction);
                    for (int column = 0; column < CharacterExtendedAnimationUtility.Columns; column++)
                    {
                        int index = row * CharacterExtendedAnimationUtility.Columns + column;
                        slices[index] = new SpriteMetaData
                        {
                            name = SpriteName(characterId, action, direction, column),
                            rect = new Rect(column * CellSize,
                                texture.height - ((row + 1) * CellSize), CellSize, CellSize),
                            alignment = (int)SpriteAlignment.BottomCenter,
                            pivot = new Vector2(0.5f, 0f)
                        };
                    }
                }
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = 16f;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.wrapMode = TextureWrapMode.Clamp;
#pragma warning disable CS0618
            importer.spritesheet = slices;
#pragma warning restore CS0618
            importer.SaveAndReimport();
        }

        private static AnimationClip BuildClip(
            string clipPath, IReadOnlyList<Sprite> sprites, CharacterExtendedAction action)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            if (clip == null)
            {
                clip = new AnimationClip();
                AssetDatabase.CreateAsset(clip, clipPath);
            }

            foreach (EditorCurveBinding binding in AnimationUtility.GetCurveBindings(clip))
                AnimationUtility.SetEditorCurve(clip, binding, null);
            foreach (EditorCurveBinding binding in AnimationUtility.GetObjectReferenceCurveBindings(clip))
                AnimationUtility.SetObjectReferenceCurve(clip, binding, null);

            float fps = action == CharacterExtendedAction.Jump ? 10f :
                action == CharacterExtendedAction.Sit ? 8f : 6f;
            clip.frameRate = fps;
            ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[sprites.Count];
            for (int i = 0; i < sprites.Count; i++)
            {
                keyframes[i] = new ObjectReferenceKeyframe
                {
                    time = i / fps,
                    value = sprites[i]
                };
            }

            EditorCurveBinding spriteBinding = new EditorCurveBinding
            {
                path = string.Empty,
                type = typeof(SpriteRenderer),
                propertyName = "m_Sprite"
            };
            AnimationUtility.SetObjectReferenceCurve(clip, spriteBinding, keyframes);
            AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = action == CharacterExtendedAction.Eat ||
                                action == CharacterExtendedAction.Talk;
            AnimationUtility.SetAnimationClipSettings(clip, settings);
            EditorUtility.SetDirty(clip);
            return clip;
        }

        private static string SpriteName(
            string characterId, CharacterExtendedAction action,
            CharacterDirection direction, int column)
        {
            return $"{characterId}_{action}_{direction}_{column:D2}".ToLowerInvariant();
        }

        private static void SetObjectArray<T>(SerializedProperty property, IReadOnlyList<T> values)
            where T : UnityEngine.Object
        {
            property.arraySize = values.Count;
            for (int i = 0; i < values.Count; i++)
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }

        private static void EnsureFolder(string assetPath)
        {
            string[] parts = assetPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = current + "/" + parts[i];
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
#endif
