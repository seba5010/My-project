# R04 · Duplicados en Resources
Villa del Chef · Auditoría estática del 20 de diciembre de 2026

**198 claves, 450 archivos y 116 grupos con contenido distinto.** Hay 106 grupos peligrosos según un criterio preventivo. En 17 hay una ruta fija verificable, incluida una exclusiva de diagnóstico. En otros 89 la ruta depende del sprite y de las condiciones de carga. No se ejecutó Unity.

| Evidencia principal | Distintos | Idénticos |
|---|---:|---:|
| Ruta fija en el juego, literal, constante o lista | 16 | 0 |
| Ruta dinámica compatible | 89 | 59 |
| Solo diagnóstico o validación | 1 | 0 |
| Sin carga localizada | 10 | 23 |
| Total | 116 | 82 |

## Qué revisar primero

1. **Narrative/historias_40_datos** tiene dos JSON de 40 historias. Al comparar por posición difieren 11 entradas en `recipe`, tres en `narrative` y dos en `gameplay` (con solapamiento). La copia del proyecto pesa 204805 bytes y la de importación 204014. Las lecturas están en StoryEpisodeLoader.cs:41, StoryRecipeCatalog40.cs:101 y StoryEpisodeService.cs:128. Una selección ambigua puede cambiar los datos del juego.
2. **15 sprites base con ruta fija en el juego** corresponden a ocho fachadas y siete tiendas. VicunaCityWorldManager.cs:1391 recibe las claves de las líneas 703–872, incluidas las tiendas mediante el bucle de la línea 780. Para la municipalidad usa Decorations en la línea 735. La clave separada de Exterior aparece en diagnóstico.
3. **Variantes horarias**. Comprobar los nombres y componentes de los objetos y las referencias ya asignadas antes de atribuir un fallo visible a una colisión. Las pruebas del editor figuran por separado en cada fila.

## Método y alcance

Se agruparon archivos de Assets por ruta completa relativa a Resources con extensión, excluyendo .meta. Hay 144 pares y 54 tríos. La clave de carga omite la extensión. Se comparó SHA-256 de cada archivo fuente con todas sus copias. Igualdad de bytes no garantiza igualdad de GUID ni de ajustes de importación. El [CSV](resources_duplicados.csv) detalla rutas físicas, hashes completos, referencias y observaciones por grupo.

La raíz canónica inferida para **las 198 filas** es `Assets/_Projet/Resources/`, por su ubicación de producción y la procedencia explícita de las demás copias. Es una decisión de auditoría, sin garantía de precedencia en Unity. Las otras 252 copias se distribuyen entre estas raíces.

- 145 en `Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/VariantesHorarias/Resources/`
- 106 en `Assets/_Projet/Documentation/PlanLanzamiento/Arte/_Respaldo_Fachadas_V1/Resources/`
- 1 en `Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas/_IMPORTAR_EN_UNITY/Assets/_Projet/Resources/`

**PELIGROSO** indica hashes distintos y al menos una llamada fija o una construcción dinámica compatible. Resources.Load no distingue las raíces con la misma clave. La copia elegida puede ser ambigua. La tabla prioriza juego fijo, dinámica, QA y editor en ese orden. Las referencias adicionales se conservan. «Clave L» señala dónde se define la ruta en el mismo archivo. La línea tras el nombre de archivo corresponde a Resources.Load.

El rastreo cubre C# bajo Assets, literales, constantes, listas, funciones auxiliares y plantillas de los controladores. No contabiliza AssetDatabase, enlaces por GUID ni llamadas genéricas sin una ruta trazable. Una coincidencia dinámica señala una posibilidad, sin demostrar que el componente esté presente o que se ejecute esa rama. «Sin carga» significa que no se identificó una llamada para esa clave en el análisis estático.

