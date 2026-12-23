# VDC-L3-03

Rutas de código relativas a `Assets/_Projet/Scripts`.

## Estado heredado (verificado, no rehecho)

Antigravity ya había entregado la base de la tarjeta; esta sesión la completó:

- Panel inferior con anclas abajo-centro: `UI/DaySummaryUI.cs:181-185` (`anchorMin = anchorMax = (0.5, 0)`, nunca centro absoluto R14).
- Aparición al cerrar el restaurante tras un servicio activo: `UI/DaySummaryUI.cs:441-458` sobre `Managers/RestaurantOperatingManager.cs:26,141` (`OnOperatingPhaseChanged`).
- Contadores del día: `Managers/DayStatsTracker.cs:39-51` (ingresos, clientes, propinas, milagros, misiones), reset al abrir `:263-266` e historial en `PlayerPrefs` al cerrar `:267-271`.
- Línea "Mañana:": `UI/DaySummaryUI.cs:409-426` con `QuestManager.GetNextObjective()` (`Managers/QuestManager.cs:605`).
- Creación en el arranque del restaurante sin depender de la ciudad: `Core/RestaurantBootstrap.cs:104-105,611-630` (solo rama `!inCity`).
- Evidencia previa: `Reports/L4_12/pass10..pass21/editmode.xml` con la suite antigua en verde.

## Completado en esta sesión

- **Estrellas**: `UI/DaySummaryUI.cs:35,238,384-385,402-406` agrega el campo `Estrellas: N/5` con `ReputationMilestones.ReadCurrentStars()` (`Progression/ReputationMilestones.cs:106-123`, 20 puntos de reputación por estrella). La fila 3 del cuerpo queda `Misiones avanzadas | Estrellas`; se conserva `Milagros usados` en la fila 2.
- **Toque exterior**: `UI/DaySummaryUI.cs:27,154-175,330-333,354-357` agrega un catcher transparente de pantalla completa como primer hermano (detrás del panel), activo solo mientras el resumen se ve. El fondo del panel (`:187-191`) sí recibe raycast para que un clic sobre el panel no lo cierre.
- **ESC**: la lógica se extrajo a `HandleEscapePressed()` (`UI/DaySummaryUI.cs:93-109`) manteniendo el comportamiento (primero libera foco de texto, si no hay, cierra) para poder probarla en EditMode.

## Tests

- `Core/Editor/DaySummaryUIEditModeTests.cs` (7):
  - `:152` aparece al cerrar y parte oculto;
  - `:166` anclas inferiores (R14);
  - `:181` campos requeridos con contadores reales, estrellas (`2/5` con reputación 40) y "Mañana:";
  - `:261` formato de estrellas con clamp y culturas sin decimales;
  - `:269` toque exterior cierra y el catcher solo vive con el panel;
  - `:291` ESC cierra;
  - `:303` higiene de raycasts, X último hermano y fuente mínima 14 pt.
- `Core/Editor/DayStatsTrackerEditModeTests.cs` (11) se conserva sin cambios.
- Respado/restauración de `PlayerPrefs` (`VDC_DayHistory`) en `SetUp`/`TearDown` del test del panel (`:77-78,146-148`) para no tocar datos reales del jugador.

## No ejecutado

No se ejecutó Unity ni la suite EditMode en esta sesión (sin terminal/Unity disponibles): compilación y pruebas quedan para Claude. Sin cambios en escenas, arte, `.meta` existentes, `SaveData.cs` ni operaciones de Git.

## DAYSUMMARY_FIX (2026-12-17, seguimiento de la pasada 37)

Motivo, desde `Reports/L4_12/pass37/editmode.xml`:

- `DaySummary_RaycastHygiene_CloseButtonLastSibling_AndMinFontSize14` falló porque el bucle exigía `raycastTarget = false` al fondo `DaySummaryPanel`. Ese fondo es la superficie del modal y sí debe bloquear el clic (AGENTS.md §4.6.1); el diseño de `DaySummaryUI` ya lo hacía a propósito.
- 3 pruebas más fallaron con `SetUp/TearDown: Non-static method requires a target`: el fixture que corrió la pasada estaba a medio editar (NUnit invocó un método de instancia sin objeto). La clase y `[SetUp]/[TearDown]` actuales son de instancia.

Cambios:

- `Core/Editor/DaySummaryUIEditModeTests.cs`:
  - El test de higiene ahora exige explícitamente el contrato §4.6.1: fondo de `DaySummaryPanel` con `raycastTarget = true`; todos los demás gráficos no interactivos (textos, iconos y decoraciones) en `false`; X interactiva (`raycastTarget = true`) y último hermano tanto al mostrar como tras `RefreshContent()`; catcher exterior transparente, receptor de raycast y activo solo con el resumen visible, desactivándose al cerrar con la X.
  - Se dejó documentado sobre `[SetUp]` que los métodos deben ser de instancia y la clase no `static`.
- `UI/DaySummaryUI.cs`: sin cambios; ya cumple (fondo del panel `:187-191`, catcher `:154-175,330-357`, X `:291,340-343,393-396`).

Verificación: relectura completa del archivo de pruebas (432 líneas) tras guardarlo; `#if UNITY_EDITOR`/`#endif` cerrados, llaves balanceadas y solo tipos/APIs existentes. No se ejecutó Unity (prohibido en esta tarea): compilación y suite EditMode quedan como `NOT_RUN` para la revisión de Claude. Sin cambios en escenas, arte, `.meta`, `SaveData.cs`, ni operaciones de Git.
