# AUDIT_SALIDA_CIUDAD — Villa del Chef

**Tarea:** auditoría de la salida del restaurante (02_Restaurant) hacia la ciudad de Vicuña (05_Vicuna) y de los accesos urbanos relacionados (04_ShopInterior, mapa del teléfono, menú principal).
**Alcance:** solo lectura. No se modifica código, no Unity, no commits. Se consignan hallazgos por archivo/línea y una propuesta mínima de cierre sin aplicar cambios.
**Directorio:** `D:\escritorio\juego creado\My project` → `Reports/L4_12/AGY/AUDIT_SALIDA_CIUDAD.md`

---

## 1. Escenas habilitadas en el build

Fuente: `ProjectSettings/EditorBuildSettings.asset` (L8-28).

| Escena | Ruta | En el build |
|---|---|---|
| Boot | `00_Boot` | Sí |
| MainMenu | `01_MainMenu` | Sí |
| Restaurante (interior) | `02_Restaurant` | Sí |
| Prologo | `03_Prologue` | Sí |
| Plaza | `02_Restaurant_Plaza` | Sí |
| Interior de tienda | `04_ShopInterior` | Sí |
| Ciudad Vicuña | `05_Vicuna` | Sí |

**Consecuencia inmediata:** tanto `05_Vicuna` como `04_ShopInterior` están registradas como escenas del build, por lo que `SceneAvailability.CanLoad(...)` devuelve `true` para ambas en Editor y en player (ver §3). El bloqueo real de la ciudad no viene de la disponibilidad de escena, sino de `CityAccessConfig` (modo `Bloqueada` por defecto) y del tutorial.

---

## 2. Configuración de acceso a la ciudad: `CityAccessConfig.cs`

Ruta: `Assets/_Projet/Scripts/Core/CityAccessConfig.cs` (155 líneas).

- `enum CityAccessMode` (L11-19): `Bloqueada = 0`, `PorNivel = 1`, `Abierta = 2`.
- Modo por defecto: `Bloqueada` (L40). Valor por defecto sin asset: `Bloqueada` + aviso «Próximamente» (L23-27, L36).
- `DefaultBlockedMessage` = `"La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!"` (L36).
- `IsCityAccessible(out blockedReason)` (L86-105): devuelve `true` solo si `mode == Abierta` o si `mode == PorNivel` y el nivel del jugador alcanza `requiredLevel`; en caso contrario `blockedReason = BlockedMessage` (L103) y devuelve `false`.
- Atajo estático `CityAccessConfig.IsCityAccessAllowed(out blockedReason)` (L108-111): delega en `Instance.IsCityAccessible`.

**Estado efectivo al lanzamiento (LANZ_SOLO_RESTAURANTE):** ciudad cerrada con mensaje «Próximamente», a menos que se cree el asset en `Resources/Config/CityAccessConfig` y se cambie el modo.

---

## 3. Disponibilidad de escena: `SceneAvailability.cs`

Ruta: `Assets/_Projet/Scripts/Core/SceneAvailability.cs` (41 líneas).

- `CanLoad(sceneName)` (L20-39): en Editor consulta `EditorBuildSettings.scenes`; en player consulta `Application.CanStreamedLevelBeLoaded`. Como `05_Vicuna` y `04_ShopInterior` están en el build, `CanLoad` devuelve `true` para ambas. Este filtro no bloquea la salida en la build actual.

---

## 4. Puerta de salida del restaurante: `RestaurantExitDoorTrigger.cs`

Ruta: `Assets/_Projet/Scripts/NPC/RestaurantExitDoorTrigger.cs` (163 líneas).

