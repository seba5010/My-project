using System;
using System.Collections.Generic;

namespace VillaDelChef.Save
{
    [Serializable]
    public class TermDepositSaveEntry
    {
        public int monto;
        public int interes;
        public int diasTotal;
        public int diasFaltan;
        public int diaInicio;
    }

    public partial class SaveData
    {
        public List<TermDepositSaveEntry> termDeposits = new List<TermDepositSaveEntry>();
        public List<CreditLoanSaveEntry> branchLoans = new List<CreditLoanSaveEntry>();
        public int branchLastDay = 0;
        public int branchLoanLastDay = 0;
    }
}
