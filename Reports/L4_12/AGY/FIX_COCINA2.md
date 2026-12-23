# FIX_COCINA2 — Corrección de H-05, H-16, H-17 y H-18

- **Proyecto:** Villa del Chef (Unity 6, 2D) · `D:\escritorio\juego creado\My project`
- **Fecha:** 2026-12-21
- **Agente:** SubQ Savant 1.4 Free (OpenCode)
- **Fuente:** `Reports/L4_12/AGY/AUDIT_COCINA.md`
- **Método:** lectura estática y edición puntual. **No se ejecutó Unity**, no se compiló, no se tocaron escenas, arte ni assets, y no se ejecutó ningún comando git.

---

## Archivos modificados

| Archivo | Hallazgos |
|---|---|
| `Assets/_Projet/Scripts/Cooking/ApplianceWorkstation.cs` | H-05, H-17 |
| `Assets/_Projet/Scripts/Crafting/CraftingStation.cs` | H-05 |
| `Assets/_Projet/Scripts/Managers/CraftingManager.cs` | H-05 |
| `Assets/_Projet/Scripts/UI/CookStationUI.cs` | H-16, H-18 |
| `Assets/_Projet/Scripts/UI/MicrowaveUI.cs` | H-17 |
| `Assets/_Projet/Scripts/Input/TouchInputManager.cs` | H-16 |
| `Assets/_Projet/Scripts/Characters/PlayerController.cs` | H-16 |

No se tocó ninguno de los archivos reservados a otros agentes: `KitchenActor.cs`, `CustomerController.cs`, `DeliveryCounter.cs`, `CookingStation.cs`, `WorkerController.cs`, `PreservationManager.cs`, `CustomerManager.cs`, `EconomyManager.cs` ni `BuildManager.cs`.

---

## H-05 · Electrodomésticos y crafting terminan durante la pausa

**Verificación previa (confirmado).**
- `ApplianceWorkstation.cs:79-80`: `Update` cerraba el trabajo con `DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= finishUtc`; con `Time.timeScale = 0` (`PauseMenuUI.cs:664`) `Update` sigue corriendo y el reloj de pared avanzaba.
- `CraftingStation.cs:89-91`: `TickCrafting` terminaba la elaboración con `nowUtc >= craftFinishTimestampUTC`; la corrutina de `CraftingManager` usa `WaitForSeconds` (tiempo escalado) y al reanudar el primer tick ya veía el desfase de la pausa.
- `CraftingManager.cs:63-68`: pasaba el reloj de pared y no tenía guarda de pausa.
- `CraftingStation.cs:190`: `OnCraftFinished` calculaba `readyElapsed` con reloj de pared, por lo que la pausa también envejecía el plato listo y podía quemarlo.

**Cambio realizado.**
1. `ApplianceWorkstation.cs:81`: la comprobación de reloj de pared ahora exige `Time.timeScale > 0f`. El avance offline sigue resolviéndose al restaurar el guardado (`ApplianceWorkstation.cs:322-333`).
2. `CraftingStation.cs:83`: `TickCrafting` retorna si `Time.timeScale <= 0f`.
3. `CraftingStation.cs:92-96`: el progreso en sesión suma únicamente `deltaSeconds` (tiempo de juego escalado); se dejó de cerrar el trabajo por el parámetro `nowUtc` (se conserva la firma pública `TickCrafting(float, long)`).
4. `CraftingStation.cs:188`: `OnCraftFinished` calcula `readyElapsed` desde el excedente del temporizador de juego, no desde el reloj de pared.
5. `CraftingManager.cs:63-65`: guarda explícita de pausa antes del tick. El catch-up offline permanece donde corresponde: al cargar (`CraftingManager.cs:187-231`, `RestoreStationFromSave`).

**Resultado.** La pausa congela electrodomésticos (sin `CraftingStation`) y elaboraciones de crafting; al reanudar continúan donde quedaron, no de golpe. El avance offline se sigue aplicando una vez al cargar la partida.

---

## H-16 · Cerrar el panel de preparación impedía reabrirlo

**Verificación previa (confirmado).**
- `CookStationUI.cs:255` exigía `station.currentState == StationState.Idle` para abrir.
- `CookStationUI.cs:297` cerraba el panel en cuanto el estado dejaba de ser `Idle`.
- `CookStationUI.cs:292` limpiaba el objetivo al cerrar.
- `CookingStation.cs:238` (archivo prohibido) solo llama a `OpenForStation` en `Idle`; en `Preparing` `OnInteract` no hace nada.

