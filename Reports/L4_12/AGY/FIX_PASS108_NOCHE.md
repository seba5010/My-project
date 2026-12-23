# FIX_PASS108_NOCHE — Muro interior sin variante nocturna al cargar partida de noche

**Fecha**: 2026-12-23
**Pasada**: 108 (`Reports/L4_12/pass108/editmode.xml`)
**Prueba que falla**: `QaNocheInteriorEditModeTests.LoadingNightSave_SynchronizesWorldClockAndInteriorVisualsToNight` (`QaNocheInteriorEditModeTests.cs:204`)
**Mensaje**: `Expected: <wall_wood_rustic_night> But was: <wall_wood_rustic>`

---

## 1. Veredicto

**El bug está en la prueba, no en producción.** La prueba asumía que, en EditMode, `OnEnable` de los `MonoBehaviour` se ejecuta automáticamente al añadirlos, tal como ocurre en runtime. En EditMode esa garantía no existe, por lo que `NightVariantController` nunca quedó suscrito a `GameEvents.OnClockTick` y el tick inicial de `WorldClockManager.Start` no llegó al muro.

**Producción es correcta**: al cargar una partida de noche, el muro queda en su variante nocturna en runtime. No se modificó ningún script de producción.

---

## 2. Evidencia verificada en el código

### 2.1. La cadena de producción existe y es correcta

1. `WorldClockManager.Start()` (`Assets/_Projet/Scripts/Managers/WorldClockManager.cs:82-88`):
   `LoadClockFromSave()` → `EvaluateInterval(suppressEvents: true)` → `GameEvents.TriggerClockTick(CurrentHour, CurrentMinute, CurrentIntervalName)`.
   Con un guardado a las 22:00, el tick se emite como `(22, 0, "Cena")`.
2. `NightVariantController.OnEnable()` (`Assets/_Projet/Scripts/Environment/NightVariantController.cs:79-84`) se suscribe a `GameEvents.OnClockTick` y a `DayNightVisualController.OnVisualStateChanged`.
3. `NightVariantController.HandleClockTick` (`:97-100`) llama `UpdateVisuals(hora)` y aplica `nightSprite` para la fase `Night` (`:139-141`).
4. El guardia de deduplicación (`:124`) no puede bloquear este caso: en `OnEnable` la evaluación inicial ocurre a las 09:00 (fase `Day`, hora por defecto del reloj) y el tick es a las 22:00 (fase `Night`, 13 horas de diferencia). Fase y hora cambian.
5. En runtime Unity garantiza que todos los `OnEnable` de la escena se ejecutan antes de cualquier `Start`, de modo que el muro ya está suscrito cuando `WorldClockManager.Start` emite el tick inicial. También `DayNightVisualController.HandleClockTick` propaga la fase vía `OnVisualStateChanged`.

### 2.2. Por qué falla en EditMode

Los callbacks de ciclo de vida `Awake/OnEnable` de `MonoBehaviour` no se ejecutan de forma automática en EditMode cuando la prueba crea los componentes con `AddComponent`. El propio repositorio ya lo tiene resuelto así en pruebas existentes:

- `UatP0RegressionTests.cs:377-379` (`PhoneUIController`), `:419-421` (`StreetLampController`) y `:488-489` (`DayNightVisualController`) invocan `OnEnable` por reflexión con el comentario «Suscribir eventos en EditMode invocando OnEnable explícitamente».

Sin esa suscripción, `GameEvents.TriggerClockTick` no tiene al muro entre sus observadores y el sprite permanece en `wall_wood_rustic`. Esto coincide exactamente con el hallazgo **H4** documentado en `Reports/L4_12/AGY/REV_CRUZADO_NOCHE.md` (riesgo de que las nuevas pruebas dependieran del ciclo de vida no garantizado en EditMode).

### 2.3. Falsos positivos descartados (no cambiados)

- `WorldClockManager.Start` **sí** notifica la fase al cargar (verificado en `:86`): la corrección del informe `QA_NOCHE_INTERIOR.md` (Bug 3) es real y está vigente.
- `NightVariantController` **sí** responde correctamente a cambios de fase y hora, incluido el salto 09:00 → 22:00 (guardia `< 0.01f` de `:124`).
- No hay bug de carga: la aserción previa `Assert.AreEqual(22, clock.CurrentHour)` pasó en la pasada 108, es decir, `LoadClockFromSave()` sí restauró las 22:00.

---

## 3. Cambio aplicado

**Archivo editado (único)**: `Assets/_Projet/Scripts/Core/Editor/QaNocheInteriorEditModeTests.cs`

1. Nuevo helper `InvokeLifecycle(MonoBehaviour component, string methodName)` que invoca `OnEnable` por reflexión y falla con un mensaje claro si el método no existe (mismo patrón que `UatP0RegressionTests`).
2. En `LoadingNightSave_SynchronizesWorldClockAndInteriorVisualsToNight`:
   - Se fuerza `WorldClockManager.Instance` al reloj de prueba antes de evaluar, evitando que un singleton residual de otra prueba con una hora nocturna coincidente haga que el guardia de deduplicación descarte el tick (patrón usado en `QaCierreDiaEditModeTests` y `GameplayMasterQA25Tests`). El `finally` existente ya destruye el reloj, cuyo `OnDestroy` limpia `Instance`.
   - Se invoca `OnEnable` en el `NightVariantController` del muro y en el `TimedLightProp` de la vela de mesa antes de invocar `Start` (en runtime ambos ya estarían suscritos en ese punto).
   - La búsqueda de la vela (`Table_Candle`) se movió antes de invocar `Start`.

**La prueba no se debilitó**: sigue verificando la cadena real `WorldClockManager.Start → GameEvents.OnClockTick → controladores`; no se llama directamente a `UpdateVisuals(22f)` ni se afirma un estado impuesto a mano. Si el tick inicial desapareciera de `WorldClockManager.Start`, la prueba seguiría fallando.

**Archivos NO modificados** (deliberadamente): `WorldClockManager.cs`, `NightVariantController.cs`, `DayNightVisualController.cs`, `TimedLightProp.cs`, `SaveData.cs`, `QuestManager`, `EconomyManager`, escenas, arte y pruebas de despensa o misiones.

---

## 4. Verificación

- **Ejecución de Unity**: no realizada (restricción explícita de la tarea; la ejecuta Claude después).
- **Compilación**: cambio C# acotado al ensamblado de pruebas de editor; `System.Reflection` y `UnityEngine` ya estaban importados en el archivo. Sin cambios de firmas públicas ni de serialización.
- **Trazado estático esperado con el arreglo**:
  1. `OnEnable` del muro evalúa a las 09:00 (`Day`) → mantiene `wall_wood_rustic`.
  2. `OnEnable` de la vela evalúa a las 09:00 → halo apagado.
  3. `Start` carga 22:00 y emite `OnClockTick(22, 0, "Cena")`.
  4. El muro pasa a fase `Night` → `wall_wood_rustic_night`; la vela enciende su halo.
  5. Las 3 aserciones del bloque final deben pasar.

---

## 5. Pendientes

- Reejecutar la suite EditMode en Unity (`VDC_QA_NOCHE_INTERIOR`) para certificar la pasada.
- H2 y H3 de `REV_CRUZADO_NOCHE.md` (notificaciones duplicadas de `OnVisualStateChanged` y `dayFacade` sobrescrito en `DayNightVisualController`) siguen pendientes y fuera del alcance de esta tarea.
