# VDC-L6-06C · Arquitectura de Vicuña · 17 de diciembre de 2026

**34 variantes nuevas y 12 láminas** en `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/VariantesHorarias2/`. Son candidatos sin importar. Se reutilizaron 14 imágenes existentes para completar las comparativas.

## Revisión con Pillow

Se reabrieron los PNG en RGBA y se compararon ancho, alto y cada valor alfa de 8 bits, incluidas transparencias parciales. Los cuatro resultados por fila siguen el orden amanecer, atardecer, noche encendida y noche apagada. La última columna cuenta los píxeles RGB distintos entre ambas noches. Se comprobó que coinciden exactamente con la selección de vidrio.

| Base | Referencias directas | Tamaño común | Nuevas | Diferencias alfa por fase | Vidrio |
|---|---:|---:|---:|---|---:|
| door_kitchen_rustic_open | 7 | 32×64 | 2 | 0 / 0 / 0 / 0 | 0 |
| puesto_greda | 1 | 96×80 | 4 | 0 / 0 / 0 / 0 | 0 |
| puesto_lapislazuli | 1 | 96×80 | 4 | 0 / 0 / 0 / 0 | 0 |
| puesto_papayas | 1 | 96×80 | 4 | 0 / 0 / 0 / 0 | 0 |
| puesto_pisco_dulces | 1 | 96×80 | 4 | 0 / 0 / 0 / 0 | 0 |
| puesto_telares | 1 | 96×80 | 4 | 0 / 0 / 0 / 0 | 0 |
| plaza_feria_greda | 2 | 48×48 | 2 | 0 / 0 / 0 / 0 | 0 |
| door_kitchen_rustic_closed | 7 | 32×64 | 2 | 0 / 0 / 0 / 0 | 49 |
| relleno_fachada_colonial_balcon | 9 | 32×80 | 2 | 0 / 0 / 0 / 0 | 162 |
| relleno_fachada_colonial_porton | 8 | 48×80 | 2 | 0 / 0 / 0 / 0 | 0 |
| relleno_fachada_colonial_reja | 11 | 32×80 | 2 | 0 / 0 / 0 / 0 | 207 |
| relleno_fachada_colonial_zaguan | 6 | 48×80 | 2 | 0 / 0 / 0 / 0 | 0 |

La visibilidad es estimada. Conté referencias directas m_Sprite por GUID en 05_Vicuna.unity y revisé PlazaCompositionBuilder.VicunaCity2026.cs y SceneSplitR1. Prioricé las cuatro fachadas repetidas en manzanas, ambos estados de las siete puertas, los cinco puestos de 6×5 del patio artesanal sin ninguna fase y la feria de greda en dos puntos de la plaza. Greda desempata con telar por orden alfabético. El recuento directo omite las celdas de Tilemap y los cambios dinámicos. No mide tiempo en cámara.

Según DayPhaseSchedule, amanecer de 05:00 a 08:30, base hasta las 18:00, atardecer hasta las 20:30 y noche hasta las 05:00, con noche profunda desde las 23:30. La fase profunda no obliga a apagar todas las luces. Los comercios abren de 06:00 a 20:30.

R33 aplicada solo al RGB. Sombras lavanda y altas luces melocotón al amanecer, ámbar al atardecer e índigo con realces superiores de noche. Luz de referencia 2400 K interpretada en la paleta, conservando variación tonal del cristal. Se aislaron los paños azules entre barrotes y los dos colores de vidrio del visor de la puerta. En las nueve bases sin vidrio visible ambas noches son idénticas. Las láminas amplían 3× por vecino más próximo.

## Inventario previo a la entrega

116 rutas incompletas bajo Assets/_Projet. Cada columna busca un PNG hermano con el sufijo literal. Las copias de Art y Resources se cuentan por separado. Los estados genéricos _night, _closed y _closed_lit no sustituyen el par solicitado. Se incluyen elementos auxiliares de construcción, techos, pircas, toldos y escenario para distinguir fondo de catálogo y uso directo. Se omiten señalética, mobiliario, monumentos y versiones de la Torre Bauer. Las bases completas no figuran. No se sincronizó producción ni se ejecutó Unity.

