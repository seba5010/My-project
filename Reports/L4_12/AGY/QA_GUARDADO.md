# QA_GUARDADO · Auditoría de guardado y carga del restaurante

- **Proyecto**: Villa del Chef (Unity 6, 2D).
- **Encargo**: QA de guardado/carga de `02_Restaurant`: muebles colocados, inventario, platos en mostrador, recetas y maestría, misiones, ayudante contratado, expansiones, campos nuevos sin normalizar, saves antiguos, pérdida de progreso al cerrar y datos de la ciudad bloqueada.
- **Objetivo del dueño**: restaurante jugable y ordenado para el lanzamiento; `05_Vicuna` bloqueada («Próximamente»).
- **Método**: revisión estática exclusivamente. **No se ejecutó Unity**, no se modificó código ni assets, no se hizo git. El único archivo escrito es este informe.
- **Fuentes leídas**: `Assets/_Projet/Scripts/Save/SaveManager.cs` (1165 l.), `SaveData.cs` (588 l.), `SaveData_Serialization.cs`, `SaveData_RecipeBook.cs`, `SaveData_CharacterAffinity.cs`, `SaveData_Chapters.cs`, `CharacterAffinityService.cs`; consumidores `BuildManager.cs`, `DeliveryCounter.cs`, `Table.cs`, `FurnitureSocketHost.cs`, `InventoryManager.cs`, `QuestManager.cs`, `RecipeManager.cs`, `RecipeMasteryManager.cs`, `ExpansionManager.cs`, `WorkerManager.cs`, `RestaurantBootstrap.cs`, `ShopTransitionManager.cs`, `MainMenuController.cs`, `PauseMenuUI.cs`, `PrologueController.cs`, `CityAccessConfig.cs`, `RestaurantExitDoorTrigger.cs`, `WorldClockManager.cs`, `PreservationManager.cs`, `CraftingManager.cs`, `FarmingManager.cs`, `CookingStation.cs`, `ApplianceWorkstation.cs`, `KitchenActor.cs`; escenas `02_Restaurant.unity`, `01_MainMenu.unity` y `EditorBuildSettings.asset`; suites `SaveMigrationEditModeTests.cs`, `SaveDictionarySerializationTests.cs`, `SceneSplitR1EditModeTests.cs`, `LanzSoloRestauranteEditModeTests.cs`.
- **Convención de confianza**: cada hallazgo indica `VERIFICADO (código)` cuando la cadena de llamadas está demostrada por lectura, o `SOSPECHA` cuando depende de orden de ejecución o de un save concreto que no pude ejecutar.
- **Nota de estabilidad**: el repositorio estaba siendo modificado por otro proceso durante esta revisión (`BuildManager.cs` cambió de numeración). Las referencias de línea de `SaveManager.cs`, `Table.cs` y `MainMenuController.cs` se re-verificaron al redactar; las de `BuildManager.cs` corresponden a la copia re-leída tras el cambio. Lo que importa es el método y la lógica descritos, no la línea exacta.

---

## Resumen de hallazgos

