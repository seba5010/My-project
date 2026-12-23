# FIX_OBSERVACIONES_O1_O8 — Resolución de observaciones de revisión cruzada y caché de OrderCardUI

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Fuentes**: `Reports/L4_12/AGY/REV_CUZADO_AGY2.md` (observaciones O1–O9) y pendiente de `Reports/L4_12/AGY/FIX_UPDATE_PESADO_B.md` (`OrderCardUI.cs`).
- **Restricciones respetadas**: sin ejecutar Unity, sin comandos `git`, sin borrar archivos, sin instalar paquetes, sin tocar arte `.png`, escenas `.unity`, `SaveData`, fórmulas, `CustomerController.cs`, `Save/`, `Input/` ni `Narrative/`.

---

## 1. Detalle por observación (`archivo:línea`)

| ID | Archivo | Estado | Qué se hizo / Por qué se dejó |
| :--- | :--- | :--- | :--- |
| **O1** | `Assets/_Projet/Scripts/Managers/ContextualTutorialManager.cs:31-62, 73-93` | **RESUELTA** | Se reemplazó la cola de capacidad 1 (`pendingKey`/`pendingTitle`/`pendingMessage`) por una cola FIFO `Queue<PendingBanner> pendingBanners` respaldada por `HashSet<string> pendingKeys` para evitar duplicados. En `Update()` se desencola un tip por frame en cuanto `CanShowContextualBanner()` vuelve a ser `true`. |
| **O2** | `Assets/_Projet/Scripts/UI/TutorialUI.cs:92-95` | **RESUELTA** | Se añadió la guarda `else if (panelRoot != null && panelRoot.activeInHierarchy) RelocateIfOverlappingTarget();` para no ejecutar la reubicación cada frame cuando el panel del tutorial está oculto. |
| **O3** | `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs:329-344` | **DEJADA (diseño)** | `PointToTransform` enfoca intencionalmente la cámara en el objetivo (`CameraController2D.Instance.FocusOn`) al cambiar de paso del tutorial. Cambiarlo alteraría el flujo guiado del jugador, fuera del criterio de cambio mínimo sin impacto visual/funcional. |
| **O4** | `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:155-167, 370-398` | **DEJADA (seguridad)** | `Close()` desactiva `panelRoot`, `backdropRoot` y fija `panelCanvasGroup.alpha = 0f` de forma inmediata para impedir bloqueos residuales de raycasts; reactivar el fade-out cambiaría el comportamiento visual y podría romper expectativas de cierre inmediato. |
| **O5** | `Assets/_Projet/Scripts/UI/BuildUI.cs:87-94` | **DEJADA (riesgo/alcance)** | `HandleCoinsChanged` solo corre por evento mientras el catálogo está abierto (no cada frame). Actualizar únicamente etiquetas y colores de asequibilidad sin repoblar exigiría bifurcar entre tarjetas procedurales y `furnitureCardPrefab`, superando un cambio mínimo seguro. |
| **O6** | `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:128` | **RESUELTA** | Se cambió `IsOpen` de `panelRoot.activeSelf : gameObject.activeSelf` a `panelRoot.activeInHierarchy : gameObject.activeInHierarchy` para no devolver `true` si el objeto anfitrión está inactivo. |
| **O7** | `Assets/_Projet/Scripts/Customers/CustomerController.cs:1120-1150` | **DEJADA (fuera de alcance)** | La instrucción prohíbe expresamente tocar `CustomerController.cs`. Además, la lista de burbujas vecinas es pequeña y se poda en `OnDisable`. |
| **O8** | `Assets/_Projet/Scripts/UI/BuildUI.cs:524` | **RESUELTA** | Se simplificó la guarda de caché de `SyncCatalogPlacementCollapse()` a `if (shouldCollapse == catalogCollapsedForPlacement) return;` (quitando `&& itemsContainer != null`) para evitar reasignar `panelBg.color` y `raycastTarget` cada frame si `itemsContainer` fuera `null`. |
| **O9** | Informes previos de AGY | **DEJADA (documentación)** | Discrepancias menores de números de línea en informes anteriores de AGY; no afecta código en ejecución. |
| **FIX_UPDATE_PESADO_B** | `Assets/_Projet/Scripts/UI/OrderCardUI.cs:34-51, 140-217` | **RESUELTA** | En `OrderCardUI` se añadió caché de estado (`_lastOrderState`, `_hasCachedState`) y de paciencia (`_lastPatienceSecond` con `Mathf.FloorToInt` alineado a `OrderBoardService.FormatTime`, `_lastPatienceWarning`, `_lastPatienceRatio`, `_hasCachedPatience`), reiniciada en `Initialize()`. `UpdateStateDisplay()` y `UpdatePatienceDisplay()` ahora solo reescriben texto, re-estilizan con `UIFontHelper.ApplyCozyStyle` o actualizan la barra cuando cambia el estado, el segundo entero, el umbral crítico (<30%) o la proporción de relleno, manteniendo idéntico resultado visual. |

---

## 2. Verificación

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Verificación estática**:
  - Balance de llaves `{}` (`open == close`, `diff = 0`) en los 5 archivos editados (`ContextualTutorialManager.cs`, `TutorialUI.cs`, `RecipeMasteryUI.cs`, `BuildUI.cs`, `OrderCardUI.cs`).
  - Ausencia de `GetInstanceID` (`0` ocurrencias) en los 5 archivos editados.
  - Verificación de miembros referenciados (`OrderBoardService.FormatTime`, `QaMaestriaUiEditModeTests` sobre `IsOpen`, `Queue<PendingBanner>`, `HashSet<string>`).