| Ruta | _dawn | _sunset | _night_lit | _night_unlit | Referencias directas |
|---|---|---|---|---|---:|
| Art/Construction/border_restaurant_wall.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_cantina_wood_closed.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_cantina_wood_open.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_bistro_closed.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_bistro_open.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_closed.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_open.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_rustic_closed.png | Sí | Sí | Falta | Falta | 7 |
| Art/Construction/Doors/door_kitchen_rustic_open.png | Sí | Sí | Falta | Falta | 7 |
| Art/Construction/Doors/door_kitchen_steel_closed.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_steel_compact_closed.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_steel_compact_open.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_kitchen_steel_open.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_wood_closed.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Doors/door_wood_open.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_brick_red.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_kitchen_aqua.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_kitchen_brick.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_kitchen_partition.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_kitchen_steel.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_kitchen_stone.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_navy_blue.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_plaster_white.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_sage_green.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_warm_terracotta.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/wall_wood_rustic.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Walls/wall_adobe_rustic.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Walls/wall_brick_colonial.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Walls/wall_stone_cellar.png | Sí | Sí | Falta | Falta | 0 |
| Art/Construction/Walls/wall_wood_tavern.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/Decorations/arch_restaurant_entrance.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/Decorations/decor_carrito_feria_elqui.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/Decorations/decor_pirca_elqui.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/Decorations/door_restaurant_double.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/Decorations/door_restaurant_double_open.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/Manzanas2/puesto_greda.png | Falta | Falta | Falta | Falta | 1 |
| Art/Environment/Manzanas2/puesto_lapislazuli.png | Falta | Falta | Falta | Falta | 1 |
| Art/Environment/Manzanas2/puesto_papayas.png | Falta | Falta | Falta | Falta | 1 |
| Art/Environment/Manzanas2/puesto_pisco_dulces.png | Falta | Falta | Falta | Falta | 1 |
| Art/Environment/Manzanas2/puesto_telares.png | Falta | Falta | Falta | Falta | 1 |
| Art/Environment/PlazaV2/feria_cobre.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/PlazaV2/feria_dulces.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/PlazaV2/feria_papaya.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/PlazaV2/feria_pisco.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/PlazaV2/plaza_feria_greda.png | Sí | Sí | Falta | Falta | 2 |
| Art/Environment/PlazaV2/plaza_feria_telar.png | Sí | Sí | Falta | Falta | 2 |
| Art/Environment/SectoresV1/galpon_huerto.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/SectoresV1/pirca_baja_esquina.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/SectoresV1/pirca_baja_recta.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/SectoresV1/pirca_baja_vertical.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/SectoresV1/relleno_fachada_colonial_balcon.png | Sí | Sí | Falta | Falta | 9 |
| Art/Environment/SectoresV1/relleno_fachada_colonial_porton.png | Sí | Sí | Falta | Falta | 8 |
| Art/Environment/SectoresV1/relleno_fachada_colonial_reja.png | Sí | Sí | Falta | Falta | 11 |
| Art/Environment/SectoresV1/relleno_fachada_colonial_zaguan.png | Sí | Sí | Falta | Falta | 6 |
| Art/Environment/SectoresV1/tejado_manzana_arcilla.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/SectoresV1/tejado_manzana_ocre.png | Sí | Sí | Falta | Falta | 1 |
| Art/Environment/SectoresV1/toldo_feria_azafran.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/SectoresV1/toldo_feria_azul.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/SectoresV1/toldo_feria_carmesi.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/SectoresV1/toldo_feria_verde.png | Sí | Sí | Falta | Falta | 0 |
| Art/Environment/VicunaGeo2026/Candidatos/cand_decor_escenario_plaza_mistral.png | Sí | Sí | Falta | Falta | 1 |
| Art/Exterior/Facades/Restaurant/restaurant_facade_stage0.png | Sí | Sí | Sí | Falta | 0 |
| Art/Exterior/Facades/Restaurant/restaurant_facade_stage1.png | Sí | Sí | Sí | Falta | 0 |
| Art/Exterior/Facades/Restaurant/restaurant_facade_stage2.png | Sí | Sí | Sí | Falta | 0 |
| Art/Exterior/Facades/Restaurant/restaurant_facade_stage3.png | Sí | Sí | Sí | Falta | 0 |
| Art/Exterior/shop_market_stall.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Storefronts/stall_bazar_amelia.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Storefronts/stall_carniceria_bruno.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Storefronts/stall_especias_condimentos.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Storefronts/stall_panaderia_tomas.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Storefronts/stall_pescaderia_lucas.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Storefronts/stall_queseria_sofia.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Storefronts/stall_verduleria_elena.png | Falta | Falta | Falta | Falta | 0 |
| Art/Exterior/Stores/store_bazar_amelia.png | Sí | Sí | Falta | Falta | 1 |
| Art/Exterior/Stores/store_carniceria_bruno.png | Sí | Sí | Falta | Falta | 1 |
| Art/Exterior/Stores/store_especias_condimentos.png | Sí | Sí | Falta | Falta | 1 |
| Art/Exterior/Stores/store_panaderia_tomas.png | Sí | Sí | Falta | Falta | 1 |
| Art/Exterior/Stores/store_pescaderia_lucas.png | Sí | Sí | Falta | Falta | 1 |
| Art/Exterior/Stores/store_queseria_sofia.png | Sí | Sí | Falta | Falta | 1 |
| Art/Exterior/Stores/store_verduleria_elena.png | Sí | Sí | Falta | Falta | 1 |
| Resources/Decorations/arch_restaurant_entrance.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/decor_carrito_feria_elqui.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/decor_pirca_elqui.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/door_restaurant_double.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/door_restaurant_double_open.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/PlazaV2/feria_cobre.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/PlazaV2/feria_dulces.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/PlazaV2/feria_papaya.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/PlazaV2/feria_pisco.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/PlazaV2/plaza_feria_greda.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/PlazaV2/plaza_feria_telar.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/restaurant_facade_stage0.png | Sí | Sí | Sí | Falta | 1 |
| Resources/Decorations/restaurant_facade_stage1.png | Sí | Sí | Sí | Falta | 0 |
| Resources/Decorations/restaurant_facade_stage2.png | Sí | Sí | Sí | Falta | 0 |
| Resources/Decorations/restaurant_facade_stage3.png | Sí | Sí | Sí | Falta | 0 |
| Resources/Decorations/SectoresV1/galpon_huerto.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/pirca_baja_esquina.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/pirca_baja_recta.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/pirca_baja_vertical.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/relleno_fachada_colonial_balcon.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/relleno_fachada_colonial_porton.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/relleno_fachada_colonial_reja.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/relleno_fachada_colonial_zaguan.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/tejado_manzana_arcilla.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/tejado_manzana_ocre.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/toldo_feria_azafran.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/toldo_feria_azul.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/toldo_feria_carmesi.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Decorations/SectoresV1/toldo_feria_verde.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Exterior/store_bazar_amelia.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Exterior/store_carniceria_bruno.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Exterior/store_especias_condimentos.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Exterior/store_panaderia_tomas.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Exterior/store_pescaderia_lucas.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Exterior/store_queseria_sofia.png | Sí | Sí | Falta | Falta | 0 |
| Resources/Exterior/store_verduleria_elena.png | Sí | Sí | Falta | Falta | 0 |
