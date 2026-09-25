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
    /// Acciones semánticas oficiales del contrato de 64 fotogramas (Fase 7.UI.C.1E).
    /// </summary>
    public enum CharacterAction
    {
        Idle,
        Walk,
        Cook,
        Think,
        Pickup,
        CarryServe,
        Celebrate
    }

    /// <summary>
    /// Orientación cardinal semántica para personajes 2D.
    /// Compatible numéricamente con FacingDirection.
    /// </summary>
    public enum CharacterDirection
    {
        Down = 0,
        Up = 1,
        Left = 2,
        Right = 3
    }

    /// <summary>
    /// Orientación cardinal de locomoción para personajes 2D (preservada para compatibilidad total).
    /// </summary>
    public enum FacingDirection
    {
        Down = 0,
        Up = 1,
        Left = 2,
        Right = 3
    }

    /// <summary>
    /// Política de animación permitida para entornos específicos (Main Menu vs Gameplay).
    /// </summary>
    public enum AmbientAnimationPolicy
    {
        WalkIdleOnly,
        Full
    }

    /// <summary>
    /// Fuente única de verdad para la resolución semántica de animaciones (Action + Direction -> Frames).
    /// Prohíbe el uso de índices numéricos directos en la lógica de gameplay y Main Menu.
    /// </summary>
    public static class CharacterAnimationResolver
    {
        /// <summary>
        /// Comprueba si una acción semántica está permitida bajo la política actual.
        /// En WalkIdleOnly (Main Menu), solo se autorizan Idle y Walk.
        /// </summary>
        public static bool IsActionAllowed(CharacterAction action, AmbientAnimationPolicy policy)
        {
            if (policy == AmbientAnimationPolicy.WalkIdleOnly)
            {
                return action == CharacterAction.Idle || action == CharacterAction.Walk;
            }
            return true;
        }

        /// <summary>
        /// Resuelve la acción y dirección hacia el fotograma canónico inicial (0..60).
        /// Contrato 64 frames:
        /// 0-3: Idle Down, 4-7: Walk Down, 8-11: Idle Up, 12-15: Walk Up
        /// 16-19: Idle Left, 20-23: Walk Left, 24-27: Idle Right, 28-31: Walk Right
        /// 32-35: Cook Down, 36-39: Cook Up, 40-43: Cook Left, 44-47: Cook Right
        /// 48-51: Think, 52-55: Pickup, 56-59: CarryServe, 60-63: Celebrate
        /// </summary>
        public static int GetStartFrame(CharacterAction action, CharacterDirection direction = CharacterDirection.Down)
        {
            switch (action)
            {
                case CharacterAction.Idle:
                    switch (direction)
                    {
                        case CharacterDirection.Down: return 0;
                        case CharacterDirection.Up: return 8;
                        case CharacterDirection.Left: return 16;
                        case CharacterDirection.Right: return 24;
                    }
                    return 0;

                case CharacterAction.Walk:
                    switch (direction)
                    {
                        case CharacterDirection.Down: return 4;
                        case CharacterDirection.Up: return 12;
                        case CharacterDirection.Left: return 20;
                        case CharacterDirection.Right: return 28;
                    }
                    return 4;

                case CharacterAction.Cook:
                    switch (direction)
                    {
                        case CharacterDirection.Down: return 32;
                        case CharacterDirection.Up: return 36;
                        case CharacterDirection.Left: return 40;
                        case CharacterDirection.Right: return 44;
                    }
                    return 32;

                case CharacterAction.Think:
                    return 48; // Frames 48, 49, 50, 51

                case CharacterAction.Pickup:
                    return 52; // Frames 52, 53, 54, 55

                case CharacterAction.CarryServe:
                    return 56; // Frames 56, 57, 58, 59

                case CharacterAction.Celebrate:
                    return 60; // Frames 60, 61, 62, 63

                default:
                    return 0;
            }
        }

        /// <summary>
        /// Retorna el arreglo de 4 índices de fotogramas correspondientes a la acción y dirección.
        /// </summary>
        public static int[] GetFrameIndices(CharacterAction action, CharacterDirection direction = CharacterDirection.Down)
        {
            int start = GetStartFrame(action, direction);
            return new int[] { start, start + 1, start + 2, start + 3 };
        }

        /// <summary>
        /// Resuelve la acción semántica hacia el AmbientAnimationState correspondiente.
        /// </summary>
        public static AmbientAnimationState ResolveState(CharacterAction action, CharacterDirection direction)
        {
            switch (action)
            {
                case CharacterAction.Idle:
                    switch (direction)
                    {
                        case CharacterDirection.Down: return AmbientAnimationState.IdleDown;
                        case CharacterDirection.Up: return AmbientAnimationState.IdleUp;
                        case CharacterDirection.Left: return AmbientAnimationState.IdleLeft;
                        case CharacterDirection.Right: return AmbientAnimationState.IdleRight;
                    }
                    return AmbientAnimationState.IdleDown;

                case CharacterAction.Walk:
                    switch (direction)
                    {
                        case CharacterDirection.Down: return AmbientAnimationState.WalkDown;
                        case CharacterDirection.Up: return AmbientAnimationState.WalkUp;
                        case CharacterDirection.Left: return AmbientAnimationState.WalkLeft;
                        case CharacterDirection.Right: return AmbientAnimationState.WalkRight;
                    }
                    return AmbientAnimationState.WalkDown;

                case CharacterAction.Cook:
                    switch (direction)
                    {
                        case CharacterDirection.Down: return AmbientAnimationState.CookDown;
                        case CharacterDirection.Up: return AmbientAnimationState.CookUp;
                        case CharacterDirection.Left: return AmbientAnimationState.CookLeft;
                        case CharacterDirection.Right: return AmbientAnimationState.CookRight;
                    }
                    return AmbientAnimationState.CookDown;

                case CharacterAction.Think:
                    return AmbientAnimationState.Think;

                case CharacterAction.Pickup:
                    return AmbientAnimationState.Pickup;

                case CharacterAction.CarryServe:
                    return AmbientAnimationState.CarryServe;

                case CharacterAction.Celebrate:
                    return AmbientAnimationState.Celebrate;

                default:
                    return AmbientAnimationState.IdleDown;
            }
        }

        public static AmbientAnimationState ResolveState(CharacterAction action, FacingDirection direction)
        {
            return ResolveState(action, (CharacterDirection)direction);
        }

        /// <summary>
        /// Resuelve de forma inversa la acción semántica de un AmbientAnimationState.
        /// </summary>
        public static bool TryGetAction(AmbientAnimationState state, out CharacterAction action)
        {
            switch (state)
            {
                case AmbientAnimationState.IdleDown:
                case AmbientAnimationState.IdleUp:
                case AmbientAnimationState.IdleLeft:
                case AmbientAnimationState.IdleRight:
                    action = CharacterAction.Idle; return true;
                case AmbientAnimationState.WalkDown:
                case AmbientAnimationState.WalkUp:
                case AmbientAnimationState.WalkLeft:
                case AmbientAnimationState.WalkRight:
                    action = CharacterAction.Walk; return true;
                case AmbientAnimationState.CookDown:
                case AmbientAnimationState.CookUp:
                case AmbientAnimationState.CookLeft:
                case AmbientAnimationState.CookRight:
                    action = CharacterAction.Cook; return true;
                case AmbientAnimationState.Think:
                    action = CharacterAction.Think; return true;
                case AmbientAnimationState.Pickup:
                    action = CharacterAction.Pickup; return true;
                case AmbientAnimationState.CarryServe:
                    action = CharacterAction.CarryServe; return true;
                case AmbientAnimationState.Celebrate:
                    action = CharacterAction.Celebrate; return true;
                default:
                    action = CharacterAction.Idle; return false;
            }
        }

        /// <summary>
        /// Resuelve la orientación cardinal si y solo si el AmbientAnimationState la codifica explícitamente.
        /// Para estados que no codifican dirección (Think, Pickup, CarryServe, Celebrate), devuelve false
        /// y no inventa una orientación artificial.
        /// </summary>
        public static bool TryGetDirection(AmbientAnimationState state, out CharacterDirection direction)
        {
            switch (state)
            {
                case AmbientAnimationState.IdleDown:
                case AmbientAnimationState.WalkDown:
                case AmbientAnimationState.CookDown:
                    direction = CharacterDirection.Down; return true;
                case AmbientAnimationState.IdleUp:
                case AmbientAnimationState.WalkUp:
                case AmbientAnimationState.CookUp:
                    direction = CharacterDirection.Up; return true;
                case AmbientAnimationState.IdleLeft:
                case AmbientAnimationState.WalkLeft:
                case AmbientAnimationState.CookLeft:
                    direction = CharacterDirection.Left; return true;
                case AmbientAnimationState.IdleRight:
                case AmbientAnimationState.WalkRight:
                case AmbientAnimationState.CookRight:
                    direction = CharacterDirection.Right; return true;
                default:
                    direction = CharacterDirection.Down; return false;
            }
        }

        /// <summary>
        /// Resuelve de forma inversa un AmbientAnimationState hacia su acción semántica y orientación cardinal.
        /// Retorna true únicamente cuando el estado codifica inequívocamente tanto la acción como la dirección.
        /// </summary>
        public static bool TryGetActionAndDirection(AmbientAnimationState state, out CharacterAction action, out CharacterDirection direction)
        {
            bool hasAction = TryGetAction(state, out action);
            bool hasDirection = TryGetDirection(state, out direction);
            return hasAction && hasDirection;
        }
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
                case AmbientAnimationState.CookDown: return 32;
                case AmbientAnimationState.CookUp: return 36;
                case AmbientAnimationState.CookLeft: return 40;
                case AmbientAnimationState.CookRight: return 44;
                case AmbientAnimationState.Think: return 48; // Fila 13 visual (rowIndex 12 * 4 = 48)
                case AmbientAnimationState.Pickup: return 52; // Fila 14 visual (rowIndex 13 * 4 = 52)
                case AmbientAnimationState.CarryServe: return 56; // Fila 15 visual (rowIndex 14 * 4 = 56)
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
