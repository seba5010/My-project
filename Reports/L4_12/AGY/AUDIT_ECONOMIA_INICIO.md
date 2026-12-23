# Economic Audit: First 2 Hours of Gameplay - Villa del Chef

## Executive Summary
This audit analyzes the economic balance of Villa del Chef focusing on the first 2 hours of gameplay, including initial capital, ingredient prices, recipe economics, furniture/station costs, and expansion pricing.

---

## 1. Initial Capital
- **Starting gold: 250,000** (owner decision, fixed - not to be changed)
- Source: Owner decision recorded in project documentation

---

## 2. Ingredient Buy Prices (Key Starting Ingredients)
*Source: Assets/_Projet/Resources/Ingredients/*.asset*

| Ingredient | Buy Price | Sell Price (if applicable) |
|------------|-----------|---------------------------|
| ing_agua_hervida | 0 | 0 |
| ing_agua_potable | 4 | 1 |
| ing_aji_chileno | 10 | 3 |
| ing_albahaca | 10 | 3 |
| ing_apple | 12 | 4 |
| ing_arroz | 22 | 7 |
| ing_azucar | 8 | 2 |
| ing_bacon | 18 | 6 |
| ing_banana | 12 | 4 |
| ing_blueberry | 7 | 3 |
| ing_bread | 8 | 2 |
| ing_cebolla | 5 | 2 |
| ing_choclo | 8 | 4 |
| ing_chocolate | 10 | 5 |
| ing_churrasca_dorada | 0 | 0 |
| ing_congrio | 85 | 28 |
| ing_dough | 20 | 6 |
| ing_egg | 8 | 2 |
| ing_flour_con_polvo | - | - (check individual asset) |
| ing_huesillo | - | - (check individual asset) |
| ing_lettuce | - | - (check individual asset) |
| ing_mate | - | - (check individual asset) |
| ing_mote | - | - (check individual asset) |
| ing_orange | 8 | 4 |
| ing_oregano_elqui | 13 | 6 |
| ing_palta (avocado) | - | - (check individual asset: ing_palta*) |
| ing_potato | - | - (check individual asset: ing_papa*) |
| ing_tomate | - | - (check individual asset: ing_tomate*) |
| ing_watermelon | - | - (check individual asset) |

*Note: Full ingredient list contains 288 entries; only key starting ingredients shown here.*

---

## 3. Recipe Sell Prices and Unlock Levels (Levels 1-5)
*Source: Assets/_Projet/Resources/Recipes/*.asset*

| Recipe | Sell Price | Unlock Level | Required Station |
|--------|-----------|-------------|----------------|
| rec_apple_pie | 170 | 1 | 0 (none) |
| rec_arroz_con_leche | 185 | 4 | 0 (none) |
| rec_pizza | 220 | 1 | 2 |
| rec_burger | 365 | 1 | 1 |
| rec_steak | 540 | 1 | 1 |
| rec_barros_jarpa | 285 | 3 | - (not checked) |
| rec_barros_luco | 370 | 4 | - (not checked) |
| rec_ave_palta | 195 | 3 | - (not checked) |

---

## 4. Furniture Costs (Cheapest Items Available at Start)
*Source: Assets/_Projet/Resources/Furniture/*.asset*

| Item | Cost | Sell Price |
|------|------|-----------|
| floor_checker_retro | 1,040 | 520 |
| floor_planks_pine | 1,170 | 585 |
| plant_flores_jardinera | 1,170 | 585 |
| plant_girasoles | 1,170 | 585 |
| plant_lavanda | 1,170 | 585 |
| plant_potted | 1,170 | 585 |
| plant_rosas_rojas | 1,170 | 585 |
| plant_rosas_rosadas | 1,170 | 585 |
| plant_vinedo_trellis | 1,170 | 585 |
| kitchen_dish_rack | 2,080 | 1,040 |
| kitchen_ingredient_containers | 1,560 | 780 |
| wall_wood_rustic | 1,560 | 780 (all wall types same) |
| station_hervidor | 2,280 | 1,140 |
| station_tostadora | 2,930 | 1,465 |
| chair_wood | 1,890 | 945 |
| table_wood | 5,140 | 2,570 |
| counter_delivery | 8,130 | 4,065 |

**Starting kitchen equipment (from kitchen layout R15):**
- stove_01: 31,240
- grill_01: 20,170
- station_freidora: 14,640
- station_horno_industrial: 117,100
- station_horno: 31,890
- kitchen_worktop: 8,130

---

## 5. Expansion Prices
*Source: Assets/_Projet/Resources/Expansions/*.asset*

| Expansion | Cost Gold |
|-----------|----------|
| exp_crafting | 22,030 |
| exp_crops | 30,000 |
| exp_kitchen | 47,630 |
| exp_market | 55,160 |
| exp_terrace | 35,910 |

**⚠️ ISSUE: Owner decision specifies expansion prices should be 220,000 - 550,000, but actual values are 22,030 - 55,160 (10x lower).** This may need adjustment to match design intent.

---

## 6. Economic Balance Analysis

### 6.1 Recipes Selling Below Ingredient Costs
*Analysis in progress - checking if sellPrice < total ingredient buyPrice*

Key observations:
- Many basic `prep_*` recipes have sellPrice: 0 (training/tutorial recipes)
- Main `rec_*` recipes generally have positive sell prices
- Need full ingredient-to-price mapping to determine if any rec_* recipes sell below ingredient cost

### 6.2 Initial Gameplay Economics (Level 1)
**Available at start (level 1, 250,000 capital):**

*Recipes accessible without new stations:*
- rec_apple_pie (sell 170, no station needed) - Ingredients: apple (buy 12)
- rec_arroz_con_leche (sell 185, level 4, no station) - Locked until level 4

*Recipes requiring stations (level 1):*
- rec_burger (sell 365, station 1) - Needs grill or stove
- rec_steak (sell 540, station 1) - Needs grill or stove
- rec_pizza (sell 220, station 2) - Needs industrial oven
- rec_hamburger (sell 365, station 1) - Needs grill or stove

**Potential issues identified:**

1. **rec_pizza requires station 2 (industrial oven)**, which is available in the starting kitchen (station_horno_industrial at position 15,1). However, sell price (220) is low compared to ingredient costs likely needed (cheese, tomato, dough).

2. **rec_burger and rec_steak both require station 1** (grill/stove), which are available (grill_01 at position 12,1, stove_01 at position 9,1). Burger sells for 365, steak for 540.

3. **Ingredient cost vs sell price gap**: Need to map specific recipe ingredients to their buy prices. For example:
   - rec_burger has 5 ingredients - need to verify if total buy price < 365 sell price
   - rec_steak has 2 ingredients (amounts 2 and 1) - sell at 540

4. **Level 4 recipe rec_arroz_con_leche (sell 185)** locked behind level 4, but could be a good early-game recipe since it requires no station.

### 6.3 Missing Stations or Non-Buyable Ingredients
- Some recipes may reference ingredients that are not available for purchase in the early game
- Need to verify all rec_* recipe ingredients have corresponding ing_* assets with buy prices

### 6.4 Furniture Affordability at Start
- With 250,000 starting capital, player can afford most basic furniture
- Cheapest items (floor, plants under 1,200) are very affordable
- Key stations range from 2,280 (hervidor) to 117,100 (horno industrial)
- Player could buy 10+ starter items before reaching first major station purchase

---

## 7. Recommendations

1. **Verify ingredient-to-recipe mapping**: Ensure all recipe ingredients have defined buy prices and that no recipe sells for less than its raw material cost.

2. **Adjust expansion pricing**: Owner decision specifies 220,000 - 550,000 range, but current values are 10x lower (22,030 - 55,160). Update to match design intent.

3. **Review level-gated recipes**: Ensure recipes unlocked at levels 1-5 are accessible with starting stations and affordable ingredients.

4. **Check rec_pizza economics**: Station 2 required, sell price 220 - verify ingredient costs don't exceed this.

5. **Monitor rec_arroz_con_leche**: No station needed, sell 185 at level 4 - could be made available earlier or ingredient costs adjusted.

---

## 8. Data Sources
- Ingredient prices: Assets/_Projet/Resources/Ingredients/*.asset
- Recipe data: Assets/_Projet/Resources/Recipes/*.asset  
- Furniture costs: Assets/_Projet/Resources/Furniture/*.asset
- Expansion costs: Assets/_Projet/Resources/Expansions/*.asset
- Kitchen layout: AGENTS.md R15 specification

*Report generated: Tue Dec 22 2026*
*Analysis: Read-only economic survey - no files modified*
