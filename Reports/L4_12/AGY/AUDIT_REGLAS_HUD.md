# AUDIT_REGLAS_HUD — Informe de auditoría de cumplimiento (solo lectura)

**Proyecto:** Villa del Chef  
**Ámbito:** Reglas HUD del `AGENTS.md` (R11, R12, R22, R28, R29 y 4.6.1)  
**Tipo:** Informe de auditoría **solo lectura**. Cero modificaciones de código, assets, escenas ni operaciones de Git.  
**Ruta del informe:** `Reports/L4_12/AGY/AUDIT_REGLAS_HUD.md` (fuera de `Assets/`)  
**Evidencia obligatoria por regla:** `archivo:línea`

---

## 1. Resultado resumido

| Regla | Estado | Evidencia principal |
|-------|--------|---------------------|
| R11 | `cumple` (con matices) | `RestaurantHUDPresentation.cs:82-85` (TIENDA desactivada); dock = CONSTRUIR + INVENTARIO (`:75-77`) |
| R12 | `cumple` | `QuestHUDTrackerUI.cs:202-203` (tracker `1.0`); `QuestUI.cs:119-120` (panel `1.0`) |
| R22 / R28 | `cumple` | `MobileTouchControlsUI.cs:76-80` (PC → `SetActive(false)`) |
| R29 | `cumple` (superficie visible) | `PhoneUIController.cs:1331-1335` (Radio Elqui); campos residuales sin botón visible |
| 4.6.1 | `cumple` | `OrderBoardUI.cs:89-91` + `OrderBoardInitializer.cs:80,107`; `CookStationUI.cs:138` + `Close():437` |

**Veredicto general:** todas las reglas auditadas cumplen su requerimiento canónico en el código inspeccionado.

---

## 2. Detalle por regla

### R11 — Sin botón TIENDA en el HUD del restaurante; dock solo con CONSTRUIR, INVENTARIO, MISIONES

**Estado: `cumple`** (con matices documentados a continuación).

Evidencia:
- `RestaurantHUDPresentation.cs:75`: `ReparentButton(hud.buildModeButton, actionDock);` → botón **CONSTRUIR** en el dock de acción.
- `RestaurantHUDPresentation.cs:76-77`: `storageButton` y `inventoryButton` reparentados a `actionDock` → botones de inventario/almacén en el dock.
- `RestaurantHUDPresentation.cs:78-81`: `hud.questButton.gameObject.SetActive(false);` → el botón de misiones **no se muestra** en el dock (se accede a MISIONES desde el teléfono, `PhoneUIController.View.Misiones`, véase `HUDController.cs:118-120`).
- `RestaurantHUDPresentation.cs:82-85`: `hud.marketButton.gameObject.SetActive(false);` → el botón **TIENDA (`marketButton`) está desactivado** en el HUD del restaurante.
- `HUDController.cs:242-250` (`HideLegacyMarketButton`): `marketButton.gameObject.SetActive(false);` — llamado en `Awake` (`:68`) y `Start` (`:132`). Comentario en `:245`: "Ni el botón TIENDA ni el botón MISIONES se muestran en el HUD canónico".

Matiz: el código deja el dock con CONSTRUIR + INVENTARIO/almacén; MISIONES tampoco aparece como botón de dock (también desactivado), lo cual es aún más restrictivo que la redacción de R11 y no introduce ningún botón TIENDA.

### R12 — Sin modal de misiones anclado al centro (0,5) tapando el restaurante; seguimiento en esquina superior derecha (1,0)

**Estado: `cumple`**.

Evidencia:
- `QuestHUDTrackerUI.cs:162-173` (`EnsureLayout`): root del tracker `anchorMin = Vector2.zero`, `anchorMax = Vector2.one` (pantalla completa, no un modal centrado).
- `QuestHUDTrackerUI.cs:202-203`: `trackerCard.anchorMin = anchorMax = Vector2.one` → tarjeta de seguimiento anclada en la **esquina superior derecha (1,0)**. Comentario en `:14-16`: "sin usar modales centrales".
- `QuestUI.cs:119-120`: `rootRt.anchorMin = anchorMax = new Vector2(1f, 1f)` → el panel principal de `QuestUI` (misiones) también está anclado en **1,0 (esquina superior derecha)**, no en el centro.
- `QuestUI.cs:231-232`: el único elemento con `anchorMin = anchorMax = (0.5, 0.5)` es `emptyMessageText` (texto de "sin misiones" vacío dentro del panel), **no es un modal centrado que tape el restaurante**.
- `QuestUI.cs:265-273`: apertura/cierre del panel se gestiona mediante `panelRoot.SetActive(true/false)`, no superponiendo un modal fijo centrado sobre la escena.

