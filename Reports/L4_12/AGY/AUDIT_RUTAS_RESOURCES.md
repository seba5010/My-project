# Auditoria de Rutas Resources - Estaticas No Existentes

**Origen:** `missing_routes_detail.txt` (92 rutas estaticas que no existen como archivo sin extension en `Resources/`)
**Total cruzadas:** 92 | **Filtradas (05_Vicuna pura):** 4 | **Incluidas en reporte:** 88

## Formato por linea

`archivo:linea | ruta pedida | existe si/no | hay respaldo en el codigo si/no | impacto`

---

| archivo:linea | ruta pedida | existe | hay respaldo | impacto |
|---|---|---|---|---|
| AudioManager.cs:249 | SFX/dawn_chorus | no | no | Medio |
| AudioManager.cs:250 | SFX/day_start | no | no | Medio |
| AudioManager.cs:251 | SFX/noon_bells | no | no | Medio |
| AudioManager.cs:252 | SFX/sunset_call | no | no | Medio |
| AudioManager.cs:253 | SFX/night_fall | no | no | Medio |
| AudioManager.cs:254 | SFX/night_deep | no | no | Medio |
| AudioManager.cs:260 | Music/cozy_restaurant_bgm | no | no | Medio |
| CampaignContract.cs:544 | CampaignContract | no | no | Medio |
| ChaptersInitializer.cs:86 | CampaignContract | no | no | Medio |
| ChefMatiasWorldBootstrap.cs:49 | Furniture/sign_wood | no | si | Medio |
| DayNightVisualController.cs:448 | Furniture/Decorations/prop_candle_table_lit | no | no | Medio |
| DayNightVisualController.cs:450 | Furniture/Decorations/prop_candle_table_unlit | no | no | Medio |
| DayNightVisualController.cs:456 | Furniture/Decorations/prop_candle_table_lit_0 | no | no | Medio |
| DayNightVisualController.cs:458 | Furniture/Decorations/prop_candle_table_lit_1 | no | no | Medio |
| DayNightVisualController.cs:460 | Furniture/Decorations/prop_candle_table_lit_2 | no | no | Medio |
| DayNightVisualController.cs:462 | Furniture/Decorations/prop_candle_table_lit_3 | no | no | Medio |
| DayNightVisualController.cs:484 | Furniture/Decorations/prop_candle_table_lit_0 | no | no | Medio |
| DayNightVisualController.cs:486 | Furniture/Decorations/prop_candle_table_lit_1 | no | no | Medio |
| DayNightVisualController.cs:488 | Furniture/Decorations/prop_candle_table_lit_2 | no | no | Medio |
| DayNightVisualController.cs:490 | Furniture/Decorations/prop_candle_table_lit_3 | no | no | Medio |
| ExpansionManager.cs:302 | Environment/Tiles/floor_kitchen_checker | no | no | Medio |
| ExpansionManager.cs:303 | Art/Environment/Tiles/floor_kitchen_checker | no | no | Medio |
| KitchenUIAddonEditModeTests.cs:112 | VillaDelChef/UIEnhancement/Backgrounds/bg_ | no | no | Bajo |
| KitchenUIAddonEditModeTests.cs:114 | VillaDelChef/UIEnhancement/Icons/icon_ | no | no | Bajo |
| NarrativeBubbleUI.cs:487 | UI/Icons/icon_story_intro | no | no | Bajo |
| NarrativeBubbleUI.cs:493 | UI/Icons/icon_story_cooking | no | no | Bajo |
| NarrativeBubbleUI.cs:497 | UI/Icons/icon_story_success | no | no | Bajo |
| NarrativeBubbleUI.cs:501 | UI/Icons/icon_story_failure | no | no | Bajo |
| NarrativeBubbleUI.cs:505 | UI/Icons/icon_story_recovery | no | no | Bajo |
| NPCConversationDialogueUI.cs:148 | VillaDelChef/UIEnhancement/Panels/frame_wood_9slice | no | no | Medio |
| NPCConversationDialogueUI.cs:166 | VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice | no | no | Medio |
| NPCConversationDialogueUI.cs:181 | UI/Buttons/ui_btn_kitchen_wood | no | no | Medio |
| NPCConversationDialogueUI.cs:244 | VillaDelChef/UIEnhancement/Panels/button_green_9slice | no | no | Medio |
| NPCConversationDialogueUI.cs:251 | UI/Buttons/ui_btn_kitchen_primary | no | no | Medio |
| OrderBoardInitializer.cs:502 | UI/Icons/ui_circle_white | no | no | Medio |
| PapaTeOrdenesFixEditModeTests.cs:79 | Recipes/prep_ | no | no | Bajo |
| PauseMenuUI.cs:265 | UI/Panels/ui_panel_kitchen_menu | no | no | Medio |
| PauseMenuUI.cs:267 | UI/Panels/ui_panel_parchment | no | no | Medio |
| PhoneUIController.cs:460 | UI/Phone/avatar_ | no | no | Bajo |
| PhoneUIController.cs:3013 | UI/Phone/avatar_ | no | no | Bajo |
| PrologueController.cs:775 | Characters/Player/chef_mentor_portrait | no | no | Medio |
| PrologueController.cs:1312 | UI/ui_parchment_9slice | no | no | Medio |
| QuestColumnEditModeTests.cs:652 | Quests/quest_ | no | no | Bajo |
| QuestHUDTrackerUI.cs:213 | VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice | no | no | Medio |
| QuestHUDTrackerUI.cs:239 | VillaDelChef/UIEnhancement/Panels/frame_wood_9slice | no | no | Medio |
| QuestHUDTrackerUI.cs:369 | UI/Buttons/ui_button_wood_9slice | no | no | Medio |
| QuestHUDTrackerUI.cs:413 | VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice | no | no | Medio |
| QuestHUDTrackerUI.cs:428 | VillaDelChef/UIEnhancement/Panels/frame_wood_9slice | no | no | Medio |
| RadioUI.cs:237 | Audio/SFX/radio_static | no | no | Medio |
| RadioUI.cs:270 | UI/Sprites/panel_bg_9slice | no | no | Bajo |
| RadioUI.cs:339 | UI/Sprites/button_9slice | no | no | Medio |
| RestaurantBootstrap.cs:1564 | Food/PreparedDishes/rec_pie_manzana | no | no | Medio |
| RestaurantBootstrap.cs:1565 | Food/PreparedDishes/rec_completo_italiano | no | no | Medio |
| RestaurantBootstrap.cs:1566 | Food/rec_pie_manzana | no | no | Medio |
| RestaurantBootstrap.cs:2295 | Exterior/sign_wooden_rustic | no | no | Medio |
| RestaurantSceneStorefrontUnifierEditor.cs:226 | Exterior/shop_market_stall | no | no | Medio |
| RestaurantSceneStorefrontUnifierEditor.cs:395 | Furniture/sign_wood | no | si | Medio |
| RestaurantSceneStorefrontUnifierEditor.cs:540 | Decorations/decor_caja_madera | no | si | Medio |
| RestaurantSceneStorefrontUnifierEditor.cs:541 | Furniture/sign_wood | no | si | Medio |
| TableOrderNotesUI.cs:138 | UI/Orders/ui_comanda_wood_clip | no | no | Medio |
| TableOrderNotesUI.cs:139 | ui_comanda_wood_clip | no | no | Medio |
| TableOrderNotesUI.cs:144 | UI/Orders/ui_comanda_paper_slip | no | no | Medio |
| TableOrderNotesUI.cs:145 | ui_comanda_paper_slip | no | no | Medio |
| TutorialTargetIndicator.cs:63 | UI/tutorial_pointer_arrow | no | si | Medio |
| TutorialUI.cs:309 | UI/ui_wood_panel_9slice | no | no | Medio |
| TutorialUI.cs:344 | UI/ui_parchment_9slice | no | no | Medio |
| TutorialUI.cs:378 | Characters/Player/chef_mentor_portrait | no | no | Medio |
| TutorialUI.cs:440 | UI/ui_button_primary_9slice | no | no | Medio |
| TutorialUI.cs:522 | UI/ui_button_secondary_9slice | no | no | Medio |
| V8RuntimeSupport.cs:115 | UI/Phone/avatar_ | no | no | Bajo |
| V8RuntimeSupport.cs:119 | NPC/npc_ | no | si | Bajo |
| VendorUI.cs:114 | VillaDelChef/UIEnhancement/Panels/frame_wood_9slice | no | no | Medio |
| VendorUI.cs:210 | UI/Buttons/ui_btn_kitchen_wood | no | no | Medio |
| VendorUI.cs:717 | VillaDelChef/UIEnhancement/Panels/frame_wood_9slice | no | no | Medio |
| VendorUI.cs:1017 | VillaDelChef/UIEnhancement/Panels/frame_wood_9slice | no | no | Medio |
| VendorUI.cs:1031 | VillaDelChef/UIEnhancement/Panels/panel_parchment_9slice | no | no | Medio |
| VendorUI.cs:1046 | UI/Buttons/ui_btn_kitchen_wood | no | no | Medio |
| VendorUI.cs:1132 | VillaDelChef/UIEnhancement/Panels/button_green_9slice | no | no | Medio |
| AlbumUI.cs:452 | UI/Album/placeholder_default | no | no | Medio |
| AlbumUI.cs:607 | UI/Sprites/panel_bg_9slice | no | no | Bajo |
| AlbumUI.cs:717 | UI/Sprites/toggle_bg | no | no | Medio |
| AlbumUI.cs:723 | UI/Sprites/toggle_check | no | no | Medio |
| AlbumUI.cs:756 | UI/Sprites/button_9slice | no | no | Medio |
| AlbumUI.cs:804 | UI/Sprites/panel_bg_9slice | no | no | Bajo |
| AlbumUI.cs:920 | UI/Sprites/panel_bg_9slice | no | no | Bajo |
| AlbumUI.cs:934 | UI/Sprites/placeholder_default | no | no | Medio |
| AlbumUI.cs:959 | UI/Sprites/button_9slice | no | no | Medio |
| AlbumUI.cs:1001 | UI/Sprites/button_9slice | no | no | Medio |

## Resumen

- Rutas incluidas: 88
- Con respaldo en el codigo: 6
- Sin respaldo en el codigo: 82
- Impacto Alto: 0 | Medio: 71 | Bajo: 17

## Rutas filtradas (05_Vicuna pura - excluidas del reporte)

- PlazaGabrielaMistralManager.cs:162 | Art/Environment/street_lamp_vicuna | no | si | Medio | (05_Vicuna - excluido)
- PlazaCompositionBuilder.SceneSplitR1.cs:422 | Environment/Tiles/floor_cement_vicuna | no | si | Medio | (05_Vicuna - excluido)
- VendorBuilding.cs:417 | Exterior/sign_wooden_rustic | no | no | Medio | (05_Vicuna - excluido)
- PlazaGabrielaMistralManager.cs:163 | street_lamp_vicuna | no | no | Medio | (05_Vicuna - excluido)

## Rutas Vicuna con uso cruzado en restaurante - incluidas

- RestaurantSceneStorefrontUnifierEditor.cs:226 | Exterior/shop_market_stall | no | no | Medio
- RestaurantBootstrap.cs:2295 | Exterior/sign_wooden_rustic | no | no | Medio
