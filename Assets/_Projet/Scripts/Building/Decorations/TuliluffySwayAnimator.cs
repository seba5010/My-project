using UnityEngine;

namespace VillaDelChef.Building.Decorations
{
    /// <summary>
    /// Animación decorativa sin movimiento del Transform ni modificación del guardado.
    /// Los PNG del pack mantienen la maceta fija en la misma posición en todos los frames.
    /// El SpriteRenderer debe estar en un hijo Visual del GridObject.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class TuliluffySwayAnimator : MonoBehaviour
    {
        [SerializeField] public Sprite[] frames;
        [Range(1f, 16f)] public float framesPerSecond = 8f;
        [SerializeField] private bool randomizeStart = true;

        private SpriteRenderer visual;
        private float elapsed;
        private int lastFrame = -1;

        private void Awake()
        {
            visual = GetComponent<SpriteRenderer>();
        }

        private void OnEnable()
        {
            if (visual == null) visual = GetComponent<SpriteRenderer>();
            elapsed = randomizeStart && frames != null && frames.Length > 0
                ? Random.Range(0f, frames.Length / Mathf.Max(1f, framesPerSecond))
                : 0f;
            lastFrame = -1;
            UpdateVisual();
        }

        private void Update()
        {
            if (frames == null || frames.Length == 0 || visual == null) return;
            elapsed += Time.deltaTime;
            UpdateVisual();
        }

        private void UpdateVisual()
        {
            if (frames == null || frames.Length == 0 || visual == null) return;
            int frame = (Mathf.FloorToInt(elapsed * Mathf.Max(1f, framesPerSecond))) % frames.Length;
            if (frame == lastFrame) return;
            if (frames[frame] != null) visual.sprite = frames[frame];
            lastFrame = frame;
        }
    }
}
