using System;
using UnityEngine;

namespace VillaDelChef.Workers
{
    /// <summary>
    /// Razones por las que un ayudante no puede ejecutar una tarea.
    /// Se usa para mostrar feedback visual en la UI (OrderBoardUI, WorkerCardUI).
    /// </summary>
    public enum BlockReason
    {
        None,                   // Sin bloqueo, trabajando normalmente
        MissingIngredients,     // Faltan ingredientes en inventario/frío
        NoStationAvailable,     // No hay estación libre/compatible
        PathBlocked,            // Ruta bloqueada (obstáculo, puerta cerrada)
        CounterFull,            // Mostrador de entrega lleno
        NoValidRecipe,          // No hay receta válida/desbloqueada para la orden
        WaitingForWorker,       // Esperando a que otro ayudante libere recurso
        NoDirtyTables,          // No hay mesas sucias para limpiar
        NoWaitingOrders,        // No hay pedidos en espera
        MiseEnPlaceBlocked,     // Plan de mise en place no puede avanzar
        StationBurnt,           // Estación quemada/requiere limpieza
        ApplianceBusy,          // Electrodoméstico ocupado
        ColdStorageEmpty,       // Almacenamiento en frío vacío
        InventoryFull,          // Inventario lleno (no puede recoger)
        WorkerDisabled,         // Ayudante deshabilitado/controlado por cocina
        Unknown                 // Causa no clasificada
    }

    /// <summary>
    /// Utilidades para trabajar con BlockReason.
    /// </summary>
    public static class WorkerBlockReasonExtensions
    {
        /// <summary>
        /// Obtiene el texto legible en español chileno para la razón de bloqueo.
        /// </summary>
        public static string GetBlockReasonText(this BlockReason reason)
        {
            switch (reason)
            {
                case BlockReason.None:
                    return "Trabajando normalmente";
                case BlockReason.MissingIngredients:
                    return "Faltan ingredientes";
                case BlockReason.NoStationAvailable:
                    return "Sin estación disponible";
                case BlockReason.PathBlocked:
                    return "Pasillo bloqueado";
                case BlockReason.CounterFull:
                    return "Mostrador lleno";
                case BlockReason.NoValidRecipe:
                    return "Receta no válida";
                case BlockReason.WaitingForWorker:
                    return "Esperando a otro ayudante";
                case BlockReason.NoDirtyTables:
                    return "No hay mesas sucias";
                case BlockReason.NoWaitingOrders:
                    return "Sin pedidos en espera";
                case BlockReason.MiseEnPlaceBlocked:
                    return "Mise en place bloqueado";
                case BlockReason.StationBurnt:
                    return "Estación quemada";
                case BlockReason.ApplianceBusy:
                    return "Electrodoméstico ocupado";
                case BlockReason.ColdStorageEmpty:
                    return "Frío vacío";
                case BlockReason.InventoryFull:
                    return "Inventario lleno";
                case BlockReason.WorkerDisabled:
                    return "Ayudante deshabilitado";
                case BlockReason.Unknown:
                default:
                    return "Causa desconocida";
            }
        }

        /// <summary>
        /// Obtiene el texto detallado con contexto (ingrediente, estación, etc.).
        /// </summary>
        public static string GetDetailedText(this BlockReason reason, string context = "")
        {
            string baseText = GetBlockReasonText(reason);
            if (string.IsNullOrEmpty(context)) return baseText;
            return $"{baseText}: {context}";
        }

        /// <summary>
        /// Color asociado a la severidad del bloqueo para UI.
        /// </summary>
        public static Color GetBlockReasonColor(this BlockReason reason)
        {
            switch (reason)
            {
                case BlockReason.None:
                    return new Color(0.2f, 0.8f, 0.3f);      // Verde
                case BlockReason.MissingIngredients:
                    return new Color(0.95f, 0.6f, 0.15f);    // Naranja
                case BlockReason.NoStationAvailable:
                    return new Color(0.9f, 0.3f, 0.2f);      // Rojo
                case BlockReason.PathBlocked:
                    return new Color(0.85f, 0.25f, 0.2f);    // Rojo oscuro
                case BlockReason.CounterFull:
                    return new Color(0.9f, 0.5f, 0.1f);      // Naranja rojizo
                case BlockReason.NoValidRecipe:
                    return new Color(0.7f, 0.4f, 0.8f);      // Púrpura
                case BlockReason.WaitingForWorker:
                    return new Color(0.4f, 0.7f, 0.9f);      // Azul
                case BlockReason.NoDirtyTables:
                case BlockReason.NoWaitingOrders:
                    return new Color(0.5f, 0.5f, 0.5f);      // Gris
                case BlockReason.MiseEnPlaceBlocked:
                    return new Color(0.8f, 0.4f, 0.2f);      // Marrón
                case BlockReason.StationBurnt:
                    return new Color(0.95f, 0.3f, 0.1f);     // Rojo brillante
                case BlockReason.ApplianceBusy:
                    return new Color(0.3f, 0.6f, 0.9f);      // Azul
                case BlockReason.ColdStorageEmpty:
                    return new Color(0.6f, 0.8f, 0.9f);      // Celeste
                case BlockReason.InventoryFull:
                    return new Color(0.9f, 0.7f, 0.2f);      // Amarillo
                case BlockReason.WorkerDisabled:
                    return new Color(0.6f, 0.6f, 0.6f);      // Gris medio
                case BlockReason.Unknown:
                default:
                    return new Color(0.7f, 0.7f, 0.7f);      // Gris claro
            }
        }

        /// <summary>
        /// Indica si el bloqueo es crítico (requiere intervención del jugador).
        /// </summary>
        public static bool IsCritical(this BlockReason reason)
        {
            return reason == BlockReason.NoStationAvailable ||
                   reason == BlockReason.PathBlocked ||
                   reason == BlockReason.CounterFull ||
                   reason == BlockReason.StationBurnt ||
                   reason == BlockReason.InventoryFull;
        }

        /// <summary>
        /// Indica si el bloqueo es temporal (se resuelve solo con el tiempo).
        /// </summary>
        public static bool IsTemporary(this BlockReason reason)
        {
            return reason == BlockReason.WaitingForWorker ||
                   reason == BlockReason.ApplianceBusy ||
                   reason == BlockReason.NoDirtyTables ||
                   reason == BlockReason.NoWaitingOrders;
        }
    }

    /// <summary>
    /// Componente para tracking de bloqueos en WorkerController.
    /// </summary>
    [Serializable]
    public struct WorkerBlockSnapshot
    {
        public BlockReason reason;
        public string context;        // Contexto adicional (ej. "ing_choclo", "Parrilla")
        public float timestamp;       // Time.time cuando se detectó
        public int frameCount;        // Frame cuando se detectó

        public WorkerBlockSnapshot(BlockReason reason, string context = "")
        {
            this.reason = reason;
            this.context = context;
            this.timestamp = Time.time;
            this.frameCount = Time.frameCount;
        }

        public string GetDisplayText()
        {
            return reason.GetDetailedText(context);
        }

        public Color GetDisplayColor()
        {
            return reason.GetBlockReasonColor();
        }

        public bool IsCritical => reason.IsCritical();
        public bool IsTemporary => reason.IsTemporary();
    }
}