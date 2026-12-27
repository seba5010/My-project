# Marcas y textos reales — Revisión L4_12 (MARCAS_TEXTO_249)

Fecha: 27-12-2026
Modo: solo lectura del juego. No se ejecutó Unity, git ni comandos de consola. Lo único que se escribió fue este informe.

## Resumen

- En los textos visibles al jugador todavía quedan **18 nombres reales** en `Assets/_Projet/Resources/Urban/Vicuna2026/city_map.json` (se ven en la app **Mapa** del teléfono: pines, búsqueda, ficha y directorio).
- De esos 18, **17 ya tienen nombre propuesto por el dueño** (pendiente de visto bueno) y **1 no tiene propuesta**: `Liceo Carlos R. Mondaca Cortés` (liceo público; se puede mantener o inventar uno).
- El nombre **Terral** también sigue en 4 archivos de texto de `Resources` (personaje Amelia, diálogo, misión) y en 6 imágenes de fachada (`facade_hotel_terral_left*.png`).
- Existen 8 imágenes de fachada con el nombre **Cruz Verde** (`facade_comercio_vicuna_right_cruz_verde*.png`); el código nuevo de la tienda usa una farmacia genérica (`facade_farmacia_vicuna.png`) y el mapa ya la llama **Farmacia La Cataplasma**, así que esas variantes podrían estar sin uso (no se abrió la escena ni el PNG para confirmarlo).
- Existen 2 iconos con marcas reales (`icon_spotify.png`, `icon_youtube.png`): se cargan en `PhoneUIController.cs` pero **nunca se muestran**; la única app de música visible es **Radio Elqui**.
- Ninguno de los nombres propuestos por el dueño aparece todavía en los archivos revisados.
- No se encontraron otras marcas reales visibles ni personas famosas en los textos revisados de `Resources` ni en los literales visibles de `Scripts`.

## Tabla principal de hallazgos

