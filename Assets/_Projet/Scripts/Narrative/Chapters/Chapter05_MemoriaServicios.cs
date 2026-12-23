using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH05: Memoria de Servicios.
    /// Este capítulo define el sistema de registro y memoria de los servicios prestados
    /// a lo largo de la campaña, permitiendo al jugador ver su progreso histórico.
    /// </summary>
    public class Chapter05_MemoriaServicios : MonoBehaviour
    {
        [Header("Configuración CH05")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de platos servidos")]
        public int totalPlatosServidos = 0;

        [Tooltip("Progreso: Recetas maestría 5★ alcanzadas")]
        public int recetasMaestria5Estrellas = 0;

        [Tooltip("Progreso: Clientes únicos atendidos")]
        public int clientesUnicosAtendidos = 0;

        [Tooltip("Estado: ¿CH05 desbloqueado?")]
        public bool ch05Unlocked = false;

        [Tooltip("Historial de servicios registrados")]
        public List<ServicioHistorial> historialServicios = new List<ServicioHistorial>();

        [Serializable]
        public class ServicioHistorial
        {
            public string fecha; // Formato: "día/mes/año" o timestamp simplificado
            public string recetaID;
            public string clienteID;
            public int monedasGanadas;
            public int satisfaccionCliente; // 1-5
            public bool fueFrenzy; // ¿Fue durante modo frenesí?
        }

        [Tooltip("Configuración: Día en que se reinicia el contador de memoria")]
        public int diaReinicioMemoria = 30; // Cada 30 días de juego

        [Tooltip("Último día de registro")]
        public int ultimoDiaRegistro = 0;
        private bool eventsSubscribed;

        /// <summary>
        /// Inicializa el capítulo 5.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalPlatosServidos = save.totalPlatosServidos >= 0 ? save.totalPlatosServidos : 0;
                recetasMaestria5Estrellas = save.recetasMaestria5Estrellas >= 0 ? save.recetasMaestria5Estrellas : 0;
                clientesUnicosAtendidos = save.clientesUnicosAtendidos >= 0 ? save.clientesUnicosAtendidos : 0;
                ch05Unlocked = save.ch05Unlocked;
                historialServicios = save.historialServicios ?? new List<ServicioHistorial>();
                ultimoDiaRegistro = save.ultimoDiaRegistro >= 0 ? save.ultimoDiaRegistro : 0;
            }

            RefreshMasteryCountFromCanonical(true);

            if (!eventsSubscribed)
            {
                ChapterGameEvents.OnCustomerServedWithRecipe += OnCustomerServed;
                ChapterGameEvents.OnRecipeMasteryUpgraded += OnRecipeMasteryUpgraded;
                eventsSubscribed = true;
            }

            Debug.Log("[Chapter05_MemoriaServicios] Capítulo 5 inicializado");
        }

        /// <summary>
        /// Evento cuando un cliente es servido.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="recipe">Receta que se sirvió</param>
        private void OnCustomerServed(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (recipe == null) return;

            totalPlatosServidos++;

            // La maestria pertenece exclusivamente a RecipeMasteryManager.
            CheckMaestria5Estrella(recipe);

            // Registrar en historial
            RegistrarServicio(customer, recipe);

            // Verificar condición de desbloqueo CH05
            CheckCH05Progress();
        }

        /// <summary>
        /// Verifica si una receta alcanzó maestría 5★.
        /// </summary>
        /// <param name="recipe">Receta a verificar</param>
        private void CheckMaestria5Estrella(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (recipe == null || string.IsNullOrEmpty(recipe.recipeID)) return;
            RefreshMasteryCountFromCanonical(false);
        }

        /// <summary>
        /// Registra un servicio en el historial.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="recipe">Receta servida</param>
        private void RegistrarServicio(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            var servicio = new ServicioHistorial
            {
                fecha = System.DateTime.Now.ToString("dd/MM/yyyy"),
                recetaID = (recipe != null ? recipe.recipeID : null) ?? "desconocida",
                clienteID = (customer != null ? customer.customerID : null) ?? "desconocido",
                monedasGanadas = CalcularMonedasGanadas(recipe),
                satisfaccionCliente = 3, // Valor por defecto, se actualizaría con feedback real
                fueFrenzy = IsCurrentlyInFrenzy()
            };

            historialServicios.Add(servicio);

            // Mantener historial limitado (últimos 100 servicios)
            if (historialServicios.Count > 100)
            {
                historialServicios.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalPlatosServidos = totalPlatosServidos;
                save.recetasMaestria5Estrellas = recetasMaestria5Estrellas;
                save.clientesUnicosAtendidos = clientesUnicosAtendidos;
                save.ch05Unlocked = ch05Unlocked;
                save.historialServicios = historialServicios;
                save.ultimoDiaRegistro = System.DateTime.Now.Day;
            }
        }

        /// <summary>
        /// Calcula las monedas ganadas de una receta.
        /// </summary>
        /// <param name="recipe">Receta servida</param>
        /// <returns>Monedas ganadas</returns>
        private int CalcularMonedasGanadas(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (recipe == null) return 50; // Valor por defecto

            // Base + bonificación por complejidad
            int baseAmount = 50;
            int complexityBonus = 0;

            if (recipe.requiredIngredients != null)
            {
                complexityBonus = recipe.requiredIngredients.Count * 10;
            }

            return baseAmount + complexityBonus;
        }

        /// <summary>
        /// Verifica si el juego está actualmente en modo frenesí.
        /// </summary>
        /// <returns>True si está en modo frenesí</returns>
        private bool IsCurrentlyInFrenzy()
        {
            // En un proyecto completo, esto consultaría FrenzyManager.Instance
            // Por ahora, retorno falso
            return false;
        }

        /// <summary>
        /// Verifica y avanza el progreso CH05.
        /// </summary>
        private void CheckCH05Progress()
        {
            // Condición: Servir 50 platos en total
            if (totalPlatosServidos >= 50 && !ch05Unlocked)
            {
                ch05Unlocked = true;
                Debug.Log("[Chapter05_MemoriaServicios] CH05 desbloqueado: 50 platos servidos");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalPlatosServidos = totalPlatosServidos;
                    save.recetasMaestria5Estrellas = recetasMaestria5Estrellas;
                    save.clientesUnicosAtendidos = clientesUnicosAtendidos;
                    save.ch05Unlocked = true;
                    save.historialServicios = historialServicios;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH05", "Memoria de Servicios");
            }
        }

        /// <summary>
        /// Registra que una receta alcanzó maestría 5★.
        /// </summary>
        /// <param name="recipeID">ID de la receta</param>
        public void RegisterMaestria5Estrella(string recipeID)
        {
            if (string.IsNullOrEmpty(recipeID)) return;
            var mastery = RecipeMasteryManager.Instance;
            if (mastery == null || !mastery.IsRecipeMastered(recipeID)) return;
            RefreshMasteryCountFromCanonical(false);
            CheckCH05Progress();
        }

        public void RefreshMasteryCountFromCanonical(bool loadFromSave)
        {
            var mastery = RecipeMasteryManager.Instance;
            if (mastery == null) return;
            if (loadFromSave) mastery.LoadFromSave();

            int canonicalCount = mastery.GetMasteredRecipesCount();
            if (recetasMaestria5Estrellas == canonicalCount) return;

            recetasMaestria5Estrellas = canonicalCount;
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.recetasMaestria5Estrellas = canonicalCount;
                SaveManager.Instance.MarkDirty();
            }
            Debug.Log($"[Chapter05_MemoriaServicios] Maestria reconciliada: {canonicalCount} recetas 5★ canonicas.");
        }

        /// <summary>
        /// Obtiene el historial de servicios.
        /// </summary>
        /// <returns>Lista de servicios históricos</returns>
        public List<ServicioHistorial> GetHistorialServicios() => historialServicios;

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Platos servidos (40% del progreso)
            currentPoints += Mathf.RoundToInt(40f * totalPlatosServidos / 50f); // Max 40% a 50 platos

            // Recetas 5★ (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * recetasMaestria5Estrellas / 20f); // Max 30% a 20 recetas

            // Clientes únicos (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * clientesUnicosAtendidos / 25f); // Max 30% a 25 clientes

            return Mathf.Clamp(currentPoints, 0, 100);
        }
        /// <summary>
        /// Evento cuando una receta sube de estrellas de maestria.
        /// </summary>
        private void OnRecipeMasteryUpgraded(string recipeID, int newStars)
        {
            if (newStars >= 5)
            {
                RefreshMasteryCountFromCanonical(false);
                CheckCH05Progress();
            }
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            if (eventsSubscribed)
            {
                ChapterGameEvents.OnCustomerServedWithRecipe -= OnCustomerServed;
                ChapterGameEvents.OnRecipeMasteryUpgraded -= OnRecipeMasteryUpgraded;
                eventsSubscribed = false;
            }
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter05Events
    {
        public static event Action OnCH05Unlocked;

        public static void TriggerCH05Unlocked()
        {
            OnCH05Unlocked?.Invoke();
        }
    }
}
