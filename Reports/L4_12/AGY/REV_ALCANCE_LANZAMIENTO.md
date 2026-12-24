# REV_ALCANCE_LANZAMIENTO

## Alcance revisado

- Cambio auditado (según informe de Codex): `PhoneUIController.Multijugador.cs` (gating VS en teléfono), lobby multijugador (gating VS/QA), `SaveManager.GetTargetGameplayScene()` (lista blanca de reanudación) y pruebas EditMode asociadas.
- Archivos inspeccionados: `Assets/_Projet/Scripts/UI/PhoneUIController.Multijugador.cs`, `Assets/_Projet/Scripts/Save/SaveManager.cs`, `Assets/_Projet/Scripts/Network/Modes/ChefVsChefController.cs`, `Assets/_Projet/Scripts/Network/Modes/ArenaVsRuntimeZone.cs`, `Assets/_Projet/Scripts/UI/Multiplayer/MultiplayerLobbyUI.cs`, `Assets/_Projet/Scripts/Network/MultiplayerManager.cs`, `Assets/_Projet/Scripts/Core/SceneAvailability.cs`, `Assets/_Projet/Scripts/Core/Editor/AlcanceLanzamientoEditModeTests.cs`, `Assets/_Projet/Scripts/Core/Editor/CoopKitchenFusionAndVsModeEditModeTests.cs`, `Assets/_Projet/Scripts/Core/Editor/PolishedWorldMultiplayerMapTests.cs`.
- Restricciones respetadas: no se ejecutó Unity, no se usó git commit/push/reset/checkout/clean/stash/add, no se borraron archivos, no se instalaron paquetes, no se tocó arte/escenas/`SaveData.cs`/`ProjectSettings`/fórmulas.

## Verificación de los riesgos solicitados

### 1) ¿Queda algún camino en versión jugador (no editor, no debug) para activar VS o lanzar la arena?

**Parcialmente bloqueado en UI, pero hay un bypass confirmado en runtime de red (no corregido por estar fuera de los archivos permitidos).**

- `ChefVsChefController.CanPlaytestVs => Application.isEditor || Debug.isDebugBuild;` (`Assets/_Projet/Scripts/Network/Modes/ChefVsChefController.cs:31`).
- `QaPlaytestUnlockEnabled` solo devuelve/acepta `true` cuando `CanPlaytestVs` es `true` (`ChefVsChefController.cs:33-37`). `IsVsModeUnlocked` depende de ese flag (`:38`). `TryStartMatch()` bloquea si no está desbloqueado (`:88-99`).
- Teléfono: si `!ChefVsChefController.CanPlaytestVs` muestra la tarjeta "Próximamente" sin botón y hace `return` (`PhoneUIController.Multijugador.cs:63-68`). Si está en QA, el botón solo habilita el flag o lanza la arena cuando ya está desbloqueado (`:70-85`). No hay camino de activación en build jugador.
- Lobby: el toggle QA solo se muestra con `CanPlaytestVs` (`MultiplayerLobbyUI.cs:616`), `OpenViewForMode`/`OnOpenModeViewClicked` bloquean VS si no está desbloqueado (`:822-850`), y el lanzamiento de arena solo ocurre dentro del caso VS cuando `IsVsModeUnlocked` (`:843-848`).

**Bug confirmado (pendiente, archivo no permitido por esta tarea):** `MultiplayerManager.ProcessPacket()` inicia VS directamente con `ChefVsChefController.Instance.StartMatch()` al recibir un `HelloHandshake` en modo `ChefVsChef` siendo Host (`Assets/_Projet/Scripts/Network/MultiplayerManager.cs:305-309`). `StartMatch()` no comprueba el candado (`ChefVsChefController.cs:101-108`); solo `TryStartMatch()` lo comprueba. Esto evita el gating de defensa en profundidad. Impacto real de jugador: requiere una sesión red/flujo que deje `ActiveMode == ChefVsChef` y un host procesando el handshake; no hay UI de jugador que lo active, pero el controlador de red sí puede forzar el estado `InMatch` saltándose el gate.

**Pendiente mínimo sugerido (no aplicado):** en `MultiplayerManager.cs:308` cambiar `chefVsChefControllerRef.StartMatch();` por `chefVsChefControllerRef.TryStartMatch(out _);`.

**También revisado:** `ArenaVsRuntimeZone.LaunchIsolatedArena()` no comprueba unlock; construye/teleporta a la arena y solo evita iniciar la partida si no está desbloqueada (`ArenaVsRuntimeZone.cs:35-83`). No encontré llamadas de runtime fuera de teléfono/lobby (ambas con gate) por búsqueda de referencias, pero es una guardia débil. Pendiente sugerido (no aplicado, archivo no listado): retornar `null`/no-op si `!ChefVsChefController.IsVsModeUnlocked` antes de `EnterArena()`.

### 2) ¿`QaPlaytestUnlockEnabled` puede quedar en `true` guardado de una sesión anterior?

**No confirmado como bug.**

- Es un campo estático privado en memoria (`ChefVsChefController.cs:32`), no se serializa en `SaveData`, no usa `PlayerPrefs` y no tiene persistencia en disco.
- El setter rechaza `true` cuando `CanPlaytestVs` es falso (`:36`). El getter además exige `CanPlaytestVs && qaPlaytestUnlockEnabled` (`:35`), por lo que incluso un valor estático residual no desbloquearía VS en build jugador (donde `CanPlaytestVs` es falso).
- En build jugador el proceso termina al cerrar el juego; no hay persistencia entre sesiones. Riesgo residual solo teórico/editor, no de jugador.

