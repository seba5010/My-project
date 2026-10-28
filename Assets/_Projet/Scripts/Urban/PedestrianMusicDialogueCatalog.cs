using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Catálogo editable y desacoplado de reacciones y frases de ficción para peatones
    /// que escuchan música agradable de Radio Elqui al pasar cerca del restaurante.
    /// Respeta estrictamente las personalidades y actitudes narrativas sin inventar
    /// opiniones reales de personas existentes.
    /// </summary>
    public static class PedestrianMusicDialogueCatalog
    {
        private static readonly Dictionary<NarrativeAttitude, string[]> AttitudeDialogues =
            new Dictionary<NarrativeAttitude, string[]>
            {
                {
                    NarrativeAttitude.Pragmatico, new[]
                    {
                        "♫ Buena música para acompañar la caminata.",
                        "♫ Ese ritmo ayuda a mantener el paso.",
                        "♫ Buen sonido el que sale del restaurante.",
                        "♫ Se agradece un buen compás mientras uno anda de trámite."
                    }
                },
                {
                    NarrativeAttitude.Curioso, new[]
                    {
                        "♫ ¡Qué interesante selección musical tienen en la radio!",
                        "♫ ¡Qué buen tema! Me dan ganas de saber quién canta.",
                        "♫ ¡Qué agradable melodía! Se escucha clarita desde la calle.",
                        "♫ Da gusto detenerse un momento a escuchar esta canción."
                    }
                },
                {
                    NarrativeAttitude.Acogedor, new[]
                    {
                        "♫ ¡Qué linda melodía tienen puesta!",
                        "♫ ¡Esa canción alegra el corazón al pasar!",
                        "♫ ¡Qué lindo ambiente le dan a Vicuña con esa música!",
                        "♫ Me dio gusto pasar por aquí justo con este tema."
                    }
                }
            };

        private static readonly string[] GenericFallbackLines = new[]
        {
            "♫ ¡Qué buena música tienen puesta!",
            "♫ ¡Me encanta escuchar esta canción al pasar!",
            "♫ ¡Excelente tema en la radio!",
            "♫ ¡Qué agradable ritmo se escucha desde el local!"
        };

        /// <summary>
        /// Obtiene una frase de reacción coherente con la actitud narrativa del personaje.
        /// </summary>
        public static string GetReactionDialogue(CharacterSO character)
        {
            if (character == null)
            {
                int rndIdx = UnityEngine.Random.Range(0, GenericFallbackLines.Length);
                return GenericFallbackLines[rndIdx];
            }

            NarrativeAttitude attitude = character.preferredAttitude;
            if (AttitudeDialogues.TryGetValue(attitude, out string[] lines) && lines.Length > 0)
            {
                int hash = Mathf.Abs((character.characterID + "_" + Time.frameCount).GetHashCode());
                return lines[hash % lines.Length];
            }

            int genericIdx = UnityEngine.Random.Range(0, GenericFallbackLines.Length);
            return GenericFallbackLines[genericIdx];
        }
    }
}
