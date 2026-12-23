# FIX_NOCHE_STALE — Reset de dedupe al reactivar (H1/H3)

**Fecha**: 2026-12-23  
**Alcance**: fix mínimo en código (sin ejecutar Unity, sin tocar arte/escenas/QuestSO/SaveData/fórmulas).  
**Entrada**: `Reports/L4_12/AGY/REV_FIX109_NOCHE.md` (hallazgos H1 y H3).

## Hallazgos aplicados

### H1 (Baja/Media) — `NightVariantController` stale al reactivar en misma fase/hora
- **Verificado en código**: `UpdateVisuals(float)` retorna temprano cuando `_hasEvaluated` es true y la fase/hora coinciden (`Assets/_Projet/Scripts/Environment/NightVariantController.cs:137-140`). `OnDisable()` solo desuscribe (`:86-90`) y no resetea la caché; `OnEnable()` vuelve a suscribir y llama `UpdateVisuals()` (`:79-84`), por lo que un disable→enable en la misma fase/hora podía dejar el sprite stale si fue mutado mientras estaba inactivo.
- **Fix aplicado**: en `OnEnable()` se resetea la caché de deduplicación antes de reevaluar: `_hasEvaluated = false; _lastEvaluatedHour = -999f; _lastEvaluatedPhase = default;`.
- **No se cambiaron firmas** (no se requirió grep de firmas en `Assets/_Projet/Scripts/Core/Editor/` por cambio de firma; sí se confirmó que no hubo cambio de API).

### H3 (Baja) — mismo patrón en `WindowLightController` y `StallVisualStateController`
- **Verificado en código**:
  - `WindowLightController`: dedupe por `_hasEvaluated/_lastEvaluatedPhase/_lastEvaluatedHour` (`:36-38,132-135`) sin reset en `OnDisable` (`:94-98`).
  - `StallVisualStateController`: dedupe por `_hasEvaluated/_lastEvaluatedPhase/_lastEvaluatedShopOpen/_lastEvaluatedHour` (`:56-59,154-159`) sin reset en `OnDisable` (`:118-122`).
- **Fix aplicado**: reset de caché de deduplicación en `OnEnable()` en ambos, antes de reevaluar.
  - `WindowLightController`: `_hasEvaluated`, `_lastEvaluatedHour`, `_lastEvaluatedPhase`.
  - `StallVisualStateController`: `_hasEvaluated`, `_lastEvaluatedHour`, `_lastEvaluatedPhase`, `_lastEvaluatedShopOpen`.

## H2 (solo nota, no tocado)
- H2 del reporte (consistencia/defensa: `TimedLightProp`, `StreetLampController`, `WindowLightController`, `StallVisualStateController` sin `OnDestroy` ni guardia `this == null`) se deja **solo como nota** por instrucción explícita de la tarea. No se modificó.

## Prueba EditMode agregada

Archivo: `Assets/_Projet/Scripts/Core/Editor/DayNightLightingEditModeTests.cs`

- Nuevo test: `NightVariantController_ReappliesVariant_AfterReenable_InSamePhase`
  - Crea un `NightVariantController` con sprites día/noche.
  - Evalúa a las 12:00 (fase Día) y confirma `daySprite`.
  - Desactiva el GameObject (`SetActive(false)`), muta el `SpriteRenderer.sprite` a `nightSprite` (simula cambio externo mientras inactivo).
  - Reactiva el GameObject (`SetActive(true)`).
  - Verifica que se reaplica `daySprite` en la misma fase/hora (12:00 por defecto, sin `WorldClockManager`), confirmando que la caché no bloquea la reevaluación.
- También se registró el test en el runner manual `RunAllDayNightLightingTestsBatch` del mismo archivo para mantener consistencia con la suite batch.

## Verificación

- **No se ejecutó Unity** (restricción de la tarea). Compilación/tests quedan pendientes de ejecución por Claude en Unity.
- Cambios limitados a los 3 scripts indicados + 1 archivo de tests EditMode + este informe.
- Sin cambios de firmas públicas, sin tocar SaveData/fórmulas/arte/escenas/QuestSO original.

## Archivos tocados

- `Assets/_Projet/Scripts/Environment/NightVariantController.cs`
- `Assets/_Projet/Scripts/Urban/WindowLightController.cs`
- `Assets/_Projet/Scripts/Urban/StallVisualStateController.cs`
- `Assets/_Projet/Scripts/Core/Editor/DayNightLightingEditModeTests.cs` (test agregado)
- `Reports/L4_12/AGY/FIX_NOCHE_STALE.md` (este informe)
