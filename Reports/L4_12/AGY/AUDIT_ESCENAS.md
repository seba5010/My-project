# Auditoría de Escenas y Transiciones (R37) — Villa del Chef

- **Fecha:** 2026-12-21
- **Modo:** Solo lectura. No se ejecutó Unity ni se modificó ningún archivo del proyecto. El único archivo escrito es este informe.
- **Alcance:** `ShopTransitionManager`, `RestaurantExitDoorTrigger`, `RestaurantDoorTrigger`, `TutorialManager`, `RestaurantBootstrap`, `SaveData` (`currentSceneName`, `hasExteriorPosition`, `exteriorPosX..Z`), `SaveManager` (consumo de esos campos), `CityAccessConfig`, `ShopInteriorController`, `PauseMenuUI`, `PhoneUIController`, `MainMenuController`/`PrologueVisualController` (rutas de carga) y `ProjectSettings/EditorBuildSettings.asset`.
- **Evidencia:** análisis estático de código C#, escenas YAML, archivos `.meta` y `ProjectSettings`. Sin ejecución de PlayMode ni de tests.

## Resumen de veredictos

| Requisito | Resultado |
|---|---|
| Salida por `Entrance_DoubleDoors` bloqueada mientras el tutorial no termine | **CUMPLE** |
| Salida bloqueada además mientras la ciudad esté «Próximamente» | **CUMPLE** |
| Save con `currentSceneName = 05_Vicuna` o `04_ShopInterior` arranca en `02_Restaurant` si la ciudad está bloqueada | **CUMPLE la selección de escena; PARCIAL por la posición de aparición (H-01)** |
| Fallo de carga sin pantalla negra, sin `Time.timeScale` detenido, sin teléfono/input bloqueado | **PARCIAL** (H-03 y H-04; `Time.timeScale` y teléfono verificados sin hallazgo) |
| Reloj, misiones y economía sin duplicarse al cambiar de escena | **SIN HALLAZGO DEMOSTRABLE** |
| `EditorBuildSettings` contiene las escenas necesarias | **CUMPLE hoy**; regresión latente en H-05 |

## 1. Veredicto por requisito

### 1.1. Bloqueo de salida por tutorial (Entrance_DoubleDoors)

**Cumple.**

- Cableado real de la escena: `Entrance_DoubleDoors` está en `Assets/_Projet/Scenes/02_Restaurant.unity:2450-2623`, con `BoxCollider2D` en modo trigger (`m_IsTrigger: 1`, línea 2593) y el componente `RestaurantExitDoorTrigger` (GUID `5420d836ab2ebf140a86823031b152b1`, línea 2618).
- Mensaje exacto requerido: `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs:19`
  `public const string TutorialBlockedMessage = "Termina el tutorial para salir a Vicuña";`
- Orden de comprobaciones: `RestaurantExitDoorTrigger.cs:76-91` (`IsCityAccessAllowed`): primero tutorial (`54-69`), después `CityAccessConfig` (`84`).
- Ambas vías de salida pasan por el filtro: `OnTriggerEnter2D` (`98-103`) e `Interact` (`93-96`) llaman a `TryExitToVicuna` (`109-134`), que valida en `113` y `118`.
- `TutorialManager.cs:74-97` toma la partida guardada como autoridad (`tutorialCompleted`/`tutorialStep`); `262-278` cierra el tutorial.
- `RestaurantBootstrap.cs:1822-1841` asegura el componente en runtime **solo si falta**, por lo que no duplica el de la escena.
- Cobertura existente: `Assets/_Projet/Scripts/Core/Editor/LanzSoloRestauranteEditModeTests.cs:152-180` y `SceneSplitR1EditModeTests.cs:217-249`.
- Matiz: el `BoxCollider2D` es trigger, de modo que el bloqueo es de la **transición de escena**, no del movimiento físico del jugador.

### 1.2. Bloqueo mientras la ciudad está «Próximamente»

**Cumple.**

