# AUDIT_GUARDADO_COBRO · Pérdida de pago y estado de comensal ante cierre/crash

- **Proyecto**: Villa del Chef (Unity, 2D; móvil Android/iOS y PC Standalone).
- **Encargo**: auditar dónde se pierde el cobro/plato si el juego se cierra o cae entre que un cliente termina de comer y paga; proponer corrección mínima **sin cambiar SaveData**.
- **Método**: revisión estática exclusivamente. **No se ejecutó Unity**, no se modificó código ni assets, no se hizo git commit/push/add/reset/checkout/clean/stash. El único archivo escrito es este informe.
- **Fuentes leídas**:
  - `Assets/_Projet/Scripts/Customers/CustomerController.cs`: `CaptureWaitingDiner()` (1758-1775), `ResumeWaiting()` (1775-1797), `WaitEatPayAndLeave()` (1823): `Eating` (1919), `HadEatenMeal = true` (1954), `Paying` (1955), `TryBeginPayment()` (1956), cálculo de `payAmount`/`tip`/`totalGold` (1957-2096), cobro `EconomyManager.Instance.RecordServiceIncome(...)` (2105-2126, llamada real en 2114).
  - `Assets/_Projet/Scripts/Managers/CustomerManager.cs`: `PopulateWaitingDiners()` (132-155), `RestoreWaitingDiners()` → `RestoreDinersAtTables(build, save)` (157, 199) lee `save.CurrentSave.waitingDiners` y restaura con `ResumeWaiting(...)` → `currentState = WaitingForFood`; `ConvertOrphanedEatingTablesToDirty()` (249).
  - `Assets/_Projet/Scripts/Economy/EconomyManager.cs`: `RecordServiceIncome(dishSale, regularTip, musicTip, otherBonuses, source)` (269) → `CreditCoins(totalAmount, CoinSource.Otro, broadcastEarned: false)` (242); `CreditCoins` escribe `CurrentSave.coins` (251-254) y emite `GameEvents.TriggerCoinsChanged(coins)` (255).
  - `Assets/_Projet/Scripts/Save/SaveManager.cs`: `autosaveIntervalSeconds = 60f` (88); `MarkDirty()` → `isSaveDirty = true` (92-95); `GameEvents.OnCoinsChanged += OnPersistentChange` → `MarkDirty()` (277, 323); `AutosaveLoop` guarda solo si `isSaveDirty && !LoadingSession && currentSaveData != null && hasStartedGame` (345-359); `OnApplicationPause(true)` → `SaveOnBackground()` → `SaveLifecycleSnapshot()` (369-381); `OnApplicationFocus(false)` → `SaveOnBackground()` (394-399); `OnApplicationQuit()` → `FinishSession()` → `SaveLifecycleSnapshot()` (431-437); `SaveLifecycleSnapshot()` guarda vía `interruption.SaveOnce(...)` cuando `currentSaveData != null && hasStartedGame`, **sin exigir dirty flag** (425-429).
- **Convención de confianza**: `VERIFICADO (código)` cuando la cadena de llamadas está demostrada por lectura; `SOSPECHA` cuando depende de orden de ejecución o de un crash concreto que no se ejecutó.
- **Estado**: `BORRADOR_PARA_REVISION`. Unity: NO ejecutado (regla de solo lectura).

---

## Resumen de hallazgos

