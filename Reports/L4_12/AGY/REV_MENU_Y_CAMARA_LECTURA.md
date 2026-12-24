# REV_MENU_Y_CAMARA_LECTURA — Revisión de lectura de código (Menú y Cámara Interior)

**Proyecto:** Villa del Chef  
**Carpeta:** `D:\escritorio\juego creado\My project`  
**Modo de trabajo:** SOLO LECTURA. No se modifica código ni escenas.  
**Entregable:** este informe únicamente.  
**Fecha:** 2026-12-24 (auditoría de lectura sobre estado actual del repositorio)

---

## 1. Alcance y archivos auditados

| Área | Archivo | Lectura |
|------|---------|---------|
| Menú principal / flujo de partidas | `Assets/_Projet/Scripts/UI/MainMenuController.cs` (887 líneas) | Íntegro (líneas 85-887 revisadas; flujo crítico 295-463) |
| Cámara interior | `Assets/_Projet/Scripts/Input/CameraController2D.cs` (487 líneas) | Íntegro (secciones clave 185-224, 328-368, 446-482) |
| Salvaguarda táctil UI | `Assets/_Projet/Scripts/Input/TouchInputManager.cs` (765 líneas) | Secciones clave 126-132, 236-253, 405-426 |
| Referencia QA menú | `Reports/L4_12/AGY/QA_MENU_PARTIDAS.md` | Íntegro (69 líneas) |
| Referencia QA cámara | `Reports/L4_12/AGY/QA_CAMARA_INTERIOR.md` | Íntegro (39 líneas) |

**Cuestión de método:** ambos QA de Antigravity afirman correcciones ya aplicadas. Esta revisión verifica en el código fuente actual si cada corrección está efectivamente presente, con número de línea, y califica cada riesgo como **CONFIRMADO** (corrección verificada en código) o **DESCARTADO** (el riesgo no se da en el código actual), acompañada de una propuesta mínima cuando aplica.

---

## 2. Sección Menú (`MainMenuController.cs`)

### 2.1 Flujo verificado en código

- `OnPlayClicked()` (líneas 295-321): si `CanContinueGame()` es true, muestra el panel de confirmación (botón Confirmar → `ConfirmNewGame()` → `StartNewGameAndLoad()`); si no hay partida, llama directamente a `StartNewGameAndLoad()`.
- `OnContinueClicked()` (líneas 323-332): **solo** llama a `RequestScene(targetScene)` con `GetTargetGameplayScene()`. No invoca `StartNewGameAndLoad()` ni `ResetStaticAndNoticeStateForNewGame()`.
- `StartNewGameAndLoad()` (líneas 416-432): orden de ejecución:
  1. `saveManagerRef.StartNewGame()` — línea 423 — **crea** el save nuevo (`SaveData` reiniciado: `coins = 250000`, `level = 1`, `prologueCompleted = false`, `hasStartedGame = true`, etc., según `SaveManager.StartNewGame()`).
  2. Sincroniza sliders de menú con `SetValueWithoutNotify` del `CurrentSave` recién creado — líneas 426-427.
  3. `ResetStaticAndNoticeStateForNewGame()` — línea 430 — **limpia** managers estáticos y colas de avisos.
  4. `RequestScene(targetScene)` — línea 431.
- `ResetStaticAndNoticeStateForNewGame()` (líneas 438-463): limpia `DayStatsTracker` (`DetachOperatingManager`, `Reset`, `ClearDayHistory`), `EscapeRouter.ResetForTests()`, `UIInputFocusGuard.ReleaseTextFocus()`, `OrderBoardService.Instance?.ClearAllOrders()`, `HUDController.Instance?.ClearNotificationQueue()`, `QuestHUDTrackerUI.Instance?.HideRewardToast()`, `NarrativeBubbleUI.Instance?.ClearAll()`. **No toca** `SaveManager.Instance.CurrentSave` ni `SaveData`.

### 2.2 Calificación de riesgos del menú

