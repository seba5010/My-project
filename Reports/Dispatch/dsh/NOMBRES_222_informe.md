# NOMBRES_222 — Informe de reemplazo de marcas y comercios reales por nombres inventados

Fecha: 2026-12-26
Alcance: textos visibles al jugador en `Assets/_Projet/Resources` y literales de `Assets/_Projet/Scripts` (sin tocar archivos prohibidos, escenas, imágenes ni `Resources/NarrativeV8`).

## Resumen corto

- Se reemplazaron los 30 POIs privados de `city_map.json` (`VIC-010`..`VIC-029`, `VIC-035`..`VIC-039`, `VIC-041`..`VIC-045`) por nombres inventados criollos, conservando `id`, `category`, coordenadas, calles y el tipo de local; se quitaron direcciones y calles reales de esos `name`.
- Se reemplazó `Hotel Terral` / `Terral Hotel & Spa` por `Hotel Viento Tibio` en los 5 archivos indicados (`amelia.asset`, `dialogue_mod_amelia.asset`, `story_13_amelia.asset`, `MerchantCharacterSOGenerator.cs`, `StoryQuestGenerator.cs`), sin cambiar `questID`, nombres de archivo, `m_Name` ni el nombre de la persona (Amelia).
- No se encontró ninguna otra marca real clara en textos visibles de `Resources` (revisado todo lo permitido, sin `NarrativeV8`) ni en literales visibles de `Scripts` (revisado runtime y generadores; `Managers`, `Network` y `UI/Multiplayer` solo se leyeron para búsqueda y no se tocaron).
- Formato preservado: escapes YAML `\xF3`/`\xE9`, comillas, sangría, CRLF en `city_map.json`, UTF-8 sin BOM. No se ejecutó Unity, scripts ni git.
- No se hallaron pruebas que comparen los textos visibles cambiados; las referencias restantes a `Hotel_Terral_and_Spa` / `La_Bilbaina` son nombres de GameObjects, rutas de sprites o comentarios y quedaron intactas.

## Tabla 1 — Cambios realizados (archivo / antes / después)