| ID | Severidad | Archivo(s) | Síntoma | Confianza |
|:--|:---|:---|:---|:---|
| **AGC-01** | **GRAVE** | `CustomerController.cs` / `EconomyManager.cs` / `SaveManager.cs` | El oro del plato se acredita a `CurrentSave.coins` en memoria (2114 → `RecordServiceIncome` → `CreditCoins`) y se marca dirty, pero **no se escribe a disco** hasta el siguiente autosave (máx. 60 s) o un cambio de ventana/quit. Un crash/hard kill entre el cobro y ese punto **pierde el pago**. | VERIFICADO (ventana); SOSPECHA (pérdida material en un crash concreto) |
| **AGC-02** | **GRAVE** | `CustomerController.cs` / `CustomerManager.cs` | El estado `Eating`/`Paying` del comensal **no se guarda**: `CaptureWaitingDiner()` devuelve `null` salvo que `currentState == WaitingForFood` (1760); al recargar solo se restauran `WaitingForFood` (`ResumeWaiting` → estado `WaitingForFood`, 1796). La mesa del comensal en `Eating`/`Paying` queda huérfana y `ConvertOrphanedEatingTablesToDirty()` (249) la sucia/borra: se pierde el comensal y su plato aunque el oro esté en el save. | VERIFICADO (código) |
| **AGC-03** | **MENOR** | `SaveManager.cs` | En móvil, cerrar la app desde la gestora de tareas no ejecuta `OnApplicationQuit`; el pago acreditado en memoria pero no aún escrito a disco se pierde igual que AGC-01. | VERIFICADO (código: persistencia ordenada solo en quit/pause/focus) |

---

## Detalle de hallazgos

### AGC-01 — Pago acreditado en memoria que puede no llegar nunca a disco

**Evidencia (archivo:línea)**
- `CustomerController.cs:2105-2126` — el cobro se ejecuta dentro de `WaitEatPayAndLeave()` tras calcular `totalGold` (2073), `repReward` (2087-2096) y liberar la mesa/plato (2098-2103). La llamada contable es `EconomyManager.Instance.RecordServiceIncome(baseDish, regularTip, musTip, otherBonus, sourceId)` en la **línea 2114**; además `AddExperience` (2117, 2124) y `ModifyReputation` (2120) escriben `CurrentSave` directamente.
- `EconomyManager.cs:242-269` — `RecordServiceIncome` delega en `CreditCoins(totalAmount, CoinSource.Otro, broadcastEarned: false)`.
- `EconomyManager.cs:251-254` — `CreditCoins` actualiza `CurrentSave.coins` en memoria.
- `EconomyManager.cs:255` — emite `GameEvents.TriggerCoinsChanged(coins)`.
- `SaveManager.cs:277, 323` — `GameEvents.OnCoinsChanged += OnPersistentChange` → `MarkDirty()` → `isSaveDirty = true` (líneas 92-95).
- `SaveManager.cs:88` — `autosaveIntervalSeconds = 60f`.
- `SaveManager.cs:345-359` — `AutosaveLoop` guarda **solo si** `isSaveDirty && !LoadingSession && currentSaveData != null && hasStartedGame`; luego pone `isSaveDirty = false`.

**Descripción**
Cuando un cliente termina de comer, el juego calcula el oro, la propina y la reputación en memoria y los acredita a `CurrentSave.coins` (línea 2114). Ese mismo frame se pone `isSaveDirty = true` vía `GameEvents.OnCoinsChanged`, pero **el archivo de disco (`Application.persistentDataPath/villadelchef_save.json`) no se sobrescribe en ese momento**. La escritura real a disco ocurre solo:
1. cada 60 s mediante `AutosaveLoop` (y solo si el dirty flag sigue activo), o
2. en `OnApplicationPause(true)` / `OnApplicationFocus(false)` → `SaveOnBackground()` → `SaveLifecycleSnapshot()`, o
3. en `OnApplicationQuit()` → `FinishSession()` → `SaveLifecycleSnapshot()`.

**Impacto**
Un cierre violento (hard kill, crash, batería agotada, "forzar detención" en Android) entre la línea 2114 y el siguiente punto de guardado descarta el pago acumulado en memoria. El plato ya se entregó y la mesa se liberó (líneas 2098-2103), pero el oro y la experiencia/reputación asociados nunca se persisten.

**Cómo reproducirlo (sin ejecutar Unity, cadena estática)**
Cobro en línea 2114 → `isSaveDirty = true` → no hay `SaveGame()` inmediato → esperar >60 s sin pausa/focus/quit → crash del proceso en ese tramo → al reiniciar, `villadelchef_save.json` no contiene el oro de ese servicio.

