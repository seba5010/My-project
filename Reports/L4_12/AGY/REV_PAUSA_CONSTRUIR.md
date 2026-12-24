# REV_PAUSA_CONSTRUIR — Revisión cruzada (solo lectura)

**Proyecto:** Villa del Chef (`D:\escritorio\juego creado\My project`)
**Carpeta de código:** `Assets/_Projet/`
**Estado del trabajo:** Solo lectura, cero cambios de código.
**Archivo generado:** `Reports/L4_12/AGY/REV_PAUSA_CONSTRUIR.md` (único archivo tocado)

---

## 1. Alcance y método

Se revisaron los 3 archivos objetivo (rutas reales del proyecto, sin copias en `_Drop_Archive` ni `.gravitas`):

| Archivo | Líneas totales |
|---|---|
| `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` | 1037 |
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | 3965 |
| `Assets/_Projet/Scripts/Building/BuildManager.cs` | 3057 |

Además se leyó `Assets/_Projet/Scripts/UI/InventoryUI.cs` solo para la referencia de `Close()` (no se modificó). No se ejecutó Unity. No se modificó ningún archivo de código, escena, arte ni `SaveData`.

---

## 2. Punto (a) — Pausa: ingredientes, mueble oculto, timeScale / AudioManager

### Veredicto: **REAL** — la pausa es consistente y no pierde ingredientes ni mueble.

#### 2.1 Flujo de pausa (`PauseMenuUI.cs`)

- `TogglePause()` (L896-900): alterna entre `Resume()` y `Pause()`.
- `CloseBlockingModalsBeforePause()` (L902-914), invocada al inicio de `Pause()` (L919):
  - Cierra `CookStationUI` si está visible (L904-905).
  - Cierra `InventoryUI` si está abierta (L906-907) — **cierra la UI, no borra datos de ingredientes**.
  - Si `BuildManager.Instance.isBuildMode`, llama `SetBuildMode(false)` (L908-909); si no, desactiva `BuildUI.panelRoot` (L910-911).
  - Si el teléfono bloquea la entrada al mundo (`BlocksWorldInput`), llama `PhoneUIController.Instance.ForceClosePhone()` (L912-913).
- `Pause()` (L916-937):
  - `isPaused = true` (L920).
  - `Time.timeScale = 0f` (L921).
  - `radio.SetMenuPaused(true)` (L924).
  - `Managers.AudioManager.MenuPaused = true` (L925).
  - `audio.PauseMusic()` (L929) y `audio.PauseSFX()` (L930).
  - Activa `modalRoot` (L932), oculta `pauseButton` (L934).
- `ReleasePause()` (L939-955): `isPaused = false` (L942), `Time.timeScale = 1f` (L943), `MenuPaused = false` (L946), `radio.SetMenuPaused(false)` (L948), `audio.ResumeMusic()` (L953), `audio.ResumeSFX()` (L954). **Simétrico y consistente** con `Pause()`.
- `Resume()` (L957-965): llama `ReleasePause()` y oculta `modalRoot` / `touchSettingsModalRoot` (L960-962).

#### 2.2 Ingredientes al pausar

Búsqueda de `ingredient | Inventory | ingrediente` en `PauseMenuUI.cs`: solo aparece el cierre de `InventoryUI.Instance.Close()` (L906-907). No hay ninguna llamada a `Clear()`, `Remove`, vaciado de inventario ni pérdida de ingredientes al pausar. Cerrar la pantalla del inventario no descarta los datos del inventario.

**Conclusión ingredientes:** REAL — al pausar no se pierde ningún ingrediente.

#### 2.3 Mueble oculto / no registrado en la grilla al pausar

Cuando se pausa en modo construcción, `CloseBlockingModalsBeforePause()` llama `BuildManager.Instance.SetBuildMode(false)` (L908-909).

`BuildManager.SetBuildMode(bool enable)` (L287-301):
- Si `enable` es false, establece `isBuildMode = false` (L294) y **llama `CancelSelection()`** (L297).
- Luego refresca el overlay de la grilla (L299).

`BuildManager.CancelSelection()` (L1428-1461) verificado en detalle:
- L1433: `SetActive(true)` — vuelve a mostrar el mueble en movimiento.
- L1434: `RegisterWithGrid()` — vuelve a registrar el mueble en su celda original.
- L1435: `UpdateWorldPosition()` — restaura la posición en la celda registrada.
- L1436: restaura `restoreSupports`.
- L1438-1445: restaura sillas de mesa / `AutoDetectAdjacentTable` de silla.
- L1447-1449: limpia listas y `movingObject = null`.
- L1454: `selectedFurniture = null`.
- L1455: `isCurrentPosValid = false`.
- L1456-1460: destruye el fantasma (ghost).

**Conclusión mueble:** REAL — al pausar desde el modo construcción, `SetBuildMode(false)` cancela la selección en curso y restaura el mueble a su celda original registrada en la grilla; no queda oculto ni desregistrado.

---

## 3. Punto (b) — Teléfono: guardia con `PauseMenuUI.IsPaused`

### Veredicto: **REAL** — todas las vías de apertura del teléfono están bloqueadas mientras el juego está pausado, y el cierre es limpio.