- Mensaje de bloqueo por tutorial: `TutorialBlockedMessage = "Termina el tutorial para salir a Vicuña"` (L19).
- `IsExitAllowedByTutorial()` (L54-69): evalúa `TutorialManager.Instance` (`isTutorialActive` / `currentStep == Completed`), fallback a `SaveData.tutorialCompleted` y PlayerPrefs `VillaDelChef_TutorialCompleted`.
- `IsCityAccessAllowed(out blockedReason)` (L76-91): primero comprueba el tutorial (mensaje si falla), luego `CityAccessConfig.IsCityAccessAllowed`. Retorna `blockedReason` con el motivo.
- `InteractionPrompt` (L32-41): si no hay acceso, devuelve `blockedReason`; si no, `"Salir a Vicuña\n[Tocar]"`.
- `CanInteract` (L43): `!ShopTransitionManager.IsTransitioning`.
- `Interact()` (L93-96): llama `TryExitToVicuna(out _)`.
- `OnTriggerEnter2D` (L98-103): al tocar la puerta con el jugador (tras gracia de `entryGraceSeconds`) llama `TryExitToVicuna(out _)`.
- `TryExitToVicuna(out blockedReason)` (L109-142):
  - Rechaza si `ShopTransitionManager.IsTransitioning` (L113-116).
  - Rechaza si `!IsCityAccessAllowed(out blockedReason)` con feedback (L118-122).
  - Rechaza si `!SceneAvailability.CanLoad(CitySceneName)` con `blockedReason = "Próximamente"` (L125-130). **Nota:** en la build actual este filtro pasa (`true`), por lo que el único filtro efectivo es `CityAccessConfig`.
  - Guarda estado del restaurante (`SaveManager.ExistingInstance?.SaveGame()`, L138) y libera clientes activos al pool (L139) antes de transicionar.
  - Llama `ShopTransitionManager.ExitRestaurantToVicuna(targetCityPos)` (L141).

**Comportamiento con ciudad cerrada:** tocar o atravesar la puerta muestra el aviso de bloqueo (toast flotante o canvas de advertencia, `ShowBlockedFeedback` L144-161) y no se carga `05_Vicuna`.

---

## 5. Gestor de transiciones: `ShopTransitionManager.cs`

Ruta: `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs` (514 líneas).

Constantes de escena (L20-22):
- `RestaurantSceneName = "02_Restaurant"`
- `CitySceneName = "05_Vicuna"`
- `ShopInteriorSceneName = "04_ShopInterior"`

Puntos de spawn:
- `DefaultRestaurantInteriorSpawn = (0, 3.0, 0)` (L25): volver al restaurante frente a `Entrance_DoubleDoors`.
- `DefaultCityRestaurantSpawn = (0, -1.25, 0)` (L28): aparecer en `05_Vicuna` frente a `RestaurantDoor`.

Persistencia de retorno y posición exterior (PlayerPrefs + SaveData, null-safe):
- `ReturnSceneName` / `ReturnPosition` / `HasReturnPosition` (L95-153): lectura/escritura en PlayerPrefs (`VDC_Shop*`) con respaldo en memoria.
- `RecordExteriorPosition(Vector3)` (L201-221): guarda en PlayerPrefs y en `SaveData.hasExteriorPosition / exteriorPosX..Z`, marca dirty.
- `TryGetSavedExteriorPosition(out)` (L226-253): prioridad memoria → PlayerPrefs → SaveData → `DefaultCityRestaurantSpawn`.
- `PrepareTransitionToCity(Vector3?)` (L258-266): establece retorno a `05_Vicuna` y registra posición exterior.
- `PrepareTransitionToRestaurant(Vector3, Vector3?)` (L271-278): establece retorno a `02_Restaurant`.
- `ConsumePendingSpawnPosition(string, out)` (L284-319): consume el retorno pendiente; si no hay retorno explícito en `05_Vicuna`, usa posición exterior guardada; fallback `Vector3.zero`.

`HandleSceneLoaded` (L163-173): al cargar `02_Restaurant` o `05_Vicuna`, restaura canvas suspendidos y sincroniza la escena actual en `SaveData.currentSceneName` mediante `SyncCurrentSceneToSave`.

`SyncCurrentSceneToSave(string)` (L179-196): solo para `02_Restaurant` / `05_Vicuna`; actualiza `save.currentSceneName` y `MarkDirty()`.

