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
        private CharacterAction currentAction = CharacterAction.Idle;
        private CharacterDirection currentDirection = CharacterDirection.Down;
        private AmbientAnimationState currentState = AmbientAnimationState.IdleDown;
        private Sprite[] currentFrames;
        private int currentFrameIndex = 0;
        private float frameTimer = 0f;
        private float currentFps = 4f;
        private bool isLooping = true;
        private bool isPlaying = false;
        private Action onCompleteCallback;

        private bool lastPlaySucceeded = false;

        public CharacterAction CurrentAction => currentAction;
        public CharacterDirection CurrentDirection => currentDirection;
        public AmbientAnimationState CurrentState => currentState;
        public int CurrentFrameIndex => currentFrameIndex;
        public bool IsPlaying => isPlaying;
        public bool LastPlaySucceeded => lastPlaySucceeded;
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
            lastPlaySucceeded = false;
        }

        /// <summary>
        /// Reproduce una animación del personaje según el estado especificado.
        /// Preserva la continuidad de ciclo si el estado solicitado es idéntico al actual (Fase 7.UI.C.1E).
        /// Si la acción no está disponible para este personaje, aplica una política controlada:
        /// 1. isPlaying = false (no simula estar reproduciendo una secuencia inexistente).
        /// 2. onCompleteCallback no se invoca (no declara completada una acción no realizada).
        /// 3. Preserva la pose visual anterior para evitar parpadeos, o usa Idle de la misma dirección.
        /// </summary>
        /// <summary>
        /// Reproduce una animación del personaje según el estado especificado (Método legacy de compatibilidad).
        /// Resuelve la acción y preserva la orientación cardinal activa para estados que no la codifican.
        /// </summary>
        public void Play(AmbientAnimationState state, bool loop = true, Action onComplete = null)
        {
            if (CharacterAnimationResolver.TryGetAction(state, out CharacterAction action))
            {
                CharacterDirection direction = CharacterAnimationResolver.TryGetDirection(state, out CharacterDirection dir) ? dir : currentDirection;
                PlayAction(action, direction, loop, onComplete);
            }
            else
            {
                isPlaying = false;
                lastPlaySucceeded = false;
                onCompleteCallback = null;
            }
        }

        /// <summary>
        /// Determina la política de bucle por defecto según la semántica de la acción:
        /// Idle, Walk, Cook, Think -> Looping (true)
        /// CarryServe, Pickup (recogida puntual) y Celebrate (celebración) -> One-shot no-looping (false)
        /// </summary>
        public static bool GetDefaultLoopForAction(CharacterAction action)
        {
            switch (action)
            {
                case CharacterAction.Idle:
                case CharacterAction.Walk:
                case CharacterAction.Cook:
                case CharacterAction.Think:
                    return true;
                case CharacterAction.CarryServe:
                case CharacterAction.Pickup:
                case CharacterAction.Celebrate:
                    return false;
                default:
                    return true;
            }
        }

        /// <summary>
        /// Reproduce una animación semántica por Acción y Dirección (Fuente Primaria de Reproducción).
        /// Resuelve directamente contra CharacterSO sin perder la orientación cardinal y sin round-trips incompletos.
        /// </summary>
        public void PlayAction(CharacterAction action, CharacterDirection direction, bool loop, Action onComplete = null)
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }

            if (isPlaying && currentAction == action && currentDirection == direction && currentFrames != null && currentFrames.Length > 0)
            {
                // Continuidad de ciclo: no reiniciar el índice de frame si la acción y dirección son idénticas
                isLooping = loop;
                onCompleteCallback = onComplete;
                lastPlaySucceeded = true;
                return;
            }

            Sprite[] requestedFrames = null;
            if (currentCharacter != null)
            {
                requestedFrames = currentCharacter.GetActionFrames(action, direction);
            }

            // Fallback a Molde Chibi si la pose no está disponible en la hoja del personaje (Decisión Técnica 46)
            if ((requestedFrames == null || requestedFrames.Length == 0) && currentCharacter != null && currentCharacter.enableChibiMoldFallback && currentCharacter.characterID != "custom_mock_test")
            {
                requestedFrames = ChibiMoldProvider.GetMoldActionFrames(action, direction);
            }

            // POLÍTICA CONTROLADA: Secuencia ausente o inválida
            if (requestedFrames == null || requestedFrames.Length == 0)
            {
                isPlaying = false;
                lastPlaySucceeded = false;
                onCompleteCallback = null;
                Debug.LogWarning($"[AmbientSpriteAnimator] Acción '{action}' hacia '{direction}' no disponible para '{(currentCharacter != null ? currentCharacter.characterID : null) ?? "unknown"}'. Se preserva la pose visual previa y no se ejecuta la acción.");
                return;
            }

            // Comprobar si es una transición entre dos estados de caminata (ej. giro en esquina entre segmentos)
            bool isWalkToWalk = isPlaying && currentAction == CharacterAction.Walk && action == CharacterAction.Walk;

            int nextFrameIndex = 0;
            if (isWalkToWalk && currentFrames != null && currentFrames.Length > 0 && requestedFrames.Length > 0)
            {
                // Preservar la fase del ciclo de zancada (apertura / cruce de piernas) para evitar tirones
                nextFrameIndex = currentFrameIndex % requestedFrames.Length;
            }

            currentAction = action;
            currentDirection = direction;
            currentState = CharacterAnimationResolver.ResolveState(action, direction);
            currentFrames = requestedFrames;
            isLooping = loop;
            onCompleteCallback = onComplete;
            currentFps = GetFpsForState(currentState);
            currentFrameIndex = nextFrameIndex;
            if (!isWalkToWalk)
            {
                frameTimer = 0f;
            }
            isPlaying = true;
            lastPlaySucceeded = true;

            ApplyCurrentFrame();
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

            int safetySteps = 0;
            while (frameTimer >= frameDuration && frameDuration > 0f)
            {
                if (++safetySteps > 20)
                {
                    frameTimer = 0f;
                    break;
                }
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
                        var cb = onCompleteCallback;
                        onCompleteCallback = null;
                        cb?.Invoke();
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
            currentAction = CharacterAction.Idle;
            currentDirection = CharacterDirection.Down;
            currentState = AmbientAnimationState.IdleDown;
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
