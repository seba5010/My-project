# FIX_PASS109_NOCHE — Subscriptores destruidos en `DayNightVisualController.OnVisualStateChanged`

**Fecha**: 2026-12-23
**Pasada**: 109 (`Reports/L4_12/pass109/editmode.xml`)
**Pruebas que fallan**:
1. `QaNocheInteriorEditModeTests.MultipleNightCycles_DoNotCreateDuplicateLightObjects` (`QaNocheInteriorEditModeTests.cs:264`) — `MissingReferenceException`.
2. `UatP0RegressionTests.DayNightVisualController_TransitionsSmoothly_AndRespondsToClockTick_VDC_UAT_039` (`UatP0RegressionTests.cs:505`) — `Expected: 12.0 But was: -1.0`.

---

## 1. Veredicto

**Ambas fallas comparten una única causa raíz en producción**: el evento estático `DayNightVisualController.OnVisualStateChanged` se invocaba con `?.Invoke` directo. Un `NightVariantController` destruido seguía suscrito al evento, y su handler lanzaba `MissingReferenceException`, abortando la invocación multicast completa: los suscriptores posteriores (incluido el listener de la prueba UAT) nunca se ejecutaban.

**La prueba UAT_039 NO debe actualizarse ni debilitarse**: el comportamiento esperado (a las 12:00 se notifica `Day` con hora `12.0`) es correcto. El `-1.0` observado es solo el centinela inicial de la prueba (`reportedHour = -1f`), que quedó intacto porque el listener nunca llegó a invocarse. Se corrigió producción.

**Archivos editados (producción, únicamente)**:
- `Assets/_Projet/Scripts/Environment/DayNightVisualController.cs`
- `Assets/_Projet/Scripts/Environment/NightVariantController.cs`

**No se modificó ninguna prueba** (`QaNocheInteriorEditModeTests.cs` y `UatP0RegressionTests.cs` quedan intactas), ni `QuestManager`, `EconomyManager`, `SaveData`, escenas, arte, `QuestSO` o fórmulas de precios/tiempos.

---

## 2. Evidencia verificada en el código y en los reportes

### 2.1. Falla 1 — `MultipleNightCycles...`

Stack de `pass109/editmode.xml` (id 2921):

```
MissingReferenceException: The object of type 'VillaDelChef.Environment.NightVariantController'
has been destroyed but you are still trying to access it.
  at NightVariantController.UpdateVisuals (System.Single hour) ... NightVariantController.cs:119
  at NightVariantController.HandleVisualStateChanged (...) ... NightVariantController.cs:104
  at (wrapper delegate-invoke) System.Action`2[...].invoke_void_T1_T2(...)
  at DayNightVisualController.UpdateDayNightVisuals (...) ... DayNightVisualController.cs:592
  at QaNocheInteriorEditModeTests.MultipleNightCycles_DoNotCreateDuplicateLightObjects ... :264