| ID | Severidad | Archivo(s) | Síntoma | Confianza |
| :-- | :--- | :--- | :--- | :--- |
| QG-01 | **GRAVE** | `SaveManager.cs` / `MainMenuController.cs` / `Table.cs` / `FurnitureSocketHost.cs` | Cerrar Opciones (o salir) en el menú principal ejecuta un guardado «de restaurante» sobre una escena sin restaurante y **vacía `tableServings` y `surfaceSlotHosts`**. | VERIFICADO (código) |
| QG-02 | **GRAVE** | `SaveData_CharacterAffinity.cs` / `SaveData_Serialization.cs` / `CharacterAffinityService.cs` | La afinidad de personajes **nunca se serializa** (Dictionary sin surrogate) y **nunca se hidrata** (el servicio se crea después de que `OnLoadGame` ya se disparó). | VERIFICADO (código) |
| QG-03 | **GRAVE** | `SaveManager.cs` / `MainMenuController.cs` / `CityAccessConfig.cs` | «Continuar» carga `05_Vicuna` por `currentSceneName` **sin consultar el bloqueo** de la ciudad: la ciudad «Próximamente» sigue siendo accesible. | VERIFICADO (código) |
| QG-04 | **GRAVE** | `BuildManager.cs` / `SaveManager.cs` | Si un solo mueble del snapshot no resuelve, la restauración se aborta pero `furnitureLayoutInitialized` queda en true: el siguiente autoguardado/cierre **sobrescribe el layout del jugador con el de la escena**. | VERIFICADO (código) |
| QG-05 | **MENOR** | `BuildManager.cs` | Un layout guardado **intencionalmente vacío** (todo vendido) no se respeta al recargar: el mueble de escena reaparece. La rama que respeta el vacío es inalcanzable en producción. | VERIFICADO (código) |
| QG-06 | **GRAVE** | `SaveData.cs` / `SaveManager.cs` / `MainMenuController.cs` | Un save legacy **sin `saveVersion`** se interpreta como v12: se saltan las migraciones v2/v3; si `hasStartedGame` no está, el botón Jugar **borra la partida** al empezar una nueva. | SOSPECHA (depende de que existan saves sin versión) |
| QG-07 | **MENOR** | `SaveManager.cs` | La migración v2→v3 llama `SaveGame()` mientras se está cargando: captura estado parcial de escena y rota el `.bak`. Contradice el comentario de las líneas 750-753. | VERIFICADO (código) |
| QG-08 | **MENOR** | `SaveManager.cs` / `WorldClockManager.cs` / `PreservationManager.cs` | Al cerrar, `_applicationQuitting = true` se fija **antes** del guardado final: `SaveManager.Instance` devuelve null y se saltan las sincronizaciones de reloj y preservación de ese último guardado. | VERIFICADO (código) |
| QG-09 | **MENOR** | `SaveManager.cs` / `CookingStation.cs` / `CraftingManager.cs` | Tiempo offline sin tope: un save con `lastSaveTimestampSeconds = 0` produce ~56 años offline y cocina/elaboración se completan o queman de golpe. | SOSPECHA (necesita un save con timestamp 0) |
| QG-10 | **MENOR** | `SaveData.cs` / `SaveManager.cs` | Deriva de normalización: dos `NormalizeCollections` distintos; faltan `tableServings`, `surfaceSlotHosts`, `unlockedMiracles`, `recipeBookFavorites`; en un save v16 ya no se normalizan las colecciones de capítulos. | VERIFICADO (código) |
| QG-11 | **MENOR** | `SaveData_Chapters.cs` / `SaveManager.cs` / `Chapter12_CampanaCompleta.cs` | Campos gemelos `campañaGlobalCompletada` (con ñ) y `campanaGlobalCompletada` (sin ñ): la migración escribe uno y el capítulo 12 lee el otro. | VERIFICADO (código) |
| QG-12 | **MENOR** | `SaveData.cs` / `ChefSpecialService.cs` / `MiseEnPlacePlanner.cs` | Campos de guardado muertos: `chefSpecialState`, `miseEnPlacePlan` y `workerBlockReasons` se serializan/normalizan pero sus sistemas nunca los escriben ni leen. | VERIFICADO (código) |
| QG-13 | **MENOR** | `RecipeManager.cs` / `RecipeMasteryManager.cs` | Carrera de orden de `Start`: `RecipeManager` evalúa recetas que dependen de maestría antes de que `RecipeMasteryManager` haya cargado sus estrellas. | SOSPECHA (orden de Start no garantizado) |
| QG-14 | **MENOR** (latente) | `InventoryManager.cs` | Un inventario guardado **vacío** se confunde con «sin datos» y se re-entregan los objetos iniciales. Hoy no se manifiesta porque `defaultStartingItems` está vacío en todas las escenas. | VERIFICADO (código) |

**No se identificó un BLOQUEANTE verificable** que impida arrancar o jugar el restaurante. Los riesgos serios son los QG-01 a QG-04: pérdidas silenciosas de datos del restaurante y una fuga del bloqueo de la ciudad.

---

## Bugs identificados

### QG-01: Guardar desde el menú principal borra los platos en mesas y los objetos en superficies — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 914-915: `allowRestaurantSceneCapture = !IsNonRestaurantGameplayScene(activeSceneName)`.
- `SaveManager.cs` 902-907: `IsNonRestaurantGameplayScene` solo reconoce `05_Vicuna` y `04_ShopInterior`; `01_MainMenu` (y `03_Prologue`) devuelven **false** → se captura como si fuese el restaurante.
- `Assets/_Projet/Scripts/UI/MainMenuController.cs` 569-574: al cerrar Opciones se llama `PersistMenuSettings()`.
- `MainMenuController.cs` 580-583: `PersistMenuSettings()` ejecuta `SaveManager.Instance.SaveGame()`.
- `Assets/_Projet/Scripts/Restaurant/Table.cs` 1738-1771: `PopulateAllTablesSaveData` hace `data.tableServings.Clear()` (1749) y solo vuelve a añadir mesas existentes en la escena activa; en el menú no hay mesas.
- `Assets/_Projet/Scripts/Restaurant/FurnitureSocketHost.cs` 1226-1260: igual con `data.surfaceSlotHosts.Clear()` (1237).
- Contraste con el patrón correcto en `Assets/_Projet/Scripts/Managers/FarmingManager.cs` 132-139: si no hay parcelas activas y el save tiene datos, **preserva el snapshot**.
- `SaveManager.cs` 324-329 y 307-322: al salir o pausar la app también se llama `SaveGame()` en la escena activa (menú incluido).