- DayNightVisualController.cs:261 y 347–348 filtra tiendas y fachadas. Para ventanas y fachadas busca primero Exterior/Facades, luego Exterior, Construction/Windows, Construction y finalmente Decorations según el sufijo. WindowLightController.cs:51–79 sigue ese orden. Un acierto anterior evita consultar las siguientes rutas.
- NightVariantController.cs:49–66 intenta Construction, Decorations y Exterior para dawn, sunset y night si faltan sprites asignados. El descubrimiento automático en DayNightVisualController.cs:389–398 se limita a muros y puertas y excluye varias familias. Las filas con solo NightVariantController requieren que se asocie el componente al sprite correspondiente.
- De los diez grupos distintos sin carga localizada, siete son tiendas con cierre iluminado. DayNightVisualController.cs:300 y StallVisualStateController.cs:101 buscan esa variante solo en Exterior/Storefronts. Otros dos son fachadas candidatas con sufijo night en Exterior/Facades, donde se buscan night_lit y night_unlit. El último es la municipalidad night_unlit en Decorations, carpeta omitida para ese sufijo.

## Índice de código
- `Assets/_Projet/Editor/AssetLoadTest.cs`
- `Assets/_Projet/Scripts/Core/Editor/ComprehensiveIntegrationRunner.cs`
- `Assets/_Projet/Scripts/Core/Editor/DayNightLightingEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneStorefrontUnifierEditor.cs`
- `Assets/_Projet/Scripts/Core/Editor/StoryEpisodeServiceEditModeTests.cs`
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`
- `Assets/_Projet/Scripts/Core/StoryEpisodeLoader.cs`
- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
- `Assets/_Projet/Scripts/Environment/NightVariantController.cs`
- `Assets/_Projet/Scripts/StoryEpisodes/StoryEpisodeService.cs`
- `Assets/_Projet/Scripts/StoryEpisodes/StoryRecipeCatalog40.cs`
- `Assets/_Projet/Scripts/Urban/AssetAvailabilityChecker.cs`
- `Assets/_Projet/Scripts/Urban/StallVisualStateController.cs`
- `Assets/_Projet/Scripts/Urban/VicunaCityWorldManager.cs`
- `Assets/_Projet/Scripts/Urban/WindowLightController.cs`
- `Assets/_Projet/TestAssetLoader.cs`
- `Assets/_Projet/Validation/VicuñaCityQAValidator.cs`

## Inventario completo

La segunda columna indica archivos / hashes SHA-256 únicos. El nombre de archivo físico añade .png salvo en Narrative, donde añade .json.

| Clave de Resources.Load | Copias / hashes | Resultado | Cargas por archivo y línea |
|---|---:|---|---|
| Construction/Windows/window_wood_curtains_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica DayNightVisualController.cs:358, WindowLightController.cs:53 |
| Construction/Windows/window_wood_curtains_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Construction/Windows/window_wood_curtains_night_lit | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:368, WindowLightController.cs:69 |
| Construction/Windows/window_wood_curtains_night_unlit | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:373, WindowLightController.cs:77 |
| Construction/Windows/window_wood_curtains_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:363, WindowLightController.cs:61 |
| Construction/sign_expansion_crafting_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:52 |
| Construction/sign_expansion_crafting_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:64 |
| Construction/sign_expansion_crafting_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:58 |
| Construction/sign_expansion_crops_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:52 |
| Construction/sign_expansion_crops_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:64 |
| Construction/sign_expansion_crops_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:58 |
| Construction/sign_expansion_market_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:52 |
| Construction/sign_expansion_market_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:64 |
| Construction/sign_expansion_market_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:58 |
| Construction/sign_expansion_terrace_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:52 |
| Construction/sign_expansion_terrace_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:64 |
| Construction/sign_expansion_terrace_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:58 |
| Construction/window_wood_curtains_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica DayNightVisualController.cs:359, NightVariantController.cs:52, WindowLightController.cs:54 |
| Construction/window_wood_curtains_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:64 |
| Construction/window_wood_curtains_night_lit | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:369, WindowLightController.cs:70<br>Editor DayNightLightingEditModeTests.cs:488 |
| Construction/window_wood_curtains_night_unlit | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:374, WindowLightController.cs:78<br>Editor DayNightLightingEditModeTests.cs:490 |
| Construction/window_wood_curtains_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:364, NightVariantController.cs:58, WindowLightController.cs:62<br>Editor DayNightLightingEditModeTests.cs:486 |
| Decorations/arch_restaurant_entrance_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/arch_restaurant_entrance_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/arch_restaurant_entrance_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/cand_decor_escenario_plaza_mistral_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/cand_decor_escenario_plaza_mistral_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/cand_decor_escenario_plaza_mistral_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/city_trash_bin_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/city_trash_bin_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/city_trash_bin_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/decor_arbol_pimiento_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/decor_arbol_pimiento_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/decor_arbol_pimiento_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/decor_banca_vicuna_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/decor_banca_vicuna_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/decor_banca_vicuna_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/decor_carrito_feria_elqui_closed_lit | 2 / 1 | IDÉNTICO · sin carga |  |
| Decorations/decor_carrito_feria_elqui_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica DayNightVisualController.cs:287, NightVariantController.cs:53, StallVisualStateController.cs:79 |
| Decorations/decor_carrito_feria_elqui_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica DayNightVisualController.cs:295, NightVariantController.cs:65, StallVisualStateController.cs:91 |
| Decorations/decor_carrito_feria_elqui_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica DayNightVisualController.cs:291, NightVariantController.cs:59, StallVisualStateController.cs:85 |
| Decorations/decor_palmera_patrimonial_vicuna_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/decor_palmera_patrimonial_vicuna_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/decor_palmera_patrimonial_vicuna_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/decor_pirca_elqui_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/decor_pirca_elqui_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/decor_pirca_elqui_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/decor_planter_bougainvillea_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/decor_planter_bougainvillea_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/decor_planter_bougainvillea_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/facade_municipalidad_vicuna | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L735)<br>QA VicuñaCityQAValidator.cs:203 (clave L192) |
| Decorations/facade_municipalidad_vicuna_dawn | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:360, NightVariantController.cs:53, WindowLightController.cs:55 |
| Decorations/facade_municipalidad_vicuna_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/facade_municipalidad_vicuna_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:370, WindowLightController.cs:71 |
| Decorations/facade_municipalidad_vicuna_night_unlit | 3 / 2 | DISTINTO · sin carga |  |
| Decorations/facade_municipalidad_vicuna_sunset | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:365, NightVariantController.cs:59, WindowLightController.cs:63 |
| Decorations/fence_rustic_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/fence_rustic_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/fence_rustic_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/street_bollards_vicuna_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/street_bollards_vicuna_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/street_bollards_vicuna_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/street_lamp_vicuna_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/street_lamp_vicuna_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/street_lamp_vicuna_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Decorations/street_sign_vicuna_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:53 |
| Decorations/street_sign_vicuna_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:65 |
| Decorations/street_sign_vicuna_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:59 |
| Exterior/Facades/cand_facade_museo_arte_sacro_vicuna_dawn | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:356, WindowLightController.cs:51 |
| Exterior/Facades/cand_facade_museo_arte_sacro_vicuna_night | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/Facades/cand_facade_museo_arte_sacro_vicuna_night_lit | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:366, WindowLightController.cs:67 |
| Exterior/Facades/cand_facade_museo_arte_sacro_vicuna_night_unlit | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:371, WindowLightController.cs:75 |
| Exterior/Facades/cand_facade_museo_arte_sacro_vicuna_sunset | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:361, WindowLightController.cs:59 |
| Exterior/Facades/cand_facade_teatro_municipal_vicuna_dawn | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:356, WindowLightController.cs:51 |
| Exterior/Facades/cand_facade_teatro_municipal_vicuna_night | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/Facades/cand_facade_teatro_municipal_vicuna_night_lit | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:366, WindowLightController.cs:67 |
| Exterior/Facades/cand_facade_teatro_municipal_vicuna_night_unlit | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:371, WindowLightController.cs:75 |
| Exterior/Facades/cand_facade_teatro_municipal_vicuna_sunset | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:361, WindowLightController.cs:59 |
| Exterior/Signs/sign_stall_amelia_dawn | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_amelia_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_amelia_sunset | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_bruno_dawn | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_bruno_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_bruno_sunset | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_elena_dawn | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_elena_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_elena_sunset | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_lucas_dawn | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_lucas_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_lucas_sunset | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_marina_dawn | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_marina_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_marina_sunset | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_sofia_dawn | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_sofia_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_sofia_sunset | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_tomas_dawn | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_tomas_night | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/Signs/sign_stall_tomas_sunset | 2 / 1 | IDÉNTICO · sin carga |  |
| Exterior/facade_casa_cultura_vicuna | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L751)<br>QA AssetAvailabilityChecker.cs:60 (clave L24), VicuñaCityQAValidator.cs:203 (clave L193) |
| Exterior/facade_casa_cultura_vicuna_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52 |
| Exterior/facade_casa_cultura_vicuna_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_casa_cultura_vicuna_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68 |
| Exterior/facade_casa_cultura_vicuna_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_casa_cultura_vicuna_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60 |
| Exterior/facade_casona_colonial_blanca | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L815) |
| Exterior/facade_casona_colonial_blanca_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52 |
| Exterior/facade_casona_colonial_blanca_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_casona_colonial_blanca_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68 |
| Exterior/facade_casona_colonial_blanca_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_casona_colonial_blanca_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60 |
| Exterior/facade_casona_colonial_vicuna | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L814) |
| Exterior/facade_casona_colonial_vicuna_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52<br>Editor ComprehensiveIntegrationRunner.cs:148 |
| Exterior/facade_casona_colonial_vicuna_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_casona_colonial_vicuna_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68 |
| Exterior/facade_casona_colonial_vicuna_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_casona_colonial_vicuna_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60 |
| Exterior/facade_comercio_vicuna_right | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L872) |
| Exterior/facade_comercio_vicuna_right_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52 |
| Exterior/facade_comercio_vicuna_right_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_comercio_vicuna_right_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68 |
| Exterior/facade_comercio_vicuna_right_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_comercio_vicuna_right_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60 |
| Exterior/facade_hotel_terral_left | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L798) |
| Exterior/facade_hotel_terral_left_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52<br>Editor ComprehensiveIntegrationRunner.cs:146, DayNightLightingEditModeTests.cs:667 |
| Exterior/facade_hotel_terral_left_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_hotel_terral_left_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68<br>Editor DayNightLightingEditModeTests.cs:669 |
| Exterior/facade_hotel_terral_left_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_hotel_terral_left_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60<br>Editor ComprehensiveIntegrationRunner.cs:147, DayNightLightingEditModeTests.cs:668 |
| Exterior/facade_iglesia_inmaculada_vicuna | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L703)<br>QA AssetAvailabilityChecker.cs:60 (clave L21), TestAssetLoader.cs:13, VicuñaCityQAValidator.cs:150, VicuñaCityQAValidator.cs:203 (clave L190)<br>Editor AssetLoadTest.cs:26 (clave L15) |
| Exterior/facade_iglesia_inmaculada_vicuna_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52 |
| Exterior/facade_iglesia_inmaculada_vicuna_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_iglesia_inmaculada_vicuna_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68 |
| Exterior/facade_iglesia_inmaculada_vicuna_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_iglesia_inmaculada_vicuna_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60 |
| Exterior/facade_municipalidad_vicuna | 2 / 2 | PELIGROSO · QA | QA AssetAvailabilityChecker.cs:60 (clave L23), TestAssetLoader.cs:14 |
| Exterior/facade_municipalidad_vicuna_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52 |
| Exterior/facade_municipalidad_vicuna_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_municipalidad_vicuna_night_lit | 3 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68 |
| Exterior/facade_municipalidad_vicuna_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_municipalidad_vicuna_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60 |
| Exterior/facade_pueblito_artesanos_vicuna | 2 / 2 | PELIGROSO · fija | Juego RestaurantBootstrap.cs:1765, VicunaCityWorldManager.cs:1391 (clave L719)<br>QA AssetAvailabilityChecker.cs:60 (clave L22), VicuñaCityQAValidator.cs:151, VicuñaCityQAValidator.cs:203 (clave L191) |
| Exterior/facade_pueblito_artesanos_vicuna_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52 |
| Exterior/facade_pueblito_artesanos_vicuna_night | 3 / 2 | PELIGROSO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/facade_pueblito_artesanos_vicuna_night_lit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68 |
| Exterior/facade_pueblito_artesanos_vicuna_night_unlit | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76 |
| Exterior/facade_pueblito_artesanos_vicuna_sunset | 3 / 3 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60 |
| Exterior/sign_stall_wood_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:54 |
| Exterior/sign_stall_wood_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/sign_stall_wood_sunset | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:60 |
| Exterior/store_bazar_amelia | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L774)<br>Dinámica DayNightVisualController.cs:272<br>Editor RestaurantSceneStorefrontUnifierEditor.cs:217 (clave L168) |
| Exterior/store_bazar_amelia_closed | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:298, StallVisualStateController.cs:96 |
| Exterior/store_bazar_amelia_closed_lit | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/store_bazar_amelia_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:286, NightVariantController.cs:54, StallVisualStateController.cs:78 |
| Exterior/store_bazar_amelia_night | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:294, NightVariantController.cs:66, StallVisualStateController.cs:90 |
| Exterior/store_bazar_amelia_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:290, NightVariantController.cs:60, StallVisualStateController.cs:84 |
| Exterior/store_carniceria_bruno | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L768)<br>Dinámica DayNightVisualController.cs:272<br>QA AssetAvailabilityChecker.cs:60 (clave L25), VicuñaCityQAValidator.cs:203 (clave L194)<br>Editor RestaurantSceneStorefrontUnifierEditor.cs:217 (clave L124) |
| Exterior/store_carniceria_bruno_closed | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:298, StallVisualStateController.cs:96 |
| Exterior/store_carniceria_bruno_closed_lit | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/store_carniceria_bruno_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:286, NightVariantController.cs:54, StallVisualStateController.cs:78 |
| Exterior/store_carniceria_bruno_night | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:294, NightVariantController.cs:66, StallVisualStateController.cs:90 |
| Exterior/store_carniceria_bruno_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:290, NightVariantController.cs:60, StallVisualStateController.cs:84 |
| Exterior/store_especias_condimentos | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L769)<br>Dinámica DayNightVisualController.cs:272<br>Editor RestaurantSceneStorefrontUnifierEditor.cs:217 (clave L157) |
| Exterior/store_especias_condimentos_closed | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:298, StallVisualStateController.cs:96 |
| Exterior/store_especias_condimentos_closed_lit | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/store_especias_condimentos_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:286, NightVariantController.cs:54, StallVisualStateController.cs:78 |
| Exterior/store_especias_condimentos_night | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:294, NightVariantController.cs:66, StallVisualStateController.cs:90 |
| Exterior/store_especias_condimentos_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:290, NightVariantController.cs:60, StallVisualStateController.cs:84 |
| Exterior/store_panaderia_tomas | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L770)<br>Dinámica DayNightVisualController.cs:272<br>QA AssetAvailabilityChecker.cs:60 (clave L26), VicuñaCityQAValidator.cs:203 (clave L195)<br>Editor RestaurantSceneStorefrontUnifierEditor.cs:217 (clave L146) |
| Exterior/store_panaderia_tomas_closed | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:298, StallVisualStateController.cs:96 |
| Exterior/store_panaderia_tomas_closed_lit | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/store_panaderia_tomas_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:286, NightVariantController.cs:54, StallVisualStateController.cs:78 |
| Exterior/store_panaderia_tomas_night | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:294, NightVariantController.cs:66, StallVisualStateController.cs:90 |
| Exterior/store_panaderia_tomas_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:290, NightVariantController.cs:60, StallVisualStateController.cs:84 |
| Exterior/store_pescaderia_lucas | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L772)<br>Dinámica DayNightVisualController.cs:272<br>Editor RestaurantSceneStorefrontUnifierEditor.cs:217 (clave L113) |
| Exterior/store_pescaderia_lucas_closed | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:298, StallVisualStateController.cs:96 |
| Exterior/store_pescaderia_lucas_closed_lit | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/store_pescaderia_lucas_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:286, NightVariantController.cs:54, StallVisualStateController.cs:78 |
| Exterior/store_pescaderia_lucas_night | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:294, NightVariantController.cs:66, StallVisualStateController.cs:90 |
| Exterior/store_pescaderia_lucas_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:290, NightVariantController.cs:60, StallVisualStateController.cs:84 |
| Exterior/store_queseria_sofia | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L773)<br>Dinámica DayNightVisualController.cs:272<br>Editor RestaurantSceneStorefrontUnifierEditor.cs:217 (clave L179) |
| Exterior/store_queseria_sofia_closed | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:298, StallVisualStateController.cs:96 |
| Exterior/store_queseria_sofia_closed_lit | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/store_queseria_sofia_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:286, NightVariantController.cs:54, StallVisualStateController.cs:78 |
| Exterior/store_queseria_sofia_night | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:294, NightVariantController.cs:66, StallVisualStateController.cs:90 |
| Exterior/store_queseria_sofia_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:290, NightVariantController.cs:60, StallVisualStateController.cs:84 |
| Exterior/store_verduleria_elena | 2 / 2 | PELIGROSO · fija | Juego VicunaCityWorldManager.cs:1391 (clave L771)<br>Dinámica DayNightVisualController.cs:272<br>Editor RestaurantSceneStorefrontUnifierEditor.cs:217 (clave L135) |
| Exterior/store_verduleria_elena_closed | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:298, StallVisualStateController.cs:96 |
| Exterior/store_verduleria_elena_closed_lit | 3 / 2 | DISTINTO · sin carga |  |
| Exterior/store_verduleria_elena_dawn | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:286, NightVariantController.cs:54, StallVisualStateController.cs:78 |
| Exterior/store_verduleria_elena_night | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:294, NightVariantController.cs:66, StallVisualStateController.cs:90 |
| Exterior/store_verduleria_elena_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:290, NightVariantController.cs:60, StallVisualStateController.cs:84 |
| Exterior/window_wood_curtains_dawn | 2 / 1 | IDÉNTICO · dinámica | Dinámica DayNightVisualController.cs:357, NightVariantController.cs:54, WindowLightController.cs:52 |
| Exterior/window_wood_curtains_night | 2 / 1 | IDÉNTICO · dinámica | Dinámica NightVariantController.cs:66 |
| Exterior/window_wood_curtains_night_lit | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:367, WindowLightController.cs:68<br>Editor DayNightLightingEditModeTests.cs:489 |
| Exterior/window_wood_curtains_night_unlit | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:372, WindowLightController.cs:76<br>Editor DayNightLightingEditModeTests.cs:491 |
| Exterior/window_wood_curtains_sunset | 2 / 2 | PELIGROSO · dinámica | Dinámica DayNightVisualController.cs:362, NightVariantController.cs:60, WindowLightController.cs:60<br>Editor DayNightLightingEditModeTests.cs:487 |
| Narrative/historias_40_datos | 2 / 2 | PELIGROSO · fija | Juego StoryEpisodeLoader.cs:41 (clave L16), StoryEpisodeService.cs:128 (clave L35), StoryRecipeCatalog40.cs:101 (clave L92)<br>Editor StoryEpisodeServiceEditModeTests.cs:289 (clave L23), StoryEpisodeServiceEditModeTests.cs:30 (clave L23), StoryEpisodeServiceEditModeTests.cs:325 (clave L23), StoryEpisodeServiceEditModeTests.cs:353 (clave L23), StoryEpisodeServiceEditModeTests.cs:381 (clave L23), StoryEpisodeServiceEditModeTests.cs:411 (clave L23), StoryEpisodeServiceEditModeTests.cs:449 (clave L23), StoryEpisodeServiceEditModeTests.cs:492 (clave L23), StoryEpisodeServiceEditModeTests.cs:531 (clave L23), StoryEpisodeServiceEditModeTests.cs:73 (clave L23) |
