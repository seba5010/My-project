using UnityEngine;
using VillaDelChef.Economy;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Reglas y diálogos del Terminal de Buses interurbano de Vicuña.
    /// Mientras <see cref="PuenteCortado"/> sea true, los viajes a otras ciudades están suspendidos,
    /// nunca se cobra ni se inicia viaje y al tocar la boletería, buses, colectivos o personas
    /// aparece su globo de diálogo.
    /// </summary>
    public static class SalidasTerminal
    {
        /// <summary>
        /// Constante única para abrir las salidas interurbanas en el futuro cuando se arregle el puente.
        /// </summary>
        public const bool PuenteCortado = true;

        public const float HoraApertura = 6f;
        public const float HoraCierre = 22f;
        public const string AvisoTerminalCerrado = "El terminal cerró. Abre a las 06:00.";

        public const string TextoBoleteraPrimera =
            "Buenas. El bus sale a $3.500, pero no hay salidas: el río cortó el puente de Pelícana y no se puede llegar a La Serena.";
        public const string TextoBoleteraSegunda =
            "Todavía nada, el puente de Pelícana sigue cortado. Apenas habiliten la pasada a La Serena le vendo su pasaje al tiro.";
        public const string TextoChoferBus =
            "Aquí estoy, con el bus parado. El río se llevó un pedazo del puente de Pelícana y no pasa nadie hacia La Serena.";
        public const string TextoChoferColectivo =
            "El colectivo a La Serena sale a $5.000 por persona, pero con el puente de Pelícana roto no podemos llegar para allá.";
        public const string TextoGuardia =
            "El terminal está abierto, pero no hay viajes. El puente de Pelícana quedó cortado por la crecida del río y el camino a La Serena está cerrado.";
        public const string TextoPasajera =
            "Llevo toda la mañana esperando. Dicen que van a demorar harto en arreglar el puente de Pelícana para poder ir a La Serena.";
        public const string TextoPasajero =
            "Con el puente de Pelícana cortado no se llega a La Serena. Mejor me vuelvo caminando a la plaza y me tomo un cafecito.";

        public static bool EstaAbierto(float hora)
        {
            float h = Mathf.Repeat(hora, 24f);
            return h >= HoraApertura && h < HoraCierre;
        }

        /// <summary>
        /// Intenta comprar un pasaje interurbano. Mientras <see cref="PuenteCortado"/> sea true,
        /// nunca cobra ni inicia viaje.
        /// </summary>
        public static bool IntentarViajeInterurbano(
            string destino,
            bool esColectivo,
            EconomyManager economyOverride,
            out string mensaje)
        {
            if (PuenteCortado)
            {
                mensaje = esColectivo ? TextoChoferColectivo : TextoBoleteraPrimera;
                return false;
            }

            int tarifa = esColectivo
                ? ChileEconomyPrices.TarifaColectivoInterurbanoClp
                : ChileEconomyPrices.TarifaBusInterurbanoClp;
            return ViajeCiudad.TryCobrarYValidarViaje(tarifa, economyOverride, null, out mensaje);
        }

        public static string TextoParaRol(string rol, bool segundaVezBoletera = false)
        {
            string r = (rol ?? string.Empty).Trim().ToLowerInvariant();
            switch (r)
            {
                case "boletera":
                case "boleteria":
                    return segundaVezBoletera ? TextoBoleteraSegunda : TextoBoleteraPrimera;
                case "chofer_bus":
                case "bus":
                    return TextoChoferBus;
                case "chofer_colectivo":
                case "colectivo":
                    return TextoChoferColectivo;
                case "guardia":
                    return TextoGuardia;
                case "pasajera":
                    return TextoPasajera;
                case "pasajero":
                    return TextoPasajero;
                default:
                    return TextoGuardia;
            }
        }
    }
}
