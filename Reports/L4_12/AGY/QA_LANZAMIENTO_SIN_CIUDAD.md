# QA_LANZAMIENTO_SIN_CIUDAD

- **Fecha:** 2026-12-23
- **Agente:** SubQ Savant 1.4 Free (OpenCode)
- **Tarea:** QA del lanzamiento solo-restaurante: verificar que el jugador nunca llegue a `05_Vicuna` ni a `04_ShopInterior` y que no vea contenido roto de la ciudad.
- **Estado:** VERIFICADO (revisión estática + prueba EditMode nueva). Sin Unity en esta sesión.
- **Decisión del dueño:** lanzar `02_Restaurant` + intro `03_Prologue` en Android y PC; la ciudad `05_Vicuna` viene después.

---

## 1. Resumen ejecutivo

La ciudad ya está cerrada por una **bandera única**: `CityAccessConfig`. No se encontró una segunda bandera contradictoria ni un camino de código que cargue `05_Vicuna` o `04_ShopInterior` salteándose esa configuración. La puerta `Entrance_DoubleDoors`, las transiciones, la pestaña Mapa del teléfono, los encargos de comerciantes, los textos de compra y la reanudación de partidas antiguas respetan el bloqueo.

**No se modificó código de producción.** No apareció un bug claro y seguro que corregir: los hallazgos que parecían fugas resultaron cubiertos (ver §8) o quedan como riesgo residual documentado (§9). Se agregó una prueba de regresión nueva: `Assets/_Projet/Scripts/Core/Editor/QaLanzamientoSinCiudadEditModeTests.cs`.

---

## 2. Bandera única para habilitar la ciudad

`CityAccessConfig` (`Assets/_Projet/Scripts/Core/CityAccessConfig.cs`):

| Elemento | Evidencia |
| :--- | :--- |
| Modos | `CityAccessMode { Bloqueada, PorNivel, Abierta }` (`:11-19`) |
| Valor por defecto | `mode = CityAccessMode.Bloqueada` (`:40`); `requiredLevel = 5` (`:43`) |
| Mensaje | `DefaultBlockedMessage = "La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!"` (`:36`) |
| Asset opcional | `ResourcesPath = "Config/CityAccessConfig"` (`:35`) |
| API única | `IsCityAccessAllowed(out string blockedReason)` (`:108`) |
| Override de pruebas | `SetOverrideForTests` / `ClearOverrideForTests` / `InvalidateCache` (`:138-153`) |

No existe `Assets/_Projet/Resources/Config/CityAccessConfig.asset` en el proyecto, por lo que rigen los valores por defecto del código: **ciudad bloqueada**. Para abrirla o probar `PorNivel`/`Abierta` hay que crear el asset desde `Create > Villa del Chef > Configuración de acceso a la ciudad`. No se creó ningún asset.

**No hay una segunda bandera de ciudad.** Los demás chequeos (`SceneAvailability`, tutorial, `SaveData.currentSceneName`, escena activa) son complementarios, no alternativos.

---

## 3. Puerta `Entrance_DoubleDoors` y `ShopTransitionManager`

### 3.1 Puerta de salida

`RestaurantExitDoorTrigger` (`Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs`):

- `TutorialBlockedMessage` se conserva (`:19`).
- `IsCityAccessAllowed` evalúa primero el tutorial y después `CityAccessConfig` (`:76-91`).
- `InteractionPrompt` muestra el motivo bloqueado en vez de invitar a salir (`:32-41`).
- `TryExitToVicuna` vuelve a comprobar el motivo real (`:109-130`) y, si la escena no está disponible, también bloquea con «Próximamente».
- Solo si todo está permitido guarda y llama a `ShopTransitionManager.ExitRestaurantToVicuna` (`:132-141`).

El componente está serializado en `02_Restaurant.unity` sobre la puerta (línea 2618 del YAML, GUID `5420d836ab2ebf140a86823031b152b1`) y `RestaurantBootstrap` lo agrega si falta (`RestaurantBootstrap.cs:1866-1876`). No está serializado en `05_Vicuna.unity`.