`CanEnterUrbanScene(string, Vector3?)` (L321-332):
```csharp
bool available = SceneAvailability.CanLoad(sceneName);
if (CityAccessConfig.IsCityAccessAllowed(out string reason)) {
    if (available) return true;
    reason = "Próximamente";
}
ShowAccessWarning(reason, warningPosition);
return false;
```
Usado para entrar a `04_ShopInterior` desde `EnterShop`. Si la ciudad está bloqueada por configuración, `reason = "Próximamente"` (L327).

`ShowAccessWarning(string, Vector3?)` (L336-365): canvas overlay `sortingOrder = 32000`, mensaje centrado, autodestruye a los 2 s; si hay `position` usa `FloatingTextManager`.

`EnterShop(string shopId, string shopName, string npcId, Vector3 exteriorPlayerPos)` (L367): rechaza si hay transición o `!CanEnterUrbanScene(ShopInteriorSceneName, ...)`.

`ExitRestaurantToVicuna` / `ExitToRestaurant` (L460-488): métodos de carga real de escena y restauración de posición exterior (cuerpo parcialmente revisado en la sesión; gestionan `IsTransitioning` y `PendingInteriorEntry`).

`ResetTransitionStateForTests()` (L493-512): limpia estado de transición, PlayerPrefs y posición exterior; usado por `StartNewGame` (SaveManager L1502).

---

## 6. Menú principal y destino de partida guardada

### `MainMenuController.cs` (OnContinueClicked)

Ruta: `Assets/_Projet/Scripts/UI/MainMenuController.cs` (L323-332):
```csharp
private void OnContinueClicked()
{
    if (sceneTransitionRunning || (continueButton != null && !continueButton.IsInteractable())) return;
    ...
    string targetScene = VillaDelChef.Save.SaveManager.Instance != null
        ? VillaDelChef.Save.SaveManager.Instance.GetTargetGameplayScene()
        : restaurantSceneName;
    RequestScene(targetScene);
}
```
El botón `continueButton` (L17) delega el destino en `SaveManager.GetTargetGameplayScene()`.

### `SaveManager.GetTargetGameplayScene()`

Ruta: `Assets/_Projet/Scripts/Save/SaveManager.cs` (L1464-1478):
```csharp
public string GetTargetGameplayScene()
{
    bool started = currentSaveData != null && currentSaveData.hasStartedGame;
    string scene = currentSaveData?.currentSceneName;
    // R37: incluso con la ciudad abierta, los guardados urbanos vuelven por la puerta.
    bool redirect = started && IsNonRestaurantGameplayScene(scene);
    VillaDelChef.NPC.ShopTransitionManager.PendingInteriorEntry = redirect;
    if (redirect) return "02_Restaurant";

    if ((!started || !currentSaveData.prologueCompleted) && SceneAvailability.CanLoad("03_Prologue"))
        return "03_Prologue";

    return "02_Restaurant";
}
```
`IsNonRestaurantGameplayScene` (L1324-1329): `true` para `05_Vicuna` y `04_ShopInterior`.

**Comportamiento con `currentSceneName = 05_Vicuna` o `04_ShopInterior`:**
- Si la partida ya inició (`hasStartedGame == true`): `redirect = true`, se establece `PendingInteriorEntry = true` y el destino es `02_Restaurant`. El jugador vuelve por la puerta al restaurante, no a la ciudad.
- Si no inició / prólogo no completado: destino `03_Prologue`.
- En cualquier otro caso: `02_Restaurant`.

### `SaveManager.StartNewGame()` (L1499-1529)

Limpia preferencias de tutorial, resetea `ShopTransitionManager` (`ResetTransitionStateForTests`), resetea SaveData, marca `hasStartedGame = true`, `prologueCompleted = false`, `restaurantOpen = false` y guarda.

---

## 7. Mapa del teléfono: `PhoneUIController.Mapa.cs`

Ruta: `Assets/_Projet/Scripts/UI/PhoneUIController.Mapa.cs` (583 líneas).

