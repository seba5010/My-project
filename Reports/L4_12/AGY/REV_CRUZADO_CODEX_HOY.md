# REV_CRUZADO_CODEX_HOY

Revisión cruzada de `Reports/L4_12/AGY/FIX_CATCH_VACIOS.md` y `Reports/L4_12/AGY/FIX_COSECHA.md` contra el código actual. No ejecuté Unity. No modifiqué código de gameplay/arte/escenas/SaveData ni hice operaciones git prohibidas. Solo revisé y generé este informe.

## 1) FIX_CATCH_VACIOS

Archivos revisados en código:
- `Assets/_Projet/Scripts/Characters/PlayerController.cs`
- `Assets/_Projet/Scripts/Characters/CharacterAppearanceController.cs`
- `Assets/_Projet/Scripts/Input/CameraController2D.cs`
- `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs`
- `Assets/_Projet/Scripts/Phone/CustomRadioManager.cs`
- `Assets/_Projet/Scripts/Building/BuildManager.cs`

Hallazgos por caso:

| Caso reportado | Código observado | Resultado |
|---|---|---|
| `PlayerController.cs` Animator rebind/update | `catch (Exception ex)` con `Debug.LogWarning` incluyendo `ex.Message`; sin bandera única, pero está en `ApplySelectedPlayerFromSave()` (ruta de setup), no por frame. | OK, no spam por frame. |
| `PlayerController.cs` ejes legacy Horizontal/Vertical | Flag estática `warnedLegacyAxes` bajo `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; catch de lectura legacy loguea una sola vez y solo en editor/dev build; en build de jugador el catch queda vacío y conserva el flujo (`touchMoveInput` y resto de fuentes siguen después). | OK. |
| `CharacterAppearanceController.cs` Animator rebind/update | `catch (Exception ex)` con warning que incluye `character.characterID` y `ex.Message`; ruta de aplicación de apariencia, no per-frame. | OK. |
| `CameraController2D.cs` Mouse ScrollWheel | Flag estática `warnedLegacyScroll` bajo `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; aviso único solo en editor/dev build; en build de jugador el catch no loguea y el flujo sigue (zoom solo aplica si `scroll` válido). | OK. |
| `ShopInteriorController.cs` búsqueda por tag Player | `catch (Exception ex)` con warning y mensaje; la ausencia normal devuelve `null` sin excepción (no entra al catch). Llamado en reserva de identidades de shoppers (setup), no por frame. | OK. |
| `ShopInteriorController.cs` orientación de cliente | `catch (Exception ex)` con warning y mensaje; se ejecuta al configurar facing del shopper (spawn), no por frame. | OK. |
| `CustomRadioManager.cs` posición de reproducción | Comprueba clip/duración antes del try; flag `warnedPlaybackPosition` bajo `#if UNITY_EDITOR || DEVELOPMENT_BUILD`; en catch devuelve `0f` (comportamiento conservado) y solo avisa una vez en editor/dev build. `#if/#endif` bien cerrados. | OK. |
| `BuildManager.cs` recuperación de aparato de encimera | Catch interno ahora registra la segunda excepción (`recoveryError.Message`) y mantiene el aviso exterior previo; ambos catches siguen recuperando/activando el objeto sin cambiar el flujo. Ruta de error, no per-frame. | OK. |

Verificación de directivas/compilación por inspección:
- Las banderas "único" están todas protegidas por `#if UNITY_EDITOR || DEVELOPMENT_BUILD` con sus `#endif` cerrados (`PlayerController` líneas de declaración y uso, `CameraController2D` idem, `CustomRadioManager` idem).
- Los casos no marcados como "único" en el reporte no agregaron directivas nuevas ni cambiaron firmas/flujo.
- No observé cambios de comportamiento: los catches siguen capturando y el código continúa por las rutas existentes; en producción los avisos únicos quedan silenciados.

## 2) FIX_COSECHA

Archivos revisados en código:
- `Assets/_Projet/Scripts/Farming/CropPlot.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaHuertoEditModeTests.cs`

Cambios confirmados en `CropPlot.Harvest()`:
- Reentrada bloqueada con `harvestInProgress` (`return` temprano si ya está en curso) y liberación en `finally`. Esto cubre el caso de `OnInventoryUpdated` síncrono disparado por `InventoryManager.AddItem`.
- Se captura estado local (`crop`, `amount`, `ingredient`, ids) antes de mutar.
- Antes de entregar: valida inventario/ingrediente/cantidad y evita saturación con `GetItemCount > int.MaxValue - amount`; luego llama `AddItem(ingredientID, amount, out _)`.
- Si falla la entrega: no limpia parcela, no emite eventos de cosecha/progreso, no marca éxito; muestra aviso por `FloatingTextManager` o `Debug.LogWarning` si falta UI. La parcela conserva `plantedCrop`, `plantTimestampSeconds` e `isFertilized`.
- Solo tras entrega aceptada: limpia parcela/estado, actualiza visuales, aplica feedback visual sin sonido duplicado, dispara `TriggerCropHarvested` y `TriggerQuestProgressMade`, y muestra éxito.

Comprobación de no-duplicación/no-pérdida:
- No hay doble acreditación: el evento y el vaciado ocurren una sola vez tras `AddItem` exitoso, y la reentrada queda bloqueada.
- No hay pérdida por inventario lleno/saturado: los casos de fallo retornan antes de vaciar.
- El precheck de saturación cubre el caso donde `AddItem` podría aceptar parcialmente por `SaturatingAdd` (comportamiento observado en `InventoryManager.AddItem(string,int,out int)`).

Tests añadidos (`QaHuertoEditModeTests`):
- `Harvest_FailedDeliveryPreservesPlot_AndRetryCreditsOnce` cubre `sinInventario`, `sinIngrediente`, `idInvalido` y `espacioInsuficiente`.
- Cada caso verifica conservación de estado listo/fertilizado, ausencia de eventos de éxito y contador intacto.
- El reintento repara condiciones, suscribe `OnInventoryUpdated` para forzar una llamada reentrante y además hace doble `Harvest()`; espera una sola acreditación (`+3` una vez), un solo progreso y parcela vacía.
- `Harvest_AddsToInventoryOnce_AndSecondCallDoesNotDuplicate` refuerza el caso nominal.

## 3) Conclusión

- No encontré bugs claros que corregir en los cambios descritos por ambos reportes.
- No hice cambios de código.
- Pendiente externo (no ejecutado por instrucción): correr en Unity los EditMode/PlayMode relevantes y la comprobación manual de guardado/recarga en partida para cosecha.
