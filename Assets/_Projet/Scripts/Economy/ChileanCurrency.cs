using System.Globalization;

namespace VillaDelChef.Economy
{
    /// <summary>Presentación monetaria chilena consistente: $1.250 / $250.000.</summary>
    public static class ChileanCurrency
    {
        public const string CurrencySymbol = "$";
        public const string CurrencyCode = "CLP";
        public const string SingularCoin = "peso";
        public const string PluralCoin = "pesos";
        public const string SingularBill = "Luka";
        public const string PluralBill = "Lukas";

        private static readonly CultureInfo Chile = CultureInfo.GetCultureInfo("es-CL");

        /// <summary>Precio formal completo en pesos CLP, sin decimales.</summary>
        public static string Format(int amount) => CurrencySymbol + amount.ToString("N0", Chile);

        /// <summary>En tiendas se muestra el precio exacto, nunca una abreviatura ambigua.</summary>
        public static string FormatCompact(int amount) => Format(amount);

        public static string FormatGain(int amount)
            => (amount < 0 ? "-" : "+") + CurrencySymbol
               + ((long)amount < 0 ? -(long)amount : (long)amount).ToString("N0", Chile);

        /// <summary>Solo para diálogos de NPC: texto coloquial no usado en las etiquetas de pago.</summary>
        public static string FormatColloquial(int amount)
        {
            if (amount < 1000) return Format(amount) + " pesos";
            int thousands = amount / 1000;
            return amount % 1000 == 0
                ? thousands + (thousands == 1 ? " luca" : " lucas")
                : Format(amount);
        }
    }
}
