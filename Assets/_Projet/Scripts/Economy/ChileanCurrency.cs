using UnityEngine;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Sistema de formato y economía criolla para Villa del Chef en Moneda Chilena (CLP).
    /// Reglas populares chilenas:
    /// - Menos de 1.000: "Pesos" (monedas de 10, 50, 100, 500 pesos).
    /// - 1.000 o superior: "Lukas" / "Luka" (billetes de mil, dos mil, cinco mil, diez mil y veinte mil).
    /// </summary>
    public static class ChileanCurrency
    {
        public const string CurrencySymbol = "$";
        public const string CurrencyCode = "CLP";
        public const string SingularCoin = "peso";
        public const string PluralCoin = "pesos";
        public const string SingularBill = "Luka";
        public const string PluralBill = "Lukas";

        /// <summary>
        /// Formatea el monto con detalle formal y coloquial chileno.
        /// Ej: "$250 pesos", "$1.000 (1 Luka)", "$2.500 (2.5 Lukas)", "$10.000 (10 Lukas)"
        /// </summary>
        public static string Format(int amount)
        {
            if (amount < 1000)
            {
                return $"${amount:N0} {PluralCoin}";
            }

            int lukasInt = amount / 1000;
            if (amount % 1000 == 0)
            {
                string word = (lukasInt == 1) ? SingularBill : PluralBill;
                return $"${amount:N0} ({lukasInt} {word})";
            }
            else
            {
                float lukasFloat = amount / 1000f;
                return $"${amount:N0} ({lukasFloat:0.#} {PluralBill})";
            }
        }

        /// <summary>
        /// Formato conciso ideal para botones de compra y tarjetas de mercado.
        /// Ej: "$15 pesos", "$500 pesos", "1 Luka", "2.5 Lukas", "12 Lukas"
        /// </summary>
        public static string FormatCompact(int amount)
        {
            if (amount < 1000)
            {
                return $"${amount} {PluralCoin}";
            }

            int lukasInt = amount / 1000;
            if (amount % 1000 == 0)
            {
                string word = (lukasInt == 1) ? SingularBill : PluralBill;
                return $"{lukasInt} {word}";
            }
            else
            {
                float lukasFloat = amount / 1000f;
                return $"{lukasFloat:0.#} {PluralBill}";
            }
        }

        /// <summary>
        /// Formato para ganancias flotantes sobre la cabeza de comensales y recompensas.
        /// Si es menor a 1.000 muestra la moneda de pesos 🪙, si es 1.000 o más muestra el billete de Lukas 💵.
        /// </summary>
        public static string FormatGain(int amount)
        {
            if (amount < 1000)
            {
                return $"+${amount} {PluralCoin} 🪙";
            }

            float lukas = amount / 1000f;
            string word = (amount == 1000) ? SingularBill : PluralBill;
            string numStr = (amount % 1000 == 0) ? (amount / 1000).ToString() : lukas.ToString("0.#");
            return $"+{numStr} {word}! 💵";
        }
    }
}
