using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    public enum IngredientCategory
    {
        Cultivable = 0,
        Comprable = 1,
        Procesado = 2,
        Especial = 3,
        Carnico = 4,
        Conserva = 5,
        Aderezo = 6
    }

    public enum MeatType
    {
        None = 0,
        Vacuno = 1,        // Carne de Vacuno / Res
        Cerdo = 2,         // Carne de Cerdo
        Pollo = 3,         // Ave / Pollo
        Pescado = 4        // Mariscos / Salmón
    }

    public enum PreservationState
    {
        Ambiente = 0,      // Temperatura ambiente / recién cosechado o comprado
        Lavado = 1,        // Lavado en estación de fregadero (+duración, higiene culinaria)
        Refrigerado = 2,   // En refrigerador (-90% degradación)
        Congelado = 3,     // En congelador (100% preservación sin deterioro)
        Descompuesto = 4   // Caducado (reciclable en compostera orgánica)
    }

    public enum PreparationStage
    {
        EnteroCrudo = 0,       // Entero / Con cáscara / Crudo recién cosechado
        PeladoCortado = 1,     // Pelado / Desgranado / Trozado en tabla
        MolidoProcesado = 2,   // Molido / Pasta / Puré en pocillo de greda
        CozinadoFinal = 3,      // Cocido / Horneado / Mezclado (ej. Pino chileno, masa amasada)
        LavadoHigienico = 4,   // Lavado en fregadero con agua fresca
        CongeladoPreservado = 5 // Congelado para conservación a largo plazo
    }

    public enum CookingMethod
    {
        Ninguno = 0,
        Asado = 1,      // Parrilla / Plancha / Grill
        Frito = 2,      // Freidora / Sartén con aceite caliente
        Cocido = 3,     // Olla / Hervido / Al vapor / Estofado
        Horneado = 4    // Horno de piedra o barro
    }

    public enum LeaveningType
    {
        Ninguno = 0,               // No es harina ni agente leudante
        HarinaSinPolvos = 1,       // Harina de trigo pura / Sin polvos de hornear (ideal empanadas crocantes, pastas)
        HarinaConPolvos = 2,       // Harina con polvos químicos de hornear / Leudante (ideal roscas, queques esponjosos)
        PolvoDeHornear = 3,        // Polvo químico leudante concentrado
        LevaduraActiva = 4,        // Levadura viva para fermentación biológica
        MasaFermentada = 5         // Masa leudada con levadura (pan, pizza)
    }

    [CreateAssetMenu(fileName = "NewIngredient", menuName = "VillaDelChef/Ingredient")]
    public class IngredientSO : ScriptableObject
    {
        [Header("General Info")]
        public string ingredientID;
        public string ingredientName;
        [TextArea(2, 4)]
        public string description;
        public IngredientCategory category;
        public Sprite icon;

        [Header("Panadería & Leudado")]
        public LeaveningType leaveningType = LeaveningType.Ninguno;
        [Tooltip("¿Aporta esponjosidad por reacción química o fermentación biológica?")]
        public bool hasLeaveningAgent = false;

        [Header("Tipos de Carne")]
        public MeatType meatType = MeatType.None;

        [Header("Preservación & Conservación")]
        public PreservationState preservationState = PreservationState.Ambiente;
        public bool isPerishable = true;
        [Tooltip("Tiempo en segundos antes de descomponerse a temperatura ambiente (ej: 720s = 12min)")]
        public float shelfLifeSeconds = 720f;
        public IngredientSO washedVariant;
        public IngredientSO frozenVariant;
        public IngredientSO thawedVariant;
        [Tooltip("Bono de satisfacción o propina (%) al usar este ingrediente limpio en un plato")]
        public int hygieneBonus = 0;

        [Header("Técnica Culinaria & Variantes de Cocción")]
        public CookingMethod cookingMethod = CookingMethod.Ninguno;
        [Tooltip("Variante asada a la parrilla, grill o plancha")]
        public IngredientSO roastedVariant;
        [Tooltip("Variante frita en freidora o sartén con aceite")]
        public IngredientSO friedVariant;
        [Tooltip("Variante cocida en olla, hervida al vapor o estofada")]
        public IngredientSO boiledVariant;

        [Header("Fases de Preparación Culinaria")]
        public PreparationStage preparationStage = PreparationStage.EnteroCrudo;
        public IngredientSO nextStage;
        public IngredientSO previousStage;
        public Sprite[] stageSprites;

        [Header("Economy")]
        public int buyPrice = 5;
        public int sellPrice = 2;
        public int unlockLevel = 1;

        /// <summary>
        /// Un ingrediente es comprable solo si tiene precio de compra y no está descompuesto.
        /// La comida descompuesta se conserva para compostaje/venta, pero nunca debe venderse
        /// en el mercado ni en el teléfono (UAT-043).
        /// </summary>
        public bool IsPurchasable => buyPrice > 0 && preservationState != PreservationState.Descompuesto;
    }
}
