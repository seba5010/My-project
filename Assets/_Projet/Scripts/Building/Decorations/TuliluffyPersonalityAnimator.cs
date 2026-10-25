using System;
using UnityEngine;

namespace VillaDelChef.Building.Decorations
{
    [Serializable]
    public sealed class TuliluffyAnimationSequence
    {
        public string key;
        public Sprite[] frames;
        [Range(1f, 15f)] public float framesPerSecond = 8f;
        [Min(0f)] public float ambientWeight = 0f;
    }

    /// <summary>
    /// Personalidad visual para una decoración de Tuliluffy.
    /// Modifica EXCLUSIVAMENTE SpriteRenderer.sprite; NUNCA el Transform, collider,
    /// posición de cuadrícula, coste, objetos de inventario o datos de guardado.
    /// El bucle base del pack anterior sigue siendo su idle.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TuliluffyPersonalityAnimator : MonoBehaviour
    {
        [Header("Idle anterior (16 fotogramas)")]
        public Sprite[] idleFrames;
        [Range(1f, 16f)] public float idleFramesPerSecond = 8f;

        [Header("Nuevas secuencias")]
        public TuliluffyAnimationSequence[] animations;
        [Min(1f)] public float minSecondsBetweenActions = 4.5f;
        [Min(2f)] public float maxSecondsBetweenActions = 10f;
        public bool randomizeIdleStart = true;

        private SpriteRenderer spriteRenderer;
        private TuliluffyAnimationSequence active;
        private float activeSeconds;
        private float idleSeconds;
        private float idleRemaining;

        private void Awake() { spriteRenderer = GetComponent<SpriteRenderer>(); }

        private void OnEnable()
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            active = null;
            activeSeconds = 0f;
            idleSeconds = randomizeIdleStart ? UnityEngine.Random.Range(0f, 3f) : 0f;
            ResetIdleTimer();
            DrawIdle();
        }

        private void Update()
        {
            float delta = Time.deltaTime;
            if (delta <= 0f || spriteRenderer == null) return;

            // Optimización Android: Frustum culling. Si la planta no está visible en cámara,
            // no realizamos swaps de textura ni ensuciamos el renderer.
            if (!spriteRenderer.isVisible)
            {
                idleSeconds += delta;
                idleRemaining -= delta;
                if (active != null)
                {
                    activeSeconds += delta;
                    int len = active.frames != null ? active.frames.Length : 0;
                    if (len == 0 || activeSeconds >= len / Mathf.Max(1f, active.framesPerSecond))
                    {
                        active = null;
                        activeSeconds = 0f;
                        ResetIdleTimer();
                    }
                }
                return;
            }

            if (active != null)
            {
                activeSeconds += delta;
                int length = active.frames != null ? active.frames.Length : 0;
                if (length == 0 || activeSeconds >= length / Mathf.Max(1f, active.framesPerSecond))
                {
                    string ended = active.key;
                    active = null;
                    activeSeconds = 0f;
                    ResetIdleTimer();
                    // Solo al terminar una siesta se ejecuta despertar; no es un loop.
                    if (ended == "siesta" && StartSequence("despertar")) return;
                    DrawIdle();
                    return;
                }
                int index = Mathf.Clamp(Mathf.FloorToInt(activeSeconds * active.framesPerSecond), 0, length - 1);
                Sprite targetFrame = active.frames[index];
                if (targetFrame != null && spriteRenderer.sprite != targetFrame)
                    spriteRenderer.sprite = targetFrame;
                return;
            }

            idleSeconds += delta;
            idleRemaining -= delta;
            DrawIdle();
            if (idleRemaining <= 0f && !PlayRandomAmbient()) ResetIdleTimer();
        }

        /// <summary>
        /// Conectar al sistema de interacciones existente, sin introducir otro input manager.
        /// Se inhibe en modo construcción para no competir con arrastre o rotación.
        /// </summary>
        public bool PlayTapReaction()
        {
            var build = VillaDelChef.Building.BuildManager.Instance;
            if (build != null && build.isBuildMode) return false;
            string[] picks = { "saludo", "feliz", "curioso", "sorpresa", "baile" };
            return StartSequence(picks[UnityEngine.Random.Range(0, picks.Length)]);
        }

        /// <summary>
        /// Interacción explícita: por ejemplo PlayReaction("riego") tras regar la maceta.
        /// No concede monedas, XP ni altera el inventario.
        /// </summary>
        public bool PlayReaction(string key) { return StartSequence(key); }

        private bool StartSequence(string key)
        {
            if (animations == null || string.IsNullOrEmpty(key)) return false;
            for (int i = 0; i < animations.Length; i++)
            {
                var entry = animations[i];
                if (entry == null || entry.key != key || entry.frames == null || entry.frames.Length == 0) continue;
                active = entry;
                activeSeconds = 0f;
                if (spriteRenderer != null && entry.frames[0] != null && spriteRenderer.sprite != entry.frames[0])
                    spriteRenderer.sprite = entry.frames[0];
                return true;
            }
            return false;
        }

        private void DrawIdle()
        {
            if (idleFrames == null || idleFrames.Length == 0 || spriteRenderer == null) return;
            int index = Mathf.FloorToInt(idleSeconds * Mathf.Max(1f, idleFramesPerSecond)) % idleFrames.Length;
            Sprite targetIdle = idleFrames[index];
            if (targetIdle != null && spriteRenderer.sprite != targetIdle)
                spriteRenderer.sprite = targetIdle;
        }

        private bool PlayRandomAmbient()
        {
            if (animations == null || animations.Length == 0) return false;
            float total = 0f;
            foreach (var sequence in animations)
                if (sequence != null && sequence.frames != null && sequence.frames.Length > 0)
                    total += Mathf.Max(0f, sequence.ambientWeight);
            if (total <= 0f) return false;
            float pick = UnityEngine.Random.value * total;
            foreach (var sequence in animations)
            {
                if (sequence == null || sequence.frames == null || sequence.frames.Length == 0) continue;
                pick -= Mathf.Max(0f, sequence.ambientWeight);
                if (pick <= 0f) return StartSequence(sequence.key);
            }
            return false;
        }

        private void ResetIdleTimer()
        {
            float min = Mathf.Max(1f, minSecondsBetweenActions);
            idleRemaining = UnityEngine.Random.Range(min, Mathf.Max(min + 0.1f, maxSecondsBetweenActions));
        }
    }
}
