using System;

namespace VillaDelChef.Customers
{
    /// <summary>
    /// Eventos de diálogo del cliente para el sistema narrativo contextual.
    /// Usado por CustomerOrderDialoguePresenter y CustomerController.
    /// </summary>
    public enum CustomerDialogueEvent
    {
        /// <summary>Cliente llega al restaurante</summary>
        Arrival,
        
        /// <summary>Cliente hace un pedido</summary>
        Order,
        
        /// <summary>Cliente espera pacientemente (inicio)</summary>
        WaitingSoft,
        
        /// <summary>Cliente espera 30s</summary>
        WaitingSoft30,
        
        /// <summary>Cliente espera urgentemente (10s)</summary>
        WaitingUrgent,
        
        /// <summary>Cliente es servido</summary>
        Served,
        
        /// <summary>Cliente se va enojado</summary>
        LeavingAngry,
        
        /// <summary>Cliente cancela pedido</summary>
        Cancelled,
        
        /// <summary>Cliente paga la cuenta</summary>
        Payment,
        
        /// <summary>Cliente deja propina</summary>
        Tip,
        
        /// <summary>Cliente pide la cuenta</summary>
        RequestBill,
        
        /// <summary>Cliente hace pregunta sobre menú</summary>
        MenuInquiry,
        
        /// <summary>Cliente celebra evento especial</summary>
        Celebration,
        
        /// <summary>Cliente comenta sobre el ambiente</summary>
        AmbienceComment,
        
        /// <summary>Cliente solicita recomendación</summary>
        RecommendationRequest
    }
}