| Archivo y línea | Texto exacto | ¿Se ve en el juego? (sí/no y dónde) | Dueño real de la marca | Riesgo | Reemplazo propuesto |
| --- | --- | --- | --- | --- | --- |
| `Resources/Urban/Vicuna2026/city_map.json:225` | `Terral Hotel & Spa San Martín 387` | Sí. App Mapa del teléfono (pin, búsqueda, ficha y directorio). | Hotel Terral & Spa (hotel privado real de Vicuña). | Medio | `Hotel Viento Tibio` (propuesta pendiente de visto bueno) |
| `Resources/Urban/Vicuna2026/city_map.json:234` | `Hotel Halley Gabriela Mistral 542` | Sí. App Mapa del teléfono. | Hotel Halley (hotel privado real de Vicuña). | Medio | `Hotel La Siesta Larga` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:243` | `Solar Madariaga Hotel Gabriela Mistral 683` | Sí. App Mapa del teléfono. | Hotel Solar Madariaga (hotel privado real de Vicuña). | Medio | `Hotel Casona del Damasco` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:252` | `Hostel Michel Gabriela Mistral 573` | Sí. App Mapa del teléfono. | Hostel Michel (hostal privado real de Vicuña). | Medio | `Hostal El Cachurero` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:261` | `Aloe Restorán Gabriela Mistral 697` | Sí. App Mapa del teléfono. | Aloe Restorán (restaurante privado real de Vicuña). | Medio | `Restoran Cuchara de Palo` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:270` | `Hostal Bayti Gabriela Mistral 718` | Sí. App Mapa del teléfono. | Hostal Bayti (hostal privado real de Vicuña). | Medio | `Hostal Sabana Corta` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:279` | `Correos de Chile Gabriela Mistral 270` | Sí. App Mapa del teléfono. | Correos de Chile (CorreosChile, empresa estatal chilena). | Alto | `Correo del Pueblo` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:324` | `Óptica Valle del Elqui Gabriela Mistral` | Sí. App Mapa del teléfono. | Óptica Valle del Elqui (comercio privado real de Vicuña). | Medio | `Optica Ojo al Charqui` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:333` | `Restaurante La Torre Gabriela Mistral / San Martín` | Sí. App Mapa del teléfono. | Restaurante La Torre (restaurante privado real de Vicuña). | Medio | `Restaurante El Reloj Atrasado` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:342` | `Antawara Hostel Freire 384` | Sí. App Mapa del teléfono. | Antawara Hostel (hostal privado real de Vicuña). | Medio | `Hostal Cielo Raso` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:351` | `Antawara Bar de Pisco Gabriela Mistral / Freire` | Sí. App Mapa del teléfono. | Antawara Bar de Pisco (bar privado real de Vicuña). | Medio | `Bar El Guatero` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:360` | `Hostal Donde Rita Condell 443` | Sí. App Mapa del teléfono. | Hostal Donde Rita (hostal privado real de Vicuña). | Medio | `Hostal La Nana` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:369` | `Liceo Carlos R. Mondaca Cortés Gabriela Mistral 617` | Sí. App Mapa del teléfono. | Liceo público de Vicuña (sostenedor municipal; nombre en homenaje a Carlos R. Mondaca Cortés). | Bajo | Sin propuesta en la lista; por ser liceo público se puede mantener. Si se quiere inventar: `Liceo El Despertar Elquino` (propuesta nueva) |
| `Resources/Urban/Vicuna2026/city_map.json:378` | `Colegio Antonio Varas Baquedano 392` | Sí. App Mapa del teléfono. | Colegio Antonio Varas (colegio real de Vicuña; nombre del político Antonio Varas). | Medio | `Colegio Los Aplicados` (pendiente; asignación por orden, se puede intercambiar con el siguiente) |
| `Resources/Urban/Vicuna2026/city_map.json:387` | `Colegio Domingo Santa María Baquedano 493` | Sí. App Mapa del teléfono. | Colegio Domingo Santa María (colegio real de Vicuña; nombre del presidente Domingo Santa María). | Medio | `Colegio El Recreo` (pendiente; asignación por orden, se puede intercambiar con el anterior) |
| `Resources/Urban/Vicuna2026/city_map.json:396` | `Elki Magic San Martín 472` | Sí. App Mapa del teléfono. | Elki Magic (tienda privada real de Vicuña). | Medio | `Tienda El Cachivache` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:405` | `Escuela de Lenguaje San Guillermo Baquedano 488` | Sí. App Mapa del teléfono. | Escuela de Lenguaje San Guillermo (escuela real de Vicuña). | Medio | `Escuela El Trabalenguas` (pendiente) |
| `Resources/Urban/Vicuna2026/city_map.json:414` | `Carnicería Corralero Elquino Sector Freire / Sargento Aldea` | Sí. App Mapa del teléfono. | Carnicería Corralero Elquino (carnicería privada real de Vicuña). | Medio | `Carnicería El Huachalomo` (pendiente) |
| `Resources/Characters/amelia.asset:97` | `Hotel Terral & Spa. Gestiona capacidad, sustitución de ingredientes y rituales de cierre.` (en el archivo los acentos están como `\xF3`) | Sí. Descripción/lore de Amelia; `PrologueController.cs:1091` muestra `CharacterSO.description`. | Hotel Terral & Spa (hotel privado real de Vicuña). | Medio | Cambiar `Terral` por `Viento Tibio` → `Hotel Viento Tibio & Spa...` (pendiente) |
| `Resources/DialogueModifiers/dialogue_mod_amelia.asset:22` | `Bienvenido al Terral. Cuénteme qué necesita y lo coordinamos sin demoras, chef.` (guardado con `\xE9`) | Sí. Línea de diálogo de Amelia. | Hotel Terral & Spa (hotel privado real de Vicuña). | Medio | `Bienvenido al Hotel Viento Tibio...` (pendiente) |
| `Resources/Quests/story_13_amelia.asset:16` | `Alianza con el Terral` | Sí. Título de misión. | Hotel Terral & Spa (hotel privado real de Vicuña). | Medio | `Alianza con el Hotel Viento Tibio` (pendiente) |
| `Resources/Quests/story_13_amelia.asset:17` | `Amelia, del Hotel Terral, busca un restaurante de confianza.` | Sí. Descripción de misión. | Hotel Terral & Spa (hotel privado real de Vicuña). | Medio | `Amelia, del Hotel Viento Tibio, busca un restaurante de confianza.` (pendiente) |
| `Resources/Quests/story_13_amelia.asset:41` | `Amelia, del Hotel Terral, busca un restaurante de confianza.` | Sí. Texto de ayuda de misión. | Hotel Terral & Spa (hotel privado real de Vicuña). | Medio | Igual que la línea 17, con `Hotel Viento Tibio` (pendiente) |
| `Resources/Exterior/facade_hotel_terral_left.png` y sus 5 variantes `_dawn`, `_sunset`, `_night`, `_night_lit`, `_night_unlit` | Nombre de archivo con `terral`; el sprite base se carga en `VicunaCityWorldManager.cs:798` | Sí: el edificio del hotel se dibuja en la ciudad con `facade_hotel_terral_left` (`VicunaCityWorldManager.cs:797-811`). No se abrió el PNG, así que no se confirmó si el letrero dibujado dice "Terral". | Hotel Terral & Spa (hotel privado real de Vicuña). | Medio | Renombrar a `facade_hotel_viento_tibio_left*.png` y, si el dibujo trae el letrero, redibujarlo como `Hotel Viento Tibio` (pendiente) |
| `Resources/Exterior/facade_comercio_vicuna_right_cruz_verde.png` y sus 7 variantes `_closed`, `_closed_lit`, `_dawn`, `_sunset`, `_night`, `_night_lit`, `_night_unlit` | Nombre de archivo con `cruz_verde` | No confirmado. El constructor nuevo de la tienda VIC-019 (`PlazaCompositionBuilder.VicunaCity2026.cs:2156`) usa primero `facade_farmacia_vicuna.png` (Farmacia La Cataplasma) y deja `cruz_verde` como respaldo. El script de editor `ScenePositioningAndTilemapRepairEditor.cs:641-675` asigna estas variantes a `Store_Farmacia_Cruz_Verde` y la prueba `ServingAndFacadesV2EditModeTests.cs:389-397` exige que existan. No se abrió la escena ni el PNG. | Cruz Verde S.A. (cadena chilena de farmacias). | Medio (alto si la fachada se muestra en escena) | Usar solo `facade_farmacia_vicuna` (Farmacia La Cataplasma) y renombrar/retirar las variantes `cruz_verde`; si se conservan, redibujarlas sin el logo real. Propuesta de nombre: `facade_farmacia_cataplasma*` |
| `Resources/UI/Phone/icon_spotify.png` | Nombre de archivo con `spotify`; se carga en `PhoneUIController.cs:440` | No. El campo `spotifyLogo` solo se declara (línea 149) y se carga (línea 440), pero nunca se asigna a ningún objeto visible. | Spotify AB / Spotify Technology S.A. | Bajo | Eliminar el icono o reemplazarlo por un icono propio de Radio Elqui (p. ej. `icon_radio_elqui.png`) |
| `Resources/UI/Phone/icon_youtube.png` | Nombre de archivo con `youtube`; se carga en `PhoneUIController.cs:441` | No. El campo `youtubeLogo` solo se declara (línea 150) y se carga (línea 441), pero nunca se muestra. | Google LLC / YouTube (Alphabet Inc.) | Bajo | Eliminar el icono o reemplazarlo por un icono propio de Radio Elqui |