- `CityAccessConfig.cs:40`: el modo por defecto es `CityAccessMode.Bloqueada`.
- `CityAccessConfig.cs:55-75`: se carga `Resources/Config/CityAccessConfig`; si no existe, se usa una instancia por defecto. En el repositorio **no existe** ningún asset `CityAccessConfig` (búsqueda en todo `Assets/` solo devuelve el `.cs` y su `.meta`), por lo que rige el valor por defecto bloqueado.
- `CityAccessConfig.cs:86-105`: en modo bloqueado devuelve `false` con `BlockedMessage`; `108-111` es el atajo estático.
- `RestaurantExitDoorTrigger.cs:84-87` aplica ese chequeo después del tutorial. Con el tutorial completo, el aviso mostrado es el de la ciudad (`CityAccessConfig.cs:36`: «La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!»), no literalmente la palabra «Próximamente».
- Cobertura: `LanzSoloRestauranteEditModeTests.cs:152-180` (ciudad bloqueada incluso con tutorial completo).
- No se encontró otra entrada a la ciudad en runtime: la única llamada a `ExitRestaurantToVicuna` es la puerta (`RestaurantExitDoorTrigger.cs:133`), y no hay `LoadScene` hacia `05_Vicuna` en la UI del teléfono.

### 1.3. Save con `currentSceneName = 05_Vicuna` o `04_ShopInterior`

**Cumple en la selección de escena; parcial en la posición de aparición (H-01).**

- `SaveManager.cs:1158-1174` (`GetTargetGameplayScene`): si la partida no ha comenzado o el prólogo no está completo, va a `03_Prologue`; `05_Vicuna` solo se devuelve si `CityAccessConfig.IsCityAccessible` lo permite; cualquier otro valor (incluido `04_ShopInterior`, que no coincide con ninguna rama) cae en `02_Restaurant` (línea 1173).
- `SaveData.cs:609-610`: saves antiguos sin el campo normalizan `currentSceneName` a cadena vacía, de modo que también arrancan en el restaurante.
- La posición exterior del `SaveData` no se consume dentro del restaurante: `ShopTransitionManager.cs:289-294` solo la usa cuando la escena activa es `05_Vicuna`.
- Cobertura: `SceneSplitR1EditModeTests.cs:251-298` (save legacy y save con `05_Vicuna` bloqueada).
- **Excepción demostrable:** la posición pendiente guardada en `PlayerPrefs` (`HasReturnPosition`) sí se consume en `02_Restaurant` sin comprobar la escena (H-01).
- Nota: el juego nunca escribe `04_ShopInterior` en `currentSceneName` (`ShopTransitionManager.cs:175-192` solo sincroniza `02_Restaurant` y `05_Vicuna`); el escenario es posible solo con saves externos o de versiones futuras, y aun así la selección de escena es correcta.

### 1.4. Fallo al cargar una escena: pantalla negra, tiempo, teléfono e input

**Parcial.**

- **Pantalla negra:** la ruta del menú principal sí se recupera (`MainMenuController.cs:379-394` captura la excepción y vuelve a fundir desde negro con `MainMenuVisualController.cs:380-402`). La ruta del prólogo **no** se recupera: `PrologueVisualController.cs:115-139` funde a negro y ejecuta `SceneManager.LoadScene` sin `try/catch` (H-03). Las transiciones de tienda/ciudad no usan fade, por lo que no generan pantalla negra.
- **Tiempo detenido:** sin hallazgo demostrable. El único escritor de `Time.timeScale = 0` en runtime es `PauseMenuUI.cs:660-668`; se restaura en `OnDestroy` (`99-103`) y en las salidas explícitas (`674`, `684`, `707`). `PauseMenuUI` es local a la escena (se crea por escena en `74-81`, sin `DontDestroyOnLoad`), así que una descarga de escena ejecuta su `OnDestroy`.
- **Teléfono bloqueado:** sin hallazgo demostrable. `BlocksWorldInput` es estado de instancia (`PhoneUIController.cs:1149`), el canvas y el controlador son de escena (`997-1047`, `237-250`) y `active` se limpia en `OnDestroy` (`366-370`). No hay flag estático que sobreviva al cambio de escena.
- **Input bloqueado:** excepción en H-04 (canvas ajenos suspendidos en la tienda que no se restauran si falla la salida). Fuera de eso, `UIInputFocusGuard` depende del `EventSystem` vivo de la escena (no guarda selección estática).

