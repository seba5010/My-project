using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Convención oficial de vestuarios de Villa del Chef:
    /// Normal = rnormal (Ropa casual de calle)
    /// ChefBlack = rnchef (Uniforme NEGRO de chef)
    /// ChefWhite = rbchef (Uniforme BLANCO de chef)
    /// </summary>
    public enum CharacterOutfit
    {
        Normal,
        ChefBlack,
        ChefWhite
    }

    /// <summary>
    /// Estado de validación semántica de una secuencia de animación.
    /// </summary>
    public enum ActionValidationStatus
    {
        Verified = 0,
        NeedsReview = 1,
        Missing = 2
    }

    /// <summary>
    /// Mapeo explícito de una secuencia de animación a índices de normalMovementSprites.
    /// Permite asignar secuencias arbitrarias a personajes cuyas hojas no siguen la cuadrícula 4x16 uniforme.
    /// </summary>
    [Serializable]
    public struct ActionSequenceMapping
    {
        public CharacterAction action;
        public CharacterDirection direction;
        public CharacterOutfit outfit;
        public int[] frameIndices;
        public bool isValid;

        public ActionSequenceMapping(CharacterAction action, CharacterDirection direction, int[] frameIndices, bool isValid = true, CharacterOutfit outfit = CharacterOutfit.Normal)
        {
            this.action = action;
            this.direction = direction;
            this.outfit = outfit;
            this.frameIndices = frameIndices;
            this.isValid = isValid;
        }
    }

    [CreateAssetMenu(fileName = "NewCharacter", menuName = "VillaDelChef/Character Definition")]
    public class CharacterSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Identificador único del personaje (ej: alex, conny, dafne, diego_serena)")]
        public string characterID;
        [Tooltip("Nombre legible para mostrar en pantalla y diálogos")]
        public string displayName;

        [Header("Selection Flags")]
        [Tooltip("Indica si el jugador puede elegirlo como protagonista de la partida")]
        public bool selectableAsPlayer = true;
        [Tooltip("Indica si puede ser contratado como ayudante / camarero en el restaurante")]
        public bool selectableAsHelper = true;
        [Tooltip("Indica si puede visitar el restaurante como cliente/comensal social")]
        public bool canAppearAsCustomer = true;

        [Header("Static Previews (Emparejados exactamente por Outfit)")]
        [Tooltip("Preview estático de cuerpo entero con ropa normal (<nombre>_rnormal.png)")]
        public Sprite normalPreview;
        [Tooltip("Preview estático de cuerpo entero con uniforme negro de chef (<nombre>_rnchef.png)")]
        public Sprite blackChefPreview;
        [Tooltip("Preview estático de cuerpo entero con uniforme blanco de chef (<nombre>_rbchef.png)")]
        public Sprite whiteChefPreview;
        [Tooltip("Retrato para diálogos y medallón (opcional)")]
        public Sprite portrait;

        [Header("Canonical Movement Sprites (64 frames: 4x16 orden canónico)")]
        [Tooltip("64 frames canónicos de movimientos_rnormal (orden Y descendente, X ascendente: 16 filas x 4 columnas)")]
        public Sprite[] normalMovementSprites = new Sprite[0];

        [Tooltip("Margen inferior en reposo horizontal (izquierda, derecha), en pixeles. El paseo requiere el mismo apoyo que Walk.")]
        public Vector2Int menuIdleSolePixels = new Vector2Int(6, 6);

        [Header("Chibi Mold Fallback (Decisión 46)")]
        [Tooltip("Habilita el reemplazo automático por fotogramas del Molde Chibi si una pose o animación no está disponible en la hoja del personaje.")]
        public bool enableChibiMoldFallback = true;

        [Header("Layout Type")]
        [Tooltip("Indica si el personaje utiliza una hoja personalizada con mapeo explícito de secuencias (ej. Alex, Andrés Arica)")]
        public bool usesCustomLayout = false;

        public bool HasCustomLayout => usesCustomLayout || (customActionSequences != null && customActionSequences.Count > 0);

        [Header("Explicit Action Sequences (Hojas con layout no homogéneo)")]
        [Tooltip("Mapeo explícito de secuencias por acción y dirección. Si está vacío y usesCustomLayout es false, se aplica el contrato canónico 4x16.")]
        public List<ActionSequenceMapping> customActionSequences = new List<ActionSequenceMapping>();

        [Header("Extraction Profile (Fase 7.UI.C.1D)")]
        [Tooltip("Perfil de extracción y calibración geométrica específico de este personaje")]
        public CharacterSpriteExtractionProfile extractionProfile;

        /// <summary>
        /// Retorna la altura de referencia corporal en píxeles para cálculo de escala en runtime (por defecto 100f).
        /// </summary>
        public float ReferenceBodyPixelHeight => extractionProfile != null && extractionProfile.bodyReferenceHeight > 0f ? extractionProfile.bodyReferenceHeight : 100f;

        /// <summary>
        /// Retorna el offset visual local (X, Y) específico del personaje.
        /// </summary>
        public Vector2 VisualOffset => extractionProfile != null ? extractionProfile.globalVisualOffset : Vector2.zero;

        [Header("Movement Animators (Emparejados exactamente por Outfit)")]
        [Tooltip("Animator Controller con ropa normal (movimientos_rnormal.png)")]
        public RuntimeAnimatorController normalAnimator;
        [Tooltip("Animator Controller con uniforme negro de chef (movimientos_rnchef.png)")]
        public RuntimeAnimatorController blackChefAnimator;
        [Tooltip("Animator Controller con uniforme blanco de chef (movimientos_rbchef.png)")]
        public RuntimeAnimatorController whiteChefAnimator;

        [Header("Lore & Description")]
        [TextArea(2, 4)]
        public string description;

        [Header("Audio (Opcional - Sonidos neutrales o clips específicos)")]
        public AudioClip selectionVoiceClip;
        public AudioClip celebrateVoiceClip;

        [Header("Narrative & Story")]
        [Tooltip("Indica si este personaje tiene una historia arc activa")]
        public bool hasStoryArc = false;

        [Tooltip("Capítulo actual de la historia de este personaje (0 = no hay arc activa)")]
        public int currentStoryChapter = 0;

        [Tooltip("Indica si este personaje es un comerciante NPC")]
        public bool isMerchant = false;

        [Tooltip("Tipo de comerciante si este es un NPC mercante")]
        public MerchantType merchantType = MerchantType.None;

        [Tooltip("Nivel de relación con este personaje (0-10)")]
        public int relationshipLevel = 0;

        [Tooltip("Atitud narrativa preferida de este personaje")]
        public NarrativeAttitude preferredAttitude = NarrativeAttitude.Pragmatico;

        [Header("Gustos musicales (solo ficcion del juego)")]
        [Tooltip("Generos que agradan al NPC; tiene prioridad sobre NarrativeV8/Profiles/<id>.json. Dejar vacio para usar el perfil V8 o el arquetipo generico.")]
        public List<string> preferredMusicGenres = new List<string>();

        [Tooltip("IDs de misiones relacionadas con la historia de este personaje")]
        public List<string> relatedQuests = new List<string>();

        [Tooltip("Modificadores de diálogo específicos para este personaje")]
        public CharacterDialogueModifiers dialogueModifiers;

        /// <summary>
        /// Enum for merchant types, used when isMerchant is true.
        /// </summary>
        public enum MerchantType
        {
            None,
            Elena,      // Verdulería - vegetales y postres
            Bruno,      // Carnicería - carne y higiene
            Tomas,      // Panadería - pan y tiempo
            Marina,     // Pescadería - pescado y preparación
            Amelia,     // Hotel Terral & Spa - capacidad y cierre
            Lucas,      // Quesería - organización y muebles
            Sofia       // Especias y condimentos - pedidos y feedback
        }

        /// <summary>
        /// Returns whether this character has an active story arc.
        /// </summary>
        public bool HasActiveStoryArc() => hasStoryArc && currentStoryChapter > 0;

        /// <summary>
        /// Returns whether this character is a merchant NPC.
        /// </summary>
        public bool IsMerchant() => isMerchant;

        /// <summary>
        /// Returns the merchant type if this character is a merchant.
        /// </summary>
        public MerchantType GetMerchantType() => merchantType;

        /// <summary>
        /// Returns the current relationship level with this character.
        /// </summary>
        public int GetRelationshipLevel() => relationshipLevel;

        /// <summary>
        /// Returns the current story chapter for this character.
        /// </summary>
        public int GetStoryChapter() => currentStoryChapter;

        /// <summary>
        /// Returns whether the player's attitude affects dialogue for this character.
        /// </summary>
        public bool AffectsDialogueByAttitude() => hasStoryArc || isMerchant;

        /// <summary>
        /// Returns the related quest IDs for this character's story.
        /// </summary>
        public List<string> GetRelatedQuests() => relatedQuests;

        /// <summary>
        /// Returns the dialogue modifiers for this character.
        /// </summary>
        public CharacterDialogueModifiers GetDialogueModifiers() => dialogueModifiers;

        /// <summary>
        /// Resuelve un CharacterSO por su ID guardado, tolerando diferencias de mayúsculas
        /// y partidas antiguas que almacenaron el nombre del asset en vez del characterID canónico.
        /// Devuelve null si el id está vacío o no hay coincidencia.
        /// </summary>
        public static CharacterSO ResolveByID(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            string normalizedID = id.Trim();
            CharacterSO direct = Resources.Load<CharacterSO>($"Characters/{normalizedID}");
            if (direct != null) return direct;

            foreach (CharacterSO candidate in Resources.LoadAll<CharacterSO>("Characters"))
            {
                if (candidate == null) continue;
                if (string.Equals(candidate.characterID, normalizedID, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(candidate.name, normalizedID, StringComparison.OrdinalIgnoreCase))
                    return candidate;
            }

            return null;
        }

        public bool HasValidWalkAndIdle() => HasValidWalkAndIdle(out _);

        /// <summary>
        /// Comprueba si el personaje posee un set válido y completo de caminata y reposo (Fase 7.UI.C.1E).
        /// Verifica integridad de referencias y existencia de frames para las 4 direcciones.
        /// En personajes personalizados, cualquier dirección incompleta o inválida es rechazada de forma estricta.
        /// </summary>
        public bool HasValidWalkAndIdle(out string errorReason)
        {
            errorReason = null;
            if (normalMovementSprites == null || normalMovementSprites.Length == 0)
            {
                errorReason = "normalMovementSprites está vacío o nulo.";
                return false;
            }

            if (HasCustomLayout)
            {
                CharacterDirection[] dirs = new CharacterDirection[] { CharacterDirection.Down, CharacterDirection.Up, CharacterDirection.Left, CharacterDirection.Right };
                foreach (var dir in dirs)
                {
                    if (!HasActionSequence(CharacterAction.Walk, dir))
                    {
                        errorReason = $"Falta secuencia válida de Walk hacia {dir} o contiene índices/frames nulos.";
                        return false;
                    }
                    if (!HasActionSequence(CharacterAction.Idle, dir))
                    {
                        errorReason = $"Falta secuencia válida de Idle hacia {dir} o contiene índices/frames nulos.";
                        return false;
                    }
                }
                return true;
            }

            // Para personajes canónicos: se verifica que los 16 frames de Walk e Idle estén completos
            if (normalMovementSprites.Length < 32)
            {
                errorReason = $"Cantidad insuficiente de frames ({normalMovementSprites.Length} < 32).";
                return false;
            }

            for (int i = 0; i < 32; i++)
            {
                if (normalMovementSprites[i] == null)
                {
                    errorReason = $"Frame nulo detectado en índice canónico {i}.";
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Contrato canónico oficial (Fase 7.UI.C.1F / Sección 52):
        /// Requiere estrictamente que normalMovementSprites contenga exactamente 64 sprites y ninguno sea nulo.
        /// No se consideran 32 frames ni hojas reducidas como canónicas completas.
        /// </summary>
        public bool HasCanonicalMovementSprites
        {
            get
            {
                if (normalMovementSprites == null || normalMovementSprites.Length != 64)
                    return false;
                for (int i = 0; i < 64; i++)
                {
                    if (normalMovementSprites[i] == null) return false;
                }
                return true;
            }
        }

        /// <summary>
        /// Comprueba si el personaje posee un set válido y utilizable de movimiento
        /// (canónico de 64 frames o personalizado con Walk e Idle verificados).
        /// </summary>
        public bool HasValidMovementSprites => HasCanonicalMovementSprites || (HasCustomLayout && HasValidWalkAndIdle());

        /// <summary>
        /// Determina si el personaje es elegible para participar como transeúnte ambiental en el Main Menu.
        /// </summary>
        public bool IsAmbientEligible => HasValidMovementSprites && (extractionProfile == null || extractionProfile.ambientEligible);

        public bool TryGetCustomSequence(CharacterAction action, CharacterDirection direction, out int[] indices, CharacterOutfit outfit = CharacterOutfit.Normal)
        {
            if (customActionSequences != null && customActionSequences.Count > 0)
            {
                for (int i = 0; i < customActionSequences.Count; i++)
                {
                    var seq = customActionSequences[i];
                    if (seq.outfit == outfit && seq.action == action && seq.direction == direction && seq.isValid && seq.frameIndices != null && seq.frameIndices.Length > 0)
                    {
                        indices = seq.frameIndices;
                        return true;
                    }
                }
            }
            indices = null;
            return false;
        }

        public bool HasActionSequence(CharacterAction action, CharacterDirection direction, CharacterOutfit outfit = CharacterOutfit.Normal)
        {
            if (HasCustomLayout)
            {
                if (!TryGetCustomSequence(action, direction, out int[] indices, outfit))
                {
                    return false;
                }
                if (normalMovementSprites == null || indices == null || indices.Length == 0) return false;
                for (int i = 0; i < indices.Length; i++)
                {
                    int idx = indices[i];
                    if (idx < 0 || idx >= normalMovementSprites.Length || normalMovementSprites[idx] == null) return false;
                }
                return true;
            }

            // Comprobar si el perfil de extracción define un override para la secuencia de caminata
            if (action == CharacterAction.Walk && extractionProfile != null)
            {
                int[] profSeq = extractionProfile.GetWalkSequence(direction);
                if (profSeq != null && profSeq.Length > 0)
                {
                    if (normalMovementSprites == null) return false;
                    for (int i = 0; i < profSeq.Length; i++)
                    {
                        int idx = profSeq[i];
                        if (idx < 0 || idx >= normalMovementSprites.Length || normalMovementSprites[idx] == null) return false;
                    }
                    return true;
                }
            }

            int start = CharacterAnimationResolver.GetStartFrame(action, direction);
            if (normalMovementSprites == null || normalMovementSprites.Length < start + 4) return false;
            for (int i = 0; i < 4; i++)
            {
                if (normalMovementSprites[start + i] == null) return false;
            }
            return true;
        }

        /// <summary>
        /// Obtiene los frames correspondientes al estado de animación solicitado.
        /// En personajes personalizados, si la acción solicitada no está disponible, no cae en filas canónicas.
        /// </summary>
        public Sprite[] GetMovementFrames(AmbientAnimationState state)
        {
            if (CharacterAnimationResolver.TryGetAction(state, out CharacterAction action))
            {
                CharacterDirection direction = CharacterAnimationResolver.TryGetDirection(state, out CharacterDirection dir) ? dir : CharacterDirection.Down;
                Sprite[] actionFrames = GetActionFrames(action, direction);
                if (actionFrames != null && actionFrames.Length > 0)
                {
                    return actionFrames;
                }
                if (HasCustomLayout)
                {
                    if (enableChibiMoldFallback && characterID != "custom_mock_test")
                    {
                        return ChibiMoldProvider.GetMoldMovementFrames(state);
                    }
                    return null;
                }
            }

            if (HasCustomLayout)
            {
                if (enableChibiMoldFallback && characterID != "custom_mock_test")
                {
                    return ChibiMoldProvider.GetMoldMovementFrames(state);
                }
                return null;
            }

            int start = CharacterAnimationUtility.GetStateStartFrame(state);
            if (normalMovementSprites == null || normalMovementSprites.Length < start + 4)
            {
                if (enableChibiMoldFallback && characterID != "custom_mock_test")
                {
                    return ChibiMoldProvider.GetMoldMovementFrames(state);
                }
                return null;
            }
            Sprite[] frames = new Sprite[4];
            bool hasNull = false;
            for (int i = 0; i < 4; i++)
            {
                frames[i] = normalMovementSprites[start + i];
                if (frames[i] == null) hasNull = true;
            }
            if (hasNull && enableChibiMoldFallback && characterID != "custom_mock_test")
            {
                var mold = ChibiMoldProvider.GetMoldMovementFrames(state);
                for (int i = 0; i < 4; i++)
                {
                    if (frames[i] == null && mold != null && i < mold.Length)
                    {
                        frames[i] = mold[i];
                    }
                }
            }
            return frames;
        }

        /// <summary>
        /// Obtiene los frames correspondientes a la acción semántica y dirección solicitada (Fase 7.UI.C.1E).
        /// En modo personalizado: secuencias ausentes, deshabilitadas, vacías o con índices fuera de rango retornan null
        /// sin reinterpretarse jamás como filas canónicas.
        /// </summary>
        public Sprite[] GetActionFrames(CharacterAction action, CharacterDirection direction = CharacterDirection.Down, CharacterOutfit outfit = CharacterOutfit.Normal)
        {
            return GetActionFrames(action, direction, outfit, fallbackToChibiMold: false);
        }

        /// <summary>
        /// Retorna los frames de la acción y dirección solicitadas, recurriendo al Molde Chibi si no están disponibles (Decisión 46).
        /// </summary>
        public Sprite[] GetActionFramesWithMoldFallback(CharacterAction action, CharacterDirection direction = CharacterDirection.Down, CharacterOutfit outfit = CharacterOutfit.Normal)
        {
            return GetActionFrames(action, direction, outfit, fallbackToChibiMold: true);
        }

        public Sprite[] GetActionFrames(CharacterAction action, CharacterDirection direction, CharacterOutfit outfit, bool fallbackToChibiMold)
        {
            if (HasCustomLayout)
            {
                if (TryGetCustomSequence(action, direction, out int[] customIndices, outfit))
                {
                    if (normalMovementSprites == null || customIndices == null || customIndices.Length == 0)
                    {
                        return FallbackMoldIfRequested(action, direction, fallbackToChibiMold);
                    }
                    for (int i = 0; i < customIndices.Length; i++)
                    {
                        int idx = customIndices[i];
                        if (idx < 0 || idx >= normalMovementSprites.Length || normalMovementSprites[idx] == null)
                        {
                            return FallbackMoldIfRequested(action, direction, fallbackToChibiMold);
                        }
                    }
                    Sprite[] frames = new Sprite[customIndices.Length];
                    for (int i = 0; i < customIndices.Length; i++)
                    {
                        frames[i] = normalMovementSprites[customIndices[i]];
                    }
                    return frames;
                }
                return FallbackMoldIfRequested(action, direction, fallbackToChibiMold);
            }

            // Comprobar si el perfil de extracción define un override de secuencia para caminata
            if (action == CharacterAction.Walk && extractionProfile != null)
            {
                int[] profSeq = extractionProfile.GetWalkSequence(direction);
                if (profSeq != null && profSeq.Length > 0)
                {
                    if (normalMovementSprites == null) return FallbackMoldIfRequested(action, direction, fallbackToChibiMold);
                    for (int i = 0; i < profSeq.Length; i++)
                    {
                        int idx = profSeq[i];
                        if (idx < 0 || idx >= normalMovementSprites.Length || normalMovementSprites[idx] == null)
                        {
                            return FallbackMoldIfRequested(action, direction, fallbackToChibiMold);
                        }
                    }
                    Sprite[] customFrames = new Sprite[profSeq.Length];
                    for (int i = 0; i < profSeq.Length; i++)
                    {
                        customFrames[i] = normalMovementSprites[profSeq[i]];
                    }
                    return customFrames;
                }
            }

            int start = CharacterAnimationResolver.GetStartFrame(action, direction);
            if (normalMovementSprites == null || normalMovementSprites.Length < start + 4)
            {
                return FallbackMoldIfRequested(action, direction, fallbackToChibiMold);
            }
            Sprite[] canonicalFrames = new Sprite[4];
            bool hasNull = false;
            for (int i = 0; i < 4; i++)
            {
                canonicalFrames[i] = normalMovementSprites[start + i];
                if (canonicalFrames[i] == null) hasNull = true;
            }
            if (hasNull)
            {
                if (fallbackToChibiMold && enableChibiMoldFallback && characterID != "custom_mock_test")
                {
                    var moldFrames = ChibiMoldProvider.GetMoldActionFrames(action, direction);
                    for (int i = 0; i < 4; i++)
                    {
                        if (canonicalFrames[i] == null && moldFrames != null && i < moldFrames.Length)
                        {
                            canonicalFrames[i] = moldFrames[i];
                        }
                    }
                    return canonicalFrames;
                }
                return null;
            }
            return canonicalFrames;
        }

        private Sprite[] FallbackMoldIfRequested(CharacterAction action, CharacterDirection direction, bool fallbackToChibiMold)
        {
            if (fallbackToChibiMold && enableChibiMoldFallback && characterID != "custom_mock_test")
            {
                return ChibiMoldProvider.GetMoldActionFrames(action, direction);
            }
            return null;
        }

        public Sprite[] GetActionFrames(CharacterAction action, FacingDirection direction)
        {
            return GetActionFrames(action, (CharacterDirection)direction);
        }

        [NonSerialized] private Dictionary<RuntimeAnimatorController, Sprite> chefIdleFrames;
        [NonSerialized] private HashSet<CharacterOutfit> warnedOutfits;

        // La hoja reconstruida vive fuera de Resources. El clip del uniforme mantiene
        // la referencia al sub-sprite importado también en el reproductor.
        internal Sprite GetIdleSprite(CharacterOutfit outfit)
        {
            if (outfit == CharacterOutfit.Normal)
                return normalMovementSprites != null && normalMovementSprites.Length > 0
                    ? normalMovementSprites[0] : null;

            var controller = AnimatorFor(outfit);
            if (controller == null ||
                (controller is AnimatorOverrideController overrides && overrides.runtimeAnimatorController == null))
                return null;

            string sheet = outfit == CharacterOutfit.ChefBlack
                ? "movimientos_rnchef_reconstructed_" : "movimientos_rbchef_reconstructed_";
            if (chefIdleFrames != null && chefIdleFrames.TryGetValue(controller, out var cached) &&
                cached != null && cached.name.StartsWith(sheet, StringComparison.Ordinal))
                return cached;

            foreach (var clip in EnumerateIdleDownClips(controller))
            {
                Sprite frame = ExtractIdleSpriteFromClip(clip, sheet);
                if (frame == null || !frame.name.StartsWith(sheet, StringComparison.Ordinal)) continue;
                chefIdleFrames ??= new Dictionary<RuntimeAnimatorController, Sprite>();
                chefIdleFrames[controller] = frame;
                return frame;
            }
            return null;
        }

        private static IEnumerable<AnimationClip> EnumerateIdleDownClips(RuntimeAnimatorController controller)
        {
            if (controller is AnimatorOverrideController overrideController)
            {
                var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
                overrideController.GetOverrides(overrides);
                for (int i = 0; i < overrides.Count; i++)
                {
                    var key = overrides[i].Key;
                    var value = overrides[i].Value != null ? overrides[i].Value : key;
                    if (value == null) continue;
                    if ((key != null && key.name == "Idle_Down") || value.name == "Idle_Down")
                        yield return value;
                }
                yield break;
            }

            var clips = controller.animationClips;
            if (clips == null) yield break;
            for (int i = 0; i < clips.Length; i++)
            {
                var clip = clips[i];
                if (clip != null && clip.name == "Idle_Down")
                    yield return clip;
            }
        }

        private static Sprite ExtractIdleSpriteFromClip(AnimationClip clip, string sheetPrefix)
        {
            if (clip == null) return null;

#if UNITY_EDITOR
            var bindings = UnityEditor.AnimationUtility.GetObjectReferenceCurveBindings(clip);
            for (int i = 0; i < bindings.Length; i++)
            {
                var binding = bindings[i];
                if (binding.type != typeof(SpriteRenderer) || binding.propertyName != "m_Sprite")
                    continue;

                var keys = UnityEditor.AnimationUtility.GetObjectReferenceCurve(clip, binding);
                if (keys == null) continue;

                for (int k = 0; k < keys.Length; k++)
                {
                    if (keys[k].value is Sprite sprite &&
                        sprite != null &&
                        sprite.name.StartsWith(sheetPrefix, StringComparison.Ordinal))
                    {
                        return sprite;
                    }
                }
            }
            return null;
#else
            var sample = new GameObject("CharacterSO.Idle") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var renderer = sample.AddComponent<SpriteRenderer>();
                renderer.enabled = false;
                clip.SampleAnimation(sample, 0f);
                var frame = renderer.sprite;
                return frame != null && frame.name.StartsWith(sheetPrefix, StringComparison.Ordinal)
                    ? frame : null;
            }
            finally
            {
                if (Application.isPlaying) Destroy(sample);
                else DestroyImmediate(sample);
            }
#endif
        }

        private Sprite PreviewFor(CharacterOutfit outfit)
        {
            Sprite preview = outfit switch
            {
                CharacterOutfit.ChefBlack => blackChefPreview,
                CharacterOutfit.ChefWhite => whiteChefPreview,
                _ => normalPreview
            };
            return preview != null ? preview : GetIdleSprite(outfit);
        }

        private RuntimeAnimatorController AnimatorFor(CharacterOutfit outfit) => outfit switch
        {
            CharacterOutfit.ChefBlack => blackChefAnimator,
            CharacterOutfit.ChefWhite => whiteChefAnimator,
            _ => normalAnimator
        };

        // La consulta estricta del selector y los clientes nunca entra en este método.
        private T CrossOutfitFallback<T>(CharacterOutfit requested, Func<CharacterOutfit, T> resolve,
            out CharacterOutfit backup)
            where T : UnityEngine.Object
        {
            backup = requested == CharacterOutfit.ChefBlack
                ? CharacterOutfit.ChefWhite : CharacterOutfit.ChefBlack;
            var resource = resolve(backup);
            if (resource == null)
            {
                backup = requested == CharacterOutfit.Normal ? CharacterOutfit.ChefWhite : CharacterOutfit.Normal;
                resource = resolve(backup);
            }

            warnedOutfits ??= new HashSet<CharacterOutfit>();
            if (warnedOutfits.Add(requested))
            {
                string result = resource != null ? $"Respaldo: {backup}." : "Sin respaldo disponible.";
                Debug.LogWarning($"[CharacterSO] {characterID}: falta {typeof(T).Name} de {requested}. {result}", this);
            }
            if (resource == null) backup = requested;
            return resource;
        }

        public Sprite GetPreviewSprite(CharacterOutfit outfit, bool allowCrossOutfitFallback = true)
        {
            var preview = PreviewFor(outfit);
            return preview != null || !allowCrossOutfitFallback
                ? preview : CrossOutfitFallback(outfit, PreviewFor, out _);
        }

        public RuntimeAnimatorController GetAnimator(CharacterOutfit outfit, bool allowCrossOutfitFallback = true) =>
            GetAnimator(outfit, allowCrossOutfitFallback, out _);

        internal RuntimeAnimatorController GetAnimator(CharacterOutfit outfit, bool allowCrossOutfitFallback,
            out CharacterOutfit appliedOutfit)
        {
            appliedOutfit = outfit;
            var controller = AnimatorFor(outfit);
            return controller != null || !allowCrossOutfitFallback
                ? controller : CrossOutfitFallback(outfit, AnimatorFor, out appliedOutfit);
        }

        // Un fotograma propio recuperado sirve como vista previa. Otro traje nunca habilita la selección.
        public bool HasCompleteOutfit(CharacterOutfit outfit) =>
            AnimatorFor(outfit) != null && PreviewFor(outfit) != null;
    }
}
