# Fix de Rutas de Resources — Villa del Chef

**Fecha:** 2026-12-24  
**Base:** [AUDIT_RUTAS_RESOURCES.md](file:///D:/escritorio/juego%20creado/My%20project/Reports/L4_12/AGY/AUDIT_RUTAS_RESOURCES.md) (76 hallazgos)  
**Ámbito:** Código ejecutado en `02_Restaurant` y `03_Prologue` (ignorando `05_Vicuna`, tiendas exteriores, modo VS y `UIEnhancement`).

---

## Resumen

| Clasificación | Cantidad de hallazgos | Acción realizada |
|---|---:|---|
| **A)** Cadena de respaldo donde otra ruta sí existe | 24 | Sin cambios en código |
| **B)** Ruta mal escrita cuyo archivo existe en otra subcarpeta de `Resources/` | 11 | Corregido en código (ruta real primero, vieja como respaldo) |
| **C)** Asset inexistente en `Resources/` | 35 | Reportado para Codex (arte/audio/datos) + verificado R27 (`AlbumUI.cs` corregido) |
| **Fuera de alcance** (`05_Vicuna` / tiendas exteriores) | 6 | Ignorado según instrucción (#30, #31, #73–#76) |
| **Total** | **76** | |

---

## Tabla A — Cadenas de respaldo válidas (no tocar)

| # | Script | Línea | Ruta reportada | Ruta válida en la cadena / respaldo |
|---:|---|---:|---|---|
| 4 | `RestaurantBootstrap.cs` | 2307 | `Exterior/sign_wooden_rustic` | `Exterior/sign_stall_wood` |
| 23 | `ExpansionManager.cs` | 303 | `Environment/Tiles/floor_kitchen_checker` | `Floor/floor_kitchen_checker` |
| 24 | `ExpansionManager.cs` | 304 | `Art/Environment/Tiles/floor_kitchen_checker` | `Floor/floor_kitchen_checker` |
| 26 | `CampaignContract.cs` | 544 | `CampaignContract` | `CampaignContracts/Default` |
| 27 | `ChaptersInitializer.cs` | 86 | `CampaignContract` | `CampaignContracts/Default` |
| 28 | `V8RuntimeSupport.cs` | 115 | `UI/Phone/avatar_` | `UI/Phone/Avatars/{id}` y `UI/Phone/avatar_{id}` |
| 29 | `V8RuntimeSupport.cs` | 119 | `NPC/npc_` | `UI/Phone/Avatars/{id}` / `CharacterSO` |
| 32 | `AlbumUI.cs` | 452 | `UI/Album/placeholder_default` | `CreateDefaultPlaceholder()` (Sprite procedural 64×64) |
| 47 | `NPCConversationDialogueUI.cs` | 244 | `UI/Buttons/ui_btn_kitchen_wood` (en cadena con `ui_btn_kitchen_primary`) | `UI/Buttons/ui_button_primary_9slice` |
| 48 | `NPCConversationDialogueUI.cs` | 251 | `UI/Buttons/ui_btn_kitchen_primary` (en cadena con `ui_btn_kitchen_danger`) | `UI/Buttons/ui_button_danger_9slice` |
| 51 | `PauseMenuUI.cs` | 316 | `UI/Panels/ui_panel_kitchen_menu` | `UI/Panels/ui_wood_panel_9slice` |
| 52 | `PauseMenuUI.cs` | 318 | `UI/Panels/ui_panel_parchment` | `UI/Panels/ui_parchment_9slice` |
| 53 | `PhoneUIController.cs` | 479 | `UI/Phone/avatar_` | `UI/Phone/Avatars/{norm}`, `UI/Phone/avatar_chef` |
| 54 | `PhoneUIController.cs` | 3061 | `UI/Phone/avatar_` | `UI/Phone/Avatars/{norm}`, `avatarSofia` |
| 55 | `PrologueController.cs` | 944 | `Characters/Player/chef_mentor_portrait` | `UI/chef_mentor_portrait` |
| 56 | `PrologueController.cs` | 1586 | `UI/ui_parchment_9slice` | `UI/Panels/ui_parchment_9slice` |
| 58 | `RadioUI.cs` | 237 | `Audio/SFX/radio_static` | `AudioManager.Instance.buttonClickSFX` |
| 66 | `TutorialUI.cs` | 309 | `UI/ui_wood_panel_9slice` | `UI/Panels/ui_wood_panel_9slice` |
| 67 | `TutorialUI.cs` | 344 | `UI/ui_parchment_9slice` | `UI/Panels/ui_parchment_9slice` |
| 68 | `TutorialUI.cs` | 378 | `Characters/Player/chef_mentor_portrait` | `UI/chef_mentor_portrait` |
| 69 | `TutorialUI.cs` | 440 | `UI/ui_button_primary_9slice` | `UI/Buttons/ui_button_primary_9slice` |
| 70 | `TutorialUI.cs` | 522 | `UI/ui_button_secondary_9slice` | `UI/Buttons/ui_button_secondary_9slice` |
| 71 | `UIFontHelper.cs` | 149 | `Fonts/Fredoka-Bold` | `LegacyRuntime.ttf` / `Arial.ttf` |
| 72 | `UIFontHelper.cs` | 169 | `Fonts/Outfit-Bold` | `GetCozyFont()` (`LegacyRuntime.ttf`) |

---

## Tabla B — Rutas corregidas (archivo existe en otra subcarpeta de `Resources/`)

En todos estos casos se antepuso la ruta real en `Resources/` y se mantuvo la ruta anterior como respaldo.

| # | Script | Línea(s) | Ruta anterior (incorrecta) | Ruta real antepuesta en `Resources/` |
|---:|---|---:|---|---|
| 2 | `RestaurantBootstrap.cs` | 1577 | `Food/PreparedDishes/rec_completo_italiano` | `Food/InUse/PreparedDishes/rec_completo_italiano` (+ guarda `if (iconSr.sprite == null) iconSr.enabled = false;`) |
| 5 | `DayNightVisualController.cs` | 450 | `Furniture/Decorations/prop_candle_table_lit` | `Decorations/prop_candle_table_lit` |
| 6 | `DayNightVisualController.cs` | 452 | `Furniture/Decorations/prop_candle_table_unlit` | `Decorations/prop_candle_table_unlit` |
| 7 | `DayNightVisualController.cs` | 458 | `Furniture/Decorations/prop_candle_table_lit_0` | `Decorations/prop_candle_table_lit_0` |
| 8 | `DayNightVisualController.cs` | 460 | `Furniture/Decorations/prop_candle_table_lit_1` | `Decorations/prop_candle_table_lit_1` |
| 9 | `DayNightVisualController.cs` | 462 | `Furniture/Decorations/prop_candle_table_lit_2` | `Decorations/prop_candle_table_lit_2` |
| 10 | `DayNightVisualController.cs` | 464 | `Furniture/Decorations/prop_candle_table_lit_3` | `Decorations/prop_candle_table_lit_3` |
| 11 | `DayNightVisualController.cs` | 486 | `Furniture/Decorations/prop_candle_table_lit_0` | `Decorations/prop_candle_table_lit_0` |
| 12 | `DayNightVisualController.cs` | 488 | `Furniture/Decorations/prop_candle_table_lit_1` | `Decorations/prop_candle_table_lit_1` |
| 13 | `DayNightVisualController.cs` | 490 | `Furniture/Decorations/prop_candle_table_lit_2` | `Decorations/prop_candle_table_lit_2` |
| 14 | `DayNightVisualController.cs` | 492 | `Furniture/Decorations/prop_candle_table_lit_3` | `Decorations/prop_candle_table_lit_3` |

---

## Tabla C — Assets inexistentes para Codex (arte / audio / datos) + Verificación R27

| # | Script | Línea | Ruta buscada | Tipo | Estado R27 (sin cuadro blanco) |
|---:|---|---:|---|---|---|
| 1, 3 | `RestaurantBootstrap.cs` | 1576, 1578 | `Food/PreparedDishes/rec_pie_manzana`, `Food/rec_pie_manzana` | Sprite (arte) | Cumple: ahora resuelve vía #2 (`Food/InUse/PreparedDishes/rec_completo_italiano`) y tiene `if (iconSr.sprite == null) iconSr.enabled = false;` |
| 15–20 | `AudioManager.cs` | 326–331 | `SFX/dawn_chorus`, `SFX/day_start`, `SFX/noon_bells`, `SFX/sunset_call`, `SFX/night_fall`, `SFX/night_deep` | AudioClip | N/A (audio; `PlayAmbientEvent` es inocuo en `null`) |
| 21 | `AudioManager.cs` | 337 | `Music/cozy_restaurant_bgm` | AudioClip | N/A (audio) |
| 22 | `AudioManager.cs` | 739 | `Audio/SFX/sfx_*` (`sfx_customer_arrived`, `sfx_customer_seated`, `sfx_dish_burnt`, `sfx_dish_served`, `sfx_tip_received`, `sfx_customer_left_happy`, `sfx_customer_left_angry`, `sfx_parcel_arrived`, `sfx_restaurant_opened`, `sfx_restaurant_closed`) | AudioClip | N/A (audio) |
| 25 | `WorkerManager.cs` | 222 | `Policies` | `WorkerPolicySO` | N/A (datos SO) |
| 33, 37, 38 | `AlbumUI.cs` | 607, 804, 920 | `UI/Sprites/panel_bg_9slice` | Sprite (UI) | Cumple: usa fondo oscuro (`0.15, 0.15, 0.15` / `0.1, 0.1, 0.1`) |
| 34 | `AlbumUI.cs` | 717 | `UI/Sprites/toggle_bg` | Sprite (UI) | Cumple: usa fondo gris oscuro (`0.2, 0.2, 0.2, 0.8`) |
| 35 | `AlbumUI.cs` | 723 | `UI/Sprites/toggle_check` | Sprite (UI) | **Corregido R27:** `checkImg.color` era `Color.white` con `sprite == null`; agregado `if (checkImg.sprite == null) checkImg.enabled = false;` |
| 36, 40, 41 | `AlbumUI.cs` | 756, 959, 1001 | `UI/Sprites/button_9slice` | Sprite (UI) | Cumple: usa color explícito de botón |
| 39 | `AlbumUI.cs` | 934 | `UI/Sprites/placeholder_default` | Sprite (UI) | Cumple: usa gris semitransparente (`0.3, 0.3, 0.3, 0.5`) |
| 42–46 | `NarrativeBubbleUI.cs` | 511, 517, 521, 525, 529 | `UI/Icons/icon_story_intro`, `cooking`, `success`, `failure`, `recovery` | Sprite (UI) | Cumple: `else { iconRenderer.enabled = false; }` (línea 546) |
| 49 | `OrderBoardInitializer.cs` | 507 | `UI/Icons/ui_circle_white` | Sprite (UI) | Cumple: usa color `UIDesignTheme.ColorSuccess` (verde) |
| 50 | `OrderBoardUI.cs` | 707 | `Policies` | `WorkerPolicySO` | N/A (datos SO) |
| 57 | `QuestHUDTrackerUI.cs` | 375 | `UI/Buttons/ui_button_wood_9slice` | Sprite (UI) | Cumple: usa color verde (`0.24, 0.56, 0.28, 0.98`) |
| 59 | `RadioUI.cs` | 270 | `UI/Sprites/panel_bg_9slice` | Sprite (UI) | Cumple: usa fondo gris (`0.2, 0.2, 0.2, 0.5`) |
| 60 | `RadioUI.cs` | 339 | `UI/Sprites/button_9slice` | Sprite (UI) | Cumple: usa color azul (`0.2, 0.5, 0.8, 0.8`) |
| 61, 62 | `TableOrderNotesUI.cs` | 138, 139 | `UI/Orders/ui_comanda_wood_clip`, `ui_comanda_wood_clip` | Sprite (UI) | Cumple: usa color madera (`0.35, 0.20, 0.12, 0.95`) cuando es `null` |
| 63, 64 | `TableOrderNotesUI.cs` | 144, 145 | `UI/Orders/ui_comanda_paper_slip`, `ui_comanda_paper_slip` | Sprite (UI) | Cumple: usa color pergamino (`0.96, 0.93, 0.86, 0.98`) cuando es `null` |
| 65 | `TutorialTargetIndicator.cs` | 63 | `UI/tutorial_pointer_arrow` | Sprite (UI) | Cumple: crea textura procedural amarilla (`1, 0.85, 0.2, 1`) |

---

## Hallazgos ignorados (fuera de alcance)

- **#30** `ChefMatiasWorldBootstrap.cs:49` (`Furniture/sign_wood`) — solo se ejecuta en `05_Vicuna`.
- **#31** `VendorBuilding.cs:417` (`Exterior/sign_wooden_rustic`) — tiendas exteriores (`05_Vicuna`).
- **#73, #74, #75, #76** `VendorUI.cs:210, 887, 888, 1083` — tiendas exteriores.
