#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Generador de Editor para crear/actualizar de forma idempotente 12 encargos diarios
    /// (QuestCategory.Diaria) en Assets/_Projet/Resources/Quests/Daily/ (VDC-L3-01).
    /// </summary>
    public static class DailyQuestGenerator
    {
        public const string DailyQuestsFolder = "Assets/_Projet/Resources/Quests/Daily";
        public const int ExpectedDailyQuestCount = 12;

        private readonly struct DailyQuestSpec
        {
            public readonly string QuestID;
            public readonly string Title;
            public readonly int SortOrder;
            public readonly int RequiredLevel;
            public readonly QuestType QuestType;
            public readonly string TargetID;
            public readonly int RequiredAmount;
            public readonly int RewardCoins;
            public readonly int RewardXP;
            public readonly string HintText;

            public DailyQuestSpec(
                string questID,
                string title,
                int sortOrder,
                int requiredLevel,
                QuestType questType,
                string targetID,
                int requiredAmount,
                int rewardCoins,
                int rewardXP,
                string hintText)
            {
                QuestID = questID;
                Title = title;
                SortOrder = sortOrder;
                RequiredLevel = requiredLevel;
                QuestType = questType;
                TargetID = targetID ?? string.Empty;
                RequiredAmount = requiredAmount;
                RewardCoins = rewardCoins;
                RewardXP = rewardXP;
                HintText = hintText ?? string.Empty;
            }
        }

        private static readonly DailyQuestSpec[] DailySpecs =
        {
            // Nivel 1 (6 misiones disponibles desde el día 1 para garantizar variedad en el sorteo de 3)
            new DailyQuestSpec(
                "daily_01_serve_3",
                "Servicio de la mañana",
                1, 1,
                QuestType.ServeCustomers, string.Empty, 3,
                1500, 25,
                "Atiende a 3 clientes durante la jornada."),

            new DailyQuestSpec(
                "daily_02_earn_5000",
                "Caja en marcha",
                2, 1,
                QuestType.EarnCoins, string.Empty, 5000,
                1500, 25,
                "Reúne 5.000 monedas en ventas del restaurante."),

            new DailyQuestSpec(
                "daily_03_cook_completo",
                "Antojo de completos",
                3, 1,
                QuestType.CookDishes, "rec_completo_italiano", 2,
                1800, 30,
                "Prepara 2 Completos Italianos recién hechos."),

            new DailyQuestSpec(
                "daily_04_cook_pan_amasado",
                "Pan calentito",
                4, 1,
                QuestType.CookDishes, "rec_pan_amasado", 2,
                1800, 30,
                "Hornea 2 Panes Amasados para acompañar la mesa."),

            new DailyQuestSpec(
                "daily_05_harvest_tomate",
                "Cosecha de tomates",
                5, 1,
                QuestType.HarvestCrops, "crop_tomate", 3,
                1600, 25,
                "Cosecha 3 tomates frescos en tu huerto."),

            new DailyQuestSpec(
                "daily_06_cook_ensalada",
                "Frescura chilena",
                6, 1,
                QuestType.CookDishes, "rec_ensalada_chilena", 2,
                1800, 30,
                "Prepara 2 Ensaladas Chilenas Frescas."),

            // Nivel 2
            new DailyQuestSpec(
                "daily_07_serve_6",
                "Comedor animado",
                7, 2,
                QuestType.ServeCustomers, string.Empty, 6,
                2200, 35,
                "Atiende a 6 comensales hoy."),

            new DailyQuestSpec(
                "daily_08_cook_sopaipillas",
                "Tarde de sopaipillas",
                8, 2,
                QuestType.CookDishes, "rec_sopaipillas", 3,
                2400, 35,
                "Prepara 3 porciones de Sopaipillas Tradicionales."),

            new DailyQuestSpec(
                "daily_09_harvest_any",
                "Manos a la tierra",
                9, 2,
                QuestType.HarvestCrops, string.Empty, 4,
                2000, 30,
                "Cosecha 4 cultivos cualesquiera en tu huerto."),

            // Nivel 3
            new DailyQuestSpec(
                "daily_10_cook_ave_palta",
                "Clásico de once",
                10, 3,
                QuestType.CookDishes, "rec_ave_palta", 2,
                2800, 40,
                "Prepara 2 sándwiches Ave Palta."),

            // Nivel 4
            new DailyQuestSpec(
                "daily_11_earn_15000",
                "Buena recaudación",
                11, 4,
                QuestType.EarnCoins, string.Empty, 15000,
                3200, 45,
                "Gana 15.000 monedas atendiendo pedidos."),

            // Nivel 5
            new DailyQuestSpec(
                "daily_12_serve_10",
                "Salón lleno",
                12, 5,
                QuestType.ServeCustomers, string.Empty, 10,
                3800, 50,
                "Atiende a 10 clientes durante el día.")
        };

        [MenuItem("Tools/Villa del Chef/Misiones/Generar Encargos Diarios (12)")]
        public static void GenerateDailyQuests()
        {
            GenerateDailyQuestsInternal();
        }

        public static int GenerateDailyQuestsInternal()
        {
            if (!Directory.Exists(DailyQuestsFolder))
            {
                Directory.CreateDirectory(DailyQuestsFolder);
            }

            int createdCount = 0;
            int updatedCount = 0;

            foreach (DailyQuestSpec spec in DailySpecs)
            {
                string assetPath = $"{DailyQuestsFolder}/{spec.QuestID}.asset";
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
                quest.category = QuestCategory.Diaria;
                quest.chapter = 0;
                quest.sortOrder = spec.SortOrder;
                quest.requiredLevel = spec.RequiredLevel;
                quest.prerequisiteQuestIDs = Array.Empty<string>();
                quest.questType = spec.QuestType;
                quest.targetID = spec.TargetID;
                quest.requiredAmount = spec.RequiredAmount;
                quest.rewardCoins = spec.RewardCoins;
                quest.rewardXP = spec.RewardXP;
                quest.rewardReputation = 2;
                quest.isPartOfArc = false;
                quest.parentArc = false;
                quest.merchantID = string.Empty;
                quest.parentArcID = string.Empty;

                if (isNew)
                {
                    AssetDatabase.CreateAsset(quest, assetPath);
                    createdCount++;
                }
                else
                {
                    EditorUtility.SetDirty(quest);
                    updatedCount++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[DailyQuestGenerator] Encargos diarios procesados en {DailyQuestsFolder}: {createdCount} creados, {updatedCount} actualizados (total {DailySpecs.Length}).");
            return DailySpecs.Length;
        }
    }
}
#endif
