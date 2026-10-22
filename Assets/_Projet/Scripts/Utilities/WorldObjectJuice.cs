using System.Collections;
using UnityEngine;

namespace VillaDelChef.Utilities
{
    /// <summary>
    /// Componente universal de "Juice" y micro-animaciones táctiles elásticas para Villa del Chef.
    /// Añade retroalimentación táctil orgánica (squash & stretch, punch elástico, vibración de aparatos
    /// en marcha y sonido de toque cálido) al tocar, activar o interactuar con cualquier objeto del mundo.
    /// </summary>
    public class WorldObjectJuice : MonoBehaviour
    {
        private Vector3 baseLocalScale = Vector3.one;
        private bool hasCachedBaseScale = false;
        private Coroutine activePunchRoutine;

        // Vibración de funcionamiento / cocción
        private bool isVibrating = false;
        private float vibrationAmplitude = 0.02f;
        private float vibrationFrequency = 22f;
        private Vector3 baseLocalPos;
        private bool hasCachedBasePos = false;

        private static AudioClip cachedPopSFX;

        private void Awake()
        {
            CacheBaseTransform();
        }

        private void OnEnable()
        {
            CacheBaseTransform();
        }

        private void CacheBaseTransform()
        {
            if (!hasCachedBaseScale && transform.localScale != Vector3.zero)
            {
                baseLocalScale = transform.localScale;
                hasCachedBaseScale = true;
            }
            if (!hasCachedBasePos)
            {
                baseLocalPos = transform.localPosition;
                hasCachedBasePos = true;
            }
        }

        public void SetBaseScale(Vector3 scale)
        {
            baseLocalScale = scale;
            hasCachedBaseScale = true;
        }

        /// <summary>
        /// Aplica un rebote elástico táctil (Squash & Stretch con amortiguación armónica).
        /// </summary>
        public void Punch(float punchAmount = 0.14f, float duration = 0.24f)
        {
            CacheBaseTransform();
            if (activePunchRoutine != null) StopCoroutine(activePunchRoutine);
            activePunchRoutine = StartCoroutine(PunchRoutine(punchAmount, duration));
        }

        public void PlayPunch(float punchAmount = 0.14f, float duration = 0.24f) => Punch(punchAmount, duration);

        private IEnumerator PunchRoutine(float amount, float duration)
        {
            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;
            Vector3 startScale = baseLocalScale;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / duration);

                // Curva de resorte elástico amortiguado: f(t) = sin(t * pi * 3.5) * exp(-t * 4.5)
                float spring = Mathf.Sin(t * Mathf.PI * 3.5f) * Mathf.Exp(-t * 4.5f);

                // Squash en Y, Stretch compensatorio en X para conservar volumen aparente
                float scaleX = startScale.x * (1f + amount * spring * 0.9f);
                float scaleY = startScale.y * (1f - amount * spring * 1.1f);
                float scaleZ = startScale.z;

                transform.localScale = new Vector3(scaleX, scaleY, scaleZ);
                yield return null;
            }

            transform.localScale = startScale;
            activePunchRoutine = null;
        }

        /// <summary>
        /// Activa o desactiva la micro-vibración de calor/maquinaria (ej: microondas encendido, estufa o molino).
        /// </summary>
        public void SetVibration(bool active, float amplitude = 0.018f, float frequency = 22f)
        {
            CacheBaseTransform();
            isVibrating = active;
            vibrationAmplitude = amplitude;
            vibrationFrequency = frequency;

            if (!active)
            {
                if (hasCachedBasePos) transform.localPosition = baseLocalPos;
                if (hasCachedBaseScale && activePunchRoutine == null) transform.localScale = baseLocalScale;
            }
        }

        private void Update()
        {
            if (isVibrating)
            {
                float t = Time.time * vibrationFrequency;
                float jitterX = (Mathf.PerlinNoise(t, 0f) - 0.5f) * 2f * vibrationAmplitude;
                float jitterY = (Mathf.PerlinNoise(0f, t) - 0.5f) * 2f * vibrationAmplitude * 0.7f;
                transform.localPosition = baseLocalPos + new Vector3(jitterX, jitterY, 0f);
            }
        }

        /// <summary>
        /// Helper estático para aplicar punch inmediato a cualquier transform tocado.
        /// </summary>
        public static void PlayTouchFeedback(Transform target, bool playSound = true, float punchAmount = 0.12f)
        {
            if (target == null) return;

            var juice = target.GetComponent<WorldObjectJuice>();
            if (juice == null) juice = target.GetComponentInParent<WorldObjectJuice>();
            if (juice == null)
            {
                juice = target.gameObject.AddComponent<WorldObjectJuice>();
            }

            juice.Punch(punchAmount, 0.22f);

            if (playSound)
            {
                PlayPopSound(target.position);
            }
        }

        public static void PlayPopSound(Vector3 position)
        {
            if (cachedPopSFX == null)
            {
                cachedPopSFX = Resources.Load<AudioClip>("SFX/touch_pop");
#if UNITY_EDITOR
                if (cachedPopSFX == null)
                {
                    cachedPopSFX = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/touch_pop.wav");
                }
#endif
            }

            if (cachedPopSFX != null && Managers.AudioManager.Instance != null)
            {
                // Reproduce con ligera modulación de tono (pitch variation) para que cada toque se sienta único
                var src = Managers.AudioManager.Instance.sfxSource;
                if (src != null)
                {
                    float originalPitch = src.pitch;
                    src.pitch = Random.Range(0.94f, 1.08f);
                    src.PlayOneShot(cachedPopSFX, 0.45f);
                    src.pitch = originalPitch;
                }
            }
        }
    }
}
