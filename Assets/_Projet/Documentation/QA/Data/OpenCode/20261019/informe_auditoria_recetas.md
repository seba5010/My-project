# Informe de auditoría de recetas — `VDC-RECIPE-DATA-001-OC`

> **Revisión de dirección (19/10/2026): ACEPTADA.** El script se repitió de forma independiente sobre el worktree actual y reprodujo exactamente 108 recetas, 0 errores, 33 advertencias y 31 informativos. Las advertencias permanecen como backlog de calidad/balance, no como corrupción bloqueante de datos.

- **Fecha**: 2026-10-19T06:15:30Z
- **Autor**: OpenCode (dirección interina)
- **Alcance**: 108 recetas de `Assets/_Projet/Resources/Recipes/` (77 `rec_*` + 31 `prep_*`).
- **Modo**: solo lectura. Este informe y `inventario_recetas.json` son los únicos productos escritos.
- **Script**: `audit_recipes.ps1` (misma carpeta). Reproducible con `-RepoRoot`.

## Totales

| Métrica | Valor |
| :--- | :--- |
| Recetas totales | 108 (rec: 77, prep: 31) |
| Ingredientes indexados | 130 |
| Ingredientes usados por recetas | 87 |
| Ingredientes sin uso | 43 |
| sellPrice (rec): min/avg/max | 30 / 179.8 / 340 |
| rec con sellPrice 0 | 0 |
| Herramientas indexadas | 15 |
| Estaciones indexadas | 10 |
| Hallazgos | E: 0 · W: 33 · I: 31 |

## Distribuciones

### Por estación

| Estación | Recetas |
| :--- | ---: |
| Cafetera | 1 |
| Cocina | 39 |
| Freidora | 19 |
| Hervidor | 1 |
| Horno | 16 |
| Juguera | 3 |
| Parrilla | 28 |
| Tostadora | 1 |

### Por categoría / rareza

| Categoría | Recetas | | Rareza | Recetas |
| :--- | ---: | :--- | :--- | ---: |
| Acompanamiento | 8 | | Comun | 96 |
| Bebida | 7 | | Raro | 12 |
| PlatoPrincipal | 86 | |  |  |
| Postre | 7 | |  |  |

### Por nivel de desbloqueo

| unlockLevel | Recetas |
| ---: | ---: |
| 1 | 55 |
| 2 | 4 |
| 3 | 4 |
| 4 | 4 |
| 5 | 6 |
| 6 | 4 |
| 7 | 4 |
| 8 | 5 |
| 9 | 4 |
| 10 | 5 |
| 11 | 3 |
| 12 | 3 |
| 13 | 2 |
| 14 | 2 |
| 15 | 3 |

## Arte (sprites referenciados)

| Dimensión PNG | Referencias |
| :--- | ---: |
| 16x16 | 6 |
| 32x32 | 39 |
| 64x64 | 279 |

| PPU | Referencias | | FilterMode | Referencias | | Compresión (default) | Referencias |
| --- | ---: | :--- | --- | ---: | :--- | --- | ---: |
| 16 | 175 | | 0 | 324 | | 0 | 324 |
| 32 | 149 | |  |  | |  |  |

## Hallazgos (E = error de datos, W = advertencia, I = informativo)

| Código | Severidad | Cantidad |
| :--- | :--- | ---: |
| REC-I01 | I | 31 |
| REC-W03 | W | 12 |
| REC-W04 | W | 14 |
| REC-W11 | W | 5 |
| REC-W13 | W | 2 |

### Detalle de E y W (33 entradas)