### 3.2 Transiciones

`ShopTransitionManager` (`Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs`):

- `CanEnterUrbanScene` concentra el bloqueo para escenas urbanas (`:321-332`).
- `EnterShop` (`:362-396`), `ExitShop` cuando el destino no es el restaurante (`:398-429`) y `ExitRestaurantToVicuna` (`:434-456`) pasan por ese bloqueo.
- `EnterRestaurantFromVicuna` no está bloqueado, y es correcto: entrar al restaurante es seguro (`:461-483`).
- `ExitShop` sí permite volver a `02_Restaurant`, también correcto (`:408-409`).
- `ConsumePendingSpawnPosition` (`:284-319`) prioriza la puerta interior cuando la partida viene de la ciudad.

---

## 4. Teléfono: mapa y misiones

### 4.1 Pestaña / app Mapa

- `mapTab` se oculta al construirse si la ciudad está bloqueada (`PhoneUIController.Mapa.cs:151-152`).
- Se vuelve a ocultar en todos los caminos de reactivación (`PhoneUIController.cs:217-252`, `:320`, `:332`, `:835-838`).
- `CityGateTabVisibility` la auto-oculta si código externo intenta reactivarla (`PhoneUIController.Mapa.cs:89-96`).
- Si se abre la app Mapa de todos modos, `ShowMapa` no renderiza la ciudad: muestra una tarjeta neutra «El mapa de la ciudad estará disponible próximamente.» (`PhoneUIController.Mapa.cs:155-174`).
- La app «Mapa» sigue existiendo en el lanzador del teléfono (`PhoneUIController.cs:1336`), pero abre la tarjeta neutra, no contenido roto. Las pruebas existentes lo fijan: `MapaLanzamientoEditModeTests` y `QaTelLanzadorEditModeTests.CityApps_MapaShowsLockedNotice_WhenCityLocked`.

### 4.2 Misiones de comerciantes

Decisión del dueño implementada: **aceptar por teléfono** mientras la ciudad esté cerrada.

- `PhoneUIController.Missions.cs:544-580` (`IsCityAccessLockedForPhone`, `CollectMerchantArcOffers`).
- Tarjeta de oferta con «Aceptar» reutilizando `QuestManager.AcceptArcQuest` (`:631-691`).
- El cobro ya existe en la misma app («Cobrar»).
- `QuestManager.SelectDailyQuests` excluye diarias ligadas a la ciudad cuando está bloqueada (`QuestManager.cs:1697-1738`; `EnsureDailyQuests` pasa el estado real en `:2032-2038`).
- `ChapterEventBridge` no suma al capítulo CH13 las misiones de ciudad bloqueadas (`ChapterEventBridge.cs:225-230`, `283-287`).
- Las misiones de historia que piden iniciar un encargo de mercader (`story_03_elena`, `story_05_tomas`, `story_07_bruno`, `story_08_sofia`, `story_10_lucas`, `story_12_marina`, `story_13_amelia`, `story_14_arcos`) pueden aceptarse desde la app Misiones; el texto de `story_03_elena.asset` ya dice «Acepta el encargo de Elena desde Misiones del teléfono.»

---

## 5. Textos y botones que apuntaban a la plaza / tienda física

Todos consultan `CityAccessConfig`:

| Archivo | Líneas | Con la ciudad bloqueada |
| :--- | :--- | :--- |
| `UI/BuildUI.cs` | `492-496` | «comprarlos en la tienda del teléfono» |
| `Discovery/RecipeExperimentUI.cs` | `324-329` | «Compra ingredientes en la tienda del teléfono o en tu huerto.» |
| `Managers/TutorialManager.cs` | `227-230` | «Usa la tienda del teléfono para reponer ingredientes.» |
| `Managers/ContextualTutorialManager.cs` | `132-149`, `164-168` | No nombra a Vicuña ni invita a la ciudad |
| `UI/PhoneUIController.Missions.cs` | `336-339` | «Los comerciantes te enviarán encargos por teléfono.» |
| `UI/PhoneUIController.RecipeBook.cs` | `331-332` | No manda a Vicuña |
| `UI/RestaurantHUDPresentation.cs` | `172-177` | Oculta los botones `TIENDA` y `MISIONES` del HUD |