Guardias verificados en `PhoneUIController.cs`:

| Vía | Línea | Guardia |
|---|---|---|
| Atajo teclado `P` | L565 | `!PauseMenuUI.IsPaused` (junto a `!textInputFocused && !IsBuildModeBlocked`) |
| Gamepad North | L566-575 | Exige `Time.timeScale > 0f` (falso cuando está pausado → bloqueado indirectamente) |
| Navegación d-pad en `Update` | L576 | `!PauseMenuUI.IsPaused` (dentro de `opened && !AlbumUI.IsVisible && ...`) |
| `TogglePhone()` | L1236-1238 | `if (IsBuildModeBlocked \|\| PauseMenuUI.IsPaused) return;` |
| `OpenToView()` | L1262-1264 | `if (IsBuildModeBlocked \|\| PauseMenuUI.IsPaused) return;` |

`IsBuildModeBlocked` está definido en L281:
```csharp
public bool IsBuildModeBlocked => isBuildModeActive || (Building.BuildManager.Instance != null && Building.BuildManager.Instance.isBuildMode);
```

Cierre limpio: `PhoneUIController.ForceClosePhone()` (L347-356) registra `EscapeRouter.Unregister(this)`, pone `opened = false`, resetea `revealProgress` y `screenFade`, limpia `contentGroup.alpha`, reaplica el reveal, desactiva el panel y cierra el router de escape. Invocado desde `CloseBlockingModalsBeforePause()` en `PauseMenuUI.cs` (L912-913) cuando el teléfono está abierto.

**Conclusión teléfono:** REAL — el teléfono no se puede abrir ni navegar mientras está pausado, y si está abierto al pausar se cierra limpiamente.

---

## 4. Punto (c) — BuildManager: cancelar movimiento restaura celda original

### Veredicto: **REAL** — el camino normal de cancelación restaura la posición original en la grilla.

`BuildManager.StartMovingObject()` (L803-867):
- L862: `obj.UnregisterFromGrid()` (saca el mueble de la grilla).
- L863: `obj.gameObject.SetActive(false)` (oculta el mueble).
- Guarda `movingObject`, `selectedFurniture`, `currentRotation`; llena `movingTableOriginalChairs` (L840-852).

`BuildManager.CancelSelection()` (L1428-1461): revierte todo lo anterior — restaura `SetActive(true)`, `RegisterWithGrid()`, `UpdateWorldPosition()` (vuelve a la celda registrada original), restauración de soportes y sillas, limpieza de listas, `movingObject = null`, `selectedFurniture = null`, `isCurrentPosValid = false`, y destruye el ghost.

Este camino es el que ejecuta `SetBuildMode(false)` al pausar (L297), por lo que al pausar en modo construcción el mueble se devuelve a su celda original y queda registrado.

**Conclusión BuildManager:** REAL — cancelar el movimiento restaura la celda original en la grilla.

---

## 5. Resumen de veredictos

| Punto | Veredicto | Razón corta |
|---|---|---|
| (a) Pausa: ingredientes, mueble oculto, timeScale / AudioManager | **REAL** | `Pause()` (PauseMenuUI L916) cierra modales, fija `timeScale = 0` (L921), `MenuPaused = true` (L925), pausa música/SFX (L929-930); `SetBuildMode(false)` (L908-909) → `CancelSelection()` (BuildManager L297) restaura el mueble a su celda registrada (L1433-1434). No hay limpieza de ingredientes al pausar. `ReleasePause()` (L939) es simétrico. |
| (b) Teléfono: guardia con `PauseMenuUI.IsPaused` | **REAL** | Atajo `P` (L565), `TogglePhone` (L1236-1238), `OpenToView` (L1262-1264) y navegación d-pad (L576) guardan contra `PauseMenuUI.IsPaused`; gamepad exige `timeScale > 0` (L566-575). `ForceClosePhone` (L347-356) cierra limpio. |
| (c) BuildManager: cancelar movimiento restaura celda original | **REAL** | `CancelSelection` (BuildManager L1428-1461) restaura `SetActive`, `RegisterWithGrid`, `UpdateWorldPosition` y limpia `movingObject`; invocado por `SetBuildMode(false)` (L297) al pausar. |

---

## 6. Archivos leídos (solo lectura)

- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs` — L896-965 (TogglePause, CloseBlockingModalsBeforePause, Pause, ReleasePause, Resume).
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs` — L274-281 (IsBuildModeBlocked), L347-356 (ForceClosePhone), L565-576 (entrada P / gamepad / d-pad), L1236-1264 (TogglePhone, OpenToView).
- `Assets/_Projet/Scripts/Building/BuildManager.cs` — L287-301 (SetBuildMode), L803-867 (StartMovingObject), L918-954 (ValidatePlacementAt), L1428-1461 (CancelSelection).
- `Assets/_Projet/Scripts/UI/InventoryUI.cs` — referencia de `Close()` (no se modificó).

---

## 7. Notas

- No se modificó ningún archivo de código, escena, arte ni `SaveData`. El único archivo creado es este informe.
- Todas las citas de línea corresponden a los archivos reales del proyecto en `Assets/_Projet/`.