**Confianza**: `VERIFICADO (código)` para la ventana de exposición y la cadena de llamadas; `SOSPECHA` para la pérdida material concreta (requiere un crash en ese tramo, no ejecutado).

**Corrección propuesta (opción 2, ver §Opciones de corrección)**
Llamar a `SaveManager.Instance.SaveGame()` (o `SaveLifecycleSnapshot()`) inmediatamente tras `RecordServiceIncome` en `CustomerController.cs:2114`. No requiere cambiar `SaveData`. Riesgo: I/O síncrono frecuente si muchos clientes pagan seguido; mitigar guardando solo cuando el monto neto cambió o con un pequeño debounce.

---

### AGC-02 — El estado `Eating`/`Paying` del comensal no se persiste; al recargar se borra con la mesa huérfana

**Evidencia (archivo:línea)**
- `CustomerController.cs:1758-1772` — `CaptureWaitingDiner()` devuelve `null` a menos que `currentState == CustomerState.WaitingForFood` (línea 1760) y además exige `!paymentCommitted`. La entrada guarda `tableX/Y`, `chairX/Y`, `characterID`, `customerID`, `recipeID`, `patience`, `musicSeconds`, etc. **No guarda `Eating`, `Paying`, ni `HadEatenMeal`**.
- `CustomerController.cs:1775-1797` — `ResumeWaiting(...)` restaura silla, mesa, plato, paciencia y `currentState = CustomerState.WaitingForFood` (línea 1796). **No restaura `Eating` ni `Paying`**.
- `CustomerManager.cs:157-155` — `PopulateWaitingDiners()` captura `diner.CaptureWaitingDiner()` de cada cliente activo al guardar.
- `CustomerManager.cs:199, 201` — `RestoreDinersAtTables(build, save)` lee `save.CurrentSave.waitingDiners` y restaura cada entrada con `ResumeWaiting(entry, table, chair, recipe)`.
- `CustomerManager.cs:249` — `ConvertOrphanedEatingTablesToDirty()` marca como sucia cualquier mesa en `TableState.Eating` sin cliente asignado, limpiándola (pierde el comensal y el plato).

**Descripción**
Durante la partida, un cliente en `Eating` o `Paying` nunca entra en la lista serializada `waitingDiners`: `CaptureWaitingDiner()` lo descarta (línea 1760) y `PopulateWaitingDiners()` solo agrega entradas no nulas (línea 153). Al recargar el save, `RestoreDinersAtTables` solo reconstruye comensales en `WaitingForFood`; ningún cliente vuelve a `Eating` ni a `Paying`. La mesa que quedó en `TableState.Eating` sin comensal se considera huérfana y `ConvertOrphanedEatingTablesToDirty()` la sucia/borra.

**Impacto**
Aunque el oro del servicio se guardara en disco (p. ej. por un `OnApplicationQuit` limpio tras el cobro), al recargar:
- el comensal en `Eating`/`Paying` **desaparece**;
- su mesa queda marcada sucia y se limpia;
- se pierde el plato servido y el estado de la visita.

Es una pérdida doble (oro + comensal/estado de mesa) independiente de AGC-01.

**Cómo reproducirlo (cadena estática)**
Dejar un cliente en `Eating` o `Paying`, cerrar el juego limpiamente (`OnApplicationQuit` guarda), reiniciar y cargar el save: el cliente no reaparece en esa mesa; la mesa queda sucia/vacía.

**Confianza**: `VERIFICADO (código)` — ausencia de captura/restauración de `Eating`/`Paying` demostrada por lectura.

**Corrección propuesta (requiere SaveData, fuera del encargo de corrección mínima)**
Añadir `Eating`/`Paying` (y `HadEatenMeal`, `paymentCommitted`) a `WaitingDinerSaveEntry` o crear una sección aparte en `SaveData` para comensales en servicio; restaurarlos en `RestoreDinersAtTables`. Esto **sí requiere cambiar SaveData**, por lo que se descarta como corrección mínima bajo el presente encargo.