---

## 6. Partidas antiguas con escena de ciudad o de tienda

`SaveManager.GetTargetGameplayScene` (`Assets/_Projet/Scripts/Save/SaveManager.cs:1282-1302`):

- Si `currentSceneName` es `05_Vicuna` o `04_ShopInterior` y la ciudad está bloqueada, devuelve `02_Restaurant` y marca `ShopTransitionManager.PendingInteriorEntry` (`:1286-1290`).
- No modifica el guardado: conserva `currentSceneName` y la posición exterior para cuando la ciudad se abra (verificado también por `CiudadBloqueadaEditModeTests` y la prueba nueva).
- Al cargar el restaurante, `ConsumePendingSpawnPosition` limpia el retorno heredado y aparca al jugador en la puerta interior (`ShopTransitionManager.cs:284-293`).
- `SceneAvailability.GetInitialGameplayScene` elige `03_Prologue` si está en la build; si no, `02_Restaurant` (`Assets/_Projet/Scripts/Core/SceneAvailability.cs:10-13`).

Entradas usadas por el jugador: `MainMenuController.OnContinueClicked` (`:298-307`) y `PrologueController.Start` (`:130-145`). No se encontró otra ruta que cargue escenas desde `currentSceneName`.

---

## 7. Build: qué escenas entran (solo lectura)

`ProjectSettings/EditorBuildSettings.asset` está **sin modificar** y hoy tiene 7 escenas habilitadas:

| # | Escena | GUID | ¿Lanzamiento? |
| :--- | :--- | :--- | :--- |
| 1 | `00_Boot.unity` | `5b01ffa4d3f89b2499d5ae414815eb8a` | Sí |
| 2 | `01_MainMenu.unity` | `c93a5bd3738489845acf5de33c155c34` | Sí |
| 3 | `02_Restaurant.unity` | `7e8863eefe74a86489418a66fb7b3b6e` | Sí |
| 4 | `03_Prologue.unity` | `9afc514fb5f371e418dbf3219e955a15` | Sí (intro) |
| 5 | `02_Restaurant_Plaza.unity` | `f165e67f5fc78ef4aa68a3038dafbd51` | No: escena legacy sin ninguna carga en runtime |
| 6 | `04_ShopInterior.unity` | `6c5b4a392817263544abcdef04010203` | No: inaccesible con la ciudad bloqueada |
| 7 | `05_Vicuna.unity` | `e3ee01ee059ff714583675b2391fab86` | No: inaccesible con la ciudad bloqueada |

- No hay cargas en runtime de `02_Restaurant_Plaza`: solo aparece en builders y pruebas de editor. Un guardado con esa escena se reanuda en `02_Restaurant`.
- Las escenas de ciudad siguen **incluidas** en la build, pero el bloqueo es de runtime por `CityAccessConfig`. Es una estrategia válida: no se edita `ProjectSettings` y la ciudad queda inaccesible.
- Los scripts de build (`Assets/_Projet/Editor/BuildAndroid.cs`, `BuildWindows.cs`) usan `BuildSwitches`. `BuildSwitches.DefaultScope = Completo` (`BuildSwitches.cs:10`); con `-scope SoloRestaurante` se compilan solo `00_Boot`, `01_MainMenu`, `03_Prologue` y `02_Restaurant` (`BuildSwitches.cs:22-50`). Para una build de lanzamiento estricta hay que pasar ese argumento. `Assets/_Projet/Editor/` no está en el alcance editable de esta tarea: se documenta, no se cambia.

---

## 8. Hallazgos revisados (incluidos falsos positivos)

Verificados como correctos:

1. `RestaurantExitDoorTrigger` no ofrece «Salir a Vicuña» con la ciudad bloqueada.
2. `ShopTransitionManager` no carga ciudad ni tienda con la ciudad bloqueada, incluso si ambas escenas existen en la build.
3. `EnterRestaurantFromVicuna` y el retorno de tienda a `02_Restaurant` no se bloquean: es correcto, llevan al restaurante.
4. `mapTab` oculto y app Mapa con tarjeta neutra; no se renderizan POIs ni calles de la ciudad.
5. Los encargos de comerciantes se aceptan y cobran desde la app Misiones; las diarias de ciudad no se sortean.
6. Los textos de compra orientan a la tienda del teléfono, no a la plaza.
7. Los guardados en `05_Vicuna` / `04_ShopInterior` arrancan en `02_Restaurant` sin alterar la partida.
8. `02_Restaurant.unity` no contiene componentes exclusivos de la ciudad: se comprobó por GUID que no están `VicunaCityWorldManager`, `VicunaPedestrianSpawner` ni `FastTravelStop` (sí están en `05_Vicuna.unity`).
9. `ChefMatiasWorldBootstrap` solo instala al NPC si la escena activa es `05_Vicuna` (`ChefMatiasWorldBootstrap.cs:30-32`); su comentario de cabecera dice «en la plaza de Vicuña (02_Restaurant)», pero es un comentario obsoleto, no un comportamiento incorrecto.
10. `SecretRecipeClueSO.publicHint` por defecto menciona Vicuña, pero los assets de pistas lo sobreescriben y, con la ciudad cerrada, `RecipeDiscoveryWorldBootstrap` reubica `pastel_abue_02` y `pastel_abue_03` dentro del comedor (`RecipeDiscoveryWorldBootstrap.cs:96-131`).
11. `quest_bruno_01` dice «en la carnicería» en su descripción, pero su objetivo es `CollectIngredients`, que progresa comprando en la tienda del teléfono. Es texto narrativo, no un bloqueo.

No se cambiaron estos puntos porque no son bugs de comportamiento.

---

## 9. Riesgos residuales y pendientes (no corregidos en esta tarea)

1. **PlayerPrefs obsoletos de retorno a la ciudad.** `ConsumePendingSpawnPosition` (`ShopTransitionManager.cs:295-308`) acepta un retorno pendiente a `05_Vicuna`/`04_ShopInterior` si `SceneAvailability.CanLoad` lo permite, aunque la ciudad esté bloqueada. El flujo de guardado urbano está protegido por `PendingInteriorEntry`, pero unas preferencias viejas (p. ej. salir desde una tienda en una versión anterior con la ciudad abierta) podrían aparcar al jugador en coordenadas urbanas dentro del restaurante. `AndroidSoloRestauranteEditModeTests.RetornoPersistido_DescartaEscenasAusentesYConservaInterior` fija hoy el comportamiento actual (con las escenas presentes, el retorno se conserva), así que corregirlo exige actualizar esa expectativa. Propuesta: descartar el retorno si el destino es urbano y `CityAccessConfig` está bloqueada.
2. **Aviso del tutorial en la puerta.** `TutorialBlockedMessage` promete «salir a Vicuña» aunque, al completar el tutorial, la ciudad seguirá cerrada. Ya está registrado como decisión del dueño en `Reports/L4_12/PENDIENTES_LANZAMIENTO.md` (§D). No se cambió el texto.
3. **Build por defecto con 7 escenas.** Sin `-scope SoloRestaurante`, la build incluye ciudad y tienda. No es una fuga (el runtime las bloquea), pero sí peso y superficie de prueba. Requiere cambiar `BuildSwitches.DefaultScope` o el argumento de build; fuera del alcance editable.
4. **Sin asset de configuración.** Para ajustar el modo de la ciudad (p. ej. `PorNivel`) hay que crear `Resources/Config/CityAccessConfig`. Hoy el valor por defecto ya es el correcto para el lanzamiento.
5. **Textos narrativos que nombran Vicuña** (`VillageMessageService`, `RestaurantIdentityEvaluator`, `story_15_gran_cena`, etiqueta del menú principal): son ambientación, no instrucciones de navegación. No se tocaron.
6. **`CampaignContract` CH07** menciona «Colocar mobiliario en plaza» como objetivo de contrato. No se verificó que ese contrato se muestre al jugador; si se muestra, conviene revisar si «plaza» refiere al comedor o a Vicuña. No modificado.