| Sev | Código | Receta | Detalle |
| :--- | :--- | :--- | :--- |
| W | REC-W03 | `prep_asar_ing_choclo` | recipeName duplicado: 'Preparar Choclo Asado a las Brasas'. |
| W | REC-W03 | `prep_asar_ing_choclo_lavado` | recipeName duplicado: 'Preparar Choclo Asado a las Brasas'. |
| W | REC-W03 | `prep_cocer_ing_carne_vacuno` | recipeName duplicado: 'Preparar Vacuno Cocido de Olla'. |
| W | REC-W03 | `prep_cocer_ing_choclo` | recipeName duplicado: 'Preparar Choclo Cocido Tierno'. |
| W | REC-W03 | `prep_cocer_ing_choclo_lavado` | recipeName duplicado: 'Preparar Choclo Cocido Tierno'. |
| W | REC-W03 | `prep_cocer_ing_meat` | recipeName duplicado: 'Preparar Vacuno Cocido de Olla'. |
| W | REC-W03 | `prep_freir_ing_carne_vacuno` | recipeName duplicado: 'Preparar Tiras de Vacuno Salteadas / Fritas'. |
| W | REC-W03 | `prep_freir_ing_meat` | recipeName duplicado: 'Preparar Tiras de Vacuno Salteadas / Fritas'. |
| W | REC-W03 | `rec_mote_con_huesillos` | recipeName duplicado: 'Mote con Huesillos Helado'. |
| W | REC-W03 | `rec_mote_huesillos` | recipeName duplicado: 'Mote con Huesillos Helado'. |
| W | REC-W03 | `rec_pastel_choclo` | recipeName duplicado: 'Pastel de Choclo en Greda'. |
| W | REC-W03 | `rec_pastel_de_choclo` | recipeName duplicado: 'Pastel de Choclo en Greda'. |
| W | REC-W04 | `rec_bebida_mandarina` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Fruits\mandarin.png (16x16). |
| W | REC-W04 | `rec_bebida_manzana` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Fruits\apple_red.png (16x16). |
| W | REC-W04 | `rec_chapaleles` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\65_loafbread.png (32x32). |
| W | REC-W04 | `rec_curanto_en_olla` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\88_salmon.png (32x32). |
| W | REC-W04 | `rec_dobladitas` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\65_loafbread.png (32x32). |
| W | REC-W04 | `rec_hallulla` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\65_loafbread.png (32x32). |
| W | REC-W04 | `rec_leche_asada` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\PreparedDishes\rec_leche_asada.png (32x32). |
| W | REC-W04 | `rec_machas_a_la_parmesana` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\88_salmon.png (32x32). |
| W | REC-W04 | `rec_milcao` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\77_potatochips.png (32x32). |
| W | REC-W04 | `rec_paila_marina` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\88_salmon.png (32x32). |
| W | REC-W04 | `rec_pan_amasado` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\65_loafbread.png (32x32). |
| W | REC-W04 | `rec_pulmay` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\88_salmon.png (32x32). |
| W | REC-W04 | `rec_queque_chocolate` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\26_chocolate.png (32x32). |
| W | REC-W04 | `rec_tostadas` | finishedDishSprite no es 64x64: Assets\_Projet\Art\Food\InUse\Ingredients\Purchasable\65_loafbread.png (32x32). |
| W | REC-W11 | `rec_bebida_frutilla` | estación sin StationSO: Juguera. |
| W | REC-W11 | `rec_bebida_mandarina` | estación sin StationSO: Juguera. |
| W | REC-W11 | `rec_bebida_manzana` | estación sin StationSO: Juguera. |
| W | REC-W11 | `rec_te` | estación sin StationSO: Hervidor. |
| W | REC-W11 | `rec_tostadas` | estación sin StationSO: Tostadora. |
| W | REC-W13 | `rec_mote_con_huesillos` | posible receta duplicada de contenido: rec_mote_con_huesillos y rec_mote_huesillos (misma firma). |
| W | REC-W13 | `rec_pastel_choclo` | posible receta duplicada de contenido: rec_pastel_choclo y rec_pastel_de_choclo (misma firma). |

### Informativos (I): 31 entradas (ver JSON para el detalle)

## Cobertura

### Ingredientes sin uso en recetas (43)

`ing_aji_color`, `ing_blueberry`, `ing_cebolla_congelada`, `ing_cebolla_lavada`, `ing_cerdo_congelado`, `ing_cerdo_trozado`, `ing_cherry`, `ing_chimichurri`, `ing_choclo_asado`, `ing_choclo_congelado`, `ing_chocolate`, `ing_comida_descompuesta`, `ing_comino_molido`, `ing_fertilizante_organico`, `ing_jam`, `ing_lettuce_congelada`, `ing_lettuce_cosechada`, `ing_lettuce_lavada`, `ing_levadura`, `ing_mezcla_reposteria`, `ing_mostaza`, `ing_oregano_elqui`, `ing_palta`, `ing_palta_congelada`, `ing_palta_lavada`, `ing_papa_congelada`, `ing_papa_lavada`, `ing_peach`, `ing_pineapple`, `ing_pollo_congelado`, `ing_pollo_dorado`, `ing_polvo_hornear`, `ing_rosas`, `ing_sal_mar`, `ing_tomate`, `ing_tomate_congelado`, `ing_tomate_lavado`, `ing_uva`, `ing_vacuno_congelado`, `ing_vienesa_frita`, `ing_walnut`, `ing_watermelon`, `ing_zapallo_congelado`

### Tipos de estación sin ninguna receta (8)

- MesaPreparacion (5)
- Refrigerador (6)
- MesaEntrega (7)
- Fregadero (8)
- Congelador (9)
- Microondas (10)
- HornoIndustrial (11)
- Batidora (12)

## Conclusión

Se auditaron 108 recetas con 0 errores de datos, 33 advertencias y 31 informativos. 
Esta pasada es diagnóstica: no se corrigió ningún asset. Los errores E deben priorizarse en una tarjeta FIX de dirección; los W requieren decisión de diseño.

### Límites

- Sin abrir Unity (auditoría estática sobre serialización YAML).
- Sin modificar recetas, ingredientes, estaciones ni sprites.
- Sin commit/push.
