using System;
using System.Collections.Generic;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Personajes deshabilitados por decisión del dueño. Sus archivos se conservan.
    /// Lista vacía desde el 2027-01-01: el dueño habilitó a Luis, Nikol y Yisus.
    /// Se excluyen de la selección de protagonista, de ayudante y del pool de clientes. Una partida
    /// antigua con uno de ellos como protagonista se respeta; como ayudante se trata como sin ayudante.
    /// </summary>
    public static class TemporarilyDisabledCharacters
    {
        private static readonly HashSet<string> DisabledIds =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public static IReadOnlyCollection<string> Ids => DisabledIds;

        public static bool IsDisabled(string characterId)
        {
            return !string.IsNullOrWhiteSpace(characterId) && DisabledIds.Contains(characterId.Trim());
        }
    }
}
