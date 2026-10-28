using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Narrative;
using VillaDelChef.Narrative.Chapters;

namespace VillaDelChef.Narrative.Chapters
{
    /// <summary>
    /// Inicializador global de todos los capítulos de la campaña (CH01-CH12).
    /// Este componente se encarga de instanciar, configurar y conectar todos los
    /// scripts de capítulos individuales, asegurando que la narrativa completa
    /// esté operativa desde el inicio de la partida.
    /// 
    /// Se crea automáticamente por RestaurantBootstrap si no existe en la escena.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChaptersInitializer : MonoBehaviour
    {
        [Header("Configuración")]
        [Tooltip("Referencia al contrato de campaña canónico")]
        [SerializeField] private CampaignContract campaignContract;

        [Tooltip("Si true, inicializa automáticamente al Awake")]
        [SerializeField] private bool autoInitializeOnAwake = true;

        [Header("Estado")]
        [Tooltip("Indica si la inicialización se completó correctamente")]
        [SerializeField] private bool isInitialized = false;

        [Tooltip("Lista de componentes de capítulo instanciados")]
        [SerializeField] private List<MonoBehaviour> chapterComponents = new List<MonoBehaviour>();

        /// <summary>
        /// Instancia singleton para acceso global.
        /// </summary>
        public static ChaptersInitializer Instance { get; private set; }

        /// <summary>
        /// Indica si todos los capítulos han sido inicializados.
        /// </summary>
        public bool IsInitialized => isInitialized;

        /// <summary>
        /// Obtiene el contrato de campaña activo.
        /// </summary>
        public CampaignContract CampaignContract => campaignContract;

        private void Awake()
        {
            // Singleton pattern
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                if (autoInitializeOnAwake)
                {
                    InitializeAllChapters();
                }
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        /// <summary>
        /// Inicializa todos los 12 capítulos de la campaña (CH01-CH12).
        /// Crea los componentes MonoBehaviour correspondientes y los conecta al contrato.
        /// </summary>
        public void InitializeAllChapters()
        {
            if (isInitialized)
            {
                Debug.Log("[ChaptersInitializer] Ya inicializado. Saltando...");
                return;
            }

            // 1. Obtener o cargar el contrato de campaña
            if (campaignContract == null)
            {
                campaignContract = Resources.Load<CampaignContract>("CampaignContracts/Default");
                if (campaignContract == null)
                {
                    campaignContract = Resources.Load<CampaignContract>("CampaignContract");
                }
            }

            // Produccion requiere un asset estable: un contrato volatil perderia
            // identidad y progreso al recargar dominio/escena.
            if (campaignContract == null)
            {
                Debug.LogError("[ChaptersInitializer] Falta Resources/CampaignContracts/Default.asset. La campaña no se inicializará con un contrato volátil.");
                return;
            }

            // Asegurar que el contrato tiene los capítulos inicializados
            if (campaignContract.chapters.Count == 0)
            {
                campaignContract.InitializeDefaultContract();
            }

            // 2. Crear e inicializar cada capítulo
            chapterComponents.Clear();

            // CH01-CH02: Primer Fuego
            var ch01_02 = gameObject.AddComponent<Chapter01_02_PrimerFuego>();
            ch01_02.campaignContract = campaignContract;
            ch01_02.Initialize();
            chapterComponents.Add(ch01_02);

            // CH03: Ingrediente Faltante
            var ch03 = gameObject.AddComponent<Chapter03_IngredienteFaltante>();
            ch03.campaignContract = campaignContract;
            ch03.Initialize();
            chapterComponents.Add(ch03);

            // CH04: Helper Friend
            var ch04 = gameObject.AddComponent<Chapter04_HelperFriend>();
            ch04.campaignContract = campaignContract;
            ch04.Initialize();
            chapterComponents.Add(ch04);

            // CH05: Memoria Servicios
            var ch05 = gameObject.AddComponent<Chapter05_MemoriaServicios>();
            ch05.campaignContract = campaignContract;
            ch05.Initialize();
            chapterComponents.Add(ch05);

            // CH06: Modo Frenesí
            var ch06 = gameObject.AddComponent<Chapter06_ModoFrenesi>();
            ch06.campaignContract = campaignContract;
            ch06.Initialize();
            chapterComponents.Add(ch06);

            // CH07: Reputación Reseñas
            var ch07 = gameObject.AddComponent<Chapter07_ReputacionResenas>();
            ch07.campaignContract = campaignContract;
            ch07.Initialize();
            chapterComponents.Add(ch07);

            // CH08: Reseñas Feedback
            var ch08 = gameObject.AddComponent<Chapter08_ResenasFeedback>();
            ch08.campaignContract = campaignContract;
            ch08.Initialize();
            chapterComponents.Add(ch08);

            // CH09: Inventory Ingredientes
            var ch09 = gameObject.AddComponent<Chapter09_InventoryIngredientes>();
            ch09.campaignContract = campaignContract;
            ch09.Initialize();
            chapterComponents.Add(ch09);

            // CH10: Sistema Pedidos
            var ch10 = gameObject.AddComponent<Chapter10_SistemaPedidos>();
            ch10.campaignContract = campaignContract;
            ch10.Initialize();
            chapterComponents.Add(ch10);

            // CH11: Progresión Final
            var ch11 = gameObject.AddComponent<Chapter11_ProgresionFinal>();
            ch11.campaignContract = campaignContract;
            ch11.Initialize();
            chapterComponents.Add(ch11);

            // CH12: Campaña Completa
            var ch12 = gameObject.AddComponent<Chapter12_CampanaCompleta>();
            ch12.campaignContract = campaignContract;
            ch12.Initialize();
            chapterComponents.Add(ch12);

            // ---------------------------------------------------------------
            // Capítulos de sistema (CH13-CH24): misiones, logros, estaciones,
            // minijuegos, decoración, guardado avanzado, tutorial, construcción,
            // economía CLP, clientes avanzado, audio y catálogo de recetas.
            // ---------------------------------------------------------------
            var ch13 = gameObject.AddComponent<Chapter13_SistemaMisiones>();
            ch13.campaignContract = campaignContract;
            ch13.Initialize();
            chapterComponents.Add(ch13);

            var ch14 = gameObject.AddComponent<Chapter14_LogrosTrofeos>();
            ch14.campaignContract = campaignContract;
            ch14.Initialize();
            chapterComponents.Add(ch14);

            var ch15 = gameObject.AddComponent<Chapter15_EventosEstacionales>();
            ch15.campaignContract = campaignContract;
            ch15.Initialize();
            chapterComponents.Add(ch15);

            var ch16 = gameObject.AddComponent<Chapter16_MiniJuegosOpcionales>();
            ch16.campaignContract = campaignContract;
            ch16.Initialize();
            chapterComponents.Add(ch16);

            var ch17 = gameObject.AddComponent<Chapter17_PersonalizacionDecoracion>();
            ch17.campaignContract = campaignContract;
            ch17.Initialize();
            chapterComponents.Add(ch17);

            var ch18 = gameObject.AddComponent<Chapter18_GuardadoAvanzado>();
            ch18.campaignContract = campaignContract;
            ch18.Initialize();
            chapterComponents.Add(ch18);

            var ch19 = gameObject.AddComponent<Chapter19_TutorialOnboarding>();
            ch19.campaignContract = campaignContract;
            ch19.Initialize();
            chapterComponents.Add(ch19);

            var ch20 = gameObject.AddComponent<Chapter20_ConstruccionMejorada>();
            ch20.campaignContract = campaignContract;
            ch20.Initialize();
            chapterComponents.Add(ch20);

            var ch21 = gameObject.AddComponent<Chapter21_SistemaEconomia>();
            ch21.campaignContract = campaignContract;
            ch21.Initialize();
            chapterComponents.Add(ch21);

            var ch22 = gameObject.AddComponent<Chapter22_SistemaClientesAvanzado>();
            ch22.campaignContract = campaignContract;
            ch22.Initialize();
            chapterComponents.Add(ch22);

            var ch23 = gameObject.AddComponent<Chapter23_AudioCompleto>();
            ch23.campaignContract = campaignContract;
            ch23.Initialize();
            chapterComponents.Add(ch23);

            var ch24 = gameObject.AddComponent<Chapter24_RecetasCompleto>();
            ch24.campaignContract = campaignContract;
            ch24.Initialize();
            chapterComponents.Add(ch24);

            // 3. Sincronizar estado inicial del contrato
            campaignContract.SetCurrentState(CampaignContract.CampaignState.NotStarted);

            isInitialized = true;
            Debug.Log($"[ChaptersInitializer] ✅ Contrato central: {campaignContract.chapters.Count} capítulos (CH01-CH12); componentes narrativos auxiliares: {chapterComponents.Count}.");
            Debug.Log($"[ChaptersInitializer] Contrato activo: {campaignContract.campaignName} ({campaignContract.contractID})");
        }

        /// <summary>
        /// Obtiene un componente de capítulo específico por tipo.
        /// </summary>
        /// <typeparam name="T">Tipo del capítulo (ej. Chapter01_02_PrimerFuego)</typeparam>
        /// <returns>Instancia del capítulo o null si no existe</returns>
        public T GetChapter<T>() where T : MonoBehaviour
        {
            foreach (var comp in chapterComponents)
            {
                if (comp is T chapter) return chapter;
            }
            return null;
        }

        /// <summary>
        /// Verifica si un capítulo específico está inicializado.
        /// </summary>
        /// <param name="chapterType">Tipo del capítulo a verificar</param>
        /// <returns>True si el capítulo existe en la lista</returns>
        public bool HasChapter(Type chapterType)
        {
            foreach (var comp in chapterComponents)
            {
                if (comp.GetType() == chapterType) return true;
            }
            return false;
        }

        /// <summary>
        /// Fuerza la reinicialización de todos los capítulos.
        /// Útil para testing o reset de partida.
        /// </summary>
        [ContextMenu("Reinicializar Todos los Capítulos")]
        public void ReinitializeAllChapters()
        {
            // Limpiar componentes existentes
            foreach (var comp in chapterComponents)
            {
                if (comp != null) DestroyImmediate(comp);
            }
            chapterComponents.Clear();
            isInitialized = false;

            // Reinicializar
            InitializeAllChapters();
        }

        /// <summary>
        /// Determina si un ID de capítulo corresponde a la historia principal canónica (CH01-CH12).
        /// </summary>
        public static bool IsStoryChapter(string chapterID)
        {
            if (string.IsNullOrEmpty(chapterID)) return false;
            if (chapterID.StartsWith("CH") && int.TryParse(chapterID.Substring(2), out int num))
            {
                return num >= 1 && num <= 12;
            }
            return false;
        }

        /// <summary>
        /// Determina si un ID corresponde a módulos de sistema/logros paralelos (CH13-CH24).
        /// </summary>
        public static bool IsSystemModule(string chapterID)
        {
            if (string.IsNullOrEmpty(chapterID)) return false;
            if (chapterID.StartsWith("CH") && int.TryParse(chapterID.Substring(2), out int num))
            {
                return num >= 13 && num <= 24;
            }
            return false;
        }

        /// <summary>
        /// Obtiene el progreso global de la campaña (0-100).
        /// </summary>
        public int GetGlobalCampaignProgress()
        {
            if (campaignContract == null) return 0;
            return Mathf.RoundToInt(campaignContract.GetOverallProgress() * 100f);
        }

        /// <summary>
        /// Verifica si la campaña global está completa.
        /// </summary>
        public bool IsCampaignComplete()
        {
            return campaignContract != null && campaignContract.IsCampaignComplete();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }
    }
}
