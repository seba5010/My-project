#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    public static class StoryQuestGenerator
    {
        private const string QuestsFolder = "Assets/_Projet/Resources/Quests";
        private const string DefaultMentorSpeaker = "el mentor";

        private readonly struct StoryQuestSpec
        {
            public readonly string QuestID;
            public readonly string Title;
            public readonly int Chapter;
            public readonly int SortOrder;
            public readonly int RequiredLevel;
            public readonly string[] PrerequisiteQuestIDs;
            public readonly QuestType QuestType;
            public readonly string TargetID;
            public readonly int RequiredAmount;
            public readonly int RewardCoins;
            public readonly int RewardXP;
            public readonly string HintText;

            public StoryQuestSpec(
                string questID,
                string title,
                int chapter,
                int sortOrder,
                int requiredLevel,
                string[] prerequisiteQuestIDs,
                QuestType questType,
                string targetID,
                int requiredAmount,
                int rewardCoins,
                int rewardXP,
                string hintText)
            {
                QuestID = questID;
                Title = title;
                Chapter = chapter;
                SortOrder = sortOrder;
                RequiredLevel = requiredLevel;
                PrerequisiteQuestIDs = prerequisiteQuestIDs ?? Array.Empty<string>();
                QuestType = questType;
                TargetID = targetID ?? string.Empty;
                RequiredAmount = requiredAmount;
                RewardCoins = rewardCoins;
                RewardXP = rewardXP;
                HintText = hintText ?? string.Empty;
            }
        }

        private readonly struct MerchantArcSpec
        {
            public readonly string QuestID;
            public readonly int RequiredLevel;
            public readonly string[] PrerequisiteQuestIDs;

            public MerchantArcSpec(string questID, int requiredLevel, string prerequisiteQuestID)
            {
                QuestID = questID;
                RequiredLevel = requiredLevel;
                PrerequisiteQuestIDs = string.IsNullOrEmpty(prerequisiteQuestID)
                    ? Array.Empty<string>()
                    : new[] { prerequisiteQuestID };
            }
        }

        private static readonly StoryQuestSpec[] StorySpecs =
        {
            new StoryQuestSpec(
                "story_01_abrir",
                "Abrir las puertas",
                1, 1, 1,
                Array.Empty<string>(),
                QuestType.ServeCustomers, string.Empty, 3,
                12000, 60,
                "Abre el restaurante y atiende a tus primeros 3 clientes."),

            new StoryQuestSpec(
                "story_02_completo",
                "Completos de la casa",
                1, 2, 1,
                new[] { "story_01_abrir" },
                QuestType.CookDishes, "rec_completo_italiano", 3,
                14000, 65,
                "Prepara completos italianos: la especialidad de la casa."),

            new StoryQuestSpec(
                "story_03_elena",
                "Visita a Elena",
                1, 3, 1,
                new[] { "story_02_completo" },
                QuestType.StartMerchantMission, "quest_elena_01", 1,
                15000, 70,
                "Visita a Elena en la Verdulería del bulevar norte y acepta su encargo."),

            new StoryQuestSpec(
                "story_04_huerta",
                "Tomates de la huerta",
                2, 4, 2,
                new[] { "story_03_elena" },
                QuestType.HarvestCrops, "crop_tomate", 4,
                16000, 75,
                "Siembra y cosecha tomates en tu huerto."),

            new StoryQuestSpec(
                "story_05_tomas",
                "La hornada de Tomás",
                2, 5, 2,
                new[] { "quest_elena_01" },
                QuestType.StartMerchantMission, "quest_tomas_01", 1,
                18000, 80,
                "Tomás, el panadero, necesita ayuda con su primera hornada."),

            new StoryQuestSpec(
                "story_06_reputacion",
                "De boca en boca",
                2, 6, 3,
                new[] { "story_05_tomas" },
                QuestType.ServeCustomers, string.Empty, 15,
                20000, 90,
                "Haz que la villa hable de ti: atiende 15 clientes."),

            new StoryQuestSpec(
                "story_07_bruno",
                "El corte de Bruno",
                3, 7, 3,
                new[] { "story_06_reputacion" },
                QuestType.StartMerchantMission, "quest_bruno_01", 1,
                25000, 100,
                "Bruno, de la Carnicería, quiere conocerte."),

            new StoryQuestSpec(
                "story_08_sofia",
                "Lección de Sofía",
                3, 8, 4,
                new[] { "story_07_bruno" },
                QuestType.StartMerchantMission, "quest_sofia_01", 1,
                28000, 110,
                "Sofía, de Especias y Condimentos, tiene una lección sobre los pedidos."),

            new StoryQuestSpec(
                "story_09_ampliar",
                "Abrir la terraza",
                3, 9, 5,
                new[] { "story_08_sofia" },
                QuestType.UnlockExpansion, "exp_terrace", 1,
                35000, 120,
                "Tu restaurante se queda chico: abre la terraza."),

            new StoryQuestSpec(
                "story_10_lucas",
                "Ordenar el salón",
                4, 10, 5,
                new[] { "story_09_ampliar" },
                QuestType.StartMerchantMission, "quest_lucas_01", 1,
                38000, 130,
                "Lucas te propone ordenar el salón."),

            new StoryQuestSpec(
                "story_11_maestria",
                "Mano de chef",
                4, 11, 6,
                new[] { "story_10_lucas" },
                QuestType.ReachTotalMasteryStars, string.Empty, 5,
                42000, 140,
                "Perfecciona tus recetas hasta juntar 5 estrellas de maestría."),

            new StoryQuestSpec(
                "story_12_marina",
                "Pescado fresco",
                4, 12, 6,
                new[] { "story_11_maestria" },
                QuestType.StartMerchantMission, "quest_marina_01", 1,
                45000, 150,
                "Marina llegó con pescado fresco a la Pescadería."),

            new StoryQuestSpec(
                "story_13_amelia",
                "Alianza con el Terral",
                5, 13, 7,
                new[] { "story_12_marina" },
                QuestType.StartMerchantMission, "quest_amelia_01", 1,
                50000, 160,
                "Amelia, del Hotel Terral, busca un restaurante de confianza."),

            new StoryQuestSpec(
                "story_14_arcos",
                "Lazos de la villa",
                5, 14, 8,
                new[] { "story_13_amelia" },
                QuestType.CompleteMerchantMission, string.Empty, 3,
                55000, 170,
                "Cierra las historias de tres comerciantes."),

            new StoryQuestSpec(
                "story_15_gran_cena",
                "La gran cena de Vicuña",
                5, 15, 9,
                new[] { "story_14_arcos" },
                QuestType.ServeCustomers, string.Empty, 40,
                60000, 180,
                "La gran cena de la villa: atiende 40 clientes en una noche.")
        };

        private static readonly MerchantArcSpec[] MerchantArcSpecs =
        {
            // Elena (entra con story_03_elena)
            new MerchantArcSpec("quest_elena_01", 1, "story_03_elena"),
            new MerchantArcSpec("quest_elena_02", 2, "quest_elena_01"),
            new MerchantArcSpec("quest_elena_03", 2, "quest_elena_02"),

            // Tomás (entra con story_05_tomas)
            new MerchantArcSpec("quest_tomas_01", 2, "story_05_tomas"),
            new MerchantArcSpec("quest_tomas_02", 2, "quest_tomas_01"),
            new MerchantArcSpec("quest_tomas_03", 3, "quest_tomas_02"),

            // Bruno (entra con story_07_bruno)
            new MerchantArcSpec("quest_bruno_01", 3, "story_07_bruno"),
            new MerchantArcSpec("quest_bruno_02", 3, "quest_bruno_01"),
            new MerchantArcSpec("quest_bruno_03", 4, "quest_bruno_02"),

            // Sofía (entra con story_08_sofia)
            new MerchantArcSpec("quest_sofia_01", 4, "story_08_sofia"),
            new MerchantArcSpec("quest_sofia_02", 4, "quest_sofia_01"),
            new MerchantArcSpec("quest_sofia_03", 5, "quest_sofia_02"),

            // Lucas (entra con story_10_lucas)
            new MerchantArcSpec("quest_lucas_01", 5, "story_10_lucas"),
            new MerchantArcSpec("quest_lucas_02", 5, "quest_lucas_01"),
            new MerchantArcSpec("quest_lucas_03", 6, "quest_lucas_02"),

            // Marina (entra con story_12_marina)
            new MerchantArcSpec("quest_marina_01", 6, "story_12_marina"),
            new MerchantArcSpec("quest_marina_02", 6, "quest_marina_01"),
            new MerchantArcSpec("quest_marina_03", 7, "quest_marina_02"),

            // Amelia (entra con story_13_amelia)
            new MerchantArcSpec("quest_amelia_01", 7, "story_13_amelia"),
            new MerchantArcSpec("quest_amelia_02", 8, "quest_amelia_01"),
            new MerchantArcSpec("quest_amelia_03", 8, "quest_amelia_02")
        };

        [MenuItem("Tools/Villa del Chef/Misiones/Generar Columna de Historia")]
        public static void GenerateStoryQuests()
        {
            if (!Directory.Exists(QuestsFolder))
            {
                Directory.CreateDirectory(QuestsFolder);
            }

            int createdCount = 0;
            int updatedStoryCount = 0;
            int updatedMerchantCount = 0;

            foreach (StoryQuestSpec spec in StorySpecs)
            {
                string assetPath = $"{QuestsFolder}/{spec.QuestID}.asset";
                QuestSO quest = AssetDatabase.LoadAssetAtPath<QuestSO>(assetPath);
                bool isNew = quest == null;

                if (isNew)
                {
                    quest = ScriptableObject.CreateInstance<QuestSO>();
                }

                quest.questID = spec.QuestID;
                quest.title = spec.Title;
                quest.description = spec.HintText;
                quest.hintText = spec.HintText;
                quest.category = QuestCategory.Historia;
                quest.chapter = spec.Chapter;
                quest.sortOrder = spec.SortOrder;
                quest.requiredLevel = spec.RequiredLevel;
                quest.prerequisiteQuestIDs = (string[])spec.PrerequisiteQuestIDs.Clone();
                quest.questType = spec.QuestType;
                quest.targetID = spec.TargetID;
                quest.requiredAmount = spec.RequiredAmount;
                quest.rewardCoins = spec.RewardCoins;
                quest.rewardXP = spec.RewardXP;
                quest.storySpeakerName = DefaultMentorSpeaker;

                if (isNew)
                {
                    AssetDatabase.CreateAsset(quest, assetPath);
                    createdCount++;
                }
                else
                {
                    EditorUtility.SetDirty(quest);
                    updatedStoryCount++;
                }
            }

            foreach (MerchantArcSpec arcSpec in MerchantArcSpecs)
            {
                string assetPath = $"{QuestsFolder}/{arcSpec.QuestID}.asset";
                QuestSO quest = AssetDatabase.LoadAssetAtPath<QuestSO>(assetPath);
                if (quest == null)
                {
                    Debug.LogWarning($"[StoryQuestGenerator] No se encontró el asset de arco existente: {assetPath}");
                    continue;
                }

                quest.category = QuestCategory.Comerciante;
                quest.requiredLevel = arcSpec.RequiredLevel;
                quest.prerequisiteQuestIDs = (string[])arcSpec.PrerequisiteQuestIDs.Clone();

                EditorUtility.SetDirty(quest);
                updatedMerchantCount++;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[StoryQuestGenerator] Columna de Historia procesada: {createdCount} creadas, {updatedStoryCount} actualizadas, {updatedMerchantCount} misiones de arco de comerciante actualizadas.");
        }
    }
}
#endif
