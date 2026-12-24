# REV_INVENTARIO_REFRI — Revisión crítica de QA (Panel INVENTARIO, Refrigerador/Congelador y exclusión mutua)

- **Fecha**: 2026-12-24
- **Revisado**: `Reports/L4_12/AGY/QA_INVENTARIO_REFRI.md` (cambios de Antigravity en `InventoryUI`, `PreservationUI`, `PhoneUIController`, `OrderBoardUI`, `CookStationUI`)
- **Alcance**: Revisión estática de código de los riesgos (a)–(d) indicados en la tarea `REV_INVENTARIO_REFRI`, sin ejecutar Unity ni comandos de shell.
- **Resultado global**: **Sin bugs de producción confirmados en los cuatro riesgos auditados.** Los cambios reportados por Antigravity están presentes en el código actual y son coherentes; los cuatro riesgos resultaron **falsos positivos**. **No se aplicaron ediciones a código de producción**; solo se crea este informe.

---

## 1. Verificación de los cambios reportados por Antigravity

Se contrastaron las afirmaciones del informe QA contra el código actual y todas están presentes:

| Cambio reportado | Ubicación verificada |
| :--- | :--- |
| `EscapeRouter.Unregister(this)` en `InventoryUI.OnDisable()` | `InventoryUI.cs:71-75` |
| `SetBackdropActive(false)` en `OnDisable()` | `InventoryUI.cs:74`, `288-292` |
| Bloqueo por `CookStationUI.IsVisible` y cierre de `OrderBoardUI` en `InventoryUI.Open()` | `InventoryUI.cs:382-402` |
| Cierre de `InventoryUI` al abrir teléfono | `PhoneUIController.cs:1231` (`TogglePhone`) y `1255` (`OpenToView`) |
| Cierre de `InventoryUI` al abrir pizarra | `OrderBoardUI.cs:328` (`Open`) |
| Cierre de `InventoryUI` y `OrderBoardUI` al abrir cocina/refrigerador/congelador | `CookStationUI.cs:318-320` (`OpenForStation`) y `352-354` (`OpenForAppliance`) |
| `UIScrollHelper.EnsureScrollRectSetup(contentContainer, isGrid: false)` en `PreservationUI.EnsureUIHierarchy()` | `PreservationUI.cs:565` |
| Suite `InventarioRefriEditModeTests.cs` con 5 pruebas y sin `while` sin límite | `Assets/_Projet/Scripts/Core/Editor/InventarioRefriEditModeTests.cs` (métodos en líneas 91, 125, 160, 229, 256) |

---

## 2. Evaluación de riesgos solicitados

### (a) Ciclos de exclusión mutua o doble cierre en el mismo frame que deje todo cerrado — **FALSO POSITIVO**

- **No hay ciclos de apertura/cierre**: cada panel, al abrirse, cierra a sus hermanos mediante llamadas directas a `Close()` y luego se registra a sí mismo; ningún `Close()` abre otro panel:
  - `InventoryUI.Open()` (`InventoryUI.cs:384-400`): guarda `if (!IsOpen() && (IsBlockedByPhoneOrTutorial() || CookStationUI.IsVisible)) return;`; si la pizarra está activa llama a `OrderBoardUI.Instance.Close()` (que solo desactiva su panel y hace `EscapeRouter.Unregister(this)`, sin abrir nada) y después registra `EscapeRouter.Register(this, Close)`.
  - `OrderBoardUI.Open()` (`OrderBoardUI.cs:325-354`): retorna temprano si ya está abierta (`_isOpen`); cierra `InventoryUI` solo si está abierta; luego registra la pizarra.
  - `CookStationUI.OpenForStation()` / `OpenForAppliance()` (`CookStationUI.cs:312-401`): cierran `InventoryUI`, `DaySummaryUI` y `OrderBoardUI` antes de activar la vista y registrar `Close` en `EscapeRouter`.
  - `PhoneUIController.TogglePhone()` / `OpenToView()` (`PhoneUIController.cs:1221-1244`, `1246-1263`): cierran `CookStationUI`, `DaySummaryUI`, `InventoryUI` y `StaffMenuUI` al abrir; al cerrar solo hacen `Unregister` y actualizan visibilidad.
- **Doble cierre en el mismo frame**: `InventoryUI.Close()` (`InventoryUI.cs:404-410`) es idempotente (desregistra, apaga backdrop y desactiva `panelRoot`). Un segundo `Close()` en el mismo frame no tiene efectos colaterales ni bloquea la reapertura.
- **Orden en `EscapeRouter`**: en todos los casos el cierre del panel hermano ocurre **antes** de `EscapeRouter.Register` del panel que se está abriendo, por lo que no queda un manejador obsoleto apilado sobre el nuevo.
- **Observación de borde (no bug de producción)**: `InventoryUI.Open()` verifica `OrderBoardUI.Instance.panelRoot.activeInHierarchy` en vez de un estado lógico; en producción `panelRoot` existe y está correctamente asignado. Si en un mock `panelRoot == null`, simplemente omite el cierre sin lanzar excepción.

