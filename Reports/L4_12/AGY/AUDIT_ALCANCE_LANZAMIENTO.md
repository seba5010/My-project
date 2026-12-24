 # AUDIT_ALCANCE_LANZAMIENTO — Villa del Chef
 ## Auditoría de alcance de escenas y modos fuera de alcance en build de lanzamiento (L4_12 / AGY)

 **Proyecto:** Villa del Chef (`D:\escritorio\juego creado\My project`)
 **Alcance de lanzamiento definido (R37):** escenas de gameplay únicamente `02_Restaurant` y `03_Prologue` (Android y PC). Infraestructura de arranque: `00_Boot` + `01_MainMenu`.
 **Escenas FUERA de alcance de lanzamiento:** `04_ShopInterior`, `05_Vicuna` (y `02_Restaurant_Plaza`, sin uso de producción identificado).
 **Modo fuera de alcance:** Chef VS Chef (arena competitiva) — debe permanecer bloqueado hasta certificación 100% de jugabilidad base (R35).
 **Restricción de esta auditoría:** solo lectura de código y configuración. No se modifica ningún archivo del repositorio.

 ---

 ## Metodología
 Revisión estática de: `ProjectSettings/EditorBuildSettings.asset`, `SceneAvailability.cs`, `CityAccessConfig.cs`, `RestaurantExitDoorTrigger.cs`, `ShopTransitionManager.cs`, `SaveManager.cs` (`GetTargetGameplayScene`), `MainMenuController.cs` (`CanLoadScene`), `PrologueController.cs` / `PrologueVisualController.cs`, `QuestManager.cs`, `TutorialManager.cs`, `ChefVsChefController.cs`, `PhoneUIController.Multijugador.cs`, y búsqueda de `LoadScene`/`LoadSceneAsync` sobre escenas de ciudad/tienda. Se verificó existencia de `CityAccessConfig.asset` en `Resources`.

 ---

 ## Hallazgos

 ### H-01 — Escenas fuera de alcance habilitadas en Build Settings (ALTA)

 **Archivo:línea:** `ProjectSettings/EditorBuildSettings.asset:23-28`
 **Estado:** Presente. Todas las escenas registradas están con `enabled: 1`, incluyendo `04_ShopInterior.unity` (líneas 23-25) y `05_Vicuna.unity` (líneas 26-28), además de `02_Restaurant_Plaza.unity` (líneas 20-22) sin rol de lanzamiento identificado.
 **Severidad:** Alta
 **Impacto:** `SceneAvailability.CanLoad("05_Vicuna")` y `SceneAvailability.CanLoad("04_ShopInterior")` devuelven `true` en runtime (Editor: `EditorBuildSettings.scenes`; runtime: `Application.CanStreamedLevelBeLoaded`), por lo que el cerrojo de disponibilidad de escena de `RestaurantExitDoorTrigger.TryExitToVicuna` (`RestaurantExitDoorTrigger.cs:125-130`), `ShopTransitionManager.CanEnterUrbanScene` (`ShopTransitionManager.cs:321-332`) y la reanudación de partida en `SaveManager.GetTargetGameplayScene` (`SaveManager.cs:1391-1392`) quedan **sin efecto a nivel de build**. La única protección real que queda es el valor por defecto de código de `CityAccessConfig` (`mode = Bloqueada`), que no es una configuración de build y puede revertirse si se agrega el asset o se cambia el default.
 **Corrección sugerida:** Establecer `enabled: 0` para `04_ShopInterior.unity`, `05_Vicuna.unity` y `02_Restaurant_Plaza.unity` en `EditorBuildSettings.asset` (Build Settings), dejando habilitadas solo `00_Boot`, `01_MainMenu`, `02_Restaurant`, `03_Prologue`. Con esto `CanLoad` rechaza las escenas fuera de alcance y todos los gates de transición se cierran por configuración de build, no solo por código.

 ### H-02 — Activación del modo Chef VS Chef desde la UI del teléfono en cualquier build (MEDIA)

 **Archivo:línea:** `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs:63-78`; `Assets/_Projet/Scripts/Network/Modes/ChefVsChefController.cs:31-32`
 **Estado:** Presente. La vista Multijugador del teléfono muestra la tarjeta "Modo Chef VS Chef (Arena Simétrica)". Cuando el modo está bloqueado, el botón "ACTIVAR PRUEBA VS" ejecuta `ChefVsChefController.QaPlaytestUnlockEnabled = true` (línea 72) y tras activarlo el botón pasa a "INICIAR ARENA VS" → `ArenaVsRuntimeZone.LaunchIsolatedArena()` (línea 77). `QaPlaytestUnlockEnabled` es una propiedad estática pública con default `false` (línea 31 de `ChefVsChefController.cs`) y `IsVsModeUnlocked` devuelve su valor (línea 32). El desbloqueo persiste solo en memoria de la sesión, pero un jugador puede activarlo desde el teléfono sin tocar `SaveData`.
 **Severidad:** Media
 **Impacto:** El modo competitivo VS — que debe permanecer bloqueado hasta que la jugabilidad base esté 100% certificada (R35) — queda habilitable por el jugador en un build de lanzamiento. La arena es aislada y no toca la partida principal (R35), pero su activación infringe el gating definido y expone funcionalidad no certificada en Android/PC.
 **Corrección sugerida:** Ocultar o deshabilitar la tarjeta de activación ("ACTIVAR PRUEBA VS") en builds de lanzamiento; permitir el unlock solo en compilaciones QA/debajo de una bandera de canal de compilación. Mantener `QaPlaytestUnlockEnabled = false` por defecto y no exponer su activación en la UI de lanzamiento.

 ### H-03 — Reanudación de partida directamente en escena fuera de alcance (MEDIA)

 **Archivo:línea:** `Assets/_Projet/Scripts/Save/SaveManager.cs:1391-1392`
 **Estado:** Presente. `GetTargetGameplayScene()` devuelve `"05_Vicuna"` cuando `currentSaveData.currentSceneName` es `"05_Vicuna"` y `SceneAvailability.CanLoad("05_Vicuna")` es verdadero. El redirect de protección (líneas 1381-1384) solo aplica cuando `!CityAccessConfig.IsCityAccessAllowed(out _)`; si el acceso a la ciudad estuviera permitido, una partida guardada en `05_Vicuna` se relanzaría directamente en la escena de ciudad (fuera de alcance).
 **Severidad:** Media
 **Impacto:** Con H-01 sin corregir (`CanLoad("05_Vicuna") == true`), el flujo "Continuar partida" puede iniciar el juego en `05_Vicuna`, saltándose `02_Restaurant`/`03_Prologue`.
 **Corrección sugerida:** Aplicar lista blanca de escenas de reanudación en `GetTargetGameplayScene` (solo `02_Restaurant` y `03_Prologue` como destinos de juego; `01_MainMenu` como menú). Esta corrección se refuerza automáticamente al aplicar H-01 (con `05_Vicuna` deshabilitada en Build Settings, `CanLoad` retorna `false` y el método cae en el retorno por defecto `"02_Restaurant"`).

 ### H-04 — No existe asset de configuración de acceso a ciudad; el cerrojo es solo un default de código (BAJA)

 **Archivo:línea:** `Assets/_Projet/Scripts/Core/CityAccessConfig.cs` (default `mode = Bloqueada`); búsqueda en `Assets/_Projet/Resources/**/CityAccessConfig.asset` — no encontrado.
 **Estado:** Verificado: no hay `CityAccessConfig.asset` en `Resources`, por lo que en runtime se usa el valor por defecto de código (`Bloqueada`) y `IsCityAccessAllowed` deniega el acceso. `RestaurantExitDoorTrigger.IsCityAccessAllowed` (`RestaurantExitDoorTrigger.cs:72-82`) encadena: tutorial completado → `CityAccessConfig` → `SceneAvailability.CanLoad`.
 **Severidad:** Baja
 **Impacto:** La protección contra carga de `05_Vicuna`/`04_ShopInterior` depende de un default de código, no de un asset de configuración versionado ni de la configuración de build. Si alguien agrega el asset con modo permitido o cambia el default, los gates de transición se abren automáticamente porque las escenas están habilitadas en Build Settings (H-01).
 **Corrección sugerida:** Crear `Assets/_Projet/Resources/Config/CityAccessConfig.asset` con `mode = Bloqueada` como defensa en profundidad versionada, y aplicar H-01 para que el rechazo no dependa únicamente del código.

 ---

 ## Controles existentes verificados (efectivos mientras H-01/H-04 no se vean comprometidos)

 | Control | Archivo:línea | Función |
 |---|---|---|
 | Bloqueo de salida por tutorial | `RestaurantExitDoorTrigger.cs:54-68`, `72-82` | `IsExitAllowedByTutorial` impide salir mientras el tutorial esté activo. |
 | Bloqueo por configuración de ciudad | `RestaurantExitDoorTrigger.cs:118-122`; `ShopTransitionManager.cs:321-332` | `IsCityAccessAllowed` deniega entrada/salida urbana cuando `CityAccessConfig` está bloqueado. |
 | Bloqueo por disponibilidad de escena | `RestaurantExitDoorTrigger.cs:125-130`; `ShopTransitionManager.cs:323` | `SceneAvailability.CanLoad(CitySceneName/ShopInteriorSceneName)` — **inutile si las escenas están habilitadas en build (H-01)**. |
 | Redirect de partida no-restaurante | `SaveManager.cs:1381-1384` | Si la escena guardada no es de restaurante y la ciudad está cerrada, redirige a `02_Restaurant`. |
 | Rechazo de partida VS bloqueada | `ChefVsChefController.cs:82-89` | `TryStartMatch` rechaza si `!IsVsModeUnlocked`. |
 | Menú principal sin destinos de ciudad | `MainMenuController.cs:416-423` | Usa `SceneAvailability.GetInitialGameplayScene()` (`03_Prologue` o `02_Restaurant`). |
 | Prólogo sin destinos de ciudad | `PrologueController.cs:1359-1384`; `PrologueVisualController.cs:260-297` | Destinos y respaldos solo dentro del alcance (`02_Restaurant`, `01_MainMenu`). |
 | Misiones/tutorial sin carga directa de ciudad | `QuestManager.cs:1733` (referencia documental); `TutorialManager.cs` (sin coincidencias) | No se encontró flujo que cargue `05_Vicuna` ni `04_ShopInterior` al completar tutorial o misiones. |

 ---

 ## Conclusión

 Los cerrojos de código existen (tutorial, `CityAccessConfig`, `SceneAvailability.CanLoad`), pero la configuración de build invalida la defensa de disponibilidad de escena: `04_ShopInterior` y `05_Vicuna` están habilitadas en `EditorBuildSettings.asset`, por lo que `CanLoad` las reporta como cargables en runtime. El único cerrojo efectivo en un build de lanzamiento es el default de código de `CityAccessConfig` (modo `Bloqueada` sin asset en `Resources`), además de la posibilidad de activar el modo VS desde el teléfono (H-02).

 **Recomendación principal:** aplicar H-01 (deshabilitar escenas fuera de alcance en Build Settings), lo que a su vez neutraliza H-03; aplicar H-02 (quitar activación de VS de la UI de lanzamiento); y aplicar H-04 (asset de `CityAccessConfig` versionado con modo `Bloqueada`) como defensa en profundidad.

 ---

 *Informe generado por revisión estática de repositorio. No se modificaron archivos ni se ejecutó git ni build.*
