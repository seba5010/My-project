# REV_CRUZADO_SUBQ (L4_12 / AGY)

- **Fecha**: 2026-12-22
- **Agente**: revisión cruzada (SubQ)
- **Alcance revisado**: código de juego cambiado por otros agentes según `REV_GUARDADO_ANDROID.md`, `FIX_CAPITULOS_WIRING.md`, `FIX_CH06_RADIO.md`, `FIX_FORMATO_DINERO.md`, `FIX_TEXTO_GRANDE_PANELES.md`.
- **No tocado**: pruebas, `Input/`, `OrderCardUI.cs`, `HelperIntroDialogUI.cs`, `TableOrderNotesUI.cs`, `NarrativeBubbleUI.cs`, arte, escenas, `SaveData`, fórmulas de precios/tiempos, QuestSO original. No se ejecutó Unity ni git.
- **Método**: lectura de informes + lectura/verificación del código real; búsqueda estática (`grep`) de patrones de doble signo y de disparadores de eventos de misión. Sin ejecución de Unity.

## Hallazgos corregidos

| Gravedad | Archivo:línea | Hallazgo | Corrección |
|---|---|---|---|
| Alta | `Assets/_Projet/Scripts/Save/SaveManager.cs:392-423` (`SaveOnBackground`, llamado por `OnApplicationPause`/`OnApplicationFocus`) | Guardado de fondo demasiado frecuente: teclado virtual/notificaciones pueden disparar foco/pausa varias veces por segundo en Android y cada llamada ejecutaba `SaveGame()` completo (serializar, temp, validar, rotar `.bak`, commit). Riesgo de thrashing de disco/ANR y escrituras redundantes. | Cooldown mínimo de 1.5 s solo en la ruta de fondo (`_lastBackgroundSaveUnscaledTime` + `BackgroundSaveMinIntervalSeconds`); solo se actualiza el sello si `SaveGame()` retorna `true`. No afecta `OnApplicationQuit`/`FinishSession`, autosave ni guardados manuales. La primera pérdida de foco/pausa sigue guardando. |
| Media | `Assets/_Projet/Scripts/Save/SaveManager.cs:1065-1118` (`CommitTempSave`) | En el fallback no atómico (`File.Replace` no soportado/falla) se hacía `File.Delete(target)` y luego `File.Move(temp,target)`. Si `File.Move` fallaba (bloqueo/IO) tras borrar el destino, se perdía el save principal (el `.bak` existía, pero la ventana era evitable). | Fallback seguro: mover destino a `*.old`, mover temp a destino; si falla el move final se restaura `*.old`. Solo después se borra `*.old`. Mantiene el camino `File.Replace` cuando está disponible. |
| Media | `Assets/_Projet/Scripts/UI/UIFontHelper.cs:117-123` (`RefreshTrackedTexts`) | `resizeTextMaxSize` solo subía cuando el tamaño escalado crecía y nunca bajaba al volver a Normal. Con BestFit, el máximo quedaba inflado tras alternar Texto Grande/Normal (crecimiento efectivo de tope al cambiar escala varias veces). | Al refrescar textos con BestFit se fija `resizeTextMaxSize = Mathf.Max(targetSize, text.resizeTextMinSize)` para seguir la escala en ambos sentidos. No se toca la lógica de `ScaleFontSize` ni el registro de base. |

## Verificados sin cambio (no bugs claros)