### (b) Inventario imposible de abrir durante el tutorial si el tutorial lo pide — **FALSO POSITIVO**

- `InventoryUI.IsBlockedByPhoneOrTutorial()` (`InventoryUI.cs:104-111`) bloquea la apertura mientras `TutorialUI.panelRoot` esté activo, y `HUDController` (`HUDController.cs:92-107`, `843`, `951`) también respeta ese bloqueo.
- `TutorialManager.cs` **no contiene ningún paso ni mensaje que exija abrir el panel INVENTARIO**; las referencias al inventario son lecturas de stock (`GetItemCount`, baseline de la cosecha, `HasIngredients`) y textos que dirigen a la parcela, puestos o tienda del teléfono. No hay una instrucción interactiva que dependa de abrir `InventoryUI` mientras `TutorialUI` está visible.
- La prueba existente `QaInventarioUiEditModeTests.InventoryAndBuild_DoNotOpenOverTutorialOrPhone` (`QaInventarioUiEditModeTests.cs:235`) **espera explícitamente** que el inventario permanezca bloqueado durante el tutorial. Cambiar este comportamiento rompería la prueba y el contrato de UI existente.
- Conclusión: no se modifica el guard.

### (c) `EnsureScrollRectSetup` duplicando `ScrollRect`/`RectMask2D` o rompiendo el layout de `PreservationUI` — **FALSO POSITIVO**

- **Una sola construcción**: `PreservationUI.EnsureUIHierarchy()` retorna de inmediato si `panelRoot != null` (`PreservationUI.cs:470-472`), y `Start()` lo invoca una única vez (`PreservationUI.cs:46-55`). No hay rutas que lo llamen repetidamente.
- **Jerarquía idéntica y compatible**:
  - `Container` se crea con `VerticalLayoutGroup` (`spacing = 8`, `childForceExpandWidth = true`, `childForceExpandHeight = false`), anclas top-stretch `(0,1)-(1,1)` y pivote `(0.5,1)` con offsets cero (`PreservationUI.cs:549-563`).
  - `UIScrollHelper.EnsureScrollRectSetup(contentContainer, isGrid: false)` (`UIScrollHelper.cs:13-98`) reutiliza `ContentSizeFitter` si existe y lo agrega una sola vez (`20-23`); fija las mismas anclas y pivote top-stretch (`26-28`); y como `isGrid: false` no toca `GridLayoutGroup` (`31-43`), por lo que no interfiere con el `VerticalLayoutGroup`.
  - En `Container` no hay `ScrollRect` aún (su padre `ContentScroll` se creó solo con `RectTransform`, `PreservationUI.cs:540-551`), por lo que `GetComponentInParent<ScrollRect>()` devuelve `null` y la rama de respaldo agrega **un único** `ScrollRect`, **un** `RectMask2D` (solo si no hay `Mask`) y **un** `Image` semitransparente (`alpha = 0.001`, `raycastTarget = true`) al padre `ContentScroll` (`UIScrollHelper.cs:46-74`).
  - Si se invocara de nuevo sobre la misma jerarquía activa, `GetComponentInParent<ScrollRect>()` encontraría el `ScrollRect` existente y solo reasignaría `content`/viewport; las comprobaciones `GetComponent<RectMask2D>() == null && GetComponent<Mask>() == null` (`60`, `92`) evitan duplicados. No hay generación de componentes duplicados.
- **Layout y botón cerrar**: el `ContentScroll` tiene `offsetMin.y = 60` y el botón cerrar se crea después como hijo posterior de `panelRoot` (`PreservationUI.cs:568-591`), quedando por encima en orden de dibujo y fuera del área del scroll; no se solapa. El `Image`/`RectMask2D` añadido al `ContentScroll` es el catcher estándar del scroll dentro del modal y no afecta la navegación interna.
- **Integridad al abrir/cerrar**: el panel nace activo durante `Start()` para crear la jerarquía y se desactiva al final (`PreservationUI.cs:55`); al estar inactivo no intercepta raycasts ni bloquea el HUD.
- Conclusión: no se modifica.

### (d) Cerrar inventario devuelve foco y no deja joystick/HUD bloqueados — **FALSO POSITIVO**

