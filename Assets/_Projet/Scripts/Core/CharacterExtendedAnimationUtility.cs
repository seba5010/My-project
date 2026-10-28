using System;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Acciones aditivas que viven fuera del contrato canónico de locomoción.
    /// La hoja Extended usa cuatro direcciones por acción y cuatro frames por fila.
    /// </summary>
    public enum CharacterExtendedAction
    {
        Sit = 0,
        Jump = 1,
        Eat = 2,
        Talk = 3
    }

    public static class CharacterExtendedAnimationUtility
    {
        public const int Columns = 4;
        public const int Directions = 4;
        public const int Actions = 4;
        public const int Rows = Actions * Directions;
        public const int TotalFrames = Rows * Columns;

        public static int GetRow(CharacterExtendedAction action, CharacterDirection direction)
        {
            Validate(action, direction);
            return ((int)action * Directions) + (int)direction;
        }

        public static int GetStartFrame(CharacterExtendedAction action, CharacterDirection direction)
        {
            return GetRow(action, direction) * Columns;
        }

        public static int[] GetFrameIndices(CharacterExtendedAction action, CharacterDirection direction)
        {
            int start = GetStartFrame(action, direction);
            return new[] { start, start + 1, start + 2, start + 3 };
        }

        public static string GetStateName(CharacterExtendedAction action, CharacterDirection direction)
        {
            return $"{action}_{direction}".ToLowerInvariant();
        }

        private static void Validate(CharacterExtendedAction action, CharacterDirection direction)
        {
            if ((int)action < 0 || (int)action >= Actions)
                throw new ArgumentOutOfRangeException(nameof(action), action, "Acción Extended inválida.");
            if ((int)direction < 0 || (int)direction >= Directions)
                throw new ArgumentOutOfRangeException(nameof(direction), direction, "Dirección Extended inválida.");
        }
    }
}
