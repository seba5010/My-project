# REV_CRUZADO_CH14 (L4_12 / AGY)

- **Fecha**: 2026-12-22
- **Alcance revisado**: `Assets/_Projet/Scripts/Narrative/Chapters/Chapter*.cs` (CH01-CH24 + `ChaptersInitializer.cs`) y `Assets/_Projet/Scripts/Core/Editor/FixCh14ProgresoEditModeTests.cs`.
- **Diff de Antigravity**: no disponible como comando `git diff` en este entorno (sin shell); la revisión se hizo contra el código actual en working tree y el reporte `Reports/L4_12/AGY/FIX_CH14_PROGRESO.md`.
- **No ejecutado**: Unity EditMode/PlayMode/tests (`NOT_RUN`) ni comandos git de escritura.

## Contrato verificado

- `GetProgress()` en CH03..CH24 devuelve `int` en rango `0..100` (`Mathf.Clamp(..., 0, 100)` en todos).
- `Chapter01_02_PrimerFuego.GetCombinedProgress()` devuelve `int` en rango `0..100` (suma discreta 0/10/25/50, máximo 100).
- Consumo real verificado con `grep`: solo tests de editor (`FirstHelperEditModeTests` espera `0` y `20` para CH04; `FixCh14ProgresoEditModeTests` espera 0..100). No hay consumidores runtime en `Assets/_Projet/Scripts`.
- No se cambiaron firmas, recompensas, condiciones de desbloqueo, SaveData ni fórmulas de precios/tiempos.

## Revisión de cambios de Antigravity (CH03/CH08/CH10-CH16)

| Capítulo | Veredicto | Nota |
|---|---|---|
| CH03 | OK | Guarda `criticalIngredients != null && Count > 0` evita div/0. Mantiene pesos y clamp. |
| CH08 | OK (bug real corregido) | Quitado `* 100f` en reseñas positivas (porcentaje ya era 0..1). Guarda `metaReseñas > 0`. Ya no satura a 100 con 1 reseña. |
| CH10 | OK | Guardas `tamanioMaximoCola > 0` y `tiempoMaximoEspera > 0f`. |
| CH11 | OK | Guardas `nivelMaximoCampaña > 0` y `experienciaSiguienteNivel > 0`. |
| CH12 | OK | Guardas `totalCapítulosCampaña > 0` y `estrellasMaximas > 0`; denominador final constante 100. |
| CH13 | OK | Guarda `totalMisionesCampaña > 0`. |
| CH14 | OK (bug real corregido) | `GetProgress()` usa conteo real (`definicionesLogros.Count`/fallback) y ya no multiplica `progresoGeneral` por 100. Reconciliación en `Initialize()` y actualización de `progresoGeneral` en `ActualizarProgresoLogro()`. Llega a 100 al completar todos los logros definidos y es estable al reabrir (self-heal por recálculo). |
| CH15 | OK | Guarda `totalEstacionesAño > 0` y null-check de historial. |
| CH16 | OK | Guarda `totalMiniJuegosMeta > 0` cubre ambos términos que lo usan. |

Falsos positivos/no cambios: CH01-02, CH04-07, CH09 no requerían corrección (denominadores constantes o lógica discreta ya segura).

## Bugs claros adicionales corregidos (fuera de CH03-16, mismo patrón)

| Archivo | Bug | Corrección mínima |
|---|---|---|
| `Chapter20_ConstruccionMejorada.cs` | `GetProgress()` estaba truncado (solo comentario, sin cuerpo) → error de compilación/API incompleta. | Se implementó `GetProgress()` 0..100 con clamp, basado en contadores existentes (`totalMueblesColocados`/15 y `historialColocaciones`/50) y null-guard de historial. Sin cambiar unlock/recompensas. |
| `Chapter21_SistemaEconomia.cs` | Progreso inflado: sumaba `30` y `20` puntos fijos (`100f/100f`) siempre, reportando >=50 sin monedas/manager. | Los términos de configuración/historial ahora dependen de estado real (`economyManager != null` y `ch21Unlocked`); monedas se clampéan a `[0, meta]`. Sigue llegando a 100 al cumplir la condición de desbloqueo (50k CLP). |
| `Chapter22_SistemaClientesAvanzado.cs` | Divisiones por cero posibles: `clientesMeta` y `totalClientesAtendidos` (NaN). | Guardas `clientesMeta > 0`, `totalClientesAtendidos > 0` y null-guards de diccionario/lista. |
| `Chapter23_AudioCompleto.cs` | Bug claro de escala: `* 100f / 1f` en volumen (0..1) saturaba a 100; además div/0 si metas 0. | Volumen normalizado con `Mathf.Clamp01(promedio)` y sin `*100f`; guardas `pistasMusicaMeta > 0` y `sfxMeta > 0`. |
| `Chapter17_PersonalizacionDecoracion.cs` | Div/0 si `totalElementosMeta == 0` (campo público). | Guarda `totalElementosMeta > 0` + null-guards de diccionario/historial. |
| `Chapter19_TutorialOnboarding.cs` | Div/0 si `totalTutorialesPrincipales == 0` (campo público). | Guarda `totalTutorialesPrincipales > 0` + null-guards. |
| `Chapter24_RecetasCompleto.cs` | Div/0 si `recetasMetaTotal == 0` (campo público). | Guarda `recetasMetaTotal > 0` + null-guards. |

## Prueba EditMode

- Actualicé `Assets/_Projet/Scripts/Core/Editor/FixCh14ProgresoEditModeTests.cs` agregando `Chapters17To24_GetProgress_ZeroDenominators_StayWithin0And100` (cubre div/0 y los casos de saturación detectados en CH21/CH23).
- No ejecuté Unity; compilación/ejecución pendiente de validación en Unity Editor.

## Nota de riesgo residual (no cambiado)

- CH14 persiste progreso de logro solo al desbloquear un logro (comportamiento preexistente); el estado parcial queda en memoria. No afecta `GetProgress()` tras reabrir porque `Initialize()` recalcula desde `definicionesLogros`/contadores reconciliados. No se cambió para evitar tocar semántica de guardado.
- `ChaptersInitializer.GetGlobalCampaignProgress()` delega en `campaignContract.GetOverallProgress() * 100f` (sin clamp local); no lo modifiqué porque depende del contrato/SO y no del `GetProgress()` de capítulos.