### R22 / R28 — Joystick y botón de acción táctil desactivados/ocultos en PC

**Estado: `cumple`**.

Evidencia:
- `MobileTouchControlsUI.cs:75-80` (`Awake`): `if (!IsMobilePlatform()) { gameObject.SetActive(false); return; }` → en PC standalone el objeto entero de controles táctiles se desactiva antes de construir nada.
- `MobileTouchControlsUI.cs:99-106` (`EnsureInstalled`): en PC llama `HideInstalledControls()` y retorna `null`; no se crea instancia de controles táctiles.
- Comentarios en `:18` y `:93` (R28.1): controles ocultos en PC, ninguna instancia creada.

Con esto quedan cubiertos el joystick virtual (esquina inferior izquierda) y el botón circular de acción (esquina inferior derecha), ambos ocultos en PC.

### R29 — Teléfono sin pestañas/botones Spotify ni YouTube Music; app de música = Radio Elqui

**Estado: `cumple` (superficie visible del teléfono)**.

Evidencia:
- `PhoneUIController.cs:32`: comentario de canonicidad — "Radio Elqui es la única app de música visible (R29). Las antiguas pestañas de Spotify y YouTube Music quedaron desactivadas".
- `PhoneUIController.cs:1331-1335` (fila 1 del lanzador): `Tienda, Paquetes, Radio Elqui, Mapa`; el tile se crea con `CreateAppTile(row1, "Radio Elqui", ..., ShowMusic, 0)` → la app de música visible es **Radio Elqui**.
- `PhoneUIController.cs:144`: `private Sprite youtubeLogo;` y `:181`: `private static readonly Color SpotifyDark` — campos **privados residuales**, cargados en `:405-406` (`Resources.Load<Sprite>("UI/Phone/icon_spotify")` / `icon_youtube`) pero sin evidencia de que se instancien como botones o pestañas visibles en la interfaz del teléfono.
- `SpotifyRemoteBridge.cs` existe únicamente detrás de `#if VDC_ENABLE_STREAMING_BRIDGES` (`AllInterfacesVerificationTest.cs:198-215`), puente desactivado por defecto.

Observación: los campos residuales `youtubeLogo`/`SpotifyDark` no exponen botones ni pestañas en la superficie visible; R29 se evalúa sobre la interfaz visible del teléfono, donde solo aparece Radio Elqui.

### 4.6.1 — Canvases con sortingOrder > HUD arrancan desactivados (SetActive(false) por defecto)

**Estado: `cumple`**.

Evidencia:
- `OrderBoardInitializer.cs:80`: `OrderBoardCanvas` con `sortingOrder = 200` (> HUD).
- `OrderBoardInitializer.cs:107`: `panelRoot.SetActive(false)` → arranca desactivado.
- `OrderBoardUI.cs:89-91` (`Awake`): `panelRoot.SetActive(false); backdropRoot.SetActive(false); workersPanelRoot.SetActive(false);` + `CanvasGroup` con `alpha = 0`, `blocksRaycasts = false`, `interactable = false` (`:94-98`) y `SetCanvasRaycasterEnabled(false)` (`:100`).
- `CookStationUI.cs:137-138`: `CookingReferenceOverlay` con `sortingOrder = 10000` (> HUD).
- `CookStationUI.cs:128-129`: la vista del overlay solo se construye (`BuildReferenceView`) cuando se abre una estación y, sin objetivo, queda `view.SetActive(false)`.
- `CookStationUI.cs:437` (`Close`): `view.SetActive(false)` al cerrar.

Ambos canvases de orden superior al HUD inician desactivados y no interceptan raycasts mientras no están en uso.

---

## 3. Conclusión

Todas las reglas auditadas presentan estado `cumple` con evidencia `archivo:línea` en el código fuente. No se detectaron incumplimientos en las reglas revisadas. Este informe es de solo lectura: no se modificó ningún archivo del repositorio, no se ejecutó Unity (ni editor ni batchmode) y no se realizaron operaciones de Git.

---

## 4. Archivos inspeccionados

- `Assets/_Projet/Scripts/UI/HUDController.cs`
- `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs`
- `Assets/_Projet/Scripts/UI/QuestUI.cs`
- `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs`
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs`
- `Assets/_Projet/Scripts/UI/CookStationUI.cs`
- `Assets/_Projet/Scripts/UI/AllInterfacesVerificationTest.cs` (referencia a `SpotifyRemoteBridge`)