## Nombres con propuesta pendiente de visto bueno: dónde aparecen hoy los nombres reales

Ninguno de los nombres propuestos aparece todavía en los archivos revisados. Estos son los nombres reales que siguen presentes y su ubicación exacta:

| Propuesta pendiente | Nombre real actual | Dónde aparece hoy |
| --- | --- | --- |
| Hotel Viento Tibio | Terral Hotel & Spa / Terral | `city_map.json:225`; `Resources/Characters/amelia.asset:97`; `Resources/DialogueModifiers/dialogue_mod_amelia.asset:22`; `Resources/Quests/story_13_amelia.asset:16,17,41`; `Resources/Exterior/facade_hotel_terral_left*.png` (6 archivos) |
| Hotel La Siesta Larga | Hotel Halley | `city_map.json:234` |
| Hotel Casona del Damasco | Solar Madariaga Hotel | `city_map.json:243` |
| Hostal El Cachurero | Hostel Michel | `city_map.json:252` |
| Restoran Cuchara de Palo | Aloe Restorán | `city_map.json:261` |
| Hostal Sabana Corta | Hostal Bayti | `city_map.json:270` |
| Correo del Pueblo | Correos de Chile | `city_map.json:279` |
| Optica Ojo al Charqui | Óptica Valle del Elqui | `city_map.json:324` |
| Restaurante El Reloj Atrasado | Restaurante La Torre | `city_map.json:333` |
| Hostal Cielo Raso | Antawara Hostel | `city_map.json:342` |
| Bar El Guatero | Antawara Bar de Pisco | `city_map.json:351` |
| Hostal La Nana | Hostal Donde Rita | `city_map.json:360` |
| Colegio Los Aplicados | Colegio Antonio Varas | `city_map.json:378` |
| Colegio El Recreo | Colegio Domingo Santa María | `city_map.json:387` |
| Tienda El Cachivache | Elki Magic | `city_map.json:396` |
| Escuela El Trabalenguas | Escuela de Lenguaje San Guillermo | `city_map.json:405` |
| Carnicería El Huachalomo | Carnicería Corralero Elquino | `city_map.json:414` |

