using System;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Modificadores de diálogo específicos por personaje.
    /// Estos pesos determinan cómo se mezclan las atitudes pragmático, curioso y acogedor
    /// en el diálogo de cada personaje, permitiendo personalización única por NPC.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCharacterDialogueModifiers", menuName = "VillaDelChef/Character Dialogue Modifiers")]
    public class CharacterDialogueModifiers : ScriptableObject
    {
        [Tooltip("Peso de la atitud pragmático en el diálogo de este personaje (0-1)")]
        [Range(0f, 1f)] public float pragmaticoWeight = 0.5f;

        [Tooltip("Peso de la atitud curioso en el diálogo de este personaje (0-1)")]
        [Range(0f, 1f)] public float curiosoWeight = 0.5f;

        [Tooltip("Peso de la atitud acogedor en el diálogo de este personaje (0-1)")]
        [Range(0f, 1f)] public float acogedorWeight = 0.5f;

        [Tooltip("Si el personaje recuerda las misiones completadas con el jugador")]
        public bool remembersCompletedMissions = true;

        [Tooltip("Saludo personalizado cuando el nivel de relación alcanza 3")]
        public string greetingAtLevel3 = "";

        [Tooltip("Saludo personalizado cuando el nivel de relación alcanza 5")]
        public string greetingAtLevel5 = "";

        [Tooltip("Despedida personalizada cuando el nivel de relación alcanza 8")]
        public string farewellAtLevel8 = "";

        [Header("Líneas de Apertura por Actitud (español chileno)")]
        [Tooltip("Línea de apertura cuando el jugador usa la actitud Pragmático. Reemplaza el saludo base del puesto.")]
        [TextArea(1, 3)] public string pragmaticoLine = "";

        [Tooltip("Línea de apertura cuando el jugador usa la actitud Curioso. Reemplaza el saludo base del puesto.")]
        [TextArea(1, 3)] public string curiosoLine = "";

        [Tooltip("Línea de apertura cuando el jugador usa la actitud Acogedor. Reemplaza el saludo base del puesto.")]
        [TextArea(1, 3)] public string acogedorLine = "";

        /// <summary>
        /// Retorna la línea de apertura específica para la actitud indicada.
        /// Retorna cadena vacía si el personaje no tiene una variante autorada.
        /// </summary>
        public string GetAttitudeLine(NarrativeAttitude attitude)
        {
            switch (attitude)
            {
                case NarrativeAttitude.Curioso: return curiosoLine;
                case NarrativeAttitude.Acogedor: return acogedorLine;
                case NarrativeAttitude.Pragmatico:
                default: return pragmaticoLine;
            }
        }

        /// <summary>
        /// Normaliza los pesos para que sumen 1.0.
        /// </summary>
        public void NormalizeWeights()
        {
            float total = pragmaticoWeight + curiosoWeight + acogedorWeight;
            if (total > 0)
            {
                pragmaticoWeight /= total;
                curiosoWeight /= total;
                acogedorWeight /= total;
            }
        }

        /// <summary>
        /// Obtiene el peso total combinado.
        /// </summary>
        public float GetTotalWeight() => pragmaticoWeight + curiosoWeight + acogedorWeight;

        /// <summary>
        /// Verifica si los pesos están balanceados (ningún peso domina excesivamente).
        /// </summary>
        public bool IsBalanced() => pragmaticoWeight >= 0.1f && curiosoWeight >= 0.1f && acogedorWeight >= 0.1f;
    }
}