using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Variante de diálogo individual con peso y flags requeridos.
    /// </summary>
    [Serializable]
    public struct DialogueVariant
    {
        [Tooltip("ID único de esta variante (para tracking anti-repeat)")]
        public string variantId;

        [Tooltip("Texto del diálogo en español chileno natural, máx 2 líneas")]
        [TextArea(1, 2)]
        public string text;

        [Tooltip("Peso relativo de probabilidad (mayor = más probable)")]
        public float weight;

        [Tooltip("Flags narrativos que deben estar activos para usar esta variante")]
        public string[] requiredFlags;

        [Tooltip("Tags de receta requeridos (ej. chilean, italian, dessert) - opcional")]
        public string[] recipeTags;

        [Tooltip("Tags de franja horaria requeridos (breakfast, lunch, once, dinner) - opcional")]
        public string[] timeOfDayTags;

        [Tooltip("Tags de historia requeridos (first_visit, regular, special_occasion) - opcional")]
        public string[] storyTags;
    }

    /// <summary>
    /// Momento narrativo del cliente (llegada, pedido, espera, servido, fallo).
    /// Contiene múltiples variantes para anti-repeat y filtrado por contexto.
    /// </summary>
    [CreateAssetMenu(fileName = "NewCustomerMoment", menuName = "VillaDelChef/Customer Moment")]
    public class CustomerMomentSO : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("ID único del momento (ej. arrival, order, waiting_60, waiting_30, waiting_10, served, failed)")]
        public string momentId;

        [Header("Filtering")]
        [Tooltip("Arquetipo de cliente al que aplica este momento")]
        public CustomerArchetype archetype = CustomerArchetype.Normal;

        [Tooltip("Tags de receta para filtrar (ej. chilean, italian, dessert, sandwich, soup)")]
        public string[] recipeTags;

        [Tooltip("Tags de franja horaria (breakfast, lunch, once, dinner)")]
        public string[] timeOfDayTags;

        [Tooltip("Tags de historia (first_visit, regular, special_occasion, birthday, anniversary)")]
        public string[] storyTags;

        [Header("Dialogue Variants")]
        [Tooltip("Mínimo 3 variantes por momento para anti-repeat")]
        public DialogueVariant[] dialogueVariants;

        [Header("Priority")]
        [Tooltip("Prioridad de selección: historia activa > arquetipo+receta+franja > arquetipo+franja > arquetipo > general. Mayor = más prioritario.")]
        public int priority = 0;

        [Header("Conditions")]
        [Tooltip("Condiciones tipo 'level>=5', 'has_met_elena', 'story_vdc_story_001_completed'")]
        public string[] conditions;

        /// <summary>
        /// Valida que el momento tenga configuración mínima viable.
        /// </summary>
        public bool IsValid(out string error)
        {
            if (string.IsNullOrWhiteSpace(momentId))
            {
                error = "momentId es requerido";
                return false;
            }

            if (dialogueVariants == null || dialogueVariants.Length == 0)
            {
                error = "Se requiere al menos 1 variante de diálogo";
                return false;
            }

            int validVariants = 0;
            for (int i = 0; i < dialogueVariants.Length; i++)
            {
                var variant = dialogueVariants[i];
                if (string.IsNullOrWhiteSpace(variant.text))
                {
                    continue;
                }
                if (string.IsNullOrWhiteSpace(variant.variantId))
                {
                    dialogueVariants[i].variantId = $"{momentId}_{i}";
                }
                validVariants++;
            }

            if (validVariants == 0)
            {
                error = "Ninguna variante tiene texto válido";
                return false;
            }

            error = null;
            return true;
        }
    }
}