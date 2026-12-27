using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Economy
{
    /// <summary>
    /// Escala economica CLP 2026. Montos son por unidad jugable (porcion), NO por kilo.
    /// Referencia: ODEPA precios al consumidor, semana 19-oct-2026; valores de
    /// restaurantes/equipamiento son rangos de diseno, no cotizaciones fijas.
    /// Se aplican antes de cargar escenas y sin mutar saldos guardados.
    /// Los assets originales mantienen sus GUID y relaciones entre recetas.
    /// </summary>
    public static class ChileEconomyPrices
    {
        public const int InitialWorkingCapital = 250000;
        public const int CatalogYear = 2026;
        public const int SuggestedTipPercent = 10; // Propina sugerida en restaurantes chilenos; voluntaria.

        // Bandas de recompensa de misiones (Reports/Dispatch/dsh/ECONOMIA_PRECIOS.txt, punto 1).
        private const int MinQuestReward = 8000;
        private const int DailyQuestRewardMin = 8000;
        private const int DailyQuestRewardMax = 20000;
        private const int MerchantQuestRewardMin = 10000;
        private const int MerchantQuestRewardMax = 30000;
        private const int HistoriaQuestRewardMin = 15000;
        private const int HistoriaQuestRewardMax = 45000;

        private enum QuestRewardBand
        {
            None,
            Daily,
            Merchant,
            Historia
        }

        /// <summary>
        /// Tarifa real aproximada de micro / taxi colectivo urbano dentro del radio urbano de Vicuña
        /// (Región de Coquimbo, Chile, referencia 2025-2026: $600-$800 CLP urbano local; $700 CLP canónico).
        /// </summary>
        public const int MicroFareLocalVicunaClp = 700;

        /// <summary>
        /// Tarifa de micro / colectivo con tramo periférico hacia o desde el Mirador Cerro de La Virgen
        /// (referencia real 2025-2026 en Vicuña para recorrido extendido al cerro: $1.000 CLP).
        /// </summary>
        public const int MicroFareMiradorVicunaClp = 1000;

        /// <summary>Tarifa fija por viaje en taxi amarillo pedido por teléfono.</summary>
        public const int TarifaTaxiClp = 3000;

        /// <summary>Tarifa fija por viaje en colectivo negro por las calles de Vicuña.</summary>
        public const int TarifaColectivoClp = 1000;

        /// <summary>Tarifa fija por pasaje de bus interurbano desde el Terminal de Vicuña.</summary>
        public const int TarifaBusInterurbanoClp = 3500;

        /// <summary>Tarifa fija por viaje en colectivo interurbano desde el Terminal de Vicuña.</summary>
        public const int TarifaColectivoInterurbanoClp = 5000;

        /// <summary>
        /// Retorna la tarifa en CLP para un viaje rápido entre paraderos de micro/colectivo en Vicuña.
        /// </summary>
        public static int GetFastTravelFareClp(bool involvesMirador)
        {
            return involvesMirador ? MicroFareMiradorVicunaClp : MicroFareLocalVicunaClp;
        }

        private static readonly Dictionary<string, int> IngredientUnitPrices = Map(@"
agua_potable:40;aji_chileno:100;aji_color:200;albahaca:100;apple:120;arroz:220;
azucar:80;bacon:180;banana:120;blueberry:70;bread:80;cabrito_crudo:1350;cafe_molido:300;
caldo:500;camaron:850;carne_cerdo:160;carne_pollo:140;carne_vacuno:180;cebolla:50;
cebolla_asada:100;cebolla_congelada:60;cebolla_frita:220;cebolla_lavada:70;
cebolla_picada:190;cerdo_asado:650;cerdo_cocido:520;cerdo_congelado:160;cerdo_frito:480;
cerdo_trozado:180;chancaca:120;cheese:160;cherry:80;chimichurri:130;choclo:80;
choclo_asado:120;choclo_cocido:300;choclo_congelado:90;choclo_lavado:100;
choclo_pastelera:500;chocolate:100;chucrut:80;comino_molido:180;congrio:850;dough:200;
egg:80;fertilizante_organico:250;fideos_ramen:300;flour:140;flour_con_polvo:140;
huesillo:200;huevo_cocido:280;huevo_frito:140;jaiba:950;jam:180;ketchup:80;leche:150;
lemon:100;lentejas:600;lettuce:100;lettuce_congelada:70;lettuce_cosechada:60;
lettuce_lavada:80;levadura:70;longaniza:500;machas:900;mariscos:650;masa_amasada:350;
mayonesa:50;meat:180;mezcla_chocolate:420;mezcla_reposteria:140;mostaza:110;mote:120;
nori:180;orange:120;oregano_elqui:150;palta:100;palta_congelada:110;palta_lavada:120;
palta_molida:100;papa_asada:150;papa_cocida:250;papa_congelada:60;papa_frita:180;
papa_lavada:70;papaya_entera:700;peach:70;pebre:160;pescado_frito:650;pineapple:120;
pino_carne:500;pollo_cocido:650;pollo_congelado:140;pollo_desmenuzado:400;
pollo_dorado:220;pollo_frito:550;polvo_hornear:60;porotos:300;potato:50;prieta:320;
queso_cabra:450;rosas:140;sal_mar:80;salmon:700;salmon_asado:850;salmon_cocido:750;
salsa_tartara:140;sauce:200;strawberry:140;te_seco:220;tomate:60;tomate_congelado:70;
tomate_lavado:80;tomate_picado:60;tortilla:200;uva:160;vacuno_asado:800;
vacuno_cocido:700;vacuno_congelado:180;vacuno_frito:700;vacuno_picado:850;vienesa:160;
vienesa_asada:200;vienesa_cocida:150;vienesa_frita:200;walnut:100;watermelon:140;
zanahoria:100;zapallo:240;zapallo_congelado:80;zapallo_lavado:120;
");
        private static readonly Dictionary<string, int> DishMenuPrices = Map(@"
anticuchos:6300;apple_pie:1700;arroz_con_leche:1850;as_italiano:3050;
asado_parrillero:5950;ave_palta:1950;barros_jarpa:2850;barros_luco:3700;
bebida_frutilla:1300;bebida_mandarina:750;bebida_manzana:750;burger:3650;
cabrito_al_jugo:6600;cafe:1050;caldillo_de_congrio:4900;calzones_rotos:1250;
carbonada:5100;cazuela:5250;cazuela_pollo:5100;cazuela_vacuno:5250;chacarero:4100;
chapaleles:1950;charquican:4350;charquican_con_huevo:4750;chupe_de_jaiba:7050;
churrasca_queso_cabra:2200;churrasco_italiano:3350;completo_completo:1400;
completo_dinamico:1500;completo_italiano:1400;costillar_de_cerdo:5100;
curanto_en_olla:5900;dobladitas:900;dulce_papaya_elqui:2850;
empanada_camaron_queso:4200;empanada_mariscos:3750;empanada_pino:3500;
empanada_queso:2050;empanada_secreta_elqui:3500;ensalada_chilena:950;fries:1350;
hallulla:900;hotdog:1500;humitas:4050;kuchen_de_manzana:2050;leche_asada:1650;
lemon_pie:1800;lentejas_con_longaniza:4800;lomito_italiano:2900;
longaniza_con_papas:4350;machas_a_la_parmesana:6500;milcao:3000;
mote_con_huesillos:1000;mote_huesillos:1000;paila_marina:7850;pan_amasado:900;
pantrucas:3400;pastel_choclo:5500;pastel_choclo_abuela:5500;pastel_de_choclo:5500;
pebre:1100;pescado_frito:3150;pizza:2200;pollo_frito:2250;porotos_con_riendas:4100;
porotos_granados:4200;prietas_con_papas:2750;pulmay:7100;queque_chocolate:1300;
ramen:5300;roscas:1450;salmon_grill:3400;sopaipillas:800;sopaipillas_pasadas:1150;
steak:5400;strawberry_cake:2850;sushi:3400;tacos:3550;te:700;tomatican:4500;
tostadas:250;waffle:1900;
");
        private static readonly Dictionary<string, int> FurniturePrices = Map(@"
chair_bar_stool:26000;chair_cushion:32000;chair_cushion_emerald:35000;
chair_cushion_sapphire:35000;chair_terrace_wicker:29000;chair_wood:18900;
counter_delivery:36000;crop_plot:29000;door_kitchen_bistro:36000;
door_kitchen_rustic:36000;door_kitchen_steel:36000;door_kitchen_wood:36000;
door_restaurant_double:36000;floor_checker_retro:13000;floor_cobblestone:14000;
floor_marble_carrara:30000;floor_planks_pine:14000;floor_terracotta:15000;
floor_wood_oak:17000;floor_wood_walnut:19000;grill_01:100000;
kitchen_dish_rack:21000;kitchen_drawer_cabinet:36000;
kitchen_ingredient_containers:16000;kitchen_spice_shelf:19000;
kitchen_waste_bin:23000;mesa_caja:36000;kitchen_worktop:36000;station_batidora:36000;
station_cafetera:90000;station_congelador:100000;station_fregadero:95000;
station_freidora:92000;station_hervidor:23000;station_horno:100000;
station_horno_stone:105000;station_juguera:36000;station_marmitadulce:36000;
station_horno_industrial:108000;station_mesaamasado:36000;station_microondas:36000;
station_molino:36000;station_prensalactea:36000;station_procesador:36000;
station_refrigerador:105000;station_tostadora:29000;stove_01:105000;
table_bistro_small:36000;table_dining_white:36000;table_round:36000;
table_round_wood:36000;table_terrace_wicker:36000;table_wood:36000;
");
        private static readonly Dictionary<string, int> ExpansionPrices = Map(@"
exp_crafting:220300;exp_crops:300000;exp_kitchen:476300
exp_market:551600;exp_terrace:359100
");

        private static Dictionary<string, int> Map(string source)
        {
            var map = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string token in source.Split(new[] { ';', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] pair = token.Trim().Split(':');
                if (pair.Length == 2 && int.TryParse(pair[1].Trim(), out int price))
                    map[pair[0].Trim()] = price;
            }
            return map;
        }

        private static string Normalize(string id)
        {
            if (string.IsNullOrEmpty(id)) return string.Empty;
            return id.StartsWith("ing_", StringComparison.OrdinalIgnoreCase) ? id.Substring(4) : id;
        }

        public static int GetIngredientPortionPrice(string id, int currentPrice)
        {
            if (currentPrice <= 0) return currentPrice; // Respeta productos solo elaborables.
            string key = Normalize(id);
            if (IngredientUnitPrices.TryGetValue(key, out int price)) return price;

            // Variantes higienicas/congeladas solo si originalmente eran comprables.
            foreach (string suffix in new[] { "_congelada", "_congelado", "_lavada", "_lavado", "_picada", "_picado",
                "_trozado", "_molida", "_frita", "_frito", "_asada", "_asado", "_cocida", "_cocido" })
            {
                if (!key.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) continue;
                string root = key.Substring(0, key.Length - suffix.Length);
                if (IngredientUnitPrices.TryGetValue(root, out price))
                    return RoundTo50(Mathf.CeilToInt(price * 1.1f));
            }

            // Resto de productos comprables: estimacion por unidad para evitar monedas ficticias.
            return 650; // Regla fija para IDs no catalogados: evita inflacion por doble inicializacion.
        }

        private static int RoundTo50(int value) => ((Mathf.Max(0, value) + 49) / 50) * 50;
        private static int RoundTo100(int value) => ((Mathf.Max(0, value) + 99) / 100) * 100;
        private static int RoundTo500(int value) => ((Mathf.Max(0, value) + 499) / 500) * 500;

        /// <summary>
        /// Clasifica una mision en su banda de recompensa usando solo datos existentes de QuestSO:
        /// prefijo de questID, category, merchantID e isPartOfArc.
        /// La historia principal (story_) no se reescala; recibe solo piso y redondeo.
        /// </summary>
        private static QuestRewardBand ClassifyQuestReward(QuestSO quest)
        {
            string id = quest.questID ?? string.Empty;
            if (id.StartsWith("story_", StringComparison.OrdinalIgnoreCase))
                return QuestRewardBand.None;
            if (id.StartsWith("quest_hist_", StringComparison.OrdinalIgnoreCase) || quest.category == QuestCategory.Historia)
                return QuestRewardBand.Historia;
            if (id.StartsWith("daily_", StringComparison.OrdinalIgnoreCase) || quest.category == QuestCategory.Diaria)
                return QuestRewardBand.Daily;
            if (quest.category == QuestCategory.Comerciante || !string.IsNullOrEmpty(quest.merchantID) || quest.isPartOfArc)
                return QuestRewardBand.Merchant;
            return QuestRewardBand.None;
        }

        private static void GetQuestRewardRange(QuestRewardBand band, out int min, out int max)
        {
            switch (band)
            {
                case QuestRewardBand.Daily:
                    min = DailyQuestRewardMin;
                    max = DailyQuestRewardMax;
                    return;
                case QuestRewardBand.Merchant:
                    min = MerchantQuestRewardMin;
                    max = MerchantQuestRewardMax;
                    return;
                case QuestRewardBand.Historia:
                    min = HistoriaQuestRewardMin;
                    max = HistoriaQuestRewardMax;
                    return;
                default:
                    min = MinQuestReward;
                    max = MinQuestReward;
                    return;
            }
        }

        /// <summary>
        /// Reescala las recompensas de mision por banda (diaria, comerciante, historia del restaurante)
        /// conservando el orden relativo dentro de cada banda: quien pagaba mas sigue pagando mas o igual.
        /// La posicion se calcula sobre el valor original (no sobre el nivel) precisamente porque los
        /// assets actuales no son monotonicos por nivel y el orden relativo es el contrato prioritario.
        /// El nivel requerido solo desempata recompensas iguales. Historia principal (story_) no cambia.
        /// Expuesto para las pruebas EditMode, que pueden pasar misiones sinteticas sin cargar Resources.
        /// </summary>
        public static void ApplyQuestRewardBands(IList<QuestSO> quests)
        {
            if (quests == null) return;

            var bandQuests = new Dictionary<QuestRewardBand, List<QuestSO>>();
            foreach (QuestSO quest in quests)
            {
                if (quest == null || quest.rewardCoins <= 0) continue;

                QuestRewardBand band = ClassifyQuestReward(quest);
                if (band == QuestRewardBand.None)
                {
                    quest.rewardCoins = RoundTo500(Mathf.Max(quest.rewardCoins, MinQuestReward));
                    continue;
                }

                if (!bandQuests.TryGetValue(band, out List<QuestSO> list))
                {
                    list = new List<QuestSO>();
                    bandQuests[band] = list;
                }
                list.Add(quest);
            }

            foreach (KeyValuePair<QuestRewardBand, List<QuestSO>> pair in bandQuests)
            {
                GetQuestRewardRange(pair.Key, out int min, out int max);
                ApplyBandRange(pair.Value, min, max);
            }
        }

        private static void ApplyBandRange(List<QuestSO> quests, int min, int max)
        {
            var ordered = new List<QuestSO>(quests);
            ordered.Sort((a, b) =>
            {
                int byReward = a.rewardCoins.CompareTo(b.rewardCoins);
                if (byReward != 0) return byReward;
                int byLevel = a.requiredLevel.CompareTo(b.requiredLevel);
                if (byLevel != 0) return byLevel;
                return string.CompareOrdinal(a.questID ?? string.Empty, b.questID ?? string.Empty);
            });

            int distinct = 1;
            for (int i = 1; i < ordered.Count; i++)
                if (ordered[i].rewardCoins != ordered[i - 1].rewardCoins) distinct++;

            int group = 0;
            int index = 0;
            while (index < ordered.Count)
            {
                int original = ordered[index].rewardCoins;
                int end = index;
                while (end + 1 < ordered.Count && ordered[end + 1].rewardCoins == original) end++;

                float t = distinct <= 1 ? 0.5f : (float)group / (distinct - 1);
                int target = Mathf.Clamp(RoundTo500(Mathf.RoundToInt(Mathf.Lerp(min, max, t))), min, max);
                for (int i = index; i <= end; i++) ordered[i].rewardCoins = target;

                group++;
                index = end + 1;
            }
        }

        public static int GetFurniturePrice(string id, FurnitureCategory category)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            if (FurniturePrices.TryGetValue(id, out int price)) return price;
            if (id.StartsWith("decor_tuliluffy", StringComparison.OrdinalIgnoreCase)) return 18200;
            if (id.StartsWith("plant_", StringComparison.OrdinalIgnoreCase)) return 11700;
            if (id.StartsWith("floor_", StringComparison.OrdinalIgnoreCase)) return 11700;
            if (id.StartsWith("wall_", StringComparison.OrdinalIgnoreCase)) return 15600;
            switch (category)
            {
                case FurnitureCategory.Cocina: return 108000;
                case FurnitureCategory.Silla: return 22800;
                case FurnitureCategory.Mesa: return 36000;
                case FurnitureCategory.MesaEntrega: return 36000;
                case FurnitureCategory.Sembradero: return 29300;
                case FurnitureCategory.Decoracion: return 16300;
                default: return 26000;
            }
        }

        public static int GetDishPrice(RecipeSO recipe)
        {
            if (recipe == null) return 0;
            if (recipe.outputIngredient != null || (recipe.recipeID ?? string.Empty).StartsWith("prep_", StringComparison.OrdinalIgnoreCase))
                return recipe.sellPrice; // No son platos de cliente.
            string id = recipe.recipeID ?? string.Empty;
            if (id.StartsWith("rec_", StringComparison.OrdinalIgnoreCase)) id = id.Substring(4);
            if (!DishMenuPrices.TryGetValue(id, out int target))
            {
                switch (recipe.category)
                {
                    case RecipeCategory.Bebida: target = 1200; break;
                    case RecipeCategory.Postre: target = 1600; break;
                    case RecipeCategory.Acompanamiento: target = 1500; break;
                    default: target = 3400; break;
                }
            }
            // No se vende un plato a perdida: margen bruto para operacion, mermas y salarios.
            long rawCost = 0;
            if (recipe.requiredIngredients != null)
                foreach (IngredientRequirement line in recipe.requiredIngredients)
                    if (line != null && line.ingredient != null && line.amount > 0)
                        rawCost += (long)Mathf.Max(0, line.ingredient.buyPrice) * line.amount;
            long required = rawCost * 17L / 10L + 40L;
            int floor = required > int.MaxValue - 100 ? int.MaxValue - 100 : (int)required;
            return Mathf.Max(target, RoundTo100(floor));
        }

        private static void ApplySalesGoal(QuestSO quest)
        {
            if (quest == null || quest.questType != QuestType.EarnCoins) return;
            if (quest.requiredAmount < 15000)
            {
                quest.requiredAmount = 25000;
                if (quest.questID == "quest_earn_coins")
                    quest.description = "Gana $25.000 CLP atendiendo clientes y ampliando tu menú.";
            }
            if (quest.questID == "daily_02_earn_5000")
            {
                string amount = ChileanCurrency.Format(quest.requiredAmount);
                quest.description = quest.hintText = $"Reúne {amount} en ventas del restaurante.";
            }
        }

        /// <summary>
        /// Referencias vivas a los datos con precio aplicado. En el juego compilado, al cambiar de
        /// escena Unity descarga los ScriptableObject sin referencias y los relee del disco con el
        /// precio original (un plato volvía a valer $95). En el editor no ocurre.
        /// </summary>
        private static readonly Dictionary<Type, UnityEngine.Object[]> Pinned = new Dictionary<Type, UnityEngine.Object[]>();

        private static T[] LoadPinned<T>(string path) where T : UnityEngine.Object
        {
            T[] assets = Resources.LoadAll<T>(path);
            Pinned[typeof(T)] = assets;
            return assets;
        }

        public static bool IsPinned(UnityEngine.Object asset) =>
            asset != null && Pinned.TryGetValue(asset.GetType(), out var assets) && Array.IndexOf(assets, asset) >= 0;

        /// <summary>Idempotente. Ejecutar antes de que las tiendas carguen sus catalogos.</summary>
        public static void ApplyToLoadedResources()
        {
            foreach (IngredientSO ingredient in LoadPinned<IngredientSO>("Ingredients"))
            {
                if (ingredient == null || ingredient.buyPrice <= 0) continue;
                ingredient.buyPrice = GetIngredientPortionPrice(ingredient.ingredientID, ingredient.buyPrice);
                ingredient.sellPrice = Mathf.Min(Mathf.Max(0, ingredient.buyPrice / 3), ingredient.buyPrice - 1);
            }
            foreach (RecipeSO recipe in LoadPinned<RecipeSO>("Recipes"))
            {
                if (recipe != null && recipe.outputIngredient == null) recipe.sellPrice = GetDishPrice(recipe);
            }
            foreach (FurnitureSO furniture in LoadPinned<FurnitureSO>("Furniture"))
            {
                if (furniture == null) continue;
                furniture.cost = GetFurniturePrice(furniture.furnitureID, furniture.category);
                furniture.sellPrice = Mathf.Min(furniture.cost / 2, furniture.cost - 1);
            }
            foreach (CropSO crop in LoadPinned<CropSO>("Crops"))
            {
                if (crop == null) continue;
                int harvestPrice = crop.harvestIngredient != null ? Mathf.Max(100, crop.harvestIngredient.buyPrice) : 250;
                crop.seedCost = RoundTo50(Mathf.Max(300, Mathf.CeilToInt((float)harvestPrice * Mathf.Max(1, crop.harvestAmount) * 0.4f)));
            }
            foreach (ExpansionSO expansion in LoadPinned<ExpansionSO>("Expansions"))
            {
                if (expansion == null) continue;
                if (ExpansionPrices.TryGetValue(expansion.expansionID ?? string.Empty, out int price))
                    expansion.costGold = price;
            }
            foreach (WorkerSO worker in LoadPinned<WorkerSO>("Workers"))
                if (worker != null) worker.hireCost = 29300; // Cargo de incorporacion, no sueldo diario.
            foreach (VendorSO vendor in LoadPinned<VendorSO>("Vendors"))
            {
                if (vendor == null || vendor.catalog == null) continue;
                foreach (VendorItemEntry item in vendor.catalog)
                {
                    if (item == null || item.buyPrice <= 0) continue;
                    if (item.isInventoryItem)
                        item.buyPrice = GetIngredientPortionPrice(item.itemID, item.buyPrice);
                    else
                    {
                        string equipmentID = item.itemID;
                        if (equipmentID == "station_cocina") equipmentID = "stove_01";
                        else if (equipmentID == "station_parrilla") equipmentID = "grill_01";
                        if (FurniturePrices.TryGetValue(equipmentID, out int newPrice))
                            item.buyPrice = newPrice;
                        else if (equipmentID.StartsWith("door_") || equipmentID.StartsWith("wall_") ||
                                 equipmentID.StartsWith("floor_") || equipmentID.StartsWith("plant_"))
                            item.buyPrice = GetFurniturePrice(equipmentID, FurnitureCategory.Decoracion);
                        else item.buyPrice = Mathf.Max(25000, item.buyPrice * 500);
                    }
                }
            }
            QuestSO[] quests = LoadPinned<QuestSO>("Quests");
            foreach (QuestSO quest in quests) ApplySalesGoal(quest);
            // Recompensas por categoria (diaria, comerciante, historia del restaurante),
            // conservando el orden relativo y el piso universal de 8.000 CLP.
            ApplyQuestRewardBands(quests);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnGameLaunch() => ApplyToLoadedResources();
    }
}
