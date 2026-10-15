using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    public enum StationType
    {
        Cocina = 0,
        Parrilla = 1,
        Horno = 2,
        Freidora = 3,
        Cafetera = 4,
        MesaPreparacion = 5,
        Refrigerador = 6,
        MesaEntrega = 7,
        Fregadero = 8,
        Congelador = 9,
        Microondas = 10,
        HornoIndustrial = 11
    }

    [CreateAssetMenu(fileName = "NewStation", menuName = "VillaDelChef/Station")]
    public class StationSO : ScriptableObject
    {
        [Header("Station Details")]
        public string stationID;
        public string stationName;
        public StationType stationType;
        public Sprite icon;
        public int unlockLevel = 1;
        [TextArea(2, 4)]
        public string description;
    }
}
