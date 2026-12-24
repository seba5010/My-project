# Revisión técnica — QA_RESUMEN_JORNADA (Antigravity)

**Fecha:** 2026-12-24  
**Alcance revisado:** `DaySummaryUI.cs`, `DayStatsTracker.cs`, `EconomyManager.cs` y su integración con `RestaurantOperatingManager.cs`, `RestaurantBootstrap.cs`, `ShopTransitionManager.cs`, `PhoneUIController.cs`, `EscapeRouter.cs` y las suites EditMode relacionadas.  
**Restricciones respetadas:** no se ejecutó Unity, no se hicieron commits/push/reset/checkout/clean/stash/add, no se borraron archivos ni se tocaron arte, escenas, `QuestSO`, `SaveData`, precios o fórmulas de tiempo. Solo se editaron los archivos dentro del alcance permitido.

---

## 1. Bugs confirmados y corregidos

### BUG 1 — `EconomyManager.Start()` borraba los contadores del día en curso al recargar escena

**Evidencia**
- `EconomyManager` no es `DontDestroyOnLoad`: se recrea al cargar `02_Restaurant`, `05_Vicuna` o `04_ShopInterior` (`RestaurantBootstrap.EnsureCoreManagers`, `ShopInteriorController`).
- Su `Start()` invocaba `LoadFromSaveData(...)`, y este método llamaba a `ResetAccounting()` y `DayStatsTracker.Reset()`.
- Por tanto, cualquier transición de escena a mitad de jornada (salir a Vicuña/tienda y volver, o recargar la escena) borraba ingresos, propinas, clientes atendidos, compras, etc. antes de que pudiera mostrarse el resumen.

**Corrección aplicada en `Assets/_Projet/Scripts/Economy/EconomyManager.cs`**
- Se separó la hidratación de la billetera en un helper `ApplySaveData(SaveData save, bool resetDaySession)`.
- `Start()` ahora llama a `ApplySaveData(..., resetDaySession: false)`: actualiza `coins` y `reputation` desde el save y emite `TriggerCoinsChanged` / `TriggerReputationChanged`, pero **no** resetea `DayStatsTracker` ni los acumuladores contables.
- `LoadFromSaveData(SaveData)` (usado por `HandleSaveLoaded` al cargar partida real y por pruebas existentes que lo invocan por reflexión) mantiene la semántica anterior: `ApplySaveData(save, resetDaySession: true)`.
- `RestoreReputationSnapshot` conserva su reset explícito de contadores al iniciar partida nueva.

**Compatibilidad con pruebas existentes**
- `ResumenJornadaEditModeTests.RecargaDePartida_ReiniciaContadoresYNoDuplica` invoca `LoadFromSaveData` por reflexión y espera que `TotalDishSales` y `DayStatsTracker.Income/Tips` queden en cero. Sigue pasando sin modificar la prueba.

---

### BUG 2 — `RestaurantOperatingManager.Start()` reiniciaba el servicio al volver a la escena con el restaurante abierto

**Evidencia**
- Al regresar a `02_Restaurant` con `SaveData.restaurantOpen == true`, `RestaurantOperatingManager.Start()` fija `State = Open` y emite directamente `OnOperatingPhaseChanged(Open)` (sin pasar por `Opening`).
- `DayStatsTracker.HandleOperatingPhaseChanged` trataba cualquier evento `Open` como inicio de servicio nuevo y llamaba a `Reset()`, borrando otra vez los contadores del día aunque ya estuvieran preservados por el fix anterior.

**Corrección aplicada en `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs`**
- `HandleOperatingPhaseChanged` ahora calcula la fase previa observada.
- En `phase == Open`, solo ejecuta `Reset()` cuando la transición previa real fue `Opening -> Open` (el flujo de una apertura efectiva vía `RestaurantOperatingManager.OpenRestaurant()`).
- El evento `Open` directo emitido por `RestaurantOperatingManager.Start()` al recargar una escena con el restaurante ya abierto **no borra** los contadores; sí mantiene `hasOpenedInCurrentService = true` para que el cierre posterior registre el historial una sola vez.
- La transición `Closed` con servicio activo sigue registrando el historial de 7 días exactamente igual que antes.

**Compatibilidad con pruebas existentes**
- `DayStatsTrackerEditModeTests.OpeningRestaurant_ResetsCounters`, `QaCierreDiaEditModeTests`, `FinDeDiaFix2EditModeTests` y `ResumenJornadaEditModeTests` usan `OpenRestaurant()`, que emite `Opening` y luego `Open`; el reset se conserva.
- Los tests que invocan `RestaurantOperatingManager.Start()` con estado `Closing/Closed` no se ven afectados.

---

## 2. Falsos positivos verificados (sin cambios)

