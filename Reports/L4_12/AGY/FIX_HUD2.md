# FIX_HUD2 — HUD móvil (hallazgos 3, 4, 5, 6)

**Fecha:** 2026-12-22  
**Alcance:** solo lectura/verificación de código + cambios mínimos en archivos permitidos. No se ejecutó Unity. No se tocaron escenas, arte, QuestSO, `SaveData.cs` ni fórmulas de precios/tiempos.

## Archivos leídos
- `Reports/L4_12/AGY/AUDIT_HUD_MOVIL.md` (hallazgos 3, 4, 5, 6)
- `Reports/L4_12/AGY/FIX_UI.md` (estado previo)
- `Assets/_Projet/Scripts/UI/HUDController.cs`
- `Assets/_Projet/Scripts/UI/PauseMenuUI.cs`
- `Assets/_Projet/Scripts/UI/TutorialUI.cs`
- `Assets/_Projet/Scripts/UI/SafeAreaFitter.cs`
- `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` (solo lectura; usa la reserva de pausa)
- `Assets/_Projet/Scripts/Core/Editor/UiCocinaHudFixEditModeTests.cs` (prueba existente relevante)

## Verificación por hallazgo

### Hallazgo 3 — Reserva de PAUSA no cubre la huella real / no comparte referencia segura
**Estado al revisar:** ya cerrado en código.
- `PauseMenuUI.PauseReservePixels(scale)` devuelve `(PauseWidth + PauseInset) * scale = (104 + 16) * scale = 120 * scale` (`PauseMenuUI.cs:22-27`).
- La huella real del botón es `104` de ancho + `16` de margen derecho = `120` unidades de canvas, coherente con `anchoredPosition (-16,-16)` y `sizeDelta (104,44)`.
- `RestaurantHUDPresentation` usa `PauseMenuUI.PauseReservePixels(scale)` para calcular `pauseReserve` y recalcula layout si cambia (`RestaurantHUDPresentation.cs:106-107, 142`). La reserva se aplica en píxeles de pantalla (`safe.width` también está en píxeles), consistente con el resto del layout.
- **Cambio de código:** ninguno.

### Hallazgo 4 — Botón de pausa sin ajuste por safe area
**Estado al revisar:** ya cerrado en código.
- `PauseMenuUI.BuildUI()` crea `PauseSafeArea` (`RectTransform`) y le agrega `SafeAreaFitter` (`PauseMenuUI.cs:198-200`).
- `PauseButton` se crea como hijo de `PauseSafeArea`, anclado top-right dentro del área segura (`PauseMenuUI.cs:201-204`).
- Se mantiene `canvas.sortingOrder = 5000` (`PauseMenuUI.cs:181`).
- El botón `Volver al restaurante` también queda dentro del mismo contenedor seguro.
- **Cambio de código:** ninguno.

### Hallazgo 5 — Fallback de `ALMACÉN` del HUD en coordenadas fijas
**Estado al revisar:** funcionalmente cubierto, con mejora defensiva mínima aplicada.
- `CreateFallbackStorageButton()` ya asignaba el botón creado a `hud.storageButton` (`HUDController.cs:763`) y `Start()` lo crea en la línea 88 antes de `presentation.Configure(...)` en la 212; `RestaurantHUDPresentation` lo reparenta al dock cuando `storageButton` no es null (`RestaurantHUDPresentation.cs:76, 181`).
- Sin embargo, el fallback seguía colocando coordenadas fijas iniciales `(0,80)` y no pedía refresh si la presentación ya existía.
- **Cambio aplicado (mínimo):** al final de `CreateFallbackStorageButton()` se llama `RefreshResponsiveLayout()` con comentario defensivo. `RefreshResponsiveLayout()` es no-op si la presentación no está configurada y reacomoda al dock si ya lo está, evitando que el fallback quede fijo fuera del dock en llamadas futuras.
- **Archivo:** `Assets/_Projet/Scripts/UI/HUDController.cs`

### Hallazgo 6 — Fuente del botón “Saltar” del tutorial bajo mínimo móvil
**Estado al revisar:** ya cerrado en código.
- `TutorialUI` aplica `UIFontHelper.ApplyCozyStyle(skipBtnTxt, 15, ...)` (`TutorialUI.cs:523`), dentro del rango R28 (mínimo 14-16 pt).
- El layout recalcula altura por `preferredHeight` de ambas etiquetas y aplica mínimo táctil (`TutorialUI.cs:575-583`), evitando recorte.
- **Cambio de código:** ninguno.

## Pruebas/compatibilidad revisadas
- `UiCocinaHudFixEditModeTests.PauseReserveCoversButtonAndSafeInset` sigue siendo compatible: busca `PauseCanvas/PauseSafeArea/PauseButton`, exige `SafeAreaFitter` en el padre y valida que la reserva cubra `sizeDelta.x - anchoredPosition.x` (`UiCocinaHudFixEditModeTests.cs:150-158`).
- No se cambiaron firmas públicas/privadas usadas por editor/tests (solo se agregó una llamada interna existente `RefreshResponsiveLayout()` dentro de `HUDController`).
- No se ejecutaron pruebas ni Unity (pedido del usuario).

## Decisiones / fuera de alcance
- No se tocó el canon de dock HUD (hallazgos 1/2) porque `FIX_UI.md` los deja como decisión de diseño pendiente y el pedido pidió corregir solo 3,4,5,6 abiertos.
- No se modificaron escenas, prefabs, arte ni assets.
- No se tocaron `SaveData.cs`, `SaveManager.cs`, `DeliveryCounter.cs`, `KitchenActor.cs`, `WorkerController.cs`, `QuestManager.cs` (en edición por otro agente).