**Descripción:**
`SaveGame` decide si captura subsistemas del restaurante por lista negra (ciudad/tienda) en vez de por lista blanca (solo `02_Restaurant`). En `01_MainMenu` los singletons de mesa y de sockets existen como métodos estáticos que recorren la escena, no encuentran nada y **limpian las listas** del save cargado. `BuildManager`, `DeliveryCounter`, `FarmingManager` o `CraftingManager` se salvan porque su instancia es null o porque tienen guardas; `Table` y `FurnitureSocketHost` no.

**Impacto:**
- Se pierden los platos servidos en mesas, el estado «sucia» de las mesas y los ítems montados en superficies de cocina.
- Ocurre sin aviso al cerrar Opciones en el menú, al pulsar Salir o al mandar la app a segundo plano (móvil).
- El archivo en disco queda ya sobrescrito; no hay aviso al jugador.

**Cómo reproducirlo:**
1. Jugar en `02_Restaurant`: servir un plato en una mesa y dejar otro objeto en una superficie de cocina; guardar.
2. Pausa → «Guardar y salir al menú» (`PauseMenuUI.cs` 681-687).
3. En el menú principal abrir Opciones y cerrarlas (o salir del juego).
4. Inspeccionar `villadelchef_save.json`: `tableServings` y `surfaceSlotHosts` quedan en `[]`.
5. Volver a «Continuar»: la mesa aparece limpia y sin platos.

**Corrección propuesta:**
1. Cambiar la condición a lista blanca de escena de restaurante: `bool allowRestaurantSceneCapture = activeSceneName == "02_Restaurant" || activeSceneName == "Restaurant";` manteniendo la captura de sistemas globales (reloj, expansiones, eventos `OnSaveGame`).
2. Alternativamente, añadir `01_MainMenu`, `00_Boot` y `03_Prologue` a `IsNonRestaurantGameplayScene` y añadir a `Table`/`FurnitureSocketHost` la misma guarda de «escena de restaurante» que ya tiene `FarmingManager`.
3. Test EditMode: con un `SaveData` con `tableServings`/`surfaceSlotHosts` y escena activa MainMenu, `SaveGame()` no debe modificar esas listas.

---