- **Save / pruebas / datos reales**: `SaveManager` mantiene aislamiento batchmode (`ResolveSaveFilePath` + guardas en foco/pausa/cierre; `ForceIgnoreBatchModeForTests` solo habilita ruta ya sobreescrita por test). `SaveOnBackground` no escribe si `_applicationQuitting`, si no hay `currentSaveData` o si `hasStartedGame` es false (evita pisar save con snapshot a medio inicializar). `TryUpdateBackup` valida antes de rotar y el respaldo se publica por temp+commit. `PersistMigratedData` no llama a `SaveGame()`.
- **Doble guardado foco+pausa**: ahora cubierto por cooldown de 1.5 s; además ambos pasan por el mismo guardado de fondo.
- **Capítulos/misiones (doble recompensa o ciudad bloqueada)**: `ChapterEventBridge.HandleQuestCompleted` reenvía `TriggerMissionCompleted` con recompensa `0` (`ChapterEventBridge.cs:225-237`) y excluye misiones de ciudad bloqueadas (`IsCityLockedQuest` usa `QuestManager.IsCityBoundDailyQuest` + `CityAccessConfig.IsCityAccessAllowed`, `:279-287`). `HandleQuestsChanged` siembra línea base en primera lectura y marca IDs vistos aunque estén bloqueadas para no recontarlas al abrir ciudad (`:238-277`). `TriggerMissionStarted/Completed` solo se definen en `ChapterGameEvents` y solo se disparan desde `ChapterEventBridge` (grep confirmado). `Chapter13_SistemaMisiones` desuscribe antes de suscribir (`:58-61`), deduplica por `missionID` (`:129-159`), ignora completadas repetidas (`:95-107`) y protege unlock con `ch13Unlocked`. CH14 no recibe wiring externo nuevo (solo reconciliación) y no otorga oro/XP.
- **CH06**: cuenta solo deltas positivos de oro con frenesí activo y usa línea base (`_lastObservedGold/_hasGoldBaseline`) para no sumar saldo previo ni recontar al recargar (`Chapter06_ModoFrenesi.cs:73-176`). Sin doble suscripción por `-=`/`+=` en `Initialize`.
- **Formato de dinero**: revisión de los cambios reportados (`DaySummaryUI`, `QuestHUDTrackerUI`, `KitchenEquipmentView`, `CookStationUI`, `LiveSalesScoreboardUI`, `RecipeTradingUI`, `PhoneUIController`, `ShopInteriorController`, `FastTravelStop`, `ChileEconomyPrices`). No se encontraron patrones `$$` ni `+-$` en los usos revisados. `ChileanCurrency.Format` devuelve `$N.NNN` y `FormatGain` devuelve `+/-$N.NNN`; los usos con prefijo `+` en UI (`+{ChileanCurrency.Format(...)}`) producen `+$...` (consistente con prueba `QuestTrackerEditModeTests` actualizada por el agente) y no doble `$`.
- **Crecimiento de fuentes por acumulación de base**: los cambios en `DayNightClockUI`, `QuestHUDTrackerUI`, `StaffMenuUI`, `DaySummaryUI`, `ServiceRecoveryPresenter/OptionUI`, `RecipeLockTooltip` usan bases constantes/registradas (`ScaleFontSize(constante)` / `RegisterScaledText(text, baseConstante)`). No se detectó `ScaleFontSize(text.fontSize)` como base acumulativa en estos archivos.

## Riesgos / pendientes (no corregidos)

- **Tests no ejecutados** (restricción): pendientes de correr en Unity EditMode las categorías/suites afectadas (`L4_12_SAVE_LIFECYCLE`, `VDC_L4_12_FIX_CAPITULOS_WIRING`, pruebas de CH06/Radio, QA de texto grande, y pruebas tocadas por formato de dinero). No ejecuté Unity.
- **`SaveManagerLifecycleEditModeTests.ConsecutiveSaves_PreservePreviousBackup`** llama `SaveGame()` directo (no foco/pausa), por lo que no lo afecta el cooldown. Los tests de foco/pausa hacen una sola invocación y parten de una instancia nueva (`_lastBackgroundSaveUnscaledTime = -999f`), compatible con el throttle.
- **Fuera de alcance / no claro**: `Chapter14_LogrosTrofeos.GetProgress()` usa una fórmula que puede sobredimensionar el componente de progreso general (`40f * Mathf.RoundToInt(progresoGeneral*100f)`), pero está clampado y no otorga recompensas ni fue parte de los bugs pedidos; no se modificó. `ChapterEventBridge` no re-siembra baseline en `SaveManager.OnLoadGame` (ya documentado por FIX_CAPITULOS_WIRING).
- No se tocaron archivos de UI prohibidos por la tarea ni pruebas.

## Archivos modificados por esta revisión

- `Assets/_Projet/Scripts/Save/SaveManager.cs` (throttle de guardado en foco/pausa; fallback atómico más seguro en `CommitTempSave`).
- `Assets/_Projet/Scripts/UI/UIFontHelper.cs` (BestFit `resizeTextMaxSize` sigue la escala hacia abajo).
- `Reports/L4_12/AGY/REV_CRUZADO_SUBQ.md` (este informe).