### 1.5. Reloj, misiones y economía: ¿duplicados al cambiar de escena?

**Sin hallazgo demostrable.**

- **Reloj:** `WorldClockManager.cs:64-75` es singleton con `DontDestroyOnLoad` y destruye duplicados; `RestaurantBootstrap.cs:443-447` solo lo crea si `FindAnyObjectByType` no encuentra ninguno. No está horneado en `02_Restaurant.unity` ni en `05_Vicuna.unity` (GUID `cd23f5c13ade37e42b03c1e29aa4971e`: 0 coincidencias en ambas escenas), por lo que existe una sola instancia persistente. No se suscribe a eventos estáticos (solo los emite, `WorldClockManager.cs:107-121`).
- **Misiones:** `QuestManager.cs:158-168` es singleton por escena; se suscribe con `-=` seguido de `+=` (`180-187`, idempotente) y se da de baja en `OnDestroy` (`210-219`). Está horneado en el objeto compartido `--- GAME SYSTEMS ---` de `02_Restaurant` (`02_Restaurant.unity:14704`) y el bootstrap lo crea en la ciudad si falta. Con cargas en modo Single, la escena anterior se descarga antes de inicializar la nueva, por lo que no coexisten dos instancias.
- **Economía:** `EconomyManager.cs:39-50` y `156-175` resuelven el singleton usando el campo privado `_instance` para no destruir el `GameObject` compartido; `177-186` restaura monedas y reputación desde `SaveManager.CurrentSave` en `Start`. No se suscribe a eventos estáticos.
- **Eventos estáticos:** `GameEvents.cs:9-30` recorre `GetInvocationList()`, omite suscriptores `UnityEngine.Object` destruidos y aísla cada llamada con `try/catch`.
- Observación (no duplicación): `04_ShopInterior` no tiene `QuestManager` horneado ni lo crea `ShopInteriorController.cs:195-238`. No se pudo demostrar que allí se emita progreso de misión que se pierda: las compras usan `SpendCoins`, que no emite `OnQuestProgressMade`.

### 1.6. EditorBuildSettings

**Cumple hoy (regresión latente H-05).**

`ProjectSettings/EditorBuildSettings.asset:7-28` contiene, en orden:

| # | Escena | GUID | ¿Coincide con el `.unity.meta`? |
|---|---|---|---|
| 0 | `00_Boot` | `5b01ffa4d3f89b2499d5ae414815eb8a` | Sí |
| 1 | `01_MainMenu` | `c93a5bd3738489845acf5de33c155c34` | Sí |
| 2 | `02_Restaurant` | `7e8863eefe74a86489418a66fb7b3b6e` | Sí |
| 3 | `03_Prologue` | `9afc514fb5f371e418dbf3219e955a15` | Sí |
| 4 | `02_Restaurant_Plaza` | `f165e67f5fc78ef4aa68a3038dafbd51` | Sí |
| 5 | `04_ShopInterior` | `6c5b4a392817263544abcdef04010203` | Sí |
| 6 | `05_Vicuna` | `e3ee01ee059ff714583675b2391fab86` | Sí |

Todas las escenas que el código carga en runtime están presentes: `01_MainMenu` (`BootManager.cs:11`, `PauseMenuUI.cs:686`), `02_Restaurant` (`PrologueController.cs:61`, `ShopTransitionManager.cs:18`), `03_Prologue` (`MainMenuController.cs:360-362`, `SaveManager.cs:1160-1163`), `04_ShopInterior` (`ShopTransitionManager.cs:20`) y `05_Vicuna` (`ShopTransitionManager.cs:19`). `00_Boot` es la primera.

`02_Restaurant_Plaza` es una escena legacy que no se carga en runtime (solo la referencian editores y tests); su presencia no rompe nada, aunque aumenta el build.

## 2. Hallazgos

### H-01 [Media] La posición de retorno pendiente se consume sin validar la escena activa

