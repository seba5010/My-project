#pragma warning disable UAC1001, UAC1015

using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Narrative;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Save
{
    /// <summary>
    /// Extension de SaveData para el sistema de campana y capitulos narrativos (CH01-CH24).
    /// NOTA: JsonUtility no soporta tipos nullable (int?, bool?, float?) correctamente.
    /// Se usan valores centinela (-1 para int, false para bool, -1f para float) para distinguir
    /// "no inicializado / partida antigua" de valores legítimos. La migración se controla
    /// mediante saveVersion (v14+).
    /// </summary>
    public partial class SaveData
    {
        // =============================================================
        // CAMPANA Y CAPITULOS NARRATIVOS (v14)
        // =============================================================
        public List<int> calificacionesCliente = null;
        public float calificacionPromedio = -1f;
        public bool campañaCompletada = false;
        public bool campañaGlobalCompletada = false;
        public int capitulosDesbloqueados = -1;
        public List<string> categoriasDecoracion = null;
        public int ch01CoinsEarned = -1;
        public bool ch01Completed = false;
        public int ch01ServicesServed = -1;
        public int ch02ClientsServed = -1;
        public int ch02RecipesCooked = -1;
        public bool ch02Unlocked = false;
        public bool ch03Unlocked = false;
        public bool ch04Unlocked = false;
        public bool ch05Unlocked = false;
        public bool ch06Unlocked = false;
        public bool ch07Unlocked = false;
        public bool ch08Unlocked = false;
        public bool ch09Unlocked = false;
        public bool ch10Unlocked = false;
        public bool ch11Unlocked = false;
        public bool ch12Unlocked = false;
        public bool ch13Unlocked = false;
        public bool ch14Unlocked = false;
        public bool ch15Unlocked = false;
        public bool ch16Unlocked = false;
        public bool ch17Unlocked = false;
        public bool ch18Unlocked = false;
        public bool ch19Unlocked = false;
        public bool ch20Unlocked = false;
        public bool ch21Unlocked = false;
        public bool ch22Unlocked = false;
        public bool ch23Unlocked = false;
        public bool ch24Unlocked = false;
        public Dictionary<string, int> clientesPorPersonalidad = null;
        public int clientesUnicosAtendidos = -1;
        public List<VillaDelChef.Narrative.Chapter14_LogrosTrofeos.LogroDefinicion> definicionesLogros = null;
        public Dictionary<string, int> elementosPorCategoria = null;
        public int estacionActual = -1; // -1 = no inicializado, usar enum EstaciónActual si disponible
        public int estrellasFinales = -1;
        public int eventosEstacionalesActivados = -1;
        public int experienciaActual = -1;
        public int experienciaSiguienteNivel = -1;
        public List<string> finalesPosibles = null;
        public int frenzyActivations = -1;
        public List<VillaDelChef.Narrative.Chapter06_ModoFrenesi.FrenzyHistorial> frenzyHistory = null;
        public int goldDuringFrenzy = -1;
        // JsonUtility ignora el antiguo flag serializado. Solo la selección del elenco decide.
        public bool helperContracted => ResolveHelper() != null;

        public CharacterSO ResolveHelper()
        {
            var helper = CharacterSO.ResolveByID(selectedHelperCharacterID);
            if (helper == null || !helper.selectableAsHelper || string.IsNullOrWhiteSpace(helper.characterID))
                return null;
            // Ayudante deshabilitado temporalmente (luis, nikol): la partida queda sin ayudante.
            if (VillaDelChef.Characters.TemporarilyDisabledCharacters.IsDisabled(helper.characterID))
                return null;

            if (!helper.HasCompleteOutfit(CharacterOutfit.ChefWhite) &&
                !helper.HasCompleteOutfit(CharacterOutfit.ChefBlack)) return null;

            var player = CharacterSO.ResolveByID(selectedPlayerCharacterID);
            return helper == player ? null : helper;
        }

        public List<string> helperHistory = null;
        public int helperOrdersServed = -1;
        public float helperServiceTime = -1f;
        public int helperSkillsIndex = -1;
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
        public int ingredientsInStock = -1;
        public Dictionary<string, int> ingredientStockDictionary = null;
        public int ingredientStockLevels = 0;
        public List<VillaDelChef.Narrative.MissionSO> listaMisiones = null;
        public List<VillaDelChef.Narrative.Chapter16_MiniJuegosOpcionales.DefinicionMiniJuego> miniJuegosDisponibles = null;
        public int nivelActual = -1;
        public Dictionary<string, bool> ocupacionGrilla = null;
        public int ordersCompletedWithIngredients = -1;
        public List<VillaDelChef.Narrative.Chapter19_TutorialOnboarding.PasoTutorial> pasosTutorialActual = null;
        public int pedidosEnColaActual = -1;
        public float progresoGeneral = -1f;
        public int puntuacionFinalTotal = -1;
        public int recetasMaestria5Estrellas = -1;
        public Dictionary<string, int> recetasMetaPorCategoria = null;
        public Dictionary<string, int> recetasPorCategoria = null;
        public int reputacionEstrellas = -1;
        public int reputacionPuntos = -1;
        public int reseñasNegativas = -1;
        public int reseñasNeutrales = -1;
        public int reseñasPositivas = -1;
        public int stockTotalAcumulado = -1;
        public int suppliersVisited = -1;
        public float tiempoMaximoEspera = -1f;
        public List<string> tiposPersonalidad = null;
        public int totalClientesAtendidos = -1;
        public int totalClientesServidos = -1;
        public int totalColocacionesFallidas = -1;
        public int totalElementosDecoracion = -1;
        public float totalFrenzyDurationMinutes = -1f;
        public int totalIngredientesDiferentes = -1;
        public int totalLogrosDesbloqueados = -1;
        public int totalMiniJuegosGanados = -1;
        public int totalMiniJuegosJugados = -1;
        public int totalMisionesActivas = -1;
        public int totalMisionesCompletadas = -1;
        public int totalMueblesColocados = -1;
        public int totalNivelesCompletados = -1;
        public int totalPartidasGuardadas = -1;
        public int totalPedidosProcesados = -1;
        public int totalPistasMusica = -1;
        public int totalPlatosCampaña = -1;
        public int totalPlatosServidos = -1;
        public int totalPropinas = -1;
        public int totalRecetasDesbloqueadas = -1;
        public int totalReseñas = -1;
        public int totalSFX = -1;
        public int totalTutorialesCompletados = -1;
        public int tutorialActualIndex = -1;
        public int ultimaRanuraUsada = -1;
        public int ultimoDiaRegistro = -1;
        public bool usarCompresion = false;
        public int versio = 0;
        public float volumenMusica = -1f;
        public float volumenSFX = -1f;
        public List<string> completedObjectives = new List<string>();
        public List<string> activeMerchants = new List<string>();
        public bool campanaGlobalCompletada = false;

        // Ambas grafías existen en JSON. Una campaña completada en cualquiera de ellas se conserva.
        internal bool SyncCampaignCompletion(bool completed = false)
        {
            bool result = completed || campañaGlobalCompletada || campanaGlobalCompletada;
            campañaGlobalCompletada = result;
            campanaGlobalCompletada = result;
            return result;
        }

        /// <summary>
        /// Normaliza las colecciones de campana que puedan venir nulas de partidas antiguas.
        /// </summary>
        public void NormalizeChapterCollections()
        {
            calificacionesCliente ??= new();
            categoriasDecoracion ??= new();
            clientesPorPersonalidad ??= new();
            definicionesLogros ??= new();
            elementosPorCategoria ??= new();
            finalesPosibles ??= new();
            frenzyHistory ??= new();
            helperHistory ??= new();
            historialClientes ??= new();
            historialColocaciones ??= new();
            historialElementos ??= new();
            historialEventos ??= new();
            historialGuardados ??= new();
            historialPedidos ??= new();
            historialRecetas ??= new();
            historialReproduccion ??= new();
            historialReseñas ??= new();
            historialServicios ??= new();
            historialTutoriales ??= new();
            hitosDesbloqueados ??= new();
            ingredientesCriticos ??= new();
            ingredientStockDictionary ??= new();
            listaMisiones ??= new();
            miniJuegosDisponibles ??= new();
            ocupacionGrilla ??= new();
            pasosTutorialActual ??= new();
            recetasMetaPorCategoria ??= new();
            recetasPorCategoria ??= new();
            tiposPersonalidad ??= new();
            completedObjectives ??= new();
            activeMerchants ??= new();
        }
    }
}
