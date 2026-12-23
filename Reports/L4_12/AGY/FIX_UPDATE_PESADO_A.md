# Informe `FIX_UPDATE_PESADO_A`

**Fecha**: 2026-12-22  
**Alcance**: Implementación mínima sin cambios de comportamiento visible para los puntos **1, 3, 4, 5, 7, 8, 9, 11 y 15** de `Reports/L4_12/AGY/AUDIT_UPDATE_PESADO.md`.  
**Exclusiones respetadas**: No se editaron `StaffMenuUI.cs`, `TableOrderNotesUI.cs`, `OrderBoardUI.cs`, `CameraController2D.cs`, `MiracleHUDButton.cs` ni `KitchenPartitionGridSync.cs`. No se ejecutó Unity ni comandos `git`, ni se tocaron `.png`, `.unity`, `SaveData` o fórmulas.

---

## Cambios realizados (`archivo:línea`)

1. **Punto 1 — `Assets/_Projet/Scripts/Customers/CustomerController.cs:662-663,701-720,865-867`**
   - Se añadieron `_nextNeighborBubbleCheckTime` y `_lastNeighborBubbleCustomerCount` para recalcular `ComputeNeighborBubbleOffset()` únicamente cuando el cliente se mueve (`> 0.02f`), cambia `seatedPoseActive`/`currentState`/`_activeBubbleCustomers.Count`, no hay caché previa, o cada `0.15s` (para detectar vecinos cercanos). Entre medias reutiliza `_lastNeighborBubbleOffset`.
   - En `UpdateOrderBubbleLayout` se sincronizan `_lastNeighborBubbleCustomerCount` y `_nextNeighborBubbleCheckTime`.

2. **Punto 3 — `Assets/_Projet/Scripts/Cooking/MicrowaveStation.cs:34-36,52-66,81-94`**
   - Se cacheó `SpriteRenderer[] cachedRunningFXRenderers` por referencia `cachedRunningFXOwner` en `EnsureRunningFXBehindStation()` eliminando el `GetComponentsInChildren<SpriteRenderer>(true)` por frame.
   - En `LateUpdate()`, se guarda `lastOperatingFXState` para invocar `EnsureRunningFXBehindStation()` y `runningFX.SetActive(isOperating)` solo al cambiar `isOperating`.

3. **Punto 4 — `Assets/_Projet/Scripts/UI/HUDController.cs:414-427,894-898`**
   - Se añadieron `_lastFallbackSafeArea`, `_lastFallbackScreenWidth`, `_lastFallbackScreenHeight` y `_lastFallbackRect`.
   - `LateUpdate()` evita llamar a `ApplyFallbackStorageButtonLayout()` mientras el `RectTransform`, `Screen.safeArea` y la resolución no cambien. `ApplyFallbackStorageButtonLayout()` actualiza dicha caché al aplicarse.

4. **Punto 5 — `Assets/_Projet/Scripts/UI/PhoneUIController.cs:509-551,613-618,763-767`**
   - En `Update()`, `ApplyPhoneReveal()` solo se ejecuta cuando cambia `opened`, `revealProgress` o el estado de `shopShade` (`currentView`/`panel.activeInHierarchy`), evitando escrituras en cada frame con el teléfono cerrado o completamente abierto.
   - `contentGroup.alpha` solo se interpola mientras `screenFade < 1f`.
   - `RefreshClockDisplay()` cuando `opened` se limita a cada `0.25s` mediante `_clockRefreshTimer` (además de las llamadas inmediatas al abrir/cambiar hora).
   - En `RefreshStatusBarDetails()`, `statusBarPhaseText` solo se actualiza cuando cambia `_lastStatusBarPhase`.

5. **Punto 7 — `Assets/_Projet/Scripts/UI/CookStationUI.cs:479-515`**
   - En `FitToSafeArea()`, se cachean `_lastFitSafeArea`, `_lastFitScreenWidth`, `_lastFitScreenHeight` y `_lastFitScaleFactor`, retornando de inmediato cuando `Screen.safeArea`, resolución y `canvas.scaleFactor` no han cambiado.

6. **Punto 8 — `Assets/_Projet/Scripts/UI/KitchenStationView.cs:44-50,62,155-204,250-296`**
   - Se añadió guarda `root.activeSelf != visible` (y `if (root.activeSelf) root.SetActive(false)` en `OnDisable` y ramas nulas) para evitar llamadas redundantes a `SetActive`.
   - Se cachean `_lastClampCamera`, `_lastClampStationPos`, `_lastClampCamPos`, `_lastClampCamOrtho`, `_lastClampScreenW`, `_lastClampScreenH` y `_lastClampSafeArea` para recalcular `WorldToScreenPoint`/`ScreenToWorldPoint` únicamente si cambia la cámara, estación, resolución o `safeArea`.
   - `stepRings[i].SetVerticesDirty()` y `rim.SetVerticesDirty()` solo se invocan si cambia el color objetivo; `progressRing.SetVerticesDirty()` solo si `ringFill` cambia más de `0.002f` o alcanza `0`/`1`.

7. **Punto 9 — `Assets/_Projet/Scripts/Cooking/CookingStation.cs:197-227`**
   - En `Update()`, el multiplicador combinado `MiracleManager.Instance.GetActiveMultiplier("cookspeed")` se cachea en `_cachedCombinedCookSpeed` con refresco cada `0.25s`.
   - La micro-animación de `cookingFX` se actualiza a ~15 Hz (`0.066f`) reutilizando `_workingFxColor` y escribiendo `fxSR.color` solo si el alpha varía `> 0.002f`.

8. **Punto 11 — `Assets/_Projet/Scripts/UI/BuildUI.cs:507-522`**
   - En `Update()`, si `!open && (BuildManager.Instance == null || !BuildManager.Instance.isBuildMode)`, oculta `contextualBar` si seguía activo y retorna inmediatamente sin ejecutar `SyncCatalogPlacementCollapse()` ni `UpdateContextualBar()`.

9. **Punto 15 — `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:192-209`**
   - En `LateUpdate()`, antes de invocar `AdaptToScreen(false)` se verifica si `layoutCanvas == null` o si cambió `Screen.safeArea`, `Screen.width`/`Screen.height` o `scaleFactor` respecto a `_lastSafeArea`/`_lastScreenSize`/`_lastScaleFactor`.

---

## Verificación

- **Pruebas EditMode existentes**: revisadas mediante búsqueda estática (`Select-String`) para confirmar que ninguna prueba depende de ejecución por frame de estos métodos (`QaMaestriaUiEditModeTests.cs:118` invoca `AdaptToScreen` directamente; `RevLuzCocinaEditModeTests.cs:106` invoca `EnsureRunningFXBehindStation` directamente; `QaCatalogoConstruirEditModeTests.cs` prueba `BuildUI` con el panel abierto/modo construcción).
- **Balance de llaves `{}`**: `diff=0` verificado en los 9 archivos C# modificados.
- **Unity EditMode / PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