### QG-02: La afinidad de personajes no se guarda ni se carga nunca — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveData_CharacterAffinity.cs` 19: `public Dictionary<string, int> characterAffinityScores = ...`.
- `Assets/_Projet/Scripts/Save/SaveData_Serialization.cs` 99-104: el propio proyecto documenta que `JsonUtility` **no serializa `Dictionary<TKey,TValue>`** y que se usan listas sustitutas.
- `SaveData_Serialization.cs` 126-139 y 145-164: se sincronizan 7 diccionarios de `SaveData` (+6 de capítulos), pero **`characterAffinityScores` no aparece** en `OnBeforeSerialize` ni en `OnAfterDeserialize`.
- `Assets/_Projet/Scripts/Save/CharacterAffinityService.cs` 70-75: el servicio se suscribe a `OnLoadGame`/`OnSaveGame` en `Awake`.
- `CharacterAffinityService.cs` 167-194: `OnSaveLoaded` hidrata `_scores` desde el diccionario y `OnSaveRequested` hace `data.characterAffinityScores.Clear()` y lo repuebla desde `_scores`.
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` 312-319 crea `SaveManager` (cuyo `Awake` carga y dispara `OnLoadGame`, `SaveManager.cs` 184 y 361) y **justo después**, 323-327, crea `CharacterAffinityService`: el evento ya ocurrió.
- Búsqueda global de `_hydrated` en `CharacterAffinityService.cs`: solo se declara (58) y se asigna (179); **ningún `Start` ni consumidor lo usa** para hidratar tarde.
- `Assets/_Projet/Scripts/Core/Editor/SaveDictionarySerializationTests.cs`: no hay ningún caso de roundtrip para `characterAffinityScores`.

**Descripción:**
Hay dos defectos independientes que se suman:
1. **Persistencia**: aun escribiendo el diccionario en `SaveData`, `JsonUtility` lo ignora al serializar; al recargar, el campo vuelve a ser un diccionario vacío. El propio repositorio documenta esa limitación (`SaveData_Serialization.cs` 99-104) y mantiene listas sustitutas para los otros 13 diccionarios, de modo que la ausencia de surrogate para afinidad rompe el patrón establecido (si una versión futura de Unity serializara `Dictionary` de forma nativa, el campo persistiría, pero entonces los otros surrogates también serían redundantes).
2. **Hidratación**: el servicio solo carga datos vía `OnLoadGame`, que se dispara una única vez en el `Awake` de `SaveManager`, antes de que el servicio exista. No hay fallback en `Start` leyendo `CurrentSave`.

**Impacto:**
Toda la afinidad ganada (romance, parejas, amigos) se pierde entre sesiones; el sistema de parejas enamoradas de `CustomerManager` arranca siempre desde cero.

**Cómo reproducirlo:**
1. En partida, ganar afinidad entre dos personajes (entrega/servicio).
2. Salir y volver a entrar.
3. La afinidad observada vuelve a 0 / el par no existe.
4. Inspeccionar el JSON: no existe ningún campo que contenga las puntuaciones.

**Corrección propuesta:**
1. Añadir en `SaveData_Serialization.cs` una lista sustituta (`SerializedDictStringIntEntry`) para `characterAffinityScores`, sincronizada en `OnBeforeSerialize`/`OnAfterDeserialize`, igual que `merchantRelationships`.
2. En `CharacterAffinityService.Start` (o con un `EnsureHydrated()` perezoso), si `!_hydrated` y `SaveManager.Instance.CurrentSave != null`, llamar a `OnSaveLoaded(CurrentSave)`.
3. Test EditMode de roundtrip JSON con al menos un par de afinidad.

---

### QG-03: «Continuar» entra a 05_Vicuna aunque la ciudad esté bloqueada — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 1065-1080: `GetTargetGameplayScene()` devuelve `"05_Vicuna"` si `currentSaveData.currentSceneName == "05_Vicuna"`, sin consultar `CityAccessConfig`.
- `Assets/_Projet/Scripts/UI/MainMenuController.cs` 268-277: el botón «Continuar» carga directamente ese resultado.
- `Assets/_Projet/Scripts/Core/CityAccessConfig.cs` 40: modo por defecto `Bloqueada`; 86-111: única evaluación del bloqueo.
- `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs` 76-91 y 109-133: el bloqueo solo se aplica en la puerta del restaurante.
- `ProjectSettings/EditorBuildSettings.asset` 26-28: `05_Vicuna.unity` está habilitada en build settings, así que la escena carga.
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs` 159-192: cualquier carga de `05_Vicuna` escribe `currentSceneName = "05_Vicuna"` en el save.
- `Assets/_Projet/Scripts/Core/Editor/SceneSplitR1EditModeTests.cs` 251-283: el test consagra este comportamiento («Un save guardado en 05_Vicuna debe retomar en 05_Vicuna»), pero no contempla el bloqueo de lanzamiento.

**Descripción:**
El bloqueo «Próximamente» es solo una compuerta de la puerta física. Si el save tiene `currentSceneName = "05_Vicuna"` (por ejemplo, save antiguo de cuando la ciudad estaba abierta, o una sesión de QA que abrió la escena), el menú principal ofrece Continuar y carga la ciudad directamente. Además, `exteriorPosX/Y/Z` se conserva.

**Impacto:**
Se incumple el alcance de lanzamiento (ciudad cerrada). Si en el build final la escena se quitara de build settings, el resultado sería peor: el botón Continuar no haría nada (`CanLoadScene` falla en `MainMenuController.cs` 365-370) y el jugador quedaría atrapado en el menú.

**Cómo reproducirlo:**
1. Con un save que tenga `"currentSceneName": "05_Vicuna"` (editable a mano o generado en una sesión previa), abrir el juego.
2. Mantener `CityAccessConfig` en `Bloqueada` (sin asset en Resources).
3. Pulsar «Continuar»: entra a `05_Vicuna` pese al bloqueo.

**Corrección propuesta:**
1. En `SaveManager.GetTargetGameplayScene()`, si el destino es `05_Vicuna` y `!CityAccessConfig.IsCityAccessAllowed(out _)`, devolver `"02_Restaurant"`.
2. Y/o sanear en `ApplySessionLoadPolicy`: si la ciudad está bloqueada, `currentSceneName = "02_Restaurant"` y limpiar la posición exterior pendiente.
3. Test EditMode con `CityAccessConfig` bloqueada y save en 05_Vicuna → destino esperado `02_Restaurant`.

---

