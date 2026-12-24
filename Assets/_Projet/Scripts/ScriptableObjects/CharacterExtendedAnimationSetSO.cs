using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;

namespace VillaDelChef.ScriptableObjects
{
    [CreateAssetMenu(
        fileName = "CharacterExtendedAnimationSet",
        menuName = "VillaDelChef/Characters/Extended Animation Set")]
    public sealed class CharacterExtendedAnimationSetSO : ScriptableObject
    {
        private static readonly HashSet<CharacterExtendedAnimationSetSO> InvalidFrameLengthWarnings = new HashSet<CharacterExtendedAnimationSetSO>();

        [SerializeField] private string characterID;
        [SerializeField] private Texture2D sourceSheet;
        [SerializeField] private Sprite[] frames = new Sprite[0];
        [SerializeField] private AnimationClip[] clips = new AnimationClip[0];

        public string CharacterID => characterID;
        public Texture2D SourceSheet => sourceSheet;
        public Sprite[] Frames => frames;
        public AnimationClip[] Clips => clips;

        public Sprite[] GetFrames(CharacterExtendedAction action, CharacterDirection direction)
        {
            if (frames == null || frames.Length != CharacterExtendedAnimationUtility.TotalFrames)
            {
                if (frames != null && InvalidFrameLengthWarnings.Add(this))
                {
                    Debug.LogWarning(
                        $"[CharacterExtendedAnimationSetSO] '{name}' (characterID='{characterID}') tiene {frames.Length} frames; se esperaban {CharacterExtendedAnimationUtility.TotalFrames}.",
                        this);
                }

                return new Sprite[0];
            }

            int start = CharacterExtendedAnimationUtility.GetStartFrame(action, direction);
            return new[] { frames[start], frames[start + 1], frames[start + 2], frames[start + 3] };
        }

        public AnimationClip GetClip(CharacterExtendedAction action, CharacterDirection direction)
        {
            int row = CharacterExtendedAnimationUtility.GetRow(action, direction);
            return clips != null && row >= 0 && row < clips.Length ? clips[row] : null;
        }
    }
}
