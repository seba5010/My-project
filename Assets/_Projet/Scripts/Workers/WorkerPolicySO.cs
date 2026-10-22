using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Workers
{
    /// <summary>
    /// Tipos de política de comportamiento del ayudante.
    /// </summary>
    public enum WorkerPolicyType
    {
        Repartir,     // Prioriza entregas al mostrador y mesas
        Cocinar,      // Prioriza cocción en estaciones
        Limpiar,      // Prioriza limpieza de mesas sucias
        Equilibrado   // Balance entre todas las tareas
    }

    /// <summary>
    /// ScriptableObject que define una política de comportamiento para ayudantes.
    /// Permite configurar pesos de prioridad, concurrencia y preferencias.
    /// </summary>
    [CreateAssetMenu(fileName = "WorkerPolicy", menuName = "Villa del Chef/Workers/Worker Policy", order = 10)]
    public class WorkerPolicySO : ScriptableObject
    {
        [Header("Identidad")]
        public string policyName = "Equilibrado";
        public WorkerPolicyType policyType = WorkerPolicyType.Equilibrado;
        [TextArea(2, 4)]
        public string description = "Política balanceada entre repartir, cocinar y limpiar.";

        [Header("Pesos de Prioridad (0-10)")]
        [Tooltip("Prioridad para entregar platos listos a mesas")]
        [Range(0f, 10f)] public float deliveryWeight = 5f;
        [Tooltip("Prioridad para cocinar en estaciones")]
        [Range(0f, 10f)] public float cookingWeight = 5f;
        [Tooltip("Prioridad para limpiar mesas sucias")]
        [Range(0f, 10f)] public float cleaningWeight = 3f;
        [Tooltip("Prioridad para tomar órdenes de mesas listas")]
        [Range(0f, 10f)] public float orderTakingWeight = 6f;
        [Tooltip("Prioridad para preparación anticipada (mise en place)")]
        [Range(0f, 10f)] public float prepWeight = 2f;

        [Header("Configuración de Concurrencia")]
        [Tooltip("Máximo de tareas concurrentes que puede tener el ayudante")]
        [Range(1, 3)] public int maxConcurrentTasks = 1;
        [Tooltip("Preferir platos ya listos en mostrador sobre cocinar nuevos")]
        public bool preferReadyDishes = true;
        [Tooltip("Preferir órdenes urgentes (paciencia baja) sobre otras")]
        public bool preferUrgentOrders = true;

        [Header("Comportamiento Especial")]
        [Tooltip("Ignorar tareas de limpieza salvo emergencia")]
        public bool skipCleaningUnlessCritical = false;
        [Tooltip("Solo trabajar en estaciones de un tipo específico")]
        public StationType preferredStationType = StationType.None;
        [Tooltip("Distancia máxima en casillas para aceptar tareas (0 = sin límite)")]
        [Range(0, 50)] public int maxTaskDistance = 0;

        /// <summary>
        /// Obtiene el diccionario de pesos normalizados para uso en runtime.
        /// </summary>
        public Dictionary<string, float> GetNormalizedWeights()
        {
            var weights = new Dictionary<string, float>
            {
                { "Delivery", deliveryWeight },
                { "Cooking", cookingWeight },
                { "Cleaning", cleaningWeight },
                { "OrderTaking", orderTakingWeight },
                { "Prep", prepWeight }
            };

            // Normalizar para que sumen 1.0
            float sum = 0f;
            foreach (var v in weights.Values) sum += v;
            if (sum > 0f)
            {
                var keys = new List<string>(weights.Keys);
                foreach (string k in keys) weights[k] /= sum;
            }
            return weights;
        }

        /// <summary>
        /// Crea una política por defecto equilibrada.
        /// </summary>
        public static WorkerPolicySO CreateDefault(string name = "Equilibrado")
        {
            var policy = CreateInstance<WorkerPolicySO>();
            policy.policyName = name;
            policy.policyType = WorkerPolicyType.Equilibrado;
            policy.deliveryWeight = 5f;
            policy.cookingWeight = 5f;
            policy.cleaningWeight = 3f;
            policy.prepWeight = 2f;
            policy.maxConcurrentTasks = 1;
            policy.preferReadyDishes = true;
            policy.preferUrgentOrders = true;
            return policy;
        }

        /// <summary>
        /// Crea política enfocada en repartir.
        /// </summary>
        public static WorkerPolicySO CreateDeliveryFocused(string name = "Repartir")
        {
            var policy = CreateInstance<WorkerPolicySO>();
            policy.policyName = name;
            policy.policyType = WorkerPolicyType.Repartir;
            policy.deliveryWeight = 10f;
            policy.cookingWeight = 2f;
            policy.cleaningWeight = 1f;
            policy.prepWeight = 1f;
            policy.maxConcurrentTasks = 1;
            policy.preferReadyDishes = true;
            policy.preferUrgentOrders = true;
            return policy;
        }

        /// <summary>
        /// Crea política enfocada en cocinar.
        /// </summary>
        public static WorkerPolicySO CreateCookingFocused(string name = "Cocinar")
        {
            var policy = CreateInstance<WorkerPolicySO>();
            policy.policyName = name;
            policy.policyType = WorkerPolicyType.Cocinar;
            policy.deliveryWeight = 2f;
            policy.cookingWeight = 10f;
            policy.cleaningWeight = 1f;
            policy.prepWeight = 3f;
            policy.maxConcurrentTasks = 1;
            policy.preferReadyDishes = false;
            policy.preferUrgentOrders = true;
            return policy;
        }

        /// <summary>
        /// Crea política enfocada en limpiar.
        /// </summary>
        public static WorkerPolicySO CreateCleaningFocused(string name = "Limpiar")
        {
            var policy = CreateInstance<WorkerPolicySO>();
            policy.policyName = name;
            policy.policyType = WorkerPolicyType.Limpiar;
            policy.deliveryWeight = 1f;
            policy.cookingWeight = 1f;
            policy.cleaningWeight = 10f;
            policy.prepWeight = 1f;
            policy.maxConcurrentTasks = 1;
            policy.preferReadyDishes = false;
            policy.preferUrgentOrders = false;
            return policy;
        }
    }
}