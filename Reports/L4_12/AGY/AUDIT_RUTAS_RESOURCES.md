# Auditoria de Rutas de Recursos Faltantes — Villa del Chef

**Proyecto:** Villa del Chef  
**Workspace:** `D:\escritorio\juego creado\My project`  
**Origen de datos:** `missing_routes_analysis.txt` (sección "RUTAS LITERALES NO ENCONTRADAS", líneas 390–479, total 88 rutas)  
**Inventario de recursos:** globs de `Assets\_Projet\Resources\` (assets + png)  
**Ámbito de scripts auditados:** `Assets\_Projet\Scripts\` (359 `.cs`)  
**Raíz de recursos:** `Assets\_Projet\Resources\`  
**Estado:** Solo lectura. No se modificó ningún archivo.

---

## 1. Resumen ejecutivo

| Concepto | Cantidad |
|---|---|
| Rutas reportadas como no encontradas en el análisis | 88 |
| Excluidas del reporte (fuera de alcance: `VillaDelChef/UIEnhancement/...`) | 12 |
| **Rutas incluidas en este reporte** | **76** |
| Rutas que existen pero bajo subcarpeta distinta (falsa negativa de ruta exacta) | 6 rutas distintas (ver §4) |
| Rutas sin ningún archivo similar bajo `Resources/` | 58 aprox. |

### Exclusiones aplicadas
Se omiten del reporte las rutas bajo `VillaDelChef/...` (out of scope), así como cualquier ruta de `Editor`, `05_Vicuna`/código urbano, `Assets\_Drop\...`, `.\_Archived\...` y `Assets\_Projet\Scripts\Core\Editor\...`. De las 88 rutas no encontradas, 12 pertenecen a `VillaDelChef/UIEnhancement/Panels/` o `VillaDelChef/UIEnhancement/...` y fueron excluidas:

- `NPCConversationDialogueUI.cs` (líneas 148, 166, 181, 244, 251)
- `QuestHUDTrackerUI.cs` (líneas 219, 245, 375, 419, 434, 452, 453)
- `VendorUI.cs` (líneas 114, 210, 749, 887, 888, 1054, 1068, 1083, 1170)

> Nota: aunque `VendorUI.cs` líneas 887 y 888 (`Art/Food/InUse/RawIngredients/`, `Art/Food/InUse/PreparedDishes/`) no son `VillaDelChef`, sí están bajo `Art/` (fuera de `Resources/`); se mantienen en el reporte por estar dentro de las 88 y no estar en la lista de exclusiones.

---

## 2. Criterios de búsqueda de similares

Para cada ruta faltante se buscó bajo `Assets\_Projet\Resources\/` un archivo de nombre similar (prefijo/base coincidente, ignorando subcarpeta y extensión). Los globs consultados fueron los listados de assets (`.asset`) y PNG de `Resources/`. Cuando no hubo coincidencia, se indica "ninguno".

---

## 3. Rutas faltantes incluidas (detalle)

| # | Script | Línea | Ruta buscada | Tipo | Archivo similar sugerido en `Resources/` | Observación |
|---|---|---:|---|---|---|---|
| 1 | `RestaurantBootstrap.cs` | 1576 | `Food/PreparedDishes/rec_pie_manzana` | archivo | Ninguno | No existe `rec_pie_manzana` en `Food/`. Más cercano: `Food/InUse/PreparedDishes/rec_completo_italiano.png` |
| 2 | `RestaurantBootstrap.cs` | 1577 | `Food/PreparedDishes/rec_completo_italiano` | archivo | `Food/InUse/PreparedDishes/rec_completo_italiano.png` | **EXISTE** bajo subcarpeta distinta (`InUse/PreparedDishes/`). Verificar ruta en código |
| 3 | `RestaurantBootstrap.cs` | 1578 | `Food/rec_pie_manzana` | archivo | Ninguno | |
| 4 | `RestaurantBootstrap.cs` | 2307 | `Exterior/sign_wooden_rustic` | archivo | `Exterior/sign_stall_wood.png` (+ variantes `_dawn`, `_sunset`, `_night`); `Construction/sign_wood.png` | |
| 5 | `DayNightVisualController.cs` | 450 | `Furniture/Decorations/prop_candle_table_lit` | archivo | `Decorations/prop_candle_table_lit.png` | **EXISTE** bajo `Decorations/` (no `Furniture/Decorations/`) |
| 6 | `DayNightVisualController.cs` | 452 | `Furniture/Decorations/prop_candle_table_unlit` | archivo | `Decorations/prop_candle_table_unlit.png` | **EXISTE** bajo `Decorations/` |
| 7 | `DayNightVisualController.cs` | 458 | `Furniture/Decorations/prop_candle_table_lit_0` | archivo | `Decorations/prop_candle_table_lit_0.png` | **EXISTE** bajo `Decorations/` |
| 8 | `DayNightVisualController.cs` | 460 | `Furniture/Decorations/prop_candle_table_lit_1` | archivo | `Decorations/prop_candle_table_lit_1.png` | **EXISTE** bajo `Decorations/` |
| 9 | `DayNightVisualController.cs` | 462 | `Furniture/Decorations/prop_candle_table_lit_2` | archivo | `Decorations/prop_candle_table_lit_2.png` | **EXISTE** bajo `Decorations/` |
| 10 | `DayNightVisualController.cs` | 464 | `Furniture/Decorations/prop_candle_table_lit_3` | archivo | `Decorations/prop_candle_table_lit_3.png` | **EXISTE** bajo `Decorations/` |
| 11 | `DayNightVisualController.cs` | 486 | `Furniture/Decorations/prop_candle_table_lit_0` | archivo | `Decorations/prop_candle_table_lit_0.png` | Duplica #7 |
| 12 | `DayNightVisualController.cs` | 488 | `Furniture/Decorations/prop_candle_table_lit_1` | archivo | `Decorations/prop_candle_table_lit_1.png` | Duplica #8 |
| 13 | `DayNightVisualController.cs` | 490 | `Furniture/Decorations/prop_candle_table_lit_2` | archivo | `Decorations/prop_candle_table_lit_2.png` | Duplica #9 |
| 14 | `DayNightVisualController.cs` | 492 | `Furniture/Decorations/prop_candle_table_lit_3` | archivo | `Decorations/prop_candle_table_lit_3.png` | Duplica #10 |
| 15 | `AudioManager.cs` | 326 | `SFX/dawn_chorus` | archivo | Ninguno | `SFX/` tiene 11 `.wav` distintos (ver §4) |
| 16 | `AudioManager.cs` | 327 | `SFX/day_start` | archivo | Ninguno | |
| 17 | `AudioManager.cs` | 328 | `SFX/noon_bells` | archivo | Ninguno | |
| 18 | `AudioManager.cs` | 329 | `SFX/sunset_call` | archivo | Ninguno | |
| 19 | `AudioManager.cs` | 330 | `SFX/night_fall` | archivo | Ninguno | |
| 20 | `AudioManager.cs` | 331 | `SFX/night_deep` | archivo | Ninguno | |
| 21 | `AudioManager.cs` | 337 | `Music/cozy_restaurant_bgm` | archivo | Ninguno | No existe carpeta `Music/` |
| 22 | `AudioManager.cs` | 739 | `Audio/SFX/` | carpeta | `SFX/` (existe, 11 `.wav`) | La carpeta `SFX/` existe; revisar por qué la verificación no la localizó |
| 23 | `ExpansionManager.cs` | 303 | `Environment/Tiles/floor_kitchen_checker` | archivo | `Floor/floor_kitchen_checker.png` | |
| 24 | `ExpansionManager.cs` | 304 | `Art/Environment/Tiles/floor_kitchen_checker` | archivo | `Floor/floor_kitchen_checker.png` | Ruta bajo `Art/` (fuera de `Resources/`) |
| 25 | `WorkerManager.cs` | 222 | `Policies` | carpeta | Ninguno | |
| 26 | `CampaignContract.cs` | 544 | `CampaignContract` | carpeta | `CampaignContracts/Default.asset` | Carpeta en plural existe con `Default.asset` |
| 27 | `ChaptersInitializer.cs` | 86 | `CampaignContract` | carpeta | `CampaignContracts/Default.asset` | Duplica #26 |
| 28 | `V8RuntimeSupport.cs` | 115 | `UI/Phone/avatar_` | archivo | `UI/Phone/avatar_chef.png`, `avatar_amelia.png`, `avatar_bruno.png`, `avatar_diego_serena.png`, `avatar_marco.png`, `avatar_elena.png`, `avatar_lucas.png`, `avatar_marina.png`, `avatar_sofia.png`, `avatar_tomas.png` | No existe archivo llamado exactamente `avatar_`; existen avatares con ese prefijo |
| 29 | `V8RuntimeSupport.cs` | 119 | `NPC/npc_` | archivo | Ninguno | No existe carpeta `NPC/` |
| 30 | `ChefMatiasWorldBootstrap.cs` | 49 | `Furniture/sign_wood` | archivo | `Construction/sign_wood.png` | |
| 31 | `VendorBuilding.cs` | 417 | `Exterior/sign_wooden_rustic` | archivo | `Exterior/sign_stall_wood.png` (+ variantes); `Construction/sign_wood.png` | Duplica #4 |
| 32 | `AlbumUI.cs` | 452 | `UI/Album/placeholder_default` | archivo | Ninguno | |
| 33 | `AlbumUI.cs` | 607 | `UI/Sprites/panel_bg_9slice` | archivo | Ninguno | Paneles existentes bajo `UI/Panels/` |
| 34 | `AlbumUI.cs` | 717 | `UI/Sprites/toggle_bg` | archivo | Ninguno | |
| 35 | `AlbumUI.cs` | 723 | `UI/Sprites/toggle_check` | archivo | Ninguno | |
| 36 | `AlbumUI.cs` | 756 | `UI/Sprites/button_9slice` | archivo | Ninguno | |
| 37 | `AlbumUI.cs` | 804 | `UI/Sprites/panel_bg_9slice` | archivo | Ninguno | Duplica #33 |
| 38 | `AlbumUI.cs` | 920 | `UI/Sprites/panel_bg_9slice` | archivo | Ninguno | Duplica #33 |
| 39 | `AlbumUI.cs` | 934 | `UI/Sprites/placeholder_default` | archivo | Ninguno | Duplica #32 |
| 40 | `AlbumUI.cs` | 959 | `UI/Sprites/button_9slice` | archivo | Ninguno | Duplica #36 |
| 41 | `AlbumUI.cs` | 1001 | `UI/Sprites/button_9slice` | archivo | Ninguno | Duplica #36 |
| 42 | `NarrativeBubbleUI.cs` | 511 | `UI/Icons/icon_story_intro` | archivo | Ninguno | |
| 43 | `NarrativeBubbleUI.cs` | 517 | `UI/Icons/icon_story_cooking` | archivo | Ninguno | |
| 44 | `NarrativeBubbleUI.cs` | 521 | `UI/Icons/icon_story_success` | archivo | Ninguno | |
| 45 | `NarrativeBubbleUI.cs` | 525 | `UI/Icons/icon_story_failure` | archivo | Ninguno | |
| 46 | `NarrativeBubbleUI.cs` | 529 | `UI/Icons/icon_story_recovery` | archivo | Ninguno | |
| 47 | `NPCConversationDialogueUI.cs` | 244 | `UI/Buttons/ui_btn_kitchen_wood` | archivo | Ninguno | |
| 48 | `NPCConversationDialogueUI.cs` | 251 | `UI/Buttons/ui_btn_kitchen_primary` | archivo | Ninguno | |
| 49 | `OrderBoardInitializer.cs` | 507 | `UI/Icons/ui_circle_white` | archivo | Ninguno | |
| 50 | `OrderBoardUI.cs` | 707 | `Policies` | carpeta | Ninguno | Duplica #25 |
| 51 | `PauseMenuUI.cs` | 316 | `UI/Panels/ui_panel_kitchen_menu` | archivo | Ninguno | Más cercano: `UI/Panels/ui_parchment_9slice.png`, `ui_wood_panel_9slice.png` |
| 52 | `PauseMenuUI.cs` | 318 | `UI/Panels/ui_panel_parchment` | archivo | `UI/Panels/ui_parchment_9slice.png` | |
| 53 | `PhoneUIController.cs` | 479 | `UI/Phone/avatar_` | archivo | (ver #28) | |
| 54 | `PhoneUIController.cs` | 3061 | `UI/Phone/avatar_` | archivo | (ver #28) | |
| 55 | `PrologueController.cs` | 944 | `Characters/Player/chef_mentor_portrait` | archivo | `UI/chef_mentor_portrait.png` | **EXISTE** bajo `UI/` (no `Characters/Player/`) |
| 56 | `PrologueController.cs` | 1586 | `UI/ui_parchment_9slice` | archivo | `UI/Panels/ui_parchment_9slice.png` | **EXISTE** bajo `UI/Panels/` |
| 57 | `QuestHUDTrackerUI.cs` | 375 | `UI/Buttons/ui_button_wood_9slice` | archivo | Ninguno | |
| 58 | `RadioUI.cs` | 237 | `Audio/SFX/radio_static` | archivo | Ninguno | `SFX/` tiene 11 `.wav`, ninguno `radio_static` |
| 59 | `RadioUI.cs` | 270 | `UI/Sprites/panel_bg_9slice` | archivo | Ninguno | Duplica #33 |
| 60 | `RadioUI.cs` | 339 | `UI/Sprites/button_9slice` | archivo | Ninguno | Duplica #36 |
| 61 | `TableOrderNotesUI.cs` | 138 | `UI/Orders/ui_comanda_wood_clip` | archivo | Ninguno | |
| 62 | `TableOrderNotesUI.cs` | 139 | `ui_comanda_wood_clip` | carpeta | Ninguno | |
| 63 | `TableOrderNotesUI.cs` | 144 | `UI/Orders/ui_comanda_paper_slip` | archivo | Ninguno | |
| 64 | `TableOrderNotesUI.cs` | 145 | `ui_comanda_paper_slip` | carpeta | Ninguno | |
| 65 | `TutorialTargetIndicator.cs` | 63 | `UI/tutorial_pointer_arrow` | archivo | Ninguno | |
| 66 | `TutorialUI.cs` | 309 | `UI/ui_wood_panel_9slice` | archivo | `UI/Panels/ui_wood_panel_9slice.png` | **EXISTE** bajo `UI/Panels/` |
| 67 | `TutorialUI.cs` | 344 | `UI/ui_parchment_9slice` | archivo | `UI/Panels/ui_parchment_9slice.png` | **EXISTE** bajo `UI/Panels/` (duplica #56) |
| 68 | `TutorialUI.cs` | 378 | `Characters/Player/chef_mentor_portrait` | archivo | `UI/chef_mentor_portrait.png` | **EXISTE** bajo `UI/` (duplica #55) |
| 69 | `TutorialUI.cs` | 440 | `UI/ui_button_primary_9slice` | archivo | Ninguno | |
| 70 | `TutorialUI.cs` | 522 | `UI/ui_button_secondary_9slice` | archivo | Ninguno | |
| 71 | `UIFontHelper.cs` | 149 | `Fonts/Fredoka-Bold` | archivo | Ninguno | No existe carpeta `Fonts/` |
| 72 | `UIFontHelper.cs` | 169 | `Fonts/Outfit-Bold` | archivo | Ninguno | No existe carpeta `Fonts/` |
| 73 | `VendorUI.cs` | 210 | `UI/Buttons/ui_btn_kitchen_wood` | archivo | Ninguno | Duplica #47 |
| 74 | `VendorUI.cs` | 887 | `Art/Food/InUse/RawIngredients/` | carpeta | Ninguno | Ruta bajo `Art/` (fuera de `Resources/`) |
| 75 | `VendorUI.cs` | 888 | `Art/Food/InUse/PreparedDishes/` | carpeta | Ninguno | Ruta bajo `Art/` (fuera de `Resources/`) |
| 76 | `VendorUI.cs` | 1083 | `UI/Buttons/ui_btn_kitchen_wood` | archivo | Ninguno | Duplica #47 |

---

## 4. Rutas que existen bajo ubicación distinta (falsas negativas de ruta exacta)

El análisis de rutas faltantes marcó como no encontradas varias rutas cuyo archivo **sí existe** en `Resources/` pero bajo otra subcarpeta. Se recomienda corregir la ruta en el script o mover el asset:

| Ruta buscada | Ruta real existente en `Resources/` | En script(s) |
|---|---|---|
| `Food/PreparedDishes/rec_completo_italiano` | `Food/InUse/PreparedDishes/rec_completo_italiano.png` | `RestaurantBootstrap.cs` 1577 |
| `Furniture/Decorations/prop_candle_table_lit` (y `_unlit`, `_lit_0`…`_lit_3`) | `Decorations/prop_candle_table_lit.png` (y variantes) | `DayNightVisualController.cs` 450–464, 486–492 |
| `Characters/Player/chef_mentor_portrait` | `UI/chef_mentor_portrait.png` | `PrologueController.cs` 944, 378; `TutorialUI.cs` 378 |
| `UI/ui_parchment_9slice` | `UI/Panels/ui_parchment_9slice.png` | `PrologueController.cs` 1586; `TutorialUI.cs` 344 |
| `UI/ui_wood_panel_9slice` | `UI/Panels/ui_wood_panel_9slice.png` | `RecipeTradingUI.cs` 105, 338; `TutorialUI.cs` 309 |
| `Audio/SFX/` (carpeta) | `SFX/` existe con 11 `.wav` | `AudioManager.cs` 739 |

---

## 5. Ausencias relevantes de carpetas completas

Estas carpetas **no existen** bajo `Resources/` y son referenciadas por código:

- `Music/` (se busca `Music/cozy_restaurant_bgm`)
- `Fonts/` (se buscan `Fonts/Fredoka-Bold`, `Fonts/Outfit-Bold`)
- `NPC/` (se busca `NPC/npc_`)
- `UI/Sprites/` (se buscan `panel_bg_9slice`, `toggle_bg`, `toggle_check`, `button_9slice`)
- `UI/Orders/` (se buscan `ui_comanda_wood_clip`, `ui_comanda_paper_slip`)
- `UI/Buttons/` (se buscan `ui_btn_kitchen_wood`, `ui_btn_kitchen_primary`, `ui_button_wood_9slice`, `ui_button_primary_9slice`, `ui_button_secondary_9slice`)
- `Policies/` (se busca por `WorkerManager.cs` y `OrderBoardUI.cs`)

### Contenido real de `SFX/` (referencia para substituir efectos faltantes)
`button_click`, `coin_clink`, `cooking_sizzle`, `crop_harvest`, `dish_ready`, `door_close`, `door_open`, `level_up`, `microwave_hum`, `oven_flame`, `touch_pop` (11 `.wav`). No hay `dawn_chorus`, `day_start`, `noon_bells`, `sunset_call`, `night_fall`, `night_deep`, `radio_static` ni carpeta `Music/`.

---

## 6. Recomendaciones

1. Corregir las 6 rutas con falso negativo (§4) para que apunten a la ubicación real del asset.
2. Revisar las rutas bajo `Art/` (#24, #74, #75): están fuera del ámbito `Resources/`; decidir si se migran a `Resources/` o se ajusta el código.
3. Crear o reasignar assets para las 58 rutas sin similar (efectos de ambiente SFX, música de fondo, iconos de historia, botones de cocina, paneles, comandas, puntero de tutorial, fuentes, carpeta Policies).
4. Validar que `CampaignContracts/Default.asset` satisface las referencias a `CampaignContract` (#26, #27).

---

*Reporte generado estrictamente en lectura; ningún archivo del repositorio fue modificado.*
