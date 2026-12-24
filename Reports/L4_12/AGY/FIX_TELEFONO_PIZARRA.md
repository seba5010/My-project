# FIX_TELEFONO_PIZARRA — Exclusión mutua Teléfono ↔ Pizarra de Comandas

- **Fecha**: 2026-12-24
- **Ámbito**: `Assets/_Projet/Scripts/UI/PhoneUIController.cs`, nueva prueba `Assets/_Projet/Scripts/Core/Editor/TelefonoPizarraEditModeTests.cs` y este informe.
- **Origen**: `Reports/L4_12/AGY/REV_INVENTARIO_REFRI.md`, sección 3, punto 1.

## 1. Hallazgo verificado en código

- En `PhoneUIController.TogglePhone()` (rama de apertura) se cerraban `CookStationUI`, `DaySummaryUI`, `InventoryUI` y `StaffMenuUI`, pero no `OrderBoardUI`.
- En `PhoneUIController.OpenToView()` (rama `!opened`) ocurría exactamente lo mismo.
- `OrderBoardUI.Close()` es idempotente: si `_isOpen` es falso aplica el estado visual cerrado; si es verdadero desactiva `panelRoot`/`backdropRoot`, oculta `workersPanelRoot`, desregistra `EscapeRouter` y desactiva el `GraphicRaycaster` de su canvas. No abre ni cierra el teléfono, por lo que no genera ciclo.
- `OrderBoardUI.Open()` no se modificó: abrir la pizarra con el teléfono abierto sigue funcionando como hoy (la pizarra se abre y el teléfono permanece abierto).

## 2. Cambios realizados

### `Assets/_Projet/Scripts/UI/PhoneUIController.cs`

Se añadió, siguiendo el mismo patrón que `StaffMenuUI` y el resto de paneles, una línea en ambas rutas de apertura del teléfono:

- `TogglePhone()` (rama `if (opened)`):
  ```csharp
  if (OrderBoardUI.Instance != null) OrderBoardUI.Instance.Close();
  ```
- `OpenToView(View view)` (rama `if (!opened)`):
  ```csharp
  if (OrderBoardUI.Instance != null) OrderBoardUI.Instance.Close();
  ```

No se cambiaron firmas de métodos ni se tocaron otros archivos de producción. No se modificó `SaveManager.cs`, `OrderBoardUI.cs`, `QuestSO.cs`, `SaveData.cs`, escenas, arte ni fórmulas de precios/tiempos.

### `Assets/_Projet/Scripts/Core/Editor/TelefonoPizarraEditModeTests.cs` (nuevo)

Pruebas EditMode con `MockSaveManager` (sin `DontDestroyOnLoad`, sin `while`), restaurando en `TearDown` dentro de `try/finally` todo el estado estático afectado escribiendo miembros reales/campos o setters privados existentes (nunca propiedades sin setter):

1. `TogglePhone_WithOrderBoardOpen_ClosesBoard_WithoutCycle_AndCanReopenAfter`:
   - Abre la pizarra y luego llama `TogglePhone()`: el teléfono queda abierto, la pizarra cerrada (`panelRoot`, `backdropRoot`, `_isOpen`), solo el teléfono queda en `EscapeRouter` (sin ciclo).
   - Un segundo `TogglePhone()` cierra el teléfono y la pizarra sigue cerrada.
   - Tras cerrar el teléfono, la pizarra puede reabrirse normalmente.
2. `OpenToView_WithOrderBoardOpen_ClosesBoard_AndOpensPhone`:
   - Con la pizarra abierta, `OpenToView(View.Misiones)` abre el teléfono en esa vista y cierra la pizarra; `EscapeRouter` contiene solo al teléfono.
3. `OrderBoardOpen_WithPhoneOpen_StillOpensAsBefore_AndDoesNotClosePhone`:
   - Con el teléfono abierto, `OrderBoardUI.Open()` sigue abriendo la pizarra y el teléfono permanece abierto; cerrar la pizarra no altera al teléfono.

## 3. Verificación

- Revisión estática de usos y ciclo: `OrderBoardUI.Close()` no contiene llamadas a `PhoneUIController` ni a `TogglePhone`/`OpenToView`; no hay recursión posible.
- `grep` previo en `Assets/_Projet/Scripts/Core/Editor/` constató que no se cambiaron firmas públicas; las pruebas existentes (`TelefonoAppsEditModeTests`, `InventarioRefriEditModeTests`) siguen siendo compatibles.
- **`python Reports/Dispatch/precompila.py` NO se pudo ejecutar**: esta sesión no dispone de herramienta de shell/ejecución de procesos (solo edición/lectura de archivos). Queda pendiente ejecutarlo en un entorno con consola.
- **Unity no se ejecutó** por instrucción expresa de la tarea.

## 4. Pendientes

- Ejecutar `python Reports/Dispatch/precompila.py` y correr en Unity EditMode la suite `TelefonoPizarraEditModeTests` junto con `TelefonoAppsEditModeTests`, `InventarioRefriEditModeTests`, `BotonAtrasEditModeTests` y `BackButtonRouterEditModeTests`.
- No se requirió editar ningún otro archivo fuera de los permitidos en esta tarea.
