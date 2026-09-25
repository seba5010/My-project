using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    public enum ProfileValidationStatus
    {
        Valid,
        NeedsReview,
        SourceInvalid
    }

    [Serializable]
    public struct FrameOverride
    {
        public int frameIndex;
        public bool isManual;
        public RectInt manualRect;
        public Vector2 manualOffset;
        public string note;
    }

    /// <summary>
    /// Per-Character Spritesheet Extraction & Calibration Profile (Fase 7.UI.C.1D).
    /// Define exactamente la geometría de extracción, métricas de cuerpo, anclaje de pies
    /// y compensación visual para un personaje específico sin forzar plantillas globales rígidas.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterProfile", menuName = "VillaDelChef/Character Sprite Profile")]
    public class CharacterSpriteExtractionProfile : ScriptableObject
    {
        [Header("Identity & Source Asset")]
        public string characterID;
        public Texture2D sourceTexture;
        public int sourceWidth;
        public int sourceHeight;

        [Header("Frame Geometry (64 Frames)")]
        public const int TotalFrames = 64;
        public RectInt[] frameRects = new RectInt[TotalFrames];
        public RectInt[] frameContentBounds = new RectInt[TotalFrames];
        public Vector2[] frameOffsets = new Vector2[TotalFrames];

        [Header("Normalized Canvas (Per-Character)")]
        public int normalizedCanvasWidth;
        public int normalizedCanvasHeight;

        [Header("Slicing Cuts")]
        public int[] rowCuts = new int[17];
        public int[] columnCuts = new int[5];

        [Header("Body Metrics & Alignment")]
        [Tooltip("Altura mediana en píxeles del cuerpo en la textura fuente (calculada sobre frames Idle/Walk)")]
        public float bodyReferenceHeight = 100f;
        [Tooltip("Ancho mediano en píxeles del cuerpo en la textura fuente")]
        public float bodyReferenceWidth = 50f;
        [Tooltip("Línea base común de apoyo de pies sobre el suelo")]
        public float baselineY = 0f;
        [Tooltip("Factor correctivo de escala visual específica del personaje")]
        public float visualScaleCorrection = 1.0f;
        [Tooltip("Desplazamiento visual local (X, Y) aplicado a VisualRoot sin alterar la posición lógica en la ruta")]
        public Vector2 globalVisualOffset = Vector2.zero;

        [Header("Validation & Eligibility")]
        public ProfileValidationStatus validationStatus = ProfileValidationStatus.Valid;
        public bool ambientEligible = true;

        [Header("Manual Overrides")]
        public List<FrameOverride> manualOverrides = new List<FrameOverride>();

        /// <summary>
        /// Comprueba si existe un override manual para el frame especificado.
        /// </summary>
        public bool TryGetManualOverride(int frameIndex, out FrameOverride frameOverride)
        {
            if (manualOverrides != null)
            {
                for (int i = 0; i < manualOverrides.Count; i++)
                {
                    if (manualOverrides[i].frameIndex == frameIndex && manualOverrides[i].isManual)
                    {
                        frameOverride = manualOverrides[i];
                        return true;
                    }
                }
            }
            frameOverride = default;
            return false;
        }

        /// <summary>
        /// Registra o actualiza un override manual para un frame.
        /// </summary>
        public void SetManualOverride(int frameIndex, RectInt rect, Vector2 offset, string note = "")
        {
            if (manualOverrides == null) manualOverrides = new List<FrameOverride>();

            int existingIndex = manualOverrides.FindIndex(o => o.frameIndex == frameIndex);
            FrameOverride fo = new FrameOverride
            {
                frameIndex = frameIndex,
                isManual = true,
                manualRect = rect,
                manualOffset = offset,
                note = note
            };

            if (existingIndex >= 0)
            {
                manualOverrides[existingIndex] = fo;
            }
            else
            {
                manualOverrides.Add(fo);
            }
        }

        /// <summary>
        /// Remueve un override manual para restaurar la extracción automática.
        /// </summary>
        public void RemoveManualOverride(int frameIndex)
        {
            if (manualOverrides != null)
            {
                manualOverrides.RemoveAll(o => o.frameIndex == frameIndex);
            }
        }
    }
}