### 3) ¿La lista blanca rompe la intro (partida nueva debe ir a `03_Prologue`) o el menú?

**No confirmado como bug.**

- `GetTargetGameplayScene()` calcula `started` y redirige a restaurante solo cuando la partida está iniciada y la escena guardada es urbana/tienda (`IsNonRestaurantGameplayScene`: solo `05_Vicuna` y `04_ShopInterior`) (`SaveManager.cs:1461-1468`).
- Si no ha empezado o el prólogo no está completado, devuelve `03_Prologue` solo si `SceneAvailability.CanLoad("03_Prologue")`; si no, cae a `02_Restaurant` (`:1469-1472`). Esto conserva la intro en partida nueva y da fallback seguro cuando el prólogo no está disponible.
- `SceneAvailability.GetInitialGameplayScene()` mantiene el mismo criterio para arranque (`SceneAvailability.cs:10-13`). No vi una lista blanca que bloquee el menú; el menú no pasa por `GetTargetGameplayScene()`.
- Casos cubiertos por pruebas existentes: guardados urbanos/menú/prólogo completado/no completado y disponibilidad de prólogo (`AlcanceLanzamientoEditModeTests.cs`, `QaPrimerArranqueEditModeTests.cs`, `QaMenuOpcionesEditModeTests.cs`, `PrologoMejorasEditModeTests.cs`, `SceneSplitR1EditModeTests.cs`).

### 4) ¿Un save con `currentSceneName` vacío o `null` causa excepción?

**No confirmado como bug por inspección.**

- `IsNonRestaurantGameplayScene(null/empty)` devuelve `false` (`SaveManager.cs:1319-1324`), así que no hay acceso a miembros de la cadena.
- `GetTargetGameplayScene()` usa `currentSaveData?.currentSceneName` y compara con constantes; no desreferencia la escena guardada. Con `null`/vacío y partida iniciada+prólogo completado devuelve `02_Restaurant`; con partida nueva/prólogo pendiente devuelve `03_Prologue` si está disponible, o `02_Restaurant` si no.
- **Cobertura añadida (cambio mínimo de prueba):** se agregaron casos `""`/`null` en `AlcanceLanzamientoEditModeTests.cs` para cubrir tanto reanudación como partida nueva/prólogo no disponible sin excepción.

### 5) Pruebas que solo pasan en editor sin cubrir el caso de jugador

**Confirmado como hueco de cobertura (no como fallo de runtime).**

- `AlcanceLanzamientoEditModeTests.Editor_PermiteActivarYDesactivarPruebaVs` afirma `ChefVsChefController.CanPlaytestVs` es `true` y ejercita el toggle (`AlcanceLanzamientoEditModeTests.cs:20-35`). En EditMode `Application.isEditor` es `true`, por lo que la prueba valida el flujo QA/editor pero no prueba el comportamiento de build jugador (`CanPlaytestVs == false`).
- No se puede simular de forma fiable `Application.isEditor == false`/`Debug.isDebugBuild == false` en EditMode sin añadir un seam de prueba en código de producción. Dado el alcance (solo archivos de la tarea) y la restricción de no cambiar firmas/comportamiento de producción sin bug confirmado, no añadí ese seam.
- La protección de jugador queda respaldada por código (`CanPlaytestVs` y clamp del setter/getter), pero la prueba actual no la demuestra.

## Cambios realizados

1. `Assets/_Projet/Scripts/Core/Editor/AlcanceLanzamientoEditModeTests.cs`
   - Se añadieron casos `currentSceneName` `""` y `null` en la prueba de reanudación.
   - Se añadió `Reanudar_PartidaNuevaONombreVacio_NoRompeIntroNiLanza` para cubrir explícitamente partida nueva / nombre vacío-null / prólogo disponible o no, comprobando que no lanza excepción y que la intro cae a `03_Prologue` cuando corresponde.

No se modificó código de producción porque los bugs confirmados de runtime encontrados (`MultiplayerManager.StartMatch()` bypass, `ArenaVsRuntimeZone.LaunchIsolatedArena()` sin guardia) están fuera de los archivos permitidos por la tarea; se documentan como pendientes.

## Pendientes (fuera de archivo permitido)

- `Assets/_Projet/Scripts/Network/MultiplayerManager.cs:308`: usar `TryStartMatch(out _)` o comprobar `ChefVsChefController.IsVsModeUnlocked` antes de iniciar VS por red.
- `Assets/_Projet/Scripts/Network/Modes/ArenaVsRuntimeZone.cs:35`: añadir guardia de unlock antes de entrar/lanzar arena.
- Considerar un seam de prueba solo si el equipo lo acepta para cubrir el caso "jugador/no editor/no debug" sin depender de `Application.isEditor` real en EditMode.

## Validación

- No se ejecutó Unity/EditMode tests (restricción del entorno/tarea).
- Revisión estática con `rg`/lectura de código sobre rutas de VS, `GetTargetGameplayScene`, `SceneAvailability` y pruebas relacionadas.
- El diff efectivo de esta revisión es solo el test `AlcanceLanzamientoEditModeTests.cs` y este informe.
