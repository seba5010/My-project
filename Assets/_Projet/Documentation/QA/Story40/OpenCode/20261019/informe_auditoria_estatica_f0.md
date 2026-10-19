# Informe de auditoria estatica F0 - Paquete "40 Historias y Recetas"

- Proyecto: Villa del Chef (`D:\escritorio\My project`)
- Fecha (UTC): 2026-10-19T07:01:08Z
- Baseline: `91d471121462fa263889e31c4a6cc24ad090fa3b` (`repo_main_sha` del paquete y `github_baseline_sha` del
  manifiesto; el repo avanzo a `73947249...` durante la auditoria, ver seccion 2)
- Alcance: **estatico, sin abrir Unity**; solo lectura del producto y del paquete en `_Drop`
- Ejecutor: subagente S2 OpenCode (delegacion interina); salida en esta carpeta QA
- Entregables hermanos: `resultado.json` (maquina) + este informe + sus `.meta`

## 1. Metodo

1. Validacion estricta del JSON del paquete con parser Python (deteccion de claves duplicadas) y contraste con
   `ConvertFrom-Json` (PowerShell 5.1, `schema_version`, `repo_main_sha`, `stories`=40 y campos requeridos).
2. Cruce de los 40 `recipe_id` contra `Assets/_Projet/Resources/Recipes/**` (busqueda recursiva) y contra el inventario
   de la auditoria previa (`inventario_recetas.json`, 108 recetas) usado como fuente primaria de campos del SO.
3. Muestra directa en YAML de 6 `.asset` (primero, ultimo, `rec_asado_parrillero`, `rec_completo_italiano`,
   `rec_empanada_pino`, `rec_empanada_queso`): `cookTimeSeconds`, `sellPrice`, `unlockLevel`, `requiredStation`.
4. F0-05 adicional: verificacion byte a byte de `outputIngredient` en los 40 `.asset` (0 con referencia no nula).
5. Arte sin Unity: tamano de PNG leido de la cabecera IHDR; existencia en disco de `finishedDishSprite`, `icon` y
   `dish_art_path` de los 40; comparacion SHA-256 entre variantes `_dish` y las del SO.
6. GUID: escaneo completo de `Assets/**/*.meta` (10723 metas) y resolucion de cada GUID de `rec_asado_parrillero.asset`
   (sprites/icon/sprite de fase/script/ingredientes) a archivo `.meta` real; control de duplicados.
7. Ingredientes: escaneo de los 130 `.asset` de `Resources/Ingredients` (campo `ingredientID`) y cruce con las 141
   referencias de los 40 episodios; conteo de `needs_guid_review`.
8. Consistencia manifiesto/CSV/JSON campo a campo (40/40/40); modulo C#: presencia, `ResourcePath`, caracter aditivo
   (sin `SaveData`, sin temporizadores) y comparacion SHA-256 staging vs copia ya importada en `Assets/_Projet`.

No se ejecuto ningun script del paquete ni de la auditoria previa; no se modifico nada del producto.
Las escrituras se limitaron a esta carpeta de entrega (2 archivos + 2 metas).

## 2. Nota de concurrencia (importacion en curso de otro subagente)