| Archivo | Antes | Después |
| --- | --- | --- |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-010`) | `Heladería La Bilbaína Gabriela Mistral 383` | `Heladería El Frío Pulento` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-011`) | `Restaurante Halley Gabriela Mistral 404` | `Restaurante La Cuchara Dichosa` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-012`) | `Café Zamora Gabriela Mistral, frente a la plaza` | `Café La Once Conversada` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-013`) | `Club Social de Elqui Gabriela Mistral` | `Club Social La Sobremesa Larga` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-014`) | `Panadería Hornos del Valle Gabriela Mistral` | `Panadería La Hallulla Risueña` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-015`) | `Fuente de Soda El Cobre Gabriela Mistral 507` | `Fuente de Soda El Completo Alegre` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-016`) | `Restaurante Tupananchis Gabriela Mistral 529` | `Restaurante El Guiso Paisano` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-017`) | `Cafetería Antuan Gabriela Mistral` | `Cafetería La Taza Compadre` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-018`) | `Farmacias del Dr. Simi Gabriela Mistral 514` | `Farmacia El Alivio Paisano` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-019`) | `Farmacia Cruz Verde Chacabuco 302` | `Farmacia El Remedio Dichoso` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-020`) | `Supermercado Unimarc Chacabuco 302` | `Supermercado La Carretilla Llena` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-021`) | `BancoEstado Chacabuco 384` | `Banco El Bolsillo Contento` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-022`) | `Bata Arturo Prat, junto a Chacabuco` | `Zapatería El Paso Firme` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-023`) | `SuperBodega aCuenta Arturo Prat / Yungay` | `SuperBodega El Carro Repleto` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-024`) | `Terral Hotel & Spa San Martín 387` | `Hotel Viento Tibio` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-025`) | `Hotel Halley Gabriela Mistral 542` | `Hotel El Buen Dormir` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-026`) | `Solar Madariaga Hotel Gabriela Mistral 683` | `Hotel La Siesta Larga` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-027`) | `Hostel Michel Gabriela Mistral 573` | `Hostel El Ronquido Feliz` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-028`) | `Aloe Restorán Gabriela Mistral 697` | `Restorán El Yantar Dichoso` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-029`) | `Hostal Bayti Gabriela Mistral 718` | `Hostal La Cobija Calientita` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-035`) | `Óptica Valle del Elqui Gabriela Mistral` | `Óptica El Ojo Avizor` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-036`) | `Restaurante La Torre Gabriela Mistral / San Martín` | `Restaurante El Gusto Contento` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-037`) | `Antawara Hostel Freire 384` | `Hostel La Frazada Suave` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-038`) | `Antawara Bar de Pisco Gabriela Mistral / Freire` | `Bar de Pisco El Trago Conversado` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-039`) | `Hostal Donde Rita Condell 443` | `Hostal El Sueño Reparador` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-041`) | `Colegio Antonio Varas Baquedano 392` | `Colegio El Cuaderno Alegre` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-042`) | `Colegio Domingo Santa María Baquedano 493` | `Colegio El Recreo Largo` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-043`) | `Elki Magic San Martín 472` | `Tienda El Rincón Curioso` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-044`) | `Escuela de Lenguaje San Guillermo Baquedano 488` | `Escuela de Lenguaje El Cuento Claro` |
| `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (`VIC-045`) | `Carnicería Corralero Elquino Sector Freire / Sargento Aldea` | `Carnicería El Corte Generoso` |
| `Assets/_Projet/Resources/Characters/amelia.asset` (línea 97, `description`) | `Hotel Terral & Spa. Gestiona capacidad, sustituci\xF3n de ingredientes y rituales de cierre.` | `Hotel Viento Tibio & Spa. Gestiona capacidad, sustituci\xF3n de ingredientes y rituales de cierre.` |
| `Assets/_Projet/Resources/DialogueModifiers/dialogue_mod_amelia.asset` (línea 22, `pragmaticoLine`) | `Bienvenido al Terral. Cu\xE9nteme qu\xE9 necesita y lo coordinamos sin demoras, chef.` | `Bienvenido al Hotel Viento Tibio. Cu\xE9nteme qu\xE9 necesita y lo coordinamos sin demoras, chef.` |
| `Assets/_Projet/Resources/Quests/story_13_amelia.asset` (línea 16, `title`) | `Alianza con el Terral` | `Alianza con el Hotel Viento Tibio` |
| `Assets/_Projet/Resources/Quests/story_13_amelia.asset` (línea 17, `description`) | `Amelia, del Hotel Terral, busca un restaurante de confianza.` | `Amelia, del Hotel Viento Tibio, busca un restaurante de confianza.` |
| `Assets/_Projet/Resources/Quests/story_13_amelia.asset` (línea 41, `hintText`) | `Amelia, del Hotel Terral, busca un restaurante de confianza.` | `Amelia, del Hotel Viento Tibio, busca un restaurante de confianza.` |
| `Assets/_Projet/Scripts/Core/Editor/MerchantCharacterSOGenerator.cs` (línea 136) | `Hotel Terral & Spa. Gestiona capacidad, sustitución de ingredientes y rituales de cierre.` | `Hotel Viento Tibio & Spa. Gestiona capacidad, sustitución de ingredientes y rituales de cierre.` |
| `Assets/_Projet/Scripts/Core/Editor/MerchantCharacterSOGenerator.cs` (línea 145) | `Bienvenido al Terral. Cuénteme qué necesita y lo coordinamos sin demoras, chef.` | `Bienvenido al Hotel Viento Tibio. Cuénteme qué necesita y lo coordinamos sin demoras, chef.` |
| `Assets/_Projet/Scripts/Core/Editor/StoryQuestGenerator.cs` (línea 185) | `Alianza con el Terral` | `Alianza con el Hotel Viento Tibio` |
| `Assets/_Projet/Scripts/Core/Editor/StoryQuestGenerator.cs` (línea 190) | `Amelia, del Hotel Terral, busca un restaurante de confianza.` | `Amelia, del Hotel Viento Tibio, busca un restaurante de confianza.` |

Notas de la tabla 1:
- En `city_map.json` solo se modificó el campo `name` de cada POI privado; `id`, `category`, coordenadas y el resto del JSON quedaron intactos (CRLF preservado).
- Los escapes YAML (`\xF3`, `\xE9`) se conservaron tal cual en ambos `.asset`; no se cambió `questID`, `m_Name`, nombres de archivo ni el nombre propio `Amelia`.

## Tabla 2 — Dudas y textos no tocados

