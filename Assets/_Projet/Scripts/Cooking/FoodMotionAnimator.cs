using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Cooking
{
    public enum FoodMotionState
    {
        IdleFloating,
        Carried,
        OnTable,
        Eating,
        Cooking
    }

    /// <summary>
    /// Animador procedural de movimiento, respiración, balanceo y vapor para alimentos en Villa del Chef.
    /// Aporta jugosidad visual (juiciness) y vida orgánica a platos cocinados, estaciones y mesas.
    /// </summary>
    public class FoodMotionAnimator : MonoBehaviour
    {
        [Header("State")]
        public FoodMotionState motionState = FoodMotionState.IdleFloating;

        [Header("Idle Bobbing & Breathing")]
        public bool enableBobbing = true;
        public float bobAmplitude = 0.04f;
        public float bobFrequency = 2.2f;
        public bool enableBreathing = true;
        public float breatheScale = 0.035f;
        public float breatheFrequency = 1.8f;

        [Header("Carried Sway")]
        public float carryTiltAngle = 4.5f;
        public float carryTiltFrequency = 6.0f;

        [Header("Cooking Sizzle")]
        public float sizzleIntensity = 0.02f;

        [Header("Steam Effect")]
        public bool enableSteam = false;
        public int steamPuffCount = 3;
        public float steamRiseSpeed = 0.25f;
        public float steamDriftWidth = 0.05f;

        // Internal timing and references
        private Vector3 baseLocalPosition;
        public Vector3 BaseLocalPosition => baseLocalPosition;
        private Vector3 baseLocalScale = Vector3.one;
        private float timeSeed;
        private Coroutine activePopRoutine;
        private Coroutine activeJiggleRoutine;
        private float currentJiggleIntensity = 0f;

        // Procedural Steam Wisps
        private class SteamPuff
        {
            public GameObject go;
            public SpriteRenderer sr;
            public float age;
            public float lifetime;
            public Vector3 startOffset;
            public float horizontalPhase;
        }
        private List<SteamPuff> steamPuffs = new List<SteamPuff>();
        // Puffs desactivados listos para reutilizar: evita new GameObject + AddComponent + Destroy
        // cada vez que el vapor se apaga y enciende (plato guardado, recalentado o reabierto).
        private readonly List<SteamPuff> inactiveSteamPuffs = new List<SteamPuff>();
        private static Sprite cachedSteamSprite;

        private void Awake()
        {
            baseLocalPosition = transform.localPosition;
            baseLocalScale = transform.localScale;
            timeSeed = Random.Range(0f, 100f);
        }

        private void OnTransformParentChanged()
        {
            // F11: Al cambiar de padre (mostrador -> worker -> mesa -> bandeja), recalibrar origen local
            RecalibrateOrigin();
        }

        public void RecalibrateOrigin(Vector3? explicitLocalPos = null)
        {
            if (activePopRoutine != null)
            {
                StopCoroutine(activePopRoutine);
                activePopRoutine = null;
            }
            if (activeJiggleRoutine != null)
            {
                StopCoroutine(activeJiggleRoutine);
                activeJiggleRoutine = null;
            }
            baseLocalPosition = explicitLocalPos ?? transform.localPosition;
            transform.localPosition = baseLocalPosition;
            if (baseLocalScale == Vector3.zero)
            {
                baseLocalScale = Vector3.one;
            }
            transform.localScale = baseLocalScale;
        }

        private void OnEnable()
        {
            if (baseLocalScale == Vector3.zero)
            {
                baseLocalScale = Vector3.one;
            }
            if (enableSteam && steamPuffs.Count == 0)
            {
                InitSteamPuffs();
            }
        }

        private void OnDisable()
        {
            ClearSteamPuffs();
        }

        public void SetState(FoodMotionState newState)
        {
            motionState = newState;
            if (newState == FoodMotionState.Carried)
            {
                // Reset tilt smoothly
                transform.localRotation = Quaternion.identity;
                baseLocalPosition = transform.localPosition;
            }
            else if (newState == FoodMotionState.OnTable)
            {
                baseLocalPosition = transform.localPosition;
            }
        }

        public void SetBaseTransform(Vector3 localPos, Vector3 localScale)
        {
            baseLocalPosition = localPos;
            baseLocalScale = localScale;
        }

        public void SetupSteam(bool isHotDish)
        {
            enableSteam = isHotDish;
            if (enableSteam && isActiveAndEnabled && steamPuffs.Count == 0)
            {
                InitSteamPuffs();
            }
            else if (!enableSteam)
            {
                ClearSteamPuffs();
            }
        }

        private void Update()
        {
            float t = Time.time + timeSeed;

            switch (motionState)
            {
                case FoodMotionState.IdleFloating:
                    UpdateFloating(t);
                    break;

                case FoodMotionState.OnTable:
                    UpdateOnTable(t);
                    break;

                case FoodMotionState.Carried:
                    UpdateCarried(t);
                    break;

                case FoodMotionState.Eating:
                    UpdateEating(t);
                    break;

                case FoodMotionState.Cooking:
                    UpdateCooking(t);
                    break;
            }

            if (enableSteam && steamPuffs.Count > 0)
            {
                UpdateSteamPuffs();
            }
        }

        private void UpdateFloating(float t)
        {
            if (activePopRoutine == null && activeJiggleRoutine == null)
            {
                // Smooth vertical floating
                float yOffset = enableBobbing ? Mathf.Sin(t * bobFrequency) * bobAmplitude : 0f;
                transform.localPosition = baseLocalPosition + new Vector3(0f, yOffset, 0f);

                // Gentle squash & stretch breathing
                if (enableBreathing)
                {
                    float breath = Mathf.Sin(t * breatheFrequency) * breatheScale;
                    transform.localScale = new Vector3(
                        baseLocalScale.x * (1f + breath),
                        baseLocalScale.y * (1f - breath),
                        baseLocalScale.z
                    );
                }
            }
        }

        private void UpdateOnTable(float t)
        {
            if (activePopRoutine == null && activeJiggleRoutine == null)
            {
                // Slower, subtle breathing on table
                float yOffset = Mathf.Sin(t * 1.5f) * (bobAmplitude * 0.4f);
                transform.localPosition = baseLocalPosition + new Vector3(0f, yOffset, 0f);

                float breath = Mathf.Sin(t * 1.4f) * (breatheScale * 0.5f);
                transform.localScale = new Vector3(
                    baseLocalScale.x * (1f + breath),
                    baseLocalScale.y * (1f - breath * 0.5f),
                    baseLocalScale.z
                );
                transform.localRotation = Quaternion.identity;
            }
        }

        private void UpdateCarried(float t)
        {
            if (activePopRoutine == null)
            {
                // Tray tilt matching walking footsteps cadence
                float tilt = Mathf.Sin(t * carryTiltFrequency) * carryTiltAngle;
                transform.localRotation = Quaternion.Euler(0f, 0f, tilt);

                // Subtle vertical bounce
                float walkBounce = Mathf.Abs(Mathf.Sin(t * carryTiltFrequency)) * (bobAmplitude * 0.6f);
                transform.localPosition = baseLocalPosition + new Vector3(0f, walkBounce, 0f);
            }
        }

        private void UpdateEating(float t)
        {
            // Gentle pulse while being consumed
            float jiggleX = Mathf.Sin(t * 22f) * currentJiggleIntensity;
            transform.localPosition = baseLocalPosition + new Vector3(jiggleX, 0f, 0f);
        }

        private void UpdateCooking(float t)
        {
            // High frequency sizzling vibration on stove/grill
            float sizzleX = (Mathf.PerlinNoise(t * 25f, 0f) - 0.5f) * sizzleIntensity;
            float sizzleY = (Mathf.PerlinNoise(0f, t * 25f) - 0.5f) * sizzleIntensity;
            transform.localPosition = baseLocalPosition + new Vector3(sizzleX, sizzleY, 0f);

            // Simmer pulse expansion
            float simmerPulse = Mathf.PingPong(t * 2.5f, 1f) * 0.05f;
            transform.localScale = new Vector3(
                baseLocalScale.x * (1f + simmerPulse),
                baseLocalScale.y * (1f + simmerPulse * 0.5f),
                baseLocalScale.z
            );
        }

        #region Juicy Bounce & Jiggle Triggers

        public void TriggerSpawnBounce(float peakScaleMultiplier = 1.35f, float duration = 0.38f)
        {
            if (gameObject.activeInHierarchy)
            {
                if (activePopRoutine != null) StopCoroutine(activePopRoutine);
                activePopRoutine = StartCoroutine(SpawnBounceRoutine(peakScaleMultiplier, duration));
            }
        }

        public void TriggerServeBounce(float dropHeight = 0.12f, float duration = 0.3f)
        {
            if (gameObject.activeInHierarchy)
            {
                if (activePopRoutine != null) StopCoroutine(activePopRoutine);
                activePopRoutine = StartCoroutine(ServeSettleRoutine(dropHeight, duration));
            }
        }

        public void TriggerBiteJiggle(float intensity = 0.035f, float duration = 0.22f)
        {
            if (gameObject.activeInHierarchy)
            {
                if (activeJiggleRoutine != null) StopCoroutine(activeJiggleRoutine);
                activeJiggleRoutine = StartCoroutine(BiteJiggleRoutine(intensity, duration));
            }
        }

        private IEnumerator SpawnBounceRoutine(float peakMultiplier, float duration)
        {
            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;
            transform.localScale = baseLocalScale * 0.15f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(elapsed / duration);

                // Overshoot bounce curve: quick spring-up, overshoot, settle
                float scaleFactor;
                if (progress < 0.45f)
                {
                    float p = progress / 0.45f;
                    scaleFactor = Mathf.Lerp(0.15f, peakMultiplier, Mathf.Sin(p * Mathf.PI * 0.5f));
                }
                else if (progress < 0.75f)
                {
                    float p = (progress - 0.45f) / 0.30f;
                    scaleFactor = Mathf.Lerp(peakMultiplier, 0.92f, p);
                }
                else
                {
                    float p = (progress - 0.75f) / 0.25f;
                    scaleFactor = Mathf.Lerp(0.92f, 1.0f, p);
                }

                transform.localScale = baseLocalScale * scaleFactor;
                yield return null;
            }

            transform.localScale = baseLocalScale;
            activePopRoutine = null;
        }

        private IEnumerator ServeSettleRoutine(float dropHeight, float duration)
        {
            duration = Mathf.Max(0.01f, duration);
            float elapsed = 0f;
            Vector3 startPos = baseLocalPosition + new Vector3(0f, dropHeight, 0f);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / duration);

                // Vertical drop with squash on impact
                if (p < 0.5f)
                {
                    float fallP = p / 0.5f;
                    transform.localPosition = Vector3.Lerp(startPos, baseLocalPosition, fallP * fallP);
                    transform.localScale = baseLocalScale;
                }
                else
                {
                    // Squish and rebound
                    float reboundP = (p - 0.5f) / 0.5f;
                    float squishFactor = Mathf.Sin(reboundP * Mathf.PI);
                    transform.localPosition = baseLocalPosition;
                    transform.localScale = new Vector3(
                        baseLocalScale.x * (1f + squishFactor * 0.18f),
                        baseLocalScale.y * (1f - squishFactor * 0.14f),
                        baseLocalScale.z
                    );
                }
                yield return null;
            }

            transform.localPosition = baseLocalPosition;
            transform.localScale = baseLocalScale;
            activePopRoutine = null;
        }

        private IEnumerator BiteJiggleRoutine(float intensity, float duration)
        {
            duration = Mathf.Max(0.01f, duration);
            currentJiggleIntensity = intensity;
            float elapsed = 0f;

            // Bite compression pop
            transform.localScale = new Vector3(baseLocalScale.x * 0.92f, baseLocalScale.y * 0.92f, baseLocalScale.z);

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                float p = Mathf.Clamp01(elapsed / duration);
                currentJiggleIntensity = Mathf.Lerp(intensity, 0f, p);
                transform.localScale = Vector3.Lerp(baseLocalScale * 0.92f, baseLocalScale, p);
                yield return null;
            }

            currentJiggleIntensity = 0f;
            transform.localScale = baseLocalScale;
            transform.localPosition = baseLocalPosition;
            activeJiggleRoutine = null;
        }

        #endregion

        #region Procedural Steam Wisps

        private void InitSteamPuffs()
        {
            ClearSteamPuffs();
            Sprite puffSprite = GetOrCreateSteamSprite();

            for (int i = 0; i < steamPuffCount; i++)
            {
                SteamPuff puff = TakeInactiveSteamPuff();
                if (puff == null)
                {
                    GameObject puffGO = new GameObject($"SteamPuff_{i}");
                    puffGO.transform.SetParent(transform);
                    SpriteRenderer sr = puffGO.AddComponent<SpriteRenderer>();
                    sr.sortingOrder = 15;
                    puff = new SteamPuff { go = puffGO, sr = sr };
                }

                puff.go.name = $"SteamPuff_{i}";
                puff.go.SetActive(true);
                puff.go.transform.SetParent(transform, false);
                puff.go.transform.localPosition = Vector3.zero;
                puff.go.transform.localScale = Vector3.one;
                puff.sr.sprite = puffSprite;
                puff.sr.sortingOrder = 15;
                puff.sr.color = new Color(1f, 1f, 1f, 0f);
                puff.age = ((float)i / Mathf.Max(1, steamPuffCount)) * 1.8f; // Stagger initial spawn
                puff.lifetime = Random.Range(1.6f, 2.2f);
                puff.startOffset = new Vector3(Random.Range(-0.1f, 0.1f), 0.1f, 0f);
                puff.horizontalPhase = Random.Range(0f, Mathf.PI * 2f);
                steamPuffs.Add(puff);
            }
        }

        private SteamPuff TakeInactiveSteamPuff()
        {
            while (inactiveSteamPuffs.Count > 0)
            {
                int last = inactiveSteamPuffs.Count - 1;
                SteamPuff puff = inactiveSteamPuffs[last];
                inactiveSteamPuffs.RemoveAt(last);
                // Unity destruye objetos reales (plato eliminado, cambio de escena):
                // la comprobación == null descarta la entrada muerta en vez de devolverla.
                if (puff != null && puff.go != null && puff.sr != null) return puff;
            }
            return null;
        }

        private void UpdateSteamPuffs()
        {
            float dt = Time.deltaTime;

            for (int i = 0; i < steamPuffs.Count; i++)
            {
                SteamPuff puff = steamPuffs[i];
                if (puff == null || puff.go == null || puff.sr == null) continue;
                puff.age += dt;

                if (puff.age >= puff.lifetime)
                {
                    // Reset puff
                    puff.age = 0f;
                    puff.lifetime = Random.Range(1.6f, 2.2f);
                    puff.startOffset = new Vector3(Random.Range(-0.12f, 0.12f), 0.1f, 0f);
                    puff.horizontalPhase = Random.Range(0f, Mathf.PI * 2f);
                }

                float progress = puff.age / puff.lifetime;

                // Ascend upward
                float y = puff.startOffset.y + progress * (steamRiseSpeed * puff.lifetime);
                // Weave horizontally with sine wave
                float x = puff.startOffset.x + Mathf.Sin(puff.horizontalPhase + progress * 4.5f) * steamDriftWidth;
                puff.go.transform.localPosition = new Vector3(x, y, 0f);

                // Expand slightly as it rises
                float scale = Mathf.Lerp(0.6f, 1.4f, progress);
                puff.go.transform.localScale = Vector3.one * scale;

                // Fade in quickly, then gently fade out
                float alpha;
                if (progress < 0.25f)
                {
                    alpha = Mathf.Lerp(0f, 0.65f, progress / 0.25f);
                }
                else
                {
                    alpha = Mathf.Lerp(0.65f, 0f, (progress - 0.25f) / 0.75f);
                }

                Color c = puff.sr.color;
                c.a = alpha;
                puff.sr.color = c;
            }
        }

        private void ClearSteamPuffs()
        {
            for (int i = 0; i < steamPuffs.Count; i++)
            {
                SteamPuff puff = steamPuffs[i];
                if (puff == null || puff.go == null) continue;
                puff.go.SetActive(false);
                if (!inactiveSteamPuffs.Contains(puff)) inactiveSteamPuffs.Add(puff);
            }
            steamPuffs.Clear();
        }

        private static Sprite GetOrCreateSteamSprite()
        {
            if (cachedSteamSprite != null) return cachedSteamSprite;

            // Generate soft 8x8 pixel art circular steam puff in memory
            int size = 8;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            Vector2 center = new Vector2(3.5f, 3.5f);
            float radius = 3.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), center);
                    if (dist <= radius)
                    {
                        float a = Mathf.Clamp01(1f - (dist / radius));
                        // Soft pixel density
                        a = a > 0.4f ? 0.9f : 0.5f;
                        tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                    }
                    else
                    {
                        tex.SetPixel(x, y, Color.clear);
                    }
                }
            }
            tex.Apply();
            cachedSteamSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 16f);
            return cachedSteamSprite;
        }

        #endregion
    }
}