---

### AGC-03 — Cierre violento en móvil evita `OnApplicationQuit`

**Evidencia (archivo:línea)**
- `SaveManager.cs:394-399` — `OnApplicationFocus(hasFocus=false)` → `SaveOnBackground()`.
- `SaveManager.cs:369-381` — `OnApplicationPause(pauseStatus=true)` → `SaveOnBackground()` → `SaveLifecycleSnapshot()`.
- `SaveManager.cs:431-437` — `OnApplicationQuit()` → `FinishSession()` → `SaveLifecycleSnapshot()`.

**Descripción**
En Android/iOS, cuando el usuario cierra la app desde la gestora de tareas (swipe fuera) o el SO la mata por memoria, Unity no ejecuta `OnApplicationQuit`, y `OnApplicationPause`/`OnApplicationFocus` pueden no llegar a completarse antes de que el proceso termine. Cualquier pago acreditado en memoria tras la línea `CustomerController.cs:2114` y aún no escrito a disco (AGC-01) se pierde. Esto es especialmente crítico en móvil, donde los cierres violentos son frecuentes.

**Impacto**: igual que AGC-01 (pérdida del pago no persistido).

**Confianza**: `VERIFICADO (código)` — la persistencia ordenada depende de eventos de ciclo de aplicación que no se garantizan en cierre violento.

---

## Ventana de pérdida (timeline estático)

```
Cliente termina de comer (Eating)
        │
        ▼
Paying: se calculan payAmount / tip / totalGold / repReward
        │  CustomerController.cs:1955-2096
        ▼
[COBRO] EconomyManager.Instance.RecordServiceIncome(...)  →  CustomerController.cs:2114
        │  CreditCoins escribe CurrentSave.coins en memoria
        │  GameEvents.TriggerCoinsChanged → SaveManager.MarkDirty() → isSaveDirty = true
        │
        ├─ si transcurre OnApplicationPause / OnApplicationFocus(false) / OnApplicationQuit
        │   → SaveLifecycleSnapshot() → SaveGame() → villadelchef_save.json (PAGO SEGURO)
        │
        ├─ si transcurre AutosaveLoop cada 60 s (y isSaveDirty sigue activo)
        │   → SaveGame() → villadelchef_save.json (PAGO SEGURO)
        │
        └─ si hay crash / hard kill / "forzar detención" en móvil ANTES de lo anterior
              → villadelchef_save.json NO contiene el oro de este servicio (PAGO PERDIDO, AGC-01)
              └─ si el cliente estaba en Eating/Paying: tampoco se guarda su estado
                 → al recargar, mesa huérfana limpiada por ConvertOrphanedEatingTablesToDirty()
                    (AGC-02: comensal y plato perdidos aunque el oro esté en el save)
```

---

## Opciones de corrección evaluadas (corrección mínima, sin cambiar SaveData)

| Opción | Dónde aplicar (archivo:línea aproximada) | ¿Requiere SaveData? | Riesgo / notas |
|:---|:---|:---|:---|
| **1. Cobrar al servir** (al entregar el plato, no al irse) | `CustomerController.cs` — punto de entrega del plato (cadena de `OnDishDelivered` / delivery; archivo:línea exacto por confirmar en lectura posterior de `WaitEatPayAndLeave` y el handler de entrega) | No — el evento de monedas ya dispara `MarkDirty()` vía `GameEvents.OnCoinsChanged` | Cambia el momento del cobro (el cliente paga antes de irse); puede afectar propina/estado de satisfacción y la UX de despedida; requiere confirmar que el cálculo de oro se puede mover sin romper fórmulas de precios/tiempos (prohibido modificar esas fórmulas). |
| **2. Forzar guardado justo tras cobro** | `CustomerController.cs:2126` (inmediatamente tras `RecordServiceIncome` / `ModifyReputation` / `AddExperience`) → `SaveManager.Instance.SaveGame()` o `SaveLifecycleSnapshot()` | No — reusa `CurrentSave` y `MarkDirty` existentes | I/O síncrono en el hilo principal por cada cliente que paga; si varios clientes pagan seguido, varias escrituras a disco en corto lapso. Mitigación: guardar solo si `isSaveDirty` y el monto neto cambió, o un pequeño debounce, o guardar en background (`SaveOnBackground`) si existe. |
| **3. Restaurar comensal comiendo/plato pagado** | `SaveData.cs` (`WaitingDinerSaveEntry` o nueva sección) + `CustomerController.cs` (`CaptureWaitingDiner`/`ResumeWaiting`) + `CustomerManager.cs` (`RestoreDinersAtTables`) | **SÍ** — nuevo campo en `SaveData` (`villadelchef_save.json`) | Fuera del alcance de este encargo ("sin cambiar SaveData"); requiere aprobación del dueño del formato de save. |