**Cambio realizado.**
1. `CookStationUI.cs:256-279`: `OpenForStation` acepta `Idle` y `Preparing`; en preparación preselecciona la receta en curso (`:274-276`).
2. `CookStationUI.cs:284-289`: nuevo `TryReopenPreparation(CookingStation)` (método nuevo, no se cambió ninguna firma existente).
3. `CookStationUI.cs:316`: `Update` ya no cierra el panel mientras la estación esté en `Preparing`.
4. `CookStationUI.cs:514-516` y `:556-557`: en preparación el panel se muestra como vista de progreso (guía "Preparación en curso…", botón "Preparando…" deshabilitado).
5. Como el camino fiel del toque vive en `CookingStation.cs` (prohibido), la reapertura se enganchó en los dos puntos de entrada de interacción, que sí están permitidos: `TouchInputManager.cs:696` (toque/móvil) y `PlayerController.cs:468` (teclado/gamepad/botón de acción).

**Resultado.** Tras cerrar el panel durante la preparación, tocar de nuevo la estación lo reabre como vista de progreso; al terminar la preparación el panel se cierra solo como antes.

---

## H-17 · Recalentar ofrecía operaciones que fallaban al confirmar

**Verificación previa (confirmado).**
- `ApplianceWorkstation.cs:215` solo comprobaba `PreservationManager.HasStoredDish(storedDishID)`.
- `PreservationManager.cs:456-462` (`CanReheatPreparedDish`) exige estado `Chilled`, descongelado y `reheatCount < MaxReheatCount`.
- `ApplianceWorkstation.cs:120-124` ofrecía recalentar todos los platos guardados.
- `MicrowaveUI.cs:161-189` mostraba "Calentar" para congelados, en descongelación o ya recalentados.

**Cambio realizado.**
1. `ApplianceWorkstation.cs:224-231`: el `Check` de `ReheatDish` ahora busca la entrada y valida `PreservationManager.CanReheatPreparedDish`; distingue "ya no está guardado" de "debe descongelarse y enfriarse".
2. `ApplianceWorkstation.cs:236-243`: helper `FindStoredDish(string)` (privado).
3. `ApplianceWorkstation.cs:123-133`: `Operations()` solo ofrece recalentar los platos que `CanReheatPreparedDish` acepta.
4. `MicrowaveUI.cs:140-152`: la pestaña filtra con `CanReheatPreparedDish` y muestra un mensaje cuando ninguno es recalentable; `:165` y `:175` usan solo la lista filtrada (incluido "Calentar Todos").

**Resultado.** Ni la UI ni el `Check` ofrecen recalentar platos congelados, en descongelación, caducados o ya recalentados al máximo. La validación de `Commit` (`TryTakeStoredDishForProduction`) queda cubierta por la misma comprobación. `PreservationManager.HasStoredDish` quedó sin referencias en el código, pero no se eliminó porque ese archivo está prohibido.

---

## H-18 · Halo de la receta seleccionada desalineado con recetas bloqueadas

**Verificación previa (confirmado).**
- `CookStationUI.cs:409-486` (antes del cambio) creaba los halos primero para desbloqueadas y luego para bloqueadas.
- `CookStationUI.cs:491` (antes) hacía `recipeHalos[i].SetActive(i == selectedIndex)`, pero `selectedIndex` indexa la lista lógica original `recipes`, no el orden renderizado.

**Cambio realizado.**
1. `CookStationUI.cs:46-48`: nueva lista paralela `recipeHaloIDs` con el `recipeID` de cada halo.
2. `CookStationUI.cs:430`: se limpia junto con `recipeHalos`.
3. `CookStationUI.cs:455` y `:480`: cada halo registra su `recipeID` en el orden realmente renderizado.
4. `CookStationUI.cs:510-512`: la selección se resuelve por `recipeID` contra `recipeHaloIDs`, sin depender de `selectedIndex`.

**Resultado.** El halo dorado resalta siempre la ficha de la receta seleccionada aunque haya bloqueadas intercaladas o se reordene el menú por franja horaria/favoritos.

---

## Comprobaciones y limitaciones

- Se releyó cada uso modificado y los `using` necesarios: `PlayerController.cs:1-9` añade `VillaDelChef.Cooking` y `VillaDelChef.UI`; `TouchInputManager` ya importaba ambos; `ApplianceWorkstation` y `MicrowaveUI` ya importaban `Managers` y `Save`.
- No se cambiaron firmas públicas existentes: `TickCrafting(float, long)` conserva su firma (el parámetro `nowUtc` deja de decidir el fin del trabajo) y `OpenForStation(CookingStation)` mantiene su firma. Solo se añadió el método público `CookStationUI.TryReopenPreparation(CookingStation)`.
- La verificación es estática: no se ejecutó Unity ni el compilador en este entorno. Se recomienda compilar en el editor y probar: (1) pausa con un electrodoméstico y un crafting activos; (2) iniciar preparación, cerrar y tocar la estación; (3) abrir el microondas con un plato congelado y con uno frío; (4) abrir una estación con recetas bloqueadas y verificar el halo.