- Directorio de tiendas de Vicuña con `shopID`, título, comerciante, especialidad, `worldPos` y `reqLevel` (L69-78): `shop_marina` (-18, 21), `shop_bruno` (-12, 21), `shop_elena` (-6, 21), `shop_tomas` (0, 21), `shop_condimentos` (6, 21), `shop_amelia` (12, 21), `shop_sofia` (18, 21).
- Carga de mapa JSON (POIs y carreteras) y filtrado por categoría (`_activeMapCategoryFilter = "todos"`, L81).
- `FocusOn(destino)` / `CameraController2D.Instance.FocusOn` (L552-581): centrar cámara en una tienda del mapa y mostrar floating text `"Destino: {title}"`.
- Es un punto de consulta/visualización de la ciudad, no un botón de viaje directo; la entrada efectiva a `05_Vicuna` sigue pasando por `RestaurantExitDoorTrigger` (y por `EnterShop` para `04_ShopInterior`).

---

## 8. Modo Chef VS Chef: `ChefVsChefController.cs`

Ruta: `Assets/_Projet/Scripts/Network/Modes/ChefVsChefController.cs` (242 líneas).

- `IsVsModeUnlocked` = `QaPlaytestUnlockEnabled` (L38), que a su vez requiere `CanPlaytestVs` (editor o debug build) y `qaPlaytestUnlockEnabled` (L31-37). Por defecto `false` en builds de lanzamiento.
- `TryStartMatch(out reason)` (L88-99): rechaza con `VsLockedReason` si no está desbloqueado.
- **No está relacionado directamente con la salida a la ciudad**, pero se menciona porque es otro modo con acceso condicionado (bloqueado hasta certificación de jugabilidad base, directiva de usuario L26-29).

---

## 9. Comportamiento consolidado por combinación

Escenario A: ciudad bloqueada (modo por defecto `Bloqueada`), save con `currentSceneName = 05_Vicuna` o `04_ShopInterior`, tutorial completado.

| Acción | Resultado | Archivo/Línea |
|---|---|---|
| Tocar puerta / entrar en trigger | Bloqueado con aviso de `CityAccessConfig` («Próximamente» o mensaje configurado) | `RestaurantExitDoorTrigger.cs` L76-91, L109-122 |
| `SceneAvailability.CanLoad(05_Vicuna)` | `true` (está en el build) | `SceneAvailability.cs` L20-39 |
| `CityAccessConfig.IsCityAccessAllowed` | `false` (Bloqueada) | `CityAccessConfig.cs` L86-105 |
| Menú principal → Continuar | Redirige a `02_Restaurant`, `PendingInteriorEntry = true` | `SaveManager.cs` L1464-1472; `MainMenuController.cs` L323-332 |
| `EnterShop` (tienda) | Bloqueado con `reason = "Próximamente"` por `CanEnterUrbanScene` | `ShopTransitionManager.cs` L321-332 |

Escenario B: ciudad abierta (`CityAccessConfig.mode == Abierta`), tutorial completado.

| Acción | Resultado |
|---|---|
| Tocar puerta / trigger | Carga `05_Vicuna` en `savedCityPos` (o `defaultCitySpawn`), guarda restaurante y libera clientes | `RestaurantExitDoorTrigger.cs` L132-141 |
| `EnterShop` | Carga `04_ShopInterior` con retorno guardado | `ShopTransitionManager.cs` L367+ |
| Menú principal → Continuar (save urbano) | Redirige a `02_Restaurant` (R37), no a la ciudad | `SaveManager.cs` L1464-1472 |

Escenario C: tutorial no completado.

| Acción | Resultado |
|---|---|
| Cualquier intento de salida | Bloqueado con `"Termina el tutorial para salir a Vicuña"` | `RestaurantExitDoorTrigger.cs` L76-81, L19 |

---

## 10. Otros puntos de entrada a la ciudad / botones

1. **`RestaurantExitDoorTrigger.Interact()`** (L93) y **`OnTriggerEnter2D`** (L98): punto principal de salida desde `02_Restaurant` hacia `05_Vicuna`. Ambos pasan por `TryExitToVicuna`.
2. **`ShopTransitionManager.EnterShop(...)`** (L367): entrada a `04_ShopInterior` desde la ciudad; protegido por `CanEnterUrbanScene` (L321-332).
3. **`PhoneUIController.Mapa`**: consulta visual del mapa de Vicuña y enfoque de cámara sobre tiendas; no inicia carga de escena urbana por sí mismo.
4. **`ShopTransitionManager.PrepareTransitionToCity` / `PrepareTransitionToRestaurant`** (L258-278): utilidades para tests EditMode que preparan el estado sin cargar escena.

