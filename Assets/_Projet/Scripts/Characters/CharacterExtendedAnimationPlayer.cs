using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Reproduce acciones Extended sobre el SpriteRenderer existente sin reemplazar
    /// el Animator canónico. Al terminar la interacción restaura el Animator normal.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterExtendedAnimationPlayer : MonoBehaviour
    {
        private static readonly HashSet<string> MissingExtendedWarnings = new HashSet<string>();

        private SpriteRenderer targetRenderer;
        private Animator targetAnimator;
        private CharacterExtendedAnimationSetSO animationSet;
        private Coroutine loopRoutine;
        private bool animatorWasEnabled;
        private bool overridingAnimator;

        public bool IsAvailable => animationSet != null && targetRenderer != null;

        public void Bind(string characterId, SpriteRenderer renderer, Animator animator)
        {
            StopAndRestoreAnimator();
            targetRenderer = renderer != null ? renderer : GetComponentInChildren<SpriteRenderer>();
            targetAnimator = animator != null ? animator : GetComponent<Animator>();
            animationSet = string.IsNullOrWhiteSpace(characterId)
                ? null
                : Resources.Load<CharacterExtendedAnimationSetSO>(
                    "CharacterExtendedAnimations/" + characterId);

            if (!string.IsNullOrWhiteSpace(characterId) && animationSet == null &&
                MissingExtendedWarnings.Add(characterId))
            {
                Debug.LogWarning(
                    $"[CharacterExtendedAnimationPlayer] No se encontró hoja Extended para el personaje '{characterId}'. " +
                    "Se omite la animación extendida para este personaje.");
            }
        }

        public IEnumerator PlayOneShot(
            CharacterExtendedAction action, CharacterDirection direction, bool holdLastFrame)
        {
            if (!IsAvailable) yield break;
            StopLoopOnly();
            BeginOverride();
            Sprite[] frames = animationSet.GetFrames(action, direction);
            float secondsPerFrame = 1f / GetFramesPerSecond(action);
            for (int i = 0; i < frames.Length; i++)
            {
                if (frames[i] != null) targetRenderer.sprite = frames[i];
                yield return new WaitForSeconds(secondsPerFrame);
            }

            if (!holdLastFrame)
                StopAndRestoreAnimator();
        }

        public void PlayLoop(CharacterExtendedAction action, CharacterDirection direction)
        {
            if (!IsAvailable) return;
            StopLoopOnly();
            BeginOverride();
            loopRoutine = StartCoroutine(LoopRoutine(action, direction));
        }

        public void ShowFinalFrame(CharacterExtendedAction action, CharacterDirection direction)
        {
            if (!IsAvailable) return;
            StopLoopOnly();
            BeginOverride();
            Sprite[] frames = animationSet.GetFrames(action, direction);
            if (frames.Length > 0 && frames[frames.Length - 1] != null)
                targetRenderer.sprite = frames[frames.Length - 1];
        }

        public void StopAndRestoreAnimator()
        {
            StopLoopOnly();
            if (overridingAnimator && targetAnimator != null)
                targetAnimator.enabled = animatorWasEnabled;
            overridingAnimator = false;
        }

        public static CharacterDirection DirectionFromChairRotation(int rotationDegrees)
        {
            int normalized = ((rotationDegrees % 360) + 360) % 360;
            switch (normalized)
            {
                case 90: return CharacterDirection.Right;
                case 180: return CharacterDirection.Up;
                case 270: return CharacterDirection.Left;
                default: return CharacterDirection.Down;
            }
        }

        private IEnumerator LoopRoutine(CharacterExtendedAction action, CharacterDirection direction)
        {
            Sprite[] frames = animationSet.GetFrames(action, direction);
            if (frames.Length == 0) yield break;
            float secondsPerFrame = 1f / GetFramesPerSecond(action);
            int frame = 0;
            while (true)
            {
                Sprite sprite = frames[frame % frames.Length];
                if (sprite != null) targetRenderer.sprite = sprite;
                frame++;
                yield return new WaitForSeconds(secondsPerFrame);
            }
        }

        private void BeginOverride()
        {
            if (overridingAnimator) return;
            animatorWasEnabled = targetAnimator != null && targetAnimator.enabled;
            if (targetAnimator != null) targetAnimator.enabled = false;
            overridingAnimator = true;
        }

        private void StopLoopOnly()
        {
            if (loopRoutine == null) return;
            StopCoroutine(loopRoutine);
            loopRoutine = null;
        }

        private static float GetFramesPerSecond(CharacterExtendedAction action)
        {
            switch (action)
            {
                case CharacterExtendedAction.Jump: return 10f;
                case CharacterExtendedAction.Sit: return 8f;
                default: return 6f;
            }
        }

        private void OnDisable()
        {
            StopAndRestoreAnimator();
        }
    }
}