**Recomendación**: aplicar la **Opción 2** como corrección mínima inmediata (cierra AGC-01 y AGC-03 para cierres limpios; reduce la ventana de AGC-01 a cerca de cero para crashs justo después del cobro). La Opción 1 reduce aún más la ventana (el oro se acredita antes, con más tiempo hasta el siguiente guardado) pero cambia el diseño de servicio. La Opción 3 resuelve AGC-02 pero requiere cambiar `SaveData`.

---

## Verificado sin hallazgo

- `CreditCoins` **sí** propaga el cambio a `SaveManager` vía `GameEvents.OnCoinsChanged` → `MarkDirty()` (líneas `EconomyManager.cs:255`, `SaveManager.cs:277, 323`): el oro no se queda huérfano en memoria sin marcar dirty.
- `SaveLifecycleSnapshot()` (`SaveManager.cs:425-429`) guarda sin exigir `isSaveDirty`, solo `currentSaveData != null && hasStartedGame`: por tanto, un `OnApplicationQuit` limpio tras el cobro **sí** persiste el pago.
- `autosaveIntervalSeconds = 60f` (`SaveManager.cs:88`) acota la ventana máxima de exposición a un minuto en juego ininterrumpido.
- La escritura a disco usa `SaveGame()` vía `interruption.SaveOnce(...)` (`SaveManager.cs:428`), que serializa `currentSaveData` completo, así que `CurrentSave.coins` ya modificado se incluye en el siguiente snapshot.

---

## Sospechas consolidadas (no ejecutadas en Unity)

- La pérdida material de AGC-01 requiere un crash/hard kill en el tramo entre `CustomerController.cs:2114` y el siguiente `SaveGame()`; no se pudo ejecutar para confirmar el monto perdido en un save real.
- `OnApplicationPause`/`OnApplicationFocus` en móvil pueden ser llamados por el SO con poco margen de tiempo antes de terminar el proceso; `SaveLifecycleSnapshot()` usa `interruption.SaveOnce(...)`, cuyo comportamiento bajo presión de memoria no se verificó.
- Si `hasStartedGame` es falso o `currentSaveData == null` al cerrar, `SaveLifecycleSnapshot()` retorna temprano (`SaveManager.cs:427`) y no guarda nada: un save iniciado pero no marcado como StartedGame perdería todo el progreso de la sesión, incluido el cobro.

---

## Plan mínimo de verificación en Unity (pendiente; regla de solo lectura de esta sesión)

1. EditMode: simular cobro (`RecordServiceIncome`) sin `SaveGame()` posterior, cerrar el proceso bruscamente y recargar `villadelchef_save.json` — verificar que el oro del servicio falta (reproduce AGC-01).
2. EditMode: forzar `SaveGame()` inmediatamente tras `RecordServiceIncome` (Opción 2) y recargar — verificar que el oro persiste.
3. EditMode: dejar un cliente en `Eating`/`Paying`, guardar, recargar y verificar que el cliente no se restaura y la mesa se limpia (reproduce AGC-02).
4. EditMode: medir el tiempo de `SaveGame()` en el hilo principal para evaluar el riesgo de la Opción 2 (I/O síncrono frecuente).
