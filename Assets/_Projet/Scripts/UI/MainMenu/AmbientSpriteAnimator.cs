using System;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Animador por software liviano para sprites en UnityEngine.UI.Image del Living Main Menu.
    /// Resuelve el desacople entre componentes Animator (diseñados para SpriteRenderer) y elementos UI.
    /// Gestiona estados, temporizadores de frames, FPS específicos y bucles sin allocations en Update.
    /// </summary>
    public class AmbientSpriteAnimator : MonoBehaviour
    {
        [Header("Target Component")]
        [SerializeField] private Image targetImage;

        [Header("Configurable FPS")]
        public float idleFps = 4f;
        public float walkFps = 8f;
        public float thinkFps = 5f;
        public float celebrateFps = 8f;
        public float cookFps = 6f;
        public float pickupFps = 8f;
        public float carryServeFps = 8f;

        private CharacterSO currentCharacter;
        private AmbientAnimationState currentState = AmbientAnimationState.IdleDown;
        private Sprite[] currentFrames;
        private int currentFrameIndex = 0;
        private float frameTimer = 0f;
        private float currentFps = 4f;
        private bool isLooping = true;
        private bool isPlaying = false;
        private Action onCompleteCallback;

        public AmbientAnimationState CurrentState => currentState;
        public int CurrentFrameIndex => currentFrameIndex;
        public bool IsPlaying => isPlaying;
        public float CurrentFps => currentFps;
        public Sprite CurrentSprite => (currentFrames != null && currentFrames.Length > currentFrameIndex) ? currentFrames[currentFrameIndex] : null;

        private void Awake()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }
        }

        public void SetTargetImage(Image img)
        {
            targetImage = img;
        }

        public void SetCharacter(CharacterSO character)
        {
            currentCharacter = character;
            currentFrames = null;
            currentFrameIndex = 0;
            frameTimer = 0f;
            isPlaying = false;
        }

        /// <summary>
        /// Reproduce una animación del personaje según el estado especificado.
        /// Preserva la continuidad de ciclo si el estado solicitado es idéntico al actual (Fase 7.UI.C.1E).
        /// </summary>
        public void Play(AmbientAnimationState state, bool loop = true, Action onComplete = null)
        {
            if (isPlaying && currentState == state && currentFrames != null && currentFrames.Length > 0)
            {
                // Continuidad de ciclo: no reiniciar el índice de frame si el estado y dirección son idénticos
                isLooping = loop;
                onCompleteCallback = onComplete;
                return;
            }

            currentState = state;
            isLooping = loop;
            onCompleteCallback = onComplete;
            currentFps = GetFpsForState(state);
            currentFrameIndex = 0;
            frameTimer = 0f;
            isPlaying = true;

            if (currentCharacter != null)
            {
                currentFrames = currentCharacter.GetMovementFrames(state);
            }

            ApplyCurrentFrame();
        }

        /// <summary>
        /// Determina la política de bucle por defecto según la semántica de la acción:
        /// Idle, Walk, Cook, CarryServe (transporte continuo) -> Looping (true)
        /// Pickup (recogida puntual) y Celebrate (celebración) -> One-shot no-looping (false)
        /// </summary>
        public static bool GetDefaultLoopForAction(CharacterAction action)
        {
            switch (action)
            {
                case CharacterAction.Idle:
                case CharacterAction.Walk:
                case CharacterAction.Cook:
                case CharacterAction.CarryServe:
                case CharacterAction.Think:
                    return true;
                case CharacterAction.Pickup:
                case CharacterAction.Celebrate:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Reproduce una animación semántica por Acción y Dirección (Fase 7.UI.C.1E).
        /// </summary>
        public void PlayAction(CharacterAction action, CharacterDirection direction, bool loop, Action onComplete = null)
        {
            AmbientAnimationState state = CharacterAnimationResolver.ResolveState(action, direction);
            Play(state, loop, onComplete);
        }

        public void PlayAction(CharacterAction action, CharacterDirection direction)
        {
            PlayAction(action, direction, GetDefaultLoopForAction(action), null);
        }

        public void PlayAction(CharacterAction action, FacingDirection direction, bool loop, Action onComplete = null)
        {
            PlayAction(action, (CharacterDirection)direction, loop, onComplete);
        }

        public void PlayAction(CharacterAction action, FacingDirection direction)
        {
            PlayAction(action, (CharacterDirection)direction, GetDefaultLoopForAction(action), null);
        }

        /// <summary>
        /// Permite asignar manualmente un conjunto de 4 frames (útil para pruebas unitarias).
        /// </summary>
        public void SetManualFrames(Sprite[] frames, AmbientAnimationState state, float fps, bool loop = true, Action onComplete = null)
        {
            currentState = state;
            currentFrames = frames;
            currentFps = fps;
            isLooping = loop;
            onCompleteCallback = onComplete;
            currentFrameIndex = 0;
            frameTimer = 0f;
            isPlaying = true;
            ApplyCurrentFrame();
        }

        private float GetFpsForState(AmbientAnimationState state)
        {
            switch (state)
            {
                case AmbientAnimationState.WalkDown:
                case AmbientAnimationState.WalkUp:
                case AmbientAnimationState.WalkLeft:
                case AmbientAnimationState.WalkRight:
                    return walkFps;
                case AmbientAnimationState.Think:
                    return thinkFps;
                case AmbientAnimationState.Celebrate:
                    return celebrateFps;
                case AmbientAnimationState.CookDown:
                case AmbientAnimationState.CookUp:
                case AmbientAnimationState.CookLeft:
                case AmbientAnimationState.CookRight:
                    return cookFps;
                case AmbientAnimationState.Pickup:
                    return pickupFps;
                case AmbientAnimationState.CarryServe:
                    return carryServeFps;
                case AmbientAnimationState.IdleDown:
                case AmbientAnimationState.IdleUp:
                case AmbientAnimationState.IdleLeft:
                case AmbientAnimationState.IdleRight:
                default:
                    return idleFps;
            }
        }

        private void Update()
        {
            if (!isPlaying || currentFrames == null || currentFrames.Length == 0) return;
            UpdateAnimation(Time.deltaTime);
        }

        /// <summary>
        /// Avanza la animación con un delta time determinista.
        /// Método público sin allocations para facilitar validaciones frame-a-frame.
        /// </summary>
        public void UpdateAnimation(float dt)
        {
            if (!isPlaying || currentFrames == null || currentFrames.Length == 0) return;

            frameTimer += dt;
            float frameDuration = currentFps > 0f ? (1f / currentFps) : 0.25f;

            while (frameTimer >= frameDuration && frameDuration > 0f)
            {
                frameTimer -= frameDuration;
                currentFrameIndex++;

                if (currentFrameIndex >= currentFrames.Length)
                {
                    if (isLooping)
                    {
                        currentFrameIndex = 0;
                    }
                    else
                    {
                        currentFrameIndex = currentFrames.Length - 1;
                        isPlaying = false;
                        ApplyCurrentFrame();
                        onCompleteCallback?.Invoke();
                        return;
                    }
                }
                ApplyCurrentFrame();
            }
        }

        private void ApplyCurrentFrame()
        {
            if (targetImage != null)
            {
                if (currentFrames != null && currentFrames.Length > 0 && currentFrameIndex >= 0 && currentFrameIndex < currentFrames.Length)
                {
                    Sprite s = currentFrames[currentFrameIndex];
                    targetImage.sprite = s;
                    targetImage.enabled = (s != null);
                }
                else
                {
                    targetImage.enabled = false;
                }
            }
        }

        public void Stop()
        {
            isPlaying = false;
            frameTimer = 0f;
        }

        /// <summary>
        /// Limpieza profunda para reciclaje en pool: elimina referencias a frames, temporizadores y sprite visual.
        /// </summary>
        public void ResetAnimator()
        {
            isPlaying = false;
            currentCharacter = null;
            currentFrames = null;
            currentFrameIndex = 0;
            frameTimer = 0f;
            onCompleteCallback = null;
            if (targetImage != null)
            {
                targetImage.sprite = null;
                targetImage.enabled = false;
            }
        }
    }
}