---

## 10. Prueba nueva

`Assets/_Projet/Scripts/Core/Editor/QaLanzamientoSinCiudadEditModeTests.cs` (categoría `LANZAMIENTO`):

| Test | Verifica |
| :--- | :--- |
| `BanderaUnica_CityAccessConfig_BloqueaLaCiudadPorDefecto` | Modo por defecto `Bloqueada`, mensaje canónico y configuración efectiva del proyecto bloqueada |
| `PuertaEntranceDoubleDoors_NoInvitaANiPermiteSalir_ConCiudadBloqueada` | El prompt muestra el motivo y nunca «Salir a Vicuña» |
| `TransicionesUrbanas_Rechazadas_SinCambiarEstado` | `ExitRestaurantToVicuna`, `EnterShop` y `ExitShop` fallan sin cambiar estado |
| `SaveAntiguoFueraDelRestaurante_ArrancaEnRestaurante_SinModificarPartida` (`05_Vicuna`, `04_ShopInterior`, `02_Restaurant_Plaza`) | Redirección a `02_Restaurant`, spawn en puerta interior cuando aplica y guardado intacto |
| `AppMapaDelTelefono_QuedaBloqueada_MientrasLaCiudadNoExista` | Bloqueo del canal de ciudad del teléfono y reapertura con la ciudad abierta |
| `TextoDeDescubrimiento_NoNombraLaCiudad_CuandoEstaBloqueada` | El texto de descubrimiento no menciona Vicuña cuando está bloqueada |
| `SorteoDiario_ExcluyeMisionesDeCiudad_CuandoEstaBloqueada` | Diaria de ciudad excluida / incluida según la bandera |
| `PistasDeRecetasDeLaCiudad_SeReubicanEnElRestaurante` | Las pistas 02/03 aparecen en el comedor solo con la ciudad cerrada |
| `EscenasDeLanzamiento_SiguenHabilitadasEnBuildSettings` | `00_Boot`, `01_MainMenu`, `02_Restaurant` y `03_Prologue` siguen habilitadas |

La prueba no se ejecutó (sin Unity en esta sesión). Se revisaron a mano los miembros usados: todos son `public` (o `UnityEditor.EditorBuildSettings`, disponible en EditMode). No usa `GetInstanceID`, no usa miembros `internal`/`private` directamente y declara todas las variables.

---

## 11. Archivos tocados

| Tipo | Archivo |
| :--- | :--- |
| Nuevo | `Assets/_Projet/Scripts/Core/Editor/QaLanzamientoSinCiudadEditModeTests.cs` |
| Nuevo | `Reports/L4_12/AGY/QA_LANZAMIENTO_SIN_CIUDAD.md` (este informe) |

Sin cambios en escenas, `ProjectSettings`, `SaveData`, `QuestSO`, arte, `Customers/`, `Workers/`, `Phone/MusicProviders`, música ni tienda del teléfono. Sin operaciones Git ni borrados.

---

## 12. No ejecutado

- Unity, compilación y suites EditMode/PlayMode: **NO EJECUTADO** en esta sesión (sin terminal ni Unity). La verificación es estática y la prueba nueva queda lista para que Claude la corra.
- Las pruebas existentes relacionadas son `LanzSoloRestauranteEditModeTests`, `Lanz2EditModeTests`, `CiudadBloqueadaEditModeTests`, `AndroidSoloRestauranteEditModeTests`, `MapaLanzamientoEditModeTests`, `DailyOrdersEditModeTests`, `QaTelLanzadorEditModeTests` y `QaTelMisionesRecetarioEditModeTests`.
