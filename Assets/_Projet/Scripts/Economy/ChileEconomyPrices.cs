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
chair_bar_stool:25600;chair_cushion:31900;chair_cushion_emerald:43200;
chair_cushion_sapphire:43200;chair_terrace_wicker:29300;chair_wood:18900;
counter_delivery:81300;crop_plot:29300;door_kitchen_bistro:62300;
door_kitchen_rustic:55300;door_kitchen_steel:106300;door_kitchen_wood:42300;
door_restaurant_double:149700;floor_checker_retro:10400;floor_cobblestone:13000;
floor_marble_carrara:29900;floor_planks_pine:11700;floor_terracotta:13700;
floor_wood_oak:16900;floor_wood_walnut:18900;grill_01:201700;
kitchen_dish_rack:20800;kitchen_drawer_cabinet:77400;
kitchen_ingredient_containers:15600;kitchen_spice_shelf:18900;
kitchen_waste_bin:22800;kitchen_worktop:81300;station_batidora:52100;
station_cafetera:117100;station_congelador:315100;station_fregadero:159400;
station_freidora:146400;station_hervidor:22800;station_horno:318900;
station_horno_stone:533600;station_juguera:51400;station_marmitadulce:106100;
station_horno_industrial:1171000;station_mesaamasado:84300;station_microondas:84300;
station_molino:117100;station_prensalactea:190500;station_procesador:91500;
station_refrigerador:357900;station_tostadora:29300;stove_01:312400;
table_bistro_small:35900;table_dining_white:87100;table_round:44900;
table_round_wood:52800;table_terrace_wicker:55300;table_wood:51400;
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
                case FurnitureCategory.Cocina: return 117000;
                case FurnitureCategory.Silla: return 22800;
                case FurnitureCategory.Mesa: return 51400;
                case FurnitureCategory.MesaEntrega: return 81300;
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
                if (worker != null) worker.hireCost = 29300; // Cargo de incorporacion, no sueldo diario.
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
