using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Estados de animación admitidos en el sistema ambiental (Living Main Menu).
    /// Mapeados directamente a las filas canónicas del contrato 4x16.
    /// </summary>
    public enum AmbientAnimationState
    {
        IdleDown = 0,
        WalkDown = 1,
        IdleUp = 2,
        WalkUp = 3,
        IdleLeft = 4,
        WalkLeft = 5,
        IdleRight = 6,
        WalkRight = 7,
        Think = 12,
        Celebrate = 15
    }

    /// <summary>
    /// Filas visuales canónicas completas (0-15) de la spritesheet 4x16.
    /// </summary>
    public enum CharacterAnimationRow
    {
        IdleDown = 0,
        WalkDown = 1,
        IdleUp = 2,
        WalkUp = 3,
        IdleLeft = 4,
        WalkLeft = 5,
        IdleRight = 6,
        WalkRight = 7,
        CookDown = 8,
        CookUp = 9,
        CookLeft = 10,
        CookRight = 11,
        Think = 12,
        Pickup = 13,
        CarryServe = 14,
        Celebrate = 15
    }

    /// <summary>
    /// Orientación cardinal de locomoción para personajes 2D.
    /// </summary>
    public enum FacingDirection
    {
        Down,
        Up,
        Left,
        Right
    }

    /// <summary>
    /// Utilidad canónica para normalización de orden visual y mapeo de spritesheets 4x16.
    /// Contrato: 4 columnas x 16 filas = 64 frames.
    /// Origen visual: superior-izquierda. Origen Unity Texture: inferior-izquierda.
    /// </summary>
    public static class CharacterAnimationUtility
    {
        public const int Columns = 4;
        public const int Rows = 16;
        public const int TotalFrames = 64;

        /// <summary>
        /// Ordena un conjunto de sprites importados de una spritesheet 4x16 en orden canónico visual:
        /// 1º: Y descendente (la primera fila visual está arriba en la imagen)
        /// 2º: X ascendente (de izquierda a derecha dentro de cada fila)
        /// Resultado:
        /// canonical[0] = fila 0 (Idle Down), columna 0 (arriba-izquierda)
        /// canonical[63] = fila 15 (Celebrate), columna 3 (abajo-derecha)
        /// </summary>
        public static Sprite[] GetCanonicalSprites(IList<Sprite> importedSprites)
        {
            if (importedSprites == null || importedSprites.Count == 0)
                return Array.Empty<Sprite>();

            List<Sprite> valid = new List<Sprite>();
            for (int i = 0; i < importedSprites.Count; i++)
            {
                if (importedSprites[i] != null)
                    valid.Add(importedSprites[i]);
            }

            if (valid.Count == 0)
                return Array.Empty<Sprite>();

            // Calcular umbral de separación de filas para tolerancia de punto flotante
            float avgHeight = 0f;
            for (int i = 0; i < valid.Count; i++)
            {
                avgHeight += valid[i].rect.height;
            }
            avgHeight /= valid.Count;
            float rowThreshold = Mathf.Max(1.0f, avgHeight * 0.4f);

            valid.Sort((a, b) =>
            {
                float diffY = a.rect.y - b.rect.y;
                if (Mathf.Abs(diffY) > rowThreshold)
                {
                    // Y descendente: mayor Y va primero
                    return b.rect.y.CompareTo(a.rect.y);
                }
                // Misma fila: X ascendente (izquierda a derecha)
                return a.rect.x.CompareTo(b.rect.x);
            });

            return valid.ToArray();
        }

        /// <summary>
        /// Retorna el índice canónico inicial (0..60) para los 4 frames del estado solicitado.
        /// </summary>
        public static int GetStateStartFrame(AmbientAnimationState state)
        {
            switch (state)
            {
                case AmbientAnimationState.IdleDown: return 0;
                case AmbientAnimationState.WalkDown: return 4;
                case AmbientAnimationState.IdleUp: return 8;
                case AmbientAnimationState.WalkUp: return 12;
                case AmbientAnimationState.IdleLeft: return 16;
                case AmbientAnimationState.WalkLeft: return 20;
                case AmbientAnimationState.IdleRight: return 24;
                case AmbientAnimationState.WalkRight: return 28;
                case AmbientAnimationState.Think: return 48; // Fila 13 visual (rowIndex 12 * 4 = 48)
                case AmbientAnimationState.Celebrate: return 60; // Fila 16 visual (rowIndex 15 * 4 = 60)
                default: return 0;
            }
        }

        /// <summary>
        /// Retorna el estado Idle correspondiente a la dirección cardinal dada.
        /// </summary>
        public static AmbientAnimationState GetIdleStateForDirection(FacingDirection direction)
        {
            switch (direction)
            {
                case FacingDirection.Down: return AmbientAnimationState.IdleDown;
                case FacingDirection.Up: return AmbientAnimationState.IdleUp;
                case FacingDirection.Left: return AmbientAnimationState.IdleLeft;
                case FacingDirection.Right: return AmbientAnimationState.IdleRight;
                default: return AmbientAnimationState.IdleDown;
            }
        }

        /// <summary>
        /// Retorna el estado Walk correspondiente a la dirección cardinal dada.
        /// </summary>
        public static AmbientAnimationState GetWalkStateForDirection(FacingDirection direction)
        {
            switch (direction)
            {
                case FacingDirection.Down: return AmbientAnimationState.WalkDown;
                case FacingDirection.Up: return AmbientAnimationState.WalkUp;
                case FacingDirection.Left: return AmbientAnimationState.WalkLeft;
                case FacingDirection.Right: return AmbientAnimationState.WalkRight;
                default: return AmbientAnimationState.WalkDown;
            }
        }

        /// <summary>
        /// Calcula la orientación cardinal basada en el vector delta de desplazamiento en Canvas UI.
        /// delta.y > 0 = desplazamiento hacia arriba (muestra espalda / WalkUp)
        /// delta.y < 0 = desplazamiento hacia abajo (muestra frente / WalkDown)
        /// delta.x > 0 = desplazamiento a la derecha (WalkRight)
        /// delta.x < 0 = desplazamiento a la izquierda (WalkLeft)
        /// </summary>
        public static FacingDirection GetDirectionFromDelta(Vector2 delta)
        {
            if (Mathf.Abs(delta.x) > Mathf.Abs(delta.y))
            {
                return delta.x >= 0 ? FacingDirection.Right : FacingDirection.Left;
            }
            else
            {
                return delta.y >= 0 ? FacingDirection.Up : FacingDirection.Down;
            }
        }

        /// <summary>
        /// Valida la geometría canónica de un arreglo de 64 sprites.
        /// </summary>
        public static bool ValidateCanonicalGeometry(Sprite[] canonical, float textureWidth, float textureHeight, out string errorMsg)
        {
            errorMsg = null;
            if (canonical == null || canonical.Length != TotalFrames)
            {
                errorMsg = $"Cantidad incorrecta de frames: esperado {TotalFrames}, obtenido {(canonical != null ? canonical.Length : 0)}.";
                return false;
            }

            float cellWidth = textureWidth / Columns;
            float cellHeight = textureHeight / Rows;

            // Frame 0: x=0, y=textureHeight - cellHeight
            Sprite s0 = canonical[0];
            if (Mathf.Abs(s0.rect.x - 0f) > 1f || Mathf.Abs(s0.rect.y - (textureHeight - cellHeight)) > 1f)
            {
                errorMsg = $"Frame 0 rect no coincide con fila 0, col 0. Rect: {s0.rect}";
                return false;
            }

            // Frame 3: x=cellWidth*3, y=textureHeight - cellHeight
            Sprite s3 = canonical[3];
            if (Mathf.Abs(s3.rect.x - (cellWidth * 3f)) > 1f || Mathf.Abs(s3.rect.y - (textureHeight - cellHeight)) > 1f)
            {
                errorMsg = $"Frame 3 rect no coincide con fila 0, col 3. Rect: {s3.rect}";
                return false;
            }

            // Frame 60: x=0, y=0
            Sprite s60 = canonical[60];
            if (Mathf.Abs(s60.rect.x - 0f) > 1f || Mathf.Abs(s60.rect.y - 0f) > 1f)
            {
                errorMsg = $"Frame 60 rect no coincide con fila 15, col 0. Rect: {s60.rect}";
                return false;
            }

            // Frame 63: x=cellWidth*3, y=0
            Sprite s63 = canonical[63];
            if (Mathf.Abs(s63.rect.x - (cellWidth * 3f)) > 1f || Mathf.Abs(s63.rect.y - 0f) > 1f)
            {
                errorMsg = $"Frame 63 rect no coincide con fila 15, col 3. Rect: {s63.rect}";
                return false;
            }

            return true;
        }
    }
}
