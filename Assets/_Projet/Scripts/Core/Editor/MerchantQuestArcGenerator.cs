#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Editor
{
    /// <summary>
    /// GENERADOR CANÓNICO de los 21 QuestSO que forman los arcos narrativos de 3 misiones
    /// de los 7 comerciantes NPC (Elena, Bruno, Tomás, Marina, Amelia, Lucas, Sofía).
    ///
    /// Fuente narrativa: Character_Narrative_Vitacora.md §12,
    /// Character_Histories_and_Stories.md y Merchant_Mission_Integration_Plan.md.
    ///
    /// Los objetivos usan SOLO tipos de misión y targets con disparador real en código:
    ///   CollectIngredients (VendorController / MarketUI),
    ///   CookDishes (CookingStation),
    ///   CraftItems (CraftingStation / ApplianceWorkstation),
    ///   BuyFurniture (BuildManager),
    ///   UnlockExpansion (ExpansionManager),
    ///   ServeCustomers (CustomerController),
    ///   EarnCoins (EconomyManager).
    ///
    /// Las recompensas de receta usan platos reales de Resources/Recipes y se conceden como
    /// desbloqueo temprano vía QuestManager.CompleteQuest -> RecipeManager.UnlockRecipe.
    ///
    /// Ejecutar desde: Tools > Villa del Chef > Generar Quests de Arcos de Comerciantes
    /// Es idempotente: crea los que falten y actualiza los campos canónicos de los existentes
    /// (no sobrescribe iconos ya asignados a mano). No toca campos de runtime/guardado.
    ///
    /// Fase 3-5 (narrativa): el capítulo final de cada arco (_03) requiere la actitud
    /// preferida del comerciante (requiresSpecificAttitude + requiredAttitude).
    /// QuestManager ya no auto-activa estos quests: se aceptan desde el puesto del
    /// comerciante, en orden _01 → _02 → _03 (ver QuestManager.CanAcceptArcQuest).
    /// </summary>
    public class MerchantQuestArcGenerator : EditorWindow
    {
        private const string QuestsPath = "Assets/_Projet/Resources/Quests";
        private const string RecipesPath = "Assets/_Projet/Resources/Recipes";

        [MenuItem("Tools/Villa del Chef/Generar Quests de Arcos de Comerciantes")]
        public static void Generate()
        {
            if (!AssetDatabase.IsValidFolder(QuestsPath))
            {
                AssetDatabase.CreateFolder("Assets/_Projet/Resources", "Quests");
            }

            int created = 0;
            int updated = 0;

            foreach (var arc in BuildArcs())
            {
                // Icono de referencia: se copia del quest lateral existente del comerciante.
                QuestSO iconSource = AssetDatabase.LoadAssetAtPath<QuestSO>($"{QuestsPath}/{arc.iconSourceQuest}.asset");

                for (int i = 0; i < arc.missions.Length; i++)
                {
                    var mission = arc.missions[i];
                    string path = $"{QuestsPath}/{mission.id}.asset";
                    QuestSO quest = AssetDatabase.LoadAssetAtPath<QuestSO>(path);

                    bool isNew = quest == null;
                    if (isNew)
                    {
                        quest = ScriptableObject.CreateInstance<QuestSO>();
                    }

                    bool dirty = false;

                    if (quest.questID != mission.id) { quest.questID = mission.id; dirty = true; }
                    if (quest.title != mission.title) { quest.title = mission.title; dirty = true; }
                    if (mission.hintText != null && quest.hintText != mission.hintText)
                    {
                        quest.hintText = mission.hintText;
                        dirty = true;
                    }
                    if (quest.description != mission.description) { quest.description = mission.description; dirty = true; }
                    if (quest.questType != mission.questType) { quest.questType = mission.questType; dirty = true; }
                    if (quest.targetID != mission.targetID) { quest.targetID = mission.targetID; dirty = true; }
                    if (quest.requiredAmount != mission.amount) { quest.requiredAmount = mission.amount; dirty = true; }
                    if (quest.rewardCoins != mission.coins) { quest.rewardCoins = mission.coins; dirty = true; }
                    if (quest.rewardXP != mission.xp) { quest.rewardXP = mission.xp; dirty = true; }
                    if (quest.rewardReputation != mission.rep) { quest.rewardReputation = mission.rep; dirty = true; }
                    if (quest.storySpeakerName != arc.displayName) { quest.storySpeakerName = arc.displayName; dirty = true; }
                    if (quest.merchantID != arc.merchantID) { quest.merchantID = arc.merchantID; dirty = true; }
                    if (quest.relationshipChange != 1) { quest.relationshipChange = 1; dirty = true; }
                    if (!quest.isPartOfArc) { quest.isPartOfArc = true; dirty = true; }

                    bool shouldBeParent = (i == 0);
                    if (quest.parentArc != shouldBeParent) { quest.parentArc = shouldBeParent; dirty = true; }
                    if (quest.parentArcID != arc.merchantID) { quest.parentArcID = arc.merchantID; dirty = true; }

                    // Fase 3-5 (narrativa): el capítulo final (_03) pide la actitud
                    // preferida del comerciante; las misiones _01 y _02 quedan libres.
                    bool requiresAttitude = (i == arc.missions.Length - 1);
                    if (quest.requiresSpecificAttitude != requiresAttitude) { quest.requiresSpecificAttitude = requiresAttitude; dirty = true; }
                    if (requiresAttitude && quest.requiredAttitude != arc.preferredAttitude) { quest.requiredAttitude = arc.preferredAttitude; dirty = true; }

                    // Icono: solo se asigna si falta (no se sobrescriben ajustes manuales).
                    if (quest.icon == null && iconSource != null && iconSource.icon != null)
                    {
                        quest.icon = iconSource.icon;
                        dirty = true;
                    }

                    // Recompensa de receta (desbloqueo temprano vía QuestManager.CompleteQuest).
                    if (!string.IsNullOrEmpty(mission.rewardRecipeID))
                    {
                        RecipeSO reward = AssetDatabase.LoadAssetAtPath<RecipeSO>($"{RecipesPath}/{mission.rewardRecipeID}.asset");
                        if (reward == null)
                        {
                            Debug.LogWarning($"[MerchantQuestArcGenerator] No se encontró la receta de recompensa '{mission.rewardRecipeID}' para {mission.id}.");
                        }
                        else if (quest.unlockedRecipeReward != reward)
                        {
                            quest.unlockedRecipeReward = reward;
                            dirty = true;
                        }
                    }

                    if (isNew)
                    {
                        AssetDatabase.CreateAsset(quest, path);
                        created++;
                        Debug.Log($"[MerchantQuestArcGenerator] Creado QuestSO: {path}");
                    }
                    else if (dirty)
                    {
                        EditorUtility.SetDirty(quest);
                        updated++;
                    }
                }
            }

            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog(
                "Quests de Arcos de Comerciantes",
                $"Arcos de 3 misiones (7 comerciantes, 21 quests):\n\n" +
                $"• {created} quests nuevos creados\n" +
                $"• {updated} quests actualizados\n\n" +
                $"Ruta: {QuestsPath}",
                "Aceptar"
            );

            Debug.Log($"[MerchantQuestArcGenerator] Generación completada. {created} creados, {updated} actualizados. Total esperado: 21.");
        }

        // ------------------------------------------------------------------
        // Definición canónica de los 7 arcos de 3 misiones
        // ------------------------------------------------------------------

        private class MissionDef
        {
            public string id;
            public string title;
            public string description;
            public string hintText;
            public QuestType questType;
            public string targetID; // "" = cualquier objetivo aceptado por el tipo
            public int amount;
            public int coins;
            public int xp;
            public int rep;
            public string rewardRecipeID;
        }

        private class ArcDef
        {
            public string merchantID;
            public string displayName;
            public string iconSourceQuest;
            public NarrativeAttitude preferredAttitude;
            public MissionDef[] missions;
        }

        private static ArcDef[] BuildArcs()
        {
            return new[]
            {
                new ArcDef
                {
                    merchantID = "elena",
                    displayName = "Elena",
                    preferredAttitude = NarrativeAttitude.Curioso,
                    iconSourceQuest = "quest_elena_garden",
                    missions = new[]
                    {
                        new MissionDef
                        {
                            id = "quest_elena_01",
                            title = "La caja justa",
                            description = "Consigue 3 lechugas costinas frescas para las ensaladas de la villa.",
                            questType = QuestType.CollectIngredients,
                            targetID = "ing_lettuce",
                            amount = 3,
                            coins = 110, xp = 30, rep = 3,
                            rewardRecipeID = "rec_ensalada_chilena"
                        },
                        new MissionDef
                        {
                            id = "quest_elena_02",
                            title = "Antes de que se eche a perder",
                            description = "Aprovecha las verduras maduras: prepara 1 ensalada chilena antes de que se echen a perder.",
                            questType = QuestType.CookDishes,
                            targetID = "rec_ensalada_chilena",
                            amount = 1,
                            coins = 160, xp = 45, rep = 4,
                            rewardRecipeID = "rec_humitas"
                        },
                        new MissionDef
                        {
                            id = "quest_elena_03",
                            title = "La lista compartida",
                            description = "Reúne 3 manzanas de huerta para la once familiar de Elena.",
                            questType = QuestType.CollectIngredients,
                            targetID = "ing_apple",
                            amount = 3,
                            coins = 240, xp = 65, rep = 5,
                            rewardRecipeID = "rec_kuchen_de_manzana"
                        }
                    }
                },
                new ArcDef
                {
                    merchantID = "bruno",
                    displayName = "Bruno",
                    preferredAttitude = NarrativeAttitude.Pragmatico,
                    iconSourceQuest = "quest_bruno_grill",
                    missions = new[]
                    {
                        new MissionDef
                        {
                            id = "quest_bruno_01",
                            title = "Corte y cuenta",
                            description = "Compra 2 cortes de carne de vacuno en la carnicería, midiendo el presupuesto.",
                            questType = QuestType.CollectIngredients,
                            targetID = "ing_carne_vacuno",
                            amount = 2,
                            coins = 120, xp = 35, rep = 3,
                            rewardRecipeID = "rec_chacarero"
                        },
                        new MissionDef
                        {
                            id = "quest_bruno_02",
                            title = "La cadena de frío",
                            description = "Congela 1 porción de vacuno: la cadena de frío no se rompe.",
                            questType = QuestType.CraftItems,
                            targetID = "craft_congelar_vacuno",
                            amount = 1,
                            coins = 170, xp = 50, rep = 4,
                            rewardRecipeID = "rec_carbonada"
                        },
                        new MissionDef
                        {
                            id = "quest_bruno_03",
                            title = "El pedido difícil",
                            description = "Prepara 1 churrasco italiano para el pedido exigente de la hora de almuerzo.",
                            questType = QuestType.CookDishes,
                            targetID = "rec_churrasco_italiano",
                            amount = 1,
                            coins = 260, xp = 70, rep = 5,
                            rewardRecipeID = "rec_lomito_italiano"
                        }
                    }
                },
                new ArcDef
                {
                    merchantID = "tomas",
                    displayName = "Tomás",
                    preferredAttitude = NarrativeAttitude.Acogedor,
                    iconSourceQuest = "quest_tomas_flour",
                    missions = new[]
                    {
                        new MissionDef
                        {
                            id = "quest_tomas_01",
                            title = "La primera hornada",
                            description = "Hornea 1 pan amasado calentito: la primera hornada del día.",
                            questType = QuestType.CookDishes,
                            targetID = "rec_pan_amasado",
                            amount = 1,
                            coins = 110, xp = 35, rep = 3,
                            rewardRecipeID = "rec_dobladitas"
                        },
                        new MissionDef
                        {
                            id = "quest_tomas_02",
                            title = "Una once con horario",
                            description = "Prepara 2 infusiones de té a la hora de la once.",
                            hintText = "Compra y coloca un hervidor en Construir.",
                            questType = QuestType.CraftItems,
                            targetID = "craft_te",
                            amount = 2,
                            coins = 170, xp = 50, rep = 4,
                            rewardRecipeID = "rec_roscas"
                        },
                        new MissionDef
                        {
                            id = "quest_tomas_03",
                            title = "Promesas anotadas",
                            description = "Hornea 3 hallullas para practicar la estimación de cantidades.",
                            questType = QuestType.CookDishes,
                            targetID = "rec_hallulla",
                            amount = 3,
                            coins = 250, xp = 70, rep = 5,
                            rewardRecipeID = "rec_queque_chocolate"
                        }
                    }
                },
                new ArcDef
                {
                    merchantID = "marina",
                    displayName = "Marina",
                    preferredAttitude = NarrativeAttitude.Pragmatico,
                    iconSourceQuest = "quest_marina_salmon",
                    missions = new[]
                    {
                        new MissionDef
                        {
                            id = "quest_marina_01",
                            title = "Dos maneras correctas",
                            description = "Compra 2 salmones frescos del día en la pescadería.",
                            questType = QuestType.CollectIngredients,
                            targetID = "ing_salmon",
                            amount = 2,
                            coins = 120, xp = 40, rep = 3,
                            rewardRecipeID = "rec_pescado_frito"
                        },
                        new MissionDef
                        {
                            id = "quest_marina_02",
                            title = "Preparar antes de prender",
                            description = "Prepara 1 salsa tártara casera antes de encender la fritura.",
                            questType = QuestType.CraftItems,
                            targetID = "craft_salsa_tartara",
                            amount = 1,
                            coins = 180, xp = 55, rep = 4,
                            rewardRecipeID = "rec_caldillo_de_congrio"
                        },
                        new MissionDef
                        {
                            id = "quest_marina_03",
                            title = "La versión del barrio",
                            description = "Fríe 2 pescados fritos al estilo del barrio para el menú temporal.",
                            questType = QuestType.CookDishes,
                            targetID = "rec_pescado_frito",
                            amount = 2,
                            coins = 270, xp = 75, rep = 5,
                            rewardRecipeID = "rec_paila_marina"
                        }
                    }
                },
                new ArcDef
                {
                    merchantID = "amelia",
                    displayName = "Amelia",
                    preferredAttitude = NarrativeAttitude.Acogedor,
                    iconSourceQuest = "quest_amelia_kitchen",
                    missions = new[]
                    {
                        new MissionDef
                        {
                            id = "quest_amelia_01",
                            title = "Listo el espacio",
                            description = "Instala 1 mesa redonda sin bloquear los pasillos del salón.",
                            questType = QuestType.BuyFurniture,
                            targetID = "table_round",
                            amount = 1,
                            coins = 130, xp = 40, rep = 3,
                            rewardRecipeID = "rec_arroz_con_leche"
                        },
                        new MissionDef
                        {
                            id = "quest_amelia_02",
                            title = "Se acabó el ingrediente",
                            description = "Cocina 1 cazuela de pollo sustituyendo ingredientes con criterio.",
                            questType = QuestType.CookDishes,
                            targetID = "rec_cazuela_pollo",
                            amount = 1,
                            coins = 200, xp = 60, rep = 4,
                            rewardRecipeID = "rec_leche_asada"
                        },
                        new MissionDef
                        {
                            id = "quest_amelia_03",
                            title = "Que quede tiempo para conversar",
                            description = "Atiende a 5 clientes con calma para que quede tiempo de conversar.",
                            questType = QuestType.ServeCustomers,
                            targetID = "",
                            amount = 5,
                            coins = 250, xp = 70, rep = 5,
                            rewardRecipeID = "rec_mote_con_huesillos"
                        }
                    }
                },
                new ArcDef
                {
                    merchantID = "lucas",
                    displayName = "Lucas",
                    preferredAttitude = NarrativeAttitude.Pragmatico,
                    iconSourceQuest = "quest_lucas_terrace",
                    missions = new[]
                    {
                        new MissionDef
                        {
                            id = "quest_lucas_01",
                            title = "La mesa atravesada",
                            description = "Coloca 1 mesa bistro pequeña y deja libre el paso hacia la cocina.",
                            questType = QuestType.BuyFurniture,
                            targetID = "table_bistro_small",
                            amount = 1,
                            coins = 130, xp = 40, rep = 3,
                            rewardRecipeID = "rec_sopaipillas"
                        },
                        new MissionDef
                        {
                            id = "quest_lucas_02",
                            title = "Cada cosa a su escala",
                            description = "Deja instalado 1 mesón de trabajo.",
                            questType = QuestType.BuyFurniture,
                            targetID = "kitchen_worktop",
                            amount = 1,
                            coins = 190, xp = 55, rep = 4,
                            rewardRecipeID = "rec_empanada_queso"
                        },
                        new MissionDef
                        {
                            id = "quest_lucas_03",
                            title = "Una mejora con sentido",
                            description = "Elige una mejora con sentido: desbloquea la expansión de cultivos.",
                            questType = QuestType.UnlockExpansion,
                            targetID = "exp_crops",
                            amount = 1,
                            coins = 270, xp = 75, rep = 5,
                            rewardRecipeID = "rec_empanada_pino"
                        }
                    }
                },
                new ArcDef
                {
                    merchantID = "sofia",
                    displayName = "Sofía",
                    preferredAttitude = NarrativeAttitude.Curioso,
                    iconSourceQuest = "quest_sofia_prestige",
                    missions = new[]
                    {
                        new MissionDef
                        {
                            id = "quest_sofia_01",
                            title = "El pedido no es un número",
                            description = "Atiende 3 pedidos entregándolos a la mesa y persona correctas.",
                            questType = QuestType.ServeCustomers,
                            targetID = "",
                            amount = 3,
                            coins = 120, xp = 40, rep = 3,
                            rewardRecipeID = "rec_pebre"
                        },
                        new MissionDef
                        {
                            id = "quest_sofia_02",
                            title = "Un error recuperable",
                            description = "Recupera un pedido con 1 chimichurri casero: el error tiene arreglo.",
                            questType = QuestType.CraftItems,
                            targetID = "craft_chimichurri",
                            amount = 1,
                            coins = 180, xp = 55, rep = 4,
                            rewardRecipeID = "rec_milcao"
                        },
                        new MissionDef
                        {
                            id = "quest_sofia_03",
                            title = "Lo que se ve al final",
                            description = "Junta 350 monedas para cerrar el día y escuchar lo que se ve al final.",
                            questType = QuestType.EarnCoins,
                            targetID = "",
                            amount = 350,
                            coins = 280, xp = 80, rep = 6,
                            rewardRecipeID = "rec_tomatican"
                        }
                    }
                }
            };
        }
    }
}
#endif