### QG-04: Un mueble irresoluble hace que el siguiente guardado machaque el layout del jugador — GRAVE

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Building/BuildManager.cs` 1336-1343: `RestoreFromSave` fija `furnitureLayoutInitialized = true` **antes** de validar nada.
- `BuildManager.cs` 1372-1402: pre-resuelve todos los muebles; si `toReconstruct.Count < data.placedFurniture.Count` registra un warning y **retorna sin restaurar** («No se modificó el layout»).
- `BuildManager.cs` 1211-1220 y 1284: `PopulateSaveData` solo comprueba `furnitureLayoutInitialized`, hace `data.placedFurniture.Clear()` y la reescribe desde la escena actual, marcando `hasSavedFurnitureLayout = true`.
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 923-929: cada `SaveGame` vuelve a capturar `BuildManager`.
- `SaveManager.cs` 324-329: el cierre siempre guarda, aunque no haya habido cambios.

**Descripción:**
La intención del early-return es proteger el save cuando falta un asset de mueble (renombrado, eliminado o dependiente de vendor). Pero como `furnitureLayoutInitialized` ya quedó en true, el siguiente autoguardado o el guardado al cerrar reemplaza el snapshot original por el layout de la escena, que es exactamente el que el jugador no tenía. El aviso de la consola se pierde y la pérdida es permanente.

**Impacto:**
Pérdida total del layout personalizado (cocina y comedor) ante un único ID de mueble no resoluble.

**Cómo reproducirlo:**
1. Tener un save con muebles colocados.
2. Renombrar temporalmente un `FurnitureSO` en Resources (o editar el JSON con un `furnitureID` inexistente).
3. Cargar el restaurante: aparece el warning «Snapshot incompleto… No se modificó el layout».
4. Jugar/cerrar: el save queda con el layout de escena y el original se pierde.

**Corrección propuesta:**
1. No marcar `furnitureLayoutInitialized = true` hasta completar la restauración (o guardar un `restoreFailed` que haga que `PopulateSaveData` retorne sin tocar `placedFurniture`).
2. Alternativa más robusta: restaurar las piezas resolubles y **conservar en el snapshot** las no resolubles (con aviso), en vez de todo o nada.
3. Test EditMode: snapshot con un ID inválido → tras `RestoreFromSave`, un `PopulateSaveData` posterior debe conservar las entradas originales.

---

### QG-05: Un layout vendido por completo reaparece al recargar — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Building/BuildManager.cs` 148-150: `hasSnapshot = save.hasSavedFurnitureLayout && save.placedFurniture != null && save.placedFurniture.Count > 0;` exige al menos un mueble.
- `BuildManager.cs` 1365-1371: existe una rama explícita para «snapshot válido pero intencionalmente vacío» que destruye los muebles activos y respeta la decisión del jugador… pero es inalcanzable desde `InitializeFurnitureLayout`.
- `BuildManager.cs` 164-172: con `starterLayoutInitialized = true` y sin snapshot se adopta la escena: `EnsureSceneFurnitureRegistered(true)` + `PopulateSaveData(save)`.

**Descripción:**
Si el jugador vende todo el mobiliario, `hasSavedFurnitureLayout` es true y `placedFurniture` queda vacío. Al recargar, la condición 143-145 lo trata como «sin snapshot» y re-adopta los objetos de escena, que se guardan de nuevo.

**Impacto:**
El layout vacío no persiste; reaparecen los muebles iniciales de la escena.

**Cómo reproducirlo:**
1. Vender todos los muebles en modo construcción; guardar.
2. Recargar: los muebles de la escena vuelven a estar colocados.

**Corrección propuesta:**
`bool hasSnapshot = save.hasSavedFurnitureLayout && save.placedFurniture != null;` (permitir lista vacía cuando el snapshot fue escrito explícitamente). Test EditMode con snapshot vacío.

---

