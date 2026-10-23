#pragma warning disable UAC1001, UAC1015

using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Narrative;

namespace VillaDelChef.Save
{
    /// <summary>
    /// Extension de SaveData para el sistema de campana y capitulos narrativos (CH01-CH24).
    /// Los campos son nullable a proposito: los capitulos usan el operador ?? para distinguir
    /// una partida vieja sin ese dato de un valor cero legitimo.
    /// Migracion registrada en SaveManager (v13 -> v14).
    /// </summary>
    public partial class SaveData
    {
        // =============================================================
        // CAMPANA Y CAPITULOS NARRATIVOS (v14)
        // =============================================================
        public List<int> calificacionesCliente = null;
        public float? calificacionPromedio = null;
        public bool? campañaCompletada = null;
        public bool? campañaGlobalCompletada = null;
        public int? capitulosDesbloqueados = null;
        public List<string> categoriasDecoracion = null;
        public int? ch01CoinsEarned = null;
        public bool? ch01Completed = null;
        public int? ch01ServicesServed = null;
        public int? ch02ClientsServed = null;
        public int? ch02RecipesCooked = null;
        public bool? ch02Unlocked = null;
        public bool? ch03Unlocked = null;
        public bool? ch04Unlocked = null;
        public bool? ch05Unlocked = null;
        public bool? ch06Unlocked = null;
        public bool? ch07Unlocked = null;
        public bool? ch08Unlocked = null;
        public bool? ch09Unlocked = null;
        public bool? ch10Unlocked = null;
        public bool? ch11Unlocked = null;
        public bool? ch12Unlocked = null;
        public bool? ch13Unlocked = null;
        public bool? ch14Unlocked = null;
        public bool? ch15Unlocked = null;
        public bool? ch16Unlocked = null;
        public bool? ch17Unlocked = null;
        public bool? ch18Unlocked = null;
        public bool? ch19Unlocked = null;
        public bool? ch20Unlocked = null;
        public bool? ch21Unlocked = null;
        public bool? ch22Unlocked = null;
        public bool? ch23Unlocked = null;
        public bool? ch24Unlocked = null;
        public Dictionary<string, int> clientesPorPersonalidad = null;
        public int? clientesUnicosAtendidos = null;
        public List<VillaDelChef.Narrative.Chapter14_LogrosTrofeos.LogroDefinicion> definicionesLogros = null;
        public Dictionary<string, int> elementosPorCategoria = null;
        public VillaDelChef.Narrative.Chapter15_EventosEstacionales.EstaciónActual? estacionActual = null;
        public int? estrellasFinales = null;
        public int? eventosEstacionalesActivados = null;
        public int? experienciaActual = null;
        public int? experienciaSiguienteNivel = null;
        public List<string> finalesPosibles = null;
        public int? frenzyActivations = null;
        public List<VillaDelChef.Narrative.Chapter06_ModoFrenesi.FrenzyHistorial> frenzyHistory = null;
        public int? goldDuringFrenzy = null;
        public bool? helperContracted = null;
        public List<string> helperHistory = null;
        public int? helperOrdersServed = null;
        public float? helperServiceTime = null;
        public int? helperSkillsIndex = null;
        public List<VillaDelChef.Narrative.Chapter22_SistemaClientesAvanzado.HistorialCliente> historialClientes = null;
        public List<VillaDelChef.Narrative.Chapter20_ConstruccionMejorada.HistorialColocacion> historialColocaciones = null;
        public List<VillaDelChef.Narrative.Chapter17_PersonalizacionDecoracion.HistorialElemento> historialElementos = null;
        public List<VillaDelChef.Narrative.Chapter15_EventosEstacionales.EventoEstacionalHistorial> historialEventos = null;
        public List<VillaDelChef.Narrative.Chapter18_GuardadoAvanzado.DatosGuardadoHistorial> historialGuardados = null;
        public List<VillaDelChef.Narrative.Chapter10_SistemaPedidos.HistorialPedido> historialPedidos = null;
        public List<VillaDelChef.Narrative.Chapter24_RecetasCompleto.DatosReceta> historialRecetas = null;
        public List<VillaDelChef.Narrative.Chapter23_AudioCompleto.HistorialAudio> historialReproduccion = null;
        public List<VillaDelChef.Narrative.Chapter08_ResenasFeedback.ReseñaHistorial> historialReseñas = null;
        public List<VillaDelChef.Narrative.Chapter05_MemoriaServicios.ServicioHistorial> historialServicios = null;
        public List<string> historialTutoriales = null;
        public List<string> hitosDesbloqueados = null;
        public List<string> ingredientesCriticos = null;
        public int? ingredientsInStock = null;
        public Dictionary<string, int> ingredientStockDictionary = null;
        public int ingredientStockLevels = 0;
        public List<VillaDelChef.Narrative.MissionSO> listaMisiones = null;
        public List<VillaDelChef.Narrative.Chapter16_MiniJuegosOpcionales.DefinicionMiniJuego> miniJuegosDisponibles = null;
        public int? nivelActual = null;
        public Dictionary<string, bool> ocupacionGrilla = null;
        public int? ordersCompletedWithIngredients = null;
        public List<VillaDelChef.Narrative.Chapter19_TutorialOnboarding.PasoTutorial> pasosTutorialActual = null;
        public int? pedidosEnColaActual = null;
        public float? progresoGeneral = null;
        public int? puntuacionFinalTotal = null;
        public int? recetasMaestria5Estrellas = null;
        public Dictionary<string, int> recetasMetaPorCategoria = null;
        public Dictionary<string, int> recetasPorCategoria = null;
        public int? reputacionEstrellas = null;
        public int? reputacionPuntos = null;
        public int? reseñasNegativas = null;
        public int? reseñasNeutrales = null;
        public int? reseñasPositivas = null;
        public int? stockTotalAcumulado = null;
        public int? suppliersVisited = null;
        public float? tiempoMaximoEspera = null;
        public List<string> tiposPersonalidad = null;
        public int? totalClientesAtendidos = null;
        public int? totalClientesServidos = null;
        public int? totalColocacionesFallidas = null;
        public int? totalElementosDecoracion = null;
        public float? totalFrenzyDurationMinutes = null;
        public int? totalIngredientesDiferentes = null;
        public int? totalLogrosDesbloqueados = null;
        public int? totalMiniJuegosGanados = null;
        public int? totalMiniJuegosJugados = null;
        public int? totalMisionesActivas = null;
        public int? totalMisionesCompletadas = null;
        public int? totalMueblesColocados = null;
        public int? totalNivelesCompletados = null;
        public int? totalPartidasGuardadas = null;
        public int? totalPedidosProcesados = null;
        public int? totalPistasMusica = null;
        public int? totalPlatosCampaña = null;
        public int? totalPlatosServidos = null;
        public int? totalPropinas = null;
        public int? totalRecetasDesbloqueadas = null;
        public int? totalReseñas = null;
        public int? totalSFX = null;
        public int? totalTutorialesCompletados = null;
        public int? tutorialActualIndex = null;
        public int? ultimaRanuraUsada = null;
        public int? ultimoDiaRegistro = null;
        public bool? usarCompresion = null;
        public int versio = 0;
        public float? volumenMusica = null;
        public float? volumenSFX = null;
        public List<string> completedObjectives = new List<string>();
        public List<string> activeMerchants = new List<string>();
        public bool? campanaGlobalCompletada = null;
        /// <summary>
        /// Normaliza las colecciones de campana que puedan venir nulas de partidas antiguas.
        /// </summary>
        public void NormalizeChapterCollections()
        {
            if (finalesPosibles == null) finalesPosibles = new List<string>();
            if (completedObjectives == null) completedObjectives = new List<string>();
            if (activeMerchants == null) activeMerchants = new List<string>();
            if (historialTutoriales == null) historialTutoriales = new List<string>();
            if (hitosDesbloqueados == null) hitosDesbloqueados = new List<string>();
            if (ingredientesCriticos == null) ingredientesCriticos = new List<string>();
            if (tiposPersonalidad == null) tiposPersonalidad = new List<string>();
            if (categoriasDecoracion == null) categoriasDecoracion = new List<string>();
            if (helperHistory == null) helperHistory = new List<string>();
        }
    }
}
