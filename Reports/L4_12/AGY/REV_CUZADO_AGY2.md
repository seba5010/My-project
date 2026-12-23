# REV_CUZADO_AGY2 — Revisión cruzada de los cambios de interfaz de Antigravity (2026-12-22)

- **Revisor**: SubQ Savant 1.4 Free (OpenCode)
- **Tarea**: `REV_CRUZADO_AGY2` (solo revisión; corregir únicamente bugs claros)
- **Informes revisados**: `QA_TUTORIAL_UI`, `QA_COMANDAS`, `QA_INVENTARIO_UI`, `QA_PROLOGO_UI`, `QA_MAESTRIA_UI`, `QA_BURBUJAS_CLIENTES`, `QA_TRANSICIONES`, `QA_TEL_MISIONES_RECETARIO`, `QA_TEL_LANZADOR`, `QA_DIALOGOS_FLOTANTES`, `QA_CATALOGO_CONSTRUIR`
- **Método**: lectura cruzada informe ↔ código actual, verificando cada afirmación `archivo:línea`, buscando regresiones (trabajo pesado en `Update`, `DestroyImmediate` en PlayMode, botones que quedan deshabilitados, guardas demasiado estrictas, suscripciones sin desuscribir, contradicciones con `AGENTS.md`) y comprobando con `grep` que los miembros usados existan.
- **Restricciones respetadas**: sin ejecutar Unity, sin comandos `git`, sin tocar arte, escenas, `SaveData`, precios ni fórmulas. No hay shell disponible en esta sesión (solo lectura/escritura de archivos), por lo que no se pudo hacer diff ni compilar.
- **Concurrencia**: otros agentes editan en paralelo. Se excluyó deliberadamente de esta revisión (no se leyeron sus ediciones ni se editaron): `Assets/_Projet/Scripts/Input/`, `UIInputFocusGuard.cs`, `HUDController.cs`, `PauseMenuUI.cs`, `PlayerController.cs`, `SaveManager.cs`, `MainMenuController.cs`, `BootManager.cs` y todas las pruebas. Por ello `QA_TRANSICIONES` (Boot/Menú/Pausa) solo se cruza leyendo sus referencias desde el resto del código.

---

## 0. Veredicto resumido

| Informe | Archivos de producción revisados | Veredicto |
| :--- | :--- | :--- |
| QA_TUTORIAL_UI | `TutorialUI.cs`, `TutorialTargetIndicator.cs`, `ContextualTutorialManager.cs` | **OK** (observaciones O1, O2, O3) |
| QA_COMANDAS | `OrderBoardUI.cs`, `OrderCardUI.cs`, `OrderBoardInitializer.cs`, `TableOrderNotesUI.cs`, `DaySummaryUI.cs` | **OK** (observación O4) |
| QA_INVENTARIO_UI | `InventoryUI.cs`, `BuildUI.cs` (HUDController excluido) | **OK** (observación O5) |
| QA_PROLOGO_UI | `PrologueController.cs`, `PrologueVisualController.cs` | **OK** |
| QA_MAESTRIA_UI | `RecipeMasteryUI.cs`, `RecipeLockTooltip.cs` | **OK** (observación O6) |
| QA_BURBUJAS_CLIENTES | `CustomerController.cs`, `CustomerPatienceCountdownUI.cs`, `NarrativeBubbleUI.cs`, `ServiceRecoveryPresenter.cs` | **OK** (observación O7) |
| QA_TRANSICIONES | — (solo `BootManager`, `MainMenuController`, `PauseMenuUI`: excluidos por edición paralela) | **NO REVISADO EN CÓDIGO** |
| QA_TEL_MISIONES_RECETARIO | `PhoneUIController.Missions.cs`, `PhoneUIController.RecipeBook.cs` | **OK** |
| QA_TEL_LANZADOR | `PhoneUIController.Apps.cs`, `PhoneUIController.Milagros.cs` | **OK** |
| QA_DIALOGOS_FLOTANTES | `HelperIntroDialogUI.cs`, `NPCConversationDialogueUI.cs`, `FloatingText.cs`, `FloatingTextManager.cs` | **OK** |
| QA_CATALOGO_CONSTRUIR | `BuildUI.cs` | **OK** (observaciones O5, O8) |

