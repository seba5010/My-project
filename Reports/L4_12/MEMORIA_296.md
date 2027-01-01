# Encargo 296: memoria en Android (solo investigación, no se cambió nada)

## Qué es medido y qué es calculado
- Medido en el equipo (dato del encargo): menú 1,4 GB (gráficos 1,0), ciudad 1,6 GB (1,07), restaurante 2,5 GB.
- Medido en `unity_build_android.log` (build VIEJA del 28-10, APK 289 MB): texturas 970 MB, Atlas_Characters 277,6 MB, Atlas_Furniture 60,5 MB.
- Calculado hoy desde PNG y .meta: ancho*alto*4, x2 si isReadable (ningún PNG grande de Resources usa mipmaps). "Recortado" = caja opaca de cada sprite; no incluye márgenes del atlas.
- Supuesto: qué se carga en cada escena (deducido del código y de las referencias por GUID). No se usó Memory Profiler ni hay log de la build actual. Las filas no se suman sin más: se solapan y la suma estimada del menú (~1,6 GB) pasa lo medido.

## Las 15 causas
| # | MB | Qué | Lo provoca |
|---|----|-----|------------|
| 1 | ~970 (recortado; 1329 en área de sprites) | Atlas_Characters mete TODA `Art/Characters`: 285 de 413 PNG no los referencia nada del build (699 de 1415 MB en PNG completos) | `Art/Atlases/Atlas_Characters.spriteatlasv2` (8192, sin compresión, incluido en build). Se carga entero al usar un solo sprite; lo arrastra al arrancar `ChileEconomyPrices.ApplyOnGameLaunch` (Workers) |
| 2 | 722 (361 GPU + 361 copia en RAM) | 40 láminas de pelea, solo en VS | `Resources/Characters/Pelea`, isReadable=1; `Junta3Chef.Cargadas` nunca se vacía |
| 3 | 469 (117 son copia por isReadable) | Hojas `Generated/CharacterSprites` de los 42 personajes, fuera del atlas (~11 MB c/u, hasta 21) | Cargan todos: `AmbientCharacterSpawner.LoadAvailableFriends` (menú), `VicunaPedestrianSpawner:58`, `ShopInteriorController:1269`, `CustomerManager.GetEligibleFriends`, `HelperIntroDialogUI.GetEligibleHelperFriends` |
| 4 | 225 (116 copia) | Interiores, 901 PNG legibles; se cargan por local visitado, no todos a la vez | `Resources/Interiores`; `InteriorPersonal.CacheCuadros` |
| 5 | ~181 (233 completo; 121 sin referencia) | Atlas_Furniture | Atlas + `LoadPinned<FurnitureSO>` al arrancar |
| 6 | 140 | Animaciones extendidas, 35 hojas (por personaje, según se usen) | `CharacterExtendedAnimationPlayer:35` |
| 7 | 96 PCM | 570 s de música VS en DecompressOnLoad | `Resources/Music/VS`, `MusicaVs:305` |
| 8 | 90 | 15 utensilios de ~1254 px (6 MB c/u) | `LoadAll<KitchenToolSO>`: `KitchenEquipment.tools` (estático), `PhoneUIController:1805` |
| 9 | ~70 | Atlas Environment 36, Exterior 21, UI 14 | Se arrastran al arrancar por Vendors, Crops, Quests, Expansions |
| 10 | 65 | Imágenes del teléfono | `Resources/UI/Phone` |
| 11 | 57 | Imágenes del VS | `Resources/UI/VS`; caché de `VsPiezas` |
| 12 | 48 | Cocina `Art/Kitchen`, retenida desde el arranque | `LoadPinned<FurnitureSO>` |
| 13 | 31 (15 copia) | `Resources/Exterior`, legibles | caché estática |
| 14 | ~25 | `esenario` (12) y `Ciudad/Terminal` (13) | ciudad y 03_Prologue |
| 15 | 24 | `Decorations/PlazaV2` | ciudad |

## Retención
- `ChileEconomyPrices.Pinned` deja vivos para siempre Ingredients, Recipes, Furniture, Crops, Expansions, Workers, Vendors y Quests, con sus texturas. Es a propósito (si no, se pierden los precios).
- Cachés que no sueltan: `CharacterCatalog._cache`, `DialogueManager.MerchantSOCache`, `V8RuntimeSupport.CharacterCache`, `CookStationUI.characterCache`, `Junta3Chef.Cargadas`, `VsPiezas`, `VehiculoCiudad._spriteCache`.
- `UnloadUnusedAssets` solo se llama desde `CharacterCatalog` (clientes y prólogo).

## Descartado
- MSAA 1, HDR apagado, luz 2D a escala 0,5, Android con antialias 0: poco peso. RenderTexture solo en la intro y en QA.
- Música del restaurante (140 MB en PCM) ya va en Streaming. Los efectos son chicos.

## Plan (ahorro/riesgo; las cifras son estimadas)
0. Sacar el log "Uncompressed usage" de la build actual y una captura con Memory Profiler. Confirma las filas 1 y 3.
1. Quitar `Art/Characters` de Atlas_Characters (lista de packables vacía; el atlas sigue incluido). Cada PNG carga solo si se usa y lo no referenciado sale del APK. Ahorro 500 a 700 MB. Riesgo bajo/medio: más draw calls; revisar las pruebas de atlas y los personajes en el ejecutable. Igual con muebles (~120).
2. No cargar los 42 personajes: elegir primero los ids (índice JSON) y cargar solo los que van a aparecer (menú, peatones, tienda, clientes, ayudante). Ahorro 300 a 400 MB. Riesgo medio.
3. Al cambiar de escena, vaciar las cachés y llamar `UnloadUnusedAssets`; `Cargadas` y la música VS al salir de la pelea. Riesgo bajo.
4. isReadable=0 en Pelea (361), Interiores (116), Generated (117), Art/Characters (52) y Exterior (15). No vi `GetPixels` de juego (solo `QaTransporte`). Riesgo: probar `Sprite.Create` con malla Tight y revisar si `PixelArtAssetPostprocessor` lo vuelve a activar. Requiere permiso para tocar .meta existentes.
5. Música VS en CompressedInMemory o Streaming (~90 MB). También requiere .meta.
6. Utensilios: cargar solo el pedido. Bajar los de 1254 px cambia arte, preguntar al dueño.

Metas: menú < 500 MB pide como mínimo los pasos 1 y 2; restaurante < 900 MB, los pasos 1 a 4. No está garantizado sin medir. Nada de esto comprime texturas.