- `InventoryUI.Close()` (`InventoryUI.cs:404-410`) hace `EscapeRouter.Unregister(this)`, `SetBackdropActive(false)` (que pone `backdropImage.raycastTarget = false` y `backdropRoot.SetActive(false)`, `288-292`) y desactiva `panelRoot`.
- Inmediatamente después, `IsOpen()` (`InventoryUI.cs:375-380`) devuelve `false` porque `panelRoot.activeInHierarchy` es falso. Por tanto `UIInputFocusGuard.IsModalBlockingWorld` (`UIInputFocusGuard.cs:40-73`) deja de reportar bloqueo, y `BlocksWorldMovementAndCamera` (`75-76`) se libera para joystick/cámara/movimiento en el mismo frame.
- El HUD queda clicable: el backdrop queda inactivo y con `raycastTarget = false`, y el panel queda desactivado; no existe overlay fantasma.
- `InventoryUI` no contiene `InputField` ni controles de texto, por lo que no queda foco de teclado/texto pendiente que requiera `ReleaseTextFocus`.
- `OnDisable()` (`71-75`) repite `EscapeRouter.Unregister(this)` y `SetBackdropActive(false)`, cubriendo desactivaciones externas (cambios de escena/transición) sin dejar el backdrop encendido.
- Conclusión: no se modifica.

---

## 3. Hallazgos fuera del alcance de los cambios de Antigravity (pendientes, no editados)

Se documentan para una tarea futura autorizada; **no** se tocaron porque son preexistentes y ajenos a los cambios revisados:

1. **`PhoneUIController.TogglePhone` / `OpenToView` no cierran `OrderBoardUI`**: si el teléfono se abre con la pizarra de comandas abierta (por ejemplo con la tecla `P`), ambas interfaces pueden coexistir. La exclusión mutua teléfono↔pizarra queda pendiente de definición de producto. No afecta a los cuatro riesgos de esta revisión ni a los cambios de Antigravity.
2. **`PreservationUI` modal sin uso activo**: `OpenTab()` deriva a `ApplianceWorkstation.OpenNearest(...)` (`PreservationUI.cs:74-82`), que abre `CookStationUI`; el modal propio de `PreservationUI` no se activa desde ninguna ruta y carece de registro en `EscapeRouter` y de dimmer de cierre exterior. Preexistente.
3. **`UIScrollHelper` y objetos inactivos**: `container.GetComponentInParent<ScrollRect>()` (`UIScrollHelper.cs:46`) excluye por defecto objetos inactivos, con respaldo en `parent.GetComponent<ScrollRect>()` (`49-53`). En `PreservationUI` la jerarquía se construye con el panel activo, por lo que no afecta; observación de robustez preexistente.
4. **Mock de `InventoryUI.Open()`**: como se indicó en (a), la comprobación de pizarra depende de `panelRoot.activeInHierarchy`; en pruebas con `panelRoot == null` el cierre se omite silenciosamente. No es un fallo de producción.

---

## 4. Limitaciones de verificación

- **`python Reports/Dispatch/precompila.py` NO se ejecutó**: esta sesión no dispone de herramienta de shell/ejecución de comandos. Queda pendiente ejecutarlo en un entorno con shell/consola.
- **`git diff` no disponible** por la misma limitación; la revisión se realizó sobre el estado actual de los archivos y las afirmaciones de `QA_INVENTARIO_REFRI.md`, verificando que cada cambio reportado existe en código.
- **Pruebas Unity no ejecutadas** por instrucción expresa (`NO ejecutes Unity`). `InventarioRefriEditModeTests.cs` existe y se revisó estáticamente (5 pruebas, sin `while` sin límite), pero no se corrió el Test Runner.

---

## 5. Recomendaciones

1. Ejecutar `python Reports/Dispatch/precompila.py` y la suite EditMode (`InventarioRefriEditModeTests`, `QaInventarioUiEditModeTests`, `BotonAtrasEditModeTests`, `BackButtonRouterEditModeTests`) en un entorno con shell/Unity antes de integrar.
2. Mantener sin cambios el guard de tutorial y el setup de scroll de `PreservationUI`: son correctos y están cubiertos por pruebas existentes/nuevas.
3. Abrir una tarea separada y autorizada si se desea cerrar la brecha de exclusión mutua teléfono↔pizarra y la higiene de `PreservationUI` (Escape/dimmer), fuera del alcance de esta revisión.

---

## 6. Archivos tocados en esta revisión

- **Creado**: `Reports/L4_12/AGY/REV_INVENTARIO_REFRI.md` (este informe).
- **Código de producción**: sin ediciones. No se modificó ningún script, escena, asset, `.meta` ni las pruebas.