| Archivo / ubicación | Texto o dato | Motivo por el que no se tocó |
| --- | --- | --- |
| `Resources/Urban/Vicuna2026/city_map.json` (`VIC-001`..`VIC-009`, `VIC-030`..`VIC-034`, `VIC-040`) | Torre Bauer, Municipalidad de Vicuña, Iglesia Inmaculada Concepción, Museo de Arte Sacro, Pueblito de los Artesanos, Casa de la Cultura y Biblioteca, Teatro Municipal, Museo Gabriela Mistral, Museo Entomológico, Correos de Chile, Cuerpo de Bomberos, Terminal de Buses, Registro Civil, Plaza Población Gabriela Mistral, Liceo Carlos R. Mondaca Cortés | Lugares públicos, equipamiento, servicios o liceo público: prohibido cambiarlos por instrucción. Duda menor: `Correos de Chile` es empresa estatal de correos; se dejó por ser servicio público, avisar si se prefiere nombre inventado. |
| `Resources/Urban/Vicuna2026/city_map.json` (sección de calles/pasajes) | `Pasaje Antonio Varas`, `Joaquín Edwards Bello`, `Gabriela Mistral`, etc. | Son nombres de calles/pasajes (topónimos), no marcas; instrucción de no tocar calles. |
| `Scripts/Urban/VicunaCityWorldManager.cs` (líneas 797–801, 875, 886–887, etc.) | Comentarios y GameObjects: `Hotel_Terral_and_Spa`, `Store_Heladeria_La_Bilbaina`, `Store_Cafe_Zamora`, `Store_Farmacia_Cruz_Verde`, `Store_BancoEstado_Vicuna`, rutas `Exterior/facade_hotel_terral_left*` | Identificadores internos, nombres de GameObjects y rutas de assets: no son texto visible al jugador; prohibido tocar GameObjects/rutas. |
| `Scripts/Core/Editor/PlazaCompositionBuilder.cs`, `PlazaCompositionBuilder.VicunaCity2026.cs`, `PlazaCompositionBuilder.PlazaV3AndSectors.cs`, `PlazaCompositionBuilderEditModeTests.cs`, `PolishedWorldMultiplayerMapTests.cs`, `ScenePositioningAndTilemapRepairEditor.cs`, `RestaurantSceneSetupEditor.cs`, `DayNightLightingEditModeTests.cs`, `ServingAndFacadesV2EditModeTests.cs`, `ComprehensiveIntegrationRunner.cs` | Nombres como `Hotel_Terral_and_Spa`, `Store_Cafe_Zamora`, `Store_Heladeria_La_Bilbaina`, `Facade_HotelTerral_West`, `facade_hotel_terral_left*` y anotaciones de prueba | GameObjects, rutas de sprites, claves de mapa y aserciones de pruebas; no son textos visibles. Las pruebas de `Hotel_Terral_and_Spa` siguen siendo válidas. |
| `Scripts/ScriptableObjects/CharacterSO.cs` (línea 171) y comentarios en `PlazaCompositionBuilderEditModeTests.cs` / `VicunaCityWorldManager.cs` | `Amelia, // Hotel Terral & Spa - capacidad y cierre`, `// 7. Hotel Terral...` | Comentarios de código: prohibido tocar comentarios. |
| `Scripts/Core/Editor/PhoneAppsCaptureRunner.cs` (línea 143) | `[MenuItem("Tools/Villa del Chef/QA/Captura Telefonos TikTok")]` | Etiqueta de menú del Editor de Unity, no texto visible al jugador; se anota `TikTok` como duda y no se tocó. |
| `Scripts/UI/Phone/SpotifyRemoteBridge.cs` y `Scripts/Phone/DeviceNowPlayingService.cs` | `Spotify en segundo plano`, `villadelchef://spotify-callback`, `com.spotify.music`, `https://itunes.apple.com/search...` | Código interno (puente Spotify desactivado según R29) y API de iTunes usada por Radio Elqui; no son textos visibles a reemplazar y la instrucción protege los servicios de música/API. |
| `Scripts/Core/Editor/LegalManifestAndAttributionEditModeTests.cs` (líneas 53–54) | `Facebook.Unity.FB.Init`, `GoogleAnalyticsV4` | Referencias de prueba/manifiesto de build, no texto visible del juego; no se tocaron. |
| `Scripts/UI/Multiplayer/VsPresentacion.cs`, `MultiplayerLobbyUI.cs`, `Junta3UI.Combate.cs` | Variables/objetos `Halo`, `Escudo` | Falsos positivos (términos de combate/interfaz, no marcas); además `Scripts/UI/Multiplayer` está prohibido de tocar. |
| `Scripts/UI/PhoneUIController.cs` (línea 2485) y `Scripts/Core/Editor/DropFolderImporter.cs` (línea 94) | `apple` en ids de ingrediente (`ing_apple`) / palabras clave de nombres de archivo de frutas | Falso positivo: se refiere a manzana, no a la marca Apple. |
| `Scripts/UI/PhoneUIController.MusicUnified.cs`, `LocalMusicImportService.cs` | `Android` (mensajes de permiso/selector) | Nombre del sistema operativo en mensajes internos de permisos, no marca comercial a inventar; no se tocó. |
| `Scripts/Restaurant/RestaurantIdentityEvaluator.cs` (línea 449) | `Restaurante del Buen Comer` | Nombre genérico inventado, sin marca real. |
| `Scripts/Narrative/VillageMessageService.cs` (línea 794) | `Amelia (Panadería Mistral)`, `Bruno (Proveedor Elqui)`, `Marina (Pescadería Costa)` | Nombres inventados de comercios de los personajes / referencias a Mistral y Elqui (topónimos). Duda menor: `Panadería Mistral` podría coincidir con algún comercio local real; no es marca conocida, no se cambió. |
| `Scripts/Core/RestaurantBootstrap.cs` (líneas 2280–2282 y similares), `Scripts/Core/Editor/ShopDoorSetupEditor.cs`, `ShopInteriorBakeEditor.cs`, `RestaurantSceneSetupEditor.cs`, `AssetDatabasePopulator.cs` | `Tienda_Carniceria_Bruno` / `Carnicería de Bruno`, `Panadería de Tomás`, `Carnicería Criolla de Bruno`, `Proveedor Elqui`, etc. | Comercios inventados asociados a personajes del juego (Bruno, Tomás, Elena, etc.); no son marcas reales. |
| `Resources/NarrativeV8` (no leído) | Posibles textos narrativos | Prohibido leer/tocar por instrucción. Se revisó el resto de `Resources` (incluido `Resources/Narrative` sin `NarrativeV8`) sin hallar otras marcas reales. |
| Escenas `.unity`, sprites `.png` y dibujos de fachadas | Posibles textos TMP horneados en escena o letreros dibujados en pixel art (p. ej. fachadas de tiendas/hotel) | Prohibido abrir `.unity`, `.png` y `.meta`; no se pudo inspeccionar su contenido. Si existiera algún nombre real solo en escena o dibujo, no es detectable por código: se recomienda revisión visual autorizada. |
| `Resources/Quests`, `Resources/Narrative` (sin V8), `Resources/Vendors`, `Resources/DialogueModifiers`, `Resources/Customers`, `Resources/Ingredients`, `Resources/Recipes`, etc. | Sin coincidencias de marcas reales distintas de las ya cambiadas | Revisados con barrido de marcas de bebidas, alimentos, retail, ropa, telefonía, bancos, farmacias, tecnología, redes sociales, videojuegos, hoteles y restaurantes; solo aparecieron falsos positivos genéricos (p. ej. "cristal" = vidrio, "hot dogs" como preparación, nombres de personajes "Mario"/"Camilo"). |
| `Resources/Fonts/Caveat-OFL.txt` | Licencia de fuente | Licencia de tipografía, no texto visible de juego. |

## Verificaciones finales

- `city_map.json` conserva los 45 POIs `VIC-001`..`VIC-045`; solo cambiaron los `name` privados listados en la tabla 1.
- Búsqueda posterior de nombres viejos (`Bilbaína`, `Halley`, `Zamora`, `Dr. Simi`, `Cruz Verde`, `Unimarc`, `BancoEstado`, `aCuenta`, `Terral`, `Madariaga`, `Bayti`, `Antawara`, `Donde Rita`, `Elki`, `Corralero`, etc.) en `Resources`: sin coincidencias en textos visibles; en `Scripts` solo quedan referencias internas (GameObjects, rutas, pruebas y comentarios) documentadas en la tabla 2.
- `Hotel Terral` ya no aparece como texto visible en ningún archivo de `Resources` revisado; las únicas apariciones restantes de `Terral` en `Scripts` son identificadores, rutas, pruebas o comentarios.
- Sin ediciones en archivos prohibidos (`QuestSO.cs`, `SaveData.cs`, `SaveManager.cs`, `Scripts/UI/Multiplayer`, `Scripts/Network`, `Scripts/Managers`, `NarrativeV8`, `_Drop`, respaldos, `Library`). No se ejecutó git, Unity ni scripts.
