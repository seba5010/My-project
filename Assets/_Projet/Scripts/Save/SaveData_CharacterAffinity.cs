using System;
using System.Collections.Generic;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Save
{
    /// <summary>
    /// Extensión parcial de SaveData para persistencia de afinidades entre personajes.
    /// Las afinidades están keyed por un par normalizado e indeterminado de IDs de personaje,
    /// formateado como "idA|idB" con idA < idB (orden alfabético tras NormalizeId).
    /// </summary>
    public partial class SaveData
    {
        /// <summary>
        /// Puntuaciones de afinidad por par de personajes.
        /// Key: par normalizado indeterminado "idA|idB" (idA < idB alfabéticamente).
        /// Value: puntuación en rango [-100, 100].
        /// </summary>
        public Dictionary<string, int> characterAffinityScores = new Dictionary<string, int>();
    }
}
