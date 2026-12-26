using System;
using System.Collections;
using UnityEngine;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Anima la mano levantada del comensal sentado (pedir la cuenta).
    /// Usa una tira de 4 sprites en Resources y restaura el estado visual al terminar.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RaiseHandAnimation : MonoBehaviour
    {
        public const string ResourceFolder = "Characters/RaiseHand";
        public const string ResourceSuffix = "_levanta_mano";
        public const float FrameSeconds = 0.12f;

        private SpriteRenderer targetRenderer;
        private Animator targetAnimator;
        private Sprite[] frames;
        private Coroutine routine;
        private bool searched;
        private bool available;
        private bool stopRequested;
        private bool overriding;
        private bool animatorWasEnabled;
        private Sprite spriteBefore;
        private string boundCharacterId;

        public bool IsPlaying => routine != null;
        public bool IsAvailable => available;
        public bool Searched => searched;

        public void Bind(string characterId, SpriteRenderer renderer, Animator animator)
        {
            targetRenderer = renderer != null ? renderer : GetComponentInChildren<SpriteRenderer>();
            targetAnimator = animator != null ? animator : GetComponent<Animator>();
            string normalized = characterId ?? string.Empty;
            if (searched && string.Equals(boundCharacterId, normalized, StringComparison.Ordinal)) return;
            ForceRestore();
            boundCharacterId = normalized;
            searched = true;
            frames = LoadFrames(normalized);
            available = frames != null && frames.Length == 4;
        }

        /// <summary>Permite pruebas con sprites en memoria sin depender de Resources.</summary>
        public void BindFrames(Sprite[] loadedFrames, SpriteRenderer renderer, Animator animator)
        {
            targetRenderer = renderer != null ? renderer : GetComponentInChildren<SpriteRenderer>();
            targetAnimator = animator != null ? animator : GetComponent<Animator>();
            searched = true;
            frames = Ordenar(loadedFrames);
            available = frames != null && frames.Length == 4;
        }

        internal static Sprite[] LoadFrames(string characterId)
        {
            if (string.IsNullOrWhiteSpace(characterId)) return null;
            Sprite[] loaded = Resources.LoadAll<Sprite>(ResourceFolder + "/" + characterId + ResourceSuffix);
            if (loaded == null || loaded.Length == 0) return null;
            return Ordenar(loaded);
        }

        /// <summary>De izquierda a derecha en la tira.</summary>
        private static Sprite[] Ordenar(Sprite[] tira)
        {
            if (tira == null) return null;
            Array.Sort(tira, (a, b) =>
            {
                if (a == null && b == null) return 0;
                if (a == null) return 1;
                if (b == null) return -1;
                int x = a.rect.x.CompareTo(b.rect.x);
                return x != 0 ? x : string.CompareOrdinal(a.name, b.name);
            });
            return tira;
        }

        /// <summary>Inicia la subida y el saludo (2-3) si hay dibujo. No repite búsqueda.</summary>
        public bool TryBegin()
        {
            if (!available || targetRenderer == null || routine != null) return false;
            stopRequested = false;
            CaptureState();
            routine = StartCoroutine(RaiseAndWaveRoutine());
            return true;
        }

        public IEnumerator BeginRoutineForTest()
        {
            if (!available || targetRenderer == null) return null;
            stopRequested = false;
            CaptureState();
            return RaiseAndWaveRoutine();
        }

        /// <summary>Pide bajar la mano y restaurar al terminar la bajada.</summary>
        public void RequestStop()
        {
            stopRequested = true;
            if (routine == null)
                RestoreIfNeeded();
        }

        /// <summary>Limpieza inmediata (salida, destrucción, guardado de mesa).</summary>
        public void ForceRestore()
        {
            stopRequested = true;
            if (routine != null)
            {
                StopCoroutine(routine);
                routine = null;
            }
            RestoreIfNeeded();
        }

        private void CaptureState()
        {
            if (overriding) return;
            spriteBefore = targetRenderer != null ? targetRenderer.sprite : null;
            animatorWasEnabled = targetAnimator != null && targetAnimator.enabled;
            if (targetAnimator != null) targetAnimator.enabled = false;
            overriding = true;
        }

        private IEnumerator RaiseAndWaveRoutine()
        {
            // Sube: 0,1,2,3
            for (int i = 0; i < frames.Length; i++)
            {
                SetFrame(frames[i]);
                yield return new WaitForSeconds(FrameSeconds);
            }

            // Agita entre 2 y 3 hasta que atiendan.
            int wave = 2;
            while (!stopRequested)
            {
                SetFrame(frames[wave]);
                wave = wave == 2 ? 3 : 2;
                yield return new WaitForSeconds(FrameSeconds);
            }

            // Baja: 3,2,1,0
            for (int i = frames.Length - 1; i >= 0; i--)
            {
                SetFrame(frames[i]);
                yield return new WaitForSeconds(FrameSeconds);
            }

            routine = null;
            RestoreIfNeeded();
        }

        private void SetFrame(Sprite sprite)
        {
            if (targetRenderer != null && sprite != null)
                targetRenderer.sprite = sprite;
        }

        private void RestoreIfNeeded()
        {
            if (!overriding) return;
            if (targetRenderer != null && spriteBefore != null)
                targetRenderer.sprite = spriteBefore;
            if (targetAnimator != null)
                targetAnimator.enabled = animatorWasEnabled;
            overriding = false;
            spriteBefore = null;
        }

        private void OnDisable()
        {
            ForceRestore();
        }

        private void OnDestroy()
        {
            ForceRestore();
        }
    }
}
