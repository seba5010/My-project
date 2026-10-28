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

        private static readonly Dictionary<string, int> IngredientUnitPrices = Map(@"
agua_potable:80;agua_hervida:80;aji_chileno:180;aji_color:100;albahaca:120
apple:380;arroz:300;azucar:130;bacon:850;banana:300;blueberry:950;bread:450
cabrito_crudo:3000;cafe_molido:450;caldo:400;camaron:2100
carne_cerdo:1450;carne_pollo:1300;carne_vacuno:2600;cebolla:260
chancaca:250;cheese:700;cherry:650;chimichurri:220;choclo:850
chocolate:650;chucrut:300;comino_molido:100;congrio:2700
dough:450;egg:300;fertilizante_organico:1200;fideos_ramen:700
flour:200;flour_con_polvo:200;huesillo:450;jaiba:2500;jam:450
ketchup:150;leche:400;lemon:180;lentejas:550;lettuce:220
levadura:170;longaniza:1100;machas:2600;mariscos:2300
mayonesa:180;meat:2600;mostaza:120;mote:400;nori:500
orange:320;oregano_elqui:120;palta:850;papaya_entera:1000
peach:400;pebre:280;pineapple:520;pollo_desmenuzado:1300
polvo_hornear:120;porotos:600;potato:340;prieta:950
queso_cabra:1050;rosas:1300;sal_mar:70;salmon:2900
salsa_tartara:230;sauce:250;strawberry:380;te_seco:140
tomate:280;tortilla:350;uva:550;vienesa:500;walnut:550
watermelon:450;zanahoria:230;zapallo:400
");
        private static readonly Dictionary<string, int> DishMenuPrices = Map(@"
anticuchos:6500;apple_pie:3500;arroz_con_leche:2500;as_italiano:7500
asado_parrillero:13000;ave_palta:6500;barros_jarpa:5500;barros_luco:7000
bebida_frutilla:3200;bebida_mandarina:3000;bebida_manzana:3000
burger:6900;cabrito_al_jugo:14500;cafe:2300;caldillo_de_congrio:12500
calzones_rotos:2800;carbonada:6900;cazuela:7900;cazuela_pollo:7500
cazuela_vacuno:8900;chacarero:7900;chapaleles:4000;charquican:6900
charquican_con_huevo:7500;chupe_de_jaiba:14000
churrasca_queso_cabra:6500;churrasco_italiano:8500
completo_completo:3500;completo_dinamico:3800;completo_italiano:3300
costillar_de_cerdo:12900;curanto_en_olla:16000;dobladitas:2900
dulce_papaya_elqui:4500;empanada_camaron_queso:4900
empanada_mariscos:4900;empanada_pino:3500;empanada_queso:3000
empanada_secreta_elqui:5800;ensalada_chilena:3500;fries:3400
hallulla:1600;hotdog:3000;humitas:4900;kuchen_de_manzana:3900
leche_asada:3500;lemon_pie:3900;lentejas_con_longaniza:7400
lomito_italiano:7900;longaniza_con_papas:7900;machas_a_la_parmesana:14000
milcao:4000;mote_con_huesillos:3200;mote_huesillos:3200
paila_marina:13500;pan_amasado:1800;pantrucas:5900
pastel_choclo:8200;pastel_choclo_abuela:8900;pastel_de_choclo:8200
pebre:1900;pescado_frito:8900;pizza:10900;pollo_frito:7800
porotos_con_riendas:6500;porotos_granados:6500;prietas_con_papas:7900
pulmay:14000;queque_chocolate:3900;ramen:8900;roscas:2900
salmon_grill:13900;sopaipillas:2200;sopaipillas_pasadas:3400
steak:14900;strawberry_cake:4500;sushi:10900;tacos:7900
te:1900;tomatican:6500;tostadas:2400;waffle:4000
");
        private static readonly Dictionary<string, int> FurniturePrices = Map(@"
chair_bar_stool:35000;chair_cushion:49000;chair_cushion_emerald:59000
chair_cushion_sapphire:59000;chair_terrace_wicker:45000;chair_wood:29000
counter_delivery:125000;crop_plot:45000
door_kitchen_bistro:85000;door_kitchen_rustic:85000
door_kitchen_steel:145000;door_kitchen_wood:65000
door_restaurant_double:230000
floor_checker_retro:16000;floor_cobblestone:20000
floor_marble_carrara:46000;floor_planks_pine:18000
floor_terracotta:21000;floor_wood_oak:26000;floor_wood_walnut:29000
grill_01:310000;kitchen_dish_rack:32000;kitchen_drawer_cabinet:119000
kitchen_ingredient_containers:24000;kitchen_spice_shelf:29000
kitchen_waste_bin:35000;kitchen_worktop:125000
station_batidora:80000;station_cafetera:180000;station_congelador:430000
station_fregadero:245000;station_freidora:225000;station_hervidor:35000
station_horno:490000;station_horno_industrial:1600000
station_horno_stone:820000;station_juguera:79000
station_marmitadulce:145000;station_mesaamasado:115000
station_microondas:115000;station_molino:180000;station_prensalactea:260000
station_procesador:125000;station_refrigerador:550000
station_tostadora:45000;stove_01:480000
table_bistro_small:49000;table_dining_white:119000
table_round:69000;table_round_wood:72000
table_terrace_wicker:85000;table_wood:79000
");
        private static readonly Dictionary<string, int> ExpansionPrices = Map(@"
exp_crafting:350000;exp_crops:280000;exp_kitchen:650000
exp_market:890000;exp_terrace:490000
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

        public static int GetFurniturePrice(string id, FurnitureCategory category)
        {
            if (string.IsNullOrEmpty(id)) return 0;
            if (FurniturePrices.TryGetValue(id, out int price)) return price;
            if (id.StartsWith("decor_tuliluffy", StringComparison.OrdinalIgnoreCase)) return 28000;
            if (id.StartsWith("plant_", StringComparison.OrdinalIgnoreCase)) return 18000;
            if (id.StartsWith("floor_", StringComparison.OrdinalIgnoreCase)) return 18000;
            if (id.StartsWith("wall_", StringComparison.OrdinalIgnoreCase)) return 24000;
            switch (category)
            {
                case FurnitureCategory.Cocina: return 180000;
                case FurnitureCategory.Silla: return 35000;
                case FurnitureCategory.Mesa: return 79000;
                case FurnitureCategory.MesaEntrega: return 125000;
                case FurnitureCategory.Sembradero: return 45000;
                case FurnitureCategory.Decoracion: return 25000;
                default: return 40000;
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
                    case RecipeCategory.Bebida: target = 2900; break;
                    case RecipeCategory.Postre: target = 3900; break;
                    case RecipeCategory.Acompanamiento: target = 3500; break;
                    default: target = 7900; break;
                }
            }
            // No se vende un plato a perdida: margen bruto para operacion, mermas y salarios.
            long rawCost = 0;
            if (recipe.requiredIngredients != null)
                foreach (IngredientRequirement line in recipe.requiredIngredients)
                    if (line != null && line.ingredient != null && line.amount > 0)
                        rawCost += (long)Mathf.Max(0, line.ingredient.buyPrice) * line.amount;
            long required = rawCost * 17L / 10L + 400L;
            int floor = required > int.MaxValue - 100 ? int.MaxValue - 100 : (int)required;
            return Mathf.Max(target, RoundTo100(floor));
        }

        /// <summary>Idempotente. Ejecutar antes de que las tiendas carguen sus catalogos.</summary>
        public static void ApplyToLoadedResources()
        {
            foreach (IngredientSO ingredient in Resources.LoadAll<IngredientSO>("Ingredients"))
            {
                if (ingredient == null || ingredient.buyPrice <= 0) continue;
                ingredient.buyPrice = GetIngredientPortionPrice(ingredient.ingredientID, ingredient.buyPrice);
                ingredient.sellPrice = Mathf.Min(Mathf.Max(0, ingredient.buyPrice / 3), ingredient.buyPrice - 1);
            }
            foreach (RecipeSO recipe in Resources.LoadAll<RecipeSO>("Recipes"))
            {
                if (recipe != null && recipe.outputIngredient == null) recipe.sellPrice = GetDishPrice(recipe);
            }
            foreach (FurnitureSO furniture in Resources.LoadAll<FurnitureSO>("Furniture"))
            {
                if (furniture == null) continue;
                furniture.cost = GetFurniturePrice(furniture.furnitureID, furniture.category);
                furniture.sellPrice = Mathf.Min(furniture.cost / 2, furniture.cost - 1);
            }
            foreach (CropSO crop in Resources.LoadAll<CropSO>("Crops"))
            {
                if (crop == null) continue;
                int harvestPrice = crop.harvestIngredient != null ? Mathf.Max(100, crop.harvestIngredient.buyPrice) : 250;
                crop.seedCost = RoundTo50(Mathf.Max(300, Mathf.CeilToInt((float)harvestPrice * Mathf.Max(1, crop.harvestAmount) * 0.4f)));
            }
            foreach (ExpansionSO expansion in Resources.LoadAll<ExpansionSO>("Expansions"))
            {
                if (expansion == null) continue;
                if (ExpansionPrices.TryGetValue(expansion.expansionID ?? string.Empty, out int price))
                    expansion.costGold = price;
            }
            foreach (WorkerSO worker in Resources.LoadAll<WorkerSO>("Workers"))
                if (worker != null) worker.hireCost = 45000; // Cargo de incorporacion, no sueldo diario.
            foreach (VendorSO vendor in Resources.LoadAll<VendorSO>("Vendors"))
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
            foreach (QuestSO quest in Resources.LoadAll<QuestSO>("Quests"))
            {
                if (quest == null) continue;
                if (quest.questType == QuestType.EarnCoins && quest.requiredAmount < 15000)
                {
                    quest.requiredAmount = 25000;
                    if (quest.questID == "quest_earn_coins")
                        quest.description = "Gana $25.000 CLP atendiendo clientes y ampliando tu menu.";
                }
                // Recompensa equivalente a encargos de proveedores y clientela.
                if (quest.rewardCoins > 0 && quest.rewardCoins < 2000)
                    quest.rewardCoins = Mathf.Clamp(quest.rewardCoins * 40, 2500, 40000);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ApplyOnGameLaunch() => ApplyToLoadedResources();
    }
}