**Archivo:línea**
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:280-287` (`ConsumePendingSpawnPosition`, primera rama).
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:763-768` y `838-847` (aplica la posición en `02_Restaurant`).
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:316-317` (`EnterShop` guarda `ReturnPosition` y `HasReturnPosition = true`).
- `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs:1273-1300` (la tienda fija su propio spawn y nunca consume la posición pendiente).

**Escenario concreto**
1. En una sesión con la ciudad abierta, el jugador entra a una tienda de `05_Vicuna` (`ShopDoorTrigger.cs:104-107` → `EnterShop`). Queda `VDC_ShopHasReturn = 1` con la posición exterior de la tienda.
2. El jugador cierra el juego dentro de la tienda. `currentSceneName` sigue siendo `05_Vicuna` (la tienda no lo sincroniza) y `OnApplicationPause/Quit` persiste (`SaveManager.cs:308-343`).
3. En el siguiente arranque la ciudad está bloqueada («Próximamente»): `GetTargetGameplayScene` devuelve `02_Restaurant` (`SaveManager.cs:1165-1173`).
4. `RestaurantBootstrap` consume la posición pendiente de la tienda/ciudad y teletransporta al jugador a coordenadas exteriores (por ejemplo, la fachada de la tienda en `Y ≈ 21`) dentro de `02_Restaurant`.

**Impacto**
El jugador aparece fuera de la huella del restaurante (paredes norte/`WorldBounds`), fuera de cámara o atrapado entre colisionadores. La posición pendiente se consume en ese momento, por lo que el estado correcto se pierde. Afecta también a cualquier sesión que haya fallado una carga después de escribir la posición (ver H-02).

**Evidencia adicional**
- No hay ninguna otra llamada a `ConsumePendingSpawnPosition` en runtime (solo `RestaurantBootstrap` y el helper `RestorePlayerExteriorPosition`, que no se usa en juego).
- `SceneSplitR1EditModeTests.cs:192-215` prueba el ida y vuelta solo con la escena correcta; no cubre el caso de escena activa distinta a la posición pendiente.

### H-02 [Media] El estado de transición se persiste antes de cargar la escena y no se revierte si la carga falla

**Archivo:línea**
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:254-262` (`PrepareTransitionToCity`) y `267-274` (`PrepareTransitionToRestaurant`).
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:316-319` (`EnterShop`), `376-389` (`ExitRestaurantToVicuna`), `403-416` (`EnterRestaurantFromVicuna`).
- Los `catch` solo restauran `IsTransitioning`: `ShopTransitionManager.cs:327-332`, `357-362`, `384-389`, `411-416`.

**Escenario concreto**
`05_Vicuna` o `04_ShopInterior` no está en Build Settings (posible tras H-05) o la escena está corrupta. El jugador intenta salir del restaurante, entrar a una tienda o volver del edificio. `SceneManager.LoadScene` lanza `ArgumentException`, se captura y el jugador permanece en la escena actual, **pero** ya se escribieron:
- `SaveData.currentSceneName` con la escena destino (y `MarkDirty`),
- `ReturnSceneName`/`ReturnPosition`/`HasReturnPosition` en `PlayerPrefs`,
- `SaveData.hasExteriorPosition`/`exteriorPosX..Z`.

Al guardar (autosave, pausa o cierre) ese estado inconsistente queda en disco. En el siguiente arranque:
- si la ciudad está abierta, se carga `05_Vicuna` aunque el jugador estaba en el restaurante;
- si está bloqueada, se consume la posición pendiente en `02_Restaurant` (H-01).

**Impacto**
Persistencia de una escena que nunca se cargó y spawn incorrecto en la siguiente sesión. No produce pantalla negra por sí mismo (la carga es síncrona y falla con excepción controlada), pero deja el estado del jugador corrupto.

### H-03 [Baja] El fundido a negro del Prólogo no se recupera si la carga falla

**Archivo:línea**
- `Assets/_Projet/Scripts/UI/PrologueVisualController.cs:115-139` (`TransitionToScene` → `FadeToBlackAndLoadRoutine`): tras el fundido a negro ejecuta `SceneManager.LoadScene(sceneName)` sin `try/catch` ni fundido de vuelta.
- `Assets/_Projet/Scripts/UI/PrologueController.cs:546-575` valida datos antes, pero no el resultado de la carga.

**Escenario concreto**
El jugador confirma la entrada al restaurante desde el prólogo y `02_Restaurant` no está disponible (Build Settings regresados por H-05, escena corrupta o error de carga). La excepción corta la corrutina con el overlay negro activo y sin listener de recuperación.

**Impacto**
Pantalla negra permanente dentro del prólogo: no hay botón ni fundido posterior. Contraste: la ruta equivalente del menú principal sí se recupera (`MainMenuController.cs:379-394`).

### H-04 [Baja] Los canvas suspendidos de la tienda no se restauran si la salida falla

**Archivo:línea**
- `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs:58` (lista estática `SuspendedCanvases`), `88-125` (suspensión), `73-86` (restauración), `1351` (suspensión al construir la UI de la tienda).
- `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs:159-170` (solo restaura en carga de `02_Restaurant`/`05_Vicuna`) y `335-363` (`ExitShop`, catch que no restaura canvas).
- `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs:1611-1629` (`ShopExitDoorTrigger`).

**Escenario concreto**
El jugador está en `04_ShopInterior` y pulsa «Salir a Villa» cuando `05_Vicuna` no está en Build Settings. `ExitShop` captura la excepción y se queda en la tienda, pero los canvas ajenos (HUD, teléfono si persistiera, pizarra de comandas, textos flotantes) siguen con `Canvas.enabled = false` y sus `GraphicRaycaster` desactivados, porque la restauración solo ocurre en `sceneLoaded` de restaurante/ciudad.

**Impacto**
UI e interacción de esos canvas quedan inactivas indefinidamente. La tienda tiene su propio canvas, pero no tiene menú de pausa (`PauseMenuUI.cs:74-81` solo crea el menú en `02_Restaurant` y `05_Vicuna`), así que la única salida es la propia puerta de la tienda, que seguirá fallando mientras el destino no exista.

### H-05 [Media] La herramienta «Setup ALL Scenes» sobrescribe EditorBuildSettings y elimina 04_ShopInterior y 05_Vicuna

**Archivo:línea**
- `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:429-430` (menú documentado en AGENTS §5).
- `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:447-454`:

```csharp
EditorBuildSettings.scenes = new[]
{
    new EditorBuildSettingsScene("Assets/_Projet/Scenes/00_Boot.unity", true),
    new EditorBuildSettingsScene("Assets/_Projet/Scenes/01_MainMenu.unity", true),
    new EditorBuildSettingsScene("Assets/_Projet/Scenes/02_Restaurant.unity", true),
    new EditorBuildSettingsScene("Assets/_Projet/Scenes/03_Prologue.unity", true)
};
```

**Escenario concreto**
Un desarrollador ejecuta `Tools > Villa del Chef > Setup ALL Scenes (Boot, Menu, Restaurant, Prologue)` con las escenas ya integradas. La lista queda reducida a 4 escenas y desaparecen `04_ShopInterior` y `05_Vicuna`.

**Impacto**
A partir de ese momento:
- `Application.CanStreamedLevelBeLoaded("05_Vicuna")` es falso y el botón Continuar con la ciudad abierta no hace nada (`MainMenuController.cs:365-370`).
- Las transiciones restaurante ↔ ciudad ↔ tienda fallan (H-02, H-03, H-04).
- El asset actual **sí** está correcto; el hallazgo es una regresión de herramienta, no un fallo presente.

## 3. Verificaciones sin hallazgo (resumen de evidencia)

| Comprobación | Evidencia |
|---|---|
| La puerta de salida tiene el trigger y el componente en la escena real | `02_Restaurant.unity:2450-2623` |
| El mensaje exacto del tutorial | `RestaurantExitDoorTrigger.cs:19` |
| El orden tutorial → ciudad | `RestaurantExitDoorTrigger.cs:76-91` |
| Ciudad bloqueada por defecto y sin asset que la abra | `CityAccessConfig.cs:40,55-75,86-105`; búsqueda de assets `CityAccessConfig` sin resultados |
| Save con `05_Vicuna` bloqueada vuelve al restaurante | `SaveManager.cs:1165-1173`; `SceneSplitR1EditModeTests.cs:271-287` |
| Save legacy sin campos de escena | `SaveData.cs:609-610`; `SceneSplitR1EditModeTests.cs:252-269` |
| `04_ShopInterior` como `currentSceneName` | No coincide con ninguna rama de `GetTargetGameplayScene` → `02_Restaurant` (`SaveManager.cs:1173`) |
| Una sola instancia persistente del reloj | `WorldClockManager.cs:64-75`; `RestaurantBootstrap.cs:443-447`; GUID sin coincidencias en ambas escenas |
| Misiones: suscripción idempotente y baja en `OnDestroy` | `QuestManager.cs:180-187,210-219` |
| Economía: singleton seguro en objeto compartido y recarga desde save | `EconomyManager.cs:39-50,156-186`; `02_Restaurant.unity:14590,14817` |
| Aislamiento de excepciones en eventos estáticos | `GameEvents.cs:9-30` |
| `Time.timeScale` no queda en 0 | `PauseMenuUI.cs:99-103,660-687,704-713` (único escritor runtime) |
| Teléfono sin bloqueo residual | `PhoneUIController.cs:366-370,997-1047,1149` |
| Recuperación de pantalla negra en menú | `MainMenuController.cs:379-394`; `MainMenuVisualController.cs:354-402` |
| Build Settings completo hoy | `EditorBuildSettings.asset:7-28`, GUIDs verificados contra los `.unity.meta` |

## 4. Descartados (no demostrables en la configuración actual)

- **«ExitShop permite volver a la ciudad bloqueada»:** `ShopTransitionManager.ExitShop` (`335-363`) no consulta `CityAccessConfig`. Sin embargo, no hay tiendas en `02_Restaurant` (0 coincidencias de los GUID de `ShopDoorTrigger`/`VendorBuilding`, mientras que en `05_Vicuna` hay varias) y a la ciudad solo se entra si el bloqueo lo permite. No se demostró una ruta alcanzable con la ciudad en «Próximamente». Queda latente si en el futuro se entra a una tienda por otra vía.
- **«ShopTransitionManager duplica su suscripción a sceneLoaded»:** `ShopTransitionManager.cs:154-157` se suscribe en el constructor estático sin `-=`. El constructor estático se ejecuta una sola vez por dominio; con recarga de dominio habilitada (`ProjectSettings/EditorSettings.asset:29-30`, opciones 0 = sin desactivar recarga) no se puede demostrar una duplicación.
- **«El teléfono queda bloqueado tras un cambio de escena»:** no se pudo demostrar; `opened` es de instancia y el objeto del teléfono es de escena (ver 1.4).
- **«Time.timeScale queda detenido tras un cambio de escena»:** no se pudo demostrar; el único escritor runtime es `PauseMenuUI`, que restaura en `OnDestroy`.
- **«Dos CustomRadioManager duplican la radio»:** existen dos clases homónimas en namespaces distintos (`VillaDelChef.Phone` y `VillaDelChef.Narrative`, esta última para titulares de radio). Son singletons separados y no se pudo demostrar que ambos gestionen la misma reproducción. Es un riesgo de mantenimiento por el nombre, no un fallo demostrado.
- **«OrderBoardCanvas persiste y se duplica»:** `OrderBoardInitializer.cs:53-73` lo crea una sola vez con `DontDestroyOnLoad`, y `OrderBoardUI.cs:100-126` lo cierra al salir del restaurante. El comentario de `OrderBoardUI.cs:77` («No DontDestroyOnLoad») contradice el inicializador, pero no se demostró un efecto funcional adverso.
- **«02_Restaurant_Plaza en Build Settings es un error»:** es una escena legacy sin carga en runtime; no rompe nada. Solo es peso extra de build.

## 5. Limitaciones

- No se ejecutó Unity, PlayMode ni las suites de tests: los veredictos son de evidencia estática (código, escenas YAML, `.meta` y ProjectSettings).
- Las severidades combinan probabilidad y alcance: Alta/Media/Baja. H-01 y H-02 son condiciones de estado persistido que requieren una sesión previa con la ciudad abierta o una carga fallida; H-03, H-04 y H-05 son latentes hasta que ocurra el fallo de configuración que las dispara.
- Los números de línea corresponden a los archivos tal como están en el repositorio en la fecha de la auditoría.
