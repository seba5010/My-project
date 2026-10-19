using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Atitudes narrativas del protagonista que afectan el diálogo pero no el gameplay.
    /// Estas atitudes definen cómo el jugador interactúa con los personajes y el mundo,
    /// ofreciendo variantes de diálogo sin cambiar las mecánicas de juego.
    /// </summary>
    public enum NarrativeAttitude
    {
        /// <summary>
        /// Enfocado en soluciones y eficiencia. Prioriza resultados prácticos.
        /// </summary>
        Pragmatico,

        /// <summary>
        /// Inclinado a aprender y explorar. Busca entender el contexto y hacer preguntas.
        /// </summary>
        Curioso,

        /// <summary>
        /// Orientado a la comunidad y el cuidado. Enfocado en hospitalidad y relaciones.
        /// </summary>
        Acogedor
    }
}