- Al abrir esta auditoria, `Assets/_Projet/Resources/Narrative/` NO existia.
- Durante la auditoria, otro subagente importo el modulo a `Assets/_Projet` y minutos despues la direccion lo commiteo
  junto al paquete `_Drop` en `739472496331be6a42044ddc3294b0fa9d6134ae` ("feat: add 40 stories narrative content,
  character assets, and recipe catalog validator"), con el repo ya por delante del baseline `91d471...` de esta auditoria.
- Comprobacion S2: los 4 archivos importados (3 `.cs` + JSON, mas metas) son **byte-identicos** al staging del paquete
  (SHA-256 iguales); coincide con `hashes_importacion_story40.csv` de S1 en esta misma carpeta.
- El subagente S1 ya reporto compilacion estatica `dotnet build` (Assembly-CSharp y Assembly-CSharp-Editor, 0 errores,
  0 advertencias) en `build_runtime.txt` / `build_editor.txt`; eso no sustituye la validacion en Unity
  (Test Runner / consola / Play Mode).
- Fuente de contenido usada por esta auditoria: el staging del paquete en `_Drop` (autoridad), con las mismas huellas que
  la copia importada. No se interfiere con esa importacion ni con los archivos de S1.

## 3. Fuentes y huellas

| Fuente | SHA-256 |
| --- | --- |
| `historias_40_datos.json` (staging) | `8e23f53e57e5032ae667b0e0cc0aefe1306f0c7a77e3ce8d6fae31519a3f0c8c` |
| `IMPORTAR_EN_UNITY/.../historias_40_datos.json` | `8e23f53e57e5032ae667b0e0cc0aefe1306f0c7a77e3ce8d6fae31519a3f0c8c` (identico) |
| `Assets/_Projet/Resources/Narrative/historias_40_datos.json` | `8e23f53e57e5032ae667b0e0cc0aefe1306f0c7a77e3ce8d6fae31519a3f0c8c` (identico) |
| `MANIFIESTO_ASSETS_RECETAS_40.json` | `ead80ffb699f6e9aa274e4864ec95f4fb16743262f83fe088cba120b327b2652` |
| `TRAZABILIDAD_40_HISTORIAS.csv` | `9bbcc17243e833fab425c9a6dc36d10381359e2edc30fb35a90bb8b198dd3f8a` |

## 4. Resultados por check

| Check | Nombre | Estado |
| --- | --- | --- |
| F0-01 | JSON valido y compatible (esquema, SHA, 40 historias, campos requeridos) | **PASS** |
| F0-02 | IDs unicos y formato (40 story_id vdc_story_###, 40 recipe_id, sin reuso de quest_) | **PASS** |
| F0-03 | 40 recetas existen como RecipeSO en Resources/Recipes | **PASS** |
| F0-04 | Coherencia de campos por episodio vs RecipeSO real (nivel/tiempo/precio/estacion) | **PASS** |
| F0-05 | Todas son platos finales (outputIngredient == null) | **PASS** |
| F0-06 | Arte: sprite del SO y dish_art_path existentes; 64x64 | **WARN** |
| F0-07 | Caso rec_asado_parrillero: GUID de sprite/icon resueltos contra .meta | **PASS** |
| F0-08 | Ingredientes de los 40 episodios existen en el catalogo real | **WARN** |
| F0-09 | Consistencia manifiesto / CSV / JSON | **PASS** |
| F0-10 | Modulo C# y JSON presentes y coherentes (aditivo, ResourcePath) | **PASS** |

### F0-01 PASS - JSON valido y compatible
JSON valido (parser estricto Python + ConvertFrom-Json de PowerShell 5.1; sin claves duplicadas). schema_version='1.0' (string en JSON), repo_main_sha=91d471121462fa263889e31c4a6cc24ad090fa3b (== baseline de mision y == github_baseline_sha del manifiesto; HEAD avanzo a 73947249 durante la auditoria, ver nota_concurrencia). stories=40; chapter_index 1..40; actos I..VIII (5 por acto). 0/40 campos requeridos vacios (story_id, title, recipe.recipe_id, narrative.dialogue_order, narrative.dialogue_success). Observacion para turno Unity: 'schema_version' es string JSON y el DTO C# StoryRecipePack40.schema_version es int; confirmar tolerancia de JsonUtility (TryLoad lanzaria carga fallida si JsonUtility no lo acepta).

### F0-02 PASS - IDs unicos y formato
40/40 story_id unicos con formato ^vdc_story_\d{3}$ (0 invalidos); 40/40 recipe_id unicos; 0 solape con los 32 questID reales de Assets/_Projet/Resources/Quests (incluye quest_amelia_01..03, quest_bruno_01..03); ningun ID del paquete usa patron 'quest_'. Grep 'vdc_story_' en Assets/_Projet: al abrir la auditoria NO existia; durante la auditoria otro subagente importo Resources/Narrative/historias_40_datos.json (SHA identico al staging) y es la unica ocurrencia actual (40). No habia IDs vdc_story_ previos en el producto.

### F0-03 PASS - 40 recetas existen como RecipeSO
40/40 recetas existen como RecipeSO .asset en Assets/_Projet/Resources/Recipes (busqueda recursiva; 0 faltantes). Cruce positivo con inventario_recetas.json (108 recetas) y con el disco.

### F0-04 PASS - Coherencia de campos vs RecipeSO real
0 discrepancias en unlock_level / base_cook_seconds / sell_price_in_game / required_station para 40/40 contra inventario_recetas.json (fuente primaria). Muestra directa en YAML de 6 .asset (rec_ensalada_chilena, rec_lemon_pie, rec_asado_parrillero, rec_completo_italiano, rec_empanada_pino, rec_empanada_queso): cookTimeSeconds, sellPrice, unlockLevel y requiredStation coinciden 100% con inventario y con el JSON de historias.

### F0-05 PASS - Todas son platos finales
40/40 son platos finales: inventario con outputFid=0 y outputID=null en los 40; los 40 .asset no contienen la linea 'outputIngredient' (ausente = null en YAML; verificado byte a byte en los 40 archivos). 0 recetas prep_ entre las 40.

### F0-06 WARN - Arte de los 40
0/40 sin sprite: finishedDishSprite e icon resuelven a PNG existentes en 40/40. 1/40 no-64x64 (WARN): vdc_story_030 rec_leche_asada usa rec_leche_asada.png de 32x32 en icon y finishedDishSprite, aunque existe la version 64x64 rec_leche_asada_dish.png (la del manifiesto/CSV) sin referenciar. dish_art_path del JSON/manifiesto: 40/40 existen y son 64x64. Contexto: rec_leche_asada estaba en los 14 no-64x64 globales de la auditoria previa; los otros 13 no estan entre estas 40. Nota informativa: en 30/40 pares el PNG del SO (sin sufijo _dish) y el del manifiesto (_dish) son archivos distintos; en 26 de esos 30 pares el contenido es identico por SHA-256 y en 4 difiere (rec_completo_italiano, rec_mote_huesillos, rec_leche_asada, rec_ramen); ambos archivos existen en todos los casos.

### F0-07 PASS - Caso `rec_asado_parrillero` (destacado)
Todos los GUID de icon/sprite del asset resuelven a .meta EXISTENTE en Assets/_Projet y sin duplicados: icon + finishedDishSprite = 68ac6fd85905e6822634d77bdfb4053e -> Assets/_Projet/Art/Food/InUse/PreparedDishes/rec_asado_parrillero.png.meta; cookingPhaseSprite = fc74016dc0625ed8a07204691e294e15 -> Assets/_Projet/Art/Food/InUse/CookingPhases/prep_asado_parrillero.png.meta; m_Script = bcc47e58370a07246913a8a2844398a1 -> Assets/_Projet/Scripts/ScriptableObjects/RecipeSO.cs.meta. Los 4 GUID de ingredientes resuelven a ing_vacuno_asado / ing_cerdo_asado / ing_bacon / ing_papa_asada; el GUID de la nota del manifiesto b730c0d45e6f7a8b0c9d8e7f6a5b4c32 resuelve a Assets/_Projet/Resources/Ingredients/ing_pebre.asset.meta (ingredientID ing_pebre, trackeado en git y sin modificaciones). 0 GUID sin meta -> NO se activa BLOQUEADO. La confirmacion de carga en Unity (Missing/no-Missing) queda en PENDIENTE_UNITY.

Resumen de resolucion de GUID del asset (verificacion estatica):

| Referencia | GUID | Resolucion |
| --- | --- | --- |
| icon / finishedDishSprite | `68ac6fd85905e6822634d77bdfb4053e` | `Art/Food/InUse/PreparedDishes/rec_asado_parrillero.png.meta` |
| cookingPhaseSprite | `fc74016dc0625ed8a07204691e294e15` | `Art/Food/InUse/CookingPhases/prep_asado_parrillero.png.meta` |
| m_Script | `bcc47e58370a07246913a8a2844398a1` | `Scripts/ScriptableObjects/RecipeSO.cs.meta` |
| requiredIngredients[0..3] | `21e294...`, `bb3a20...`, `b61b46...`, `252e20...` | `ing_vacuno_asado`, `ing_cerdo_asado`, `ing_bacon`, `ing_papa_asada` |
| requiredIngredients[4] (nota del manifiesto) | `b730c0d45e6f7a8b0c9d8e7f6a5b4c32` | `Resources/Ingredients/ing_pebre.asset.meta` (ingredientID `ing_pebre`) |

Conclusion: **0 GUID sin meta y 0 duplicados**; el GUID senalado por el manifiesto (`b730c0d...`) SI resuelve hoy a un
`.meta` real y trackeado en git (`ing_pebre`, "Pebre Chileno Tradicional"). No se activa `BLOQUEADO` por F0-07; la
confirmacion de carga en Unity (Missing/no-Missing) queda como pendiente U-05.

### F0-08 WARN - Ingredientes
141 referencias de ingredientes; 60 IDs unicos; 59/60 existen en el catalogo real (130 .asset en Resources/Ingredients, todos con ingredientID). Unica excepcion (WARN): vdc_story_008 rec_asado_parrillero usa el ID placeholder 'GUID_b730c0d45e6f7a8b0c9d8e7f6a5b4c32' con needs_guid_review=true (es el unico needs_guid_review=true de los 40). Ese GUID corresponde a ing_pebre (Pebre Chileno Tradicional); el RecipeSO referencia exactamente ese GUID, por lo que es la unica diferencia de equivalencia ingredientes JSON-vs-SO (placeholder vs ing_pebre).

### F0-09 PASS - Consistencia manifiesto / CSV / JSON
Manifiesto 40 filas, CSV 40 filas, JSON 40 entradas; story_id y recipe_id identicos en las 3 fuentes; 0 discrepancias en station/nivel/tiempo/precio/sprite/ingredientes/recipe_so entre manifiesto, CSV y JSON; los 40 rec_ aparecen en la tabla rapida del .md (VILLA_DEL_CHEF_40_HISTORIAS_Y_RECETAS.md).

### F0-10 PASS - Modulo C# y JSON
Los 3 .cs y el JSON del paquete existen en staging; StoryRecipeCatalog40.cs declara ResourcePath=='Narrative/historias_40_datos'; menu 'Tools/Villa del Chef/Validar 40 historias y recetas' y clase VillaDelChef.EditorTests.StoryRecipeCatalog40EditModeTests presentes. Codigo aditivo confirmado: sin referencias a SaveData/SaveManager, sin Timer/Coroutine/IEnumerator/InvokeRepeating/Update/Start y sin MonoBehaviour en los 3 .cs. Durante la auditoria otro subagente ya copio el modulo a Assets/_Projet (Scripts/StoryEpisodes, Scripts/Core/Editor, Resources/Narrative) con SHA-256 identicos al staging (4/4 archivos). El subagente S1 reporto compilacion estatica OK (`dotnet build` de Assembly-CSharp y Assembly-CSharp-Editor, 0 errores/0 advertencias; evidencia en `build_runtime.txt` y `build_editor.txt` de esta misma carpeta); la validacion en Unity real (Test Runner, consola, Play Mode) queda en `PENDIENTE_UNITY`.

## 5. Hallazgos destacados

1. **F0-07 (caso pedido)**: el GUID `b730c0d45e6f7a8b0c9d8e7f6a5b4c32` de `rec_asado_parrillero.asset` **no esta roto
   estaticamente**: resuelve a `Assets/_Projet/Resources/Ingredients/ing_pebre.asset.meta` (trackeado, sin modificar).
   Los GUID de sprites/icon/fase de coccion/script tambien resuelven (tabla anterior). Sin duplicados globales.
2. **WARN F0-06**: `rec_leche_asada` (vdc_story_030) usa un PNG 32x32 en el SO aunque existe la version 64x64
   `rec_leche_asada_dish.png` (la del manifiesto) sin referenciar. No se corrige en esta auditoria.
3. **WARN F0-08**: el JSON describe el 5.o ingrediente del asado como `GUID_b730c0d45e6f7a8b0c9d8e7f6a5b4c32`
   (`needs_guid_review: true`, unico del paquete); es un placeholder de export que corresponde a `ing_pebre`.
4. Nota de nombres `_dish`: manifiesto/CSV/JSON apuntan a variantes `rec_*_dish.png`; el SO usa el PNG sin sufijo en
   30/40 casos. Todos existen; en 26/30 el contenido es identico (SHA-256) y en 4 difiere
   (`rec_completo_italiano`, `rec_mote_huesillos`, `rec_leche_asada`, `rec_ramen`). Es material para revision visual,
   no un fallo de referencia.
5. `schema_version` es string `"1.0"` en JSON y `int` en el DTO C#: verificar tolerancia de `JsonUtility` en el turno
   Unity (U-04). Si fallara, `TryLoad()` devolveria false y el menu/EditMode lo mostrarian.

## 6. Limites de esta auditoria

- No es Play Mode: S1 ya valido la compilacion estatica (`dotnet build`, 0 errores); el menu validador, los EditMode
  y el Play Mode quedan `BLOQUEADO` (seccion `pendiente_unity` de `resultado.json`).
- La compatibilidad real de `JsonUtility` con el JSON no se puede confirmar sin Unity.
- Los tamanos de arte son conteos de cabecera PNG; no se hizo juicio de calidad visual.
- No se verifico contenido visual de cada PNG ni sus `.meta` de importacion (PPU/filtro/compresion) por estar fuera de
  los checks F0 encargados.

## 7. Siguiente dependencia

1. S1: compilacion estatica ya reportada (`dotnet build`, 0 errores); confirmar import real en Unity y consola sin
   errores en el turno Unity.
2. Turno Unity (U-01..U-05): menu `Tools > Villa del Chef > Validar 40 historias y recetas`, EditMode
   `StoryRecipeCatalog40EditModeTests`, luego Play Mode F1 (historias 001-003).
3. Direccion: decidir si se corrige el sprite 32x32 de `rec_leche_asada` y si una futura revision del paquete
   reemplaza el placeholder `GUID_b730...` por `ing_pebre` (aqui solo se documenta; prohibido "corregir").