### QG-06: Save legacy sin `saveVersion` se trata como v12 y puede ser borrado al pulsar Jugar — GRAVE (SOSPECHA)

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveData.cs` 246: `public int saveVersion = 12;` mientras `SaveManager.cs` 70-73 define `CURRENT_SAVE_VERSION = 16`.
- `SaveManager.cs` 478 y 508: las migraciones v2 (detección de progreso y `hasStartedGame`) y v3 (`prologueCompleted`, identidad) solo corren si `saveVersion < 2/3`.
- Un JSON sin el campo `saveVersion` deserializa al valor por defecto 12 → se saltan ambas migraciones.
- `SaveManager.cs` 1060-1063: `CanContinueGame()` exige `hasStartedGame`.
- `Assets/_Projet/Scripts/UI/MainMenuController.cs` 242-266 y 358-362: si no se puede continuar, el botón Jugar llama a `StartNewGameAndLoad()` sin confirmación.
- `SaveManager.cs` 1099-1117: `StartNewGame()` → `ResetSaveData()`; 1144-1162: `ResetSaveData` **borra** el archivo y su `.bak`.

**Descripción:**
El valor por defecto 12 asume que cualquier save antiguo ya era v12, pero un save anterior al versionado no tiene el campo y debería pasar por las migraciones v2/v3. Si no tiene `hasStartedGame`, la partida se considera «no iniciada» y el flujo de Jugar la elimina.

**Impacto:**
Pérdida total de una partida legacy sin confirmación.

**Cómo reproducirlo (cuando se tenga un save sin versión):**
1. Tomar un JSON antiguo sin `"saveVersion"` y sin `"hasStartedGame"`.
2. Abrir el juego: Continuar está deshabilitado.
3. Pulsar Jugar: se borra el archivo y se crea una partida nueva.

**Corrección propuesta:**
1. Cambiar el valor por defecto a `0` (o `1`) para que las migraciones antiguas se ejecuten, o detectar la ausencia del campo leyendo el JSON crudo.
2. En `MainMenuController.OnPlayClicked`, si `HasSaveFile()` es true pero `CanContinueGame()` es false, pedir confirmación antes de reiniciar.

**SOSPECHA:** No pude verificar que existan saves reales sin `saveVersion`; el fixture más antiguo del repo (`Documentation/QA/UAT/.../legacy_save.json`) ya es v15. El fallo también depende de que `JsonUtility` conserve el inicializador `= 12` al deserializar un campo ausente (si lo dejara en 0, las migraciones antiguas sí se ejecutarían). Sin ejecutar Unity no puedo confirmar ese detalle; el riesgo es real en cualquier caso porque el valor por defecto elegido (12) es el único que salta migraciones.

---

### QG-07: `SaveGame()` dentro de la migración v2→v3 captura estado parcial y pisa el `.bak` — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 533: la migración v2→v3 llama `SaveGame()` en pleno proceso de carga.
- `SaveManager.cs` 750-753: más adelante el propio código advierte que llamar a `SaveGame()` durante la migración deja que los managers de escena sobrescriban listas cargadas con su estado vacío antes de restaurar la escena, y por eso usa `PersistMigratedData`.
- `SaveManager.cs` 996-1007: ese `SaveGame` copia el archivo principal al `.bak`.

**Descripción:**
La rama v3 es anterior al comentario y contradice la política actual. En la práctica los saves v2 son muy antiguos y la escena activa (MainMenu) no tiene restaurante, por lo que el daño se limita a listas que en v2 no existían y a rotar el `.bak` (el backup pre-migración de la línea 773 se conserva).

**Corrección propuesta:**
Eliminar la llamada de la línea 533 y confiar en el `PersistMigratedData` final.

---

### QG-08: El guardado final al cerrar se salta reloj y preservación — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 324-329: `_applicationQuitting = true;` **antes** de `SaveGame()`.
- `SaveManager.cs` 29-37: la propiedad `Instance` devuelve `null` si `_applicationQuitting`.
- `SaveManager.cs` 917-921: `PreservationManager.Instance.SyncToSave()`.
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs` 679-705: `SyncToSave` retorna si `SaveManager.Instance == null`.
- `SaveManager.cs` 959-961: `WorldClockManager.Instance.SyncToSave()`.
- `Assets/_Projet/Scripts/Managers/WorldClockManager.cs` 332-347: misma guarda con `SaveManager.Instance`.

**Descripción:**
En el guardado de cierre, las dos sincronizaciones finales no hacen nada. La mayoría de cambios ya se sincronizan al ocurrir (reloj cada minuto, preservación en cada cambio), por lo que la pérdida se limita al tramo no sincronizado (segundos de reloj, temporizadores de frescura). Además cualquier suscriptor de `OnSaveGame` que consulte `SaveManager.Instance` dentro del handler obtendría null.

**Corrección propuesta:**
Guardar primero y marcar `_applicationQuitting = true` después (o mover la bandera a `OnDestroy`). `ExistingInstance` puede seguir usándose para limpiezas.

---