Nota: `Liceo Carlos R. Mondaca Cortés` (`city_map.json:369`) no tiene propuesta en la lista del dueño. Es un liceo público; se anota por separado.

## Referencias internas, textos no visibles y falsos positivos descartados

- `Scripts/Urban/VicunaCityWorldManager.cs:797-801,865,871,886-887`: comentarios, rutas de sprites y nombres de GameObjects (`Hotel_Terral_and_Spa`, `Store_Heladeria_La_Bilbaina`, `Store_Farmacia_Cruz_Verde`). No son texto visible para el jugador y no se proponen cambios de código aquí.
- `Scripts/ScriptableObjects/CharacterSO.cs:171`: comentario `Hotel Terral & Spa`; no visible.
- `Scripts/UI/PhoneUIController.cs:149-150,187,440-441`: campos e iconos de Spotify/YouTube cargados pero no mostrados; el comentario de línea 33 menciona que las pestañas antiguas quedaron desactivadas. `PhoneUIController.cs.radioelqui.bak` conserva textos antiguos de Spotify/YouTube Music, pero es un respaldo `.bak` no compilado y no se ve en el juego.
- `Scripts/Phone/SpotifyRemoteBridge.cs`: cadenas internas (`Spotify en segundo plano`, `spotify:`, etc.); el archivo está desactivado y el dueño indicó expresamente no tocarlo. No es texto visible.
- `Scripts/Narrative/CustomRadioManager.cs:725`: dice `la torre Bauer` (monumento público, no el restaurante La Torre); falso positivo.
- `Resources/Furniture/wall_kitchen_partition.asset:16,32`: `Subway Tile` / `azulejos subway` es un tipo genérico de azulejo, no la cadena de sándwiches Subway.
- `Resources/Characters/mario.asset`, `Resources/Characters/character_index.json:193-194`, `Resources/NarrativeV8/Profiles/mario.json`: `Mario` es el nombre de un personaje creado por el dueño; no es el personaje de Nintendo. No se cambia.
- `Resources/Ingredients/ing_vienesa.asset:17`, `Resources/Recipes/rec_curanto_en_olla.asset:39`, `Resources/Recipes/prep_asar_ing_vienesa.asset:38`: `ahumada` es adjetivo (comida ahumada), no Farmacia Ahumada.
- `Resources/Recipes/rec_barros_luco.asset:16`, `Resources/Recipes/rec_barros_jarpa.asset:16`, `Resources/Narrative/historias_40_datos.json:404,499`: `Barros Luco` y `Barros Jarpa` son sándwiches típicos chilenos, no marcas.
- `Resources/CampaignContracts/Default.asset:126`: `Valle del Elqui` es topónimo permitido.
- `Resources/UI/Phone/...` y `Resources/Decorations/...`: `feria_cobre*.png` se refiere al cobre (material) y `cruz_grande*.png` a una cruz religiosa; no son las marcas El Cobre ni Cruz Verde.
- `Resources/Urban/Vicuna2026/city_map.json`: calles y lugares públicos (Torre Bauer, Municipalidad, Iglesia, Museos, Teatro, Bomberos, Terminal de Buses, Registro Civil, Plaza Población, etc.) se dejaron como están por instrucción. Los nombres inventados ya presentes (Doña Escarcha, La Olla Pelá, La Once, Los Compadres, La Marraqueta Porfiada, El Chuchoca, La Chancha Dorada, Tacita de Greda, Don Alivio, La Cataplasma, El Carrito Cojo, Banco Patito, El Callo, La Yapa, Tienda Escondida del Café, Hostal Aspahay) están permitidos.
- No se encontraron nombres de personas famosas reales (cantantes, deportistas, políticos, actores, etc.) en los textos visibles revisados.

