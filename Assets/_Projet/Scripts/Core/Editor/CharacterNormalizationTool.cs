#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Herramienta reproducible del proyecto para la sincronización y regeneración
    /// de clips de animación y metadatos de hojas con mapeo personalizado (Fase 7.UI.C.1D/E).
    /// </summary>
    public static class CharacterNormalizationTool
    {
        private const string AnimationsRoot = "Assets/_Projet/Art/Animations/Characters";
        private const string CharactersResourcesRoot = "Assets/_Projet/Resources/Characters";

        [MenuItem("Tools/Villa del Chef/Characters/3. Rebuild Verified Character Clips & Assets", priority = 22)]
        public static void RebuildVerifiedClipsAndAssets()
        {
            Debug.Log("<color=cyan><b>[CharacterNormalizationTool] Iniciando sincronización de clips y CharacterSO de Alex y Andrés Arica...</b></color>");

            SyncCharacter("alex");
            SyncCharacter("andres_arica");

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("<color=green><b>[CharacterNormalizationTool] Sincronización completada exitosamente.</b></color>");
        }

        private static void SyncCharacter(string characterID)
        {
            string soPath = $"{CharactersResourcesRoot}/{characterID}.asset";
            CharacterSO charSO = AssetDatabase.LoadAssetAtPath<CharacterSO>(soPath);
            if (charSO == null)
            {
                Debug.LogError($"[CharacterNormalizationTool] No se encontró CharacterSO en {soPath}");
                return;
            }

            string normalFolder = $"{AnimationsRoot}/{characterID}/Normal";
            if (!Directory.Exists(normalFolder)) Directory.CreateDirectory(normalFolder);

            // Reconstruir clips de Normal utilizando estrictamente las secuencias y frames declarados
            BuildClip(charSO, $"{normalFolder}/Idle_Down.anim", CharacterAction.Idle, CharacterDirection.Down, 6f, true);
            BuildClip(charSO, $"{normalFolder}/Walk_Down.anim", CharacterAction.Walk, CharacterDirection.Down, 8f, true);
            BuildClip(charSO, $"{normalFolder}/Idle_Up.anim", CharacterAction.Idle, CharacterDirection.Up, 6f, true);
            BuildClip(charSO, $"{normalFolder}/Walk_Up.anim", CharacterAction.Walk, CharacterDirection.Up, 8f, true);
            BuildClip(charSO, $"{normalFolder}/Idle_Left.anim", CharacterAction.Idle, CharacterDirection.Left, 6f, true);
            BuildClip(charSO, $"{normalFolder}/Walk_Left.anim", CharacterAction.Walk, CharacterDirection.Left, 8f, true);
            BuildClip(charSO, $"{normalFolder}/Idle_Right.anim", CharacterAction.Idle, CharacterDirection.Right, 6f, true);
            BuildClip(charSO, $"{normalFolder}/Walk_Right.anim", CharacterAction.Walk, CharacterDirection.Right, 8f, true);

            BuildClip(charSO, $"{normalFolder}/Cook_Down.anim", CharacterAction.Cook, CharacterDirection.Down, 8f, true);
            BuildClip(charSO, $"{normalFolder}/Cook_Up.anim", CharacterAction.Cook, CharacterDirection.Up, 8f, true);
            BuildClip(charSO, $"{normalFolder}/Cook_Left.anim", CharacterAction.Cook, CharacterDirection.Left, 8f, true);
            BuildClip(charSO, $"{normalFolder}/Cook_Right.anim", CharacterAction.Cook, CharacterDirection.Right, 8f, true);

            BuildClip(charSO, $"{normalFolder}/Think.anim", CharacterAction.Think, CharacterDirection.Down, 6f, true);
            BuildClip(charSO, $"{normalFolder}/Pickup.anim", CharacterAction.Pickup, CharacterDirection.Down, 8f, false);
            BuildClip(charSO, $"{normalFolder}/Carry_Serve.anim", CharacterAction.CarryServe, CharacterDirection.Down, 8f, true);
            BuildClip(charSO, $"{normalFolder}/Celebrate.anim", CharacterAction.Celebrate, CharacterDirection.Down, 8f, false);

            Debug.Log($"[CharacterNormalizationTool] Clips de {characterID} Normal sincronizados.");
        }

        private static void BuildClip(CharacterSO charSO, string clipPath, CharacterAction action, CharacterDirection direction, float fps, bool loop)
        {
            AnimationClip clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);
            bool isNew = false;
            if (clip == null)
            {
                clip = new AnimationClip();
                isNew = true;
            }

            clip.frameRate = fps;
            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = loop;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            EditorCurveBinding binding = new EditorCurveBinding
            {
                type = typeof(SpriteRenderer),
                path = "",
                propertyName = "m_Sprite"
            };

            Sprite[] frames = charSO.GetActionFrames(action, direction);
            if (frames == null || frames.Length == 0)
            {
                // Limpiar curva para secuencias ausentes
                AnimationUtility.SetObjectReferenceCurve(clip, binding, new ObjectReferenceKeyframe[0]);
            }
            else
            {
                ObjectReferenceKeyframe[] keyframes = new ObjectReferenceKeyframe[frames.Length];
                float duration = 1f / fps;
                for (int i = 0; i < frames.Length; i++)
                {
                    keyframes[i] = new ObjectReferenceKeyframe
                    {
                        time = i * duration,
                        value = frames[i]
                    };
                }
                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            }

            if (isNew)
            {
                AssetDatabase.CreateAsset(clip, clipPath);
            }
            else
            {
                EditorUtility.SetDirty(clip);
            }
        }
    }
}
#endif