### QG-09: Tiempo offline sin tope y timestamp cero — MENOR (SOSPECHA)

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 350-351 y 380: `OfflineSecondsElapsed = Math.Max(0, now - lastSaveTimestampSeconds)` sin cota superior ni comprobación de `lastSaveTimestampSeconds <= 0`.
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs` 480-489: el tiempo offline se suma al temporizador y a `readyElapsed`; puede quedar listo o quemado al instante.
- `Assets/_Projet/Scripts/Managers/CraftingManager.cs` 202-215: igual para elaboraciones.
- `Assets/_Projet/Scripts/Managers/PreservationManager.cs` 110-146: el desgaste offline usa ese valor.

**Descripción:**
Un save antiguo o editado sin `lastSaveTimestampSeconds` vale 0 y produce ~1.790 millones de segundos. Aunque el desgaste de inventario tiene tope de 3 lotes, las estaciones y elaboraciones se resuelven como completadas/quemadas y los platos almacenados con caducidad absoluta aparecen vencidos.

**Cómo reproducirlo:**
1. Editar `villadelchef_save.json`: `lastSaveTimestampSeconds: 0` y dejar una receta cocinándose.
2. Cargar: la estación aparece terminada o quemada.

**Corrección propuesta:**
1. `if (currentSaveData.lastSaveTimestampSeconds <= 0) OfflineSecondsElapsed = 0;`.
2. Cap configurable (p. ej. 12-24 h) para el resto de casos.

**SOSPECHA:** no verifiqué cuántos saves reales tienen timestamp 0; el campo se escribe en cada `SaveGame()` (línea 966).

---

### QG-10: Deriva de normalización entre los dos `NormalizeCollections` — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveData.cs` 521-585: `NormalizeCollections` de la instancia. No normaliza `tableServings` (325) ni `surfaceSlotHosts` (328), ni `unlockedMiracles` (407), ni `recipeBookFavorites` (`SaveData_RecipeBook.cs` 8).
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 839-896: la versión de producción sí normaliza `tableServings` (851) y `surfaceSlotHosts` (852), pero tampoco `unlockedMiracles`, `recipeBookFavorites` ni `characterAffinityScores` (solo lo hacía la versión de `SaveData`).
- `SaveManager.cs` 720 y 745: `NormalizeChapterCollections()` solo se llama al migrar saves `< 14` y `< 16`; en un save v16 actual nunca se ejecuta, aunque `SaveData_Chapters.cs` 148-159 solo cubre 9 de las ~30 listas de capítulos.

**Descripción:**
Dos métodos con el mismo nombre y cobertura distinta; cada uno se usa en contextos diferentes (producción vs tests). Varios campos nuevos quedan a null según el camino.

**Impacto:**
Hoy los consumidores principales tienen guardas (`MiracleManager.cs` 469-472, `PhoneUIController.RecipeBook.cs` 196-197), pero las listas de capítulos sin normalizar son un riesgo de NRE si se usan en un save v16 con campos explícitamente null.

**Corrección propuesta:**
Unificar en un único método canónico (el de producción) y llamarlo siempre tras deserializar; añadir los campos faltantes.

---

### QG-11: Campos gemelos de campaña completada (`campaña` vs `campana`) — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveData_Chapters.cs` 25: `public bool campañaGlobalCompletada = false;`
- `SaveData_Chapters.cs` 143: `public bool campanaGlobalCompletada = false;`
- `Assets/_Projet/Scripts/Save/SaveManager.cs` 689: la migración escribe `data.campanaGlobalCompletada = false;`
- `Assets/_Projet/Scripts/Narrative/Chapters/Chapter12_CampanaCompleta.cs` 54: lee `save.campañaGlobalCompletada`.

**Descripción:**
Son dos campos distintos en JSON. Lo que se escriba en uno no se lee en el otro; la migración toca el que nadie consume.

**Corrección propuesta:**
Conservar uno solo (con un alias de migración que copie el legacy) y actualizar el capítulo 12 y la migración.

---

