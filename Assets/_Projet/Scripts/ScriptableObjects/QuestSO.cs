using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    public enum QuestType
    {
        CookDishes,
        HarvestCrops,
        ServeCustomers,
        EarnCoins,
        BuyFurniture,
        CollectIngredients,
        CraftItems,
        UnlockExpansion,
        MasterRecipe,
        ReachTotalMasteryStars,
        ReachRecipeStars,
        // Merchant-related quest types
        StartMerchantMission,
        CompleteMerchantMission,
        UnlockMerchantRecipe,
        ImproveMerchantRelationship,
        // L3-07f: usar un Milagro (targetID = miracleID, vacío = cualquiera). Agregado al final para no romper serialización.
        UseMiracle,
        // L4-12: descubrir una receta mediante experimentación culinaria (targetID = recipeID descubierta).
        DescubrirRecetaExperimentando = 16
    }

    public enum QuestCategory
    {
        Historia,
        Comerciante,
        Diaria,
        Secundaria
    }

    [CreateAssetMenu(fileName = "NewQuest", menuName = "VillaDelChef/Quest")]
    public class QuestSO : ScriptableObject
    {
        [Header("Quest Identity")]
        public string questID;
        public string title;
        [TextArea(2, 3)]
        public string description;
        public QuestType questType;
        public Sprite icon;

        [Header("Goal")]
        [Tooltip("Specific target ID, e.g. recipeID, cropID, or empty for any")]
        public string targetID;
        public int requiredAmount = 5;

        [Header("Rewards")]
        public int rewardCoins = 100;
        public int rewardXP = 30;
        public int rewardReputation = 5;
        public string storySpeakerName = "";
        public RecipeSO unlockedRecipeReward;
        public FurnitureSO unlockedFurnitureReward;

        // Legacy / PhoneUI compatibility aliases
        public string questTitle => title;
        public int targetAmount => requiredAmount;
        public int goldReward => rewardCoins;
        public int xpReward => rewardXP;

        [Header("Merchant Fields (Phase 2+)")]
        /// <summary>
        /// ID of the merchant associated with this quest (empty if not merchant-related)
        /// </summary>
        public string merchantID = "";

        /// <summary>
        /// Relationship change applied when quest completes (positive = increase, negative = decrease)
        /// </summary>
        public int relationshipChange = 0;

        /// <summary>
        /// Whether this quest is part of a merchant's story arc
        /// </summary>
        public bool isPartOfArc = false;

        /// <summary>
        /// If true, this is the parent arc quest; child quests have parentArcID set
        /// </summary>
        public bool parentArc = false;

        /// <summary>
        /// ID of the parent arc quest, if this is a child quest in an arc
        /// </summary>
        public string parentArcID = "";

        /// <summary>
        /// Minimum player attitude required to start this quest
        /// </summary>
        public NarrativeAttitude requiredAttitude = NarrativeAttitude.Pragmatico;

        /// <summary>
        /// Si es true, requiredAttitude bloquea la aceptación de esta misión de arco
        /// (los capítulos finales piden la actitud preferida del comerciante).
        /// Una vez aceptada, la actitud ya no se vuelve a evaluar.
        /// </summary>
        public bool requiresSpecificAttitude = false;

        [Header("Progression Column (L2)")]
        /// <summary>
        /// Nivel mínimo del jugador requerido para desbloquear esta misión.
        /// </summary>
        public int requiredLevel = 1;

        /// <summary>
        /// IDs de misiones que deben estar completadas antes de habilitar esta misión.
        /// </summary>
        public string[] prerequisiteQuestIDs = new string[0];

        /// <summary>
        /// Categoría en la columna de progresión (por defecto Secundaria).
        /// Si isPartOfArc es true o merchantID no está vacío, QuestManager la trata como Comerciante.
        /// </summary>
        public QuestCategory category = QuestCategory.Secundaria;

        /// <summary>
        /// Capítulo de progresión para ordenar la cola de misiones disponibles.
        /// </summary>
        public int chapter = 0;

        /// <summary>
        /// Orden dentro del capítulo para desempate en la cola de misiones disponibles.
        /// </summary>
        public int sortOrder = 0;

        /// <summary>
        /// Pista corta de dónde ir o qué hacer para orientar al jugador.
        /// </summary>
        [TextArea(2, 3)]
        public string hintText = string.Empty;
    }
}