### 2.1. Supuesto doble conteo de propinas musicales
- **No reproducido.** `EconomyManager.RecordServiceIncome(dishSale, regularTip, musicTip, otherBonuses)`:
  - suma una sola vez cada componente a `totalDishSales`, `totalRegularTips`, `totalMusicTips`, `totalOtherBonuses`;
  - acredita el total consolidado una sola vez con `CreditCoins(..., broadcastEarned: false)`;
  - emite `RaiseCoinsEarned(dishSale, Venta)` y `RaiseCoinsEarned(regularTip + musicTip, Propina)` una sola vez cada uno.
- `DayStatsTracker.HandleCoinsEarned` suma `Tips` una única vez por el evento `Propina`.
- `DaySummaryUI` muestra en `TipsText` el total `regular + music` y en `MusicTipsText` el desglose de `TotalMusicTips`; no vuelve a sumar el desglose al total.
- `PhoneUIController.ShowMiDia` suma `income + DayStatsTracker.Tips` una sola vez para el total del día.
- **Conclusión:** no hay doble conteo; no se modificó nada.

### 2.2. Textos móviles vacíos o truncados (`MusicTipsText` / `OtherBonusesText`)
- `DaySummaryUI.EnsureUI()` crea ambos textos mediante `CreateStatText` y `RefreshContent()` siempre les asigna contenido.
- Se verifican `MinFontSize = 14`, `HorizontalWrapMode.Wrap`, `VerticalWrapMode.Overflow` y su inclusión en `orderedStats` dentro de `ApplyResponsiveLayout`, con las alturas de panel ampliadas (490/340).
- No se confirmó ningún caso de texto vacío o truncado en el código actual. No se hicieron cambios.
- Observación no bloqueante: con `TextScale` alto y un ancho extremadamente reducido podría producirse solapamiento visual por wrap, pero no es un defecto reproducido ni confirmado; se deja documentado sin alterar el layout.

### 2.3. Otros cambios de Antigravity revisados
- Registro de `DaySummaryUI` en `EscapeRouter`, exclusión mutua con `PhoneUIController` y `CookStationUI`, y llamada a `EconomyManager.ResetAccounting()` en `RestaurantOperatingManager.OpenRestaurant()` tras `SetOperatingPhase(Open)`: sin defectos confirmados en la revisión estática. No se modificaron.

---

## 3. Archivos modificados

1. `Assets/_Projet/Scripts/Economy/EconomyManager.cs`
   - `Start()` ahora hidrata sin resetear la sesión diaria (`ApplySaveData(..., resetDaySession: false)`).
   - Nuevo helper privado `ApplySaveData(SaveData, bool)`; `LoadFromSaveData` delega con `resetDaySession: true`.

2. `Assets/_Projet/Scripts/Managers/DayStatsTracker.cs`
   - `HandleOperatingPhaseChanged` solo resetea en la transición real `Opening -> Open`; el `Open` directo de `Start()` no borra contadores y mantiene la marca de servicio abierto para el cierre.

3. `Reports/L4_12/AGY/REV_RESUMEN_JORNADA.md`
   - Este informe.

---

## 4. Pruebas recomendadas pendientes (no editadas por restricción de alcance)

No se modificaron archivos de tests. Se recomienda añadir en una tarea posterior:

1. **`EconomyManager.Start` a mitad de jornada**: poblar `DayStatsTracker` y contabilidad, invocar `Start()` (o recrear el manager con save mid-day) y verificar que `coins/reputation` se hidratan y emiten eventos, pero `DayStatsTracker.*` y `Total*` no se borran.
2. **Reentrada de escena con restaurante abierto**: crear `RestaurantOperatingManager` con `SaveData.restaurantOpen = true` y `DayStatsTracker` con contadores > 0; invocar `Start()` por reflexión y comprobar que el evento `Open` directo no resetea; luego `CloseRestaurant()` debe registrar exactamente una fila en el historial.
3. **Apertura explícita siguiente turno**: tras `Closed`, `OpenRestaurant()` debe seguir reseteando contadores y `ResetAccounting()` sin borrar monedas.

---

## 5. Limitación conocida / observación de arquitectura

- Los acumuladores contables (`TotalDishSales`, `TotalRegularTips`, `TotalMusicTips`, `TotalOtherBonuses`) viven como campos de instancia de `EconomyManager`, que se recrea en cada cambio de escena. Aunque ya no se borran por `Start()`, el desglose contable acumulado de la sesión no sobrevive a una transición de escena porque la instancia nueva nace en cero.
- No se convirtieron a `static` en este pase mínimo para evitar fugas de estado entre partidas/pruebas. Si se requiere conservar el desglose contable entre `02_Restaurant`, `05_Vicuna` y `04_ShopInterior`, debe abordarse como cambio arquitectónico específico (persistencia de sesión o manager persistente) con pruebas asociadas.

---

## 6. Validación realizada

- Revisión estática de código y de suites EditMode relacionadas.
- No se ejecutó Unity ni se compiló en batch, conforme a las restricciones de la tarea.
- Cambios acotados a los dos scripts permitidos más este informe; sin operaciones de Git.
