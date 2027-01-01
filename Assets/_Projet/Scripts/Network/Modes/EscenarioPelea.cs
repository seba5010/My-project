using System;

namespace VillaDelChef.Network.Modes
{
    public enum EscenarioVs
    {
        Cocina = 0,
        Comedor = 1,
        Plaza = 2,
        Cerro = 3,
        Casino = 4,
        Rio = 5,
        Terminal = 6,
        Ring = 7
    }

    /// <summary>
    /// Selección determinista y datos de los escenarios de pelea en Chef VS Chef.
    /// </summary>
    public static class EscenarioPelea
    {
        /// <summary>
        /// Elige un escenario de forma determinista a partir de la semilla de partida,
        /// usando una mezcla propia sin consumir números de ningún System.Random.
        /// </summary>
        public static EscenarioVs Elegir(int semilla) => (EscenarioVs)ElegirIndice(semilla, 0);

        /// <summary>
        /// Igual que <see cref="Elegir"/> sumando escenarios descargados: de 0 a 6 son los propios
        /// y desde 7 los extra. Con cero extra da lo mismo que siempre.
        /// </summary>
        public static int ElegirIndice(int semilla, int extras)
        {
            uint h = unchecked((uint)semilla);
            h ^= h >> 16;
            h *= 0x85EBCA6Bu;
            h ^= h >> 13;
            h *= 0xC2B2AE35u;
            h ^= h >> 16;
            return (int)(h % (uint)(7 + Math.Max(0, extras)));
        }

        public static string Dibujo(EscenarioVs escenario)
        {
            switch (escenario)
            {
                case EscenarioVs.Comedor: return "fondo_comedor";
                case EscenarioVs.Plaza: return "fondo_plaza";
                case EscenarioVs.Cerro: return "fondo_cerro";
                case EscenarioVs.Casino: return "fondo_casino";
                case EscenarioVs.Rio: return "fondo_rio";
                case EscenarioVs.Terminal: return "fondo_terminal";
                case EscenarioVs.Ring: return "fondo_ring";
                default: return "fondo_cocina";
            }
        }

        public const string NombreGimnasio = "Gimnasio Municipal";

        public static string Nombre(EscenarioVs escenario)
        {
            switch (escenario)
            {
                case EscenarioVs.Comedor: return "EL COMEDOR";
                case EscenarioVs.Plaza: return "LA PLAZA";
                case EscenarioVs.Cerro: return "EL CERRO";
                case EscenarioVs.Casino: return "EL CASINO";
                case EscenarioVs.Rio: return "EL PUENTE";
                case EscenarioVs.Terminal: return "EL TERMINAL";
                case EscenarioVs.Ring: return NombreGimnasio;
                default: return "LA COCINA";
            }
        }

        public static EscenarioVs? Parse(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            switch (texto.Trim().ToLowerInvariant())
            {
                case "cocina": return EscenarioVs.Cocina;
                case "comedor": return EscenarioVs.Comedor;
                case "plaza": return EscenarioVs.Plaza;
                case "cerro": return EscenarioVs.Cerro;
                case "casino": return EscenarioVs.Casino;
                case "rio":
                case "río":
                case "puente": return EscenarioVs.Rio;
                case "terminal": return EscenarioVs.Terminal;
                case "ring": return EscenarioVs.Ring;
                default: return null;
            }
        }

        /// <summary>
        /// Decide de forma determinista si el escenario Cerro se juega de día o de noche,
        /// usando una mezcla propia distinta de Elegir sin consumir ningún System.Random.
        /// </summary>
        public static bool EsDeDia(int semilla)
        {
            uint h = unchecked((uint)semilla) ^ 0x9E3779B9u;
            h ^= h >> 15;
            h *= 0x2C1B3C6Du;
            h ^= h >> 12;
            h *= 0x297A2D39u;
            h ^= h >> 15;
            return (h & 1u) == 0u;
        }

        /// <summary>Convierte el argumento de QA (-qaCielo dia|noche) en día (true), noche (false) o automático (null).</summary>
        public static bool? ParseCielo(string texto)
        {
            if (string.IsNullOrWhiteSpace(texto)) return null;
            switch (texto.Trim().ToLowerInvariant())
            {
                case "dia":
                case "día":
                    return true;
                case "noche":
                    return false;
                default:
                    return null;
            }
        }
    }
}
