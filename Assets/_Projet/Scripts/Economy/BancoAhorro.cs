using System;
using VillaDelChef.Save;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Cuenta de ahorro del Banco Patito. Paga 1 % por día trabajado, al cerrar el restaurante, sobre lo que estuvo guardado
    /// todo el día y con un máximo: ahorrar ayuda, pero no reemplaza a cocinar.
    /// </summary>
    public static class BancoAhorro
    {
        public const float Interes = 0.01f;
        public const int MaximoQueGana = 500000;

        private static SaveData Partida => SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;

        public static int Saldo => Partida != null ? Partida.bankSavings : 0;

        public static int InteresDe(int guardado) =>
            guardado <= 0 ? 0 : (int)Math.Floor(Math.Min(guardado, MaximoQueGana) * (double)(decimal)Interes);

        public static bool Guardar(int monto)
        {
            var save = Partida;
            var caja = EconomyManager.Instance;
            if (save == null || caja == null || monto <= 0 || monto > int.MaxValue - save.bankSavings || !caja.SpendCoins(monto)) return false;
            save.bankSavings += monto;
            Anotar("Guardaste en tu ahorro", monto);
            return true;
        }

        public static bool Retirar(int monto)
        {
            var save = Partida;
            var caja = EconomyManager.Instance;
            if (save == null || caja == null || monto <= 0 || monto > save.bankSavings) return false;
            save.bankSavings -= monto;
            save.bankInterestBase = Math.Min(save.bankInterestBase, save.bankSavings);
            caja.SettleDeferredIncome(monto); // ya era del jugador: no cuenta como venta
            Anotar("Sacaste de tu ahorro", -monto);
            return true;
        }

        public static bool PagarConDebito(int monto, string concepto)
        {
            var save = Partida;
            if (save == null || monto <= 0 || monto > save.bankSavings) return false;
            save.bankSavings -= monto;
            save.bankInterestBase = Math.Min(save.bankInterestBase, save.bankSavings);
            Anotar(string.IsNullOrWhiteSpace(concepto) ? "Pago con débito" : concepto, -monto);
            return true;
        }

        /// <summary>
        /// Al cerrar. Solo paga una vez por día y si ese día se atendió a alguien (hay boleta).
        /// Lo guardado hoy empieza a ganar mañana, para que nadie deposite justo antes de cerrar.
        /// </summary>
        public static int PagarDia()
        {
            var save = Partida;
            if (save == null) return 0;
            int dia = save.receipts.Count > 0 && save.receipts[0] != null ? save.receipts[0].day : 0;
            if (dia <= save.bankInterestDay) return 0;
            save.bankInterestDay = dia;
            int pago = Math.Min(InteresDe(Math.Min(save.bankInterestBase, save.bankSavings)), int.MaxValue - save.bankSavings);
            save.bankSavings += pago;
            save.bankInterestBase = save.bankSavings;
            if (pago > 0) Anotar("Interés de tu ahorro", pago);
            return pago;
        }

        private static void Anotar(string que, int monto)
        {
            RestaurantPayments.AnotarMovimiento(que, monto);
            SaveManager.Instance.RequestSaveSoon("ahorro_banco");
        }
    }
}
