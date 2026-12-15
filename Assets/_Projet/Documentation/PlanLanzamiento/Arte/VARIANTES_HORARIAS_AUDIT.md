# VDC-L6-06-ART · Variantes horarias

Plan §9.6 y R33 fijan amanecer 05:00–08:30, día 08:30–18:00, tarde 18:00–20:30 y noche 20:30–05:00. En comercio se divide la noche a las 23:30. Prevalecen las 18:00 sobre las 17:00 de R21.

## Lectura de los cinco controladores

Valores predeterminados en C#, sujetos a referencias serializadas. Horas locales del juego.

- **Environment/DayNightVisualController** usa las cuatro fases del plan y subdivide la noche a las 23:00. Activa luz decorativa 20:30–08:30 y configura velas 19:30–06:30. Enlaza puestos, tiendas y carrito de feria con los sufijos de comercio, fachadas, Torre Bauer y ventanas con los dobles nocturnos, muros y puertas con NightVariant. También reconoce nombres de objetos. Encontrar un PNG en Art no garantiza que Resources.Load lo vea.
- **Environment/NightVariantController** carga `_dawn`, `_sunset`, `_night` en Construction, Decorations o Exterior. Primero evalúa midnightSprite opcional 23:00–05:00 sin sufijo automático, luego noche 20:30–06:30, tarde 18:00–20:30 y amanecer 05:00–08:30. Con noche asignada el amanecer efectivo empieza a las 06:30.
- **Urban/StallVisualStateController** abre 06:00–20:30. Usa `_dawn` desde la apertura hasta 08:30, base hasta 17:00 y `_sunset` hasta 20:30. El tramo de cierre intermedio dura cero minutos. De 20:30 a 23:30 prioriza `_night`, luego `_closed_lit`, `_closed` y base. De 23:30 a 06:00 usa `_closed` o base. Busca en Exterior/Storefronts, Exterior y Decorations, pero solo en Exterior/Storefronts para `_closed_lit`. Separar apertura comercial de amanecer visual a las 05:00.
- **Urban/WindowLightController** prioriza `_dawn` 05:00–08:30, base hasta 18:00, `_sunset` hasta 19:30 y ventana nocturna hasta 06:30, desplazada por amanecer cuando existe. Alterna `_night_lit` y `_night_unlit`. Apagado variable por posición entre 22:30 y 02:00, fijo a las 23:30 sin variación o encendido forzado. Busca en Exterior/Facades, Exterior, Construction/Windows, Construction y Decorations. Para `_night_unlit` omite Decorations y vuelve a la fachada diurna.
- **Urban/StreetLampController** usa lampOff y lampLit con recurso fijo `Decorations/street_lamp_vicuna_lit`. Enciende 20:30–08:30 según IsDecorativeLightActive. No solicita fases cromáticas.

## Orden de revisión

1. Revisar el carro de feria activo y las fachadas candidatas del Teatro y Museo. Verificar también el enlace por nombre, ya que `cand_facade_` no coincide con el prefijo automático `facade_`.
2. Verificar puertas dobles y el arco del restaurante. Separar la ausencia de una copia diurna en Resources de la falta efectiva de una fase. En las siete tiendas `store_*` el conjunto con `_night` ya cubre R21.
3. Tratar faroles y decoración por separado. El encendido de Vicuña ya tiene recurso propio. Evitar duplicar el tinte del entorno. Mantener fuera de producción las versiones históricas y los dos originales blindados.

## Criterios

P0 indica GUID de alguna copia o fase en Scenes/02_Restaurant.unity. P1 indica ausencia de referencia directa, compatible con carga dinámica. La columna Escena identifica las coincidencias por carpeta. Cada ruta es relativa a Assets/_Projet. Concatenar nombre, sufijo y .png. Base carece de sufijo. Las puertas abiertas y cerradas son bases independientes. Cada árbol se evalúa por separado para comprobar la duplicación R33. Una carpeta ausente se indica con ∅. Se agrupan homónimos dentro de un árbol y se detallan las copias abajo.

M = muro, puerta o arquitectura simple. F = fachada o ventana con dos noches. C = comercio, donde basta una alternativa iluminada. L = farol con encendido, se indica además la gradación propuesta. E = extensión sugerida a decoración, señalética y utilería exterior por coherencia visual, sin obligación de carga automática en R33. Se excluyen suelos, cultivos, efectos, interiores móviles y láminas QA. Los candidatos históricos se inventarían para revisión, sin proponer su integración. **Blindado** impide intervenir el original o su meta.

