using System;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Componente de Aura Visual y VFX para Milagros del Chef (Opción B).
    /// Proyecta un halo sutil de energía rúnica a los pies del personaje y micro-volutas de luz ascendentes.
    /// 
    /// REGLAS DE ARTE Y RENDER:
    /// - sortingOrder = characterRenderer.sortingOrder - 1 (ESTRICTAMENTE por detrás del personaje,
    ///   cumpliendo con la Regla 10: nunca opaca al chef, platillos ni estaciones de cocina).
    /// - Estado "Equipado": Halo tenue latente (alpha ~0.22, pulso suave) que indica la reliquia portada.
    /// - Estado "Activo": Halo vibrante (alpha ~0.65, pulso respiratorio rítmico y micro-chispas de energía).
    /// - Totalmente procedimental: Cero dependencias de shaders externos o prefabs faltantes en móvil.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CharacterMiracleAura : MonoBehaviour
    {
        private const string AuraRootName = "MiracleAuraRoot";
        private const string GroundRingName = "AuraGroundRing";
        private const string MotePrefix = "AuraMote_";
        private const int MoteCount = 4;

        private static Sprite cachedGroundRingSprite;
        private static Sprite cachedMoteSprite;

        [Header("Target Renderer")]
        [SerializeField] private SpriteRenderer characterRenderer;

        [Header("Runtime Renderers")]
        [SerializeField] private Transform auraRoot;
        [SerializeField] private SpriteRenderer groundRingRenderer;
        [SerializeField] private SpriteRenderer[] moteRenderers = new SpriteRenderer[MoteCount];

        [Header("State")]
        [SerializeField] private AuraVisualState currentState = AuraVisualState.Inactive;
        [SerializeField] private Color currentAuraColor = Color.clear;
        [SerializeField] private Color targetAuraColor = Color.clear;
        [SerializeField] private float currentIntensity = 0f;
        [SerializeField] private float targetIntensity = 0f;

        private float[] motePhases = new float[MoteCount];
        private float[] moteOrbitRadii = new float[MoteCount];
        private float[] moteOrbitSpeeds = new float[MoteCount];

        public enum AuraVisualState
        {
            Inactive,
            Equipped,
            Active
        }

        public AuraVisualState CurrentState => currentState;
        public Color CurrentColor => currentAuraColor;
        public float CurrentIntensity => currentIntensity;
        public SpriteRenderer GroundRingRenderer => groundRingRenderer;

        /// <summary>
        /// Asegura de forma idempotente que el propietario tenga su componente de aura configurado.
        /// </summary>
        public static CharacterMiracleAura Ensure(GameObject owner, SpriteRenderer targetRenderer)
        {
            if (owner == null) return null;

            CharacterMiracleAura aura = owner.GetComponent<CharacterMiracleAura>();
            if (aura == null) aura = owner.AddComponent<CharacterMiracleAura>();
            aura.Build(targetRenderer);
            return aura;
        }

        private void Awake()
        {
            if (characterRenderer == null)
                characterRenderer = GetComponent<SpriteRenderer>();

            Build(characterRenderer);
        }

        private void OnEnable()
        {
            MiracleManager.OnMiracleActivated += HandleMiracleActivated;
            MiracleManager.OnMiracleDeactivated += HandleMiracleDeactivated;
            MiracleManager.OnMiracleEquipped += HandleMiracleEquipped;
            MiracleManager.OnMiracleUnequipped += HandleMiracleUnequipped;

            RefreshStateFromManager();
        }

        private void OnDisable()
        {
            MiracleManager.OnMiracleActivated -= HandleMiracleActivated;
            MiracleManager.OnMiracleDeactivated -= HandleMiracleDeactivated;
            MiracleManager.OnMiracleEquipped -= HandleMiracleEquipped;
            MiracleManager.OnMiracleUnequipped -= HandleMiracleUnequipped;
        }

        private void Start()
        {
            RefreshStateFromManager();
        }

        public void Build(SpriteRenderer targetRenderer)
        {
            if (targetRenderer != null) characterRenderer = targetRenderer;
            if (characterRenderer == null) characterRenderer = GetComponent<SpriteRenderer>();

            // 1. Root del Aura
            Transform existingRoot = transform.Find(AuraRootName);
            if (existingRoot == null)
            {
                GameObject rootGO = new GameObject(AuraRootName);
                rootGO.transform.SetParent(transform, false);
                existingRoot = rootGO.transform;
            }
            auraRoot = existingRoot;
            auraRoot.localPosition = new Vector3(0f, -0.30f, 0f);
            auraRoot.localRotation = Quaternion.identity;
            auraRoot.localScale = Vector3.one;

            // 2. Anillo de energía a nivel del suelo
            Transform groundChild = auraRoot.Find(GroundRingName);
            if (groundChild == null)
            {
                GameObject groundGO = new GameObject(GroundRingName);
                groundGO.transform.SetParent(auraRoot, false);
                groundChild = groundGO.transform;
            }
            groundChild.localPosition = Vector3.zero;
            groundChild.localRotation = Quaternion.identity;
            groundChild.localScale = Vector3.one;

            groundRingRenderer = groundChild.GetComponent<SpriteRenderer>();
            if (groundRingRenderer == null) groundRingRenderer = groundChild.gameObject.AddComponent<SpriteRenderer>();
            groundRingRenderer.sprite = GetOrCreateGroundRingSprite();
            groundRingRenderer.color = Color.clear;
            SyncSorting(groundRingRenderer);

            // 3. Volutas de energía ascendentes (Motes)
            moteRenderers = new SpriteRenderer[MoteCount];
            for (int i = 0; i < MoteCount; i++)
            {
                string moteName = MotePrefix + i;
                Transform moteChild = auraRoot.Find(moteName);
                if (moteChild == null)
                {
                    GameObject moteGO = new GameObject(moteName);
                    moteGO.transform.SetParent(auraRoot, false);
                    moteChild = moteGO.transform;
                }

                SpriteRenderer mr = moteChild.GetComponent<SpriteRenderer>();
                if (mr == null) mr = moteChild.gameObject.AddComponent<SpriteRenderer>();
                mr.sprite = GetOrCreateMoteSprite();
                mr.color = Color.clear;
                SyncSorting(mr);
                moteRenderers[i] = mr;

                motePhases[i] = (float)i / MoteCount;
                moteOrbitRadii[i] = 0.22f + (i % 2) * 0.10f;
                moteOrbitSpeeds[i] = 2.4f + (i * 0.45f);
            }

            SyncSortingAll();
        }

        private void LateUpdate()
        {
            SyncSortingAll();
            UpdateAuraTransition();
            AnimateAura();
        }

        private void SyncSortingAll()
        {
            if (characterRenderer == null) return;

            SyncSorting(groundRingRenderer);
            if (moteRenderers != null)
            {
                for (int i = 0; i < moteRenderers.Length; i++)
                {
                    if (moteRenderers[i] != null) SyncSorting(moteRenderers[i]);
                }
            }
        }

        private void SyncSorting(SpriteRenderer sr)
        {
            if (sr == null || characterRenderer == null) return;
            sr.sortingLayerID = characterRenderer.sortingLayerID;
            // REGLA 10: estrictamente detrás del cuerpo del personaje, por encima de la sombra base
            sr.sortingOrder = Mathf.Max(0, characterRenderer.sortingOrder - 1);
        }

        private void UpdateAuraTransition()
        {
            // Interpolar color suavemente hacia el target
            currentAuraColor = Color.Lerp(currentAuraColor, targetAuraColor, Time.deltaTime * 6f);
            // Interpolar intensidad suavemente
            currentIntensity = Mathf.MoveTowards(currentIntensity, targetIntensity, Time.deltaTime * 3.5f);
        }

        private void AnimateAura()
        {
            if (currentIntensity <= 0.001f)
            {
                if (groundRingRenderer != null) groundRingRenderer.color = Color.clear;
                if (moteRenderers != null)
                {
                    for (int i = 0; i < moteRenderers.Length; i++)
                        if (moteRenderers[i] != null) moteRenderers[i].color = Color.clear;
                }
                return;
            }

            // 1. Animación del anillo de suelo (respiración senoidal)
            float pulseFreq = currentState == AuraVisualState.Active ? 4.2f : 1.8f;
            float pulseAmp = currentState == AuraVisualState.Active ? 0.12f : 0.04f;
            float pulse = 1f + Mathf.Sin(Time.time * pulseFreq) * pulseAmp;

            if (groundRingRenderer != null)
            {
                groundRingRenderer.transform.localScale = new Vector3(pulse, pulse * 0.85f, 1f);
                float ringAlpha = currentIntensity * (currentState == AuraVisualState.Active ? 0.68f : 0.28f);
                groundRingRenderer.color = new Color(currentAuraColor.r, currentAuraColor.g, currentAuraColor.b, ringAlpha);
            }

            // 2. Animación de las micro-volutas orbitales
            float moteAlphaMultiplier = currentState == AuraVisualState.Active ? 0.85f : 0.20f;
            for (int i = 0; i < MoteCount; i++)
            {
                if (moteRenderers[i] == null) continue;

                // Si está inactivo o intensidad mínima, ocultar motes
                if (currentIntensity < 0.05f)
                {
                    moteRenderers[i].color = Color.clear;
                    continue;
                }

                float speed = currentState == AuraVisualState.Active ? moteOrbitSpeeds[i] : (moteOrbitSpeeds[i] * 0.4f);
                motePhases[i] = (motePhases[i] + Time.deltaTime * (speed * 0.25f)) % 1f;

                float progress = motePhases[i];
                float angle = (Time.time * speed) + (i * Mathf.PI * 0.5f);
                float radius = moteOrbitRadii[i] * (1f + Mathf.Sin(Time.time * 2f + i) * 0.15f);

                float x = Mathf.Cos(angle) * radius;
                // Movimiento vertical ascendente desde los pies (-0.3) hacia la cintura (0.2)
                float y = Mathf.Lerp(-0.05f, 0.45f, progress);

                moteRenderers[i].transform.localPosition = new Vector3(x, y, 0f);

                // Curva de opacidad: nace tenue, brilla al centro, se desvanece al elevarse
                float moteAlpha = Mathf.Sin(progress * Mathf.PI) * currentIntensity * moteAlphaMultiplier;
                moteRenderers[i].color = new Color(currentAuraColor.r, currentAuraColor.g, currentAuraColor.b, moteAlpha);

                float moteScale = Mathf.Lerp(0.8f, 1.25f, Mathf.Sin(progress * Mathf.PI));
                moteRenderers[i].transform.localScale = Vector3.one * moteScale;
            }
        }

        /// <summary>
        /// Sincroniza el estado del aura consultando el MiracleManager singleton.
        /// </summary>
        public void RefreshStateFromManager()
        {
            if (MiracleManager.Instance == null)
            {
                SetVisualState(AuraVisualState.Inactive, null);
                return;
            }

            if (MiracleManager.Instance.IsMiracleActive)
            {
                SetVisualState(AuraVisualState.Active, MiracleManager.Instance.GetActiveMiracle());
            }
            else
            {
                MiracleSO equipped = MiracleManager.Instance.GetEquippedMiracle();
                if (equipped != null)
                {
                    SetVisualState(AuraVisualState.Equipped, equipped);
                }
                else
                {
                    SetVisualState(AuraVisualState.Inactive, null);
                }
            }
        }

        public void SetVisualState(AuraVisualState state, MiracleSO miracle)
        {
            currentState = state;

            switch (state)
            {
                case AuraVisualState.Active:
                    targetIntensity = 1f;
                    targetAuraColor = GetMiracleColor(miracle);
                    break;

                case AuraVisualState.Equipped:
                    targetIntensity = 0.45f;
                    targetAuraColor = GetMiracleColor(miracle);
                    break;

                case AuraVisualState.Inactive:
                default:
                    targetIntensity = 0f;
                    targetAuraColor = Color.clear;
                    break;
            }

            // Si pasa de inactivo a activo directamente, arrancar color desde el destino para evitar flashes
            if (currentIntensity <= 0.01f && targetIntensity > 0f)
            {
                currentAuraColor = targetAuraColor;
            }
        }

        private void HandleMiracleActivated(MiracleSO miracle)
        {
            SetVisualState(AuraVisualState.Active, miracle);
        }

        private void HandleMiracleDeactivated(MiracleSO miracle)
        {
            RefreshStateFromManager();
        }

        private void HandleMiracleEquipped(MiracleSO miracle)
        {
            if (!MiracleManager.Instance.IsMiracleActive)
            {
                SetVisualState(AuraVisualState.Equipped, miracle);
            }
        }

        private void HandleMiracleUnequipped(MiracleSO miracle)
        {
            RefreshStateFromManager();
        }

        /// <summary>
        /// Resuelve la paleta cromática canónica según el tipo y atributos del milagro.
        /// Mantiene consistencia total con la misión de los tres fragmentos (Fuego/Rojo, Fortuna/Verde, Calma/Azul).
        /// </summary>
        public static Color GetMiracleColor(MiracleSO miracle)
        {
            if (miracle == null) return new Color(1f, 0.82f, 0.25f); // Dorado base

            // Si el ScriptableObject tiene un color específico válido configurado
            if (miracle.miracleColor != Color.clear &&
                miracle.miracleColor != Color.black &&
                miracle.miracleColor != Color.white &&
                miracle.miracleColor != Color.yellow)
            {
                return miracle.miracleColor;
            }

            // Fallback temático según multiplicadores y mecánicas de Villa del Chef
            if (miracle.cookSpeedMultiplier > 1.05f || miracle.miracleType == MiracleSO.MiracleType.Blessing_Kitchen)
            {
                // Fragmento Rojo: Llama del Chef / Fuego cálido
                return new Color(1.0f, 0.38f, 0.12f);
            }

            if (miracle.goldMultiplier > 1.05f || miracle.ingredientCostReduction > 0.05f ||
                miracle.miracleType == MiracleSO.MiracleType.Wealth || miracle.miracleType == MiracleSO.MiracleType.Blessing_Wealth)
            {
                // Fragmento Verde: Fortuna del Valle / Esmeralda
                return new Color(0.18f, 0.86f, 0.42f);
            }

            if (miracle.reputationMultiplier > 1.05f || miracle.healsStress ||
                miracle.miracleType == MiracleSO.MiracleType.Blessing_Service)
            {
                // Fragmento Azul: Calma del Elqui / Celeste cristalino
                return new Color(0.25f, 0.72f, 1.0f);
            }

            if (miracle.xpMultiplier > 1.05f || miracle.miracleType == MiracleSO.MiracleType.Mastery ||
                miracle.miracleType == MiracleSO.MiracleType.Blessing_Mastery)
            {
                // Sabiduría / Maestría: Púrpura cósmico
                return new Color(0.74f, 0.35f, 1.0f);
            }

            if (miracle.moveSpeedMultiplier > 1.05f || miracle.miracleType == MiracleSO.MiracleType.Speed)
            {
                // Agilidad: Amarillo relámpago
                return new Color(1.0f, 0.88f, 0.18f);
            }

            if (miracle.revivesBurnedDish || miracle.miracleType == MiracleSO.MiracleType.Miracle_Phoenix)
            {
                // Fénix Culinario: Rosa carmesí tornasol
                return new Color(1.0f, 0.28f, 0.58f);
            }

            return new Color(1.0f, 0.82f, 0.25f); // Dorado cálido solar
        }

        #region Texturas y Sprites Procedurales en Memoria

        private static Sprite GetOrCreateGroundRingSprite()
        {
            if (cachedGroundRingSprite != null) return cachedGroundRingSprite;

            const int width = 48;
            const int height = 24;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "miracle_aura_ground_ring_runtime",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
            float radiusX = width * 0.48f;
            float radiusY = height * 0.45f;

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - center.x) / radiusX;
                    float ny = (y - center.y) / radiusY;
                    float dist = Mathf.Sqrt(nx * nx + ny * ny);

                    if (dist > 1f)
                    {
                        texture.SetPixel(x, y, Color.clear);
                        continue;
                    }

                    // Anillo rúnico con núcleo suave y borde desvanecido
                    // Pico de intensidad en dist ~ 0.55
                    float ringIntensity = Mathf.Exp(-Mathf.Pow((dist - 0.52f) / 0.26f, 2f));
                    float coreGlow = Mathf.Clamp01(1f - dist) * 0.40f;
                    float alpha = Mathf.Clamp01(ringIntensity * 0.85f + coreGlow);

                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, true);
            cachedGroundRingSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 32f);
            cachedGroundRingSprite.name = "miracle_aura_ground_ring_runtime";
            return cachedGroundRingSprite;
        }

        private static Sprite GetOrCreateMoteSprite()
        {
            if (cachedMoteSprite != null) return cachedMoteSprite;

            const int size = 8;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = "miracle_aura_mote_runtime",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float maxR = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), center) / maxR;
                    float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(d));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            texture.Apply(false, true);
            cachedMoteSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 32f);
            cachedMoteSprite.name = "miracle_aura_mote_runtime";
            return cachedMoteSprite;
        }

        #endregion
    }
}