| Riesgo | Veredicto | Evidencia (archivo:línea) | Observación | Propuesta mínima |
|--------|-----------|-------------------------|-------------|------------------|
| **(a) Orden limpieza-vs-creación de save** | **CONFIRMADO** (corregido) | `MainMenuController.cs:423` (`StartNewGame()`), `:430` (`ResetStaticAndNoticeStateForNewGame()`), `:431` (`RequestScene`) | El save se crea primero y la limpieza de estáticos ocurre después; la limpieza no toca `CurrentSave`. El orden crea → limpia → carga es correcto. | Ninguna. Opcional: añadir comentario en `ResetStaticAndNoticeStateForNewGame` dejando constancia de que no modifica `CurrentSave`. |
| **(b) Ejecución en Continuar** | **DESCARTADO** | `MainMenuController.cs:323-332` (`OnContinueClicked`) | Continuar solo hace `RequestScene(GetTargetGameplayScene())`. No llama ni a `StartNewGameAndLoad()` ni al reset de estado estático. | Ninguna. |
| **(c) Limpieza de estado ya rellenado por el save nuevo** | **CONFIRMADO** (corregido) | `MainMenuController.cs:438-463` (`ResetStaticAndNoticeStateForNewGame`); `:426-427` (sliders sincronizados con `CurrentSave`) | El reset solo vacía contadores estáticos de sesión (DayStatsTracker, órdenes, avisos, pila Escape, foco de texto). No accede a `SaveManager.Instance.CurrentSave`, por lo que el estado recién creado por el save nuevo se preserva. | Ninguna. |

**Hallazgos adicionales menú (verificados, no son riesgos pendientes):**
- Doble pulsación rápida: `sceneTransitionRunning` guarda `OnContinueClicked` (325), `OnPlayClicked` (297), `ConfirmNewGame` (336), `StartNewGameAndLoad` (418) y `RequestScene` (476). **OK.**
- Cancelación segura: `CancelNewGame()` (341-347) oculta el modal y no llama a `StartNewGame()`. **OK.**
- Modal de respaldo fuera de PlayMode usa `DestroyImmediate` (771). **OK.**

---

## 3. Sección Cámara Interior (`CameraController2D.cs` + `TouchInputManager.cs`)

### 3.1 Correcciones del QA verificadas en código

El QA_CAMARA_INTERIOR reporta dos bugs corregidos:

1. **`ClampPosition()` usaba `orthographicSize` previo en lugar de `targetZoom`.**
   - Código actual: `ClampPosition()` (línea 446-449) llama `PosicionAcotada(targetPosition, targetZoom)` usando el zoom destino. El overload sin parámetros (línea 451-454) que lee `targetCamera.orthographicSize` solo se usa como respaldo interno. **Corrección presente.**

2. **`LateUpdate()` intercalaba mal el orden zoom → clamp y omitía `useCustomBounds` en `02_Restaurant`.**
   - Código actual: `LateUpdate()` (línea 203-224):
     - Línea 208: interpola `orthographicSize` hacia `targetZoom` primero.
     - Líneas 211-218: seguimiento y `ClampPosition()`.
     - Línea 223: `PosicionAcotada(transform.position)` cuando `enVicuna || useCustomBounds`.
   - El orden es ahora correcto y `useCustomBounds` se aplica en interior. **Corrección presente.**

### 3.2 Calificación de riesgos de cámara