106 familias, 54 P0 y 52 P1. Con faltantes en al menos un árbol según el perfil asignado, 91 familias.

| Prioridad | Sprite | Perfil | Árbol | Faltan |
|---|---|---|---|---|
| P0 | arch_restaurant_entrance | M | Art | _dawn, _sunset, _night |
| P0 | arch_restaurant_entrance | M | Resources | _dawn, _sunset, _night |
| P0 | border_restaurant_wall | M | Art | Completo |
| P0 | border_restaurant_wall | M | Resources | base |
| P0 | cand_decor_escenario_plaza_mistral | E | Art | _dawn, _sunset, _night |
| P0 | cand_decor_escenario_plaza_mistral | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | cand_facade_museo_arte_sacro_vicuna | F | Art | _dawn, _sunset, _night_lit, _night_unlit |
| P0 | cand_facade_museo_arte_sacro_vicuna | F | Resources ∅ | base, _dawn, _sunset, _night_lit, _night_unlit |
| P0 | cand_facade_teatro_municipal_vicuna | F | Art | _dawn, _sunset, _night_lit, _night_unlit |
| P0 | cand_facade_teatro_municipal_vicuna | F | Resources ∅ | base, _dawn, _sunset, _night_lit, _night_unlit |
| P0 | cand_memorial_rostro_mistral_v5 | E **Blindado** | Art | _dawn, _sunset, _night |
| P0 | cand_memorial_rostro_mistral_v5 | E **Blindado** | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | cand_torre_bauer_almenada_v4 | F **Blindado** | Art | _dawn, _sunset, _night_lit, _night_unlit |
| P0 | cand_torre_bauer_almenada_v4 | F **Blindado** | Resources ∅ | base, _dawn, _sunset, _night_lit, _night_unlit |
| P0 | city_trash_bin | E | Art | _dawn, _sunset, _night |
| P0 | city_trash_bin | E | Resources | _dawn, _sunset, _night |
| P0 | decor_arbol_pimiento | E | Art | _dawn, _sunset, _night |
| P0 | decor_arbol_pimiento | E | Resources | _dawn, _sunset, _night |
| P0 | decor_banca_vicuna | E | Art | _dawn, _sunset, _night |
| P0 | decor_banca_vicuna | E | Resources | _dawn, _sunset, _night |
| P0 | decor_carrito_feria_elqui | C | Art | _dawn, _sunset, _night o _closed_lit |
| P0 | decor_carrito_feria_elqui | C | Resources | _dawn, _sunset, _night o _closed_lit |
| P0 | decor_palmera_patrimonial_vicuna | E | Art | _dawn, _sunset, _night |
| P0 | decor_palmera_patrimonial_vicuna | E | Resources | _dawn, _sunset, _night |
| P0 | decor_pirca_elqui | E | Art | _dawn, _sunset, _night |
| P0 | decor_pirca_elqui | E | Resources | _dawn, _sunset, _night |
| P0 | decor_planter_bougainvillea | E | Art | _dawn, _sunset, _night |
| P0 | decor_planter_bougainvillea | E | Resources | _dawn, _sunset, _night |
| P0 | door_kitchen_closed | M | Art | Completo |
| P0 | door_kitchen_closed | M | Resources | base |
| P0 | door_kitchen_open | M | Art | Completo |
| P0 | door_kitchen_open | M | Resources | base |
| P0 | door_kitchen_rustic_closed | M | Art | Completo |
| P0 | door_kitchen_rustic_closed | M | Resources | base |
| P0 | door_kitchen_rustic_open | M | Art | Completo |
| P0 | door_kitchen_rustic_open | M | Resources | base |
| P0 | door_restaurant_double | M | Art | _dawn, _sunset, _night |
| P0 | door_restaurant_double | M | Resources | Completo |
| P0 | door_restaurant_double_open | M | Art | _dawn, _sunset, _night |
| P0 | door_restaurant_double_open | M | Resources | Completo |
| P0 | facade_casa_cultura_vicuna | F | Art | Completo |
| P0 | facade_casa_cultura_vicuna | F | Resources | Completo |
| P0 | facade_casona_colonial_blanca | F | Art | Completo |
| P0 | facade_casona_colonial_blanca | F | Resources | Completo |
| P0 | facade_casona_colonial_vicuna | F | Art | Completo |
| P0 | facade_casona_colonial_vicuna | F | Resources | Completo |
| P0 | facade_comercio_vicuna_right | F | Art | Completo |
| P0 | facade_comercio_vicuna_right | F | Resources | Completo |
| P0 | facade_hotel_terral_left | F | Art | Completo |
| P0 | facade_hotel_terral_left | F | Resources | Completo |
| P0 | facade_iglesia_inmaculada_vicuna | F | Art | Completo |
| P0 | facade_iglesia_inmaculada_vicuna | F | Resources | Completo |
| P0 | facade_municipalidad_vicuna | F | Art | Completo |
| P0 | facade_municipalidad_vicuna | F | Resources | Completo |
| P0 | facade_pueblito_artesanos_vicuna | F | Art | Completo |
| P0 | facade_pueblito_artesanos_vicuna | F | Resources | Completo |
| P0 | fence_rustic | E | Art | _dawn, _sunset, _night |
| P0 | fence_rustic | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_expansion_crafting | E | Art | _dawn, _sunset, _night |
| P0 | sign_expansion_crafting | E | Resources | _dawn, _sunset, _night |
| P0 | sign_expansion_crops | E | Art | _dawn, _sunset, _night |
| P0 | sign_expansion_crops | E | Resources | _dawn, _sunset, _night |
| P0 | sign_expansion_market | E | Art | _dawn, _sunset, _night |
| P0 | sign_expansion_market | E | Resources | _dawn, _sunset, _night |
| P0 | sign_expansion_terrace | E | Art | _dawn, _sunset, _night |
| P0 | sign_expansion_terrace | E | Resources | _dawn, _sunset, _night |
| P0 | sign_stall_amelia | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_amelia | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_stall_bruno | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_bruno | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_stall_elena | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_elena | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_stall_lucas | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_lucas | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_stall_marina | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_marina | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_stall_sofia | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_sofia | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_stall_tomas | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_tomas | E | Resources ∅ | base, _dawn, _sunset, _night |
| P0 | sign_stall_wood | E | Art | _dawn, _sunset, _night |
| P0 | sign_stall_wood | E | Resources | _dawn, _sunset, _night |
| P0 | store_bazar_amelia | C | Art | Completo |
| P0 | store_bazar_amelia | C | Resources | Completo |
| P0 | store_carniceria_bruno | C | Art | Completo |
| P0 | store_carniceria_bruno | C | Resources | Completo |
| P0 | store_especias_condimentos | C | Art | Completo |
| P0 | store_especias_condimentos | C | Resources | Completo |
| P0 | store_panaderia_tomas | C | Art | Completo |
| P0 | store_panaderia_tomas | C | Resources | Completo |
| P0 | store_pescaderia_lucas | C | Art | Completo |
| P0 | store_pescaderia_lucas | C | Resources | Completo |
| P0 | store_queseria_sofia | C | Art | Completo |
| P0 | store_queseria_sofia | C | Resources | Completo |
| P0 | store_verduleria_elena | C | Art | Completo |
| P0 | store_verduleria_elena | C | Resources | Completo |
| P0 | street_bollards_vicuna | E | Art | _dawn, _sunset, _night |
| P0 | street_bollards_vicuna | E | Resources | _dawn, _sunset, _night |
| P0 | street_lamp_vicuna | L | Art | _dawn, _sunset, _night |
| P0 | street_lamp_vicuna | L | Resources | _dawn, _sunset, _night |
| P0 | street_sign_vicuna | E | Art | _dawn, _sunset, _night |
| P0 | street_sign_vicuna | E | Resources | _dawn, _sunset, _night |
| P0 | wall_kitchen_partition | M | Art | Completo |
| P0 | wall_kitchen_partition | M | Resources | base |
| P0 | wall_wood_rustic | M | Art | Completo |
| P0 | wall_wood_rustic | M | Resources | base |
| P0 | window_wood_curtains | F | Art | _dawn |
| P0 | window_wood_curtains | F | Resources | _dawn |
| P1 | cand_memorial_rostro_mistral_piedra | E | Art | _dawn, _sunset, _night |
| P1 | cand_memorial_rostro_mistral_piedra | E | Resources ∅ | base, _dawn, _sunset, _night |
| P1 | cand_memorial_rostro_mistral_v2 | E | Art | _dawn, _sunset, _night |
| P1 | cand_memorial_rostro_mistral_v2 | E | Resources ∅ | base, _dawn, _sunset, _night |
| P1 | cand_memorial_rostro_mistral_v3 | E | Art | _dawn, _sunset, _night |
| P1 | cand_memorial_rostro_mistral_v3 | E | Resources ∅ | base, _dawn, _sunset, _night |
| P1 | cand_memorial_rostro_mistral_v4 | E | Art | _dawn, _sunset, _night |
| P1 | cand_memorial_rostro_mistral_v4 | E | Resources ∅ | base, _dawn, _sunset, _night |
| P1 | cand_torre_bauer_almenada | F | Art | _dawn, _sunset, _night_lit, _night_unlit |
| P1 | cand_torre_bauer_almenada | F | Resources ∅ | base, _dawn, _sunset, _night_lit, _night_unlit |
| P1 | cand_torre_bauer_almenada_v2 | F | Art | _dawn, _sunset, _night_lit, _night_unlit |
| P1 | cand_torre_bauer_almenada_v2 | F | Resources ∅ | base, _dawn, _sunset, _night_lit, _night_unlit |
| P1 | cand_torre_bauer_almenada_v3 | F | Art | _dawn, _sunset, _night_lit, _night_unlit |
| P1 | cand_torre_bauer_almenada_v3 | F | Resources ∅ | base, _dawn, _sunset, _night_lit, _night_unlit |
| P1 | deco_wall_lantern | L | Art | _dawn, _sunset, _night, _lit |
| P1 | deco_wall_lantern | L | Resources ∅ | base, _dawn, _sunset, _night, _lit |
| P1 | decor_monumento_mistral | E **Blindado** | Art | _dawn, _sunset, _night |
| P1 | decor_monumento_mistral | E **Blindado** | Resources | _dawn, _sunset, _night |
| P1 | decor_pileta_mistral | E | Art | _dawn, _sunset, _night |
| P1 | decor_pileta_mistral | E | Resources | _dawn, _sunset, _night |
| P1 | decor_torre_bauer | F **Blindado** | Art | _dawn, _sunset, _night_unlit |
| P1 | decor_torre_bauer | F **Blindado** | Resources | Completo |
| P1 | delivery_truck_blue | E | Art | _dawn, _sunset, _night |
| P1 | delivery_truck_blue | E | Resources | _dawn, _sunset, _night |
| P1 | door_cantina_wood_closed | M | Art | Completo |
| P1 | door_cantina_wood_closed | M | Resources | base |
| P1 | door_cantina_wood_open | M | Art | Completo |
| P1 | door_cantina_wood_open | M | Resources | base |
| P1 | door_kitchen_bistro_closed | M | Art | Completo |
| P1 | door_kitchen_bistro_closed | M | Resources | base |
| P1 | door_kitchen_bistro_open | M | Art | Completo |
| P1 | door_kitchen_bistro_open | M | Resources | base |
| P1 | door_kitchen_steel_closed | M | Art | Completo |
| P1 | door_kitchen_steel_closed | M | Resources | base |
| P1 | door_kitchen_steel_compact_closed | M | Art | Completo |
| P1 | door_kitchen_steel_compact_closed | M | Resources | base |
| P1 | door_kitchen_steel_compact_open | M | Art | Completo |
| P1 | door_kitchen_steel_compact_open | M | Resources | base |
| P1 | door_kitchen_steel_open | M | Art | Completo |
| P1 | door_kitchen_steel_open | M | Resources | base |
| P1 | door_wood_closed | M | Art | Completo |
| P1 | door_wood_closed | M | Resources | base |
| P1 | door_wood_open | M | Art | Completo |
| P1 | door_wood_open | M | Resources | base |
| P1 | professional_kitchen_room_door_tiles | M | Art | _dawn, _sunset, _night |
| P1 | professional_kitchen_room_door_tiles | M | Resources | _dawn, _sunset, _night |
| P1 | shop_market_stall | C | Art | _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | shop_market_stall | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | sign_cartel_casero_standing | E | Art | _dawn, _sunset, _night |
| P1 | sign_cartel_casero_standing | E | Resources | _dawn, _sunset, _night |
| P1 | sign_expansion_kitchen | E | Art | _dawn, _sunset, _night |
| P1 | sign_expansion_kitchen | E | Resources | _dawn, _sunset, _night |
| P1 | sign_for_sale | E | Art | _dawn, _sunset, _night |
| P1 | sign_for_sale | E | Resources ∅ | base, _dawn, _sunset, _night |
| P1 | sign_wood | E | Art | _dawn, _sunset, _night |
| P1 | sign_wood | E | Resources | _dawn, _sunset, _night |
| P1 | sign_wooden_rustic | E | Art | _dawn, _sunset, _night |
| P1 | sign_wooden_rustic | E | Resources ∅ | base, _dawn, _sunset, _night |
| P1 | stall_bazar_amelia | C | Art | _dawn, _sunset |
| P1 | stall_bazar_amelia | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | stall_carniceria_bruno | C | Art | _dawn, _sunset |
| P1 | stall_carniceria_bruno | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | stall_especias_condimentos | C | Art | _dawn, _sunset |
| P1 | stall_especias_condimentos | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | stall_panaderia_tomas | C | Art | _dawn, _sunset |
| P1 | stall_panaderia_tomas | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | stall_pescaderia_lucas | C | Art | _dawn, _sunset |
| P1 | stall_pescaderia_lucas | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | stall_queseria_sofia | C | Art | _dawn, _sunset |
| P1 | stall_queseria_sofia | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | stall_verduleria_elena | C | Art | _dawn, _sunset |
| P1 | stall_verduleria_elena | C | Resources ∅ | base, _dawn, _sunset, _closed, _night o _closed_lit |
| P1 | street_lamp | L | Art | _dawn, _sunset, _night, _lit |
| P1 | street_lamp | L | Resources | _dawn, _sunset, _night, _lit |
| P1 | wall_adobe_rustic | M | Art | Completo |
| P1 | wall_adobe_rustic | M | Resources | base |
| P1 | wall_brick_colonial | M | Art | Completo |
| P1 | wall_brick_colonial | M | Resources | base |
| P1 | wall_brick_red | M | Art | Completo |
| P1 | wall_brick_red | M | Resources | base |
| P1 | wall_kitchen_aqua | M | Art | Completo |
| P1 | wall_kitchen_aqua | M | Resources | base |
| P1 | wall_kitchen_brick | M | Art | Completo |
| P1 | wall_kitchen_brick | M | Resources | base |
| P1 | wall_kitchen_steel | M | Art | Completo |
| P1 | wall_kitchen_steel | M | Resources | base |
| P1 | wall_kitchen_stone | M | Art | Completo |
| P1 | wall_kitchen_stone | M | Resources | base |
| P1 | wall_lantern_elqui | L | Art | _dawn, _sunset, _night, _lit |
| P1 | wall_lantern_elqui | L | Resources ∅ | base, _dawn, _sunset, _night, _lit |
| P1 | wall_navy_blue | M | Art | Completo |
| P1 | wall_navy_blue | M | Resources | base |
| P1 | wall_plaster_white | M | Art | Completo |
| P1 | wall_plaster_white | M | Resources | base |
| P1 | wall_sage_green | M | Art | Completo |
| P1 | wall_sage_green | M | Resources | base |
| P1 | wall_stone_cellar | M | Art | Completo |
| P1 | wall_stone_cellar | M | Resources | base |
| P1 | wall_warm_terracotta | M | Art | Completo |
| P1 | wall_warm_terracotta | M | Resources | base |
| P1 | wall_wood_tavern | M | Art | Completo |
| P1 | wall_wood_tavern | M | Resources | base |
| P1 | window_glass_rustic | F | Art | _dawn |
| P1 | window_glass_rustic | F | Resources | _dawn |