### QG-12: Campos de guardado muertos (`chefSpecialState`, `miseEnPlacePlan`, `workerBlockReasons`) — MENOR

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Save/SaveData.cs` 424 (`chefSpecialState`), 431 (`miseEnPlacePlan`), 473 (`workerBlockReasons`).
- `Assets/_Projet/Scripts/Restaurant/ChefSpecialService.cs` 381-393: `OnSaveGame`/`OnLoadGame` son no-ops y comentan que «no hay campo dedicado», aunque `SaveData.chefSpecialState` existe; `HydrateFromSave` (107-114) tampoco lo lee.
- `Assets/_Projet/Scripts/Cooking/MiseEnPlacePlanner.cs` 793-802: guardado/carga no-ops.
- `workerBlockReasons` solo aparece en `SaveManager`/serialización/tests: ningún sistema lo escribe.

**Impacto:**
El Especial del Chef y el plan de mise en place se pierden entre sesiones aunque el esquema de guardado tiene hueco para ellos; `workerBlockReasons` viaja vacío en cada save.

**Corrección propuesta:**
Conectar los campos (o eliminarlos si se decide que el estado es de turno).

---

### QG-13: Carrera de orden de `Start` entre recetas y maestría — MENOR (SOSPECHA)

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` 363-372: crea `RecipeManager` y después `RecipeMasteryManager` en el mismo `Start`, sin orden garantizado de `Start`.
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs` 47-55: en `Start` llama `LoadUnlockedRecipes()`.
- `RecipeManager.cs` 63-91: re-evalúa recetas automáticas con `CanUnlockRecipe`.
- `RecipeManager.cs` 98-125: `CanUnlockRecipe` consulta `RecipeMasteryManager.Instance.GetStars(...)` y `GetTotalMasteryStars()`; si es null devuelve 0.
- `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs` 73-116: carga las estrellas en su propio `Start`.

**Descripción:**
Si `RecipeManager.Start` corre primero, las recetas que dependen de maestría no se reconocen en esa carga. `EvaluateMasteryUnlocks` (188-209) solo se dispara al subir una estrella o de nivel, así que una receta ya maestrada podría quedar bloqueada hasta el siguiente evento.

**Corrección propuesta:**
Inicialización explícita (RestaurantBootstrap llama a `LoadFromSave` en orden) o hidratación perezosa de `RecipeMasteryManager.Instance` desde `CurrentSave`.

---

### QG-14: Inventario vacío re-siembra los objetos iniciales — MENOR (latente)

**Evidencia archivo:línea:**
- `Assets/_Projet/Scripts/Inventory/InventoryManager.cs` 42-64: si `CurrentSave.inventory.Count == 0` se conceden `defaultStartingItems`.

**Descripción:**
Un inventario guardado legítimamente vacío es indistinguible de «sin datos de inventario». Hoy `defaultStartingItems` está vacío en todas las escenas (componente `InventoryManager` de `02_Restaurant.unity`: `defaultStartingItems: []`), así que no hay efecto; si alguien configura objetos iniciales, el jugador los recibiría en cada carga con el inventario vacío.

**Corrección propuesta:**
Usar un flag de sesión (`starterItemsGranted`) como hace `RestaurantBootstrap.cs` 1088-1103 en vez de inferir de la lista vacía.

---

## Verificado sin hallazgo (cobertura de la revisión)

- **Escritura atómica y backups**: `SaveManager.cs` 983-1057 (tmp + validación + `.bak` + `File.Replace` con fallback) y 758-837 (backup pre-migración). El `.bak` no se pisa cuando se acaba de restaurar (`RestoredFromBackup`).
- **Aislamiento de listeners**: `SaveManager.cs` 428-442 y 448-462 (un suscriptor roto no invalida la carga/guardado).
- **Diccionarios serializados**: 13 de 14 tienen lista sustituta en `SaveData_Serialization.cs`; el único que falta es `characterAffinityScores` (QG-02).
- **Monedas/XP/nivel/reputación**: `EconomyManager.cs` 177-202 y `ProgressionManager.cs` 37-83 sincronizan a `CurrentSave` en cada cambio.
- **Misiones**: `QuestManager.cs` 933-1033 (restauración tolerante a duplicados) y 1731-1765 (persistencia).
- **Maestría**: `RecipeMasteryManager.cs` 88-116 y 352-371 (salvo la carrera de QG-13).
- **Ayudante contratado**: `HelperIntroDialogUI.cs` 284-294 y 467-478; `StaffMenuUI.cs` 251-277; restauración en `RestaurantBootstrap.cs` 845-889.
- **Expansiones**: `ExpansionManager.cs` 222-253 y `RestaurantExpansionRoom.cs` 59-76 (lee el save directamente, tolera orden de carga).
- **Platos en mostrador**: `DeliveryCounter.cs` 131-211. La doble restauración que provoca `BuildManager` no duplica platos porque `RealignDishes` (309-374) los emparenta al mostrador y mueren con él; sí es trabajo redundante.
- **Guardas de escena ya existentes**: `CookingStation.cs` 449-470, `ApplianceWorkstation.cs` 247-256, `CraftingManager.cs` 130-136, `FarmingManager.cs` 132-139.

---

## Sospechas consolidadas y plan mínimo de verificación en Unity

1. **QG-06**: comprobar si existen saves reales sin `saveVersion` (fixtures antiguos o backups de jugadores).
2. **QG-09**: cargar un save con `lastSaveTimestampSeconds = 0` y observar cocina/preservación.
3. **QG-13**: instrumentar el orden de `Start` de `RecipeManager` y `RecipeMasteryManager` en `02_Restaurant`.

Pruebas recomendadas para cerrar los hallazgos:
- EditMode: `SaveGame` en `01_MainMenu` con `tableServings`/`surfaceSlotHosts` poblados → deben conservarse (QG-01).
- EditMode: roundtrip JSON de `characterAffinityScores` + hidratación de `CharacterAffinityService` en `Start` (QG-02).
- EditMode: `CityAccessConfig` bloqueada + `currentSceneName = 05_Vicuna` → `GetTargetGameplayScene() == 02_Restaurant` (QG-03).
- EditMode: snapshot con un `furnitureID` no resoluble → tras restaurar y volver a poblar, el snapshot original permanece (QG-04).
- EditMode: snapshot vacío explícito → se respeta (QG-05).
- EditMode: JSON sin `saveVersion` con progreso → migra y `CanContinueGame() == true` (QG-06).