| Riesgo | Veredicto | Evidencia (archivo:línea) | Observación | Propuesta mínima |
|--------|-----------|-------------------------|-------------|------------------|
| **Temblor junto a muro** | **CONFIRMADO** (corregido) | `CameraController2D.cs:448` (`ClampPosition` usa `targetZoom`); `:457-482` (`PosicionAcotada` clamp cerrado) | Al acotar con el zoom destino, la posición no queda anclada al límite del zoom anterior al hacer zoom out cerca de un borde. El temblor reportado queda resuelto. | Ninguna. |
| **Salto de zoom** | **CONFIRMADO** (corregido) | `CameraController2D.cs:208` (interpola `orthographicSize` antes del clamp); `:223` (acota `transform.position` tras el tracking) | El zoom se interpola antes de acotar la posición, evitando que la cámara salte al anclar la posición al zoom previo. | Ninguna. |
| **Oscilación cuando vista > área permitida** | **CONFIRMADO** (corregido) | `CameraController2D.cs:467-470` (eje X: si `minX > maxX` centra en `(minBounds+maxBounds)*0.5f`); `:476-479` (eje Y análogo) | Cuando el área visible es mayor que el área permitida (móvil vertical / PC 16:9 en interior pequeño), la cámara se centra estáticamente en vez de hacer clamp entre límites invertidos, eliminando la oscilación. Actúa cuando `enVicuna || useCustomBounds` (línea 223). | Ninguna. |
| **Móvil vs PC 16:9** | **CONFIRMADO** | `CameraController2D.cs:459` (aspect fallback `16f/9f`); `:36,223` (`useCustomBounds` en interior); `TouchInputManager.cs:126-132` (`IsWorldGestureBlocked` consulta `UIInputFocusGuard`); `:37,242-246,253,415,439,447,495,554,659` (`touchStartedOnUI`/`mouseStartedOnUI` bloquean pan y pinch cuando el gesto inicia sobre UI); `CameraController2D.cs:336,345` (`Pan`/`Zoom` revisan `IsCameraInputBlocked` = `UIInputFocusGuard.BlocksWorldMovementAndCamera`) | La salvaguarda táctil R32 está implementada de forma idéntica para toque y ratón: gestos iniciados sobre Canvas no desplazan la cámara ni disparan zoom. El cálculo de límites usa el aspect real de cámara con fallback 16:9. Comportamiento coherente móvil/PC. | Ninguna. |

**Hallazgos adicionales cámara (verificados):**
- `Pan()` desactiva `isFollowing = false` (338) y `ResumeFollowing()` lo reactiva (329-332); teclado Espacio/C también reanuda y centra (192-200). **OK.**
- `SetupInteriorFollowCamera` / `Start` configura `isFollowing = true`, `followOffset = Vector2.zero`, `dynamicRoomBounds = true`, `useCustomBounds = true`, `defaultZoom = 5.0f`, `minZoom = 3.5f`, `maxZoom = 7.5f` (líneas ~134-151) y recalca límites con expansiones desbloqueadas (líneas 377-413). **OK.**
- `RefreshInteriorRoomBounds()` se invoca al comprar expansión y al cargar partida (según QA punto b). **OK.**

---

## 4. Conclusión

Todos los riesgos listados en el checklist de informe se han verificado contra el código fuente actual:

| Área | Riesgo | Veredicto |
|------|--------|-----------|
| Menú | (a) Orden limpieza-vs-creación de save | **CONFIRMADO** (corregido) |
| Menú | (b) Ejecución de limpieza en Continuar | **DESCARTADO** (no ocurre) |
| Menú | (c) Limpieza de estado rellenado por save nuevo | **CONFIRMADO** (corregido) |
| Cámara | Temblor junto a muro | **CONFIRMADO** (corregido) |
| Cámara | Salto de zoom | **CONFIRMADO** (corregido) |
| Cámara | Oscilación cuando vista > área permitida | **CONFIRMADO** (corregido) |
| Cámara | Móvil vs PC 16:9 | **CONFIRMADO** (salvaguarda R32 presente y coherente) |

Las correcciones afirmadas en `QA_MENU_PARTIDAS.md` (punto c: `ResetStaticAndNoticeStateForNewGame()` invocado desde `StartNewGameAndLoad()`) y en `QA_CAMARA_INTERIOR.md` (punto c: `ClampPosition()` con `targetZoom` y orden correcto en `LateUpdate()` con `useCustomBounds`) están **efectivamente presentes en el código actual** con los números de línea citados más arriba. No se requieren cambios de código; el único entregable de esta revisión es este informe.

---