## Archivos revisados y archivos que no se pudieron revisar

### Revisados

- **Archivos de texto leídos completos (sin errores): 1164**
  - `Assets/_Projet/Resources`: **703** archivos permitidos = 676 `.asset` + 27 `.json` (23 `NarrativeV8/Profiles/*.json`, `character_index.json`, `historias_40_datos.json`, `city_map.json`, `banco_patito.json`).
  - `Assets/_Projet/Scripts`: **461** archivos `.cs` fuera de carpetas `Editor/`.
- **Nombres de archivos de medios revisados (sin abrir su contenido): 1366**
  - `Resources`: 1306 `.png`, 32 `.wav` (20 en Resources + 12 en `Audio`), 27 `.ogg`, 1 `.mp4`.
  - `Assets/_Projet/Audio`: 12 `.wav` (incluidos en el total de 32).
- Total de archivos considerados entre texto y nombres de medios: **2530**.

### No revisados o fuera de alcance

- **23 archivos** `Resources/NarrativeV8/FullProfiles/*.json`: carpeta privada prohibida; no se abrieron.
- **561 archivos `.cs`** dentro de carpetas `Editor/` en `Scripts`: fuera del alcance pedido (solo se consultaron fragmentos de 3 de ellos para confirmar el uso de fachadas; no se hizo barrido de marcas).
- **3280 archivos `.meta`** (2184 en Resources, 14 en Audio, 1082 en Scripts): prohibido tocarlos; no se leyeron.
- **Escenas `.unity`**: prohibido abrirlas; no se revisó su contenido ni textos horneados en escena.
- **Contenido de imágenes `.png`**: solo se revisaron nombres de archivo, no se abrieron los dibujos; no se pudo confirmar si alguna fachada tiene letras dibujadas con marcas reales.
- **Contenido de audio y video**: no se escucharon los `.wav`/`.ogg` ni se vio `Resources/Video/apertura_juego.mp4`; solo se revisaron sus nombres.
- **Otros archivos fuera del alcance**: en Resources, 3 `.ttf`, 1 `.txt`, 1 `.md` y 1 `.shader`; en Scripts, 6 `.py`, 3 `.bak`, 1 `.ps1`, 4 `.pyc` y 1 `.txt`.
- **Carpetas privadas y respaldos**: `_Drop_Archive`, `Respaldo_PC_*`, `Respaldo_Escenas`, chats y partidas guardadas no se abrieron.
- **Otras carpetas del proyecto** (`Art/`, `Documentation/`, `Reports/`): no forman parte del barrido; solo se consultó `Reports/Dispatch/dsh/NOMBRES_222_informe.md` como antecedente.