## Copias y GUID encontrados en escena

| Prioridad | Sprite | Carpeta | Existen | Escena |
|---|---|---|---|---|
| P0 | arch_restaurant_entrance | Art/Environment/Decorations | base | base |
| P0 | arch_restaurant_entrance | Resources/Decorations | base | — |
| P0 | border_restaurant_wall | Art/Construction | _dawn, _night, _sunset, base | base |
| P0 | border_restaurant_wall | Resources/Construction | _dawn, _night, _sunset | — |
| P0 | cand_decor_escenario_plaza_mistral | Art/Environment/VicunaGeo2026/Candidatos | base | base |
| P0 | cand_facade_museo_arte_sacro_vicuna | Art/Exterior/Facades/VicunaGeo2026/Candidatos | base | base |
| P0 | cand_facade_teatro_municipal_vicuna | Art/Exterior/Facades/VicunaGeo2026/Candidatos | base | base |
| P0 | cand_memorial_rostro_mistral_v5 | Art/Environment/VicunaGeo2026/Candidatos | base | base |
| P0 | cand_torre_bauer_almenada_v4 | Art/Environment/VicunaGeo2026/Candidatos | base | base |
| P0 | city_trash_bin | Art/Environment/Decorations | base | — |
| P0 | city_trash_bin | Resources/Decorations | base | base |
| P0 | decor_arbol_pimiento | Art/Environment/Decorations | base | — |
| P0 | decor_arbol_pimiento | Resources/Decorations | base | base |
| P0 | decor_banca_vicuna | Art/Environment/Decorations | base | — |
| P0 | decor_banca_vicuna | Resources/Decorations | base | base |
| P0 | decor_carrito_feria_elqui | Art/Environment/Decorations | _closed, base | — |
| P0 | decor_carrito_feria_elqui | Resources/Decorations | _closed, base | base |
| P0 | decor_palmera_patrimonial_vicuna | Art/Environment/Decorations | base | — |
| P0 | decor_palmera_patrimonial_vicuna | Resources/Decorations | base | base |
| P0 | decor_pirca_elqui | Art/Environment/Decorations | base | — |
| P0 | decor_pirca_elqui | Resources/Decorations | base | base |
| P0 | decor_planter_bougainvillea | Art/Environment/Decorations | base | — |
| P0 | decor_planter_bougainvillea | Resources/Decorations | base | base |
| P0 | door_kitchen_closed | Art/Construction/Doors | _dawn, _night, _sunset, base | base |
| P0 | door_kitchen_closed | Resources/Construction | _dawn, _night, _sunset | — |
| P0 | door_kitchen_open | Art/Construction/Doors | _dawn, _night, _sunset, base | base |
| P0 | door_kitchen_open | Resources/Construction | _dawn, _night, _sunset | — |
| P0 | door_kitchen_rustic_closed | Art/Construction/Doors | _dawn, _night, _sunset, base | base |
| P0 | door_kitchen_rustic_closed | Resources/Construction | _dawn, _night, _sunset | — |
| P0 | door_kitchen_rustic_open | Art/Construction/Doors | _dawn, _night, _sunset, base | base |
| P0 | door_kitchen_rustic_open | Resources/Construction | _dawn, _night, _sunset | — |
| P0 | door_restaurant_double | Art/Environment/Decorations | base | base |
| P0 | door_restaurant_double | Resources/Decorations | _dawn, _night, _sunset, base | — |
| P0 | door_restaurant_double_open | Art/Environment/Decorations | base | base |
| P0 | door_restaurant_double_open | Resources/Decorations | _dawn, _night, _sunset, base | — |
| P0 | facade_casa_cultura_vicuna | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_casa_cultura_vicuna | Resources/Exterior | _dawn, _night_lit, _night_unlit, _sunset, base | base |
| P0 | facade_casona_colonial_blanca | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_casona_colonial_blanca | Resources/Exterior | _dawn, _night_lit, _night_unlit, _sunset, base | base |
| P0 | facade_casona_colonial_vicuna | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_casona_colonial_vicuna | Resources/Exterior | _dawn, _night_lit, _night_unlit, _sunset, base | base |
| P0 | facade_comercio_vicuna_right | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_comercio_vicuna_right | Resources/Exterior | _dawn, _night_lit, _night_unlit, _sunset, base | base |
| P0 | facade_hotel_terral_left | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_hotel_terral_left | Resources/Exterior | _dawn, _night_lit, _night_unlit, _sunset, base | base |
| P0 | facade_iglesia_inmaculada_vicuna | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_iglesia_inmaculada_vicuna | Resources/Exterior | _dawn, _night_lit, _night_unlit, _sunset, base | base |
| P0 | facade_municipalidad_vicuna | Art/Environment/Decorations | base | — |
| P0 | facade_municipalidad_vicuna | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_municipalidad_vicuna | Resources/Decorations | _night_lit, base | base |
| P0 | facade_municipalidad_vicuna | Resources/Exterior | _dawn, _night_unlit, _sunset, base | — |
| P0 | facade_pueblito_artesanos_vicuna | Art/Exterior/Facades | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P0 | facade_pueblito_artesanos_vicuna | Resources/Exterior | _dawn, _night_lit, _night_unlit, _sunset, base | base |
| P0 | fence_rustic | Art/Environment | base | base |
| P0 | sign_expansion_crafting | Art/Construction | base | base |
| P0 | sign_expansion_crafting | Resources/Construction | base | — |
| P0 | sign_expansion_crops | Art/Construction | base | base |
| P0 | sign_expansion_crops | Resources/Construction | base | — |
| P0 | sign_expansion_market | Art/Construction | base | base |
| P0 | sign_expansion_market | Resources/Construction | base | — |
| P0 | sign_expansion_terrace | Art/Construction | base | base |
| P0 | sign_expansion_terrace | Resources/Construction | base | — |
| P0 | sign_stall_amelia | Art/Exterior/Signs | base | base |
| P0 | sign_stall_bruno | Art/Exterior/Signs | base | base |
| P0 | sign_stall_elena | Art/Exterior/Signs | base | base |
| P0 | sign_stall_lucas | Art/Exterior/Signs | base | base |
| P0 | sign_stall_marina | Art/Exterior/Signs | base | base |
| P0 | sign_stall_sofia | Art/Exterior/Signs | base | base |
| P0 | sign_stall_tomas | Art/Exterior/Signs | base | base |
| P0 | sign_stall_wood | Art/Exterior | base | — |
| P0 | sign_stall_wood | Resources/Exterior | base | base |
| P0 | store_bazar_amelia | Art/Exterior/Stores | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_bazar_amelia | Resources/Exterior | _closed, _dawn, _night, _sunset, base | — |
| P0 | store_carniceria_bruno | Art/Exterior/Stores | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_carniceria_bruno | Resources/Exterior | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_especias_condimentos | Art/Exterior/Stores | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_especias_condimentos | Resources/Exterior | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_panaderia_tomas | Art/Exterior/Stores | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_panaderia_tomas | Resources/Exterior | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_pescaderia_lucas | Art/Exterior/Stores | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_pescaderia_lucas | Resources/Exterior | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_queseria_sofia | Art/Exterior/Stores | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_queseria_sofia | Resources/Exterior | _closed, _dawn, _night, _sunset, base | — |
| P0 | store_verduleria_elena | Art/Exterior/Stores | _closed, _dawn, _night, _sunset, base | base |
| P0 | store_verduleria_elena | Resources/Exterior | _closed, _dawn, _night, _sunset, base | base |
| P0 | street_bollards_vicuna | Art/Environment/Decorations | base | — |
| P0 | street_bollards_vicuna | Resources/Decorations | base | base |
| P0 | street_lamp_vicuna | Art/Environment/Decorations | _lit, base | — |
| P0 | street_lamp_vicuna | Resources/Decorations | _lit, base | base |
| P0 | street_sign_vicuna | Art/Environment/Decorations | base | — |
| P0 | street_sign_vicuna | Resources/Decorations | base | base |
| P0 | wall_kitchen_partition | Art/Construction | _dawn, _night, _sunset, base | base |
| P0 | wall_kitchen_partition | Resources/Construction | _dawn, _night, _sunset | — |
| P0 | wall_wood_rustic | Art/Construction | _dawn, _night, _sunset, base | base |
| P0 | wall_wood_rustic | Resources/Construction | _dawn, _night, _sunset | — |
| P0 | window_wood_curtains | Art/Construction/Windows | _night_lit, _night_unlit, _sunset, base | base |
| P0 | window_wood_curtains | Resources/Construction | _night_lit, _night_unlit, _sunset, base | — |
| P0 | window_wood_curtains | Resources/Construction/Windows | _night_lit, _night_unlit, _sunset, base | — |
| P0 | window_wood_curtains | Resources/Exterior | _night_lit, _night_unlit, _sunset, base | — |
| P1 | cand_memorial_rostro_mistral_piedra | Art/Environment/VicunaGeo2026/Candidatos | base | — |
| P1 | cand_memorial_rostro_mistral_v2 | Art/Environment/VicunaGeo2026/Candidatos | base | — |
| P1 | cand_memorial_rostro_mistral_v3 | Art/Environment/VicunaGeo2026/Candidatos | base | — |
| P1 | cand_memorial_rostro_mistral_v4 | Art/Environment/VicunaGeo2026/Candidatos | base | — |
| P1 | cand_torre_bauer_almenada | Art/Environment/VicunaGeo2026/Candidatos | base | — |
| P1 | cand_torre_bauer_almenada_v2 | Art/Environment/VicunaGeo2026/Candidatos | base | — |
| P1 | cand_torre_bauer_almenada_v3 | Art/Environment/VicunaGeo2026/Candidatos | base | — |
| P1 | deco_wall_lantern | Art/Furniture/Decorations | base | — |
| P1 | decor_monumento_mistral | Art/Environment/Decorations | base | — |
| P1 | decor_monumento_mistral | Resources/Decorations | base | — |
| P1 | decor_pileta_mistral | Art/Environment/Decorations | base | — |
| P1 | decor_pileta_mistral | Resources/Decorations | base | — |
| P1 | decor_torre_bauer | Art/Environment/Decorations | _night_lit, base | — |
| P1 | decor_torre_bauer | Resources/Decorations | _dawn, _night_lit, _night_unlit, _sunset, base | — |
| P1 | delivery_truck_blue | Art/Environment/Decorations | base | — |
| P1 | delivery_truck_blue | Resources/Decorations | base | — |
| P1 | door_cantina_wood_closed | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_cantina_wood_closed | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_cantina_wood_open | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_cantina_wood_open | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_kitchen_bistro_closed | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_kitchen_bistro_closed | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_kitchen_bistro_open | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_kitchen_bistro_open | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_kitchen_steel_closed | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_kitchen_steel_closed | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_kitchen_steel_compact_closed | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_kitchen_steel_compact_closed | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_kitchen_steel_compact_open | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_kitchen_steel_compact_open | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_kitchen_steel_open | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_kitchen_steel_open | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_wood_closed | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_wood_closed | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | door_wood_open | Art/Construction/Doors | _dawn, _night, _sunset, base | — |
| P1 | door_wood_open | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | professional_kitchen_room_door_tiles | Art/Environment/Tiles | base | — |
| P1 | professional_kitchen_room_door_tiles | Resources/Floor | base | — |
| P1 | shop_market_stall | Art/Exterior | base | — |
| P1 | sign_cartel_casero_standing | Art/Environment | base | — |
| P1 | sign_cartel_casero_standing | Resources/Environment | base | — |
| P1 | sign_expansion_kitchen | Art/Construction | base | — |
| P1 | sign_expansion_kitchen | Resources/Construction | base | — |
| P1 | sign_for_sale | Art/Environment | base | — |
| P1 | sign_wood | Art/Construction | base | — |
| P1 | sign_wood | Resources/Construction | base | — |
| P1 | sign_wooden_rustic | Art/Exterior | base | — |
| P1 | stall_bazar_amelia | Art/Exterior/Storefronts | _closed, _closed_lit, base | — |
| P1 | stall_carniceria_bruno | Art/Exterior/Storefronts | _closed, _closed_lit, base | — |
| P1 | stall_especias_condimentos | Art/Exterior/Storefronts | _closed, _closed_lit, base | — |
| P1 | stall_panaderia_tomas | Art/Exterior/Storefronts | _closed, _closed_lit, base | — |
| P1 | stall_pescaderia_lucas | Art/Exterior/Storefronts | _closed, _closed_lit, base | — |
| P1 | stall_queseria_sofia | Art/Exterior/Storefronts | _closed, _closed_lit, base | — |
| P1 | stall_verduleria_elena | Art/Exterior/Storefronts | _closed, _closed_lit, base | — |
| P1 | street_lamp | Art/Environment/Decorations | base | — |
| P1 | street_lamp | Resources/Decorations | base | — |
| P1 | wall_adobe_rustic | Art/Construction/Walls | _dawn, _night, _sunset, base | — |
| P1 | wall_adobe_rustic | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_brick_colonial | Art/Construction/Walls | _dawn, _night, _sunset, base | — |
| P1 | wall_brick_colonial | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_brick_red | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_brick_red | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_kitchen_aqua | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_kitchen_aqua | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_kitchen_brick | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_kitchen_brick | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_kitchen_steel | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_kitchen_steel | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_kitchen_stone | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_kitchen_stone | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_lantern_elqui | Art/Furniture/Decorations/Lote05 | base | — |
| P1 | wall_navy_blue | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_navy_blue | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_plaster_white | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_plaster_white | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_sage_green | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_sage_green | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_stone_cellar | Art/Construction/Walls | _dawn, _night, _sunset, base | — |
| P1 | wall_stone_cellar | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_warm_terracotta | Art/Construction | _dawn, _night, _sunset, base | — |
| P1 | wall_warm_terracotta | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | wall_wood_tavern | Art/Construction/Walls | _dawn, _night, _sunset, base | — |
| P1 | wall_wood_tavern | Resources/Construction | _dawn, _night, _sunset | — |
| P1 | window_glass_rustic | Art/Construction/Windows | _night_lit, _night_unlit, _sunset, base | — |
| P1 | window_glass_rustic | Resources/Construction | _night_lit, _night_unlit, _sunset, base | — |
| P1 | window_glass_rustic | Resources/Construction/Windows | _night_lit, _night_unlit, _sunset, base | — |
| P1 | window_glass_rustic | Resources/Exterior | _night_lit, _night_unlit, _sunset, base | — |
