using System;
using System.Collections.Generic;

namespace VillaDelChef.Save
{
    [Serializable]
    public class CreditLoanSaveEntry
    {
        public int capital;
        public int comision;
        public int cuotas;
        public int pagadas;
        public int vencidas;
        public int recargo;
        public int diaPedido;
        public int diasMora;
        public int recargoAcumulado;
    }

    public partial class SaveData
    {
        public List<CreditLoanSaveEntry> creditLoans = new List<CreditLoanSaveEntry>();
        public int creditLastDay = 0;
        public int creditPenaltyDays = 0;
        public bool creditReported = false;
        public string debitCardNumber = "";
        public string creditCardNumber = "";
    }
}