**Sin regresiones claras que corregir. No se editó ningún archivo de código en esta revisión** (ver sección 3).

---

## 1. Qué se verificó en cada categoría de riesgo

1. **Trabajo pesado en `Update`**:
   - `TutorialUI.Update` (`TutorialUI.cs:76-113`) solo hace trabajo ligero: `RelocateIfOverlappingTarget` (`:623-669`) usa `RectTransform` propios y el singleton del indicador; `SetPanelAnchor` (`:671-679`) solo escribe cuando el valor cambia; no hay `Find*` ni `GetComponent` en bucle.
   - `TutorialTargetIndicator.Update` (`:266-327`) limita las consultas caras de servicio/teléfono a cada 0.25 s (`nextServiceCheck`, `:112, 170`) y `OrderedTableCache.GetTables` (`TableOrderNotesUI.cs:594-620`) solo consulta la escena cuando la lista activa cambió.
   - `BuildUI.Update` (`BuildUI.cs:507-517`) usa `SyncCatalogPlacementCollapse` con caché (`:519-552`, retorna si el estado no cambió) y `UpdateContextualBar` (`:592-679`) que solo crea la barra una vez.
   - `DaySummaryUI.Update` (`:94-114`) acota la búsqueda de `RestaurantOperatingManager` a 1 s y solo mientras no está enlazado.
   - `RecipeMasteryUI.Update`/`LateUpdate` (`:172-200`) salen temprano si el panel está cerrado y `AdaptToScreen` (`:246-293`) cachea por `Screen.safeArea`/resolución/scaleFactor.
   - `CustomerController.UpdateOrderBubbleBobbingOrLayout` (`:688-…)` usa cachés (`EnsureBubbleChildCache`, `ResolveCharacterRenderer` con `characterRenderer` cacheado); `ComputeNeighborBubbleOffset` (`:1120-1150`) es O(n) sobre clientes con burbuja y se poda sola.
   - `FloatingTextManager.Update` (`FloatingTextManager.cs:59-67`), `ServiceRecoveryPresenter.Update` (`:110-137`), `HelperIntroDialogUI.Update` (`:88-116`) y `NPCConversationDialogueUI.Update` (`:67-89`) son comprobaciones baratas, con salida temprana cuando el modal no está visible.
2. **`DestroyImmediate` en modo juego**: todos los usos nuevos están guardados con `Application.isPlaying` (`OrderBoardUI.cs:420-421, 567-568`; `InventoryUI.cs:81-82, 424-425`; `CustomerController.cs:511-512`; `HelperIntroDialogUI.cs:69-76, 457-458, 476-477`; `FloatingTextManager.cs:43-44`; `BuildUI.cs:326-329`; `TutorialTargetIndicator.cs:408-409`). No se encontró ninguno sin guarda en una ruta de runtime.
3. **Botones que quedan `interactable = false` para siempre**:
   - `PhoneUIController.Milagros.cs:241-258`: restaura `btn.interactable = true` y `equipTriggered = false` si `EquipMiracle` falla.
   - `PhoneUIController.Missions.cs:838-868`: restaura `claimButton.interactable` si `CompleteQuest` no completa.
   - `PrologueController.SkipIntro` (`:622-687`) y `ResetEntryStateForRetry` (`:1059-1069`) rehabilitan `skipIntroBtn`, `enterRestaurantBtn` y `backFromWelcomeBtn` si la transición falla.
   - `HelperIntroDialogUI.UpdatePreview` (`:504-542`) rehabilita los botones de atuendo cuando hay personaje seleccionado.
4. **Guardas demasiado estrictas**: `InventoryUI.IsBlockedByPhoneOrTutorial` (`InventoryUI.cs:105-112`), `RecipeMasteryUI.IsBlockedByPhoneOrTutorial` (`:130-137`) y `BuildUI.OpenStorageTab` (`:205-213`) solo bloquean si el panel del tutorial está realmente `activeInHierarchy` (no basta con que `TutorialUI.Instance` exista) y después del tutorial el panel queda desactivado por `HideTutorialPanel` (`TutorialUI.cs:225-236`). `ContextualTutorialManager.CanShowContextualBanner` (`:61-68`) usa `isTutorialActive`, que `TutorialManager.CompleteTutorial` (`TutorialManager.cs:238-254`) pone en `false`. No hay bloqueo permanente por tutorial terminado u oculto.
5. **Suscripciones sin desuscribir**: verificadas en los archivos revisados (`RecipeMasteryUI` `Awake`/`OnDestroy` `:91-106`; `BuildUI` `OnEnable`/`OnDisable` `:68-85`; `InventoryUI` `Start`/`OnDestroy` `:58-87`; `FloatingTextManager` `Awake`/`OnDestroy` `:30-52`; `ContextualTutorialManager` `OnEnable`/`OnDisable` `:89-101`; `TableOrderNotesUI` `RegisterEvents`/`UnregisterEvents` idempotentes `:108-122`; `DaySummaryUI` `SubscribeToShiftSummary`/`UnsubscribeFromShiftSummary` `:527-539`; `OrderBoardUI` banderas `_subscribed`/`_workerSubscribed` `:192-236`; `PrologueVisualController` `OnEnable`/`OnDisable` `:49-57`).
6. **Contradicciones con `AGENTS.md`**: sin hallazgos. Los paneles de mayor `sortingOrder` siguen inactivos por defecto (R27/4.6.1), no se rotan muebles en Z (4.7), no se tocó arte ni escenas, no se introdujeron halos frontales en cocina (regla 10) y no se añadieron botones de tienda genéricos (regla 11).

---

## 2. Observaciones de bajo impacto (no son bugs claros; no se cambiaron)

- **O1 · `ContextualTutorialManager.cs:70-87` (baja)**: la cola de tips pendientes tiene capacidad 1. Si mientras el tutorial principal está activo se disparan dos tips distintos, el segundo se descarta (no se marca `PlayerPrefs`, por lo que solo reaparece si el evento se repite). Mitigación natural, no pérdida permanente garantizada.
- **O2 · `TutorialUI.cs:92-95` (baja)**: `RelocateIfOverlappingTarget` corre cada frame incluso con el panel oculto. Es trabajo ligero (sin `Find`/`GetComponent` en bucle), pero podría añadirse un retorno temprano si el panel no está activo. No se cambió por ser micro-optimización, no un defecto verificado.
- **O3 · `TutorialTargetIndicator.cs:329-344` (baja, de diseño)**: `PointToTransform` mueve la cámara al objetivo (`CameraController2D.FocusOn`) en cada cambio de paso del tutorial. Puede competir con el desplazamiento manual del jugador, pero es intencional según el comentario del código.
- **O4 · `OrderBoardUI.cs:370-398` (baja, cosmética)**: `Close()` desactiva el panel de inmediato, por lo que el fade-out de `Update` (`:155-167`) ya no llega a verse. Es consecuencia directa de la corrección de raycasts; no afecta funcionalidad.
- **O5 · `BuildUI.cs:87-94` (baja, rendimiento)**: `HandleCoinsChanged` repuebla todo el catálogo en cada cambio de monedas mientras el panel está abierto (evento, no cada frame). Con muchas compras/ventas seguidas puede notarse; una solución óptima exigiría actualizar solo las etiquetas de precio y quedó fuera de un cambio mínimo.
- **O6 · `RecipeMasteryUI.cs:128` (baja)**: `IsOpen` usa `panelRoot.activeSelf`; si el anfitrión estuviera desactivado devolvería `true`. Es mejor que el `|| gameObject.activeSelf` anterior y no produce efectos sobre `Update`/`LateUpdate` (no corren con el objeto inactivo).
- **O7 · `CustomerController.cs:1120-1150` (baja)**: `ComputeNeighborBubbleOffset` recorre la lista estática de clientes con burbuja cada frame por cliente (O(n²) con n pequeño). La lista se poda en `OnDisable` (`:2985-2992`) y en el propio bucle, sin fugas verificadas.
- **O8 · `BuildUI.cs:523-552` (baja)**: si `itemsContainer` fuese `null`, la caché de colapso no evita repetir cada frame la reasignación de color/raycast del panel. En operación normal `itemsContainer` está poblado por `PopulateCatalog`, por lo que no se reproduce.
- **O9 · Discrepancias de líneas en los informes de AGY (baja, documentación)**: varios `archivo:línea` de los informes apuntan a posiciones previas a sus propias ediciones (p. ej. `ShowNarrativeDialogue` está en `CustomerController.cs:2525`, no 2494-2518; la tipografía de `RecipeLockTooltip` está en `:93`, no en `:67/89`). El contenido existe; no usar esos números como fuente de verdad.

---

## 3. Correcciones aplicadas

**Ninguna.** Tras verificar cada afirmación en el código no se encontró ningún bug claro (regresión) en los 26 archivos de producción revisados que justifique una edición. Los ítems de la sección 2 son observaciones de bajo impacto o de diseño, no defectos verificados; aplicar cambios en ellos violaría la regla de cambio mínimo y seguro.

---

## 4. Verificación

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Compilación**: no ejecutada (sin shell en esta sesión). Sí se verificó por `grep` que todos los miembros referenciados por el código nuevo existen en el árbol (`PhoneUIController.BlocksWorldInput`/`PhoneTab`, `QuestManager.IsCityBoundDailyQuest`, `GameEvents.OnDishReady`/`OnRecipeMasteryUpgraded`/`OnCustomerServed`/`OnLevelUp`/`OnCoinsChanged`, `UIInputFocusGuard.HandleEscapeForTextFocus`/`IsGamepadBackPressed`/`IsTextInputFocused`, `UIFontHelper.GetCozyFont`/`ScaleFontSize`, `UIDesignTheme.ColorTextLight`/`MinButtonHeight`, `SaveManager.IsNonRestaurantGameplayScene`).
- **Estático**: revisión cruzada de los 11 informes contra el código actual, búsqueda de patrones de regresión con `grep` (DestroyImmediate, `Update(`, `interactable = false`, `+=` de eventos, `Find*` en Update) y comprobación de entrada/salida de cada suscripción estática.
- **Archivos de producción revisados (26)**: `TutorialUI.cs`, `TutorialTargetIndicator.cs`, `ContextualTutorialManager.cs`, `OrderBoardUI.cs`, `OrderCardUI.cs`, `OrderBoardInitializer.cs`, `TableOrderNotesUI.cs`, `DaySummaryUI.cs`, `InventoryUI.cs`, `BuildUI.cs`, `PrologueController.cs`, `PrologueVisualController.cs`, `RecipeMasteryUI.cs`, `RecipeLockTooltip.cs`, `CustomerController.cs`, `CustomerPatienceCountdownUI.cs`, `NarrativeBubbleUI.cs`, `ServiceRecoveryPresenter.cs`, `PhoneUIController.Missions.cs`, `PhoneUIController.RecipeBook.cs`, `PhoneUIController.Apps.cs`, `PhoneUIController.Milagros.cs`, `HelperIntroDialogUI.cs`, `NPCConversationDialogueUI.cs`, `FloatingText.cs`, `FloatingTextManager.cs`.
