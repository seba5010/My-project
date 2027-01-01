using UnityEngine;
using VillaDelChef.Progression;
using VillaDelChef.Save;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Modo de acceso a la ciudad de Vicuña (05_Vicuna) para el lanzamiento enfocado
    /// en el restaurante (LANZ_SOLO_RESTAURANTE).
    /// </summary>
    public enum CityAccessMode
    {
        /// <summary>La ciudad queda cerrada con el aviso configurable.</summary>
        Bloqueada = 0,
        /// <summary>La ciudad se abre al alcanzar <see cref="CityAccessConfig.requiredLevel"/>.</summary>
        PorNivel = 1,
        /// <summary>La ciudad está abierta (comportamiento urbano completo).</summary>
        Abierta = 2
    }

    /// <summary>
    /// Configuración de acceso a 05_Vicuna SIN tocar SaveData.cs.
    /// Se carga de <c>Resources/Config/CityAccessConfig</c>; si el asset no existe se usan
    /// los valores por defecto de este código (PorNivel, nivel 5; decisión del dueño 2026-12-27),
    /// de modo que la regla rige incluso antes de crear el asset.
    /// Crear el asset ajustable desde: Assets > Create > Villa del Chef > Configuración de acceso a la ciudad,
    /// y guardarlo en <c>Assets/_Projet/Resources/Config/CityAccessConfig.asset</c>.
    /// </summary>
    [CreateAssetMenu(
        fileName = "CityAccessConfig",
        menuName = "Villa del Chef/Configuración de acceso a la ciudad",
        order = 0)]
    public class CityAccessConfig : ScriptableObject
    {
        public const string ResourcesPath = "Config/CityAccessConfig";
        public const string DefaultBlockedMessage = "La ciudad se abre al llegar al nivel 5. ¡Sigue haciendo crecer tu restaurante!";

        [Header("Acceso a Vicuña")]
        [Tooltip("Bloqueada: ciudad cerrada con aviso. PorNivel: se abre al alcanzar requiredLevel. Abierta: sin bloqueo.")]
        public CityAccessMode mode = CityAccessMode.PorNivel;

        [Tooltip("Nivel mínimo del jugador para abrir la ciudad cuando mode = PorNivel.")]
        [Min(1)] public int requiredLevel = 5;

        [Tooltip("Texto mostrado en la puerta, HUD y app del teléfono cuando la ciudad está cerrada.")]
        [TextArea(2, 4)] public string blockedMessage = DefaultBlockedMessage;

        private static CityAccessConfig testOverride;
        private static CityAccessConfig cachedConfig;
        private static CityAccessConfig cachedDefault;

        /// <summary>
        /// Instancia efectiva: override de pruebas > asset en Resources > valores por defecto del código.
        /// </summary>
        public static CityAccessConfig Instance
        {
            get
            {
                if (testOverride != null) return testOverride;

                if (cachedConfig == null)
                {
                    cachedConfig = Resources.Load<CityAccessConfig>(ResourcesPath);
                }
                if (cachedConfig != null) return cachedConfig;

                if (cachedDefault == null)
                {
                    cachedDefault = CreateInstance<CityAccessConfig>();
                    cachedDefault.name = "CityAccessConfig (Default)";
                    cachedDefault.hideFlags = HideFlags.HideAndDontSave;
                }
                return cachedDefault;
            }
        }

        /// <summary>Mensaje de bloqueo saneado (nunca vacío).</summary>
        public string BlockedMessage => string.IsNullOrWhiteSpace(blockedMessage)
            ? DefaultBlockedMessage
            : blockedMessage;

        /// <summary>
        /// Evalúa el acceso a la ciudad según el modo configurado.
        /// Devuelve true si se puede entrar; si no, <paramref name="blockedReason"/> lleva el texto a mostrar.
        /// </summary>
        public bool IsCityAccessible(out string blockedReason)
        {
            blockedReason = string.Empty;

            switch (mode)
            {
                case CityAccessMode.Abierta:
                    return true;

                case CityAccessMode.PorNivel:
                    if (GetCurrentPlayerLevel() >= Mathf.Max(1, requiredLevel))
                    {
                        return true;
                    }
                    break;
            }

            blockedReason = BlockedMessage;
            return false;
        }

        /// <summary>Atajo estático sobre <see cref="Instance"/>.</summary>
        public static bool IsCityAccessAllowed(out string blockedReason)
        {
            return Instance.IsCityAccessible(out blockedReason);
        }

        /// <summary>
        /// Nivel efectivo del jugador: máximo entre el guardado y ProgressionManager
        /// (mismo criterio que QuestManager.GetPlayerLevel, por orden de carga no garantizado).
        /// </summary>
        public static int GetCurrentPlayerLevel()
        {
            int level = 1;

            // ExistingInstance evita que una consulta de solo lectura (puerta, reparto de
            // fragmentos) cree un SaveManager o cargue la partida como efecto lateral.
            SaveData save = SaveManager.ExistingInstance != null ? SaveManager.ExistingInstance.CurrentSave : null;
            if (save != null)
            {
                level = Mathf.Max(level, save.level);
            }

            if (ProgressionManager.Instance != null)
            {
                level = Mathf.Max(level, ProgressionManager.Instance.CurrentLevel);
            }

            return level;
        }

        /// <summary>Redirige la configuración a una instancia de prueba sin tocar Resources.</summary>
        public static void SetOverrideForTests(CityAccessConfig config)
        {
            testOverride = config;
        }

        /// <summary>Limpia el override de pruebas y vuelve a la configuración real.</summary>
        public static void ClearOverrideForTests()
        {
            testOverride = null;
        }

        /// <summary>Descarta la caché de Resources (útil si el asset se crea en caliente).</summary>
        public static void InvalidateCache()
        {
            cachedConfig = null;
        }
    }
}
