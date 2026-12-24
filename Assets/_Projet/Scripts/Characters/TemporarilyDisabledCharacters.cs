using System;
using System.Collections.Generic;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Personajes fuera del juego de forma TEMPORAL mientras se rehacen sus hojas
    /// (decisión del dueño 2026-12-24: luis no es chibi; nikol tiene cortes mal hechos y doble frente).
    /// Sus archivos se conservan intactos. Para volver a habilitarlos basta con quitar su ID de esta lista.
    /// Se excluyen de la selección de protagonista, de ayudante y del pool de clientes. Una partida
    /// antigua con uno de ellos como protagonista se respeta; como ayudante se trata como sin ayudante.
    /// </summary>
    public static class TemporarilyDisabledCharacters
    {
        private static readonly HashSet<string> DisabledIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "luis", "nikol" };

        public static IReadOnlyCollection<string> Ids => DisabledIds;

        public static bool IsDisabled(string characterId)
        {
            return !string.IsNullOrWhiteSpace(characterId) && DisabledIds.Contains(characterId.Trim());
        }
    }
}
