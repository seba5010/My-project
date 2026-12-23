# QA Sonidos y Acciones (AGY)

## Alcance
Revisión estática (sin ejecutar Unity) de sonidos de acciones del restaurante y del respeto a volumen/pausa.

Archivos revisados:
- `Assets/_Projet/Scripts/Managers/AudioManager.cs`
- `Assets/_Projet/Scripts/Cooking/CookingStation.cs`
- `Assets/_Projet/Scripts/Customers/CustomerController.cs`
- `Assets/_Projet/Scripts/Managers/CustomerManager.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (y referencias de Apps)
- `Assets/_Projet/Scripts/Economy/EconomyManager.cs`
- `Assets/_Projet/Scripts/Restaurant/DoorController.cs`
- `Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs`
- `Assets/_Projet/Scripts/Core/GameEvents.cs`

No se tocó: `SaveManager`, `RuntimeLifecycle`, `BuildManager`, `GridObject`, `Table`, `Chair`, `QuestManager`, `WorldClockManager`, escenas, arte, audio, `SaveData` ni fórmulas de precios/tiempos.

## Hallazgos verificados y corrección aplicada

### 1) Plato listo no sonaba por el evento de cocina (BUG real corregido)
- **Evidencia:** `AudioManager` se suscribe a `GameEvents.OnDishReady` y reproduce `dishReadySFX` (`AudioManager.cs`, handlers de eventos). `CookingStation.OnCookingFinished()` marcaba el plato listo, registraba quest/progreso y mostraba texto, pero **no disparaba** `GameEvents.TriggerDishReady(finishedDish)`.
- **Impacto:** platos terminados en estación podían no emitir el aviso de “plato listo” por la ruta de evento esperada.
- **Fix mínimo:** se agregó `GameEvents.TriggerDishReady(finishedDish);` en `CookingStation.OnCookingFinished()`.
- **Nota de seguridad:** `DeliveryCounter` también dispara `TriggerDishReady` cuando coloca un plato pendiente en mostrador; para evitar doble sonido se añadió debounce en `AudioManager.PlayDishReady()`.

### 2) SFX podían encolarse durante pausa/segundo plano (BUG real corregido)
- **Evidencia:** `AudioManager` ya ponía `AudioListener.pause = PlaybackPaused` y pausaba música/SFX en background/menú. Sin embargo `PlaySFX()` y la variante con pitch reproducían con `PlayOneShot` sin comprobar `PlaybackPaused`; `PlayAmbientEvent()` escribía directo a `sfxSource.PlayOneShot`.
- **Impacto:** one-shots podían quedar encolados y sonar al reanudar; además sonidos de gameplay podían dispararse durante pausa.
- **Fix mínimo:** `PlaySFX` retorna si `PlaybackPaused` (con nota en código). `PlayAmbientEvent` pasa por `PlaySFX`. `PlayButtonClick()` usa ruta interna para mantener clic UI sin romper la pausa global de audio.
- **Compatibilidad:** se mantuvo la pausa global por `AudioListener.pause` (música/radio ya silenciadas por diseño del dueño).

### 3) Riesgo de repetición de SFX por múltiples fuentes (BUG preventivo corregido)
- **Evidencia:** `PlayCoin()` ya tenía guardia por frame (`lastCoinFrame`). No existía guardia para `PlayDishReady()`/`PlayLevelUp()`. Hay llamadas manuales y también handlers por evento (`OnDishReady`, `OnLevelUp`), y `TriggerDishReady` se emite desde más de un punto (`CookingStation` y `DeliveryCounter`).
- **Fix mínimo:** debounce temporal en `PlayDishReady()` y `PlayLevelUp()` (0.15s). Los handlers de evento ahora usan estas APIs con guardia.

## Comprobaciones (sin cambios)

- **Entrega y cobro / monedas:** `EconomyManager.RecordServiceIncome()` agrega monedas con `CreditCoins(...)` una vez y dispara `OnCoinsChanged`; `AudioManager` reproduce moneda por `OnCoinsChanged`. `PlayCoin()` tiene guardia por frame, por lo que evita “10 monedas a la vez” en el mismo frame. No se cambió fórmula/precio.
- **Compra tienda teléfono:** `PhoneUIController.ExecutePurchase()` llama `PlayCoin()` al confirmar compra y la compra también pasa por economía; la guardia por frame evita doble reproducción en el mismo frame.
- **Subir de nivel:** existe handler a `OnLevelUp` y también llamadas directas; se dejó cobertura con debounce.
- **Pedido tomado:** `CustomerController.ConfirmOrderTaken()` reproduce `PlayCoin()` y dispara `TriggerOrderTaken`. Tiene feedback sonoro actual (no se cambió).
- **Puerta abrir/cerrar:** `DoorController` usa `AudioManager.ExistingInstance?.PlayDoorOpen/Close(...)` con pitch leve y respeta volumen de SFX (ruta centralizada). No se cambió.
- **Volumen música/efectos:** `AudioManager.SetMusicVolume/SetSFXVolume` aplican a `AudioSource`, guardan en `CurrentSave` y marcan dirty (`MarkDirty`) sin tocar `SaveManager`. `Start()` carga desde `SaveData` (migración legacy de PlayerPrefs). `PhoneUIController.Apps` (`Ajustes`) lee/escribe con `GetSaved*`/`Set*VolumeSetting`. No se detectó bug claro de no-aplicación en código revisado.
- **Pausa música/radio:** `MenuPaused`/background suspenden listener y llaman radio/app suspended. No se tocó `RuntimeLifecycle` ni `SaveManager`.

## Falsos positivos / no tocados
- `PlayCoin` manual en varios sitios (pedido tomado, compra teléfono, etc.) puede parecer redundante con `OnCoinsChanged`, pero la guardia por frame evita doble disparo inmediato; no se eliminó para no romper feedback en flujos que no cambien monedas.
- `Table.CleanTable()` reproduce moneda (fuera de alcance por archivo prohibido; no se tocó).

## Recomendaciones (faltan sonido/clip o requieren archivo prohibido)
- **Llegada de cliente:** no hay SFX dedicado en `CustomerManager/CustomerController` al spawn/admisión. La puerta puede sonar al pasar, pero no hay “arrival” explícito. Recomendación: definir clip de llegada (o reutilizar uno existente aprobado) y dispararlo en admisión.
- **Plato fallido/quemado:** `CookingStation.BurnDish()` no reproduce SFX ni evento de fallo; no existe clip de “burn/fail” en `AudioManager`. Recomendación: añadir clip/asset y evento `DishFailed`/`DishBurnt` cuando se apruebe.
- **Cliente que se va enojado:** `LeaveRestaurantRoutine()` muestra diálogo/estado pero no reproduce SFX; no hay clip “angry”. Recomendación: clip aprobado + disparo en abandono por paciencia.
- **Propina:** no hay SFX específico de propina (el pago total dispara moneda). Recomendación UX opcional, no bug funcional.
- **Error al construir:** feedback visual existe en `BuildManager`, pero `BuildManager` está prohibido en esta tarea y no se agregó sonido. Recomendación: añadir llamada a `PlayButtonClick`/error SFX aprobado desde `BuildManager` en una tarea que lo permita.
- **Abrir/cerrar teléfono por tab:** el botón ya usa `JuicyButton` (clic UI). Tecla `P` usa `TogglePhone()` sin llamada explícita, pero el cambio global de SFX en pausa se trató con cuidado para no romper UI; no se forzó un sonido extra para evitar dobles.

## Pruebas EditMode agregadas (no escriben save real)
- `Assets/_Projet/Scripts/Core/Editor/AudioActionsQaEditModeTests.cs`
  - `PlaySFX` null/no throw.
  - `PlaySFX` durante pausa no lanza y no encola (guardia).
  - Debounce de `PlayDishReady` y `PlayLevelUp`.
  - Guardia por frame de `PlayCoin`.
  - Verificación de fuente: `CookingStation.OnCookingFinished()` contiene `GameEvents.TriggerDishReady(finishedDish)`.

## Validación
- No se ejecutó Unity (por instrucción).
- No se ejecutaron tests en este entorno (Unity EditMode tests requieren runner de Unity).
- Verificación estática: `git diff` solo muestra cambios previstos en `AudioManager.cs`, `CookingStation.cs`, el test nuevo y este reporte.