```

La línea 592 era `OnVisualStateChanged?.Invoke(currentState, hour);`. El `NightVariantController` destruido provenía de la prueba anterior `LoadingNightSave_SynchronizesWorldClockAndInteriorVisualsToNight` (id 2920, ejecutada justo antes), que desde el fix de la pasada 108 invoca `OnEnable` por reflexión para suscribir el controlador a `GameEvents.OnClockTick` y a `OnVisualStateChanged` (FIX_PASS108_NOCHE). En EditMode, el `DestroyImmediate` del `finally` no ejecuta `OnDisable` sobre esos componentes creados por `AddComponent` sin `ExecuteAlways` (limitación ya documentada como H4 en `REV_CRUZADO_NOCHE.md`), por lo que la referencia muerta permaneció en el evento estático. Esta prueba pasó en la pasada 108 (`pass108/editmode.xml`, id 2921) porque entonces `LoadingNightSave` aún no forzaba esas suscripciones.

### 2.2. Falla 2 — `UAT_039`

`UatP0RegressionTests.cs:491-505` inicializa `reportedHour = -1f` y lo actualiza en `stateListener`, suscrito a `OnVisualStateChanged` en `:498`. La aserción `:505` exige `12.0 ± 0.01` tras `GameEvents.TriggerClockTick(12, 0, "Almuerzo")` (`:503`).

El `<output>` de la prueba en pass109 muestra:

```
[GameEvents] Excepcion aislada en suscriptor de OnClockTick: The object of type
'VillaDelChef.Environment.NightVariantController' has been destroyed ...
```

Es decir: `GameEvents.SafeInvokeAction` (R34) sí aisló la excepción de su suscriptor `DayNightVisualController.HandleClockTick`, pero la excepción real nacía dentro de `UpdateDayNightVisuals → OnVisualStateChanged?.Invoke`, donde el primer suscriptor muerto abortaba la cadena antes de llegar a `stateListener`. `reportedState` seguía pasando (`Day` es su valor inicial) y `reportedHour` quedaba en `-1.0`. Esta prueba también pasó en pass108 (id 3439) y solo falla desde las suscripciones manuales introducidas en la pasada 108. No hay ningún otro punto del código que asigne `reportedHour`, y no existe una hora inicial `-1` en producción: `UpdateDayNightVisuals` recibe la hora del tick (`12 + 0/60`).

### 2.3. Falso positivo descartado

- `DayNightVisualController.UpdateDayNightVisuals` **sí** se ejecutó: el guardia de deduplicación (`cachedTime = -1` inicial vs. hora 12) no lo bloquea, y la excepción del stack prueba que llegó a la línea 592. No es un problema de hora/fase sin inicializar.

---

## 3. Cambios aplicados

### 3.1. `DayNightVisualController.cs` (líneas 592 y 598-622)

- Se reemplazó `OnVisualStateChanged?.Invoke(currentState, hour);` por `NotifyVisualStateChanged(currentState, hour);`.
- Nuevo método privado estático `NotifyVisualStateChanged(DayNightVisualState, float)` que replica el patrón canónico R34 de `GameEvents.SafeInvoke`:
  - Recorre `GetInvocationList()`.
  - **Omite** suscriptores cuyo `Target` es un `UnityEngine.Object` destruido (comparación nula de Unity).
  - Encapsula cada invocación en `try/catch` con `Debug.LogWarning`, de modo que una excepción de un suscriptor no interrumpe a los demás.

Sin cambios de firma pública (el método nuevo es privado). Los usos externos (`NightVariantController`, `TimedLightProp`, `StallVisualStateController`, `StreetLampController`, `WindowLightController` y `UatP0RegressionTests.cs:498/531`) siguen intactos: grep sobre `Assets/_Projet/Scripts` y `Assets/_Projet/Scripts/Core/Editor` no muestra otros consumidores del evento.

### 3.2. `NightVariantController.cs` (líneas 92-99 y 126-133)

- Nuevo `OnDestroy()` que desuscribe de `GameEvents.OnClockTick` y de `DayNightVisualController.OnVisualStateChanged` (defensa para cambios de escena donde `OnDisable` no llegara a ejecutarse antes de la destrucción; doble desuscripción es inocua).
- Guarda al inicio de `UpdateVisuals(float hour)`: `if (this == null) return;` usando el operador nulo de Unity, antes de tocar `GetComponent<SpriteRenderer>()`. Así una invocación residual sobre un componente destruido retorna sin excepción.

---

## 4. Verificación

- **Ejecución de Unity**: no realizada (restricción explícita de la tarea; la ejecuta Claude después).
- **Compilación**: cambios C# acotados; sin nuevas firmas públicas ni cambios de serialización. `System.Delegate`, `System.Exception` y `System.Action<,>` se usan calificados en `DayNightVisualController.cs` para no introducir `using System;` (evitando ambigüedad de `Object`).
- **Trazado estático esperado**:
  1. `LoadingNightSave` deja suscriptores destruidos tras el teardown de EditMode (limitación conocida).
  2. `MultipleNightCycles`: `UpdateDayNightVisuals` omite el suscriptor muerto → sin excepción → la prueba evalúa conteos (vela, halo, luz de entrada únicos) como en pass108.
  3. `UAT_039`: el tick de las 12:00 recorre los suscriptores vivos y `stateListener` recibe `(Day, 12.0)`; las aserciones de 19:00, 21:30, 02:00 y 06:30 se comportan igual.
- **Robustez runtime**: ante un cambio de escena, `OnDisable`/`OnDestroy` del `NightVariantController` limpian la suscripción, y el emisor tolera cualquier referencia residual de cualquier suscriptor de `OnVisualStateChanged`.

---

## 5. Pendientes

- Reejecutar en Unity las suites EditMode (`VDC_QA_NOCHE_INTERIOR` y `UatP0RegressionTests`) para certificar la pasada.
- Los hallazgos H2/H3 de `REV_CRUZADO_NOCHE.md` siguen fuera del alcance de esta tarea.
- La limitación de teardown de EditMode (OnDisable no garantizado en pruebas) sigue documentada como H4; la corrección de producción la tolera sin debilitar las pruebas.