---

## 11. Hallazgos clave

1. Todas las escenas destino (`05_Vicuna`, `04_ShopInterior`) están en el build, así que `SceneAvailability.CanLoad` no las bloquea. El bloqueo efectivo lo impone `CityAccessConfig` (modo `Bloqueada` por defecto) con el mensaje por defecto «La ciudad abre pronto. ¡Sigue haciendo crecer tu restaurante!» (L36), mostrado como «Próximamente» en `TryExitToVicuna` (L127) y `CanEnterUrbanScene` (L327).
2. `RestaurantExitDoorTrigger.TryExitToVicuna` ya contempla ambos filtros: tutorial (L76-81) y `CityAccessConfig` (L84-87), más el respaldo de `SceneAvailability` (L125-130). El feedback visual se muestra en `ShowBlockedFeedback` (L144-161).
3. `SaveManager.GetTargetGameplayScene` (R37) redirige cualquier save urbano (`05_Vicuna` / `04_ShopInterior`) a `02_Restaurant` cuando la partida ya inició, estableciendo `PendingInteriorEntry = true`. Si no inició, va al prólogo `03_Prologue`.
4. `ShopTransitionManager.HandleSceneLoaded` / `SyncCurrentSceneToSave` persisten `currentSceneName` en SaveData solo para `02_Restaurant` y `05_Vicuna` (L168-173, L179-183); `04_ShopInterior` no se persiste como escena actual.
5. La posición exterior (`hasExteriorPosition / exteriorPosX..Z`) se guarda en PlayerPrefs y SaveData mediante `RecordExteriorPosition` (L201-221) y se recupera con `TryGetSavedExteriorPosition` (L226-253); saves antiguos sin estos campos arrancan en `02_Restaurant` (`SaveData.cs` L389-393).
6. El modo Chef VS Chef está bloqueado por defecto (`IsVsModeUnlocked = false`) y no afecta la salida a la ciudad.
7. No hay botón de viaje directo al mapa desde el menú principal; la entrada urbana requiere pasar por la puerta del restaurante o por `EnterShop` desde `05_Vicuna`.

---

## 12. Propuesta mínima de cierre (sin aplicar cambios)

El objetivo de esta auditoría es documentar, no modificar. Si se decidiera aplicar un cierre ordenado de la salida a la ciudad con aviso «Próximamente», los puntos de intervención mínimos serían:

| Qué | Dónde | Qué hacer (solo propuesta) |
|---|---|---|
| Asegurar aviso consistente | `RestaurantExitDoorTrigger.cs` L76-91 | `IsCityAccessAllowed` ya retorna `blockedReason` de `CityAccessConfig`; no requiere cambio si el asset/config mantiene `Bloqueada`. |
| Asegurar bloqueo por disponibilidad | `RestaurantExitDoorTrigger.cs` L125-127 | `blockedReason = "Próximamente"` ya está presente como fallback cuando `CanLoad` falla. |
| Avisar en el prompt de interacción | `RestaurantExitDoorTrigger.cs` L32-41 | `InteractionPrompt` ya muestra `blockedReason` cuando no hay acceso. |
| Bloquear entrada a tiendas desde ciudad cerrada | `ShopTransitionManager.cs` L321-332 | `CanEnterUrbanScene` ya asigna `reason = "Próximamente"` y llama `ShowAccessWarning`. |
| Configurar modo de acceso | `CityAccessConfig.cs` L40 / asset `Resources/Config/CityAccessConfig.asset` | Mantener `mode = Bloqueada` (por defecto) o crear el asset con el modo deseado para el lanzamiento. |

**No se recomienda aplicar cambios en esta sesión:** la tarea es de solo lectura y el reporte es el entregable obligatorio en `Reports/L4_12/AGY/AUDIT_SALIDA_CIUDAD.md`.

---

*Fin del reporte. Generado a partir de lectura estática de código fuente sin ejecución de Unity ni modificaciones al repositorio.*
