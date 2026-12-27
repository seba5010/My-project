using System;
using System.Collections.Generic;

namespace VillaDelChef.Save
{
    [Serializable]
    public class RecuerdoVistoEntry
    {
        public string id = string.Empty;
        public string opcion = string.Empty;
        public int dia = 0;
    }

    public partial class SaveData
    {
        public List<RecuerdoVistoEntry> recuerdosVistos = new List<RecuerdoVistoEntry>();
        public int ultimoRecuerdoDia = 0;
        public bool recuerdoMicroondasPendiente = false;
        public int recuerdoPalitosLimiteDia = 0;
        public bool recuerdoPalitosEntregado = false;
    }
}
